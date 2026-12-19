using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.Interiors
{
    /// <summary>L'intérieur d'un bâtiment : une pièce construite loin de la carte, reliée à la porte du bâtiment.</summary>
    public class InteriorRoom
    {
        public PlacedBuilding building;
        public BuildingInfo info;
        public RectInt floor;                 // le sol, en cases
        public Transform root;
        public readonly HashSet<Vector2Int> reserved = new HashSet<Vector2Int>(); // meubles fixes, porte
        public string title;
        public bool ruin;                     // un lieu abandonné : on visite, mais on ne meuble pas
        public Vector2 outside;               // devant la porte, quand la pièce n'a pas de bâtiment posé

        public int DoorX => floor.x + floor.width / 2;
        public Vector2 InsideDoor => new Vector2(DoorX + 0.5f, floor.y + 0.65f);
        public Vector2 OutsideDoor => building == null ? outside : new Vector2(building.origin.x + info.size.x / 2f, building.origin.y - 0.75f);

        /// <summary>Zone qui compte comme "dans la pièce" (sol + murs).</summary>
        public Rect Area => new Rect(floor.x - 1f, floor.y - 1.2f, floor.width + 2f, floor.height + 4f);
        public Rect CameraRect => new Rect(floor.x - 1.5f, floor.y - 1.5f, floor.width + 3f, floor.height + 4.5f);
        public bool Contains(Vector2 p) => Area.Contains(p);
    }

    /// <summary>
    /// Les intérieurs : on entre dans les maisons, l'échoppe et l'auberge par leur porte (bouton Action).
    /// Chaque bâtiment a sa pièce, placée loin de la carte (position calculée à partir du bâtiment).
    /// - On y pose des meubles (menu Construire → onglet Meubles, seulement à l'intérieur).
    /// - Les meubles sont des constructions comme les autres : la sauvegarde les garde.
    /// - Dans un lit : on dort, de jour comme de nuit, jusqu'à l'heure choisie. Plus la pièce est confortable, plus le réveil est agréable.
    /// </summary>
    public class InteriorManager : MonoBehaviour
    {
        public static InteriorManager Instance { get; private set; }

        /// <summary>La pièce où se trouve le joueur (null = dehors).</summary>
        public static InteriorRoom Current => Instance != null ? Instance.current : null;
        public static bool Inside => Current != null;

        const int BaseX = 10000, BaseY = 10000, StepX = 16, StepY = 12;

        readonly Dictionary<PlacedBuilding, InteriorRoom> rooms = new Dictionary<PlacedBuilding, InteriorRoom>();
        readonly Dictionary<int, InteriorRoom> ruins = new Dictionary<int, InteriorRoom>();
        InteriorRoom current;
        CameraFollow2D cam;
        Rect outsideBounds;
        bool outsideUseBounds;
        bool hooked;
        public bool Sleeping { get; private set; }

        static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;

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
            new GameObject("Intérieurs").AddComponent<InteriorManager>();
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; DayNightCycle.Indoors = false; Unhook(); }

        void Hook()
        {
            var bm = BuildMode.Instance;
            if (hooked || bm == null) return;
            hooked = true;
            bm.BuildingPlaced += OnPlaced;
            bm.BuildingRemoved += OnRemoved;
            foreach (var b in bm.Buildings) OnPlaced(b, true);
        }

        void Unhook()
        {
            var bm = BuildMode.Instance;
            if (!hooked || bm == null) return;
            bm.BuildingPlaced -= OnPlaced;
            bm.BuildingRemoved -= OnRemoved;
        }

        void OnPlaced(PlacedBuilding b, bool fromSave)
        {
            if (b == null || rooms.ContainsKey(b)) return;
            var info = BuildingDatabase.Get(b.id);
            if (!info.Enterable) return;
            rooms[b] = BuildRoom(b, info);
        }

        void OnRemoved(PlacedBuilding b)
        {
            if (b == null || !rooms.TryGetValue(b, out var room)) return;
            rooms.Remove(b);
            if (room.root != null) Destroy(room.root.gameObject);
        }

        // ------------------------------------------------------------------ Questions des autres scripts

        public static InteriorRoom RoomAt(Vector2 p)
        {
            if (Instance == null) return null;
            if (p.x < BaseX * 0.5f) return null; // au village : pas la peine de chercher
            foreach (var r in Instance.rooms.Values) if (r.Contains(p)) return r;
            foreach (var r in Instance.ruins.Values) if (r.Contains(p)) return r;
            return null;
        }

        public static InteriorRoom RoomOf(PlacedBuilding b) =>
            Instance != null && b != null && Instance.rooms.TryGetValue(b, out var r) ? r : null;

        /// <summary>On peut poser un meuble ici ? (dans le sol d'une pièce, pas sur un meuble fixe ni devant la porte)</summary>
        public static bool CanFurnish(Vector2Int o, Vector2Int size)
        {
            var room = RoomAt(new Vector2(o.x + 0.5f, o.y + 0.5f));
            if (room == null || room.ruin) return false;
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                {
                    var c = new Vector2Int(o.x + x, o.y + y);
                    if (!room.floor.Contains(c) || room.reserved.Contains(c)) return false;
                }
            return true;
        }

        /// <summary>Les meubles posés dans une pièce.</summary>
        public static List<PlacedBuilding> FurnitureIn(InteriorRoom room)
        {
            var list = new List<PlacedBuilding>();
            var bm = BuildMode.Instance;
            if (room == null || bm == null) return list;
            foreach (var b in bm.Buildings)
                if (b != null && BuildingDatabase.Get(b.id).Furniture && room.floor.Contains(b.origin)) list.Add(b);
            return list;
        }

        public static int Comfort(InteriorRoom room)
        {
            int c = 0;
            foreach (var b in FurnitureIn(room)) c += BuildingDatabase.Get(b.id).comfort;
            return c;
        }

        /// <summary>Pour la sauvegarde : si on est dedans, on garde la place devant la porte.</summary>
        public static bool SavePosition(out Vector2 pos)
        {
            var r = Current;
            pos = r != null ? r.OutsideDoor : default;
            return r != null;
        }

        // ------------------------------------------------------------------ Entrer / sortir

        public void Enter(PlayerInteractor p, PlacedBuilding b)
        {
            if (Sleeping || !rooms.TryGetValue(b, out var room)) return;
            Teleport(p, room.InsideDoor, Vector2.up);
            AudioManager.Play(Sfx.Pickup);
        }

        /// <summary>Entre dans un lieu abandonné (ruine, vieux temple). La pièce est fabriquée à la première visite.</summary>
        public void EnterRuin(PlayerInteractor p, int index)
        {
            if (Sleeping) return;
            if (!ruins.TryGetValue(index, out var room) || room.root == null) ruins[index] = room = BuildRuin(index);
            Teleport(p, room.InsideDoor, Vector2.up);
            AudioManager.Play(Sfx.Pickup);
        }

        public void Exit(PlayerInteractor p)
        {
            var room = current;
            if (room == null || Sleeping) return;
            Teleport(p, room.OutsideDoor, Vector2.down);
        }

        static void Teleport(PlayerInteractor p, Vector2 pos, Vector2 facing)
        {
            p.transform.position = pos;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = pos; rb.linearVelocity = Vector2.zero; }
            Instance.UpdateRoom(true);
        }

        void Update()
        {
            Hook();
            UpdateRoom(false);
        }

        /// <summary>Regarde dans quelle pièce est le joueur (marche aussi après un chargement ou un évanouissement).</summary>
        void UpdateRoom(bool snap)
        {
            var p = Player;
            var room = p != null ? RoomAt(p.transform.position) : null;
            if (room == current) { if (snap) Snap(); return; }

            if (cam == null) cam = FindAnyObjectByType<CameraFollow2D>();
            if (current == null && cam != null) { outsideBounds = cam.bounds; outsideUseBounds = cam.useBounds; }
            current = room;

            if (room != null)
            {
                DayNightCycle.Indoors = true;
                if (cam != null) { cam.bounds = room.CameraRect; cam.useBounds = true; }
                PlaceBench(room);
                HUD.Instance?.Toast(room.title, 1.6f);
            }
            else
            {
                DayNightCycle.Indoors = false;
                if (cam != null) { cam.bounds = outsideBounds; cam.useBounds = outsideUseBounds; }
            }
            DayNightCycle.Instance?.RefreshLight();
            Snap();
        }

        void Snap()
        {
            if (cam == null) cam = FindAnyObjectByType<CameraFollow2D>();
            cam?.Snap();
        }

        // ------------------------------------------------------------------ Construire une pièce

        InteriorRoom BuildRoom(PlacedBuilding b, BuildingInfo info)
        {
            Vector2Int size;
            string title;
            int style; // 0 = tatamis, 1 = parquet, 2 = parquet sombre
            switch (b.id)
            {
                case BuildingId.GrandeMaison: size = new Vector2Int(11, 7); title = "Grande maison"; style = 0; break;
                case BuildingId.Auberge: size = new Vector2Int(11, 7); title = "L'auberge"; style = 2; break;
                case BuildingId.Echoppe: size = new Vector2Int(9, 6); title = "L'échoppe de ramen"; style = 1; break;
                case BuildingId.Musee: size = new Vector2Int(13, 8); title = "Le musée du village"; style = 1; break;
                default: size = new Vector2Int(9, 6); title = "Maison"; style = 0; break;
            }
            int fx = BaseX + b.origin.x * StepX, fy = BaseY + b.origin.y * StepY;
            var room = new InteriorRoom { building = b, info = info, floor = new RectInt(fx, fy, size.x, size.y), title = title };
            room.root = new GameObject($"Intérieur : {info.name} ({b.origin.x},{b.origin.y})").transform;
            room.root.SetParent(transform, false);
            int w = size.x, h = size.y;
            BuildShell(room, style, new Color(1f, 0.85f, 0.65f), 0.35f);
            InteriorDecor.Dress(room, b.id);

            // Les meubles fixes
            switch (b.id)
            {
                case BuildingId.Echoppe:
                {
                    int cx = fx + (w - 4) / 2;
                    var counter = Fixture(room, BuildingId.Comptoir, new Vector2Int(cx, fy + h - 2));
                    counter.gameObject.AddComponent<RamenShop>();
                    Fixture(room, BuildingId.Marmite, new Vector2Int(fx + 1, fy + h - 1));
                    // Deux tabourets, avec un passage au milieu pour commander
                    Fixture(room, BuildingId.Tabouret, new Vector2Int(cx, fy + h - 3));
                    Fixture(room, BuildingId.Tabouret, new Vector2Int(cx + 3, fy + h - 3));
                    Npc(room, "Ramen-ya Taishō", "Monk", new Vector2(cx + 2f, fy + h - 0.9f));
                    break;
                }
                case BuildingId.Auberge:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var bed = Fixture(room, BuildingId.LitSimple, new Vector2Int(fx + 1 + i * 2, fy + h - 2));
                        bed.GetComponent<Bed>().price = 5;
                    }
                    Fixture(room, BuildingId.Comptoir, new Vector2Int(fx + w - 5, fy + h - 2));
                    Fixture(room, BuildingId.Andon, new Vector2Int(fx + w - 1, fy + h - 1));
                    Fixture(room, BuildingId.Plante, new Vector2Int(fx, fy + 1));
                    Npc(room, "Aubergiste", "Woman", new Vector2(fx + w - 3f, fy + h - 0.9f));
                    break;
                }
                case BuildingId.Musee:
                    MuseumHall.Build(room);
                    break;
                default:
                    // Chaque maison a déjà un futon : on peut dormir tout de suite
                    Fixture(room, BuildingId.Futon, new Vector2Int(fx + 1, fy + h - 2));
                    break;
            }
            return room;
        }

        /// <summary>Le sol, les murs, la porte et la lampe d'une pièce.</summary>
        static void BuildShell(InteriorRoom room, int style, Color lampColor, float lampIntensity)
        {
            var game = VillageGame.Instance;
            int fx = room.floor.x, fy = room.floor.y, w = room.floor.width, h = room.floor.height;

            // Fond noir tout autour, sol, mur du fond, murs des côtés
            var black = game.CreateSprite("Fond", InteriorArt.Pixel(Color.black), new Vector3(fx + w / 2f, fy + h / 2f, 0f), room.root, -300, lit: false);
            black.transform.localScale = new Vector3(w * 16f + 640f, h * 16f + 480f, 1f);
            game.CreateSprite("Sol", InteriorArt.Floor(w, h, style), new Vector3(fx, fy, 0f), room.root, -95);
            game.CreateSprite("Mur du fond", InteriorArt.BackWall(w, style), new Vector3(fx, fy + h, 0f), room.root, -94);
            game.CreateSprite("Mur gauche", InteriorArt.SideWall(h), new Vector3(fx - 0.5f, fy - 0.5f, 0f), room.root, -93);
            game.CreateSprite("Mur droit", InteriorArt.SideWall(h), new Vector3(fx + w, fy - 0.5f, 0f), room.root, -93);
            game.CreateSprite("Mur de devant (gauche)", InteriorArt.FrontWall(room.DoorX - fx), new Vector3(fx, fy - 0.5f, 0f), room.root, -93);
            game.CreateSprite("Mur de devant (droite)", InteriorArt.FrontWall(fx + w - room.DoorX - 1), new Vector3(room.DoorX + 1, fy - 0.5f, 0f), room.root, -93);
            game.CreateSprite("Paillasson", InteriorArt.Doormat(), new Vector3(room.DoorX, fy - 0.5f, 0f), room.root, -92);

            // Murs solides
            var walls = new GameObject("Murs");
            walls.transform.SetParent(room.root, false);
            void Box(float x0, float y0, float x1, float y1) { var c = walls.AddComponent<BoxCollider2D>(); c.offset = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f); c.size = new Vector2(x1 - x0, y1 - y0); }
            Box(fx - 1f, fy - 0.5f, fx, fy + h + 1f);              // gauche
            Box(fx + w, fy - 0.5f, fx + w + 1f, fy + h + 1f);      // droite
            Box(fx - 1f, fy + h + 0.05f, fx + w + 1f, fy + h + 1f); // fond (on touche presque le mur)
            Box(fx - 1f, fy - 0.5f, room.DoorX, fy);               // devant, à gauche de la porte
            Box(room.DoorX + 1, fy - 0.5f, fx + w + 1f, fy);       // devant, à droite de la porte
            Box(room.DoorX - 1f, fy - 2f, room.DoorX + 2f, fy - 1.6f); // sous le paillasson (au cas où)

            // Sortie : on franchit la porte vers le bas
            var exit = new GameObject("Sortie");
            exit.transform.SetParent(room.root, false);
            exit.transform.position = new Vector3(room.DoorX + 0.5f, fy - 0.95f, 0f);
            var ex = exit.AddComponent<BoxCollider2D>();
            ex.isTrigger = true;
            ex.size = new Vector2(1f, 0.5f);
            exit.AddComponent<ExitZone>();
            room.reserved.Add(new Vector2Int(room.DoorX, fy)); // on laisse le passage libre devant la porte

            // Une lumière douce au plafond
            var lamp = new GameObject("Lumière de la pièce");
            lamp.transform.SetParent(room.root, false);
            lamp.transform.position = new Vector3(fx + w / 2f, fy + h * 0.55f, 0f);
            var l = lamp.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = lampColor;
            l.pointLightOuterRadius = Mathf.Max(w, h) * 0.9f;
            l.pointLightInnerRadius = 1.5f;
            l.intensity = lampIntensity;
        }

        /// <summary>L'intérieur d'un lieu abandonné.</summary>
        InteriorRoom BuildRuin(int index)
        {
            var def = RuinRooms.All[index];
            var room = new InteriorRoom
            {
                floor = new RectInt(BaseX + index * 40, BaseY + 4000, def.temple ? 11 : 9, def.temple ? 8 : 6),
                title = def.name, ruin = true, outside = def.door,
            };
            room.root = new GameObject("Intérieur : " + def.name).transform;
            room.root.SetParent(transform, false);
            BuildShell(room, def.temple ? 4 : 3, def.temple ? new Color(1f, 0.8f, 0.55f) : new Color(0.75f, 0.85f, 1f), 0.25f);
            RuinRooms.Dress(room, index);
            return room;
        }

        /// <summary>La première maison a son établi : contre le mur du fond, là où il reste de la place.</summary>
        void PlaceBench(InteriorRoom room)
        {
            var bm = BuildMode.Instance;
            if (bm == null || room.building == null || room.root == null || room.root.GetComponentInChildren<Life.Workbench>() != null) return;
            foreach (var b in bm.Buildings)
            {
                if (b == null || (b.id != BuildingId.Maison && b.id != BuildingId.GrandeMaison)) continue;
                if (b != room.building) return; // ce n'est pas la première
                break;
            }
            if (room.building.id != BuildingId.Maison && room.building.id != BuildingId.GrandeMaison) return;
            var f = room.floor;
            foreach (int edge in new[] { 1, 0 }) // un peu écarté des murs, si on peut
            for (int y = f.yMax - 1; y > f.yMin; y--)
                for (int x = f.xMax - 2 - edge; x >= f.xMin + edge; x--)
                {
                    var o = new Vector2Int(x, y);
                    bool free = CanFurnish(o, new Vector2Int(2, 1));
                    foreach (var item in FurnitureIn(room))
                    {
                        var size = BuildingDatabase.Get(item.id).size;
                        if (new RectInt(item.origin, size).Overlaps(new RectInt(o, new Vector2Int(2, 1)))) { free = false; break; }
                    }
                    if (!free) continue;
                    Fixture(room, BuildingId.Etabli, o);
                    return;
                }
        }

        /// <summary>Un meuble qui fait partie de la pièce (on ne peut pas l'enlever).</summary>
        internal static PlacedBuilding Fixture(InteriorRoom room, BuildingId id, Vector2Int o)
        {
            var info = BuildingDatabase.Get(id);
            var pb = BuildingFactory.Spawn(info, o, room.root);
            pb.fixture = true;
            for (int x = 0; x < info.size.x; x++)
                for (int y = 0; y < info.size.y; y++)
                    room.reserved.Add(new Vector2Int(o.x + x, o.y + y));
            return pb;
        }

        internal static void Npc(InteriorRoom room, string name, string packName, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room.root, false);
            go.transform.position = pos;
            VillageGame.Instance.CreateSprite("Corps", null, pos, go.transform);
            var visual = go.AddComponent<CharacterVisual>();
            visual.external = true;
            visual.externalFacing = Vector2.down;
            var look = CharacterArt.Presets[0].look;
            look.name = name;
            int idx = PackArt.VillagerIndexOf(packName);
            look.style = idx >= 0 ? CharacterAppearance.StyleVillagerBase + idx : CharacterAppearance.StyleCustom;
            visual.Apply(look);
            room.reserved.Add(VillageGame.Cell(pos));
        }

        // ------------------------------------------------------------------ Dormir

        public static string BedHint(PlayerInteractor p, Bed bed)
        {
            if (Network.NetSession.Active) return "Un lit (en coop, on ne peut pas encore dormir)";
            var room = bed.comfort >= 0 ? null : RoomAt(bed.transform.position);
            string price = bed.price > 0 ? $" — {bed.price} pièces" : "";
            return $"Dormir : choisir l'heure du réveil{price}  (confort : {(bed.comfort >= 0 ? bed.comfort : bed.price > 0 ? 20 : Comfort(room))})";
        }

        static int wakeAt; // l'heure choisie, en heures pleines

        static string ClockName(int h) => h == 0 ? "minuit" : h == 12 ? "midi" : $"{h} h";
        static string When(int h) => h == 0 ? "minuit" : h < 5 ? "en pleine nuit" : h < 8 ? "au lever du jour" : h < 12 ? "dans la matinée" : h < 14 ? "à midi" : h < 18 ? "dans l'après-midi" : h < 21 ? "le soir" : "la nuit";
        static float Now => DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;
        /// <summary>Combien d'heures on dormirait, d'ici à l'heure du réveil.</summary>
        static float Hours(int h) { float d = h - Now; return d <= 0.01f ? d + 24f : d; }

        /// <summary>Le choix de l'heure du réveil : on peut dormir à n'importe quelle heure, la journée aussi.</summary>
        public static bool TrySleep(PlayerInteractor p, Bed bed)
        {
            if (Instance == null || Instance.Sleeping) return false;
            if (Network.NetSession.Active) { HUD.Instance?.Toast("En coop, on ne peut pas encore dormir (il faudrait que tout le monde dorme)."); return false; }
            // D'avance : demain matin si c'est le soir, sinon une sieste de deux heures
            wakeAt = Now >= 17f || Now < 5f ? 6 : Mathf.CeilToInt(Now + 1.5f) % 24;

            ShopUI.Entry Quick(string name, int h) => new ShopUI.Entry { label = () => (wakeAt == h ? "✔ " : "") + $"{name}  <size=20>({ClockName(h)}, {Mathf.RoundToInt(Hours(h))} h de sommeil)</size>", onClick = () => wakeAt = h };
            ShopUI.Instance?.Open("Dormir jusqu'à quand ?", new List<ShopUI.Entry>
            {
                new ShopUI.Entry
                {
                    label = () => $"<b>Dormir jusqu'à {ClockName(wakeAt)}</b>{(Hours(wakeAt) + Now >= 24f ? " demain" : "")}{(bed.price > 0 ? $"  —  {bed.price} pièces" : "")}\n<size=20><color=#ffd98a>{Mathf.RoundToInt(Hours(wakeAt))} h de sommeil · réveil {When(wakeAt)} · +{HealFor(Hours(wakeAt)) / 4f:0.#} cœur(s)</color></size>",
                    onClick = () =>
                    {
                        if (Instance.Sleeping) return;
                        if (bed.price > 0 && !p.Inventory.SpendCoins(bed.price)) { HUD.Instance?.Toast($"Il faut {bed.price} pièces pour dormir à l'auberge."); return; }
                        ShopUI.Instance?.Close();
                        // À l'auberge, le confort est toujours bon
                        int comfort = bed.comfort >= 0 ? bed.comfort : bed.price > 0 ? 20 : Comfort(RoomAt(bed.transform.position));
                        Instance.StartCoroutine(Instance.SleepRoutine(p, comfort, wakeAt));
                    },
                },
                new ShopUI.Entry { label = () => "Une heure de plus  ▲", onClick = () => wakeAt = (wakeAt + 1) % 24 },
                new ShopUI.Entry { label = () => "Une heure de moins  ▼", onClick = () => wakeAt = (wakeAt + 23) % 24 },
                Quick("Au lever du jour", 6),
                Quick("À midi", 12),
                Quick("Ce soir", 18),
                Quick("À la nuit tombée", 21),
                Quick("À minuit", 0),
            });
            return true;
        }

        /// <summary>Une sieste rend trois quarts de cœur par heure, une vraie nuit rend tout.</summary>
        static int HealFor(float hours)
        {
            var h = VillageGame.Instance.player != null ? VillageGame.Instance.player.GetComponent<Combat.PlayerHealth>() : null;
            int max = h != null ? h.MaxQuarters : 20;
            return hours >= 6f ? max : Mathf.Min(max, Mathf.RoundToInt(hours * 3f));
        }

        IEnumerator SleepRoutine(PlayerInteractor p, int comfort, int wake)
        {
            Sleeping = true;
            VillageGame.SetBlocking(this, true);
            var canvas = UIFactory.CreateCanvas("Sommeil", 96);
            var fade = UIFactory.Panel(canvas.transform, "Noir", new Color(0f, 0f, 0.03f, 0f));
            fade.rectTransform.Stretch();
            var text = UIFactory.Label(canvas.transform, "", 40);
            text.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 240f));
            text.color = new Color(1f, 0.95f, 0.85f, 0f);

            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { fade.color = new Color(0f, 0f, 0.03f, t / 1.2f); yield return null; }
            fade.color = new Color(0f, 0f, 0.03f, 1f);

            // Pendant le sommeil : les yokai s'en vont et les heures passent (si on change de jour, les cultures poussent)
            float start = Now, slept = Hours(wake);
            foreach (var y in new List<Combat.Yokai>(Combat.Yokai.All))
                if (y != null && !y.persistent) Destroy(y.gameObject);
            bool newDay = DayNightCycle.Instance != null && DayNightCycle.Instance.SleepUntil(wake);
            p.GetComponent<Combat.PlayerHealth>()?.Heal(HealFor(slept));

            // L'horloge défile
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                text.text = $"Zzz…\n<size=30>{ClockName(Mathf.FloorToInt(Mathf.Repeat(start + slept * Mathf.Clamp01(t / 1.6f) + 0.01f, 24f)))}</size>";
                text.color = new Color(1f, 0.95f, 0.85f, Mathf.Clamp01(t * 3f));
                yield return null;
            }

            // Les cadeaux du réveil : une fois par nuit, après un vrai sommeil
            string gifts = newDay && slept >= 4f ? WakeUpGifts(p, comfort) : $"Tu te réveilles {When(wake)}, reposé. Il est {ClockName(wake)}.";
            text.text = gifts;
            text.color = new Color(1f, 0.95f, 0.85f, 1f);
            AudioManager.Play(Sfx.Save);
            yield return new WaitForSeconds(gifts.Length > 60 ? 2.6f : 1.5f);

            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0.03f, 1f - t);
                text.color = new Color(1f, 0.95f, 0.85f, 1f - t);
                yield return null;
            }
            Destroy(canvas.gameObject);
            VillageGame.SetBlocking(this, false);
            Sleeping = false;
        }
        /// <summary>Le réveil : plus la pièce est confortable, plus il est agréable.</summary>
        static string WakeUpGifts(PlayerInteractor p, int comfort)
        {
            var inv = p.Inventory;
            var lines = new List<string> { "Un nouveau jour se lève. Tu te sens en pleine forme !" };
            if (comfort >= 10) { inv.Add(ItemId.GraineRadis, 2); lines.Add("Bien reposé : tu trouves 2 graines de radis dans ta poche."); }
            if (comfort >= 20) { inv.AddCoins(15); lines.Add("Un rêve doux… et 15 pièces oubliées sous l'oreiller."); }
            if (comfort >= 35) { inv.Add(ItemId.GraineLune, 1); lines.Add("Kurama a dormi à côté de toi et t'a laissé une graine de fleur de lune."); }
            if (comfort < 10) lines.Add("(Meuble la maison pour mieux dormir : confort 10, 20, 35…)");
            return string.Join("\n", lines);
        }
    }

    /// <summary>La porte d'un bâtiment, côté village.</summary>
    public class BuildingDoor : MonoBehaviour, IInteractable
    {
        public PlacedBuilding building;

        void Start() => WalkIn.Add(transform, transform.position + new Vector3(0f, -0.25f, 0f), () => InteriorManager.RoomOf(building) != null, p => Interact(p));

        public string Hint(PlayerInteractor p)
        {
            if (InteriorManager.RoomOf(building) == null) return null;
            return $"Entrer : {BuildingDatabase.Get(building.id).name}";
        }

        public bool Interact(PlayerInteractor p)
        {
            if (InteriorManager.Instance == null || InteriorManager.RoomOf(building) == null) return false;
            InteriorManager.Instance.Enter(p, building);
            return true;
        }
    }

    /// <summary>On franchit la porte de l'intérieur : retour au village.</summary>
    public class ExitZone : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            var p = other.GetComponentInParent<PlayerInteractor>();
            if (p == null || VillageGame.Instance == null || p != VillageGame.Instance.player) return;
            InteriorManager.Instance?.Exit(p);
        }
    }
}
