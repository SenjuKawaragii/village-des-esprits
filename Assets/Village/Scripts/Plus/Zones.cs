using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Combat;
using Village.Farming;
using Village.Player;
using Village.Realms;
using Village.Story;

namespace Village.Plus
{
    public enum ZoneKind { Foret, Mine, Temple, Tour, Sommet, Biome, Sable, Souvenir, Cascade, Enigme } // toujours ajouter à la fin

    /// <summary>
    /// Les zones d'aventure, construites loin du village (même scène) :
    /// - la forêt profonde, en quatre parties fermées par un rocher, une rivière et une brume ;
    /// - trois donjons courts, un par partie : la mine abandonnée (blocs à pousser), le temple englouti
    ///   (dalles à mémoriser), la tour des yokai (lanternes à allumer) ;
    /// - le sommet gelé, pour la fin de l'histoire de Rimuru ;
    /// - les huit mini-donjons des biomes (voir ZonesBiome.cs) ;
    /// - les grottes derrière les cascades (ZonesFalls.cs) et les temples à blocs (ZonesPuzzle.cs).
    /// Comme dans la grotte : le temps du village s'arrête, la zone est refaite à chaque visite, et c'est en solo.
    /// </summary>
    public partial class Zones : MonoBehaviour
    {
        public static Zones Instance { get; private set; }
        public static bool InZone => Instance != null && Instance.inside;
        public static ZoneKind Kind => Instance != null ? Instance.kind : ZoneKind.Foret;

        /// <summary>L'entrée de la forêt profonde, au bord ouest de la carte.</summary>
        public static readonly Vector2 ForestGate = new Vector2(-37f, 6f);
        /// <summary>Le départ vers le sommet, au temple de la montagne.</summary>
        public static readonly Vector2 SummitGate = new Vector2(8f, 33f);

        /// <summary>Où l'on revient au village (c'est aussi la place sauvegardée).</summary>
        public static Vector2 ReturnPosition => Kind == ZoneKind.Sommet ? SummitGate + new Vector2(0f, -1.2f)
            : Kind == ZoneKind.Biome ? BiomeReturn : Kind == ZoneKind.Sable ? SandReturn : Kind == ZoneKind.Souvenir ? Memories.Front
            : Kind == ZoneKind.Cascade ? FallReturn : Kind == ZoneKind.Enigme ? PuzzleReturn : ForestGate + new Vector2(1.6f, 0f);

        public static readonly string[] DungeonNames = { "Mine abandonnée", "Temple englouti", "Tour des yokai" };

        const int FW = 64, FH = 24;             // la forêt
        const int DW = 34, DH = 18, Split = 17; // les donjons
        const int GapFrom = 7, GapTo = 11;

        bool inside;
        ZoneKind kind;
        Vector2 origin;
        RealmArea area;
        CameraFollow2D cam;
        Rect villageBounds;
        bool hadBounds;
        Light2D torch;
        Vector2 forestSpot; // où l'on ressort d'un donjon
        readonly List<Yokai> guardians = new List<Yokai>();

        static PlusState S => P.S;
        Transform Root => area.root;
        Vector2 At(float x, float y) => origin + new Vector2(x, y);

        void Awake() => Instance = this;
        void OnEnable() => Yokai.Vanishing += OnVanishing;
        void OnDisable() => Yokai.Vanishing -= OnVanishing;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            // Les deux entrées, sur la carte du village
            P.ClearAround(ForestGate, 3f, true);
            P.ClearAround(SummitGate, 2f, true);
            var gate = P.Game.CreateSprite("Entrée de la forêt profonde", PlusArt.Door("2e5a3a"), ForestGate, transform);
            P.Solid(gate.gameObject, 2f, 0.5f);
            P.Prop(gate.gameObject, p => "Entrer dans la forêt profonde", p => { Enter(ZoneKind.Foret); return true; });

            var path = P.Game.CreateSprite("Sentier du sommet", PlusArt.Door("8fb4d0"), SummitGate, transform);
            P.Solid(path.gameObject, 2f, 0.5f);
            P.Prop(path.gameObject, p => "Sentier du sommet gelé", p => RimuruStory.UseSummit());

            BuildBiomeGates();
        }

        // ------------------------------------------------------------------ Entrer / sortir

        public static void Enter(ZoneKind k)
        {
            if (Instance == null) return;
            if (Network.NetSession.Active) { P.Toast("La forêt profonde se visite en solo pour l'instant.", 4f); return; }
            if (CaveDungeon.InCave || RealmManager.InRealm) return;
            Instance.DoEnter(k);
        }

        void DoEnter(ZoneKind k)
        {
            bool first = !inside;
            if (first)
            {
                cam = FindAnyObjectByType<CameraFollow2D>();
                if (cam != null) { villageBounds = cam.bounds; hadBounds = cam.useBounds; }
            }
            else Clear();

            kind = k;
            inside = true;
            origin = new Vector2(6000f + 300f * (int)k, 0f);
            DayNightCycle.Frozen = true;
            Vector2 arrival;
            switch (k)
            {
                case ZoneKind.Foret: BuildForest(); arrival = first ? At(3f, 11.5f) : forestSpot; Light(new Color(0.62f, 0.8f, 0.66f), 0.75f); break;
                case ZoneKind.Mine: BuildMine(); arrival = At(3f, 3f); Light(new Color(0.5f, 0.45f, 0.45f), 0.3f); break;
                case ZoneKind.Temple: BuildTemple(); arrival = At(3f, 3f); Light(new Color(0.4f, 0.6f, 0.75f), 0.35f); break;
                case ZoneKind.Tour: BuildTower(); arrival = At(3f, 3f); Light(new Color(0.55f, 0.4f, 0.65f), 0.35f); break;
                case ZoneKind.Biome: BuildBiomeDungeon(); arrival = At(3f, 3f); Light(BiomeLight, 0.4f); break;
                case ZoneKind.Sable: BuildSandRoom(); arrival = At(3f, 6f); Light(new Color(0.85f, 0.65f, 0.45f), 0.35f); break;
                case ZoneKind.Souvenir: BuildMemory(); arrival = At(3f, 7f); Light(new Color(1f, 0.86f, 0.64f), 0.85f); break;
                case ZoneKind.Cascade: BuildFallCave(); arrival = At(FallW / 2f, 1.6f); Light(new Color(0.55f, 0.75f, 0.95f), 0.4f); break;
                case ZoneKind.Enigme: BuildPuzzle(); arrival = PuzzleArrival; Light(PuzzleLight, 0.45f); break;
                default: BuildSummit(); arrival = At(11f, 3f); Light(new Color(0.65f, 0.78f, 1f), 0.8f); break;
            }
            P.Teleport(arrival);
            if (cam != null) { cam.bounds = area.Bounds; cam.useBounds = true; cam.Snap(); }
            if (torch == null && P.Player != null) torch = Glow(P.Player.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.87f, 0.65f), 6f, 1f);
            AudioManager.Play(Sfx.Spirit);
        }

        static void Light(Color c, float intensity) => DayNightCycle.Instance?.SetFrozenLight(c, intensity);

        public void ExitToVillage()
        {
            if (!inside) return;
            Vector2 back = ReturnPosition;
            Leave();
            P.Teleport(back);
            AudioManager.Play(Sfx.Spirit);
        }

        /// <summary>Évanoui : PlayerHealth ramène ensuite le joueur au village.</summary>
        public void OnPlayerFainted() { if (inside) Leave(); }

        /// <summary>Nouvelle partie ou chargement : on referme la zone sans bouger le joueur.</summary>
        public static void ForceLeave() { if (InZone) Instance.Leave(); }

        void Leave()
        {
            Clear();
            inside = false;
            if (torch != null) Destroy(torch.gameObject);
            torch = null;
            DayNightCycle.Frozen = false;
            DayNightCycle.Instance?.RefreshLight();
            if (cam != null) { cam.bounds = villageBounds; cam.useBounds = hadBounds; }
        }

        void Clear()
        {
            StopAllCoroutines();
            foreach (var y in guardians) if (y != null) Destroy(y.gameObject);
            guardians.Clear();
            onCleared = null;
            blocks.Clear();
            plates.Clear();
            lanterns.Clear();
            ClearBiome();
            ClearPuzzle();
            door = null;
            area?.Destroy();
            area = null;
        }

        // ------------------------------------------------------------------ Outils de construction

        static Light2D Glow(Transform parent, Vector3 local, Color color, float radius, float intensity)
        {
            var go = new GameObject("Lueur");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.intensity = intensity;
            return l;
        }

        SpriteRenderer Put(string name, Sprite sprite, Vector2 pos, float solid = 0f, int order = 0)
        {
            var sr = P.Game.CreateSprite(name, sprite, pos, Root, order);
            if (solid > 0f) P.Solid(sr.gameObject, solid);
            area.Reserve(pos);
            return sr;
        }

        /// <summary>Un mur vertical (arbres ou rochers), avec un passage entre gapFrom et gapTo.</summary>
        void Wall(float x, int height, int gapFrom, int gapTo, Sprite sprite)
        {
            var go = new GameObject("Mur");
            go.transform.SetParent(Root, false);
            go.transform.position = origin;
            void Box(float y, float h) { var b = go.AddComponent<BoxCollider2D>(); b.offset = new Vector2(x + 0.5f, y); b.size = new Vector2(1.2f, h); }
            Box(gapFrom / 2f, gapFrom);
            Box((gapTo + height) / 2f, height - gapTo);
            for (float y = 0.2f; y < height; y += 1.1f)
            {
                area.Reserve(At(x - 1f, y)); area.Reserve(At(x + 0.5f, y)); area.Reserve(At(x + 2f, y));
                if (y > gapFrom - 0.6f && y < gapTo || sprite == null) continue;
                P.Game.CreateSprite("Mur", sprite, At(x + 0.5f, y), Root);
            }
        }

        Harvestable Resource(Sprite sprite, Vector2 pos, string label, string verb, ItemId drop, int hits, int min, int max)
        {
            var sr = Put(label, sprite, pos, 1f);
            var h = sr.gameObject.AddComponent<Harvestable>();
            h.displayName = label; h.verb = verb; h.hitsNeeded = hits; h.drop = drop; h.dropMin = min; h.dropMax = max;
            h.respawnSeconds = 0f;
            return h;
        }

        Yokai Foe(YokaiKind k, Vector2 pos, Color tint, int hp = 0, float scale = 1f)
        {
            if (YokaiSpawner.Instance == null) return null;
            var y = YokaiSpawner.Instance.Create(k, pos);
            y.persistent = true;
            y.SetTint(tint);
            if (hp > 0) y.hp = hp;
            y.transform.localScale = Vector3.one * scale;
            guardians.Add(y);
            return y;
        }

        Action onCleared;

        void OnVanishing(Yokai y, bool defeated)
        {
            if (!inside || !guardians.Remove(y) || !defeated || guardians.Count > 0) return;
            var a = onCleared;
            onCleared = null;
            a?.Invoke();
        }

        // ------------------------------------------------------------------ La forêt profonde

        static Sprite Tree => PackArt.Load("Decor/Sapin") ?? (PackArt.Has ? PackArt.Instance.arbre : null) ?? PlusArt.Boulder();
        static Sprite Rock => PackArt.Load("Decor/RocherGris") ?? PlusArt.Boulder();

        void BuildForest()
        {
            area = new RealmArea("Forêt profonde", origin, FW, FH, "Foret", new Color(0.2f, 0.34f, 0.22f));
            Wall(16f, FH, 10, 13, Tree);
            Wall(48f, FH, 10, 13, Tree);

            // La sortie
            var exit = Put("Sentier du village", PlusArt.Door("2e5a3a"), At(1.6f, 12.6f), 2f);
            P.Prop(exit.gameObject, p => "Rentrer au village", p => { ExitToVillage(); return true; });
            area.Reserve(At(3f, 11.5f));

            BuildRockGate();
            BuildRiver();
            BuildMistGate();

            DungeonDoor(0, At(26f, 20f), "6f6a7d");
            DungeonDoor(1, At(43f, 20f), "3a7a9a");
            DungeonDoor(2, At(57f, 20f), "5a3a6a");

            // Plus on s'enfonce, plus c'est riche
            foreach (var v in new[] { new Vector2(6f, 5f), new Vector2(11f, 18f), new Vector2(12f, 6f), new Vector2(5f, 19f) })
                Resource(Tree, At(v.x, v.y), "Vieux sapin", "Couper", ItemId.Bois, 4, 4, 6);
            foreach (var v in new[] { new Vector2(21f, 5f), new Vector2(28f, 8f), new Vector2(22f, 15f) })
                Resource(StoryWorld.OreRock(), At(v.x, v.y), "Filon de fer", "Miner", ItemId.Minerai, 4, 2, 3);
            foreach (var v in new[] { new Vector2(40f, 5f), new Vector2(45f, 14f), new Vector2(54f, 6f), new Vector2(60f, 12f) })
            {
                var c = Resource(StoryWorld.Crystal(), At(v.x, v.y), "Cristal d'esprit", "Récolter", ItemId.Cristal, 3, 1, 1);
                c.gameObject.AddComponent<HideLightWhenDepleted>().glow = Glow(c.transform, new Vector3(0f, 0.7f, 0f), new Color(0.45f, 0.6f, 1f), 2.4f, 0.9f);
            }

            var dark = new Color(0.6f, 0.75f, 0.6f);
            Foe(YokaiKind.Sanglier, At(10f, 12f), dark);
            if (S.rockBroken) { Foe(YokaiKind.Sanglier, At(24f, 11f), dark); Foe(YokaiKind.Samourai, At(29f, 14f), dark); }
            if (S.bridgeBuilt) { Foe(YokaiKind.Samourai, At(41f, 11f), dark); Foe(YokaiKind.Sanglier, At(44f, 8f), dark); }
            if (S.mistLifted) { Foe(YokaiKind.Samourai, At(55f, 11f), dark, 6); Foe(YokaiKind.Samourai, At(58f, 8f), dark, 6); }

            area.Scatter(Tree, 26, true, 0.4f, 51);
            area.Scatter(Rock, 8, true, 0.6f, 52);
            area.Scatter(PackArt.Load("Decor/Fleur"), 18, false, 0f, 53);
            P.Toast("La forêt profonde… Le temps s'y arrête.", 3f);
        }

        void BuildRockGate()
        {
            if (S.rockBroken) return;
            var sr = Put("Énorme rocher", PlusArt.Boulder(), At(16.5f, 10.2f));
            P.Solid(sr.gameObject, 1.6f, 3f);
            P.Prop(sr.gameObject, p => "Briser l'énorme rocher", p =>
            {
                if (!StoryManager.State.pickUpgrade) { P.Say("Énorme rocher", "Ta pioche rebondit dessus. Il faudrait une pioche de fer, forgée chez Genzo.", 4f); return true; }
                S.rockBroken = true;
                AudioManager.Play(Sfx.Stone);
                Destroy(sr.gameObject);
                Skills.AddXp(10);
                P.Say("Le passage est ouvert !", "Le rocher éclate en morceaux. Derrière, on devine l'entrée d'une vieille mine…", 5f);
                return true;
            });
        }

        static readonly Cost[] BridgeCost = { new Cost(ItemId.Planche, 8), new Cost(ItemId.Lingot, 2) };

        void BuildRiver()
        {
            const float x = 32f;
            Put("Rivière", PlusArt.Water(3, FH), At(x, 0f), 0f, -600);
            for (float y = 0f; y < FH; y += 1f) for (float dx = -1f; dx <= 4f; dx += 1f) area.Reserve(At(x + dx, y));
            var go = new GameObject("Eau");
            go.transform.SetParent(Root, false);
            go.transform.position = origin;
            void Box(float y, float h) { var b = go.AddComponent<BoxCollider2D>(); b.offset = new Vector2(x + 1.5f, y); b.size = new Vector2(2.8f, h); }
            Box(5f, 10f);
            Box((12f + FH) / 2f, FH - 12f);
            if (S.bridgeBuilt) { Put("Pont", PlusArt.Bridge(3), At(x, 10f), 0f, -590); return; }

            var gap = go.AddComponent<BoxCollider2D>();
            gap.offset = new Vector2(x + 1.5f, 11f);
            gap.size = new Vector2(2.8f, 2f);
            var sign = Put("Vieux pieux", Rock, At(x - 0.8f, 11f), 0.8f);
            P.Prop(sign.gameObject, p => $"Reconstruire le pont ({StoryWorld.CostText(BridgeCost)})", p =>
            {
                if (!p.Inventory.Pay(BridgeCost)) { P.Toast("Il manque : " + p.Inventory.MissingText(BridgeCost)); return true; }
                S.bridgeBuilt = true;
                AudioManager.Play(Sfx.Build);
                Destroy(gap);
                Destroy(sign.gameObject);
                Put("Pont", PlusArt.Bridge(3), At(x, 10f), 0f, -590);
                Skills.AddXp(10);
                P.Say("Le pont tient bon !", "De l'autre côté, des colonnes sortent de l'eau : un temple englouti…", 5f);
                return true;
            });
        }

        void BuildMistGate()
        {
            if (S.mistLifted) return;
            var root = new GameObject("Brume");
            root.transform.SetParent(Root, false);
            root.transform.position = At(48.5f, 10f);
            for (int i = 0; i < 4; i++) P.Game.CreateSprite("Brume", PlusArt.Mist(), At(48.5f, 10f + i), root.transform, 320);
            P.Solid(root, 1.6f, 3f);
            P.Prop(root, p => "Dissiper la brume", p =>
            {
                bool fox = Spirits.KitsuPowers.Has(3);
                if (!fox && !p.Inventory.Remove(ItemId.Cristal, 3))
                {
                    P.Say("Brume épaisse", "On tourne en rond… La lumière de Kurama (3 queues) la percerait, ou bien 3 cristaux d'esprit.", 5f);
                    return true;
                }
                S.mistLifted = true;
                AudioManager.Play(Sfx.Spirit);
                Destroy(root);
                Skills.AddXp(10);
                P.Say(fox ? "Kurama" : "La brume se lève", fox ? "« Suis ma lumière ! » La brume s'ouvre devant lui. Une tour noire apparaît entre les arbres…" : "Les cristaux brillent et avalent la brume. Une tour noire apparaît entre les arbres…", 6f);
                return true;
            });
        }

        void DungeonDoor(int i, Vector2 pos, string color)
        {
            var sr = Put(DungeonNames[i], PlusArt.Door(color), pos, 2f);
            P.Prop(sr.gameObject, p => $"Entrer : {DungeonNames[i]}" + ((S.dungeonsDone & (1 << i)) != 0 ? " (réussi)" : ""), p =>
            {
                forestSpot = pos + new Vector2(0f, -1.2f);
                DoEnter((ZoneKind)(1 + i));
                return true;
            });
            area.Reserve(pos + new Vector2(0f, -1.2f));
        }

        // ------------------------------------------------------------------ La base des donjons

        int Dungeon => (int)kind - 1;
        GameObject door;

        /// <summary>Deux salles : l'énigme à gauche, les gardiens et le coffre à droite. La porte s'ouvre quand l'énigme est résolue.</summary>
        void BuildDungeon(string name, string tile, Color ground, string steleText)
        {
            area = new RealmArea(name, origin, DW, DH, tile, ground);
            Wall(Split, DH, GapFrom, GapTo, PackArt.Load("Decor/Stalagmite") ?? Rock);

            var exit = Put("Sortie", StoryWorld.Stairs(true), At(3f, 0.25f), 0f, -40);
            P.Prop(exit.gameObject, p => "Ressortir dans la forêt", p => { DoEnter(ZoneKind.Foret); return true; }, 1f);
            area.Reserve(At(3f, 2.5f));

            var seal = Put("Porte scellée", StoryWorld.Seal(), At(Split + 0.5f, GapFrom));
            P.Solid(seal.gameObject, 1.2f, GapTo - GapFrom);
            door = seal.gameObject;

            var stele = Put("Stèle", StoryWorld.Stele(), At(6f, 2.5f), 0.8f);
            P.Prop(stele.gameObject, p => "Lire la stèle", p => { P.Say("Stèle gravée", steleText, 8f); return true; });

            for (int y = 5; y < 15; y += 4) { Put("Torche", StoryWorld.Brazier(true), At(Split - 1.5f, y == 9 ? 13f : y), 0.6f); }
            Glow(Root, At(Split - 1.5f, 9f), new Color(1f, 0.6f, 0.3f), 6f, 0.7f);
            Glow(Root, At(28f, 9f), new Color(1f, 0.6f, 0.4f), 7f, 0.7f);
        }

        void Decorate(int seed)
        {
            for (int x = 2; x < Split; x++) for (int y = 3; y < 16; y++) area.Reserve(At(x, y)); // la salle de l'énigme reste dégagée
            area.Scatter(PackArt.Load("Decor/Stalagmite"), 5, true, 0.5f, seed);
            area.Scatter(PackArt.Load("Decor/PicsSombres"), 3, true, 0.6f, seed + 1);
        }

        void OpenDoor()
        {
            if (door == null) return;
            Destroy(door);
            door = null;
            AudioManager.Play(Sfx.Build);
            P.Say("La porte s'ouvre !", "Le mur s'enfonce dans le sol. Quelque chose remue dans la salle du fond…", 4f);
            StartCoroutine(kind == ZoneKind.Biome ? BiomeGuards() : Ambush());
        }

        IEnumerator Ambush()
        {
            while (P.Player != null && P.Player.transform.position.x < origin.x + Split + 2f) yield return null;
            AudioManager.Play(Sfx.YokaiDie);
            var red = new Color(1f, 0.6f, 0.6f);
            switch (Dungeon)
            {
                case 0: Foe(YokaiKind.Sanglier, At(24f, 6f), red, 3); Foe(YokaiKind.Sanglier, At(24f, 12f), red, 3); Foe(YokaiKind.Samourai, At(28f, 9f), red, 6); break;
                case 1: Foe(YokaiKind.Samourai, At(25f, 6f), red, 6); Foe(YokaiKind.Samourai, At(25f, 12f), red, 6); break;
                default:
                    Foe(YokaiKind.Sanglier, At(24f, 5f), red, 4); Foe(YokaiKind.Sanglier, At(24f, 13f), red, 4);
                    Foe(YokaiKind.Samourai, At(29f, 8f), new Color(0.75f, 0.4f, 1f), 20, 1.7f);
                    P.Say("Le maître de la tour", "Une armure immense se lève, entourée de flammes violettes !", 4f);
                    break;
            }
            onCleared = SpawnChest;
            if (guardians.Count == 0) SpawnChest();
        }

        void SpawnChest()
        {
            int i = Dungeon;
            AudioManager.Play(Sfx.Spirit);
            P.Toast("Les gardiens sont vaincus ! Un coffre apparaît.", 4f);
            var chest = area.AddChest(At(29f, 9f), p =>
            {
                bool first = (S.dungeonsDone & (1 << i)) == 0;
                if (!first && S.dungeonDay[i] == Life.LifeManager.Day)
                {
                    P.Toast("Le coffre est vide : il se remplit une fois par jour.", 4f);
                    return;
                }
                S.dungeonDay[i] = Life.LifeManager.Day;
                AudioManager.Play(Sfx.Coin);
                if (!first)
                {
                    p.Inventory.AddCoins(40 + 20 * i);
                    P.Give(ItemId.Cristal, 1);
                    P.Give(ItemId.Lingot, 1 + i);
                    Skills.AddXp(15);
                    P.Toast($"+{40 + 20 * i} pièces, +1 cristal, +{1 + i} lingot(s)", 4f);
                    return;
                }
                S.dungeonsDone |= 1 << i;
                p.Inventory.AddCoins(100 + 50 * i);
                P.Give(ItemId.Cristal, 2 + i);
                P.Give(ItemId.Lingot, 3);
                Collection.Find(Collection.DungeonRelic(i), false);
                Skills.AddXp(40);
                P.Say($"{DungeonNames[i]} : réussi !", $"+{100 + 50 * i} pièces, +{2 + i} cristaux d'esprit, +3 lingots, et un objet ancien pour le musée : {Collection.Name(Collection.DungeonRelic(i))} !\nLe coffre se remplira à nouveau demain.", 9f);
            });
            Glow(chest.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 2.5f, 1f);
        }

        // ------------------------------------------------------------------ 1. La mine : pousser les blocs sur les dalles

        class Block { public Transform t; public Vector2Int cell, start; }
        readonly List<Block> blocks = new List<Block>();
        readonly List<(Vector2Int cell, SpriteRenderer sr)> plates = new List<(Vector2Int, SpriteRenderer)>();

        static readonly Vector2Int[] Pillars = { new Vector2Int(5, 11), new Vector2Int(9, 12), new Vector2Int(12, 6) }; // ils obligent à faire un détour

        void BuildMine()
        {
            BuildDungeon("Mine abandonnée", "Grotte", new Color(0.32f, 0.28f, 0.28f), "« Trois pierres, trois dalles. Pousse, ne tire pas. Si tout se bloque, le levier remet chaque pierre à sa place. »");
            PushRoom(PlusArt.Block(), "Bloc de pierre", Rock);
            Decorate(61);
        }

        /// <summary>L'énigme des blocs, dans la salle de gauche (aussi dans l'épave et la pyramide).</summary>
        void PushRoom(Sprite blockSprite, string blockName, Sprite pillar)
        {
            foreach (var c in new[] { new Vector2Int(5, 13), new Vector2Int(9, 13), new Vector2Int(13, 6) })
                plates.Add((c, Put("Dalle", PlusArt.Plate(false), At(c.x + 0.5f, c.y), 0f, -50)));
            foreach (var c in new[] { new Vector2Int(5, 8), new Vector2Int(9, 10), new Vector2Int(10, 6) })
            {
                var sr = Put(blockName, blockSprite, At(c.x + 0.5f, c.y));
                P.Solid(sr.gameObject, 0.95f, 0.9f);
                var b = new Block { t = sr.transform, cell = c, start = c };
                blocks.Add(b);
                P.Prop(sr.gameObject, p => door == null ? null : "Pousser le bloc", p => Push(b, p));
            }
            foreach (var c in Pillars) Put("Pilier", pillar, At(c.x + 0.5f, c.y), 0.95f);
            var lever = Put("Levier", StoryWorld.Brazier(false), At(2f, 6f), 0.6f);
            P.Prop(lever.gameObject, p => door == null ? null : "Tirer le levier (remettre les blocs)", p =>
            {
                foreach (var b in blocks) { b.cell = b.start; b.t.position = At(b.cell.x + 0.5f, b.cell.y); }
                AudioManager.Play(Sfx.Stone);
                CheckPlates();
                return true;
            });
        }

        bool Push(Block b, PlayerInteractor p)
        {
            if (door == null) return false;
            Vector2 d = (Vector2)b.t.position + new Vector2(0f, 0.45f) - ((Vector2)p.transform.position + new Vector2(0f, 0.25f));
            var dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? 1 : -1);
            var to = b.cell + dir;
            bool free = to.x >= 2 && to.x <= Split - 3 && to.y >= 4 && to.y <= DH - 4;
            foreach (var o in blocks) if (o != b && o.cell == to) free = false;
            if (Array.IndexOf(Pillars, to) >= 0) free = false;
            if (!free) { P.Toast("Il ne bouge pas par là.", 1.5f); return true; }
            b.cell = to;
            StartCoroutine(Slide(b));
            AudioManager.Play(Sfx.Stone);
            CheckPlates();
            return true;
        }

        IEnumerator Slide(Block b)
        {
            Vector2 target = At(b.cell.x + 0.5f, b.cell.y);
            var cell = b.cell;
            while (b.t != null && b.cell == cell && Vector2.Distance(b.t.position, target) > 0.01f)
            {
                b.t.position = Vector2.MoveTowards(b.t.position, target, 6f * Time.deltaTime);
                yield return null;
            }
        }

        void CheckPlates()
        {
            int on = 0;
            foreach (var (cell, sr) in plates)
            {
                bool covered = blocks.Exists(b => b.cell == cell);
                sr.sprite = PlusArt.Plate(covered);
                if (covered) on++;
            }
            if (on == plates.Count) OpenDoor();
        }

        // ------------------------------------------------------------------ 2. Le temple : la mélodie des dalles

        readonly List<int> melody = new List<int>();
        int heard;
        bool playing;
        static readonly Vector2[] PlateSpots = { new Vector2(5.5f, 8f), new Vector2(12.5f, 8f), new Vector2(5.5f, 13f), new Vector2(12.5f, 13f) };

        void BuildTemple()
        {
            BuildDungeon("Temple englouti", "Grotte", new Color(0.2f, 0.32f, 0.4f), "« L'eau se souvient. Écoute la cloche, regarde les dalles s'éveiller, puis réveille-les dans le même ordre. »");
            MelodyRoom(GameArt.Building(BuildingId.Clochette), "Cloche engloutie", "Faire sonner la cloche (écouter la mélodie)", 5);
            Decorate(71);
        }

        /// <summary>L'énigme de la mélodie : écouter, puis réveiller les dalles dans le même ordre (aussi dans la grotte de glace et la hutte noyée).</summary>
        void MelodyRoom(Sprite bellSprite, string bellName, string bellHint, int notes)
        {
            for (int i = 0; i < PlateSpots.Length; i++)
            {
                int index = i;
                var sr = Put("Dalle", PlusArt.Plate(false), At(PlateSpots[i].x, PlateSpots[i].y), 0f, -50);
                P.Prop(sr.gameObject, p => door == null ? null : "Réveiller la dalle", p => { Step(index); return true; }, 0.6f);
                plates.Add((new Vector2Int(i, 0), sr));
            }
            melody.Clear();
            for (int i = 0; i < notes; i++)
            {
                int n;
                do n = UnityEngine.Random.Range(0, 4); while (i > 0 && n == melody[i - 1]);
                melody.Add(n);
            }
            heard = -1;
            playing = false;
            var bell = Put(bellName, bellSprite, At(9f, 10.5f), 0.8f);
            P.Prop(bell.gameObject, p => door == null ? null : bellHint, p => { if (!playing) StartCoroutine(PlayMelody()); return true; });
        }

        IEnumerator PlayMelody()
        {
            playing = true;
            AudioManager.Play(Sfx.Coin);
            yield return new WaitForSeconds(0.6f);
            foreach (int n in melody)
            {
                yield return Flash(n, 0.45f);
                yield return new WaitForSeconds(0.2f);
            }
            playing = false;
            heard = 0;
            P.Toast("À toi ! Réveille les dalles dans le même ordre.", 3f);
        }

        IEnumerator Flash(int n, float seconds)
        {
            if (n >= plates.Count) yield break;
            var sr = plates[n].sr;
            sr.sprite = PlusArt.Plate(true);
            AudioManager.Play(Sfx.Pickup);
            yield return new WaitForSeconds(seconds);
            if (sr != null && door != null) sr.sprite = PlusArt.Plate(false);
        }

        void Step(int n)
        {
            if (playing || door == null) return;
            if (heard < 0) { P.Toast("Sonne d'abord la cloche pour entendre la mélodie.", 3f); return; }
            StartCoroutine(Flash(n, 0.3f));
            if (melody[heard] != n)
            {
                heard = 0;
                AudioManager.Play(Sfx.Hurt);
                P.Toast("Ce n'était pas la bonne dalle… On recommence au début (ou sonne la cloche pour réécouter).", 3f);
                return;
            }
            if (++heard >= melody.Count) OpenDoor();
        }

        // ------------------------------------------------------------------ 3. La tour : allumer toutes les lanternes

        readonly List<(SpriteRenderer sr, Light2D light)> lanterns = new List<(SpriteRenderer, Light2D)>();
        bool[] lit = new bool[5];

        void BuildTower()
        {
            BuildDungeon("Tour des yokai", "Grotte", new Color(0.28f, 0.2f, 0.34f), "« Cinq flammes en cercle. Toucher l'une réveille aussi ses deux voisines… ou les endort. Que toutes brillent ! »");
            RingRoom(PlusArt.Lantern, "Lanterne de pierre", "Toucher la lanterne", new Color(1f, 0.8f, 0.4f));
            Decorate(81);
        }

        Func<bool, Sprite> ringLook = PlusArt.Lantern;

        /// <summary>L'énigme des cinq flammes en cercle (aussi dans le sanctuaire rouge et la forge éteinte).</summary>
        void RingRoom(Func<bool, Sprite> look, string name, string hint, Color flame)
        {
            ringLook = look;
            lit = new bool[5];
            // On part de lanternes allumées et on en touche au hasard : il y a toujours une solution
            for (int i = 0; i < 5; i++) lit[i] = true;
            while (Array.TrueForAll(lit, b => b))
                for (int i = 0; i < 5; i++) if (UnityEngine.Random.value < 0.5f) Toggle(i);
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                float a = Mathf.PI / 2f + i * Mathf.PI * 2f / 5f;
                var sr = Put(name, look(lit[i]), At(9f + Mathf.Cos(a) * 4f, 9.5f + Mathf.Sin(a) * 3.6f), 0.7f);
                lanterns.Add((sr, Glow(sr.transform, new Vector3(0f, 0.8f, 0f), flame, 3f, 1f)));
                P.Prop(sr.gameObject, p => door == null ? null : hint, p =>
                {
                    Toggle(index);
                    AudioManager.Play(Sfx.Spirit);
                    ShowLanterns();
                    if (Array.TrueForAll(lit, b => b)) OpenDoor();
                    return true;
                });
            }
            ShowLanterns();
        }

        void Toggle(int i) { foreach (int k in new[] { (i + 4) % 5, i, (i + 1) % 5 }) lit[k] = !lit[k]; }

        void ShowLanterns()
        {
            for (int i = 0; i < lanterns.Count; i++) { lanterns[i].sr.sprite = ringLook(lit[i]); lanterns[i].light.enabled = lit[i]; }
        }

        // ------------------------------------------------------------------ Le sommet gelé (la fin de l'histoire de Rimuru)

        void BuildSummit()
        {
            area = new RealmArea("Sommet gelé", origin, 22, 18, "Neige", new Color(0.82f, 0.9f, 0.97f));
            var exit = Put("Sentier", PlusArt.Door("8fb4d0"), At(3f, 1.2f), 2f);
            P.Prop(exit.gameObject, p => "Redescendre au village", p => { ExitToVillage(); return true; });
            area.Reserve(At(11f, 3f));
            area.Reserve(At(11f, 12f));
            area.Scatter(Rock, 6, true, 0.6f, 91);
            StartCoroutine(FinalFight());
        }

        IEnumerator FinalFight()
        {
            yield return new WaitForSeconds(1f);
            P.Say("Rimuru", "« C'est elle… L'Ombre du Givre. C'est elle qui a amené la tempête. Cette fois, je ne fuis pas. Ensemble ! »", 6f);
            yield return new WaitForSeconds(2.5f);
            AudioManager.Play(Sfx.YokaiDie);
            var boss = Foe(YokaiKind.Samourai, At(11f, 12f), new Color(0.5f, 0.8f, 1f), 36, 2f);
            onCleared = () => RimuruStory.Finish();
            bool second = false;
            while (boss != null && boss.Alive)
            {
                yield return new WaitForSeconds(3.2f);
                if (boss == null || !boss.Alive || P.Player == null) break;
                // Une onde de glace : il faut s'écarter avant qu'elle éclate
                Vector2 at = P.Player.transform.position;
                var ring = P.Game.CreateSprite("Onde de glace", PlusArt.Ring(), at + new Vector2(0f, 0.3f), Root, -40, lit: false);
                ring.color = new Color(0.4f, 0.8f, 1f, 0.6f);
                ring.transform.localScale = Vector3.one * 1.1f;
                yield return new WaitForSeconds(0.9f);
                if (ring != null) Destroy(ring.gameObject);
                Weapons.Wave(at, 1.7f, new Color(0.6f, 0.9f, 1f), 0.35f);
                if (P.Player != null && Vector2.Distance(P.Player.transform.position, at) < 1.6f) P.Player.GetComponent<PlayerHealth>()?.Hurt(3, at);
                if (!second && boss != null && boss.hp < 18)
                {
                    second = true;
                    P.Toast("L'Ombre appelle ses sbires !", 3f);
                    Foe(YokaiKind.Sanglier, At(6f, 11f), new Color(0.6f, 0.85f, 1f), 3);
                    Foe(YokaiKind.Sanglier, At(16f, 11f), new Color(0.6f, 0.85f, 1f), 3);
                }
            }
        }
    }
}
