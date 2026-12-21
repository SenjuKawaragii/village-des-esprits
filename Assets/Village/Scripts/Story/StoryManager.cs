using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Farming;
using Village.Player;
using Village.Save;
using Village.Spirits;
using Village.UI;
using Village.Villagers;

namespace Village.Story
{
    /// <summary>Ce que la sauvegarde retient de l'histoire.</summary>
    [Serializable]
    public class StoryState
    {
        public bool valid;           // faux = sauvegarde d'avant l'histoire
        public bool introDone;
        public int quest;            // quête en cours (= nombre de quêtes finies)
        public int objectivesDone;   // objectifs déjà atteints de la quête en cours (un bit par objectif)
        public List<int> debrisCleared = new List<int>();
        public List<int> ruinsRepaired = new List<int>();   // les ruines réparées (numéros dans StoryWorld.Sites)
        public bool toriiRepaired;
        public int yokaiHunted;

        // Acte II et III
        public bool boardRead, genzoMet, journalFound, stairsCleared, caveVisited, sealOpen, plansFound;
        public int caveGuardiansKilled, lingotsForged, soulsGiven;
        public bool axeUpgrade, pickUpgrade, transporterAwake;

        // Intérieurs
        public int prayDay;          // dernier jour où l'on a prié à l'autel des ancêtres

        // Actes IV à VII (voir Saga.cs) : ce qui est déjà fait dans la quête en cours
        public List<string> saga = new List<string>();
    }

    class Objective
    {
        public string text;
        public Func<int> progress;
        public int target = 1;
        public Func<Vector2?> where; // où aller (pour la flèche), ou null
        public SagaStep step;        // une étape de la grande histoire, ou null
    }

    class QuestDef
    {
        public string act;           // "Acte II — …" affiché au début d'un nouvel acte (optionnel)
        public string title, intro;
        public string speaker = "Nouvelle quête";
        public Objective[] objectives;
        public SagaStep[] steps;     // ou bien : des étapes à faire dans l'ordre
        public int coins;
        public Cost[] items = new Cost[0];
        public string afterText;     // phrase dite à la fin (optionnel)
        public Action onComplete;
    }

    /// <summary>
    /// L'histoire du village :
    /// 1. Nouvelle partie → cinématique : on arrive dans la tempête et on découvre le village en ruine.
    /// 2. Ensuite, une longue suite de quêtes (suivi en haut à droite, flèche vers l'objectif) :
    ///    Acte I : reconstruire l'essentiel ; Acte II : le cœur du village (place, marché, voisins, forge) ;
    ///    Acte III : le secret du gardien, la grotte sous le temple de la forêt, et le Transporteur ;
    ///    Actes IV à VII : les autres mondes, Orochi et le sans-visage (Saga.cs et SagaQuests.cs).
    /// Les quêtes sont dans StoryQuests.cs.
    /// </summary>
    public partial class StoryManager : MonoBehaviour
    {
        public static StoryManager Instance { get; private set; }

        static StoryState state = Fresh();
        public static StoryState State => state;
        static StoryState Fresh() => new StoryState { valid = true };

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
            var go = new GameObject("Histoire du village");
            go.AddComponent<StoryManager>();
            go.AddComponent<CaveDungeon>();
        }

        Transform worldRoot, roadsRoot;
        readonly List<(Repairable rep, GameObject obj, bool scene)> sites = new List<(Repairable, GameObject, bool)>();
        readonly List<Debris> debris = new List<Debris>();
        Repairable torii;
        RainFX rain;
        QuestDef[] quests;
        bool pendingIntro, introPlaying, skip, completing;
        float nextCheck;
        GameObject genzo;

        static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;

        void Awake()
        {
            Instance = this;
            state = Fresh();
            ApplyTools();
        }

        void Start()
        {
            rain = new GameObject("Pluie de la tempête").AddComponent<RainFX>();
            BuildQuests();
            BuildTracker();
            BuildArrow();

            StoryWorld.ClearVillageGround();
            roadsRoot = new GameObject("Chemins du village").transform;
            StoryWorld.BuildRoads(roadsRoot);

            BuildWorld();
            ApplyState();
            Yokai.Vanishing += OnYokaiVanishing;
            Realms.RealmCreature.Defeated += OnSagaKill;
        }

        void OnDestroy()
        {
            Yokai.Vanishing -= OnYokaiVanishing;
            Realms.RealmCreature.Defeated -= OnSagaKill;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ Sauvegarde

        /// <summary>Nouvelle partie : village en ruine, et la cinématique se lance dès que le perso est créé.</summary>
        public static void NewGame()
        {
            CaveDungeon.Instance?.ForceLeave();
            state = Fresh();
            ApplyTools();
            if (Instance == null) return;
            Instance.BuildWorld();
            Instance.ApplyState();
            Instance.pendingIntro = true;
        }

        public static StoryState Snapshot() => JsonUtility.FromJson<StoryState>(JsonUtility.ToJson(state));

        public static void Restore(StoryState saved)
        {
            CaveDungeon.Instance?.ForceLeave();
            // Sauvegarde d'avant l'histoire : pas de cinématique, les quêtes commencent au début
            state = saved != null && saved.valid ? saved : new StoryState { valid = true, introDone = true };
            if (state.debrisCleared == null) state.debrisCleared = new List<int>();
            if (state.ruinsRepaired == null) state.ruinsRepaired = new List<int>();
            if (state.saga == null) state.saga = new List<string>();
            ApplyTools();
            if (Instance == null) return;
            Instance.BuildWorld();
            Instance.ApplyState();
        }

        /// <summary>Les outils améliorés chez Genzo.</summary>
        internal static void ApplyTools()
        {
            var plus = Life.LifeManager.State.plus;
            Harvestable.WoodHitBonus = plus.spiritAxe ? 2 : state.axeUpgrade ? 1 : 0;
            Harvestable.StoneHitBonus = plus.spiritPick ? 3 : state.pickUpgrade ? 2 : 0;
            Harvestable.OreChance = plus.spiritPick ? 0.6f : state.pickUpgrade ? 0.35f : 0f;
        }

        /// <summary>La quête en cours, pour le journal.</summary>
        public static string QuestText
        {
            get
            {
                if (Network.NetSession.IsClientOnly) return "L'histoire se joue chez l'hôte de la partie.";
                var i = Instance;
                if (i == null || i.quests == null) return "";
                if (state.quest >= i.quests.Length) return "✔ L'histoire est finie. Le village est debout, les neuf portails chantent, et il reste de la soupe.";
                var q = i.quests[state.quest];
                return $"<b>{q.title}</b>  (quête {state.quest + 1} sur {i.quests.Length})\n{q.intro}\n{i.ObjectivesText(q, out _)}";
            }
        }

        /// <summary>Quêtes de l'histoire : finies, et en tout (pour la jauge du journal).</summary>
        public static (int done, int total) QuestCount => Instance != null && Instance.quests != null ? (Mathf.Min(state.quest, Instance.quests.Length), Instance.quests.Length) : (0, 0);

        /// <summary>Où aller pour la quête, sur la carte du village (null = nulle part en particulier).</summary>
        public static Vector2? MapTarget
        {
            get
            {
                if (Instance == null || !state.introDone || Network.NetSession.IsClientOnly || Realms.RealmManager.InRealm) return null;
                var t = Instance.CurrentTarget();
                return t.HasValue && t.Value.x > 4000f ? StoryWorld.ForestStairs : t;
            }
        }

        /// <summary>Titre d'une quête (pour le menu Construire : "débloqué par…").</summary>
        public static string QuestTitle(int i)
        {
            var q = Instance != null ? Instance.quests : null;
            return q != null && i >= 0 && i < q.Length ? $"quête « {q[i].title} »" : "plus tard";
        }

        /// <summary>Quelque chose a changé (sceau, coffre…) : on regarde tout de suite si la quête avance.</summary>
        public void Recheck() => nextCheck = 0f;

        // ------------------------------------------------------------------ Le village en ruine

        void BuildWorld()
        {
            if (worldRoot != null) Destroy(worldRoot.gameObject);
            worldRoot = new GameObject("Village en ruine").transform;
            foreach (var s in sites) if (s.scene && s.obj != null) s.obj.SetActive(true);
            sites.Clear();
            debris.Clear();
            genzo = null;
            var game = VillageGame.Instance;

            for (int i = 0; i < StoryWorld.Sites.Length; i++)
            {
                var site = StoryWorld.Sites[i];
                int index = i;
                GameObject obj = null;
                bool scene = false;

                if (site.sceneRuin != null)
                {
                    obj = StoryWorld.FindSceneObject(site.sceneRuin, site.scenePos);
                    scene = obj != null;
                }
                if (obj == null)
                {
                    var whole = GameArt.Building(site.result);
                    var size = BuildingDatabase.Get(site.result).size;
                    var sprite = StoryWorld.Ruined(whole, "ruine_" + site.result + "_" + i, 11 + i * 7);
                    var sr = game.CreateSprite("Ruine : " + site.name, sprite ?? whole, new Vector3(site.origin.x + size.x / 2f, site.origin.y, 0f), worldRoot);
                    if (sprite == null) sr.color = new Color(0.55f, 0.5f, 0.5f);
                    var box = sr.gameObject.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(size.x - 0.2f, Mathf.Max(0.5f, size.y - 0.3f));
                    box.offset = new Vector2(0f, Mathf.Max(0.5f, size.y - 0.3f) / 2f);
                    obj = sr.gameObject;
                }

                var rep = obj.GetComponent<Repairable>();
                if (rep == null) rep = obj.AddComponent<Repairable>();
                rep.label = site.name;
                rep.cost = site.cost;
                rep.repaired = false;
                rep.onRepaired = p => RepairSite(index);
                rep.blocked = () => SiteBlocked(index);
                int inside = Interiors.RuinRooms.OfSite(i);
                rep.enter = inside >= 0 ? p => Interiors.InteriorManager.Instance?.EnterRuin(p, inside) : (System.Action<PlayerInteractor>)null;
                sites.Add((rep, obj, scene));
            }

            for (int j = 0; j < StoryWorld.DebrisSpots.Length; j++)
            {
                var sr = game.CreateSprite("Décombres", StoryWorld.DebrisSprite(j), StoryWorld.DebrisSpots[j], worldRoot);
                var box = sr.gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.1f, 0.5f);
                box.offset = new Vector2(0f, 0.25f);
                var d = sr.gameObject.AddComponent<Debris>();
                d.index = j;
                d.onCleared = x => { if (!state.debrisCleared.Contains(x.index)) state.debrisCleared.Add(x.index); };
                debris.Add(d);
            }

            BuildBoard();
            BuildTomb();
            BuildForestStairs();
            SetupTorii();
        }

        string SiteBlocked(int i)
        {
            var site = StoryWorld.Sites[i];
            if (state.quest < site.requires)
                return $"{Repairable.Capitalize(site.name)} : on s'en occupera plus tard dans l'histoire.";
            if (i == StoryWorld.SiteTransporter && !state.plansFound)
                return "Sans les plans du Transporteur, impossible de savoir comment le rebâtir…";
            var bm = BuildMode.Instance;
            if (bm != null && !bm.IsFree(site.result, site.origin))
                return "Une de tes constructions gêne : démolis-la d'abord (Construire → Démolir).";
            return null;
        }

        /// <summary>Le torii est créé par le VillageManager : il peut ne pas exister encore au tout premier instant.</summary>
        bool SetupTorii()
        {
            var shrine = SpiritCompanion.Shrine;
            if (shrine == null) return false;
            torii = shrine.GetComponent<Repairable>();
            if (torii == null) torii = shrine.gameObject.AddComponent<Repairable>();
            torii.label = "le torii du sanctuaire";
            torii.cost = StoryWorld.ToriiCost;
            torii.repaired = state.toriiRepaired;
            torii.onRepaired = p => RepairTorii();
            torii.blocked = null;
            return true;
        }

        void ApplyState()
        {
            ClearStage();
            var bm = BuildMode.Instance;
            for (int i = 0; i < sites.Count; i++)
            {
                var site = StoryWorld.Sites[i];
                var built = bm != null ? bm.At(site.origin) : null;
                bool done = state.ruinsRepaired.Contains(i) || (built != null && built.id == site.result);
                if (done && !state.ruinsRepaired.Contains(i)) state.ruinsRepaired.Add(i);
                if (done) HideSite(i);
            }
            for (int j = 0; j < debris.Count; j++)
            {
                if (debris[j] == null) continue;
                bool done = state.debrisCleared.Contains(j);
                if (!done && bm != null && !bm.IsFree(BuildingId.Cloture, VillageGame.Cell(StoryWorld.DebrisSpots[j]))) { done = true; state.debrisCleared.Add(j); }
                if (done) { Destroy(debris[j].gameObject); debris[j] = null; }
            }

            var fox = SpiritCompanion.Instance;
            if (fox != null && fox.Befriended) state.toriiRepaired = true; // ancienne sauvegarde : Kurama est déjà là
            SetToriiBroken(!state.toriiRepaired);

            if (state.ruinsRepaired.Contains(StoryWorld.SiteForge)) SpawnGenzo();
            if (rain != null) rain.intensity = state.quest == 0 ? 0.45f : 0f;
            RefreshTracker();
        }

        void HideSite(int i)
        {
            var s = sites[i];
            if (s.rep != null) s.rep.repaired = true;
            if (s.obj == null) return;
            if (s.scene) s.obj.SetActive(false);
            else Destroy(s.obj);
        }

        void SetToriiBroken(bool broken)
        {
            var shrine = SpiritCompanion.Shrine;
            if (shrine != null)
            {
                var whole = SpiritArt.Torii();
                var ruined = broken ? StoryWorld.Ruined(whole, "torii_brise", 5) : null;
                shrine.sprite = ruined != null ? ruined : whole;
                shrine.color = broken && ruined == null ? new Color(0.55f, 0.5f, 0.5f) : Color.white;
                if (torii != null) torii.repaired = !broken;
            }
            var fox = SpiritCompanion.Instance;
            if (fox != null && !fox.Befriended) fox.gameObject.SetActive(!broken); // Kurama se cache tant que son torii est brisé
        }

        void RepairSite(int i)
        {
            var site = StoryWorld.Sites[i];
            if (!state.ruinsRepaired.Contains(i)) state.ruinsRepaired.Add(i);
            HideSite(i);
            BuildMode.Instance?.Restore(site.result, site.origin);

            string title = $"{Repairable.Capitalize(site.name)} : réparé(e) !";
            switch (i)
            {
                case StoryWorld.SiteWell:
                    HUD.Instance?.ShowDialogue(title, "L'eau fraîche remonte du fond du puits. Chaque matin, il arrosera les parcelles plantées autour de lui.", 6f);
                    break;
                case StoryWorld.SiteStall:
                    HUD.Instance?.ShowDialogue(title, "L'étal est prêt ! Chaque matin, il te rapportera des pièces selon le nombre d'habitants.", 6f);
                    break;
                case StoryWorld.SiteForge:
                    SpawnGenzo();
                    HUD.Instance?.ShowDialogue(title, "Le four ronfle à nouveau ! Genzo, le vieux forgeron, essuie une larme. Va lui parler.", 6f);
                    break;
                case StoryWorld.SiteTransporter:
                    AudioManager.Play(Sfx.Spirit);
                    HUD.Instance?.ShowDialogue(title, "L'arche de pierre et de fer se dresse devant le vieux temple. Les cristaux brillent faiblement… Elle dort encore.", 7f);
                    break;
                default:
                    HUD.Instance?.ShowDialogue(title, "Quelqu'un viendra peut-être s'y installer demain matin…", 6f);
                    break;
            }
            Recheck();
        }

        void RepairTorii()
        {
            state.toriiRepaired = true;
            SetToriiBroken(false);
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.ShowDialogue("Le torii brille à nouveau", "Un petit renard aux yeux lumineux sort de l'ombre… Il fixe ton sac avec envie. Un radis lui ferait plaisir.", 7f);
            Recheck();
        }

        void OnYokaiVanishing(Yokai y, bool defeated)
        {
            if (defeated && state.quest == QYokai && !y.persistent) { state.yokaiHunted++; Recheck(); }
        }

        // ------------------------------------------------------------------ Tableau, tombe, escalier du temple

        void BuildBoard()
        {
            var sprite = PackArt.Load("Decor/Tableau") ?? GameArt.Building(BuildingId.Banniere);
            var sr = VillageGame.Instance.CreateSprite("Tableau du village", sprite, StoryWorld.BoardSpot, worldRoot);
            var box = sr.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.7f, 0.4f);
            box.offset = new Vector2(0f, 0.2f);
            var prop = sr.gameObject.AddComponent<StoryProp>();
            prop.hint = p => "Lire le tableau du village (demandes, rumeurs)";
            prop.use = p => { state.boardRead = true; Recheck(); Plus.VillageLife.OpenBoard(ShowBoard); return true; };
        }

        void ShowBoard()
        {
            state.boardRead = true;
            int beauty = BuildMode.Instance != null ? BuildingDatabase.Beauty(BuildMode.Instance.Buildings) : 0;
            int people = VillageManager.Instance != null ? VillageManager.Instance.Residents.Count : 0;
            string now = quests != null && state.quest < quests.Length ? $"Quête : {quests[state.quest].title}. {quests[state.quest].intro}" : "Toutes les quêtes sont finies !";
            HUD.Instance?.ShowDialogue("Tableau du village", $"Habitants : {people}  ·  Beauté : {beauty}\n{now}", 9f);
            Recheck();
        }

        void BuildTomb()
        {
            var tomb = StoryWorld.FindSceneObject(StoryWorld.TombName, StoryWorld.TombPos);
            if (tomb == null)
            {
                var sr = VillageGame.Instance.CreateSprite("Tombe du gardien", StoryWorld.Stele(), StoryWorld.TombPos, worldRoot);
                var box = sr.gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.8f, 0.5f);
                box.offset = new Vector2(0f, 0.25f);
                tomb = sr.gameObject;
            }
            var prop = tomb.GetComponent<StoryProp>();
            if (prop == null) prop = tomb.AddComponent<StoryProp>();
            prop.hint = p =>
            {
                if (state.journalFound) return "La tombe du dernier gardien";
                if (state.quest < QGardien) return "Une vieille tombe couverte de mousse";
                return IsNight ? "Examiner la tombe du gardien (une lueur bleue y danse)" : "La tombe du gardien (Kurama a parlé d'une lueur, la nuit)";
            };
            prop.use = p =>
            {
                if (state.journalFound || state.quest < QGardien)
                {
                    HUD.Instance?.ShowDialogue("Tombe", "« Ici repose le dernier gardien du Transporteur. »", 4f);
                    return true;
                }
                if (!IsNight)
                {
                    HUD.Instance?.ShowDialogue("Tombe du gardien", "Rien de spécial en plein jour… Kurama disait que la lueur n'apparaît que la nuit.", 5f);
                    return true;
                }
                state.journalFound = true;
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.ShowDialogue("Journal du gardien",
                    "Sous une pierre qui brille, un vieux carnet : « Notre Transporteur reliait le village au monde des esprits. La grande tempête l'a brisé. " +
                    "J'ai caché ses plans sous le temple de la forêt, au sud-ouest, là où dorment le fer et les cristaux. Que celui qui les trouve rallume la porte. »", 14f);
                Recheck();
                return true;
            };
        }

        void BuildForestStairs()
        {
            var game = VillageGame.Instance;
            if (!state.stairsCleared)
            {
                var sr = game.CreateSprite("Escalier effondré", StoryWorld.DebrisSprite(9, 32), StoryWorld.ForestStairs, worldRoot);
                var box = sr.gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.8f, 0.6f);
                box.offset = new Vector2(0f, 0.3f);
                var rep = sr.gameObject.AddComponent<Repairable>();
                rep.label = "l'escalier effondré";
                rep.cost = StoryWorld.StairsCost;
                rep.blocked = () => state.quest < QTemple ? "Des pierres bouchent un vieil escalier… On dirait qu'il descend sous le temple." : null;
                rep.onRepaired = p =>
                {
                    state.stairsCleared = true;
                    Destroy(sr.gameObject);
                    SpawnStairs();
                    HUD.Instance?.ShowDialogue("L'escalier est dégagé", "Tu étayes la voûte avec des poutres. Un escalier s'enfonce dans le noir, sous le temple…", 6f);
                    Recheck();
                };
                return;
            }
            SpawnStairs();
        }

        void SpawnStairs()
        {
            var sr = VillageGame.Instance.CreateSprite("Escalier du temple", StoryWorld.Stairs(false), StoryWorld.ForestStairs, worldRoot, -40);
            var box = sr.gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.8f, 1f);
            box.offset = new Vector2(0f, 0.6f);
            var prop = sr.gameObject.AddComponent<StoryProp>();
            prop.hint = p => "Descendre dans la grotte";
            prop.use = p => { CaveDungeon.Instance?.Enter(); Recheck(); return true; };
        }

        static bool IsNight => DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight;

        // ------------------------------------------------------------------ Genzo et la forge

        void SpawnGenzo()
        {
            if (genzo != null) return;
            var game = VillageGame.Instance;
            var pos = StoryWorld.GenzoSpot;
            genzo = new GameObject("Genzo (forgeron)");
            genzo.transform.SetParent(worldRoot, false);
            genzo.transform.position = pos;
            game.CreateSprite("Corps", null, pos, genzo.transform);
            var col = genzo.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            var visual = genzo.AddComponent<CharacterVisual>();
            visual.external = true;
            visual.externalFacing = Vector2.down;
            var look = CharacterArt.Presets[0].look;
            look.name = "Genzo";
            int idx = PackArt.VillagerIndexOf("Master");
            if (idx < 0) idx = PackArt.VillagerIndexOf("OldMan");
            look.style = idx >= 0 ? CharacterAppearance.StyleVillagerBase + idx : CharacterAppearance.StyleCustom;
            visual.Apply(look);
            var prop = genzo.AddComponent<StoryProp>();
            prop.hint = p => "Parler à Genzo (forgeron)";
            prop.use = p => { OpenForge(p); return true; };
        }

        static readonly Cost[] LingotCost = { new Cost(ItemId.Minerai, 2), new Cost(ItemId.Bois, 1) };
        const int ToolLingots = 3, ToolCoins = 20;

        /// <summary>Parler à Genzo ou utiliser la forge.</summary>
        public static void OpenForge(PlayerInteractor p)
        {
            if (SagaTalk("genzo")) return;
            if (!state.genzoMet)
            {
                state.genzoMet = true;
                HUD.Instance?.ShowDialogue("Genzo",
                    "« Merci, voyageur ! Cette forge, c'est toute ma vie. Mais sans minerai de fer, je ne peux rien forger… " +
                    "Autrefois, on en trouvait sous le temple de la forêt, au sud-ouest. »", 10f);
                Instance?.Recheck();
                return;
            }
            if (state.quest < QCave && p.Inventory.Count(ItemId.Minerai) == 0 && state.lingotsForged == 0)
            {
                HUD.Instance?.ShowDialogue("Genzo", "« Pas de minerai, pas de fer ! Il paraît que la roche, sous le temple de la forêt, en est pleine… »", 6f);
                return;
            }
            Plus.ForgeUI.Open(p, GenzoEntries(p.Inventory));
        }

        /// <summary>Ce que seul Genzo sait faire : le lingot au bois, et les outils de fer et d'esprit.</summary>
        static List<ShopUI.Entry> GenzoEntries(Inventory inv) => new List<ShopUI.Entry>
        {
            new ShopUI.Entry
            {
                icon = ItemDatabase.Icon(ItemId.Lingot),
                label = () => $"<b>Lingot de fer</b>   <size=18>(tu en as {inv.Count(ItemId.Lingot)})</size>\n<size=19>{Plus.Arsenal.CostLine(LingotCost)}</size>",
                onClick = () =>
                {
                    if (!inv.Pay(LingotCost)) { HUD.Instance?.Toast("Il manque : " + inv.MissingText(LingotCost)); return; }
                    inv.Add(ItemId.Lingot, 1);
                    state.lingotsForged++;
                    AudioManager.Play(Sfx.Build);
                    Instance?.Recheck();
                },
            },
            ToolEntry(inv, "Hache de fer", "arbres en 2 coups", ItemDatabase.Icon(ItemId.HacheFer), () => state.axeUpgrade, () => state.axeUpgrade = true),
            ToolEntry(inv, "Pioche de fer", "rochers en 2 coups, et du minerai", Plus.ArsenalArt.PickIcon(2), () => state.pickUpgrade, () => state.pickUpgrade = true),
            ToolEntry(inv, "Grand arrosoir", "3 parcelles d'un coup", ItemDatabase.Icon(ItemId.Planche), () => Plus.P.S.ironCan, () => Plus.P.S.ironCan = true),
            SpiritTool(inv, "Hache d'esprit", "arbres en 1 coup", ItemDatabase.Icon(ItemId.HacheTonnerre), () => state.axeUpgrade, () => Plus.P.S.spiritAxe, () => Plus.P.S.spiritAxe = true),
            SpiritTool(inv, "Pioche d'esprit", "rochers en 1 coup, plus de minerai", Plus.ArsenalArt.PickIcon(4), () => state.pickUpgrade, () => Plus.P.S.spiritPick, () => Plus.P.S.spiritPick = true),
        };

        static ShopUI.Entry ToolEntry(Inventory inv, string name, string what, Sprite icon, Func<bool> owned, Action give) => new ShopUI.Entry
        {
            icon = icon,
            label = () => owned() ? $"✔ <b>{name}</b>\n<size=18><color=#ffd98a>{what}</color> · déjà forgée</size>"
                : $"<b>{name}</b>  <size=18>{what}</size>\n<size=19><color={(inv.Has(ItemId.Lingot, ToolLingots) && inv.Coins >= ToolCoins ? "#a8e89a" : "#ffb09a")}>{ToolLingots} lingots de fer + {ToolCoins} pièces</color></size>",
            onClick = () =>
            {
                if (owned()) return;
                if (!inv.Has(ItemId.Lingot, ToolLingots) || inv.Coins < ToolCoins) { HUD.Instance?.Toast($"Il faut {ToolLingots} lingots de fer et {ToolCoins} pièces."); return; }
                inv.Remove(ItemId.Lingot, ToolLingots);
                inv.SpendCoins(ToolCoins);
                give();
                ApplyTools();
                AudioManager.Play(Sfx.Build);
                HUD.Instance?.Toast($"Genzo t'a forgé : {name} !", 3f);
                Instance?.Recheck();
            },
        };

        static readonly Cost[] SpiritCost = { new Cost(ItemId.Lingot, 3), new Cost(ItemId.Cristal, 2) };

        /// <summary>Les outils d'esprit : il faut déjà l'outil de fer.</summary>
        static ShopUI.Entry SpiritTool(Inventory inv, string name, string what, Sprite icon, Func<bool> iron, Func<bool> owned, Action give) => new ShopUI.Entry
        {
            icon = icon,
            label = () => owned() ? $"✔ <b>{name}</b>\n<size=18><color=#ffd98a>{what}</color> · déjà forgée</size>"
                : iron() ? $"<b>{name}</b>  <size=18>{what}</size>\n<size=19>{Plus.Arsenal.CostLine(SpiritCost)}</size>"
                : $"<color=#b8a8c4><b>{name}</b>  <size=18>{what}</size>\n<size=18>Forge d'abord l'outil de fer</size></color>",
            onClick = () =>
            {
                if (owned()) return;
                if (!iron()) { HUD.Instance?.Toast("Genzo : « Commence par l'outil de fer, je le renforcerai ensuite. »"); return; }
                if (!inv.Pay(SpiritCost)) { HUD.Instance?.Toast("Il manque : " + inv.MissingText(SpiritCost)); return; }
                give();
                ApplyTools();
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.Toast($"Genzo t'a forgé : {name} !", 3f);
            },
        };

        // ------------------------------------------------------------------ Le Transporteur

        public static string TransporterHint(PlayerInteractor p)
        {
            if (state.transporterAwake)
                return Realms.RealmManager.Enabled ? "Passer le Transporteur (vers les autres mondes)" : "Le Transporteur (le passage s'ouvrira bientôt)";
            if (state.quest < QAwaken) return "Le Transporteur (il dort)";
            if (state.soulsGiven < SoulsNeeded)
                return p.Inventory.Has(ItemId.AmeYokai, 1)
                    ? $"Offrir une âme de yokai au Transporteur ({state.soulsGiven}/{SoulsNeeded})"
                    : $"Le Transporteur a besoin d'âmes de yokai ({state.soulsGiven}/{SoulsNeeded})";
            return IsNight ? "Réveiller le Transporteur" : "Le Transporteur attend la nuit pour s'éveiller";
        }

        public const int SoulsNeeded = 5;

        public static bool UseTransporter(PlayerInteractor p)
        {
            if (state.transporterAwake)
            {
                if (Realms.RealmManager.Enabled && Realms.RealmManager.Instance != null) { Realms.RealmManager.Instance.GoToHub(); return true; }
                HUD.Instance?.ShowDialogue("Kurama", "« Le passage tremble encore… Il faudra un peu de temps avant qu'il nous emmène de l'autre côté. Bientôt ! »", 6f);
                return true;
            }
            if (state.quest < QAwaken)
            {
                HUD.Instance?.ShowDialogue("Le Transporteur", "L'arche est froide et silencieuse. Kurama saura sûrement comment la réveiller.", 5f);
                return true;
            }
            if (state.soulsGiven < SoulsNeeded)
            {
                int give = Mathf.Min(p.Inventory.Count(ItemId.AmeYokai), SoulsNeeded - state.soulsGiven);
                if (give <= 0) { HUD.Instance?.Toast("Il faut des âmes de yokai (chasse les yokai la nuit)."); return false; }
                p.Inventory.Remove(ItemId.AmeYokai, give);
                state.soulsGiven += give;
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.Toast($"Les cristaux de l'arche brillent un peu plus… ({state.soulsGiven}/{SoulsNeeded})", 3f);
                Instance?.Recheck();
                return true;
            }
            if (!IsNight)
            {
                HUD.Instance?.ShowDialogue("Kurama", "« L'arche est pleine d'énergie… Mais les portes des esprits ne s'ouvrent que la nuit. Reviens quand la lune sera levée ! »", 6f);
                return true;
            }
            state.transporterAwake = true;
            AudioManager.Play(Sfx.Spirit);
            if (Instance != null) Instance.StartCoroutine(Instance.AwakenFlash());
            HUD.Instance?.ShowDialogue("Le Transporteur s'éveille !",
                "Un tourbillon de lumière bleue s'ouvre sous l'arche. Kurama : « Tu as réussi ! De l'autre côté… ce sont les autres mondes. Passe sous l'arche quand tu veux ! »", 10f);
            Instance?.Recheck();
            return true;
        }

        IEnumerator AwakenFlash()
        {
            if (DayNightCycle.Frozen) yield break;
            DayNightCycle.Frozen = true;
            for (int k = 0; k < 3; k++)
            {
                DayNightCycle.Instance?.SetFrozenLight(new Color(0.6f, 0.85f, 1f), 1.5f);
                yield return new WaitForSeconds(0.08f);
                DayNightCycle.Instance?.RefreshLight();
                yield return new WaitForSeconds(0.12f);
            }
            DayNightCycle.Frozen = false;
            DayNightCycle.Instance?.RefreshLight();
        }

        // ------------------------------------------------------------------ Quêtes

        static int Count(ItemId id) => Player != null ? Player.Inventory.Count(id) : 0;

        static int Built(params BuildingId[] ids)
        {
            int n = 0;
            if (BuildMode.Instance != null)
                foreach (var b in BuildMode.Instance.Buildings)
                    if (b != null && Array.IndexOf(ids, b.id) >= 0) n++;
            return n;
        }

        static int Residents => VillageManager.Instance != null ? VillageManager.Instance.Residents.Count : 0;
        /// <summary>Les habitants, Rimuru compris.</summary>
        static int Population => Residents + (Life.LifeManager.State.rimuruArrived ? 1 : 0);

        static int PlotsPlanted() => CountPlots(false);
        static int PlotsWatered() => CountPlots(true);

        static int CountPlots(bool watered)
        {
            int n = 0;
            if (BuildMode.Instance == null) return 0;
            foreach (var b in BuildMode.Instance.Buildings)
            {
                var c = b != null ? b.GetComponent<CropPlot>() : null;
                if (c != null && !c.IsEmpty && (!watered || c.Watered || c.Growth > 0)) n++;
            }
            return n;
        }
        static int Beauty => BuildMode.Instance != null ? BuildingDatabase.Beauty(BuildMode.Instance.Buildings) : 0;
        static int Repaired(int site) => state.ruinsRepaired.Contains(site) ? 1 : 0;
        static Vector2? SiteSpot(int site) => StoryWorld.Sites[site].Center;

        static Vector2? NearestDebris()
        {
            var p = Player;
            if (p == null || Instance == null) return null;
            Vector2? best = null;
            float bestD = float.MaxValue;
            foreach (var d in Instance.debris)
            {
                if (d == null) continue;
                float dist = Vector2.Distance(p.transform.position, d.transform.position);
                if (dist < bestD) { bestD = dist; best = d.transform.position; }
            }
            return best;
        }

        bool ObjectiveDone(QuestDef q, int i) => (state.objectivesDone & (1 << i)) != 0 || q.objectives[i].progress() >= q.objectives[i].target;

        void Check()
        {
            if (Plus.SceneUI.Playing || Cinema.Playing) return; // on finit d'abord la conversation (ou la cinématique)
            if (completing || !state.introDone || quests == null || state.quest >= quests.Length) { RefreshTracker(); return; }
            var q = quests[state.quest];
            bool all = true;
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (ObjectiveDone(q, i)) state.objectivesDone |= 1 << i; // un objectif atteint reste atteint
                else all = false;
            }
            RefreshTracker();
            if (all) StartCoroutine(Complete(q));
        }

        IEnumerator Complete(QuestDef q)
        {
            completing = true;
            var p = Player;
            var reward = new List<string>();
            if (q.coins > 0) { p.Inventory.AddCoins(q.coins); reward.Add($"{q.coins} pièces"); }
            foreach (var c in q.items) { p.Inventory.Add(c.item, c.amount); reward.Add($"{c.amount} {ItemDatabase.Name(c.item)}"); }
            q.onComplete?.Invoke();
            AudioManager.Play(Sfx.Coin);
            HUD.Instance?.ShowDialogue($"Quête terminée : {q.title}", (reward.Count > 0 ? "Récompense : " + string.Join(", ", reward) + ". " : "") + (q.afterText ?? ""), 7f);

            state.quest++;
            state.objectivesDone = 0;
            state.saga.Clear();
            RefreshTracker();
            yield return new WaitForSeconds(7.5f);
            completing = false;
            AnnounceQuest();
            Check();
        }

        void AnnounceQuest()
        {
            if (quests == null || state.quest >= quests.Length) return;
            var q = quests[state.quest];
            AudioManager.Play(Sfx.Spirit);
            string act = string.IsNullOrEmpty(q.act) ? "" : $"<size=32><color=#ffd98a>{q.act}</color></size>\n";
            HUD.Instance?.ShowDialogue($"{q.speaker} : {q.title}", act + q.intro, 10f);
        }

        // ------------------------------------------------------------------ Suivi des quêtes (en haut à droite) et flèche

        GameObject tracker;
        Text trackerTitle, trackerBody, trackerWay;
        Image trackerBg;
        SpriteRenderer arrow;
        // « En ce moment » : les buts du moment, sous l'histoire (voir Plus/Goals.cs)
        Image nowBg;
        Text nowBody;
        float trackerHeight;

        void BuildTracker()
        {
            var canvas = UIFactory.CreateCanvas("Suivi des quêtes", 5);
            canvas.transform.SetParent(transform, false);
            trackerBg = UIFactory.Plate(canvas.transform, "Quête");
            trackerBg.raycastTarget = false;
            tracker = trackerBg.gameObject;
            trackerTitle = UIFactory.Label(trackerBg.transform, "", 27, TextAnchor.UpperLeft);
            trackerTitle.color = UIFactory.AccentColor;
            trackerTitle.raycastTarget = false;
            trackerTitle.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -18f), new Vector2(555f, 40f));
            trackerBody = UIFactory.Label(trackerBg.transform, "", 22, TextAnchor.UpperLeft);
            trackerBody.raycastTarget = false;
            trackerBody.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -58f), new Vector2(555f, 300f));
            trackerWay = UIFactory.Label(trackerBg.transform, "", 22, TextAnchor.LowerLeft);
            trackerWay.raycastTarget = false;
            trackerWay.color = new Color(0.62f, 0.86f, 1f);
            trackerWay.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 14f), new Vector2(555f, 30f));

            nowBg = UIFactory.Plate(canvas.transform, "En ce moment");
            nowBg.raycastTarget = false;
            nowBg.color = new Color(0.86f, 0.92f, 1f, 0.9f);
            var nowTitle = UIFactory.Label(nowBg.transform, "En ce moment", 22, TextAnchor.UpperLeft);
            nowTitle.color = new Color(0.62f, 0.86f, 1f);
            nowTitle.raycastTarget = false;
            nowTitle.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(555f, 30f));
            nowBody = UIFactory.Label(nowBg.transform, "", 20, TextAnchor.UpperLeft);
            nowBody.raycastTarget = false;
            nowBody.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -46f), new Vector2(555f, 140f));
            nowBg.gameObject.SetActive(false);
        }

        void RefreshTracker()
        {
            if (trackerBg == null || quests == null) return;
            int lines;
            if (state.quest >= quests.Length)
            {
                trackerTitle.text = "Le village renaît !";
                trackerBody.text = "L'histoire est finie… mais pas les gens !\nBeaucoup de voisins ont encore des quêtes pour toi.";
                lines = 3;
            }
            else
            {
                var q = quests[state.quest];
                trackerTitle.text = q.title;
                trackerBody.text = ObjectivesText(q, out lines);
            }
            // Où aller : la distance et la direction, sous les objectifs
            string way = "";
            var p = Player;
            var target = ArrowTarget();
            if (p != null && target.HasValue) way = "➜ " + Plus.Goals.Way((Vector2)p.transform.position, target.Value);
            trackerWay.text = way;
            trackerHeight = 78f + lines * 30f + (way.Length > 0 ? 32f : 0f);
            trackerBg.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -208f), new Vector2(600f, trackerHeight));
            RefreshNow();
        }

        /// <summary>Le cadre « En ce moment » : les deux buts du moment les plus pressés.</summary>
        void RefreshNow()
        {
            if (nowBg == null) return;
            var goals = Plus.Goals.Now;
            if (goals.Count == 0) { nowBg.gameObject.SetActive(false); return; }
            var sb = new System.Text.StringBuilder();
            int lines = 0;
            for (int i = 0; i < goals.Count && i < 2; i++)
            {
                string line = goals[i].text;
                sb.Append("• ").Append(line).Append('\n');
                lines += 1 + StripTags(line).Length / 50;
            }
            nowBody.text = sb.ToString().TrimEnd();
            nowBg.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -208f - trackerHeight - 8f), new Vector2(600f, 62f + lines * 27f));
            nowBg.gameObject.SetActive(tracker != null && tracker.activeSelf);
        }

        static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "");

        string ObjectivesText(QuestDef q, out int lines)
        {
            var sb = new System.Text.StringBuilder();
            lines = 0;
            bool waiting = false;
            for (int i = 0; i < q.objectives.Length; i++)
            {
                var o = q.objectives[i];
                bool done = ObjectiveDone(q, i);
                if (o.step != null && waiting) break; // la suite se découvre en avançant
                waiting |= !done;
                string count = o.target > 1 ? $" ({(done ? o.target : Mathf.Min(o.progress(), o.target))}/{o.target})" : "";
                string line = o.text + count;
                sb.Append(done ? "<color=#8fe08f>✔ " : "• ").Append(line).Append(done ? "</color>" : "").Append('\n');
                lines += 1 + line.Length / 46;
            }
            return sb.ToString().TrimEnd();
        }

        void BuildArrow()
        {
            arrow = VillageGame.Instance.CreateSprite("Flèche de quête", StoryWorld.Arrow(), Vector3.zero, transform, 450, lit: false);
            arrow.enabled = false;
        }

        /// <summary>Où aller pour l'objectif en cours (null = nulle part en particulier).</summary>
        Vector2? CurrentTarget()
        {
            if (quests == null || state.quest >= quests.Length) return null;
            var q = quests[state.quest];
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (ObjectiveDone(q, i) || q.objectives[i].where == null) continue;
                var w = q.objectives[i].where();
                if (w.HasValue) return w;
            }
            return null;
        }

        /// <summary>Où mène la flèche de l'histoire (grotte comprise), ou null.</summary>
        Vector2? ArrowTarget()
        {
            var p = Player;
            bool away = Realms.RealmManager.InRealm && (quests == null || state.quest >= quests.Length || quests[state.quest].steps == null); // une quête du village
            Vector2? target = p != null && !Plus.Zones.InZone && !away ? CurrentTarget() : null;
            if (target.HasValue)
            {
                bool targetInCave = target.Value.x > 4000f;
                if (targetInCave && !CaveDungeon.InCave) target = StoryWorld.ForestStairs; // il faut d'abord descendre
                else if (!targetInCave && CaveDungeon.InCave) target = CaveDungeon.World(new Vector2(4f, 0.5f)); // il faut d'abord remonter
            }
            return target;
        }

        void UpdateArrow(bool visible)
        {
            var p = Player;
            Vector2? target = visible ? ArrowTarget() : null;
            // Rien à faire pour l'histoire ici : la flèche (bleue) mène au premier but du moment
            bool side = false;
            if (!target.HasValue && visible && p != null && Plus.P.Outside)
            {
                target = Plus.Goals.FirstPlace;
                side = target.HasValue;
            }
            if (!target.HasValue) { arrow.enabled = false; return; }
            Vector2 from = (Vector2)p.transform.position + new Vector2(0f, 0.6f);
            Vector2 d = target.Value - from;
            if (d.magnitude < 3f) { arrow.enabled = false; return; }
            d.Normalize();
            arrow.enabled = true;
            arrow.transform.position = from + d * 1.5f;
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float a = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            arrow.color = side ? new Color(0.55f, 0.82f, 1f, a) : new Color(1f, 1f, 1f, a);
        }

        void Update()
        {
            if (torii == null && SetupTorii())
            {
                var fox = SpiritCompanion.Instance;
                if (fox != null && fox.Befriended) state.toriiRepaired = true;
                SetToriiBroken(!state.toriiRepaired);
            }

            bool client = Network.NetSession.IsClientOnly; // en coop, l'histoire se joue chez l'hôte (pour l'instant)
            bool started = SaveSystem.Instance != null && SaveSystem.Instance.GameStarted;

            if (introPlaying)
            {
                var kb = Keyboard.current;
                var pad = Gamepad.current;
                if ((kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)))
                {
                    VillageGame.ConsumeEscape();
                    skip = true;
                }
            }
            else if (started && !client && !state.introDone && !pendingIntro)
            {
                // Partie enregistrée pendant la cinématique : on la rejoue si rien n'a commencé, sinon les quêtes reprennent
                if (state.quest == 0 && state.debrisCleared.Count == 0 && state.ruinsRepaired.Count == 0 && !state.toriiRepaired) pendingIntro = true;
                else { state.introDone = true; AnnounceQuest(); }
            }
            else if (pendingIntro && started && !VillageGame.UIBlocking && !client)
            {
                pendingIntro = false;
                StartCoroutine(Intro());
            }

            bool show = started && state.introDone && !introPlaying && !VillageGame.UIBlocking && !client;
            if (tracker != null) tracker.SetActive(show);
            if (nowBg != null && !show && nowBg.gameObject.activeSelf) nowBg.gameObject.SetActive(false);
            if (arrow != null) UpdateArrow(show);

            if (started && !client) TickSaga();
            if (started && !introPlaying && !client && Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                Check();
            }
        }

        // ------------------------------------------------------------------ Cinématique d'arrivée

        Text caption;
        Image fade, flash;

        IEnumerator Intro()
        {
            introPlaying = true;
            skip = false;
            VillageGame.SetBlocking(this, true);

            var player = Player;
            var rb = player.GetComponent<Rigidbody2D>();
            var visual = player.GetComponent<CharacterVisual>();
            var cam = FindAnyObjectByType<CameraFollow2D>();
            var oldTarget = cam != null ? cam.target : null;
            float oldSmooth = cam != null ? cam.smoothTime : 0.15f;
            var dummy = new GameObject("Caméra de la cinématique").transform;
            string playerName = visual != null && !string.IsNullOrEmpty(visual.Current.name) ? visual.Current.name : "Toi";

            // Interface : on cache le HUD, on ajoute les bandes noires
            var hidden = new List<Canvas>();
            if (HUD.Instance != null)
                foreach (var c in HUD.Instance.GetComponentsInChildren<Canvas>()) if (c.enabled) { c.enabled = false; hidden.Add(c); }
            var mobile = FindAnyObjectByType<MobileControls>();
            bool mobileWasOn = mobile != null && mobile.controlsRoot != null && mobile.controlsRoot.activeSelf;
            if (mobileWasOn) mobile.controlsRoot.SetActive(false);
            var overlay = BuildOverlay();

            // Tempête
            DayNightCycle.Frozen = true;
            StormLight();
            rain.intensity = 1f;

            Vector2 start = new Vector2(0f, -9f), stop = new Vector2(0f, -1.5f);
            if (rb != null) rb.simulated = false;
            if (visual != null) { visual.external = true; visual.externalFacing = Vector2.up; visual.externalMoving = false; }
            player.transform.position = start;
            dummy.position = start;
            if (cam != null) { cam.target = dummy; cam.smoothTime = 0.05f; cam.Snap(); }

            Say("Après des jours de marche à travers la tempête…");
            yield return Hold(3f);

            // On arrive au village
            Say("… enfin. Le village de mes ancêtres.");
            if (visual != null) visual.externalMoving = true;
            for (float t = 0f; t < 4.5f && !skip; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - t / 1.5f));
                player.transform.position = Vector2.Lerp(start, stop, t / 4.5f);
                dummy.position = player.transform.position;
                if (t < 2f && t + Time.deltaTime >= 2f) StartCoroutine(Lightning());
                yield return null;
            }
            fade.color = Color.clear;
            player.transform.position = stop;
            if (visual != null) visual.externalMoving = false;
            if (cam != null) cam.smoothTime = 0.6f;

            // On découvre les ruines
            dummy.position = new Vector2(-2.5f, 1.2f);
            Say("Les maisons se sont effondrées…");
            yield return Hold(3f);

            dummy.position = new Vector2(2f, -4.5f);
            StartCoroutine(Lightning());
            Say("La tempête a tout emporté. Le puits, le marché, la forge…");
            yield return Hold(3.2f);

            dummy.position = SpiritCompanion.Shrine != null ? (Vector2)SpiritCompanion.Shrine.transform.position + new Vector2(0f, 1f) : new Vector2(3.5f, 4f);
            Say("Même le vieux sanctuaire est brisé.");
            yield return Hold(3f);

            dummy.position = new Vector2(-1f, 10f);
            Say("Et là-haut… cette étrange arche de pierre, renversée devant le vieux temple.");
            yield return Hold(3.4f);

            // On décide de tout reconstruire
            dummy.position = player.transform.position;
            if (visual != null) visual.externalFacing = Vector2.down;
            Say($"{playerName} : « Je vais le reconstruire. Pierre après pierre. »");
            yield return Hold(3.2f);
            StartCoroutine(Lightning());
            Say("Mais d'abord… il me faut un abri contre la tempête.");
            yield return Hold(2.8f);

            // Fin (ou cinématique passée)
            player.transform.position = stop;
            if (rb != null) { rb.position = stop; rb.simulated = true; rb.linearVelocity = Vector2.zero; }
            if (visual != null) visual.external = false;
            if (cam != null) { cam.target = oldTarget != null ? oldTarget : player.transform; cam.smoothTime = oldSmooth; cam.Snap(); }
            Destroy(dummy.gameObject);
            Destroy(overlay);
            foreach (var c in hidden) if (c != null) c.enabled = true;
            if (mobileWasOn && mobile != null) mobile.controlsRoot.SetActive(true);
            DayNightCycle.Frozen = false;
            DayNightCycle.Instance?.RefreshLight();
            rain.intensity = 0.45f; // il pleut encore tant qu'on n'a pas d'abri

            VillageGame.SetBlocking(this, false);
            introPlaying = false;
            state.introDone = true;
            AnnounceQuest();
            RefreshTracker();
        }

        IEnumerator Hold(float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime) yield return null;
        }

        void Say(string text)
        {
            if (caption != null) caption.text = text;
        }

        static void StormLight() => DayNightCycle.Instance?.SetFrozenLight(new Color(0.45f, 0.5f, 0.72f), 0.5f);

        IEnumerator Lightning()
        {
            AudioManager.Play(Sfx.Hit);
            for (int k = 0; k < 2; k++)
            {
                DayNightCycle.Instance?.SetFrozenLight(new Color(0.9f, 0.95f, 1f), 1.4f);
                if (flash != null) flash.color = new Color(1f, 1f, 1f, 0.55f);
                yield return new WaitForSeconds(0.06f);
                StormLight();
                if (flash != null) flash.color = Color.clear;
                yield return new WaitForSeconds(0.09f);
            }
            if (!introPlaying) DayNightCycle.Instance?.RefreshLight();
        }

        GameObject BuildOverlay()
        {
            var canvas = UIFactory.CreateCanvas("Cinématique", 95);
            var t = canvas.transform;

            flash = UIFactory.Panel(t, "Éclair", Color.clear);
            flash.rectTransform.Stretch();
            flash.raycastTarget = false;

            var top = UIFactory.Panel(t, "Bande du haut", Color.black);
            top.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 150f));
            var bottom = UIFactory.Panel(t, "Bande du bas", Color.black);
            bottom.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 170f));

            fade = UIFactory.Panel(t, "Fondu", Color.black);
            fade.rectTransform.Stretch();
            fade.raycastTarget = false;

            caption = UIFactory.Label(t, "", 36);
            caption.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1500f, 90f));

            var skipBtn = UIFactory.MakeButton(t, "Passer ▶", () => skip = true, 26);
            skipBtn.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -40f), new Vector2(200f, 70f));
            return canvas.gameObject;
        }
    }
}
