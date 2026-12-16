#if VILLAGE_NETCODE
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Farming;
using Village.Player;
using Village.Save;
using Village.UI;
using Village.Villagers;

namespace Village.Network
{
    /// <summary>
    /// Ce que les joueurs se disent en coop.
    /// - L'hôte a le "vrai" monde : l'heure, les yokai, la pousse des cultures, l'arrivée des villageois.
    /// - Chacun fait ses actions chez soi (couper, construire, planter…) puis les annonce ;
    ///   l'hôte les fait suivre aux autres invités.
    /// - Chacun garde son propre inventaire, ses pièces, ses cœurs et son Kurama.
    /// </summary>
    public class NetSync : MonoBehaviour
    {
        public static NetSync Instance { get; private set; }

        public PlayerInteractor player;

        [Tooltip("Envois par seconde de la position des joueurs.")]
        public float stateRate = 15f;
        public float yokaiRate = 10f;

        readonly Dictionary<ulong, RemotePlayer> remotes = new Dictionary<ulong, RemotePlayer>();
        readonly Dictionary<int, float> puppetSeen = new Dictionary<int, float>();
        public IEnumerable<RemotePlayer> Remotes => remotes.Values;
        public int RemoteCount => remotes.Count;

        Transform remotesRoot;
        CharacterVisual localVisual;
        float stateTimer, timeTimer, yokaiTimer, lookTimer, listTimer;
        bool lookDirty;
        UnityEngine.UI.Text playerList;
        GameObject playerListBox;

        [Serializable]
        class VillagerList { public List<VillagerSave> list = new List<VillagerSave>(); }

        void Awake() => Instance = this;

        void Start()
        {
            remotesRoot = new GameObject("Autres joueurs").transform;
            localVisual = player != null ? player.GetComponent<CharacterVisual>() : null;
            BuildPlayerList();

            var s = NetSession.Instance;
            s.On("hello", OnHello);
            s.On("welcome", OnWelcome);
            s.On("state", OnState);
            s.On("players", OnPlayers);
            s.On("mylook", OnMyLook);
            s.On("look", OnLook);
            s.On("left", OnLeft);
            s.On("time", OnTime);
            s.On("deplete", OnDeplete);
            s.On("build", OnBuild);
            s.On("plot", OnPlot);
            s.On("villagers", OnVillagers);
            s.On("yokai", OnYokai);
            s.On("ygone", OnYokaiGone);
            s.On("yhit", OnYokaiHit);
            s.On("loot", OnLoot);
            s.On("hurt", OnHurt);

            s.PlayerDisconnected += OnPlayerDisconnected;
            s.Connected += OnConnected;
            s.Disconnected += OnDisconnected;

            Harvestable.Harvested += OnHarvested;
            CropPlot.Changed += OnPlotChanged;
            Yokai.Vanishing += OnYokaiVanishing;
            if (BuildMode.Instance != null) BuildMode.Instance.BuildingPlaced += OnBuildingPlaced;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            if (localVisual != null) localVisual.Changed += OnLocalLookChanged;
        }

        void OnDestroy()
        {
            // Les événements "static" survivent à la scène : il faut absolument se désabonner
            Harvestable.Harvested -= OnHarvested;
            CropPlot.Changed -= OnPlotChanged;
            Yokai.Vanishing -= OnYokaiVanishing;
            if (BuildMode.Instance != null) BuildMode.Instance.BuildingPlaced -= OnBuildingPlaced;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            if (localVisual != null) localVisual.Changed -= OnLocalLookChanged;
            var s = NetSession.Instance;
            if (s != null)
            {
                s.PlayerDisconnected -= OnPlayerDisconnected;
                s.Connected -= OnConnected;
                s.Disconnected -= OnDisconnected;
            }
        }

        static NetSession Net => NetSession.Instance;

        // ------------------------------------------------------------------ Envois réguliers

        /// <summary>Liste des joueurs en haut à droite, sous les pièces (chaque nom a la couleur de sa flèche).</summary>
        void BuildPlayerList()
        {
            var canvas = UIFactory.CreateCanvas("Joueurs en ligne", 11);
            canvas.transform.SetParent(transform, false);
            var bg = UIFactory.Plate(canvas.transform, "Liste des joueurs");
            bg.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -202f), new Vector2(360f, 190f));
            playerList = UIFactory.Label(bg.transform, "", 26, TextAnchor.UpperLeft);
            playerList.rectTransform.Stretch(20f);
            playerList.supportRichText = true;
            playerListBox = bg.gameObject;
            playerListBox.SetActive(false);
        }

        void RefreshPlayerList()
        {
            bool show = NetSession.Active && !VillageGame.UIBlocking;
            if (playerListBox.activeSelf != show) playerListBox.SetActive(show);
            if (!show) return;

            var sb = new System.Text.StringBuilder(NetSession.IsHost ? "Ta partie (hôte)\n" : "Village d'un ami\n");
            string me = localVisual != null && !string.IsNullOrEmpty(localVisual.Current.name) ? localVisual.Current.name : "Moi";
            sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(RemotePlayer.ColorOf(NetSession.LocalId))}>● {me} (toi)</color>");
            foreach (var rp in remotes.Values)
                if (rp != null)
                    sb.Append($"\n<color=#{ColorUtility.ToHtmlStringRGB(RemotePlayer.ColorOf(rp.clientId))}>● {rp.PlayerName}</color>");
            playerList.text = sb.ToString();
        }

        void Update()
        {
            listTimer -= Time.unscaledDeltaTime;
            if (listTimer <= 0f) { listTimer = 0.5f; RefreshPlayerList(); }

            if (!NetSession.Active)
            {
                if (remotes.Count > 0) ClearRemotes();
                return;
            }

            stateTimer -= Time.unscaledDeltaTime;
            if (stateTimer <= 0f)
            {
                stateTimer = 1f / stateRate;
                if (NetSession.IsHost) SendPlayers();
                else SendMyState();
            }

            if (NetSession.IsHost)
            {
                timeTimer -= Time.unscaledDeltaTime;
                if (timeTimer <= 0f) { timeTimer = 1f; SendTime(); }

                yokaiTimer -= Time.unscaledDeltaTime;
                if (yokaiTimer <= 0f) { yokaiTimer = 1f / yokaiRate; SendYokai(); }
            }
            else
            {
                RemoveStalePuppets();
            }

            lookTimer -= Time.unscaledDeltaTime;
            if (lookDirty && lookTimer <= 0f)
            {
                lookDirty = false;
                lookTimer = 0.5f; // l'écran de création change l'apparence très souvent : on regroupe
                SendMyLook();
            }
        }

        int LocalDir => localVisual != null ? localVisual.Dir : 0;
        bool LocalMoving => player != null && player.Motor.IsMoving;
        bool LocalAttacking => localVisual != null && localVisual.Attacking;
        string LocalLookJson => JsonUtility.ToJson(localVisual != null ? localVisual.Current : AppearanceStore.Load());

        void SendMyState()
        {
            Vector2 pos = player.transform.position;
            int dir = LocalDir; bool moving = LocalMoving, attacking = LocalAttacking;
            Net.SendToHost("state", w =>
            {
                w.WriteValueSafe(pos);
                w.WriteValueSafe((byte)dir);
                w.WriteValueSafe(moving);
                w.WriteValueSafe(attacking);
            }, NetworkDelivery.UnreliableSequenced);
        }

        /// <summary>Hôte : la position de tout le monde (lui compris), pour chaque invité.</summary>
        void SendPlayers()
        {
            if (Net.Guests().Count == 0) return;
            Vector2 myPos = player.transform.position;
            int myDir = LocalDir; bool myMoving = LocalMoving, myAttacking = LocalAttacking;
            var list = new List<RemotePlayer>(remotes.Values);
            Net.SendToGuests("players", w =>
            {
                w.WriteValueSafe(list.Count + 1);
                WritePlayer(w, NetSession.LocalId, myPos, myDir, myMoving, myAttacking);
                foreach (var rp in list)
                    WritePlayer(w, rp.clientId, rp.Position, rp.Dir, rp.Moving, rp.AttackingNow);
            }, NetworkDelivery.UnreliableSequenced);
        }

        static void WritePlayer(FastBufferWriter w, ulong id, Vector2 pos, int dir, bool moving, bool attacking)
        {
            w.WriteValueSafe(id);
            w.WriteValueSafe(pos);
            w.WriteValueSafe((byte)dir);
            w.WriteValueSafe(moving);
            w.WriteValueSafe(attacking);
        }

        void SendTime()
        {
            var c = DayNightCycle.Instance;
            if (c == null) return;
            int day = c.Day; float hour = c.Hour;
            Net.SendToGuests("time", w => { w.WriteValueSafe(day); w.WriteValueSafe(hour); }, NetworkDelivery.UnreliableSequenced);
        }

        void SendYokai()
        {
            if (Net.Guests().Count == 0) return;
            var list = new List<Yokai>();
            foreach (var y in Yokai.All) if (y != null && y.Alive) list.Add(y);
            Net.SendToGuests("yokai", w =>
            {
                w.WriteValueSafe(list.Count);
                foreach (var y in list)
                {
                    w.WriteValueSafe(y.netId);
                    w.WriteValueSafe((byte)y.kind);
                    w.WriteValueSafe((Vector2)y.transform.position);
                    w.WriteValueSafe((byte)CharacterVisual.DirOf(y.Facing));
                    w.WriteValueSafe(y.Moving);
                    w.WriteValueSafe(y.Flashing);
                    w.WriteValueSafe(y.Winding);
                }
            }, NetworkDelivery.UnreliableSequenced);
        }

        void OnLocalLookChanged(CharacterAppearance look) => lookDirty = true;

        void SendMyLook()
        {
            string json = LocalLookJson;
            if (NetSession.IsHost)
            {
                ulong me = NetSession.LocalId;
                Net.SendToGuests("look", w => { w.WriteValueSafe(me); w.WriteValueSafe(json); });
            }
            else Net.SendToHost("mylook", w => w.WriteValueSafe(json));
        }

        // ------------------------------------------------------------------ Arrivée et départ

        /// <summary>Invité : connecté ! On se présente à l'hôte.</summary>
        void OnConnected()
        {
            string json = LocalLookJson;
            Net.SendToHost("hello", w => w.WriteValueSafe(json));
        }

        /// <summary>Hôte : un ami se présente. On lui envoie tout le village.</summary>
        void OnHello(ulong sender, FastBufferReader r)
        {
            if (!NetSession.IsHost) return;
            r.ReadValueSafe(out string json);
            var look = ParseLook(json);
            var rp = GetOrCreate(sender, look);
            rp.SetLook(look);

            string world = SaveSystem.Instance != null ? SaveSystem.Instance.CaptureWorldJson() : "{}";
            var players = new List<(ulong id, string look)> { (NetSession.LocalId, LocalLookJson) };
            foreach (var other in remotes.Values)
                if (other.clientId != sender) players.Add((other.clientId, JsonUtility.ToJson(other.visual.Current)));

            Net.SendTo(sender, "welcome", w =>
            {
                w.WriteValueSafe(world);
                w.WriteValueSafe(players.Count);
                foreach (var p in players) { w.WriteValueSafe(p.id); w.WriteValueSafe(p.look); }
            }, NetworkDelivery.ReliableFragmentedSequenced);

            Net.SendToGuests("look", w => { w.WriteValueSafe(sender); w.WriteValueSafe(json); }, except: sender);
            Audio.AudioManager.Play(Audio.Sfx.Spirit);
            HUD.Instance?.Toast($"{rp.PlayerName} a rejoint le village !", 4f);
        }

        /// <summary>Invité : l'hôte nous envoie son village et la liste des joueurs.</summary>
        void OnWelcome(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string world);
            SaveSystem.Instance?.ApplyWorldJson(world);

            r.ReadValueSafe(out int count);
            string hostName = "l'hôte";
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out ulong id);
                r.ReadValueSafe(out string json);
                if (id == NetSession.LocalId) continue;
                var look = ParseLook(json);
                GetOrCreate(id, look).SetLook(look);
                if (id == NetSession.HostId && !string.IsNullOrEmpty(look.name)) hostName = look.name;
            }
            Audio.AudioManager.Play(Audio.Sfx.Spirit);
            HUD.Instance?.ShowDialogue("Coop", $"Bienvenue dans le village de {hostName} ! Vous partagez le monde, mais chacun garde son sac et ses pièces.", 6f);
        }

        void OnPlayerDisconnected(ulong id)
        {
            string name = remotes.TryGetValue(id, out var rp) && rp != null ? rp.PlayerName : "Un ami";
            RemoveRemote(id);
            Net.SendToGuests("left", w => w.WriteValueSafe(id));
            HUD.Instance?.Toast($"{name} a quitté le village.", 4f);
        }

        void OnLeft(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out ulong id);
            string name = remotes.TryGetValue(id, out var rp) && rp != null ? rp.PlayerName : "Un ami";
            RemoveRemote(id);
            HUD.Instance?.Toast($"{name} a quitté le village.", 4f);
        }

        /// <summary>Invité : l'hôte est parti (ou on n'a pas pu le joindre). Retour à l'écran titre.</summary>
        void OnDisconnected()
        {
            ClearRemotes();
            HUD.Instance?.ShowDialogue("Coop", "La connexion avec l'hôte est coupée. Retour à l'écran titre…", 4f);
            StartCoroutine(BackToTitle());
        }

        IEnumerator BackToTitle()
        {
            yield return new WaitForSecondsRealtime(3.5f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        // ------------------------------------------------------------------ Joueurs

        void OnState(ulong sender, FastBufferReader r)
        {
            if (!NetSession.IsHost) return;
            r.ReadValueSafe(out Vector2 pos);
            r.ReadValueSafe(out byte dir);
            r.ReadValueSafe(out bool moving);
            r.ReadValueSafe(out bool attacking);
            if (remotes.TryGetValue(sender, out var rp) && rp != null) rp.SetState(pos, dir, moving, attacking);
        }

        void OnPlayers(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out ulong id);
                r.ReadValueSafe(out Vector2 pos);
                r.ReadValueSafe(out byte dir);
                r.ReadValueSafe(out bool moving);
                r.ReadValueSafe(out bool attacking);
                if (id == NetSession.LocalId) continue;
                GetOrCreate(id, CharacterAppearance.Default).SetState(pos, dir, moving, attacking);
            }
        }

        /// <summary>Hôte : un invité a changé d'apparence.</summary>
        void OnMyLook(ulong sender, FastBufferReader r)
        {
            if (!NetSession.IsHost) return;
            r.ReadValueSafe(out string json);
            GetOrCreate(sender, ParseLook(json)).SetLook(ParseLook(json));
            Net.SendToGuests("look", w => { w.WriteValueSafe(sender); w.WriteValueSafe(json); }, except: sender);
        }

        void OnLook(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out ulong id);
            r.ReadValueSafe(out string json);
            if (id == NetSession.LocalId) return;
            var look = ParseLook(json);
            GetOrCreate(id, look).SetLook(look);
        }

        RemotePlayer GetOrCreate(ulong id, CharacterAppearance look)
        {
            if (remotes.TryGetValue(id, out var rp) && rp != null) return rp;
            rp = RemotePlayer.Create(id, look, remotesRoot);
            remotes[id] = rp;
            return rp;
        }

        void RemoveRemote(ulong id)
        {
            if (remotes.TryGetValue(id, out var rp) && rp != null) Destroy(rp.gameObject);
            remotes.Remove(id);
        }

        void ClearRemotes()
        {
            foreach (var rp in remotes.Values) if (rp != null) Destroy(rp.gameObject);
            remotes.Clear();
        }

        static CharacterAppearance ParseLook(string json)
        {
            try { return JsonUtility.FromJson<CharacterAppearance>(json); }
            catch { return CharacterAppearance.Default; }
        }

        // ------------------------------------------------------------------ Le monde

        void OnTime(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int day);
            r.ReadValueSafe(out float hour);
            if (NetSession.IsClientOnly) DayNightCycle.Instance?.ApplyNetTime(day, hour);
        }

        /// <summary>Le joueur d'ici a fini de récolter une ressource.</summary>
        void OnHarvested(Harvestable h, PlayerInteractor who)
        {
            if (!NetSession.Active || who != player) return;
            Vector2 pos = h.transform.position;
            Net.Share("deplete", w => w.WriteValueSafe(pos));
        }

        void OnDeplete(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out Vector2 pos);
            Harvestable.At(pos)?.DepleteFromNetwork();
            if (NetSession.IsHost) Net.SendToGuests("deplete", w => w.WriteValueSafe(pos), except: sender);
        }

        void OnBuildingPlaced(PlacedBuilding b, bool fromSave)
        {
            if (!NetSession.Active || fromSave) return;
            int id = (int)b.id, style = b.style; Vector2Int o = b.origin;
            Net.Share("build", w => { w.WriteValueSafe(id); w.WriteValueSafe(o.x); w.WriteValueSafe(o.y); w.WriteValueSafe(style); });
        }

        void OnBuild(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int id);
            r.ReadValueSafe(out int x);
            r.ReadValueSafe(out int y);
            r.ReadValueSafe(out int style);
            var o = new Vector2Int(x, y);
            var bid = (BuildingId)id;
            if (BuildMode.Instance != null && BuildMode.Instance.PlaceFromFriend(bid, o, style) != null) Audio.AudioManager.Play(Audio.Sfx.Build);
            if (NetSession.IsHost) Net.SendToGuests("build", w => { w.WriteValueSafe(id); w.WriteValueSafe(x); w.WriteValueSafe(y); w.WriteValueSafe(style); }, except: sender);
        }

        void OnPlotChanged(CropPlot plot)
        {
            if (!NetSession.Active) return;
            SharePlot(plot, ulong.MaxValue);
        }

        void SharePlot(CropPlot plot, ulong except)
        {
            var o = plot.Origin;
            int crop = plot.CropIndex, growth = plot.Growth;
            bool watered = plot.Watered;
            Action<FastBufferWriter> write = w =>
            {
                w.WriteValueSafe(o.x); w.WriteValueSafe(o.y);
                w.WriteValueSafe(crop); w.WriteValueSafe(growth); w.WriteValueSafe(watered);
            };
            if (NetSession.IsHost) Net.SendToGuests("plot", write, except: except);
            else Net.SendToHost("plot", write);
        }

        void OnPlot(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int x);
            r.ReadValueSafe(out int y);
            r.ReadValueSafe(out int crop);
            r.ReadValueSafe(out int growth);
            r.ReadValueSafe(out bool watered);
            var plot = BuildMode.Instance != null ? BuildMode.Instance.At(new Vector2Int(x, y))?.GetComponent<CropPlot>() : null;
            if (plot == null) return;
            plot.RestoreState(crop, growth, watered);
            if (NetSession.IsHost) SharePlot(plot, sender);
        }

        /// <summary>Hôte : nouveau jour. Après la pousse des cultures, on envoie les parcelles et les villageois.</summary>
        void OnNewDay(int day)
        {
            if (NetSession.IsHost) StartCoroutine(SendDayResults());
        }

        IEnumerator SendDayResults()
        {
            yield return null; // les parcelles et le village ont fait leur nouveau jour
            if (BuildMode.Instance != null)
                foreach (var b in BuildMode.Instance.Buildings)
                {
                    var plot = b != null ? b.GetComponent<CropPlot>() : null;
                    if (plot != null) SharePlot(plot, ulong.MaxValue);
                }
            ShareVillagers();
        }

        /// <summary>Hôte : envoie la liste des villageois aux amis (chaque matin, et quand quelqu'un est accueilli).</summary>
        public static void ShareVillagers()
        {
            if (NetSession.IsHost && VillageManager.Instance != null)
            {
                string json = JsonUtility.ToJson(new VillagerList { list = VillageManager.Instance.Snapshot() });
                Net.SendToGuests("villagers", w => w.WriteValueSafe(json), NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void OnVillagers(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string json);
            var data = JsonUtility.FromJson<VillagerList>(json);
            if (data != null) VillageManager.Instance?.Restore(data.list);
        }

        // ------------------------------------------------------------------ Yokai et combat

        void OnYokai(ulong sender, FastBufferReader r)
        {
            if (!NetSession.IsClientOnly) return;
            r.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                r.ReadValueSafe(out int id);
                r.ReadValueSafe(out byte kind);
                r.ReadValueSafe(out Vector2 pos);
                r.ReadValueSafe(out byte dir);
                r.ReadValueSafe(out bool moving);
                r.ReadValueSafe(out bool flash);
                r.ReadValueSafe(out bool winding);

                var y = FindYokai(id);
                if (y == null)
                {
                    if (YokaiSpawner.Instance == null) continue;
                    y = YokaiSpawner.Instance.Create((YokaiKind)kind, pos, id, true);
                }
                y.SetPuppetState(pos, dir, moving, flash, winding);
                puppetSeen[id] = Time.unscaledTime;
            }
        }

        void RemoveStalePuppets()
        {
            // Un yokai dont l'hôte ne parle plus depuis 2 secondes a disparu (message perdu, aube…)
            foreach (var y in Yokai.All.ToArray())
            {
                if (y == null || !y.puppet || !y.Alive) continue;
                if (!puppetSeen.TryGetValue(y.netId, out var t) || Time.unscaledTime - t > 2f)
                {
                    puppetSeen.Remove(y.netId);
                    y.VanishFromNetwork(false);
                }
            }
        }

        static Yokai FindYokai(int id)
        {
            foreach (var y in Yokai.All) if (y != null && y.netId == id) return y;
            return null;
        }

        void OnYokaiVanishing(Yokai y, bool defeated)
        {
            if (!NetSession.IsHost) return;
            int id = y.netId;
            Net.SendToGuests("ygone", w => { w.WriteValueSafe(id); w.WriteValueSafe(defeated); });
        }

        void OnYokaiGone(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int id);
            r.ReadValueSafe(out bool defeated);
            puppetSeen.Remove(id);
            FindYokai(id)?.VanishFromNetwork(defeated);
        }

        /// <summary>Invité : on a frappé un yokai de l'hôte.</summary>
        public void SendYokaiHit(int id, int damage, Vector2 from, bool heavy)
        {
            Net?.SendToHost("yhit", w => { w.WriteValueSafe(id); w.WriteValueSafe(damage); w.WriteValueSafe(from); w.WriteValueSafe(heavy); });
        }

        void OnYokaiHit(ulong sender, FastBufferReader r)
        {
            if (!NetSession.IsHost) return;
            r.ReadValueSafe(out int id);
            r.ReadValueSafe(out int damage);
            r.ReadValueSafe(out Vector2 from);
            r.ReadValueSafe(out bool heavy);
            FindYokai(id)?.TakeHitFrom(damage, from, sender, heavy);
        }

        /// <summary>Hôte : un ami a vaincu un yokai, il reçoit le butin chez lui.</summary>
        public void SendLoot(ulong id, YokaiKind kind)
        {
            int k = (int)kind;
            Net?.SendTo(id, "loot", w => w.WriteValueSafe(k));
        }

        void OnLoot(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int kind);
            Yokai.GiveLoot(player, (YokaiKind)kind);
        }

        /// <summary>Hôte : un yokai a touché un ami.</summary>
        public void SendHurt(ulong id, int quarters, Vector2 from)
        {
            Net?.SendTo(id, "hurt", w => { w.WriteValueSafe(quarters); w.WriteValueSafe(from); });
        }

        void OnHurt(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int quarters);
            r.ReadValueSafe(out Vector2 from);
            player.GetComponent<PlayerHealth>()?.Hurt(quarters, from);
        }
    }
}
#else
using System.Collections.Generic;
using UnityEngine;
using Village.Combat;
using Village.Player;

namespace Village.Network
{
    /// <summary>Version sans le paquet réseau : rien à synchroniser, on joue en solo.</summary>
    public class NetSync : MonoBehaviour
    {
        public static NetSync Instance { get; private set; }
        public PlayerInteractor player;
        public float stateRate = 15f;
        public float yokaiRate = 10f;

        static readonly List<RemotePlayer> none = new List<RemotePlayer>();
        public IEnumerable<RemotePlayer> Remotes => none;
        public int RemoteCount => 0;

        void Awake() => Instance = this;

        public void SendYokaiHit(int id, int damage, Vector2 from, bool heavy) { }
        public static void ShareVillagers() { }
        public void SendLoot(ulong id, YokaiKind kind) { }
        public void SendHurt(ulong id, int quarters, Vector2 from) { }
    }
}
#endif