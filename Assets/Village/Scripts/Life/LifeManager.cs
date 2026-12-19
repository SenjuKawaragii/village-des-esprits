using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.Life
{
    public enum Season { Printemps, Ete, Automne, Hiver }
    public enum Weather { Soleil, Pluie, Orage, Neige }

    /// <summary>Ce que la sauvegarde retient de la vie du village.</summary>
    [Serializable]
    public class LifeState
    {
        public bool valid;
        // Rimuru
        public bool rimuruArrived, rimuruFollowing;
        public int rimuruFriend, rimuruTalkDay, rimuruGiftDay, rimuruRewards;
        // Kurama
        public int kitsuXp, kitsuPetDay, kitsuShieldDay;
        public int kuramaLook; // sa forme : 0 = pas encore choisie (Braise), 1 à 6 = Spirits/KuramaArt, -1 = le petit renard d'origine
        public List<int> kuramaForms = new List<int>(); // les transformations débloquées (voir KitsuPowers)
        // Météo et fêtes
        public int weather, weatherDay, festivalDay;
        // Onsen
        public int onsenDay;
        // Le coffre partagé (tous les coffres du village ouvrent le même)
        public List<ItemStack> storage = new List<ItemStack>();
        // Grandes améliorations : compétences, donjons, musée, rumeurs… (dossier Plus)
        public Plus.PlusState plus = new Plus.PlusState();
    }

    /// <summary>
    /// La vie du village :
    /// - Saisons de 7 jours (printemps, été, automne, hiver), avec leurs couleurs et leurs particules.
    /// - Météo du jour : soleil, pluie (arrose les cultures), orage (plus de yokai la nuit), neige.
    /// - Une fête par saison, le 4e jour : hanami, tanabata, tsukimi, nouvel an.
    /// - L'onsen, le coffre partagé, l'établi, l'étang du village.
    /// Rimuru (RimuruNpc), les pouvoirs de Kurama (Spirits/KitsuPowers) et la pêche (Fishing) ont leurs fichiers.
    /// </summary>
    public class LifeManager : MonoBehaviour
    {
        public static LifeManager Instance { get; private set; }
        static LifeState state = new LifeState { valid = true };
        public static LifeState State => state;

        public const int SeasonLength = 7, FestivalDayOfSeason = 4;

        // ------------------------------------------------------------------ Démarrage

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
            var go = new GameObject("Vie du village");
            go.AddComponent<LifeManager>();
            go.AddComponent<Fishing>();
        }

        WeatherFX fx;
        Transform festivalRoot;
        float nextFlash, nextLantern;
        bool hooked;
        int shownSeason = -1;

        void Awake()
        {
            Instance = this; // l'état (static) est remis à zéro par NewGame / Restore, pas ici : un chargement peut passer avant
        }

        void Start()
        {
            fx = new GameObject("Météo").AddComponent<WeatherFX>();
            fx.transform.SetParent(transform, false);
            BuildVillagePond();
            RimuruNpc.EnsureSpawned();
            ApplyWeather();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            YokaiSpawnerExtra = 0;
            PlayerHealth.DamageReduction = 0;
        }

        // ------------------------------------------------------------------ Sauvegarde

        public static LifeState Snapshot() => JsonUtility.FromJson<LifeState>(JsonUtility.ToJson(state));

        public static void Restore(LifeState saved)
        {
            state = saved != null && saved.valid ? saved : new LifeState { valid = true };
            if (state.storage == null) state.storage = new List<ItemStack>();
            if (state.plus == null) state.plus = new Plus.PlusState();
            state.plus.Fix();
            if (state.kuramaForms == null) state.kuramaForms = new List<int>();
            // Vieille sauvegarde : la vieille maison est déjà réparée → Rimuru est déjà là
            if (!state.rimuruArrived && Story.StoryManager.State.quest > 0) state.rimuruArrived = true;
            Story.StoryManager.ApplyTools(); // les outils d'esprit sont dans cet état-ci
            RimuruNpc.EnsureSpawned();
            Instance?.ApplyWeather();
            Plus.PlusManager.Reload();
        }

        public static void NewGame()
        {
            state = new LifeState { valid = true };
            Story.StoryManager.ApplyTools();
            RimuruNpc.Reset();
            Instance?.ApplyWeather();
            Plus.PlusManager.Reload();
        }

        // ------------------------------------------------------------------ Calendrier

        public static int Day => DayNightCycle.Instance != null ? DayNightCycle.Instance.Day : 1;
        public static float Hour => DayNightCycle.Instance != null ? DayNightCycle.Instance.Hour : 12f;
        public static Season CurrentSeason => (Season)(((Day - 1) / SeasonLength) % 4);
        public static int DayOfSeason => (Day - 1) % SeasonLength + 1;
        public static bool FestivalToday => DayOfSeason == FestivalDayOfSeason;
        public static Weather Today => state.weatherDay == Day ? (Weather)state.weather : DefaultWeather;
        static Weather DefaultWeather => CurrentSeason == Season.Hiver ? Weather.Neige : Weather.Soleil;
        public static bool Raining => Today == Weather.Pluie || Today == Weather.Orage;

        /// <summary>Plus de yokai les nuits d'orage (lu par le YokaiSpawner).</summary>
        public static int YokaiSpawnerExtra;

        public static string SeasonName(Season s) =>
            s == Season.Printemps ? "Printemps" : s == Season.Ete ? "Été" : s == Season.Automne ? "Automne" : "Hiver";

        public static string WeatherName(Weather w) =>
            w == Weather.Soleil ? "Beau temps" : w == Weather.Pluie ? "Pluie" : w == Weather.Orage ? "Orage" : "Neige";

        public static string FestivalName(Season s) =>
            s == Season.Printemps ? "Hanami, la fête des cerisiers" : s == Season.Ete ? "Tanabata, la fête des étoiles"
            : s == Season.Automne ? "Tsukimi, la fête de la lune" : "La fête du nouvel an";

        /// <summary>Ajouté à l'horloge du HUD.</summary>
        public static string ClockSuffix => $"\n{SeasonName(CurrentSeason)} (jour {DayOfSeason}/{SeasonLength})  ·  {WeatherName(Today)}" + (FestivalToday ? "  ·  Fête !" : "");

        // ------------------------------------------------------------------ Chaque jour

        void Hook()
        {
            if (hooked || DayNightCycle.Instance == null) return;
            hooked = true;
            DayNightCycle.Instance.NewDay += OnNewDay;
        }

        void OnNewDay(int day)
        {
            if (Network.NetSession.IsClientOnly) return;
            state.weather = (int)PickWeather();
            state.weatherDay = day;
            ApplyWeather();
            if (Raining) StartCoroutine(RainWatersCrops());

            var season = CurrentSeason;
            if (DayOfSeason == 1)
                HUD.Instance?.ShowDialogue(SeasonName(season), SeasonIntro(season), 7f);
            else if (FestivalToday)
                HUD.Instance?.ShowDialogue("C'est la fête !", $"Aujourd'hui : {FestivalName(season)} ! Retrouve les villageois sur la place.", 7f);
            else if (Today != Weather.Soleil)
                HUD.Instance?.Toast($"Météo du jour : {WeatherName(Today)}" + (Raining ? " (la pluie arrose tes cultures)" : ""), 4f);
        }

        static string SeasonIntro(Season s)
        {
            switch (s)
            {
                case Season.Printemps: return "Les cerisiers fleurissent. Le 4e jour, c'est Hanami, la fête des cerisiers !";
                case Season.Ete: return "Il fait chaud, les orages grondent parfois. Le 4e jour : Tanabata, la fête des étoiles !";
                case Season.Automne: return "Les feuilles rougissent : chaque récolte donne un fruit de plus. Le 4e jour : Tsukimi, la fête de la lune !";
                default: return "La neige tombe sur le village. Le 4e jour : la fête du nouvel an et sa cloche !";
            }
        }

        static Weather PickWeather()
        {
            var s = CurrentSeason;
            if (FestivalToday) return s == Season.Hiver ? Weather.Neige : Weather.Soleil;
            float r = UnityEngine.Random.value;
            switch (s)
            {
                case Season.Printemps: return r < 0.55f ? Weather.Soleil : r < 0.9f ? Weather.Pluie : Weather.Orage;
                case Season.Ete: return r < 0.65f ? Weather.Soleil : r < 0.8f ? Weather.Pluie : Weather.Orage;
                case Season.Automne: return r < 0.5f ? Weather.Soleil : r < 0.85f ? Weather.Pluie : Weather.Orage;
                default: return r < 0.4f ? Weather.Soleil : Weather.Neige;
            }
        }

        IEnumerator RainWatersCrops()
        {
            yield return null; // après la remise à zéro de l'arrosage du nouveau jour
            var bm = BuildMode.Instance;
            if (bm == null) yield break;
            foreach (var b in bm.Buildings)
            {
                var plot = b != null ? b.GetComponent<CropPlot>() : null;
                if (plot != null) plot.WaterFromWell();
            }
        }

        public void ApplyWeather()
        {
            var w = Today;
            var s = CurrentSeason;
            YokaiSpawnerExtra = w == Weather.Orage ? 2 : 0;
            CropPlot.HarvestBonus = s == Season.Automne ? 1 : 0;
            if (fx != null)
            {
                if (w == Weather.Pluie || w == Weather.Orage) fx.Set(WeatherFX.Kind.Pluie, w == Weather.Orage ? 1f : 0.6f);
                else if (w == Weather.Neige) fx.Set(WeatherFX.Kind.Neige, 0.7f);
                else if (s == Season.Printemps) fx.Set(WeatherFX.Kind.Petales, FestivalToday ? 0.5f : 0.15f);
                else if (s == Season.Automne) fx.Set(WeatherFX.Kind.Feuilles, 0.15f);
                else fx.Set(WeatherFX.Kind.Pluie, 0f);
            }
            ApplySeasonColors();
            RefreshFestival();
        }

        /// <summary>L'air d'un biome, à la place de la météo du village (voir Decor/Biomes).</summary>
        public void Air(WeatherFX.Kind k, float amount) => fx?.Set(k, amount);

        // ------------------------------------------------------------------ Couleurs des saisons

        static Color GroundTint(Season s) =>
            s == Season.Printemps ? Color.white : s == Season.Ete ? new Color(1f, 1f, 0.9f) : s == Season.Automne ? new Color(1f, 0.86f, 0.66f) : new Color(0.86f, 0.92f, 1f);

        static Color TreeTint(Season s) =>
            s == Season.Printemps ? new Color(1f, 0.92f, 0.96f) : s == Season.Ete ? Color.white : s == Season.Automne ? new Color(1f, 0.7f, 0.45f) : new Color(0.9f, 0.95f, 1f);

        void ApplySeasonColors()
        {
            var s = CurrentSeason;
            shownSeason = (int)s;
            foreach (var sr in FindObjectsByType<SpriteRenderer>())
            {
                if (sr == null) continue;
                string n = sr.gameObject.name;
                if (n == "Sol (herbe)") sr.color = GroundTint(s);
                else if (n.StartsWith("Grand arbre") || n.StartsWith("Buisson")) sr.color = TreeTint(s);
            }
            foreach (var h in Harvestable.All)
                if (h != null && h.drop == ItemId.Bois && !h.ownColor)
                {
                    var sr = h.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = TreeTint(s);
                }
        }

        // ------------------------------------------------------------------ Mise à jour

        void Update()
        {
            Hook();
            if (shownSeason != (int)CurrentSeason) ApplyWeather(); // chargement, ou nouvelle saison chez un invité

            bool outside = Plus.P.Outside;
            if (fx != null) fx.visible = outside;

            // Éclairs les jours d'orage
            if (outside && Today == Weather.Orage && Time.time >= nextFlash)
            {
                nextFlash = Time.time + UnityEngine.Random.Range(6f, 15f);
                StartCoroutine(Lightning());
            }

            // Onsen : protégé jusqu'au lendemain matin
            bool soaked = state.onsenDay == Day || (state.onsenDay == Day - 1 && Hour < 6f);
            PlayerHealth.DamageReduction = soaked ? 1 : 0;

            // Fête des étoiles : des lanternes s'envolent de la place la nuit
            var cycle = DayNightCycle.Instance;
            if (outside && FestivalToday && CurrentSeason == Season.Ete && cycle != null && cycle.IsNight && Time.time >= nextLantern)
            {
                nextLantern = Time.time + UnityEngine.Random.Range(0.4f, 1.1f);
                StartCoroutine(FloatLantern());
            }
        }

        IEnumerator Lightning()
        {
            AudioManager.Play(Sfx.Hit);
            for (int k = 0; k < 2; k++)
            {
                DayNightCycle.FlashBoost = 1.1f;
                yield return new WaitForSeconds(0.07f);
                DayNightCycle.FlashBoost = 0f;
                yield return new WaitForSeconds(0.1f);
            }
        }

        IEnumerator FloatLantern()
        {
            Vector2 start = StoryPlaza + new Vector2(UnityEngine.Random.Range(-3f, 3f), UnityEngine.Random.Range(-1.5f, 1.5f));
            var sr = VillageGame.Instance.CreateSprite("Lanterne flottante", LifeArt.FloatingLantern(), start, festivalRoot, 300, lit: false);
            var l = sr.gameObject.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1f, 0.65f, 0.3f);
            l.pointLightOuterRadius = 1.6f;
            l.intensity = 0.8f;
            float drift = UnityEngine.Random.Range(-0.3f, 0.3f);
            for (float t = 0f; t < 9f && sr != null; t += Time.deltaTime)
            {
                sr.transform.position = start + new Vector2(drift * t + Mathf.Sin(t * 1.3f) * 0.2f, t * 0.9f);
                float a = t < 7f ? 1f : (9f - t) / 2f;
                sr.color = new Color(1f, 1f, 1f, a);
                l.intensity = 0.8f * a;
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        // ------------------------------------------------------------------ Fêtes

        public static readonly Vector2 StoryPlaza = new Vector2(-0.5f, -2.4f);

        void RefreshFestival()
        {
            if (festivalRoot != null) Destroy(festivalRoot.gameObject);
            festivalRoot = new GameObject("Fête").transform;
            festivalRoot.SetParent(transform, false);
            if (!FestivalToday || VillageGame.Instance == null) return;

            var game = VillageGame.Instance;
            var s = CurrentSeason;
            var center = game.CreateSprite(FestivalName(s), LifeArt.FestivalCenter(s), StoryPlaza + new Vector2(0f, 0.6f), festivalRoot);
            var col = center.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 0.6f);
            col.offset = new Vector2(0f, 0.3f);
            center.gameObject.AddComponent<FestivalStand>().season = s;

            // Des lanternes de papier tout autour de la place
            var lantern = PackArt.Load("Decor/LanternePapier");
            var plaza = Story.StoryWorld.Plaza;
            for (int i = 0; i < 6; i++)
            {
                float x = plaza.xMin - 0.7f + i * (plaza.width + 1.4f) / 5f;
                foreach (float y in new[] { plaza.yMin - 0.9f, plaza.yMax + 0.4f })
                {
                    var sr = game.CreateSprite("Lanterne de fête", lantern ?? LifeArt.FloatingLantern(), new Vector2(x, y), festivalRoot);
                    var l = new GameObject("Lumière").AddComponent<Light2D>();
                    l.transform.SetParent(sr.transform, false);
                    l.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                    l.lightType = Light2D.LightType.Point;
                    l.color = new Color(1f, 0.6f, 0.35f);
                    l.pointLightOuterRadius = 2.2f;
                    l.intensity = 0.8f;
                }
            }
        }

        /// <summary>L'activité de la fête (une fois par fête).</summary>
        public static bool FestivalDone => state.festivalDay == Day;

        public static void DoFestival(PlayerInteractor p, Season s)
        {
            if (FestivalDone) { HUD.Instance?.Toast("Tu as déjà profité de la fête aujourd'hui. Reviens à la prochaine saison !"); return; }
            var inv = p.Inventory;
            switch (s)
            {
                case Season.Printemps:
                    state.festivalDay = Day;
                    var health = p.GetComponent<PlayerHealth>();
                    if (health != null) health.Heal(health.MaxQuarters);
                    inv.AddCoins(20);
                    Villagers.VillageManager.Instance?.BefriendAll(8);
                    RimuruNpc.AddFriendship(8);
                    HUD.Instance?.ShowDialogue("Hanami", "Pique-nique sous le cerisier en fleurs ! Tout le monde partage ses dango. (+20 pièces, amitié avec tout le village)", 7f);
                    break;
                case Season.Ete:
                    ShopUI.Instance?.Open("Accroche ton vœu au bambou", new List<ShopUI.Entry>
                    {
                        Wish("« Être riche ! »  → 60 pièces", () => inv.AddCoins(60)),
                        Wish("« Une belle récolte ! »  → graines", () => { inv.Add(ItemId.GraineRadis, 6); inv.Add(ItemId.GraineLune, 3); }),
                        Wish("« Plein d'amis ! »  → amitié avec tout le village", () => { Villagers.VillageManager.Instance?.BefriendAll(12); RimuruNpc.AddFriendship(12); }),
                        Wish("« Que Kurama grandisse ! »  → Kurama gagne en force", () => Spirits.KitsuPowers.AddXp(20, "Ton vœu")),
                    });
                    return;
                case Season.Automne:
                    state.festivalDay = Day;
                    inv.Add(ItemId.GraineLune, 3);
                    Spirits.KitsuPowers.AddXp(10, "Tsukimi");
                    HUD.Instance?.ShowDialogue("Tsukimi", "Tu offres des dango à la pleine lune. Kurama ferme les yeux, ravi… (+3 graines de fleur de lune)\nAujourd'hui, la marchande paie tes récoltes le double !", 8f);
                    break;
                default:
                    state.festivalDay = Day;
                    inv.AddCoins(40);
                    inv.Add(ItemId.Cristal, 1);
                    Villagers.VillageManager.Instance?.BefriendAll(6);
                    RimuruNpc.AddFriendship(6);
                    HUD.Instance?.ShowDialogue("Nouvel an", "DOOONG… La cloche résonne dans la neige. Bonne année ! (+40 pièces, +1 cristal d'esprit)", 7f);
                    break;
            }
            AudioManager.Play(Sfx.Spirit);
        }

        static ShopUI.Entry Wish(string text, Action give) => new ShopUI.Entry
        {
            label = () => text,
            onClick = () =>
            {
                if (FestivalDone) return;
                state.festivalDay = Day;
                give();
                AudioManager.Play(Sfx.Spirit);
                ShopUI.Instance?.Close();
                HUD.Instance?.ShowDialogue("Tanabata", "Ton vœu flotte au vent, accroché au bambou… Il s'est réalisé ! Ce soir, regarde les lanternes s'envoler.", 6f);
            },
        };

        /// <summary>À la fête de la lune, la marchande paie double.</summary>
        public static int SellMultiplier => FestivalToday && CurrentSeason == Season.Automne ? 2 : 1;

        // ------------------------------------------------------------------ L'étang du village

        public static readonly RectInt PondRect = new RectInt(13, -7, 6, 4);

        void BuildVillagePond()
        {
            var r = PondRect;
            var zone = new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2.5f);
            foreach (var h in new List<Harvestable>(Harvestable.All))
                if (h != null && zone.Contains(h.transform.position)) Destroy(h.gameObject);

            var sr = VillageGame.Instance.CreateSprite("Étang du village", LifeArt.Pond(r.width, r.height, 11), new Vector3(r.x + r.width / 2f, r.y, 0f), transform, -70);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(r.width - 0.6f, r.height - 0.8f);
            col.offset = new Vector2(0f, r.height / 2f);
            sr.gameObject.AddComponent<FishingSpot>();
        }
    }

    // ====================================================================== Objets de la vie du village

    /// <summary>Le grand objet de la fête, sur la place.</summary>
    public class FestivalStand : MonoBehaviour, IInteractable
    {
        public Season season;

        public string Hint(PlayerInteractor p)
        {
            if (LifeManager.FestivalDone) return LifeManager.FestivalName(season) + " (déjà fêtée)";
            switch (season)
            {
                case Season.Printemps: return "Pique-niquer sous le cerisier";
                case Season.Ete: return "Accrocher un vœu au bambou";
                case Season.Automne: return "Offrir des dango à la lune";
                default: return "Sonner la cloche du nouvel an";
            }
        }

        public bool Interact(PlayerInteractor p) { LifeManager.DoFestival(p, season); return true; }
    }

    /// <summary>L'onsen : un bain par jour soigne tout et protège jusqu'au lendemain matin.</summary>
    public class Onsen : MonoBehaviour, IInteractable
    {
        float nextSteam;

        public string Hint(PlayerInteractor p) => LifeManager.State.onsenDay == LifeManager.Day
            ? "Onsen (tu t'es déjà baigné aujourd'hui)" : "Se baigner dans l'onsen";

        public bool Interact(PlayerInteractor p)
        {
            var s = LifeManager.State;
            if (s.onsenDay == LifeManager.Day) { HUD.Instance?.Toast("Tu es encore tout rose de ton dernier bain ! Reviens demain."); return false; }
            s.onsenDay = LifeManager.Day;
            var health = p.GetComponent<PlayerHealth>();
            if (health != null) health.Heal(health.MaxQuarters);
            AudioManager.Play(Sfx.Water);
            string extra = "";
            if (RimuruNpc.Following) { RimuruNpc.AddFriendship(5); extra = "\nRimuru : « Aaah… c'est le paradis ! » (amitié +)"; }
            HUD.Instance?.ShowDialogue("Onsen", "Ahhh… L'eau chaude détend tous tes muscles. Tous tes cœurs reviennent, et jusqu'à demain matin les coups te font moins mal." + extra, 7f);
            return true;
        }

        void Update()
        {
            if (Time.time < nextSteam) return;
            nextSteam = Time.time + 0.5f;
            StartCoroutine(Steam());
        }

        IEnumerator Steam()
        {
            var start = (Vector2)transform.position + new Vector2(UnityEngine.Random.Range(-1.3f, 1.3f), UnityEngine.Random.Range(0.4f, 1.3f));
            var sr = VillageGame.Instance.CreateSprite("Vapeur", LifeArt.Steam(), start, transform, 200, lit: false);
            for (float t = 0f; t < 2.2f && sr != null; t += Time.deltaTime)
            {
                sr.transform.position = start + new Vector2(Mathf.Sin(t * 2f) * 0.15f, t * 0.5f);
                sr.color = new Color(1f, 1f, 1f, 0.7f * (1f - t / 2.2f));
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }
    }

    /// <summary>L'établi : planches, briques, papier, canne à pêche.</summary>
    public class Workbench : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => "Travailler à l'établi";

        public bool Interact(PlayerInteractor p) => Open(p);

        /// <summary>Le menu de l'établi. Avec la touche O (ou le bouton Fabriquer), il s'ouvre de partout.</summary>
        public static bool Open(PlayerInteractor p)
        {
            return WorkbenchUI.Open(p);
        }

        /// <summary>Tout ce qui se fabrique à l'établi (lu aussi par le journal).</summary>
        public static readonly (ItemId item, int amount, Cost[] cost)[] Recipes =
        {
            (ItemId.Planche, 1, new[] { new Cost(ItemId.Bois, 2) }),
            (ItemId.Brique, 1, new[] { new Cost(ItemId.Pierre, 2), new Cost(ItemId.Bois, 1) }),
            (ItemId.Papier, 3, new[] { new Cost(ItemId.Bois, 2) }),
            (ItemId.Canne, 1, new[] { new Cost(ItemId.Planche, 2), new Cost(ItemId.Papier, 1) }),
            (ItemId.Arc, 1, new[] { new Cost(ItemId.Planche, 4), new Cost(ItemId.Papier, 2) }),
            (ItemId.Baton, 1, new[] { new Cost(ItemId.Planche, 5), new Cost(ItemId.Lingot, 1) }),
            (ItemId.Eventail, 1, new[] { new Cost(ItemId.Planche, 2), new Cost(ItemId.Papier, 6), new Cost(ItemId.AmeYokai, 2) }),
            (ItemId.OfudaFeu, 3, new[] { new Cost(ItemId.Papier, 3), new Cost(ItemId.AmeYokai, 1) }),
            (ItemId.FeuArtifice, 2, new[] { new Cost(ItemId.Papier, 2), new Cost(ItemId.Minerai, 1) }),
            (ItemId.ElixirLune, 1, new[] { new Cost(ItemId.FleurDeLune, 2), new Cost(ItemId.Cristal, 1) }),
            (ItemId.Encens, 2, new[] { new Cost(ItemId.Papier, 2), new Cost(ItemId.FleurDeLune, 1) }),
            (ItemId.Fumigene, 2, new[] { new Cost(ItemId.Papier, 2), new Cost(ItemId.Pierre, 4) }),
            (ItemId.PerleBraise, 2, new[] { new Cost(ItemId.AmeYokai, 2), new Cost(ItemId.Minerai, 1) }),
            (ItemId.PerleMaree, 2, new[] { new Cost(ItemId.AmeYokai, 2), new Cost(ItemId.Poisson, 1) }),
            (ItemId.PerleFoudre, 2, new[] { new Cost(ItemId.AmeYokai, 3), new Cost(ItemId.Cristal, 1) }),
            (ItemId.Talisman, 3, new[] { new Cost(ItemId.Papier, 3), new Cost(ItemId.AmeYokai, 1) }),
            (ItemId.Tente, 1, new[] { new Cost(ItemId.Planche, 4), new Cost(ItemId.Papier, 6), new Cost(ItemId.Bois, 4) }),
        };

        /// <summary>Fabrique une fois. Faux = il manque quelque chose.</summary>
        public static bool Make(Inventory inv, ItemId result, int amount, Cost[] cost)
        {
            if (!inv.Pay(cost)) return false;
            int left = inv.Add(result, amount);
            Plus.Jobs.Forged(cost, 2);
            if (left > 0) { LifeStorage.Put(result, left); HUD.Instance?.Toast("Ton sac est plein : le reste est parti dans le coffre."); }
            return true;
        }
    }

    /// <summary>Un coffre de rangement : tous les coffres partagent le même contenu.</summary>
    public class StorageChest : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => "Ouvrir le coffre de rangement";
        public bool Interact(PlayerInteractor p) { StorageUI.Open(p); return true; }
    }

    /// <summary>Le contenu du coffre partagé.</summary>
    public static class LifeStorage
    {
        static List<ItemStack> Items => LifeManager.State.storage;

        public static int Count(ItemId id)
        {
            foreach (var s in Items) if (s.id == id) return s.count;
            return 0;
        }

        public static void Put(ItemId id, int n)
        {
            if (n <= 0) return;
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].id == id) { Items[i] = new ItemStack(id, Items[i].count + n); return; }
            Items.Add(new ItemStack(id, n));
        }

        public static int Take(ItemId id, int n)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].id != id) continue;
                int got = Mathf.Min(n, Items[i].count);
                int left = Items[i].count - got;
                if (left > 0) Items[i] = new ItemStack(id, left); else Items.RemoveAt(i);
                return got;
            }
            return 0;
        }

        public static IReadOnlyList<ItemStack> All => Items;
    }

    // ====================================================================== Particules de météo

    /// <summary>Pluie, neige, pétales ou feuilles qui tombent devant la caméra.</summary>
    public class WeatherFX : MonoBehaviour
    {
        public enum Kind { Pluie, Neige, Petales, Feuilles, Sable, Cendre, Blizzard } // toujours ajouter à la fin

        const int Max = 240;
        readonly List<SpriteRenderer> drops = new List<SpriteRenderer>();
        Camera cam;
        Kind kind;
        float intensity, shown;
        public bool visible = true;

        public void Set(Kind k, float amount)
        {
            if (k != kind) foreach (var d in drops) if (d != null) { d.sprite = LifeArt.Particle(k); d.enabled = false; }
            kind = k;
            intensity = amount;
        }

        void Start()
        {
            cam = Camera.main;
            for (int i = 0; i < Max; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Particule", LifeArt.Particle(kind), Vector3.zero, transform, 480, lit: false);
                sr.enabled = false;
                drops.Add(sr);
            }
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            shown = Mathf.MoveTowards(shown, visible ? intensity : 0f, Time.deltaTime * 0.5f);
            int active = Mathf.RoundToInt(Max * shown);
            float halfH = cam.orthographicSize + 1f, halfW = halfH * cam.aspect + 2f;
            Vector2 c = cam.transform.position;
            Vector2 vel = kind == Kind.Pluie ? new Vector2(-3f, -15f) : kind == Kind.Neige ? new Vector2(-0.4f, -1.6f)
                : kind == Kind.Sable ? new Vector2(-13f, -1.2f) : kind == Kind.Blizzard ? new Vector2(-8f, -3.5f) : kind == Kind.Cendre ? new Vector2(-0.5f, -1.1f) : new Vector2(-1.2f, -1.4f);

            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                if (i >= active) { d.enabled = false; continue; }
                if (!d.enabled) { d.enabled = true; d.transform.position = c + new Vector2(UnityEngine.Random.Range(-halfW, halfW), UnityEngine.Random.Range(-halfH, halfH)); }
                float speed = 0.8f + (i % 5) * 0.1f;
                Vector2 v = vel * speed;
                if (kind != Kind.Pluie && kind != Kind.Sable) v.x += Mathf.Sin(Time.time * 1.5f + i) * 0.6f;
                Vector2 p = (Vector2)d.transform.position + v * Time.deltaTime;
                if (p.y < c.y - halfH || p.x < c.x - halfW || p.x > c.x + halfW || p.y > c.y + halfH + 1f)
                    p = c + new Vector2(UnityEngine.Random.Range(-halfW, halfW + 3f), halfH);
                d.transform.position = p;
                d.transform.rotation = kind == Kind.Pluie ? Quaternion.Euler(0f, 0f, -11f) : Quaternion.Euler(0f, 0f, (Time.time * 90f + i * 37f) % 360f * (kind == Kind.Neige || kind == Kind.Blizzard || kind == Kind.Sable ? 0f : 1f));
            }
        }
    }
}
