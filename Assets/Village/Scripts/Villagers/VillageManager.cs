using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Player;
using Village.Spirits;
using Village.UI;

namespace Village.Villagers
{
    [Serializable]
    public class VillagerSave
    {
        public Vector2Int home;
        public string name;
        public VillagerJob job;
        public CharacterAppearance look;
        public int friendship, talkDay, giftDay, requestCount, requestDay, heartSeen, wish, wishDay;
        public bool wishHeard;
        public ItemId requestItem;
    }

    /// <summary>
    /// La vie du village : devant une maison vide, quelqu'un vient attendre qu'on l'accueille (voir Newcomer).
    /// Crée aussi le sanctuaire de l'esprit-renard au début de la partie.
    /// </summary>
    public class VillageManager : MonoBehaviour
    {
        public static VillageManager Instance { get; private set; }

        public PlayerInteractor player;
        [Tooltip("Position du sanctuaire de l'esprit-renard.")]
        public Vector2 shrinePosition = new Vector2(3.5f, 3f);

        readonly List<PlacedBuilding> houses = new List<PlacedBuilding>();
        readonly Dictionary<Vector2Int, Villager> residents = new Dictionary<Vector2Int, Villager>();
        Transform villagersRoot;

        static readonly string[] Names =
        {
            "Hana", "Kenji", "Yuki", "Sora", "Ren", "Aiko", "Haru", "Mei",
            "Taro", "Nori", "Kaito", "Emi", "Riku", "Sakura", "Daichi", "Momo",
        };

        // Ordre d'arrivée des métiers : la marchande d'abord, pour gagner des pièces
        static readonly VillagerJob[] JobOrder =
        {
            VillagerJob.Marchande, VillagerJob.Jardinier, VillagerJob.Bucheron, VillagerJob.TailleurDePierre,
        };

        public IReadOnlyCollection<Villager> Residents => residents.Values;

        /// <summary>Quelqu'un habite-t-il la maison posée à cette origine ?</summary>
        public bool IsInhabited(Vector2Int home) => residents.TryGetValue(home, out var v) && v != null;

        void Awake() => Instance = this;

        void Start()
        {
            villagersRoot = new GameObject("Villageois").transform;
            SpiritCompanion.Spawn(shrinePosition, player);

            if (BuildMode.Instance != null) BuildMode.Instance.BuildingPlaced += OnBuildingPlaced;
        }

        void OnDestroy()
        {
            if (BuildMode.Instance != null) BuildMode.Instance.BuildingPlaced -= OnBuildingPlaced;
        }

        void OnBuildingPlaced(PlacedBuilding b, bool fromSave)
        {
            if (!BuildingDatabase.IsHouse(b.id)) return;
            houses.Add(b);
            if (!fromSave)
                HUD.Instance?.ShowDialogue("Village", "Une maison toute neuve ! Dès demain, quelqu'un viendra peut-être attendre devant la porte. À toi de l'accueillir (touche H).", 6f);
            if (!fromSave) Life.LifeManager.State.plus.guestDay = Mathf.Max(Life.LifeManager.State.plus.guestDay, Life.LifeManager.Day + 1);
        }

        // ------------------------------------------------------------------ Les nouveaux venus

        Newcomer guest; // une seule personne attend à la fois
        float nextGuest;

        /// <summary>Dans la journée, s'il y a une maison vide, quelqu'un vient attendre devant. Il s'installe si on l'accueille.</summary>
        void Update()
        {
            if (Time.time < nextGuest) return;
            nextGuest = Time.time + 1f;
            if (!Plus.P.Started || Network.NetSession.IsClientOnly) return; // en coop, c'est l'hôte qui accueille
            if (guest != null)
            {
                if (!Vacant(guest.house)) Destroy(guest.gameObject); // la maison a été prise, déplacée ou démolie
                return;
            }
            float hour = Life.LifeManager.Hour;
            if (Life.LifeManager.Day < Life.LifeManager.State.plus.guestDay || hour < 7f || hour >= 20f || !Story.StoryManager.State.introDone) return;
            foreach (var h in houses)
            {
                if (!Vacant(h)) continue;
                guest = Newcomer.Create(h, PickName(), NextJob, PickLook(), villagersRoot);
                if (Plus.P.Outside) HUD.Instance?.Toast("Quelqu'un attend devant une maison vide. Va l'accueillir (touche H) !", 5f);
                return;
            }
        }

        public void WelcomeGuest()
        {
            if (guest == null || !Vacant(guest.house)) return;
            var v = SpawnVillager(guest.house.origin, guest.fullName, guest.job, guest.look);
            Sparkles.Burst((Vector2)guest.transform.position + new Vector2(0f, 0.9f), Sparkles.Party, 26, 5f, 1f, 3f);
            Leave(residents.Count < 4 ? 1 : 3); // au début un par jour, ensuite un tous les trois jours
            if (Network.NetSession.Active) Network.NetSync.ShareVillagers();
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.ShowDialogue(v.villagerName, "« Merci ! Je pose mes affaires, et je suis à toi. Enfin, au village. »", 4f);
            HUD.Instance?.Toast($"{v.villagerName} ({Villager.JobName(v.job)}) s'installe au village !", 4f);
        }

        public void SendGuestAway()
        {
            if (guest == null) return;
            HUD.Instance?.ShowDialogue(guest.fullName, "« Je comprends. Bonne route à ton village ! »", 4f);
            Leave(3);
        }

        void Leave(int days)
        {
            Life.LifeManager.State.plus.guestDay = Life.LifeManager.Day + days;
            Destroy(guest.gameObject);
            guest = null;
        }

        bool Vacant(PlacedBuilding h) => h != null && !residents.ContainsKey(h.origin)
            && !(h.origin == Life.RimuruNpc.HomeOrigin && Life.LifeManager.State.rimuruArrived); // chez Rimuru

        /// <summary>Un villageois fait venir un ami tout de suite, s'il y a une maison vide (sinon null).</summary>
        public Villager InviteFriend()
        {
            foreach (var h in houses) if (Vacant(h)) return Settle(h);
            return null;
        }

        VillagerJob NextJob => JobOrder[residents.Count % JobOrder.Length];
        Villager Settle(PlacedBuilding h) => SpawnVillager(h.origin, PickName(), NextJob, PickLook());

        CharacterAppearance PickLook()
        {
            var look = CharacterArt.Presets[UnityEngine.Random.Range(0, CharacterArt.Presets.Length)].look;
            look.skin = UnityEngine.Random.Range(0, CharacterPalettes.Skin.Length);
            look.hair = UnityEngine.Random.Range(0, CharacterPalettes.Hair.Length);
            look.outfit = UnityEngine.Random.Range(0, CharacterPalettes.Outfit.Length);
            // Avec le pack complet : un vrai villageois du pack, différent des autres si possible
            // (les formes et couleurs ci-dessus servent de secours si le pack disparaît).
            if (PackArt.VillagerCount > 0) look.style = CharacterAppearance.StyleVillagerBase + PickPackVillager();
            return look;
        }

        int PickPackVillager()
        {
            var free = new List<int>();
            int rimuru = PackArt.VillagerIndexOf("Rimuru");
            for (int i = 0; i < PackArt.VillagerCount; i++) if (i != rimuru) free.Add(i);
            foreach (var r in residents.Values)
                if (r != null && r.Look.IsPackVillager) free.Remove(r.Look.style - CharacterAppearance.StyleVillagerBase);
            if (free.Count == 0) { int k = UnityEngine.Random.Range(0, PackArt.VillagerCount); return k == rimuru ? (k + 1) % PackArt.VillagerCount : k; }
            return free[UnityEngine.Random.Range(0, free.Count)];
        }

        string PickName()
        {
            var used = new HashSet<string>();
            foreach (var r in residents.Values) used.Add(r.villagerName);
            var free = new List<string>();
            foreach (var n in Names) if (!used.Contains(n)) free.Add(n);
            return free.Count > 0 ? free[UnityEngine.Random.Range(0, free.Count)] : "Voisin " + (residents.Count + 1);
        }

        Villager SpawnVillager(Vector2Int home, string villagerName, VillagerJob job, CharacterAppearance look)
        {
            var game = VillageGame.Instance;
            var built = BuildMode.Instance != null ? BuildMode.Instance.At(home) : null;
            var house = BuildingDatabase.Get(built != null ? built.id : BuildingId.Maison);
            var door = new Vector2(home.x + house.size.x / 2f, home.y - 0.4f);

            var go = new GameObject($"{villagerName} ({Villager.JobName(job)})");
            go.transform.SetParent(villagersRoot);
            go.transform.position = door;

            var bodySr = game.CreateSprite("Corps", null, door, go.transform);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = 3f;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);

            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = 2.5f;

            var visual = go.AddComponent<CharacterVisual>();
            visual.target = bodySr;
            visual.motor = motor;
            look.name = villagerName;
            visual.Apply(look);

            var v = go.AddComponent<Villager>();
            v.villagerName = villagerName;
            v.job = job;
            v.home = home;
            v.door = door;

            residents[home] = v;
            return v;
        }

        /// <summary>Une maison a été déplacée : son habitant (et son couple) la suit.</summary>
        public void MoveHome(Vector2Int from, Vector2Int to)
        {
            houses.RemoveAll(h => h == null);
            if (!residents.TryGetValue(from, out var v)) return;
            residents.Remove(from);
            residents[to] = v;
            if (v == null) return;
            var built = BuildMode.Instance.At(to);
            v.HomeMoved(to, new Vector2(to.x + BuildingDatabase.Get(built != null ? built.id : BuildingId.Maison).size.x / 2f, to.y - 0.4f));
            foreach (var c in Life.LifeManager.State.plus.couples)
            {
                if (c.a == from) c.a = to;
                if (c.b == from) c.b = to;
            }
        }

        // ------------------------------------------------------------------ Sauvegarde

        public List<VillagerSave> Snapshot()
        {
            var list = new List<VillagerSave>();
            foreach (var v in residents.Values)
                list.Add(new VillagerSave
                {
                    home = v.home, name = v.villagerName, job = v.job, look = v.Look,
                    friendship = v.friendship, talkDay = v.talkDay, giftDay = v.giftDay,
                    requestItem = v.requestItem, requestCount = v.requestCount, requestDay = v.requestDay, heartSeen = v.heartSeen,
                    wish = v.wish, wishDay = v.wishDay, wishHeard = v.wishHeard,
                });
            return list;
        }

        public void Restore(List<VillagerSave> saved)
        {
            if (saved == null) return;
            foreach (var s in saved)
                if (!residents.ContainsKey(s.home))
                {
                    var v = SpawnVillager(s.home, s.name, s.job, s.look);
                    v.friendship = s.friendship; v.talkDay = s.talkDay; v.giftDay = s.giftDay;
                    v.requestItem = s.requestItem; v.requestCount = s.requestCount; v.requestDay = s.requestDay; v.heartSeen = s.heartSeen;
                    v.wish = s.wish; v.wishDay = s.wishDay; v.wishHeard = s.wishHeard;
                }
        }

        /// <summary>Un moment partagé avec tout le village (les fêtes).</summary>
        public void BefriendAll(int points)
        {
            foreach (var v in residents.Values) if (v != null) v.AddFriendship(points);
        }
    }
}
