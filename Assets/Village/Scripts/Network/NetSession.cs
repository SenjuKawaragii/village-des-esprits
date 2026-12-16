#if VILLAGE_NETCODE
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
#if VILLAGE_RELAY
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
#endif

namespace Village.Network
{
    /// <summary>
    /// La connexion entre joueurs (coop jusqu'à 4).
    /// - Un joueur "héberge" : sa partie devient celle de tout le monde (c'est son monde et sa sauvegarde).
    /// - En ligne (Unity Relay) : l'hôte reçoit un code court (ex : K7P2QX), les amis le tapent, où qu'ils soient
    ///   (wifi, 4G, PC ou téléphone). Il faut que le projet soit relié à Unity Cloud.
    /// - Sans Internet / sans Relay : on rejoint avec l'adresse IP de l'hôte (même wifi).
    /// On n'utilise que des messages simples (pas d'objets réseau) : NetSync dit quoi envoyer et quoi en faire.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class NetSession : MonoBehaviour
    {
        public static NetSession Instance { get; private set; }

        public ushort port = 7777;
        public const int MaxPlayers = 4;
        const string Prefix = "v.";

        NetworkManager manager;
        UnityTransport transport;
        readonly Dictionary<string, Action<ulong, FastBufferReader>> handlers = new Dictionary<string, Action<ulong, FastBufferReader>>();

        /// <summary>Vrai : le paquet réseau est installé.</summary>
        public static bool Available => true;
        public static bool Active => Instance != null && Instance.manager != null && Instance.manager.IsListening;
        public static bool IsHost => Active && Instance.manager.IsServer;
        public static bool IsClientOnly => Active && !Instance.manager.IsServer;
        public static ulong LocalId => Active ? Instance.manager.LocalClientId : NetworkManager.ServerClientId;
        public static ulong HostId => NetworkManager.ServerClientId;

        /// <summary>Hôte : un joueur vient de se connecter / de partir.</summary>
        public event Action<ulong> PlayerConnected, PlayerDisconnected;
        /// <summary>Invité : connecté à l'hôte.</summary>
        public event Action Connected;
        /// <summary>Invité : la connexion est perdue (ou n'a pas pu se faire).</summary>
        public event Action Disconnected;

        void Awake()
        {
            Instance = this;
            // Une ancienne connexion qui traînerait (retour à l'écran titre…)
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.Shutdown();
                Destroy(NetworkManager.Singleton.gameObject);
            }
        }

        void OnDestroy() => Leave();

        // ------------------------------------------------------------------ Connexion

        void CreateManager()
        {
            if (manager != null) return;
            var go = new GameObject("Réseau");
            go.SetActive(false); // on règle tout avant que Unity ne le démarre
            transport = go.AddComponent<UnityTransport>();
            transport.ConnectTimeoutMS = 1000;
            transport.MaxConnectAttempts = 12; // ~12 secondes avant d'abandonner si l'adresse est fausse
            manager = go.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                ConnectionApproval = true,
                EnableSceneManagement = false, // tout le monde a déjà la même scène
                AutoSpawnPlayerPrefabClientSide = false,
            };
            manager.ConnectionApprovalCallback = Approve;
            go.SetActive(true);

            manager.OnClientConnectedCallback += OnClientConnected;
            manager.OnClientDisconnectCallback += OnClientDisconnected;
            Application.runInBackground = true; // le jeu continue quand la fenêtre n'est pas au premier plan
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool full = manager.ConnectedClientsIds.Count >= MaxPlayers;
            response.Approved = !full;
            response.CreatePlayerObject = false;
            response.Reason = full ? "La partie est pleine (4 joueurs maximum)." : null;
        }

        /// <summary>Ouvre la partie en cours aux amis.</summary>
        public bool Host()
        {
            if (Active) return IsHost;
            CreateManager();
            transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            if (!manager.StartHost())
            {
                Leave();
                return false;
            }
            RegisterAll();
            return true;
        }

        /// <summary>Rejoint la partie d'un ami.</summary>
        public bool Join(string address)
        {
            if (Active) return false;
            address = string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim();
            CreateManager();
            transport.SetConnectionData(address, port);
            if (!manager.StartClient())
            {
                Leave();
                return false;
            }
            RegisterAll();
            return true;
        }

        // ------------------------------------------------------------------ En ligne (Unity Relay)

        /// <summary>Le code à donner aux amis quand la partie est ouverte en ligne (sinon vide).</summary>
        public static string JoinCode { get; private set; }

        /// <summary>Vrai : le paquet Relay (Multiplayer Services) est installé.</summary>
#if VILLAGE_RELAY
        public static bool RelayAvailable => true;
#else
        public static bool RelayAvailable => false;
#endif

        /// <summary>Un code Relay : 6 à 8 lettres ou chiffres, sans point (une adresse IP a des points).</summary>
        public static bool LooksLikeCode(string s)
        {
            s = NormalizeCode(s);
            if (s.Length < 6 || s.Length > 8) return false;
            foreach (char c in s)
                if (!char.IsLetterOrDigit(c)) return false;
            return true;
        }

        public static string NormalizeCode(string s) =>
            string.IsNullOrEmpty(s) ? "" : s.Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();

        bool busy;

#if VILLAGE_RELAY
        static async Task SignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static string Explain(Exception e)
        {
            if (e is RelayServiceException re && re.Reason == RelayExceptionReason.JoinCodeNotFound)
                return "Code introuvable. Vérifie-le, ou demande à ton ami de rouvrir sa partie.";
            string m = e.Message ?? "";
            if (m.IndexOf("project", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("cloud", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Le jeu n'est pas encore relié à Unity Cloud (Edit → Project Settings → Services).";
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return "Pas de connexion Internet.";
            return "Le service en ligne ne répond pas (" + m + ").";
        }
#endif

        /// <summary>
        /// Ouvre la partie en ligne. Renvoie null si c'est bon (le code est dans JoinCode), sinon la raison de l'échec.
        /// </summary>
        public async void HostOnline(Action<string> done)
        {
#if VILLAGE_RELAY
            if (Active) { done?.Invoke(IsHost ? null : "Tu es déjà dans une partie."); return; }
            if (busy) return;
            busy = true;
            string error = null;
            try
            {
                await SignIn();
                var allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
                string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                if (this == null) return; // la scène a changé pendant l'attente
                CreateManager();
                transport.SetRelayServerData(allocation.ToRelayServerData("dtls"));
                if (!manager.StartHost())
                {
                    Leave();
                    error = "Impossible de démarrer la partie.";
                }
                else
                {
                    JoinCode = code;
                    RegisterAll();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Réseau] Relay (héberger) : {e}");
                error = Explain(e);
            }
            finally { busy = false; }
            if (this != null) done?.Invoke(error);
#else
            await System.Threading.Tasks.Task.Yield();
            done?.Invoke("Le paquet en ligne (Multiplayer Services) n'est pas installé.");
#endif
        }

        /// <summary>
        /// Rejoint un ami avec son code. "beforeStart" est appelé juste avant la connexion (le code est valide).
        /// done(null) = connexion lancée ; done(texte) = échec, avec la raison.
        /// </summary>
        public async void JoinOnline(string code, Action beforeStart, Action<string> done)
        {
#if VILLAGE_RELAY
            if (Active || busy) return;
            busy = true;
            string error = null;
            try
            {
                await SignIn();
                var allocation = await RelayService.Instance.JoinAllocationAsync(NormalizeCode(code));
                if (this == null) return;
                beforeStart?.Invoke();
                CreateManager();
                transport.SetRelayServerData(allocation.ToRelayServerData("dtls"));
                if (!manager.StartClient())
                {
                    Leave();
                    error = "Impossible de lancer la connexion.";
                }
                else RegisterAll();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Réseau] Relay (rejoindre) : {e}");
                error = Explain(e);
            }
            finally { busy = false; }
            if (this != null) done?.Invoke(error);
#else
            await System.Threading.Tasks.Task.Yield();
            done?.Invoke("Le paquet en ligne (Multiplayer Services) n'est pas installé.");
#endif
        }

        public void Leave()
        {
            JoinCode = null;
            if (manager == null) return;
            manager.OnClientConnectedCallback -= OnClientConnected;
            manager.OnClientDisconnectCallback -= OnClientDisconnected;
            if (manager.IsListening) manager.Shutdown();
            Destroy(manager.gameObject);
            manager = null;
            transport = null;
        }

        void OnClientConnected(ulong id)
        {
            if (manager.IsServer)
            {
                if (id != manager.LocalClientId) PlayerConnected?.Invoke(id);
            }
            else if (id == manager.LocalClientId)
            {
                Connected?.Invoke();
            }
        }

        void OnClientDisconnected(ulong id)
        {
            if (manager == null) return;
            if (manager.IsServer)
            {
                if (id != manager.LocalClientId) PlayerDisconnected?.Invoke(id);
                return;
            }
            // L'invité a perdu l'hôte
            Leave();
            Disconnected?.Invoke();
        }

        // ------------------------------------------------------------------ Messages

        /// <summary>Indique quoi faire quand un message de ce nom arrive (sender = qui l'a envoyé).</summary>
        public void On(string name, Action<ulong, FastBufferReader> handler)
        {
            handlers[name] = handler;
            if (Active) Register(name);
        }

        void RegisterAll()
        {
            foreach (var name in handlers.Keys) Register(name);
        }

        void Register(string name)
        {
            var cmm = manager.CustomMessagingManager;
            if (cmm == null) return;
            cmm.UnregisterNamedMessageHandler(Prefix + name);
            cmm.RegisterNamedMessageHandler(Prefix + name, (sender, reader) =>
            {
                if (!handlers.TryGetValue(name, out var h)) return;
                try { h(sender, reader); }
                catch (Exception e) { Debug.LogError($"[Réseau] Message « {name} » illisible : {e}"); }
            });
        }

        /// <summary>Envoie un message à certains joueurs.</summary>
        public void Send(string name, IReadOnlyList<ulong> to, Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
        {
            if (!Active || to == null || to.Count == 0) return;
            bool big = delivery == NetworkDelivery.ReliableFragmentedSequenced;
            var w = new FastBufferWriter(256, Allocator.Temp, big ? 4 * 1024 * 1024 : 1300);
            try
            {
                write(w);
                if (to.Count == 1) manager.CustomMessagingManager.SendNamedMessage(Prefix + name, to[0], w, delivery);
                else manager.CustomMessagingManager.SendNamedMessage(Prefix + name, to, w, delivery);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Réseau] Envoi de « {name} » impossible : {e.Message}");
            }
            finally
            {
                w.Dispose();
            }
        }

        public void SendTo(ulong id, string name, Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
            => Send(name, new[] { id }, write, delivery);

        /// <summary>Invité → hôte.</summary>
        public void SendToHost(string name, Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
        {
            if (IsClientOnly) SendTo(HostId, name, write, delivery);
        }

        /// <summary>Hôte → tous les invités (sauf "except").</summary>
        public void SendToGuests(string name, Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced, ulong except = ulong.MaxValue)
        {
            if (!IsHost) return;
            var list = Guests(except);
            if (list.Count > 0) Send(name, list, write, delivery);
        }

        /// <summary>Une action faite ici : l'hôte la dit aux invités, un invité la dit à l'hôte (qui la fera suivre).</summary>
        public void Share(string name, Action<FastBufferWriter> write, NetworkDelivery delivery = NetworkDelivery.ReliableSequenced)
        {
            if (IsHost) SendToGuests(name, write, delivery);
            else SendToHost(name, write, delivery);
        }

        public List<ulong> Guests(ulong except = ulong.MaxValue)
        {
            var list = new List<ulong>();
            if (!IsHost) return list;
            foreach (var id in manager.ConnectedClientsIds)
                if (id != manager.LocalClientId && id != except) list.Add(id);
            return list;
        }

        public int PlayerCount => Active && IsHost ? manager.ConnectedClientsIds.Count : 0;

        // ------------------------------------------------------------------ Adresse à donner aux amis

        /// <summary>Les adresses IP de cet ordinateur sur le réseau local (ex : 192.168.1.20).</summary>
        public static List<string> LocalAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var a in ni.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                            list.Add(a.Address.ToString());
                }
            }
            catch (Exception)
            {
                // certaines plateformes ne donnent pas la liste
            }
            if (list.Count == 0) list.Add("(adresse introuvable)");
            return list;
        }
    }
}
#else
using System.Collections.Generic;
using UnityEngine;

namespace Village.Network
{
    /// <summary>
    /// Version sans le paquet réseau (Netcode for GameObjects pas encore installé) : le jeu marche en solo,
    /// le multijoueur est indisponible. L'outil NetcodeSetup installe le paquet et active la vraie version.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class NetSession : MonoBehaviour
    {
        public static NetSession Instance { get; private set; }
        public ushort port = 7777;
        public const int MaxPlayers = 4;

        /// <summary>Faux : le paquet réseau n'est pas installé.</summary>
        public static bool Available => false;
        public static bool Active => false;
        public static bool IsHost => false;
        public static bool IsClientOnly => false;
        public static ulong LocalId => 0;
        public static ulong HostId => 0;

        void Awake() => Instance = this;

        public bool Host() => false;
        public bool Join(string address) => false;
        public static string JoinCode => null;
        public static bool RelayAvailable => false;
        public static bool LooksLikeCode(string s) => false;
        public static string NormalizeCode(string s) => s ?? "";
        public void HostOnline(System.Action<string> done) => done?.Invoke("Le multijoueur n'est pas installé.");
        public void JoinOnline(string code, System.Action beforeStart, System.Action<string> done) => done?.Invoke("Le multijoueur n'est pas installé.");
        public void Leave() { }
        public int PlayerCount => 0;
        public List<ulong> Guests(ulong except = ulong.MaxValue) => new List<ulong>();
        public static List<string> LocalAddresses() => new List<string> { "(multijoueur indisponible)" };
    }
}
#endif