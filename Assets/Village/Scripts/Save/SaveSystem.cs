using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Player;
using Village.Spirits;
using Village.UI;
using Village.Villagers;

namespace Village.Save
{
    [Serializable]
    public class PlotSave
    {
        public Vector2Int origin;
        public int crop = -1;
        public int growth;
        public bool watered;
    }

    [Serializable]
    public class BuildingSave
    {
        public BuildingId id;
        public Vector2Int origin;
        public int style; // couleur et sens
    }

    /// <summary>Tout ce qui est gardé d'une partie à l'autre.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string savedAt;

        public CharacterAppearance appearance;
        public Vector2 playerPosition;
        public List<ItemStack> inventory = new List<ItemStack>();
        public int coins;
        public int selectedSlot;

        public int day = 1;
        public float hour = 7f;

        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<PlotSave> plots = new List<PlotSave>();
        public List<Vector2> depletedResources = new List<Vector2>();
        public List<VillagerSave> villagers = new List<VillagerSave>();
        public bool spiritBefriended;
        public Realms.RealmSave realms = new Realms.RealmSave(); // créatures capturées, carnet, mondes réussis
        public Story.StoryState story = new Story.StoryState(); // cinématique vue, quêtes, ruines réparées
        public Life.LifeState life = new Life.LifeState(); // Rimuru, Kurama, météo, coffre partagé…
    }

    /// <summary>
    /// Sauvegarde complète de la partie dans un fichier JSON
    /// (dossier "persistentDataPath" de Unity, fichier village_sauvegarde.json).
    /// Sauvegarde automatique chaque matin et en quittant le jeu.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        public PlayerInteractor player;

        /// <summary>Vrai une fois une partie lancée (nouvelle ou chargée) : on peut alors sauvegarder.</summary>
        public bool GameStarted { get; private set; }

        // Trois emplacements de partie, sans aucun lien entre eux. Le premier garde l'ancien nom de fichier (anciennes parties).
        public const int Slots = 3;
        const string SlotKey = "village.emplacement";

        /// <summary>L'emplacement de la partie en cours (0, 1 ou 2), gardé sur la machine pour le prochain lancement.</summary>
        public static int Slot
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SlotKey, 0), 0, Slots - 1);
            set { PlayerPrefs.SetInt(SlotKey, Mathf.Clamp(value, 0, Slots - 1)); PlayerPrefs.Save(); }
        }

        public static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, slot <= 0 ? "village_sauvegarde.json" : $"village_sauvegarde_{slot + 1}.json");
        public static string FilePath => PathOf(Slot);
        public static bool HasSave => File.Exists(FilePath);
        public static bool HasSaveIn(int slot) => File.Exists(PathOf(slot));

        /// <summary>Efface une partie (et l'apparence gardée pour cet emplacement).</summary>
        public static void Erase(int slot)
        {
            if (HasSaveIn(slot)) File.Delete(PathOf(slot));
            AppearanceStore.Forget(slot);
        }

        /// <summary>Le premier emplacement libre (-1 s'ils sont tous pris).</summary>
        public static int FreeSlot()
        {
            for (int i = 0; i < Slots; i++) if (!HasSaveIn(i)) return i;
            return -1;
        }

        void Awake() => Instance = this;

        void Start()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        void OnNewDay(int day)
        {
            if (GameStarted) StartCoroutine(MorningSave());
        }

        /// <summary>La sauvegarde du matin attend que tout le village ait commencé sa journée.</summary>
        System.Collections.IEnumerator MorningSave()
        {
            yield return null;
            yield return null;
            yield return null;
            if (GameStarted && !IsGuest && Save(false)) Plus.PlusManager.ShowSaved();
        }

        void OnApplicationQuit()
        {
            if (GameStarted) Save(false);
        }

        // Sur mobile, le jeu peut être fermé sans prévenir : on sauvegarde quand il passe en arrière-plan
        void OnApplicationPause(bool paused)
        {
            if (paused && GameStarted) Save(false);
        }

        /// <summary>Nouvelle partie : on efface l'ancienne sauvegarde.</summary>
        public void StartNewGame()
        {
            if (HasSave) File.Delete(FilePath);
            Realms.CreatureCollection.ResetAll();
            Story.StoryManager.NewGame();
            Life.LifeManager.NewGame();
            GameStarted = true;
        }

        // ------------------------------------------------------------------ Sauvegarder

        /// <returns>Vrai si la partie a bien été écrite.</returns>
        public bool Save(bool showMessage = true)
        {
            if (IsGuest)
            {
                // Le monde appartient à l'hôte : c'est lui qui sauvegarde
                if (showMessage) HUD.Instance?.Toast("C'est l'hôte de la partie qui sauvegarde le village.");
                return false;
            }
            try
            {
                var data = Capture();
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
                if (showMessage)
                {
                    AudioManager.Play(Sfx.Save);
                    HUD.Instance?.Toast("Partie sauvegardée !");
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Échec de la sauvegarde : " + e);
                HUD.Instance?.Toast("Impossible de sauvegarder…");
                return false;
            }
        }

        SaveData Capture()
        {
            var d = new SaveData { savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };

            var visual = player.GetComponent<CharacterVisual>();
            d.appearance = visual != null ? visual.Current : AppearanceStore.Load();
            // Dans le monde des esprits, on garde la place au village (on y revient en rechargeant)
            d.playerPosition = Realms.RealmManager.InRealm ? Realms.RealmManager.ReturnPosition
                : Plus.Zones.InZone ? Plus.Zones.ReturnPosition
                : Story.CaveDungeon.InCave ? Story.CaveDungeon.ReturnPosition
                : Interiors.InteriorManager.SavePosition(out var door) ? door
                : (Vector2)player.transform.position;

            var inv = player.Inventory;
            d.inventory = inv.Snapshot();
            d.coins = inv.Coins;
            d.selectedSlot = inv.Selected;

            if (DayNightCycle.Instance != null)
            {
                d.day = DayNightCycle.Instance.Day;
                d.hour = DayNightCycle.Instance.Hour;
            }

            if (BuildMode.Instance != null)
                foreach (var b in BuildMode.Instance.Buildings)
                {
                    if (b == null) continue;
                    d.buildings.Add(new BuildingSave { id = b.id, origin = b.origin, style = b.style });
                    var plot = b.GetComponent<CropPlot>();
                    if (plot != null)
                        d.plots.Add(new PlotSave { origin = b.origin, crop = plot.CropIndex, growth = plot.Growth, watered = plot.Watered });
                }

            foreach (var h in Harvestable.All)
                if (h != null && h.IsDepleted) d.depletedResources.Add(h.transform.position);

            if (VillageManager.Instance != null) d.villagers = VillageManager.Instance.Snapshot();
            if (SpiritCompanion.Instance != null) d.spiritBefriended = SpiritCompanion.Instance.Befriended;
            d.realms = Realms.CreatureCollection.Snapshot();
            d.story = Story.StoryManager.Snapshot();
            d.life = Life.LifeManager.Snapshot();
            return d;
        }

        // ------------------------------------------------------------------ Charger

        /// <summary>Charge la sauvegarde. À appeler une seule fois, juste après l'ouverture de la scène.</summary>
        public bool Load()
        {
            if (!HasSave) return false;

            SaveData d;
            try
            {
                d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogError("Sauvegarde illisible : " + e);
                HUD.Instance?.Toast("La sauvegarde est abîmée, nouvelle partie.");
                return false;
            }
            if (d == null) return false;

            AppearanceStore.Save(d.appearance);
            var visual = player.GetComponent<CharacterVisual>();
            if (visual != null) visual.Apply(d.appearance);

            player.transform.position = d.playerPosition;
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = d.playerPosition;

            player.Inventory.Restore(d.inventory, d.coins, d.selectedSlot);
            DayNightCycle.Instance?.SetTime(d.day, d.hour);

            ApplyWorldState(d);
            SpiritCompanion.Instance?.SetBefriended(d.spiritBefriended);
            Realms.CreatureCollection.Restore(d.realms);
            Story.StoryManager.Restore(d.story); // après les bâtiments : une maison réparée remplace sa ruine
            Life.LifeManager.Restore(d.life);
            Spirits.KitsuPowers.Apply();

            GameStarted = true;
            HUD.Instance?.Toast($"Bon retour, {d.appearance.name} ! (jour {d.day})");
            return true;
        }

        /// <summary>Le monde seul (sans le joueur) : bâtiments, cultures, ressources, villageois.</summary>
        static void ApplyWorldState(SaveData d)
        {
            if (BuildMode.Instance != null)
            {
                var plots = new Dictionary<Vector2Int, PlotSave>();
                foreach (var p in d.plots) plots[p.origin] = p;

                foreach (var b in d.buildings)
                {
                    if (!BuildMode.Instance.IsFree(b.id, b.origin)) continue;
                    var placed = BuildMode.Instance.Restore(b.id, b.origin, b.style);
                    var plot = placed.GetComponent<CropPlot>();
                    if (plot != null && plots.TryGetValue(b.origin, out var ps))
                        plot.RestoreState(ps.crop, ps.growth, ps.watered);
                }
            }

            foreach (var pos in d.depletedResources)
                Harvestable.At(pos)?.RestoreDepleted();

            VillageManager.Instance?.Restore(d.villagers);
        }

        // ------------------------------------------------------------------ Coop

        /// <summary>Vrai quand on joue chez un ami : on ne touche pas à sa propre sauvegarde.</summary>
        public bool IsGuest { get; private set; }

        /// <summary>On rejoint la partie d'un ami.</summary>
        public void StartAsGuest()
        {
            IsGuest = true;
            GameStarted = true;
        }

        /// <summary>Hôte : le monde en texte, envoyé à un ami qui arrive.</summary>
        public string CaptureWorldJson()
        {
            var d = Capture();
            d.inventory.Clear();
            return JsonUtility.ToJson(d);
        }

        /// <summary>Invité : recrée le monde de l'hôte.</summary>
        public void ApplyWorldJson(string json)
        {
            var d = JsonUtility.FromJson<SaveData>(json);
            if (d == null) return;
            DayNightCycle.Instance?.SetTime(d.day, d.hour);
            ApplyWorldState(d);
        }

        /// <summary>Texte affiché sur le bouton "Continuer" du menu principal.</summary>
        public static string SaveSummary() => SaveSummary(Slot);

        public static string SaveSummary(int slot)
        {
            if (!HasSaveIn(slot)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
                return $"{d.appearance.name} · jour {d.day} · {d.savedAt}";
            }
            catch
            {
                return "";
            }
        }
    }
}
