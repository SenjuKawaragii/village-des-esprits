using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Character;
using Village.Save;

namespace Village.UI
{
    /// <summary>
    /// Écran titre (Continuer, Nouvelle partie, Options, Quitter)
    /// et menu pause (Échap ou bouton Start de la manette) : Reprendre, Sauvegarder, Options, Écran titre, Quitter.
    /// Le jeu est figé pendant que ces menus sont ouverts.
    /// </summary>
    [DefaultExecutionOrder(100)] // après les autres fenêtres : elles "mangent" Échap en premier
    public class GameMenus : MonoBehaviour
    {
        public static GameMenus Instance { get; private set; }

        public CharacterCreatorUI creator;

        GameObject title, pause, options;
        Button continueButton, firstPauseButton, firstOptionsButton;
        Text continueInfo, musicText, sfxText;
        GameObject optionsReturnTo;

        public bool IsPaused => pause != null && pause.activeSelf;

        void Awake() => Instance = this;

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("Menus", 80);
            canvas.transform.SetParent(transform, false);

            BuildTitle(canvas.transform);
            BuildPause(canvas.transform);
            BuildOptions(canvas.transform);
            BuildJoin(canvas.transform);

            // Nouvelle partie + : on vient de relancer la scène, la partie commence tout de suite
            if (Plus.NewGamePlus.Pending()) NewGame();
            else ShowTitle();
        }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool escape = (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            bool back = pad != null && pad.buttonEast.wasPressedThisFrame;
            if ((!escape && !back) || VillageGame.EscapeConsumed) return;

            if (options.activeSelf) { CloseOptions(); return; }
            if (joinPanel.activeSelf)
            {
                if (addressField.isFocused && !back) return;
                joinPanel.SetActive(false);
                ShowTitle(multiPage);
                return;
            }
            if (title.activeSelf && !mainPage.gameObject.activeSelf) { AudioManager.Play(Sfx.Click); ShowPage(mainPage); return; }
            if (pause.activeSelf) { Resume(); return; }
            if (escape && !title.activeSelf && !VillageGame.UIBlocking) OpenPause();
        }

        // ------------------------------------------------------------------ Écran titre

        void BuildTitle(Transform canvas)
        {
            var bg = UIFactory.Panel(canvas, "Écran titre", new Color(0.08f, 0.06f, 0.16f, 1f));
            bg.rectTransform.Stretch();
            title = bg.gameObject;
            var t = bg.transform;
            TitleScreen.Build(t);

            var name = UIFactory.Label(t, "Le Village des Esprits", 120).AsTitle();
            name.GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);
            name.color = new Color(1f, 0.93f, 0.8f);
            name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1800f, 150f));

            var sub = UIFactory.Label(t, "Fais renaître le village, cultive la terre, apprivoise les esprits.", 34);
            sub.fontStyle = FontStyle.Italic;
            sub.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(1600f, 60f));

            // Page d'accueil
            mainPage = Page(t, "Accueil");
            firstMainButton = MenuButton(mainPage, "Solo", 0, () => ShowPage(soloPage));
            MenuButton(mainPage, "Multijoueur", 1, () => ShowPage(multiPage));
            MenuButton(mainPage, "Options", 2, () => OpenOptions(title));
            MenuButton(mainPage, "Quitter", 3, Quit);

            // Solo
            soloPage = Page(t, "Solo");
            PageTitle(soloPage, "Solo");
            // Trois emplacements de partie, sans lien entre eux : une partie pleine se continue, une vide commence
            for (int i = 0; i < SaveSystem.Slots; i++)
            {
                int slot = i;
                slotButtons[i] = MenuButton(soloPage, $"Partie {i + 1}", i, () => PickSlot(slot));
                slotInfos[i] = SubLabel(slotButtons[i]);
                eraseButtons[i] = UIFactory.MakeButton(soloPage, "Effacer", () => EraseSlot(slot), 26);
                eraseButtons[i].GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(410f, 60f - i * 115f), new Vector2(170f, 70f));
            }
            continueButton = slotButtons[0];
            MenuButton(soloPage, "Retour", SaveSystem.Slots, () => ShowPage(mainPage));

            // Multijoueur
            multiPage = Page(t, "Multijoueur");
            PageTitle(multiPage, "Multijoueur (jusqu'à 4)");
            hostContinueButton = MenuButton(multiPage, "Héberger ma partie", 0, () => StartGame(true, true));
            hostContinueInfo = SubLabel(hostContinueButton);
            hostNewButton = MenuButton(multiPage, "Héberger une nouvelle partie", 1, () =>
            {
                int free = SaveSystem.FreeSlot(); // jamais par-dessus une partie existante
                if (free < 0) { multiInfo.text = "Les trois emplacements sont pleins : efface d'abord une partie (Solo → Effacer)."; return; }
                SaveSystem.Slot = free;
                StartGame(false, true);
            });
            joinButton = MenuButton(multiPage, "Rejoindre un ami", 2, OpenJoin);
            MenuButton(multiPage, "Retour", 3, () => ShowPage(mainPage));
            multiInfo = UIFactory.Label(multiPage, "", 26);
            multiInfo.color = new Color(1f, 0.85f, 0.6f);
            multiInfo.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1700f, 80f));
        }

        Transform mainPage, soloPage, multiPage;
        readonly Button[] slotButtons = new Button[SaveSystem.Slots], eraseButtons = new Button[SaveSystem.Slots];
        readonly Text[] slotInfos = new Text[SaveSystem.Slots];
        int eraseArmed = -1;
        float eraseUntil;

        void RefreshSlots()
        {
            for (int i = 0; i < SaveSystem.Slots; i++)
            {
                bool full = SaveSystem.HasSaveIn(i);
                slotButtons[i].GetComponentInChildren<Text>().text = full ? $"Partie {i + 1}" : $"Partie {i + 1} : nouvelle partie";
                slotInfos[i].text = full ? SaveSystem.SaveSummary(i) : "Emplacement libre";
                eraseButtons[i].gameObject.SetActive(full);
                eraseButtons[i].GetComponentInChildren<Text>().text = eraseArmed == i ? "Sûr ?" : "Effacer";
            }
        }

        /// <summary>Choisir un emplacement : on continue la partie qui s'y trouve, ou on en commence une nouvelle.</summary>
        void PickSlot(int slot)
        {
            SaveSystem.Slot = slot;
            StartGame(SaveSystem.HasSaveIn(slot), false);
        }

        /// <summary>Effacer demande deux clics (le second dans les 3 secondes).</summary>
        void EraseSlot(int slot)
        {
            AudioManager.Play(Sfx.Click);
            if (eraseArmed != slot || Time.unscaledTime > eraseUntil)
            {
                eraseArmed = slot;
                eraseUntil = Time.unscaledTime + 3f;
                RefreshSlots();
                return;
            }
            eraseArmed = -1;
            SaveSystem.Erase(slot);
            RefreshSlots();
        }
        Button firstMainButton, hostContinueButton, hostNewButton, joinButton;
        Text hostContinueInfo, multiInfo;

        static Transform Page(Transform parent, string name)
        {
            var rt = UIFactory.Rect(name, parent);
            rt.Stretch();
            return rt;
        }

        static void PageTitle(Transform page, string text)
        {
            var l = UIFactory.Label(page, text, 50).AsTitle();
            l.color = new Color(1f, 1f, 1f, 0.85f);
            l.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 60f));
        }

        static Text SubLabel(Button b)
        {
            var l = UIFactory.Label(b.transform, "", 22);
            l.color = new Color(1f, 1f, 1f, 0.7f);
            l.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(560f, 30f));
            return l;
        }

        void ShowPage(Transform page)
        {
            if (page != mainPage) AudioManager.Play(Sfx.Click);
            mainPage.gameObject.SetActive(page == mainPage);
            soloPage.gameObject.SetActive(page == soloPage);
            multiPage.gameObject.SetActive(page == multiPage);

            bool hasSave = SaveSystem.HasSave;
            string summary = hasSave ? $"Partie {SaveSystem.Slot + 1} : {SaveSystem.SaveSummary()}" : "Aucune sauvegarde";
            if (page == soloPage)
            {
                eraseArmed = -1;
                RefreshSlots();
                Select(slotButtons[SaveSystem.Slot]);
            }
            else if (page == multiPage)
            {
                bool net = Village.Network.NetSession.Available;
                hostContinueButton.interactable = net && hasSave;
                hostNewButton.interactable = net;
                joinButton.interactable = net;
                hostContinueInfo.text = summary;
                multiInfo.text = net
                    ? "Héberger : tes amis rejoignent TON village.  Rejoindre : tu vas dans le village d'un ami.\nUne partie solo peut aussi être ouverte plus tard : Échap → « Inviter des amis »."
                    : "Le multijoueur s'installe (paquet réseau de Unity)… Attends la fin dans Unity, puis relance Play.";
                Select(net ? (hasSave ? hostContinueButton : hostNewButton) : null);
            }
            else Select(firstMainButton);
        }

        /// <summary>Lance une partie : continuer ou nouvelle, en solo ou en l'ouvrant tout de suite aux amis.</summary>
        void StartGame(bool continueSave, bool host)
        {
            if (continueSave) Continue();
            else NewGame();
            if (host) Invite();
        }

        // ------------------------------------------------------------------ Coop

        GameObject joinPanel;
        InputField addressField;
        Text inviteInfo;
        const string AddressKey = "village_coop_adresse";

        void BuildJoin(Transform canvas)
        {
            var bg = UIFactory.Panel(canvas, "Rejoindre", new Color(0.08f, 0.06f, 0.16f, 1f));
            bg.rectTransform.Stretch();
            joinPanel = bg.gameObject;
            var t = bg.transform;
            TitleScreen.Build(t);

            var head = UIFactory.Label(t, "Rejoindre un ami", 88).AsTitle();
            head.color = UIFactory.AccentColor;
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1200f, 110f));

            var help = UIFactory.Label(t, "Ton ami ouvre sa partie (Échap → « Inviter des amis »).\nTape le code qu'il voit à l'écran (ex : K7P2QX), où que vous soyez. Sur le même wifi, son adresse marche aussi.", 30);
            help.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(1500f, 110f));

            addressField = UIFactory.MakeInputField(t, "Code (ex : K7P2QX) ou adresse", 40);
            addressField.characterLimit = 64;
            addressField.text = PlayerPrefs.GetString(AddressKey, "");
            addressField.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(760f, 95f));

            joinStatus = UIFactory.Label(t, "", 28);
            joinStatus.color = new Color(1f, 0.85f, 0.6f);
            joinStatus.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1600f, 80f));

            MenuButton(t, "Rejoindre", 1, () => JoinFriend(addressField.text));
            MenuButton(t, "Retour", 2, () => { AudioManager.Play(Sfx.Click); joinPanel.SetActive(false); ShowTitle(multiPage); });
        }

        Text joinStatus;
        bool joining;

        void OpenJoin()
        {
            AudioManager.Play(Sfx.Click);
            title.SetActive(false);
            joinPanel.SetActive(true);
            joinStatus.text = "";
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(addressField.gameObject);
        }

        void JoinFriend(string address)
        {
            var net = Village.Network.NetSession.Instance;
            if (net == null || joining) return;
            AudioManager.Play(Sfx.Click);
            PlayerPrefs.SetString(AddressKey, address ?? "");

            // Un code (ex : K7P2QX) : on passe par Unity Relay, ça marche de n'importe où
            if (Village.Network.NetSession.LooksLikeCode(address))
            {
                if (!Village.Network.NetSession.RelayAvailable)
                {
                    joinStatus.text = "Le jeu en ligne n'est pas encore installé. Utilise l'adresse de ton ami (même wifi).";
                    return;
                }
                string code = Village.Network.NetSession.NormalizeCode(address);
                joining = true;
                joinStatus.text = $"Recherche de la partie {code}…";
                net.JoinOnline(code,
                    beforeStart: () =>
                    {
                        CloseAll();
                        SaveSystem.Instance?.StartAsGuest();
                    },
                    done: error =>
                    {
                        joining = false;
                        if (error == null)
                        {
                            HUD.Instance?.Toast($"Connexion à la partie {code}…", 6f);
                            if (!AppearanceStore.HasSaved && creator != null) creator.Open();
                        }
                        else if (joinPanel.activeSelf) joinStatus.text = error;
                        else HUD.Instance?.ShowDialogue("Coop", error, 6f);
                    });
                return;
            }

            CloseAll();
            SaveSystem.Instance?.StartAsGuest();
            if (!net.Join(address))
            {
                HUD.Instance?.ShowDialogue("Coop", "Impossible de lancer la connexion. Vérifie l'adresse.", 5f);
                return;
            }
            HUD.Instance?.Toast($"Connexion à {address}…", 6f);
            if (!AppearanceStore.HasSaved && creator != null) creator.Open();
        }

        /// <summary>Ouvre la partie en cours aux amis.</summary>
        void Invite()
        {
            var net = Village.Network.NetSession.Instance;
            if (net == null) return;
            AudioManager.Play(Sfx.Click);
            if (!Village.Network.NetSession.Available)
            {
                HUD.Instance?.Toast("Le multijoueur n'est pas encore installé dans Unity (paquet réseau en cours d'installation).", 5f);
                return;
            }
            if (Village.Network.NetSession.IsClientOnly)
            {
                HUD.Instance?.Toast("Tu es déjà dans la partie d'un ami.");
                return;
            }
            if (Village.Network.NetSession.Active)
            {
                InviteOpened(null);
                return;
            }
            if (inviting) return;

            // D'abord en ligne (code Relay, marche de partout) ; si ça échoue, seulement sur le wifi (adresse IP)
            if (Village.Network.NetSession.RelayAvailable)
            {
                inviting = true;
                HUD.Instance?.Toast("Ouverture de la partie en ligne…", 4f);
                net.HostOnline(error =>
                {
                    inviting = false;
                    if (error == null) InviteOpened(null);
                    else HostLan(net, error);
                });
            }
            else HostLan(net, null);
        }

        bool inviting;

        void HostLan(Village.Network.NetSession net, string onlineError)
        {
            if (!net.Host())
            {
                HUD.Instance?.Toast("Impossible d'ouvrir la partie (le port 7777 est peut-être déjà pris).", 5f);
                return;
            }
            InviteOpened(onlineError);
        }

        void InviteOpened(string onlineError)
        {
            Time.timeScale = 1f; // en coop, le monde ne s'arrête plus quand on ouvre le menu
            RefreshInvite();
            string code = Village.Network.NetSession.JoinCode;
            string lan = string.Join("  ou  ", Village.Network.NetSession.LocalAddresses());
            if (!string.IsNullOrEmpty(code))
                HUD.Instance?.ShowDialogue("Coop", $"Partie ouverte en ligne ! Donne ce code à tes amis : {code}", 12f);
            else if (onlineError != null)
                HUD.Instance?.ShowDialogue("Coop", $"En ligne impossible : {onlineError}\nPartie ouverte sur le wifi seulement. Adresse : {lan}", 12f);
            else
                HUD.Instance?.ShowDialogue("Coop", "Partie ouverte (même wifi) ! Donne cette adresse à tes amis : " + lan, 10f);
        }

        void RefreshInvite()
        {
            if (inviteInfo == null) return;
            string code = Village.Network.NetSession.JoinCode;
            if (Village.Network.NetSession.IsHost && !string.IsNullOrEmpty(code))
                inviteInfo.text = $"Partie ouverte en ligne · code : {code}  ·  {Village.Network.NetSession.Instance.PlayerCount} joueur(s)";
            else if (Village.Network.NetSession.IsHost)
                inviteInfo.text = $"Partie ouverte (wifi) · adresse : {string.Join("  ou  ", Village.Network.NetSession.LocalAddresses())}  ·  {Village.Network.NetSession.Instance.PlayerCount} joueur(s)";
            else if (Village.Network.NetSession.IsClientOnly)
                inviteInfo.text = "Tu joues dans le village d'un ami.";
            else
                inviteInfo.text = "";
        }

        void ShowTitle() => ShowTitle(mainPage);

        void ShowTitle(Transform page)
        {
            Time.timeScale = 0f;
            title.SetActive(true);
            pause.SetActive(false);
            options.SetActive(false);
            if (joinPanel != null) joinPanel.SetActive(false);
            VillageGame.SetBlocking(this, true);
            ShowPage(page);
        }

        void Continue()
        {
            AudioManager.Play(Sfx.Click);
            CloseAll();
            if (SaveSystem.Instance == null || !SaveSystem.Instance.Load())
                NewGame();
        }

        void NewGame()
        {
            AudioManager.Play(Sfx.Click);
            CloseAll();
            SaveSystem.Instance?.StartNewGame(); // la cinématique d'arrivée se lance une fois le perso créé (Story.StoryManager)
            if (creator != null) creator.Open();
        }

        void CloseAll()
        {
            title.SetActive(false);
            pause.SetActive(false);
            options.SetActive(false);
            if (joinPanel != null) joinPanel.SetActive(false);
            Time.timeScale = 1f;
            VillageGame.SetBlocking(this, false);
            Select(null);
        }

        // ------------------------------------------------------------------ Pause

        void BuildPause(Transform canvas)
        {
            var dim = UIFactory.Panel(canvas, "Menu pause", new Color(0.04f, 0.02f, 0.07f, 0.62f));
            dim.rectTransform.Stretch();
            pause = dim.gameObject;
            var t = dim.transform;
            UIFactory.Panel(t, "Cadre", UIFactory.PanelColor).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(760f, 930f));

            var head = UIFactory.Label(t, "Pause", 88).AsTitle();
            head.color = UIFactory.AccentColor;
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(800f, 110f));

            const float top = 150f;
            firstPauseButton = MenuButton(t, "Reprendre", 0, Resume, top);
            MenuButton(t, "Inviter des amis (coop)", 1, Invite, top);
            MenuButton(t, "Sauvegarder", 2, () => SaveSystem.Instance?.Save(), top);
            MenuButton(t, "Options", 3, () => OpenOptions(pause), top);
            MenuButton(t, "Sauvegarder et revenir au titre", 4, () =>
            {
                SaveSystem.Instance?.Save(false);
                Village.Network.NetSession.Instance?.Leave();
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
            }, top);
            MenuButton(t, "Sauvegarder et quitter", 5, () =>
            {
                SaveSystem.Instance?.Save(false);
                Village.Network.NetSession.Instance?.Leave();
                Quit();
            }, top);

            inviteInfo = UIFactory.Label(t, "", 28);
            inviteInfo.color = new Color(0.75f, 1f, 0.8f);
            inviteInfo.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1800f, 50f));
        }

        public void OpenPause()
        {
            // En coop, le monde continue de tourner pendant la pause (les amis jouent encore)
            if (!Village.Network.NetSession.Active) Time.timeScale = 0f;
            RefreshInvite();
            pause.SetActive(true);
            VillageGame.SetBlocking(this, true);
            Select(firstPauseButton);
        }

        void Resume()
        {
            AudioManager.Play(Sfx.Click);
            CloseAll();
        }

        // ------------------------------------------------------------------ Options

        void BuildOptions(Transform canvas)
        {
            var dim = UIFactory.Panel(canvas, "Options", new Color(0.04f, 0.02f, 0.07f, 0.8f));
            dim.rectTransform.Stretch();
            options = dim.gameObject;
            var t = dim.transform;
            UIFactory.Panel(t, "Cadre", UIFactory.PanelColor).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(860f, 860f));

            var head = UIFactory.Label(t, "Options", 88).AsTitle();
            head.color = UIFactory.AccentColor;
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(800f, 110f));

            musicText = VolumeRow(t, 0, d => { if (AudioManager.Instance != null) AudioManager.Instance.MusicVolume += d; }, out firstOptionsButton);
            sfxText = VolumeRow(t, 1, d =>
            {
                if (AudioManager.Instance != null) AudioManager.Instance.SfxVolume += d;
                AudioManager.Play(Sfx.Pickup);
            }, out _);

            MenuButton(t, "Plein écran (F11)", 2, () => Screen.fullScreen = !Screen.fullScreen);
            MenuButton(t, "Retour", 3, CloseOptions);
        }

        Text VolumeRow(Transform parent, int index, System.Action<float> change, out Button first)
        {
            float y = -360f - index * 110f;
            var label = UIFactory.Label(parent, "", 36);
            label.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(420f, 90f));

            first = UIFactory.MakeButton(parent, "–", () => { change(-0.1f); RefreshOptions(); }, 44);
            first.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-280f, y), new Vector2(90f, 90f));
            var plus = UIFactory.MakeButton(parent, "+", () => { change(+0.1f); RefreshOptions(); }, 44);
            plus.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280f, y), new Vector2(90f, 90f));
            return label;
        }

        void RefreshOptions()
        {
            var a = AudioManager.Instance;
            musicText.text = $"Musique : {Mathf.RoundToInt((a != null ? a.MusicVolume : 0f) * 100f)} %";
            sfxText.text = $"Sons : {Mathf.RoundToInt((a != null ? a.SfxVolume : 0f) * 100f)} %";
        }

        void OpenOptions(GameObject from)
        {
            AudioManager.Play(Sfx.Click);
            optionsReturnTo = from;
            from.SetActive(false);
            options.SetActive(true);
            RefreshOptions();
            Select(firstOptionsButton);
        }

        void CloseOptions()
        {
            AudioManager.Play(Sfx.Click);
            options.SetActive(false);
            PlayerPrefs.Save();
            if (optionsReturnTo == title) ShowTitle();
            else if (optionsReturnTo != null) { optionsReturnTo.SetActive(true); Select(firstPauseButton); }
        }

        // ------------------------------------------------------------------ Outils

        Button MenuButton(Transform parent, string label, int index, System.Action onClick, float top = 60f)
        {
            var b = UIFactory.MakeButton(parent, label, onClick, 38);
            b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, top - index * 115f), new Vector2(620f, 95f));
            return b;
        }

        static void Select(Button b)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b != null ? b.gameObject : null);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
