using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Network;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Le chef d'orchestre des grandes améliorations : il crée tous les morceaux du dossier Plus,
    /// lit leurs touches (M carte, J journal, I sac, O fabriquer, F photo, R coup spécial, Maj esquive, X V T techniques),
    /// donne l'expérience et prévient tout le monde chaque matin.
    /// </summary>
    public class PlusManager : MonoBehaviour
    {
        public static PlusManager Instance { get; private set; }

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
            var go = new GameObject("Grandes améliorations");
            go.AddComponent<PlusManager>();
            go.AddComponent<JournalUI>();
            go.AddComponent<MapUI>();
            go.AddComponent<BagUI>();
            go.AddComponent<NoteWindow>();
            go.AddComponent<Zones>();
            go.AddComponent<Treasure>();
            go.AddComponent<Interiors.RuinDoors>();
            go.AddComponent<Decor.VillageDecor>();
            go.AddComponent<Decor.LandLife>();
            go.AddComponent<Decor.Biomes>();
            go.AddComponent<Decor.BiomeLife>();
            go.AddComponent<Decor.Boat>();
            go.AddComponent<Camp>();
            go.AddComponent<Fog>();
            go.AddComponent<Fame>();
            go.AddComponent<NightQuests>();
            go.AddComponent<Memories>();
            go.AddComponent<NewGamePlus>();
            go.AddComponent<Explore>();
            go.AddComponent<Bottles>();
            go.AddComponent<Landmarks>();
            go.AddComponent<WorldEvents>();
            go.AddComponent<GreatEvents>();
            go.AddComponent<BiomeFestivals>();
            go.AddComponent<Guide>();
            go.AddComponent<VillageLife>();
            go.AddComponent<RimuruStory>();
            go.AddComponent<FestivalStands>();
            go.AddComponent<PhotoMode>();
            go.AddComponent<Ambience>();
            go.AddComponent<PlusNet>();
            go.AddComponent<Surprises>();
            go.AddComponent<Villagers.Friends>();
            go.AddComponent<Realms.SideQuests>();
            go.AddComponent<TechniqueBar>();
            go.AddComponent<Spirits.Mount>();
            go.AddComponent<Town>();
            go.AddComponent<Band>();
            go.AddComponent<Fights>();
            go.AddComponent<UltimateButton>();
            go.AddComponent<Decor.Nature>();
            go.AddComponent<Decor.Wildlife>();
            go.AddComponent<Decor.Hamlets>();
            go.AddComponent<Decor.VillageQuarters>();
            go.AddComponent<Decor.Cities>();
        }

        bool hooked, coop;
        int lastQuest = -1;
        Text saved;
        float savedUntil;

        void Awake() => Instance = this;

        void OnEnable()
        {
            Yokai.Vanishing += OnYokaiGone;
            Harvestable.Harvested += OnHarvested;
        }

        void OnDisable()
        {
            Yokai.Vanishing -= OnYokaiGone;
            Harvestable.Harvested -= OnHarvested;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            DayNightCycle.NightTint = Color.white;
        }

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("Sauvegarde automatique", 12);
            canvas.transform.SetParent(transform, false);
            saved = UIFactory.Label(canvas.transform, "✔ sauvegardé", 24, TextAnchor.LowerRight);
            saved.rectTransform.Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 16f), new Vector2(400f, 40f));
            saved.enabled = false;
        }

        /// <summary>Un petit signe discret après une sauvegarde automatique.</summary>
        public static void ShowSaved()
        {
            if (Instance == null || Instance.saved == null) return;
            Instance.saved.enabled = true;
            Instance.savedUntil = Time.unscaledTime + 2.5f;
        }

        /// <summary>Nouvelle partie ou chargement : chaque morceau se remet à jour.</summary>
        public static void Reload()
        {
            Zones.ForceLeave();
            Realms.RealmManager.ForceLeave();
            Realms.SideQuests.Refresh();
            Arsenal.Dress();
            Jobs.Reset();
            Techniques.Reset();
            Treasure.Refresh();
            VillageLife.Refresh();
            Surprises.Refresh();
            WorldEvents.Refresh();
            GreatEvents.Refresh();
            Decor.Biomes.Refresh();
            Decor.Boat.Refresh();
            Decor.BiomeLife.ResetAll();
            Camp.Refresh();
            Bottles.Refresh();
            Town.Refresh();
            Band.Refresh();
            Fights.Refresh();
            Villagers.Friends.Refresh();
            Villagers.VillageNews.Reset();
            Spirits.KitsuPowers.Apply();
            if (Instance != null) Instance.lastQuest = -1;
        }

        void Update()
        {
            if (!hooked && DayNightCycle.Instance != null) { DayNightCycle.Instance.NewDay += OnNewDay; hooked = true; }
            if (saved != null && saved.enabled && Time.unscaledTime > savedUntil) saved.enabled = false;
            RedMoon.Tick();
            if (!P.Started) return;
            Arsenal.Tick();

            // Les rôles ne comptent qu'à plusieurs : on remet à jour cœurs et vitesse en rejoignant ou en quittant des amis
            if (coop != NetSession.Active) { coop = NetSession.Active; Spirits.KitsuPowers.Apply(); }

            // Une quête de l'histoire terminée
            int q = Story.StoryManager.State.quest;
            if (lastQuest >= 0 && q > lastQuest) Skills.AddXp(20 * (q - lastQuest));
            lastQuest = q;

            if (VillageGame.UIBlocking || P.Player == null) return;
            if (P.Pressed("j")) JournalUI.Instance.Toggle();
            else if (P.Pressed("m")) MapUI.Instance.Toggle();
            else if (P.Pressed("i")) BagUI.Instance.Toggle();
            else if (P.Pressed("f")) PhotoMode.Toggle();
            else if (P.Pressed("o")) Workbench.Open(P.Player);
            else if (BuildMode.Instance == null || !BuildMode.Instance.HasSelection) { Weapons.ReadKeys(P.Player); Techniques.ReadKeys(P.Player); }
        }

        // ------------------------------------------------------------------ Chaque matin

        void OnNewDay(int day) => StartCoroutine(Morning(day));

        IEnumerator Morning(int day)
        {
            yield return null; // le reste du village a fait son nouveau jour
            if (!P.Started) yield break;
            VillageLife.NewDay(day);
            Surprises.NewDay(day);

            // Les bonhommes de neige fondent au printemps
            if (LifeManager.CurrentSeason == Season.Hiver || BuildMode.Instance == null) yield break;
            int melted = 0;
            foreach (var b in new List<PlacedBuilding>(BuildMode.Instance.Buildings))
                if (b != null && b.id == BuildingId.Bonhomme) { BuildMode.Instance.Remove(b); melted++; }
            if (melted > 0) P.Toast("Les bonhommes de neige ont fondu… À l'hiver prochain !", 4f);
        }

        // ------------------------------------------------------------------ Expérience et défis

        /// <summary>Le joueur d'ici reçoit le butin d'un yokai.</summary>
        public static void OnLoot(YokaiKind kind)
        {
            Skills.AddXp(kind == YokaiKind.Oni ? 12 : kind == YokaiKind.Samourai || kind == YokaiKind.Tengu ? 6 : 3);
            Jobs.Gain(Job.Combat, kind == YokaiKind.Oni ? 10 : kind == YokaiKind.Samourai || kind == YokaiKind.Tengu ? 6 : 3);
            if (Skills.Rank(Skill.SecondSouffle) > 0 && P.Player != null) P.Player.GetComponent<PlayerHealth>()?.Heal(1);
            if (Random.value < 0.2f * Skills.Rank(Skill.Ames)) { P.Give(ItemId.AmeYokai, 1); P.Toast("Ami des âmes : +1 âme de yokai !", 2f); }
            if (!P.Outside) P.S.kills[2]++;
            else
            {
                P.S.kills[PlusState.KillIndex(kind)]++;
                if (P.Outside) Villagers.VillageNews.Kill();
                if (RedMoon.Active) P.S.kills[3]++;
            }
        }

        static void OnYokaiGone(Yokai y, bool defeated)
        {
            if (!defeated || !P.Started) return;
            if (RedMoon.Active && P.Game.InsideMap(y.transform.position)) PlusNet.RedKill();
            if (NetSession.IsHost) PlusNet.Contribute(TeamGoal.Yokai);
        }

        static void OnHarvested(Harvestable h, PlayerInteractor who)
        {
            if (who != P.Player) return;
            Skills.AddXp(1);
            PlusNet.Contribute(TeamGoal.Ressources);
            Jobs.Gathered(h.drop);
            if (Random.value >= 0.15f * Skills.Rank(Skill.Recolte)) return;
            P.Give(h.drop, 1);
            P.Toast($"Main verte : +1 {ItemDatabase.Name(h.drop)} de plus !", 2f);
        }

        /// <summary>Fruits en plus quand on récolte une parcelle (compétence et rôle).</summary>
        public static int CropBonus()
        {
            Skills.AddXp(2);
            PlusNet.Contribute(TeamGoal.Cultures);
            return Jobs.Harvested() + (Random.value < 0.15f * Skills.Rank(Skill.Recolte) ? 1 : 0) + (Roles.Is(Role.Fermier) ? 1 : 0) + (Spirits.KitsuPowers.Is(5) ? 1 : 0);
        }

        /// <summary>Un poisson pêché : on le note dans la collection.</summary>
        public static string OnFish(ItemId fish)
        {
            Skills.AddXp(fish == ItemId.Koi ? 8 : 3);
            PlusNet.Contribute(TeamGoal.Poissons);
            return Collection.NoteFish(fish);
        }
    }
}
