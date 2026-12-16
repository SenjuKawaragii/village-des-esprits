using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Player;
using Village.Realms;
using Village.UI;

namespace Village.Story
{
    /// <summary>
    /// La grotte sous le temple de la forêt (même scène, loin du village).
    /// - Salle 1 : des filons de fer, une stèle, trois braseros à allumer dans le bon ordre pour ouvrir le sceau.
    /// - Salle 2 : des gardiens (samouraïs possédés), des cristaux d'esprit, la fresque du Transporteur et le coffre des plans.
    /// Pendant qu'on y est, le temps du village s'arrête. La grotte est refaite à chaque visite (les filons repoussent).
    /// </summary>
    public class CaveDungeon : MonoBehaviour
    {
        public static CaveDungeon Instance { get; private set; }
        public static bool InCave => Instance != null && Instance.inside;
        /// <summary>Où l'on revient en sortant (c'est aussi la place sauvegardée si on quitte le jeu dans la grotte).</summary>
        public static Vector2 ReturnPosition => StoryWorld.ForestStairsExit;

        static readonly Vector2 Origin = new Vector2(5000f, 0f);
        const int W = 36, Hgt = 20, Split = 18, GapFrom = 8, GapTo = 12;

        // Les braseros (ouest, nord, est) et l'ordre à respecter : est, nord, ouest
        static readonly Vector2[] BrazierSpots = { new Vector2(3f, 11f), new Vector2(9f, 17f), new Vector2(15f, 11f) };
        static readonly int[] BrazierOrder = { 2, 1, 0 };

        static readonly Vector2[] OreSpots = { new Vector2(6f, 6f), new Vector2(12f, 5f), new Vector2(14f, 15f), new Vector2(4f, 15f), new Vector2(11f, 9.5f), new Vector2(7f, 13f),
                                               new Vector2(22f, 4f), new Vector2(33f, 5f), new Vector2(34f, 16f), new Vector2(21f, 17f) };
        static readonly Vector2[] CrystalSpots = { new Vector2(25f, 10f), new Vector2(29f, 4f), new Vector2(33.5f, 11.5f), new Vector2(23f, 7f), new Vector2(28f, 16f) };
        static readonly Vector2[] GuardianSpots = { new Vector2(26f, 6f), new Vector2(30f, 14f), new Vector2(24f, 13f) };
        static readonly Vector2 Arrival = new Vector2(4f, 2.6f), StairsSpot = new Vector2(4f, 0.25f), SteleSpot = new Vector2(8f, 2.5f),
                                ChestSpot = new Vector2(31f, 10f), MuralSpot = new Vector2(27f, 17.4f);

        public static Vector2 World(Vector2 local) => Origin + local;
        public static Vector2 SealPos => Origin + new Vector2(Split + 0.5f, GapFrom);
        public static Vector2 ChestPos => Origin + ChestSpot;
        public static Vector2 NextBrazierPos => Instance != null && Instance.step < 3 ? Origin + BrazierSpots[BrazierOrder[Instance.step]] : Origin + BrazierSpots[0];

        RealmArea area;
        bool inside;
        Rect villageBounds;
        bool hadBounds;
        CameraFollow2D cam;
        Light2D torch;
        GameObject seal;
        readonly List<(SpriteRenderer sr, Light2D light)> braziers = new List<(SpriteRenderer, Light2D)>();
        readonly List<Yokai> guardians = new List<Yokai>();
        int step;
        bool guardiansSpawned;
        SpriteRenderer chest;

        static StoryState S => StoryManager.State;
        static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;

        void Awake() => Instance = this;

        void OnEnable() => Yokai.Vanishing += OnYokaiVanishing;
        void OnDisable() => Yokai.Vanishing -= OnYokaiVanishing;
        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ Entrer / sortir

        public void Enter()
        {
            if (inside) return;
            if (Network.NetSession.Active) { HUD.Instance?.Toast("La grotte n'est pas encore disponible en coop (bientôt !).", 4f); return; }
            if (RealmManager.InRealm) return;

            if (cam == null) cam = FindAnyObjectByType<CameraFollow2D>();
            if (cam != null) { villageBounds = cam.bounds; hadBounds = cam.useBounds; }

            Build();
            inside = true;
            DayNightCycle.Frozen = true;
            DayNightCycle.Instance?.SetFrozenLight(new Color(0.38f, 0.4f, 0.62f), 0.22f);
            Teleport(Origin + Arrival);
            if (cam != null) { cam.bounds = area.Bounds; cam.useBounds = true; cam.Snap(); }

            var p = Player;
            if (p != null)
            {
                var go = new GameObject("Lanterne du joueur");
                go.transform.SetParent(p.transform, false);
                go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                torch = go.AddComponent<Light2D>();
                torch.lightType = Light2D.LightType.Point;
                torch.color = new Color(1f, 0.85f, 0.6f);
                torch.pointLightOuterRadius = 6f;
                torch.pointLightInnerRadius = 1f;
                torch.intensity = 1.1f;
            }

            AudioManager.Play(Sfx.Spirit);
            if (!S.caveVisited)
            {
                S.caveVisited = true;
                HUD.Instance?.ShowDialogue("Sous le temple", "Il fait froid et sombre… Ta lanterne éclaire des filons de fer dans la roche. Au fond, un mur de pierre porte une rune rouge.", 7f);
            }
            else HUD.Instance?.Toast("La grotte sous le temple", 2.5f);
        }

        public void Exit()
        {
            if (!inside) return;
            Leave();
            Teleport(StoryWorld.ForestStairsExit);
            AudioManager.Play(Sfx.Spirit);
        }

        /// <summary>Évanoui dans la grotte : PlayerHealth ramène ensuite le joueur au village.</summary>
        public void OnPlayerFainted()
        {
            if (!inside) return;
            Leave();
            HUD.Instance?.ShowDialogue("Kurama", "Tu t'es évanoui dans la grotte… Je t'ai ramené au village. Prends des radis pour te soigner la prochaine fois !", 6f);
        }

        /// <summary>Nouvelle partie ou chargement pendant qu'on est dans la grotte : on la referme sans bouger le joueur.</summary>
        public void ForceLeave() { if (inside) Leave(); }

        void Leave()
        {
            inside = false;
            foreach (var y in guardians) if (y != null) Destroy(y.gameObject);
            guardians.Clear();
            guardiansSpawned = false;
            if (torch != null) Destroy(torch.gameObject);
            if (area != null) area.Destroy();
            area = null;
            braziers.Clear();
            DayNightCycle.Frozen = false;
            DayNightCycle.Instance?.RefreshLight();
            if (cam != null) { cam.bounds = villageBounds; cam.useBounds = hadBounds; }
        }

        void Teleport(Vector2 pos)
        {
            var p = Player;
            if (p == null) return;
            p.transform.position = pos;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
            cam?.Snap();
        }

        // ------------------------------------------------------------------ Construction de la grotte

        void Build()
        {
            area = new RealmArea("Grotte sous le temple", Origin, W, Hgt, "Grotte", new Color(0.3f, 0.27f, 0.3f));
            var root = area.root;
            var game = VillageGame.Instance;

            // Le mur du milieu, avec un passage fermé par le sceau
            var wall = new GameObject("Mur du milieu");
            wall.transform.SetParent(root, false);
            wall.transform.position = Origin;
            void Box(float x, float y, float w, float h) { var b = wall.AddComponent<BoxCollider2D>(); b.offset = new Vector2(x, y); b.size = new Vector2(w, h); }
            Box(Split + 0.5f, GapFrom / 2f, 1f, GapFrom);
            Box(Split + 0.5f, (GapTo + Hgt) / 2f, 1f, Hgt - GapTo);
            var rock = PackArt.Load("Decor/Stalagmite") ?? PackArt.Load("Decor/RocherGris");
            for (float y = 0.2f; y < Hgt; y += 0.9f)
            {
                if (y > GapFrom - 0.6f && y < GapTo) continue;
                if (rock != null) game.CreateSprite("Roche", rock, Origin + new Vector2(Split + 0.5f, y), root);
                area.Reserve(Origin + new Vector2(Split + 0.5f, y));
            }
            for (float y = GapFrom; y < GapTo; y += 1f) { area.Reserve(Origin + new Vector2(Split - 1f, y)); area.Reserve(Origin + new Vector2(Split + 0.5f, y)); area.Reserve(Origin + new Vector2(Split + 2f, y)); }

            // Le sceau
            if (!S.sealOpen)
            {
                var sr = game.CreateSprite("Sceau de pierre", StoryWorld.Seal(), SealPos, root);
                var col = sr.gameObject.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.2f, GapTo - GapFrom);
                col.offset = new Vector2(0f, (GapTo - GapFrom) / 2f);
                Prop(sr.gameObject, p => "Un sceau de pierre. Une rune rouge y brûle…", p =>
                {
                    HUD.Instance?.ShowDialogue("Sceau de pierre", "Le mur ne bouge pas. La rune rouge semble attendre quelque chose… Les braseros de la salle sont éteints.", 5f);
                    return true;
                });
                var glow = new GameObject("Rune");
                glow.transform.SetParent(sr.transform, false);
                glow.transform.localPosition = new Vector3(0f, 2.1f, 0f);
                var l = glow.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = new Color(1f, 0.35f, 0.3f);
                l.pointLightOuterRadius = 2.5f;
                l.intensity = 0.9f;
                glow.AddComponent<Pulse>();
                seal = sr.gameObject;
            }

            // L'escalier vers la surface
            var stairs = game.CreateSprite("Escalier vers la surface", StoryWorld.Stairs(true), Origin + StairsSpot, root, -40);
            var trig = stairs.gameObject.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(1.8f, 1f);
            trig.offset = new Vector2(0f, 0.6f);
            Prop(stairs.gameObject, p => "Remonter à la surface", p => { Exit(); return true; });
            area.Reserve(Origin + StairsSpot);
            area.Reserve(Origin + Arrival);

            // La stèle (l'énigme des braseros)
            var stele = game.CreateSprite("Stèle", StoryWorld.Stele(), Origin + SteleSpot, root);
            Solid(stele.gameObject, 0.8f);
            Prop(stele.gameObject, p => "Lire la stèle", p =>
            {
                HUD.Instance?.ShowDialogue("Stèle gravée", "« Le feu naît à l'est, grandit au nord, et s'endort à l'ouest. Alors la porte s'ouvre au gardien. »", 9f);
                return true;
            });
            area.Reserve(Origin + SteleSpot);

            // Les braseros
            for (int i = 0; i < BrazierSpots.Length; i++)
            {
                int index = i;
                var b = game.CreateSprite("Brasero", StoryWorld.Brazier(S.sealOpen), Origin + BrazierSpots[i], root);
                Solid(b.gameObject, 0.7f);
                var lgo = new GameObject("Flamme");
                lgo.transform.SetParent(b.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                var l = lgo.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = new Color(1f, 0.6f, 0.3f);
                l.pointLightOuterRadius = 4.5f;
                l.intensity = 1.1f;
                l.enabled = S.sealOpen;
                braziers.Add((b, l));
                Prop(b.gameObject, p => S.sealOpen || l.enabled ? null : "Allumer le brasero", p => { LightBrazier(index); return true; });
                area.Reserve(Origin + BrazierSpots[i]);
            }
            step = S.sealOpen ? 3 : 0;

            // Filons de fer
            foreach (var spot in OreSpots)
            {
                var h = Resource(StoryWorld.OreRock(), Origin + spot, "Filon de fer", "Miner", ItemId.Minerai, 4, 2, 3);
                h.transform.SetParent(root, true);
                area.Reserve(Origin + spot);
            }

            // Cristaux d'esprit
            foreach (var spot in CrystalSpots)
            {
                var h = Resource(StoryWorld.Crystal(), Origin + spot, "Cristal d'esprit", "Récolter", ItemId.Cristal, 3, 1, 1);
                h.transform.SetParent(root, true);
                var lgo = new GameObject("Lueur");
                lgo.transform.SetParent(h.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
                var l = lgo.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = new Color(0.45f, 0.6f, 1f);
                l.pointLightOuterRadius = 2.4f;
                l.intensity = 0.9f;
                h.gameObject.AddComponent<HideLightWhenDepleted>().glow = l;
                area.Reserve(Origin + spot);
            }

            // La fresque
            var mural = game.CreateSprite("Fresque du Transporteur", StoryWorld.Mural(), Origin + MuralSpot, root);
            Solid(mural.gameObject, 2.8f);
            Prop(mural.gameObject, p => "Regarder la fresque", p =>
            {
                HUD.Instance?.ShowDialogue("Fresque ancienne", "Une grande arche de pierre brille entre un villageois et un renard. Dessous : « Par le Transporteur, les deux mondes ne font qu'un. »", 9f);
                return true;
            });
            area.Reserve(Origin + MuralSpot);
            area.Reserve(Origin + MuralSpot + new Vector2(-2f, 0f));
            area.Reserve(Origin + MuralSpot + new Vector2(2f, 0f));

            // Le coffre des plans
            var chestSprite = PackArt.Load("Decor/Coffre") ?? GameArt.Building(BuildingId.Tonneau);
            chest = game.CreateSprite("Coffre ancien", chestSprite, ChestPos, root);
            Solid(chest.gameObject, 0.9f);
            if (S.plansFound) chest.color = new Color(0.55f, 0.55f, 0.6f);
            Prop(chest.gameObject, p => S.plansFound ? null : "Ouvrir le vieux coffre", OpenChest);
            area.Reserve(ChestPos);
            foreach (var g in GuardianSpots) area.Reserve(Origin + g);

            // Décor
            area.Scatter(PackArt.Load("Decor/Stalagmite"), 7, true, 0.5f, 31);
            area.Scatter(PackArt.Load("Decor/RocherGris"), 5, true, 0.7f, 32);
            area.Scatter(PackArt.Load("Decor/PicsSombres"), 4, true, 0.6f, 33);
        }

        static void Prop(GameObject go, System.Func<PlayerInteractor, string> hint, System.Func<PlayerInteractor, bool> use)
        {
            var p = go.AddComponent<StoryProp>();
            p.hint = hint;
            p.use = use;
        }

        static void Solid(GameObject go, float width)
        {
            var b = go.AddComponent<BoxCollider2D>();
            b.size = new Vector2(width, 0.5f);
            b.offset = new Vector2(0f, 0.25f);
        }

        static Harvestable Resource(Sprite sprite, Vector2 pos, string label, string verb, ItemId drop, int hits, int min, int max)
        {
            var sr = VillageGame.Instance.CreateSprite(label, sprite, pos);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 0.5f);
            col.offset = new Vector2(0f, 0.25f);
            var h = sr.gameObject.AddComponent<Harvestable>();
            h.displayName = label;
            h.verb = verb;
            h.hitsNeeded = hits;
            h.drop = drop;
            h.dropMin = min;
            h.dropMax = max;
            h.respawnSeconds = 0f; // la grotte est refaite à chaque visite
            return h;
        }

        // ------------------------------------------------------------------ L'énigme des braseros

        void LightBrazier(int index)
        {
            if (S.sealOpen) return;
            var (sr, light) = braziers[index];
            if (light.enabled) return;

            if (BrazierOrder[step] == index)
            {
                sr.sprite = StoryWorld.Brazier(true);
                light.enabled = true;
                step++;
                AudioManager.Play(Sfx.Spirit);
                if (step >= 3) OpenSeal();
                else HUD.Instance?.Toast("Le brasero s'allume… la rune du sceau tremble.", 3f);
                return;
            }

            // Mauvais ordre : tout s'éteint
            step = 0;
            foreach (var (s, l) in braziers) { s.sprite = StoryWorld.Brazier(false); l.enabled = false; }
            AudioManager.Play(Sfx.Hurt);
            HUD.Instance?.ShowDialogue("…", "Un souffle froid éteint toutes les flammes. Ce n'était pas le bon ordre… Relis la stèle, près de l'escalier.", 6f);
        }

        void OpenSeal()
        {
            S.sealOpen = true;
            AudioManager.Play(Sfx.Build);
            if (seal != null) Destroy(seal);
            HUD.Instance?.ShowDialogue("Le sceau s'ouvre !", "Les trois flammes brûlent ensemble et la rune s'éteint. Le mur de pierre s'enfonce dans le sol… Le passage vers le fond de la grotte est ouvert.", 7f);
            StoryManager.Instance?.Recheck();
        }

        // ------------------------------------------------------------------ Les gardiens et le coffre

        void Update()
        {
            if (!inside) return;
            var p = Player;
            if (p == null) return;
            if (!guardiansSpawned && S.sealOpen && S.caveGuardiansKilled < 3 && p.transform.position.x > Origin.x + Split + 2f)
                SpawnGuardians();
        }

        void SpawnGuardians()
        {
            guardiansSpawned = true;
            var spawner = YokaiSpawner.Instance;
            if (spawner == null) return;
            int count = 3 - S.caveGuardiansKilled;
            for (int i = 0; i < count; i++)
            {
                var y = spawner.Create(YokaiKind.Samourai, Origin + GuardianSpots[i]);
                y.persistent = true;
                y.SetTint(new Color(0.65f, 0.75f, 1f));
                y.gameObject.name = "Gardien de la grotte";
                guardians.Add(y);
            }
            AudioManager.Play(Sfx.YokaiDie);
            HUD.Instance?.ShowDialogue("Les gardiens !", "Des armures vides se relèvent dans l'ombre… Des samouraïs possédés gardent le coffre ! Frappe-les au sabre.", 6f);
        }

        void OnYokaiVanishing(Yokai y, bool defeated)
        {
            if (!defeated || !guardians.Contains(y)) return;
            guardians.Remove(y);
            S.caveGuardiansKilled++;
            if (S.caveGuardiansKilled >= 3)
                HUD.Instance?.ShowDialogue("Silence", "Le dernier gardien se dissipe en poussière d'esprit. Le vieux coffre n'est plus gardé.", 5f);
            StoryManager.Instance?.Recheck();
        }

        bool OpenChest(PlayerInteractor p)
        {
            if (S.plansFound) return false;
            if (S.caveGuardiansKilled < 3)
            {
                HUD.Instance?.Toast("Le coffre est scellé tant que les gardiens rôdent.", 3f);
                return false;
            }
            S.plansFound = true;
            p.Inventory.AddCoins(30);
            p.Inventory.Add(ItemId.Cristal, 1);
            if (chest != null) chest.color = new Color(0.55f, 0.55f, 0.6f);
            AudioManager.Play(Sfx.Coin);
            HUD.Instance?.ShowDialogue("Les plans du Transporteur !", "Sous la poussière : de vieux rouleaux de papier, 30 pièces et un cristal d'esprit. Les plans montrent une grande arche de pierre et de fer… Il faudra les montrer à Kurama.", 8f);
            StoryManager.Instance?.Recheck();
            return true;
        }
    }

    /// <summary>Éteint la lueur d'un cristal une fois récolté.</summary>
    public class HideLightWhenDepleted : MonoBehaviour
    {
        public Light2D glow;
        Harvestable h;
        void Awake() => h = GetComponent<Harvestable>();
        void Update() { if (glow != null && h != null) glow.enabled = !h.IsDepleted; }
    }
}
