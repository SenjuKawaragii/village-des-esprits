using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Player;
using Village.Plus;
using Village.Save;
using Village.UI;

namespace Village.Realms
{
    /// <summary>
    /// Les autres mondes. On y va avec Yoru le passeur (près de la place), avec son sifflet (touche G),
    /// ou par le Transporteur une fois réveillé. On arrive au carrefour des portails :
    /// - la montagne : neige, refuge, forge, source chaude, filons, et Ryūzan, le dragon yokai, au sommet ;
    /// - Néo-Kaze, la ville du futur : habitants, boutiques, voitures volantes, chantiers, et Titan-9, l'oni de fer ;
    /// - la mer d'en bas : sable, coraux, épave, une maison-coquillage, et Umibōzu, le géant, dans la fosse ;
    /// - la mine : cinq étages à creuser, et Ōmukade tout en bas (dans Mine.cs) ;
    /// - le volcan : la lave, la forge ancienne, et Wanyūdō dans le cratère (dans Volcano.cs) ;
    /// - la tour sans fin : cinquante étages (dans Tower.cs) ; l'arène des dresseurs (dans Arena.cs) ;
    /// - les donjons : quatre salles (combat, énigme, gardien, grand ennemi), trois lieux, trois difficultés ;
    /// - le monde sauvage : la forêt où vivent des créatures à capturer ;
    /// - la faille, à la toute fin de l'histoire : Orochi, le dévoreur de mondes.
    /// Tout est construit dans la même scène, loin du village. Pendant ce temps, le temps du village est arrêté.
    /// Solo seulement pour l'instant (bloqué en coop).
    /// </summary>
    public partial class RealmManager : MonoBehaviour
    {
        public static RealmManager Instance { get; private set; }

        /// <summary>Les autres mondes sont ouverts (depuis le 16/12/2026).</summary>
        public static bool Enabled = true;

        public enum Place { Village, Hub, Wild, Mountain, City, Dungeon, Rift, Sea, Mine, Volcano, Tower, Arena }
        public Place Where { get; private set; } = Place.Village;
        public static bool InRealm => Instance != null && Instance.Where != Place.Village;
        /// <summary>Où l'on était au village avant de partir (c'est là qu'on revient, et ce qui est sauvegardé).</summary>
        public static Vector2 ReturnPosition => Instance != null ? Instance.returnPos : Vector2.zero;
        /// <summary>La zone où l'on est (pour ranger ce qu'on y crée).</summary>
        public static Transform Root => Instance != null && Instance.area != null ? Instance.area.root : null;

        static readonly Vector2 Origin = new Vector2(1000f, 0f);

        /// <summary>Le coin en bas à gauche du monde où l'on est, et son portail de retour.</summary>
        public static Vector2 AreaOrigin => Instance != null && Instance.area != null ? Instance.area.origin : Vector2.zero;
        public static Vector2? BackAt { get; private set; }

        /// <summary>Le nom du monde où l'on est, comme dans SideQuests.Givers.</summary>
        public static string WorldName => Instance != null && Instance.Where == Place.Mine && Instance.mineFloor > 0 ? "fond de la mine" : NameOf(Instance != null ? Instance.Where : Place.Village);
        public static string NameOf(Place p) => p == Place.Hub ? "carrefour" : p == Place.Wild ? "sauvage" : p == Place.Mountain ? "montagne" : p == Place.City ? "ville" : p == Place.Dungeon ? "donjon" : p == Place.Rift ? "faille" : p == Place.Sea ? "mer" : p == Place.Mine ? "mine" : p == Place.Volcano ? "volcan" : p == Place.Tower ? "tour" : p == Place.Arena ? "arene" : "village";

        /// <summary>Où est la grille d'un monde, au carrefour (en cases).</summary>
        public static Vector2 GateOf(Place p) => p == Place.Mountain ? new Vector2(5.2f, 10.2f) : p == Place.City ? new Vector2(9.1f, 11.9f) : p == Place.Sea ? new Vector2(13f, 12.6f) : p == Place.Mine ? new Vector2(4.8f, 5.2f) : p == Place.Dungeon ? new Vector2(16.9f, 11.9f) : p == Place.Wild ? new Vector2(20.8f, 10.2f) : p == Place.Rift ? new Vector2(13f, 8.6f) : p == Place.Volcano ? new Vector2(21.2f, 5.2f) : p == Place.Tower ? new Vector2(8.6f, 8f) : p == Place.Arena ? new Vector2(17.8f, 8f) : new Vector2(13f, 2.9f);

        Vector2 returnPos;
        Rect villageBounds;
        CameraFollow2D cam;
        RealmArea area;

        // ------------------------------------------------------------------ Démarrage automatique

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Create();

        static void Create()
        {
            if (Instance != null || VillageGame.Instance == null) return;
            var go = new GameObject("Autres mondes");
            go.AddComponent<RealmManager>();
            go.AddComponent<CreatureCollection>();
            go.AddComponent<TeamUI>();
        }

        void Awake()
        {
            Instance = this;
            DayNightCycle.Frozen = false;
            RealmCreature.Defeated += OnDefeated;
        }

        void OnDestroy()
        {
            RealmCreature.Defeated -= OnDefeated;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            cam = FindFirstObjectByType<CameraFollow2D>();
            if (cam != null) villageBounds = cam.bounds;
        }

        static PlayerInteractor Player => P.Player;

        // ------------------------------------------------------------------ Le sifflet (touche G)

        /// <summary>On a de quoi voyager : le sifflet de Yoru, ou le Transporteur réveillé.</summary>
        public static bool CanTravel => P.S.ferrymanMet || Story.StoryManager.State.transporterAwake;

        void Update()
        {
            if (!P.Started) return;
            if (Enabled && P.Pressed("g") && !VillageGame.UIBlocking) Whistle();
            switch (Where)
            {
                case Place.Wild: case Place.Mountain: case Place.City: case Place.Sea: case Place.Mine: case Place.Volcano: Populate(); break;
                case Place.Tower: TickTower(); break;
                case Place.Arena: TickArena(); break;
                case Place.Dungeon: TickDungeon(); break;
            }
        }

        /// <summary>Village → carrefour, carrefour → village, monde → carrefour.</summary>
        public void Whistle()
        {
            if (VillageGame.UIBlocking) return;
            if (Where == Place.Hub) { ReturnToVillage(); return; }
            if (Where == Place.Village)
            {
                if (!P.Outside) return;
                if (!CanTravel) { P.Toast("Pour voyager, trouve Yoru le passeur, à l'est de la place.", 4f); return; }
            }
            else if (Where == Place.Dungeon && !dungeonDone) P.Toast("Donjon abandonné.", 3f);
            else if (Where == Place.Tower && !towerDone) P.Toast("Tu redescends de la tour.", 3f);
            else if (Duel) P.Toast("Combat abandonné.", 3f);
            GoToHub();
        }

        bool CanLeaveVillage(out string why)
        {
            why = null;
            if (Network.NetSession.Active) why = "Les autres mondes ne sont pas encore disponibles en coop (bientôt !).";
            else if (!P.Outside) why = "Sors d'abord au grand air.";
            else if (BuildMode.Instance != null && BuildMode.Instance.HasSelection) why = "Termine d'abord ta construction.";
            return why == null;
        }

        // ------------------------------------------------------------------ Voyages

        /// <summary>Quitte le village (ou le monde d'avant) et prépare l'arrivée. Faux = impossible de partir.</summary>
        bool Depart()
        {
            if (Where == Place.Village)
            {
                if (!CanLeaveVillage(out var why)) { P.Toast(why, 4f); return false; }
                returnPos = Player.transform.position;
            }
            ShopUI.Instance?.Close();
            ClearArea();
            nextSpawn = Time.time + 3f;
            hostileHp = 1.2f;
            hostileDmg = 1f;
            return true;
        }

        void Arrive(Place place, Vector2 start, Color light, float intensity)
        {
            Where = place;
            DayNightCycle.Frozen = true;
            DayNightCycle.Instance?.SetFrozenLight(light, intensity);
            P.Teleport(start);
            if (cam != null)
            {
                cam.bounds = area.Bounds;
                cam.useBounds = true;
                cam.Snap();
            }
            Player.GetComponent<PlayerHealth>()?.Protect(2f);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst(start + new Vector2(0f, 0.8f), new[] { new Color(0.6f, 0.9f, 1f), new Color(0.85f, 0.6f, 1f), Color.white }, 26, 5f, 0.9f);
            Contracts.Arrived(place, area);
        }

        /// <summary>La première visite d'un monde. Renvoie vrai si c'est la première.</summary>
        static bool Discover(int world)
        {
            bool first = (P.S.worldsSeen & (1 << world)) == 0;
            P.S.worldsSeen |= 1 << world;
            if (first) Skills.AddXp(25);
            SideQuests.Visited(world);
            return first;
        }

        public void ReturnToVillage()
        {
            if (Where == Place.Village) return;
            ShopUI.Instance?.Close();
            ForceLeave();
            P.Teleport(returnPos);
            AudioManager.Play(Sfx.Spirit);
        }

        /// <summary>Le joueur s'évanouit dans un monde : on le ramène au village (PlayerHealth le replace ensuite).</summary>
        public void OnPlayerFainted() => ForceLeave();

        /// <summary>Ferme le monde où l'on est (évanouissement, chargement d'une partie).</summary>
        public static void ForceLeave()
        {
            if (Instance == null || Instance.Where == Place.Village) return;
            Instance.ClearArea();
            Instance.Where = Place.Village;
            DayNightCycle.Frozen = false;
            DayNightCycle.Instance?.RefreshLight();
            if (Instance.cam != null) Instance.cam.bounds = Instance.villageBounds;
        }

        void ClearArea()
        {
            StopAllCoroutines();
            throwing = false;
            if (area != null) area.Destroy();
            area = null;
            boss = null;
            rival = null;
            rivalOut = null;
            BackAt = null;
            foreach (var f in new List<SpiritFlame>(SpiritFlame.All)) if (f != null) Destroy(f.gameObject);
            foreach (var c in new List<RealmCreature>(RealmCreature.All))
                if (c != null && c.mode != CreatureMode.Companion && c.mode != CreatureMode.Helper) Destroy(c.gameObject);
        }

        /// <summary>Un endroit libre autour d'un point, dans la zone où l'on est.</summary>
        public bool Spot(Vector2 around, float radius, out Vector2 at)
        {
            at = around;
            if (area == null) return false;
            for (int i = 0; i < 24; i++)
            {
                at = around + Random.insideUnitCircle * (radius + i * 0.1f);
                if (!area.Bounds.Contains(at + new Vector2(0f, 1f)) || at.y < area.origin.y + 1f) continue;
                if (Physics2D.OverlapCircle(at + new Vector2(0f, 0.2f), 0.4f) == null) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Le carrefour des portails

        public void GoToHub()
        {
            if (!Depart()) return;
            area = new RealmArea("Carrefour des portails", Origin, RealmArt.HubGround(), RealmArt.HubW, RealmArt.HubH, 3f);
            Vector2 o = area.origin;
            area.AddGate(o + GateOf(Place.Mountain), "La montagne", "1f5a9a", "5ab8f0", "d8f6ff", p => { GoToMountain(); return true; });
            area.AddGate(o + GateOf(Place.City), "Néo-Kaze, la ville du futur", "8a1a6a", "ff5ac8", "ffd8f4", p => { GoToCity(); return true; });
            area.AddGate(o + GateOf(Place.Sea), "La mer d'en bas", "0a4a6a", "2ab8c8", "c8fff4", p => { GoToSea(); return true; });
            area.AddGate(o + GateOf(Place.Dungeon), "Les donjons", "3a1a7a", "8a4af0", "e0c0ff", p => { OpenDungeons(); return true; });
            area.AddGate(o + GateOf(Place.Wild), "Le monde sauvage", "1a6a3a", "4ad07a", "d0ffd8", p => { GoToWild(); return true; });
            area.AddGate(o + GateOf(Place.Mine), "La mine", "5a2e10", "e8923a", "ffe4a8", p => { OpenMine(); return true; });
            area.AddGate(o + GateOf(Place.Volcano), "Le volcan", "5a1410", "ff5a24", "ffe48a", p => { GoToVolcano(); return true; });
            area.AddGate(o + GateOf(Place.Tower), "La tour sans fin", "2a3a5a", "9ab4d8", "ffffff", p => { OpenTower(); return true; });
            area.AddGate(o + GateOf(Place.Arena), "L'arène", "6a4a10", "f0b838", "fff4c0", p => { GoToArena(); return true; });
            if (Story.StoryManager.RiftOpen) area.AddGate(o + new Vector2(13f, 8.6f), "La faille", "3a0a3a", "e03ad0", "ffd0f8", p => { GoToRift(); return true; });
            area.AddPortal(o + new Vector2(13f, 2.9f), "Retour au village", new Color(0.5f, 0.75f, 1f), p => { ReturnToVillage(); return true; });
            foreach (float x in new[] { 9f, 17.4f }) area.Place(PackArt.Load("Decor/StatueCristal") ?? RealmArt.Stone(1, true), o + new Vector2(x, 4.2f), 0.8f);
            SideQuests.Populate("carrefour", area.root, o);
            Arrive(Place.Hub, o + new Vector2(13f, 5f), new Color(0.75f, 0.72f, 1f), 0.95f);
            if (Discover(0)) P.Say("Le carrefour des portails", "Une île de pierre, au milieu des étoiles. Neuf grands portails tournent en silence : la montagne, la ville du futur, la mer d'en bas, les donjons, le monde sauvage, la mine, le volcan, la tour sans fin et l'arène. (G : retour au village)", 9f);
        }

        // ------------------------------------------------------------------ La faille (fin de l'histoire)

        void GoToRift()
        {
            if (!Depart()) return;
            area = new RealmArea("La faille", Origin, RealmArt.RiftGround(), RealmArt.RiftW, RealmArt.RiftH, 3.4f);
            Vector2 o = area.origin, start = o + new Vector2(18f, 4.6f);
            BackPortal(start + new Vector2(-3f, 0f));
            // Des morceaux de chaque monde, au bord
            area.Place(RealmArt.SnowPine(0), o + new Vector2(8f, 20f), 0.9f);
            area.Place(RealmArt.SnowPine(1), o + new Vector2(11f, 22.4f), 0.9f);
            area.Place(RealmArt.NeonTree(), o + new Vector2(7f, 9f), 0.9f);
            area.Place(RealmArt.StreetLamp(), o + new Vector2(10f, 6.6f), 0.4f);
            area.Place(RealmArt.Pillar(2), o + new Vector2(28f, 8f), 1f);
            area.Place(RealmArt.Stone(3, true), o + new Vector2(25.4f, 6.4f), 1.1f);
            if (PackArt.Load("Decor/ArbreRond") != null) area.Place(PackArt.Load("Decor/ArbreRond"), o + new Vector2(28f, 20f), 0.9f);
            foreach (var p in new[] { new Vector2(9f, 14f), new Vector2(27f, 14f), new Vector2(18f, 22f), new Vector2(18f, 14f) }) area.Glow(o + p, new Color(1f, 0.4f, 0.9f), 5f);
            Arrive(Place.Rift, start, new Color(0.85f, 0.6f, 0.95f), 0.8f);
            StartCoroutine(RiftBoss(o + new Vector2(18f, 15.5f)));
        }

        IEnumerator RiftBoss(Vector2 at)
        {
            P.Say("La faille", "Des morceaux de tous les mondes flottent autour de toi : un bout de neige, une enseigne, un arbre de ton village. Et au milieu, quelque chose respire.", 5f);
            yield return new WaitForSeconds(5f);
            while (VillageGame.UIBlocking) yield return null;
            boss = SpawnBoss(5, at, 1f, 1f);
            P.Say(boss.info.name, "« NEUF PORTAILS. NEUF REPAS. ET TOI, PETIT GARDIEN, TU SERAS LE DERNIER. »", 5f);
            Story.StoryManager.Instance?.RiftAllies();
        }

        // ------------------------------------------------------------------ Le monde sauvage

        void GoToWild()
        {
            if (!Depart()) return;
            area = new RealmArea("Monde sauvage", Origin, 44, 30, "Foret", new Color(0.55f, 0.7f, 0.25f));
            Vector2 start = area.origin + new Vector2(22f, 2f);
            area.Reserve(start);
            BackPortal(start + new Vector2(-3f, 0f));
            area.Scatter(PackArt.Load("Decor/ArbreRond"), 16, true, 0.55f);
            area.Scatter(PackArt.Load("Decor/Sapin"), 12, true, 0.55f);
            area.Scatter(PackArt.Has ? PackArt.Instance.rocher : null, 6, true, 0.6f);
            area.Scatter(PackArt.Load("Decor/Fleur"), 30, false);
            wildWorld = "foret"; maxWild = 9; maxHostile = 2; hostileZone = null;
            Arrive(Place.Wild, start, new Color(1f, 0.97f, 0.9f), 1f);
            for (int i = 0; i < 5; i++) SpawnWild(arrival: true);
            bool first = Discover(1);
            if (!GiftTalismans() && first) P.Say("Le monde sauvage", "Une forêt sans chemin, où vivent des créatures à capturer. (G : retour au carrefour)", 6f);
        }

        void BackPortal(Vector2 at)
        {
            BackAt = at;
            area.AddPortal(at, "Retour au carrefour", new Color(0.5f, 0.75f, 1f), p => { GoToHub(); return true; });
        }

        /// <summary>La première fois : cinq talismans, et le mode d'emploi.</summary>
        static bool GiftTalismans()
        {
            if (CreatureCollection.Data.talismanGift) return false;
            CreatureCollection.Data.talismanGift = true;
            P.Give(ItemId.Talisman, 5);
            P.Say("Des créatures sauvages !", "Voici 5 talismans ofuda. Frappe une créature jusqu'à ce qu'elle soit épuisée, choisis le talisman dans ta barre d'objets, puis appuie sur Action pour le lancer. On en fabrique d'autres à l'établi.", 11f);
            return true;
        }

        // ------------------------------------------------------------------ La montagne

        void GoToMountain()
        {
            if (!Depart()) return;
            area = new RealmArea("La montagne", Origin, RealmArt.MountainGround(), RealmArt.MountW, RealmArt.MountH);
            Vector2 o = area.origin, start = o + RealmArt.Trail[0] + new Vector2(0f, 1.2f);

            // Rien ne pousse sur le sentier, le lac et le sommet
            for (int i = 0; i < RealmArt.Trail.Length - 1; i++)
                for (float t = 0f; t < 1f; t += 0.12f) area.Reserve(o + Vector2.Lerp(RealmArt.Trail[i], RealmArt.Trail[i + 1], t));
            for (float x = -8f; x <= 8f; x += 2f) for (float y = -4f; y <= 4f; y += 2f) area.Reserve(o + RealmArt.Lake + new Vector2(x, y));
            for (float x = -11f; x <= 11f; x += 2f) for (float y = -6f; y <= 6f; y += 2f) area.Reserve(o + RealmArt.Peak + new Vector2(x, y));
            for (float x = 5f; x <= 20f; x += 1.8f) for (float y = 7f; y <= 19f; y += 1.8f) area.Reserve(o + new Vector2(x, y));

            BackPortal(start + new Vector2(-3f, 0f));
            area.PlaceSolid(RealmArt.Cabin(false), o + new Vector2(9.5f, 15.4f), 3.7f, 1.8f);
            area.PlaceSolid(RealmArt.Cabin(true), o + new Vector2(15.2f, 16.4f), 3.7f, 1.8f);
            area.Glow(o + new Vector2(9.5f, 16f), new Color(1f, 0.75f, 0.4f), 3.5f);
            area.Glow(o + new Vector2(15.2f, 17f), new Color(1f, 0.55f, 0.3f), 3.5f);
            var spring = area.Flat(RealmArt.HotSpring(), o + new Vector2(8f, 9.4f));
            spring.gameObject.AddComponent<HotSpring>();

            area.Reserve(o + new Vector2(37f, 21.5f)); // Sōgen, près du lac
            area.Scatter(RealmArt.SnowPine(0), 34, true, 0.4f);
            area.Scatter(RealmArt.SnowPine(1), 26, true, 0.4f);
            area.Scatter(RealmArt.SnowRock(0), 10, true, 0.85f);
            area.Scatter(RealmArt.SnowRock(1), 10, true, 0.85f);
            for (int i = 0; i < 7; i++) area.AddNode(0, ItemId.GlaceEternelle, "montagne" + i, i < 3 ? (Vector2?)(o + RealmArt.Lake + new Vector2(-6f + i * 6f, i == 1 ? 4.4f : 3.2f)) : null);
            for (int i = 7; i < 13; i++) area.AddNode(1, ItemId.FerCeleste, "montagne" + i, null);

            AddAltar(0, o + RealmArt.Peak + new Vector2(0f, 4.6f), 3, o + RealmArt.Peak + new Vector2(0f, 1f));
            SideQuests.Populate("montagne", area.root, o);
            area.root.gameObject.AddComponent<RealmWeather>().city = false;

            wildWorld = "montagne"; maxWild = 8; maxHostile = 4;
            hostileZone = new Rect(o.x + 3f, o.y + 21f, RealmArt.MountW - 6f, 14f);
            Arrive(Place.Mountain, start, new Color(0.9f, 0.95f, 1f), 1f);
            for (int i = 0; i < 5; i++) SpawnWild(arrival: true);
            if (Discover(2)) P.Say("La montagne", "L'air pique, la neige craque sous tes pas. Un refuge fume à l'ouest, un lac gelé brille à l'est. Tout en haut, la pierre est noire : quelque chose a fait fondre la neige.\n(G : retour au carrefour)", 9f);
            else GiftTalismans();
        }

        // ------------------------------------------------------------------ La ville

        void GoToCity()
        {
            if (!Depart()) return;
            area = new RealmArea("Néo-Kaze", Origin, RealmArt.CityGround(), RealmArt.CityW, RealmArt.CityH);
            Vector2 o = area.origin, start = o + new Vector2(32f, 2.2f);
            BackPortal(o + new Vector2(29.2f, 1.2f));

            // Les immeubles : numéro de couleur, largeur en cases, étages, position
            foreach (var (kind, w, floors, x, y) in new[]
            {
                (0, 5, 4, 5f, 13.2f), (1, 5, 5, 17.6f, 13.2f), (2, 4, 4, 23f, 13.2f), (3, 4, 3, 28f, 13.2f),
                (3, 4, 4, 37f, 13.2f), (2, 5, 6, 42.4f, 13.2f), (0, 4, 5, 47.6f, 13.2f),
                (1, 5, 6, 5f, 30.2f), (2, 5, 2, 18.2f, 38f), (0, 5, 2, 25.8f, 38f),
                (2, 5, 1, 5f, 2f), (3, 5, 1, 17.4f, 2f), (1, 4, 1, 23f, 2f), (0, 5, 1, 39f, 2f), (1, 5, 1, 45.6f, 2f),
            })
            {
                var sprite = RealmArt.Tower(kind, w, floors);
                area.PlaceSolid(sprite, o + new Vector2(x, y), w - 0.1f, sprite.rect.height / 16f - 1.4f);
                area.Glow(o + new Vector2(x, y + 0.6f), kind == 0 ? new Color(0.3f, 0.95f, 1f) : kind == 1 ? new Color(1f, 0.4f, 0.8f) : kind == 2 ? new Color(1f, 0.85f, 0.4f) : new Color(0.5f, 0.95f, 0.55f), 3.6f);
            }
            foreach (var (kind, x, y) in new[] { (0, 17.6f, 15.6f), (1, 23f, 15.6f), (2, 28f, 15.6f), (3, 37f, 15.6f), (4, 18.2f, 40.4f) })
                area.Flat(RealmArt.Sign(kind), o + new Vector2(x, y), 20).gameObject.AddComponent<NeonBlink>();

            foreach (float x in new[] { 8f, 14.4f, 25.6f, 40f, 45.2f, 50f }) { area.Place(RealmArt.StreetLamp(), o + new Vector2(x, 12.65f), 0.4f); area.Glow(o + new Vector2(x, 13f), new Color(0.6f, 0.9f, 1f), 2.6f); }
            foreach (float x in new[] { 8f, 15.8f, 22f, 28.4f }) { area.Place(RealmArt.StreetLamp(), o + new Vector2(x, 29.7f), 0.4f); area.Glow(o + new Vector2(x, 30f), new Color(1f, 0.6f, 0.9f), 2.6f); }
            foreach (var p in new[] { new Vector2(17f, 33f), new Vector2(27f, 33f), new Vector2(17f, 36f), new Vector2(27f, 36f) }) area.Place(RealmArt.NeonTree(), o + p, 0.9f);
            foreach (var p in new[] { new Vector2(20.2f, 13f), new Vector2(34.8f, 13f), new Vector2(22f, 37.4f) })
            {
                var sr = area.Place(RealmArt.Machine(0), o + p, 1f);
                P.Prop(sr.gameObject, _ => "Distributeur de soda (3 pièces)", Soda);
            }
            foreach (var p in new[] { new Vector2(56f, 5f), new Vector2(61f, 14f), new Vector2(58f, 22f), new Vector2(62f, 31f), new Vector2(36.5f, 42f), new Vector2(48f, 41f), new Vector2(57f, 17f) }) area.Place(RealmArt.Machine(1), o + p, 1f);

            // Les filons : surtout dans les chantiers
            var nodes = new[] { new Vector2(57f, 3f), new Vector2(61.5f, 6f), new Vector2(60f, 18f), new Vector2(56f, 23f), new Vector2(61f, 33f), new Vector2(57f, 41f), new Vector2(36.5f, 31.4f), new Vector2(48.4f, 32f), new Vector2(2f, 22f), new Vector2(29f, 22.4f) };
            for (int i = 0; i < nodes.Length; i++) area.AddNode(i % 2 == 0 ? 2 : 3, i % 2 == 0 ? ItemId.Circuit : ItemId.CelluleEnergie, "ville" + i, o + nodes[i]);
            AddAltar(1, o + new Vector2(42.5f, 41.4f), 4, o + new Vector2(42.5f, 37f));

            // La vie : passants, voitures, drones
            var walks = new[] { 7.9f, 12f, 24.9f, 29f };
            for (int i = 0; i < 12; i++)
            {
                float y = walks[i % 4] + (i / 4 - 1) * 0.25f;
                float from = i % 3 == 0 ? 14f : i % 3 == 1 ? 1.5f : 34f, to = i % 3 == 0 ? 30f : i % 3 == 1 ? 10f : 50f;
                SideQuests.Citizen(i, area.root, o + new Vector2(from, y), o + new Vector2(to, y));
            }
            for (int i = 0; i < 6; i++) area.AddCar(i, o.y + (i % 2 == 0 ? 10f : 27f) + (i < 3 ? 0.35f : -1.1f), i < 3 ? 1 : -1);
            for (int i = 0; i < 5; i++) area.AddDrone(o + new Vector2(10f + i * 10f, 18f + i % 2 * 14f));
            SideQuests.Populate("ville", area.root, o);
            area.root.gameObject.AddComponent<RealmWeather>().city = true;

            wildWorld = "ville"; maxWild = 7; maxHostile = 5;
            hostileZone = new Rect(o.x + 54.5f, o.y + 1.5f, 8.5f, 41f);
            Arrive(Place.City, start, new Color(0.62f, 0.62f, 1f), 0.85f);
            for (int i = 0; i < 5; i++) SpawnWild(arrival: true);
            if (Discover(3)) P.Say("Néo-Kaze", "Des tours de verre, des voitures qui flottent, une pluie bleue qui ne mouille pas. Ici, la nuit ne finit jamais, et la ville ne dort pas.\nLes boutiques sont au nord de la première rue. (G : retour au carrefour)", 9f);
            else GiftTalismans();
        }

        // ------------------------------------------------------------------ La mer

        void GoToSea()
        {
            if (!Depart()) return;
            area = new RealmArea("La mer d'en bas", Origin, SeaArt.Ground(), SeaArt.W, SeaArt.Height);
            Vector2 o = area.origin, start = o + SeaArt.Trail[0] + new Vector2(0f, 1.2f);

            // Rien ne pousse sur le chemin, dans la fosse, ni devant la maison et l'épave
            void Road(Vector2 a, Vector2 b) { for (float t = 0f; t <= 1f; t += 0.1f) area.Reserve(o + Vector2.Lerp(a, b, t)); }
            for (int i = 0; i < SeaArt.Trail.Length - 1; i++) Road(SeaArt.Trail[i], SeaArt.Trail[i + 1]);
            Road(SeaArt.Trail[2], SeaArt.Home);
            Road(SeaArt.Trail[3], SeaArt.Wreck + new Vector2(-4f, -1.5f));
            for (float x = -11f; x <= 11f; x += 2f) for (float y = -6f; y <= 6f; y += 2f) area.Reserve(o + SeaArt.Trench + new Vector2(x, y));
            for (float x = -4f; x <= 4f; x += 2f) for (float y = -2f; y <= 2f; y += 2f) { area.Reserve(o + SeaArt.Home + new Vector2(x, y)); area.Reserve(o + SeaArt.Wreck + new Vector2(x, y - 1f)); }
            foreach (var g in SideQuests.Givers) if (g.world == "mer") area.Reserve(o + g.spot);

            BackPortal(start + new Vector2(-3f, 0f));
            area.PlaceSolid(SeaArt.ShellHouse(), o + new Vector2(12f, 16f), 4.4f, 1.8f);
            area.Glow(o + new Vector2(13.6f, 17.2f), new Color(1f, 0.82f, 0.5f), 3.6f);
            area.PlaceSolid(SeaArt.Ship(), o + SeaArt.Wreck, 6f, 1.6f);
            area.Glow(o + SeaArt.Wreck + new Vector2(0.6f, 0.8f), new Color(1f, 0.85f, 0.4f), 2.6f);

            // Le torii englouti : on passe entre ses deux pieds
            var torii = VillageGame.Instance.CreateSprite("Torii englouti", SeaArt.Torii(), o + new Vector2(28f, 28.4f), area.root);
            foreach (float side in new[] { -1.55f, 1.55f })
            {
                var foot = torii.gameObject.AddComponent<BoxCollider2D>();
                foot.size = new Vector2(0.6f, 0.5f);
                foot.offset = new Vector2(side, 0.25f);
            }

            var nodes = new[] { new Vector2(6f, 8f), new Vector2(49f, 9f), new Vector2(39f, 28f), new Vector2(8f, 27f), new Vector2(18f, 22f), new Vector2(50f, 25f) };
            for (int i = 0; i < 12; i++) area.AddNode(i < 6 ? 4 : 5, i < 6 ? ItemId.Perle : ItemId.Corail, "mer" + i, i < 6 ? (Vector2?)(o + nodes[i]) : null);
            for (int k = 0; k < 3; k++) area.Scatter(SeaArt.Coral(k), 14, true, 0.5f);
            area.Scatter(SeaArt.Kelp(0), 22, true, 0.45f);
            area.Scatter(SeaArt.Kelp(1), 18, true, 0.45f);
            area.Scatter(SeaArt.Rock(0), 7, true, 0.85f);
            area.Scatter(SeaArt.Rock(1), 7, true, 0.85f);
            for (int i = 0; i < 12; i++) area.AddFish(i, o.y + 4f + i * 3.1f, i % 2 == 0 ? 1 : -1);
            foreach (var p in new[] { new Vector2(18f, 34f), new Vector2(38f, 34f), new Vector2(28f, 41f) }) area.Glow(o + p, new Color(0.35f, 0.85f, 1f), 4.5f);

            AddAltar(2, o + SeaArt.Trench + new Vector2(0f, 4.4f), 6, o + SeaArt.Trench);
            SideQuests.Populate("mer", area.root, o);
            area.root.gameObject.AddComponent<RealmWeather>().sea = true;

            wildWorld = "mer"; maxWild = 8; maxHostile = 4;
            hostileZone = new Rect(o.x + 3f, o.y + 24f, SeaArt.W - 6f, 15f);
            Arrive(Place.Sea, start, new Color(0.62f, 0.88f, 1f), 0.92f);
            for (int i = 0; i < 5; i++) SpawnWild(arrival: true);
            if (Discover(5)) P.Say("Shinkai, la mer d'en bas", "Une bulle se pose sur ta tête, et tu respires. Tout ondule : les algues, la lumière, ton renard. Une maison en coquillage à l'ouest, une épave à l'est. Au nord, le sable s'arrête, et tout devient noir.\n(G : retour au carrefour)", 10f);
            else GiftTalismans();
        }

        static bool Soda(PlayerInteractor p)
        {
            var health = p.GetComponent<PlayerHealth>();
            if (health != null && health.IsFull) { P.Toast("Tu n'as pas soif : tes cœurs sont pleins."); return false; }
            if (!p.Inventory.SpendCoins(3)) { P.Toast("Il te faut 3 pièces."); return false; }
            health?.Heal(4);
            AudioManager.Play(Sfx.Coin);
            P.Toast("Pschitt ! Un soda au yuzu. (+1 cœur)");
            return true;
        }

        // ------------------------------------------------------------------ Les créatures qui vivent ici

        string wildWorld;
        int maxWild, maxHostile;
        float nextSpawn;
        Rect? hostileZone;
        float hostileHp = 1.2f, hostileDmg = 1f; // plus on descend dans la mine, plus ça cogne

        void Populate()
        {
            if (area == null || Time.time < nextSpawn) return;
            nextSpawn = Time.time + 3.5f;
            int wild = 0, hostile = 0;
            foreach (var c in RealmCreature.All)
            {
                if (c == null) continue;
                if (c.mode == CreatureMode.Wild) wild++;
                else if (c.mode == CreatureMode.Hostile) hostile++;
            }
            if (wild < maxWild) SpawnWild();
            if (hostile < maxHostile && boss == null) SpawnHostile();
        }

        /// <summary>Combien d'exemplaires d'une espèce peuvent se promener en même temps.</summary>
        static int WildCap(Rarity r) => r == Rarity.Commune ? 4 : r == Rarity.Rare ? 2 : 1;

        static CreatureInfo Pick(List<CreatureInfo> list)
        {
            float total = 0f;
            foreach (var c in list) total += CreatureDatabase.SpawnWeight(c.rarity);
            float r = Random.value * total;
            foreach (var c in list) { r -= CreatureDatabase.SpawnWeight(c.rarity); if (r <= 0f) return c; }
            return list.Count > 0 ? list[0] : null;
        }

        /// <param name="arrival">À l'arrivée, les créatures sont là tout de suite ; ensuite, les très rares reviennent lentement.</param>
        void SpawnWild(bool arrival = false)
        {
            var count = new Dictionary<string, int>();
            foreach (var c in RealmCreature.All)
                if (c != null && c.mode == CreatureMode.Wild) count[c.info.id] = (count.TryGetValue(c.info.id, out var n) ? n : 0) + 1;

            var list = new List<CreatureInfo>();
            foreach (var c in CreatureDatabase.Capturable())
            {
                if (c.world != wildWorld || (count.TryGetValue(c.id, out var n) ? n : 0) >= WildCap(c.rarity)) continue;
                if (!arrival && c.rarity >= Rarity.TresRare && Random.value > 0.3f) continue;
                list.Add(c);
            }
            var pick = Pick(list);
            if (pick == null || !area.RandomSpot(Player.transform.position, 7f, out var p)) return;
            RealmCreature.Spawn(pick, CreatureMode.Wild, p, area.root);
            if (pick.rarity >= Rarity.TresRare) P.Toast(pick.rarity == Rarity.Legendaire ? "L'air vibre… Une créature légendaire est ici !" : "Une créature très rare est passée par là…", 4f);
        }

        /// <summary>Une créature ensorcelée : elle attaque, et laisse des ressources.</summary>
        void SpawnHostile()
        {
            var list = new List<CreatureInfo>();
            foreach (var c in CreatureDatabase.Capturable()) if (c.world == wildWorld && c.rarity <= Rarity.Rare && c.moves.Length > 0) list.Add(c);
            var pick = Pick(list);
            if (pick == null) return;
            for (int i = 0; i < 12; i++)
            {
                if (!area.RandomSpot(Player.transform.position, 9f, out var p)) return;
                if (hostileZone.HasValue)
                {
                    var z = hostileZone.Value;
                    p = new Vector2(Random.Range(z.xMin, z.xMax), Random.Range(z.yMin, z.yMax));
                    if (Vector2.Distance(p, Player.transform.position) < 8f || Physics2D.OverlapCircle(p + new Vector2(0f, 0.2f), 0.45f) != null || (area.avoid != null && area.avoid(p))) continue;
                }
                RealmCreature.Spawn(pick, CreatureMode.Hostile, p, area.root, hostileHp, hostileDmg);
                return;
            }
        }

        void OnDefeated(RealmCreature c)
        {
            if (!P.Started || Player == null) return;
            if (c.mode == CreatureMode.Boss) { BossDown(c); return; }
            if (Where == Place.Arena) { ArenaDown(); return; }
            Contracts.Defeated(c);
            Skills.AddXp(3 + 3 * (int)c.info.rarity);
            Jobs.Gain(Job.Combat, 3 + 2 * (int)c.info.rarity);
            Player.Inventory.AddCoins((2 + c.info.hp / 3) * Arsenal.CoinFactor);
            if (Skills.Rank(Skill.SecondSouffle) > 0) Player.GetComponent<PlayerHealth>()?.Heal(1);
            ItemId loot = ItemId.None;
            float luck = Random.value;
            if (Where == Place.Mountain) loot = luck < 0.6f ? ItemId.Fourrure : luck < 0.75f ? ItemId.GlaceEternelle : ItemId.None;
            else if (Where == Place.City) loot = luck < 0.5f ? ItemId.Circuit : luck < 0.75f ? ItemId.CelluleEnergie : ItemId.None;
            else if (Where == Place.Sea) loot = luck < 0.5f ? ItemId.Corail : luck < 0.75f ? ItemId.Perle : ItemId.None;
            else if (Where == Place.Mine) loot = luck < 0.4f ? ItemId.Charbon : luck < 0.6f ? (mineFloor >= 2 ? ItemId.MineraiOr : ItemId.Minerai) : mineFloor >= 3 && luck > 0.94f ? ItemId.Diamant : ItemId.None;
            else if (Where == Place.Volcano) loot = luck < 0.5f ? ItemId.PierreFeu : luck < 0.75f ? ItemId.Charbon : ItemId.None;
            else if (Where == Place.Tower) loot = luck < 0.12f ? ItemId.EclatPortail : luck < 0.35f ? ItemId.AmeYokai : ItemId.None;
            else if (Where == Place.Dungeon) loot = luck < 0.16f ? ItemId.EclatPortail : luck < 0.45f ? ItemId.AmeYokai : ItemId.None;
            else loot = luck < 0.4f ? ItemId.AmeYokai : ItemId.None;
            if (loot != ItemId.None) { P.Give(loot, 1); P.Toast($"+1 {ItemDatabase.Name(loot)}", 1.6f); }
            SideQuests.Defeated(c, Where);
        }

        // ------------------------------------------------------------------ Les grands ennemis

        RealmCreature boss;

        /// <summary>L'autel (ou la console) qui appelle le grand ennemi d'un monde.</summary>
        void AddAltar(int kind, Vector2 at, int index, Vector2 spawn)
        {
            var sr = area.Place(kind == 4 ? VolcanoArt.Altar() : kind == 3 ? MineArt.Altar() : kind == 2 ? SeaArt.Altar() : RealmArt.Altar(kind), at, 2f);
            area.Glow(at + new Vector2(0f, 1.6f), kind == 0 || kind >= 3 ? new Color(1f, 0.6f, 0.3f) : kind == 2 ? new Color(0.5f, 0.7f, 1f) : new Color(1f, 0.3f, 0.3f), 3f);
            var info = CreatureDatabase.Bosses[index];
            P.Prop(sr.gameObject, _ => boss != null ? null : kind != 1 ? $"Réveiller {info.name}" : $"Rallumer {info.name}", p =>
            {
                if (boss != null) return false;
                bool beaten = (P.S.bossesDown & (1 << index)) != 0;
                ShopUI.Instance?.Open(info.name, new List<ShopUI.Entry>
                {
                    new ShopUI.Entry { icon = CreatureDatabase.Portrait(info.id), label = () => kind == 0 ? "Souffler sur la flamme (un combat très difficile !)" : kind == 4 ? "Faire tourner la roue (un combat très difficile !)" : kind == 3 ? "Frapper le gong (un combat très difficile !)" : kind == 2 ? "Toucher la perle noire (un combat très difficile !)" : "Appuyer sur le bouton rouge (un combat très difficile !)", onClick = () =>
                    {
                        ShopUI.Instance.Close();
                        boss = SpawnBoss(index, spawn, 1f, 1f);
                        P.Say(info.name, kind == 4 ? "La vieille roue grince, tourne, et prend feu. Au milieu, un visage ouvre les yeux. « QUI A REGARDÉ PASSER MA ROUE ? »" : kind == 3 ? "Le gong sonne faux. Puis le plafond se met à marcher. Cent pattes, une seule tête, et elle te regarde." : kind == 0 ? "Le sommet tremble. Une ombre rouge tourne dans les nuages, puis fond sur toi !" : kind == 2 ? "La perle est froide. Puis toute la mer se tait. Le noir de la fosse se lève, et il a deux yeux." : "« UNITÉ TITAN-9 : RÉACTIVÉE. INTRUS DÉTECTÉ. » Les lumières du chantier passent au rouge.", 5f);
                    } },
                    new ShopUI.Entry { icon = JournalArt.SwordChest(SwordChests.KeptBy(index) >= 0 ? SwordChests.KeptBy(index) : 2, Vault.Won(index)), label = () => beaten
                        ? $"<b><color=#ff9a8a>Le réveiller en fureur</color></b>\n<size=18>Bien plus fort. {(Vault.Won(index) ? "Son coffre scellé est déjà ouvert : juste pour la gloire, et le trésor" : "C'est le seul moyen d'ouvrir son coffre scellé")}</size>"
                        : "<color=#a098b0>Le réveiller en fureur\n<size=18>Bats-le d'abord une fois</size></color>", onClick = () =>
                    {
                        if (!beaten) { P.Toast("Bats-le d'abord une fois."); return; }
                        ShopUI.Instance.Close();
                        boss = SpawnBoss(index, spawn, 1.7f, 1.5f);
                        boss.enraged = true;
                        CombatFx.Shake(0.5f);
                        P.Say(info.name, "Il te reconnaît. Ses yeux virent au rouge, et l'air devient brûlant. Cette fois, il ne retient rien.", 5f);
                    } },
                    new ShopUI.Entry { label = () => "Pas maintenant", onClick = () => ShopUI.Instance.Close() },
                });
                return true;
            });
        }

        RealmCreature SpawnBoss(int index, Vector2 at, float hp, float dmg)
        {
            var info = CreatureDatabase.Bosses[index];
            var b = RealmCreature.Spawn(info, CreatureMode.Boss, at, area.root, hp, dmg);
            b.minion = CreatureDatabase.Get(index == 0 ? "Kogumo" : index == 1 ? "Cailloupin" : index == 4 ? "Boulon" : index == 6 ? "Bullotin" : index == 7 ? "Taupignon" : index == 8 ? "Cendreluve" : "Hitodama");
            Weapons.Wave(at, 4f, info.color, 0.6f);
            Sparkles.Burst(at + new Vector2(0f, 1f), new[] { info.color, Color.white }, 40, 7f, 1f);
            CombatFx.Shake(0.3f);
            AudioManager.Play(Sfx.Drum);
            return b;
        }

        static readonly ItemId[] Trophies = { ItemId.LanceBambou, ItemId.HacheGlace, ItemId.LameVide, ItemId.LanceDragon, ItemId.HacheTonnerre };

        void BossDown(RealmCreature c)
        {
            int index = System.Array.IndexOf(CreatureDatabase.Bosses, c.info);
            if (index < 0) return;
            if (Where == Place.Tower) // un gardien de la tour : il ne compte pas comme le vrai
            {
                boss = null;
                foreach (var other in new List<RealmCreature>(RealmCreature.All)) if (other != null && other != c && other.mode == CreatureMode.Hostile) other.Remove();
                Jobs.Gain(Job.Combat, 30 + towerFloor / 2);
                TowerCleared();
                return;
            }
            P.S.bossesDown |= 1 << index;
            Skills.AddXp(40 + index * 15);
            Jobs.Gain(Job.Combat, 40 + index * 5);
            foreach (var other in new List<RealmCreature>(RealmCreature.All)) if (other != null && other != c && other.mode == CreatureMode.Hostile) other.Remove();
            boss = null;
            SideQuests.BossDown(index);
            if (Where == Place.Dungeon) { EndDungeon(index); return; }
            Vector2 at = (Vector2)c.transform.position;
            if (Physics2D.OverlapCircle(at, 0.5f, ~0) != null) Spot(at, 1.5f, out at);
            // Le coffre scellé : seulement contre un grand yokai en fureur (Orochi l'est toujours)
            bool sealedChest = (c.enraged || index == 5) && !Vault.Won(index);
            if (sealedChest)
            {
                Vector2 beside = at + new Vector2(2.6f, 0f);
                if (Physics2D.OverlapCircle(beside, 0.6f) != null) Spot(at, 2.8f, out beside);
                Vault.Drop(index, beside, area.root);
            }
            string hint = c.enraged || Vault.Won(index) ? "" : " (Son coffre scellé, lui, ne s'ouvre qu'en fureur : reparle à son autel.)";
            if (index == 5)
            {
                area.AddChest(at, p =>
                {
                    p.Inventory.AddCoins(600);
                    P.Give(ItemId.EclatPortail, 10);
                    P.Give(ItemId.Cristal, 5);
                    string text = "+600 pièces, +10 éclats de portail, +5 cristaux d'esprit !";
                    for (int set = 0; set < 3; set++)
                    {
                        int id = Arsenal.Missing(set);
                        if (id >= 0 && Arsenal.GiveArmor(id)) text += $"\nArmure : {Arsenal.Armors[id].name} !";
                    }
                    AudioManager.Play(Sfx.Pickup);
                    P.Say("Le trésor d'Orochi", text, 8f);
                });
                P.Say("Orochi s'effondre", "Les têtes se taisent une à une. La lumière violette pâlit, et les morceaux de mondes commencent à rentrer chez eux. Le passage est libre.", 7f);
                return;
            }
            if (index == 6)
            {
                area.AddChest(at, p =>
                {
                    p.Inventory.AddCoins(220);
                    P.Give(ItemId.Perle, 8);
                    P.Give(ItemId.Corail, 8);
                    P.Give(ItemId.EclatPortail, 4);
                    string text = "+220 pièces, +8 perles de mer, +8 coraux rouges, +4 éclats de portail !";
                    for (int family = 0; family < 3; family++)
                    {
                        int id = Arsenal.Missing(family);
                        if (id < 0 || !Arsenal.GiveArmor(id)) continue;
                        text += $"\nEt une pièce d'armure : {Arsenal.Armors[id].name} ({Arsenal.StatsOf(Arsenal.Armors[id])}) !";
                        break;
                    }
                    AudioManager.Play(Sfx.Pickup);
                    P.Say("Le trésor de la fosse", text, 8f);
                });
                P.Say("Umibōzu s'apaise", "Le géant te regarde longtemps. Puis il se rallonge dans le noir, comme on remonte une couverture. Il n'était pas méchant. On l'avait réveillé." + hint, 7f);
                return;
            }
            if (index == 7)
            {
                area.AddChest(at, p =>
                {
                    p.Inventory.AddCoins(260);
                    P.Give(ItemId.Diamant, 3);
                    P.Give(ItemId.LingotOr, 4);
                    P.Give(ItemId.EclatPortail, 4);
                    AudioManager.Play(Sfx.Pickup);
                    P.Say("Le trésor du nid", "+260 pièces, +3 diamants, +4 lingots d'or, +4 éclats de portail !", 7f);
                });
                P.Say("Ōmukade s'écroule", "Patte après patte, il se couche, comme un train qui s'arrête. Puis il s'enroule, et il dort. Dosan va enfin pouvoir siffler tranquille." + hint, 7f);
                return;
            }
            if (index == 8)
            {
                area.AddChest(at, p =>
                {
                    p.Inventory.AddCoins(300);
                    P.Give(ItemId.PierreFeu, 8);
                    P.Give(ItemId.AcierLave, 2);
                    P.Give(ItemId.EclatPortail, 4);
                    AudioManager.Play(Sfx.Pickup);
                    P.Say("Le trésor du cratère", $"+300 pièces, +8 pierres de feu, +2 aciers de lave, +4 éclats de portail, {Upgrades.Drop(2)} !", 7f);
                });
                P.Say("Wanyūdō s'éteint", "La roue ralentit, vacille, et se couche dans la cendre. Le visage bâille. « … Tu as gagné. Ferme la porte en sortant, il y a un courant d'air. »" + hint, 7f);
                return;
            }
            int set = index == 3 ? 1 : 2;
            area.AddChest(at, p =>
            {
                p.Inventory.AddCoins(150);
                P.Give(index == 3 ? ItemId.FerCeleste : ItemId.Circuit, 6);
                P.Give(index == 3 ? ItemId.GlaceEternelle : ItemId.CelluleEnergie, 5);
                P.Give(ItemId.EclatPortail, 3);
                Reward(index, set, $"+150 pièces, des ressources rares et +3 éclats de portail !");
            });
            P.Say("Victoire !", $"{c.info.name} : c'est fini ! Un coffre est apparu." + hint, 5f);
        }

        /// <summary>Le trésor d'un grand ennemi : son arme la première fois, sinon une pièce d'armure qu'on n'a pas.</summary>
        static void Reward(int index, int set, string text)
        {
            AudioManager.Play(Sfx.Pickup);
            var gear = Arsenal.Of(Trophies[index]);
            if (!Arsenal.Owned(gear)) { P.Toast(text, 5f); Arsenal.GiveWeapon(gear, "Dans le coffre, une arme t'attendait !"); return; }
            int id = Arsenal.Missing(set);
            if (id >= 0 && Arsenal.GiveArmor(id)) text += $"\nEt une pièce d'armure : {Arsenal.Armors[id].name} ({Arsenal.StatsOf(Arsenal.Armors[id])}) !";
            else { P.Inv.AddCoins(80); text += "\n(+80 pièces de plus : tu as déjà toute cette armure !)"; }
            P.Say("Le coffre", text, 7f);
        }

        // ------------------------------------------------------------------ Les donjons

        public static readonly string[] DungeonNames = { "La crypte des racines", "Le palais de glace", "Le sanctuaire des ombres" };
        static readonly string[] DungeonTexts = { "Des fils de soie entre les racines. Quelque chose a huit pattes, et très faim.", "Un palais que personne n'a construit. Une dame en blanc y marche sans laisser de traces.", "Là où vont les ombres quand on allume la lumière." };
        public static readonly string[] Levels = { "Facile", "Normal", "Difficile" };
        static readonly float[] HpMult = { 1f, 1.6f, 2.4f }, DmgMult = { 1f, 1.4f, 1.8f };
        static readonly string[][] Dwellers = { new[] { "Kogumo", "Champidou", "Noctille" }, new[] { "Cailloupin", "Givrelune", "Cornecristal" }, new[] { "Hitodama", "Neochat", "Noctille" } };
        static readonly string[] Elites = { "Pinceroc", "Glaciaire", "Umbrave" };

        int dungeon, level, room, wave, step;
        bool roomReady, dungeonDone, showing;
        float nextWave;
        readonly GameObject[] gates = new GameObject[3];
        readonly SpriteRenderer[] stones = new SpriteRenderer[4];
        int[] melody;

        void OpenDungeons()
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < 3; i++)
            {
                int d = i;
                bool open = d == 0 || P.S.dungeonBest[d - 1] > 0;
                int best = P.S.dungeonBest[d];
                entries.Add(new ShopUI.Entry
                {
                    icon = CreatureDatabase.Portrait(CreatureDatabase.Bosses[d].id),
                    label = () => open ? $"<b>{DungeonNames[d]}</b>{(best > 0 ? $"  <size=18><color=#a8e89a>réussi : {Levels[best - 1].ToLower()}</color></size>" : "")}\n<size=19>{DungeonTexts[d]}</size>" : $"<color=#a098b0>???\n<size=19>Termine d'abord : {DungeonNames[d - 1]}</size></color>",
                    onClick = () => { if (open) OpenLevels(d); },
                });
            }
            ShopUI.Instance?.Open("Les donjons", entries);
        }

        void OpenLevels(int d)
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < 3; i++)
            {
                int l = i;
                bool open = P.S.dungeonBest[d] >= l;
                entries.Add(new ShopUI.Entry
                {
                    label = () => open ? $"<b>{Levels[l]}</b>  <size=19>ennemis {(l == 0 ? "normaux" : l == 1 ? "plus forts" : "redoutables")}, trésor x{l + 1}{(l == 2 && !Vault.Won(d) ? ", <color=#ffd98a>coffre scellé</color>" : "")}</size>" : $"<color=#a098b0>{Levels[l]}  <size=19>(réussis d'abord : {Levels[l - 1].ToLower()})</size></color>",
                    onClick = () => { if (open) StartDungeon(d, l); },
                });
            }
            entries.Add(new ShopUI.Entry { label = () => "Retour", onClick = OpenDungeons });
            ShopUI.Instance?.Open(DungeonNames[d], entries);
        }

        void StartDungeon(int d, int l)
        {
            if (!Depart()) return;
            dungeon = d; level = l; room = 0; wave = 0; step = 0;
            roomReady = dungeonDone = showing = false;
            nextWave = Time.time + 2f;
            const int W = RealmArt.DungeonW, H = RealmArt.DungeonH;
            area = new RealmArea(DungeonNames[d], Origin, RealmArt.DungeonGround(d), W, H, 1.2f);
            Vector2 o = area.origin;
            float mid = W / 2f;
            for (int i = 0; i < 3; i++)
            {
                int y = RealmArt.DungeonWalls[i];
                area.Wall(new Rect(0f, y, mid - 1.5f, 2f));
                area.Wall(new Rect(mid + 1.5f, y, mid - 1.5f, 2f));
                var sr = area.Place(RealmArt.Gate(d), o + new Vector2(mid, y), 3f);
                sr.GetComponent<BoxCollider2D>().size = new Vector2(3f, 1.4f);
                sr.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.7f);
                gates[i] = sr.gameObject;
            }
            foreach (int y in new[] { 4, 11, 21, 27, 37, 43, 52, 63 })
                foreach (float x in new[] { 4f, W - 4f })
                {
                    area.Place(RealmArt.Pillar(d), o + new Vector2(x, y), 1f);
                    area.Glow(o + new Vector2(x, y + 1.4f), d == 0 ? new Color(1f, 0.75f, 0.4f) : d == 1 ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 0.4f, 0.7f), 3.4f);
                }

            // La salle de l'énigme : quatre stèles
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                stones[i] = area.Place(RealmArt.Stone(i, false), o + new Vector2(6.6f + i * 3.6f, 25f), 1.1f);
                P.Prop(stones[i].gameObject, _ => room == 1 && roomReady ? "Toucher la stèle" : null, p => Touch(index));
            }
            var bell = area.Place(RealmArt.Altar(1), o + new Vector2(mid, 20.4f), 1.6f);
            P.Prop(bell.gameObject, _ => room == 1 && roomReady ? "Écouter la mélodie des stèles" : null, p => { if (room != 1 || showing) return false; StartCoroutine(ShowMelody()); return true; });
            melody = new int[3 + l];
            for (int i = 0; i < melody.Length; i++) melody[i] = Random.Range(0, 4);

            Vector2 start = o + new Vector2(mid, 2.2f);
            BackPortal(o + new Vector2(4f, 1.2f));
            Arrive(Place.Dungeon, start, d == 0 ? new Color(0.85f, 0.85f, 0.65f) : d == 1 ? new Color(0.65f, 0.8f, 1f) : new Color(0.7f, 0.5f, 0.85f), 0.62f);
            Discover(4);
            P.Say($"{DungeonNames[d]} · {Levels[l]}", $"{DungeonTexts[d]}\nQuatre salles : un combat, une énigme, un gardien, puis {CreatureDatabase.Bosses[d].name}. (G : abandonner)", 7f);
        }

        bool SpotInRoom(int r, out Vector2 at)
        {
            float from = r == 0 ? 6f : RealmArt.DungeonWalls[r - 1] + 5f, to = r == 3 ? 64f : RealmArt.DungeonWalls[r] - 2f;
            for (int i = 0; i < 30; i++)
            {
                at = area.origin + new Vector2(Random.Range(3f, RealmArt.DungeonW - 3f), Random.Range(from, to));
                if (Vector2.Distance(at, Player.transform.position) > 3.5f && Physics2D.OverlapCircle(at + new Vector2(0f, 0.2f), 0.5f) == null) return true;
            }
            at = area.origin + new Vector2(RealmArt.DungeonW / 2f, to);
            return true;
        }

        void Spawn(string id, float hp)
        {
            var info = CreatureDatabase.Get(id);
            if (info == null || !SpotInRoom(room, out var at)) return;
            Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 14, 4f, 0.6f);
            RealmCreature.Spawn(info, CreatureMode.Hostile, at, area.root, HpMult[level] * hp, DmgMult[level]).sight = 30f;
        }

        static int Enemies()
        {
            int n = 0;
            foreach (var c in RealmCreature.All) if (c != null && c.IsEnemy) n++;
            return n;
        }

        void TickDungeon()
        {
            if (area == null || dungeonDone || Player == null) return;
            float y = Player.transform.position.y - area.origin.y;
            int alive = Enemies();
            switch (room)
            {
                case 0: // trois vagues
                    if (alive > 0) { nextWave = Time.time + 1.2f; return; }
                    if (Time.time < nextWave) return;
                    if (wave >= 3) { OpenGate("La grille s'ouvre. Plus loin, quelque chose chante…"); return; }
                    wave++;
                    for (int i = 0; i < 2 + wave + level; i++) Spawn(Dwellers[dungeon][Random.Range(0, Dwellers[dungeon].Length)], 0.8f);
                    P.Toast($"Vague {wave}/3 !", 2f);
                    nextWave = Time.time + 1.2f;
                    break;
                case 1: // l'énigme
                    if (roomReady || y < RealmArt.DungeonWalls[0] + 3f) return;
                    roomReady = true;
                    step = 0;
                    P.Say("Les stèles", "Elles s'allument une par une, comme une chanson. Regarde bien l'ordre, puis touche-les pareil ! (La console au centre rejoue la mélodie.)", 7f);
                    StartCoroutine(ShowMelody());
                    break;
                case 2: // le gardien et ses amis
                    if (!roomReady)
                    {
                        if (y < RealmArt.DungeonWalls[1] + 3f) return;
                        roomReady = true;
                        Spawn(Elites[dungeon], dungeon == 0 ? 1.6f : 1.1f);
                        for (int i = 0; i < 2 + level; i++) Spawn(Dwellers[dungeon][Random.Range(0, Dwellers[dungeon].Length)], 0.8f);
                        P.Toast($"{CreatureDatabase.Get(Elites[dungeon]).name} garde cette salle !", 3f);
                        nextWave = Time.time + 1f;
                        return;
                    }
                    if (alive > 0 || Time.time < nextWave) return;
                    int coins = 30 * (level + 1);
                    area.AddChest(area.origin + new Vector2(RealmArt.DungeonW / 2f, 40f), p =>
                    {
                        p.Inventory.AddCoins(coins);
                        P.Give(ItemId.Talisman, 2);
                        p.GetComponent<PlayerHealth>()?.Heal(99);
                        AudioManager.Play(Sfx.Pickup);
                        P.Say("Le coffre du gardien", $"+{coins} pièces, +2 talismans, et une gourde d'eau claire : tous tes cœurs reviennent !", 5f);
                    });
                    OpenGate("Un coffre, et la dernière grille s'ouvre. Reprends des forces : après, c'est le grand combat.");
                    break;
                default:
                    if (roomReady || y < RealmArt.DungeonWalls[2] + 4f) return;
                    roomReady = true;
                    if (gates[2] != null) { gates[2].SetActive(true); AudioManager.Play(Sfx.Stone); }
                    boss = SpawnBoss(dungeon, area.origin + new Vector2(RealmArt.DungeonW / 2f, 59f), HpMult[level], DmgMult[level]);
                    P.Say(boss.info.name, dungeon == 0 ? "Les racines bougent. Ce ne sont pas des racines. « Entre, entre… ma toile est si vide. »" : dungeon == 1 ? "« Tu as encore de la chaleur en toi. C'est triste. Laisse-moi t'en débarrasser. »" : "Un claquement de dents, gros comme une maison. Le sol s'ouvre, et une main d'os se pose à côté de toi.", 5f);
                    break;
            }
        }

        void OpenGate(string text)
        {
            if (gates[room] != null)
            {
                Sparkles.Burst(gates[room].transform.position + new Vector3(0f, 1f), new[] { new Color(1f, 0.85f, 0.45f), Color.white }, 24, 5f, 0.8f);
                gates[room].SetActive(false);
            }
            room++;
            roomReady = false;
            AudioManager.Play(Sfx.Spirit);
            P.Toast(text, 4f);
        }

        IEnumerator ShowMelody()
        {
            showing = true;
            step = 0;
            yield return new WaitForSeconds(0.8f);
            foreach (int s in melody)
            {
                yield return Light(s, 0.5f);
                yield return new WaitForSeconds(0.2f);
            }
            showing = false;
        }

        IEnumerator Light(int s, float seconds)
        {
            if (stones[s] == null) yield break;
            stones[s].sprite = RealmArt.Stone(s, true);
            AudioManager.Play(s % 2 == 0 ? Sfx.Coin : Sfx.Pickup);
            Sparkles.Burst(stones[s].transform.position + new Vector3(0f, 1.2f), new[] { Color.white }, 6, 2.5f, 0.4f);
            yield return new WaitForSeconds(seconds);
            if (stones[s] != null) stones[s].sprite = RealmArt.Stone(s, false);
        }

        bool Touch(int s)
        {
            if (room != 1 || !roomReady || showing) return false;
            StartCoroutine(Light(s, 0.35f));
            if (melody[step] == s)
            {
                if (++step >= melody.Length) OpenGate("La chanson est complète ! La grille s'ouvre.");
                return true;
            }
            step = 0;
            AudioManager.Play(Sfx.Hurt);
            P.Toast("Fausse note ! Un gardien se réveille… La mélodie recommence.", 3f);
            if (Enemies() < 3) Spawn(Dwellers[dungeon][Random.Range(0, 3)], 0.8f);
            StartCoroutine(ShowMelody());
            return true;
        }

        void EndDungeon(int index)
        {
            dungeonDone = true;
            bool first = P.S.dungeonBest[dungeon] < level + 1;
            if (first) P.S.dungeonBest[dungeon] = level + 1;
            SideQuests.DungeonDone();
            int d = dungeon, l = level;
            Vector2 c = area.origin + new Vector2(RealmArt.DungeonW / 2f, 57f);
            area.AddChest(c, p =>
            {
                int coins = (60 + d * 40) * (l + 1), shards = 2 + d + l;
                p.Inventory.AddCoins(coins);
                P.Give(ItemId.EclatPortail, shards);
                P.Give(ItemId.AmeYokai, 2 + l);
                P.Give(ItemId.Talisman, 2);
                Reward(d, d, $"+{coins} pièces, +{shards} éclats de portail, +{2 + l} âmes de yokai, +2 talismans, {Upgrades.Drop(1 + l)} !");
            });
            bool opens = l == 2 && !Vault.Won(index); // le coffre scellé du gardien : en Difficile seulement
            if (opens) Vault.Drop(index, c + new Vector2(3.6f, 0f), area.root);
            area.AddPortal(c + new Vector2(0f, 4f), "Retour au carrefour", new Color(0.5f, 0.75f, 1f), p => { GoToHub(); return true; });
            AudioManager.Play(Sfx.Spirit);
            string unlock = first && l == 0 && d < 2 ? $" Un nouveau donjon s'ouvre : {DungeonNames[d + 1]} !" : "";
            P.Say("Donjon terminé !", $"{CreatureDatabase.Bosses[index].name} : c'est fini. Un coffre est apparu au centre{(opens ? ", et son coffre scellé juste à côté" : "")}.{unlock}{(l < 2 && !Vault.Won(index) ? " (Son coffre scellé ne s'ouvre qu'en Difficile.)" : "")}", 7f);
        }

        // ------------------------------------------------------------------ Talismans

        /// <summary>
        /// Appelé par le bouton d'action quand on tient un talisman.
        /// Dans un monde, on le lance devant soi ; au village, on fait l'action normale (false).
        /// </summary>
        public static bool TryThrowTalisman(PlayerInteractor p)
        {
            if (Instance == null || p.Inventory.SelectedItem != ItemId.Talisman) return false;
            if (Instance.Where == Place.Village || Instance.Where == Place.Hub || Instance.Where == Place.Dungeon || Instance.Where == Place.Tower || Instance.Where == Place.Arena) return false;
            if (Instance.throwing) return true;
            // Rien à capturer tout près : on laisse parler, ramasser, ouvrir…
            RealmCreature target = null;
            float best = 7f;
            foreach (var c in RealmCreature.All)
            {
                if (c == null || c.mode != CreatureMode.Wild || !c.Alive) continue;
                float d = Vector2.Distance(c.transform.position, p.transform.position);
                if (d < best) { best = d; target = c; }
            }
            if (target == null) return false;
            p.Inventory.RemoveFromSelected(1);
            Instance.StartCoroutine(Instance.Throw(p, target));
            return true;
        }

        bool throwing;

        IEnumerator Throw(PlayerInteractor p, RealmCreature target)
        {
            throwing = true;
            AudioManager.Play(Sfx.Swing);
            Vector2 pos = (Vector2)p.transform.position + new Vector2(0f, 0.5f);
            Vector2 dir = ((Vector2)target.transform.position + new Vector2(0f, 0.4f) - pos).normalized;
            var sr = VillageGame.Instance.CreateSprite("Talisman lancé", GameArt.ItemIcon(ItemId.Talisman), pos, Root, 340, lit: false);
            float travelled = 0f;
            RealmCreature hit = null;
            while (travelled < 8f && hit == null && sr != null)
            {
                float move = 11f * Time.deltaTime;
                if (target != null) dir = Vector2.Lerp(dir, ((Vector2)target.transform.position + new Vector2(0f, 0.4f) - pos).normalized, 4f * Time.deltaTime).normalized;
                pos += dir * move;
                travelled += move;
                sr.transform.position = pos;
                sr.transform.Rotate(0f, 0f, 720f * Time.deltaTime);
                foreach (var c in Physics2D.OverlapCircleAll(pos, 0.45f))
                {
                    var rc = c.GetComponentInParent<RealmCreature>();
                    if (rc != null && rc.mode == CreatureMode.Wild && rc.Alive) { hit = rc; break; }
                }
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
            if (hit != null) hit.TryCapture();
            else P.Toast("Raté ! Le talisman s'envole…", 2f);
            throwing = false;
        }
    }
}
