using UnityEngine;
using UnityEngine.UI;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Player;

namespace Village.UI
{
    /// <summary>
    /// Interface en jeu :
    /// - en haut à gauche : la fiche du joueur (nom, cœurs) et les boutons des menus ;
    /// - en haut à droite : horloge (soleil ou lune) et pièces ;
    /// - en bas : barre d'objets (cliquer / toucher une case pour la choisir), aide de la touche Action ;
    /// - en haut au milieu : bulle de dialogue et annonces de quête, et les messages ("+3 Bois") juste dessous ;
    /// - sur mobile : les gros boutons ronds (Action, Spécial, Esquive).
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        public PlayerInteractor player;
        [Tooltip("Les contrôles tactiles de la scène (le bouton Action y est ajouté).")]
        public MobileControls mobileControls;

        Inventory inventory;
        Text clock, hint, toast, selectedName, playerName, coins, dialogueName, dialogueText;
        GameObject dialogueRoot;
        CanvasGroup toastGroup, hintGroup;
        RectTransform toastBox, hintBox, nameBox, card, menuRow, sideRow, hintKey;
        /// <summary>La rangée des menus : l'équipe s'accroche dessous.</summary>
        public RectTransform MenuRow => menuRow;
        Image sky;
        float toastUntil, dialogueUntil;
        string shownHint;

        readonly RectTransform[] slots = new RectTransform[Inventory.SlotCount];
        readonly Image[] slotIcon = new Image[Inventory.SlotCount];
        readonly Text[] slotCount = new Text[Inventory.SlotCount];
        readonly GameObject[] slotFrame = new GameObject[Inventory.SlotCount];

        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f), Middle = new Vector2(0.5f, 0.5f);

        void Awake() => Instance = this;

        void Start()
        {
            inventory = player.Inventory;
            Build();
            inventory.Changed += RefreshHotbar;
            RefreshHotbar();

            var visual = player.GetComponent<CharacterVisual>();
            if (visual != null)
            {
                visual.Changed += a => playerName.text = ShownName(a.name);
                playerName.text = ShownName(visual.Current.name);
            }

            health = player.GetComponent<Combat.PlayerHealth>();
            if (health != null)
            {
                BuildHearts();
                health.Changed += RefreshHearts;
                RefreshHearts();
            }
        }

        static string ShownName(string name) => string.IsNullOrWhiteSpace(name) ? "Voyageur" : name;

        Combat.PlayerHealth health;
        Image[] hearts;

        void BuildHearts()
        {
            if (hearts != null) foreach (var h in hearts) if (h != null) Destroy(h.gameObject);
            hearts = new Image[health.maxHearts];
            const int perRow = 8;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i] = UIFactory.Icon(card, "Cœur " + (i + 1), null);
                hearts[i].rectTransform.Place(TopLeft, TopLeft, new Vector2(22f + (i % perRow) * 50f, -62f - (i / perRow) * 46f), new Vector2(46f, 46f));
            }
            // La fiche grandit avec les cœurs ; les boutons suivent dessous
            int rows = Mathf.Max(1, (hearts.Length + perRow - 1) / perRow);
            float h2 = 78f + rows * 46f;
            card.sizeDelta = new Vector2(Mathf.Max(360f, 44f + Mathf.Min(perRow, hearts.Length) * 50f), h2);
            menuRow.anchoredPosition = new Vector2(20f, -30f - h2);
            if (sideRow != null) sideRow.anchoredPosition = new Vector2(32f + card.sizeDelta.x, -34f);
        }

        void RefreshHearts()
        {
            if (hearts == null) return;
            if (hearts.Length != health.maxHearts) BuildHearts(); // un cœur gagné (Kurama, compétence, rôle)
            for (int i = 0; i < hearts.Length; i++)
            {
                int q = Mathf.Clamp(health.Quarters - i * 4, 0, 4);
                var s = PackArt.Has ? PackArt.Instance.Heart(q) : null;
                if (s != null) { hearts[i].sprite = s; hearts[i].color = Color.white; }
                else { hearts[i].sprite = GameArt.White(); hearts[i].color = q == 0 ? new Color(0.2f, 0.1f, 0.15f) : new Color(0.9f, 0.25f, 0.3f, 0.4f + 0.15f * q); }
            }
        }

        /// <summary>Bulle de dialogue en haut de l'écran, entre la fiche du joueur et l'horloge (villageois, quêtes…).</summary>
        public void ShowDialogue(string speaker, string text, float seconds = 5f)
        {
            if (dialogueRoot == null) return;
            dialogueName.text = speaker;
            dialogueName.resizeTextForBestFit = false; // pour mesurer sa vraie largeur
            ((RectTransform)dialogueName.transform.parent).sizeDelta = new Vector2(Mathf.Clamp(dialogueName.preferredWidth + 60f, 160f, DialogueWidth - 40f), 52f);
            dialogueName.resizeTextForBestFit = true;
            dialogueText.text = text;
            // La bulle grandit avec le texte
            dialogueText.rectTransform.sizeDelta = new Vector2(DialogueWidth - 64f, 10f);
            float h = Mathf.Max(34f, dialogueText.preferredHeight);
            dialogueText.rectTransform.sizeDelta = new Vector2(DialogueWidth - 64f, h);
            ((RectTransform)dialogueRoot.transform).sizeDelta = new Vector2(DialogueWidth, h + 66f);
            dialogueRoot.SetActive(true);
            dialogueUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Range la bulle tout de suite (une scène commence).</summary>
        public void HideDialogue()
        {
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= RefreshHotbar;
            if (health != null) health.Changed -= RefreshHearts;
        }

        void Update()
        {
            var cycle = DayNightCycle.Instance;
            if (cycle != null)
            {
                clock.text = cycle.ClockText;
                // Le soleil (ou la lune) avance en arc de cercle dans sa petite fenêtre
                bool day = cycle.Hour >= 6f && cycle.Hour < 20f;
                float k = day ? (cycle.Hour - 6f) / 14f : Mathf.Repeat(cycle.Hour - 20f, 24f) / 10f;
                sky.sprite = UIArt.Icon(day ? "soleil" : "lune");
                sky.rectTransform.anchoredPosition = new Vector2((k - 0.5f) * 22f, -8f + Mathf.Sin(k * Mathf.PI) * 14f);
            }
            coins.text = inventory.Coins.ToString();

            float left = toastUntil - Time.unscaledTime;
            toastGroup.alpha = Mathf.Clamp01(left / 0.4f);

            if (actionText != null && Touch)
            {
                actionText.text = player.ActionLabel;
                float wait = Plus.Weapons.SpecialLeft;
                specialText.text = wait > 0f ? Mathf.CeilToInt(wait).ToString() : "Spécial";
            }

            if (dialogueRoot.activeSelf && Time.unscaledTime > dialogueUntil)
                dialogueRoot.SetActive(false);

            // Les petits messages passent sous la bulle quand elle est là
            float top = dialogueRoot.activeSelf ? DialogueTop + ((RectTransform)dialogueRoot.transform).sizeDelta.y + 10f : 30f;
            toastBox.anchoredPosition = new Vector2(0f, -top);
        }

        /// <summary>La place libre entre la fiche du joueur (à gauche) et l'horloge (à droite).</summary>
        const float DialogueWidth = 664f, DialogueTop = 40f;

        public void Toast(string message, float seconds = 2.5f)
        {
            if (toast == null) return;
            toast.text = message;
            Fit(toastBox, toast, 660f, 34f, 22f);
            toastUntil = Time.unscaledTime + seconds;
        }

        /// <summary>La plaque prend juste la taille de son texte.</summary>
        static void Fit(RectTransform box, Text text, float maxWidth, float padX, float padY, float extraLeft = 0f)
        {
            float wanted = text.preferredWidth + 8f, w = Mathf.Min(maxWidth, wanted);
            text.horizontalOverflow = wanted <= maxWidth ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap; // une seule ligne si ça tient
            text.rectTransform.sizeDelta = new Vector2(w, 10f);
            float h = text.preferredHeight;
            text.rectTransform.sizeDelta = new Vector2(w, h);
            box.sizeDelta = new Vector2(w + padX * 2f + extraLeft, h + padY * 2f);
        }

        /// <summary>On joue avec les boutons tactiles.</summary>
        public bool Touch => mobileControls != null && mobileControls.controlsRoot != null && mobileControls.controlsRoot.activeSelf;
        Text actionText, specialText, hintKeyText;
        GameObject welcomeButton; // n'apparaît que près de quelqu'un à accueillir

        GameObject mountButton; // n'apparaît que quand Kurama peut te porter
        public void ShowMount(bool on) { if (mountButton != null && mountButton.activeSelf != on) mountButton.SetActive(on); }

        public void SetHint(string text, string cap = "E")
        {
            if (hint == null) return;
            bool on = !string.IsNullOrEmpty(text);
            hintGroup.alpha = on ? 1f : 0f;
            string key = (Touch ? "T" : cap) + text;
            if (welcomeButton != null && welcomeButton.activeSelf != (player.Guest != null)) welcomeButton.SetActive(player.Guest != null);
            if (!on || key == shownHint) return;
            shownHint = key;
            hint.text = text;
            hintKeyText.text = cap;
            hintKey.gameObject.SetActive(!Touch);
            float extra = Touch ? 0f : 52f;
            Fit(hintBox, hint, 1180f, 24f, 14f, extra);
            hint.rectTransform.anchoredPosition = new Vector2(extra / 2f, 0f);
        }

        void RefreshHotbar()
        {
            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                var s = inventory.GetSlot(i);
                bool has = !s.IsEmpty, on = i == inventory.Selected;
                slotIcon[i].enabled = has;
                if (has) slotIcon[i].sprite = ItemDatabase.Icon(s.id);
                slotCount[i].text = has && s.count > 1 ? s.count.ToString() : "";
                slotFrame[i].SetActive(on);
                slots[i].anchoredPosition = new Vector2(slots[i].anchoredPosition.x, on ? 8f : 0f); // la case choisie se soulève
            }
            var sel = inventory.SelectedItem;
            selectedName.text = sel == ItemId.None ? "" : ItemDatabase.Name(sel);
            nameBox.gameObject.SetActive(sel != ItemId.None);
            if (sel != ItemId.None) Fit(nameBox, selectedName, 800f, 20f, 8f);
        }

        // ------------------------------------------------------------------ Construction de l'interface

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("Interface en jeu", 10);
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            BuildHotbar(root);

            // Messages, en haut au milieu
            var t = UIFactory.Plate(root, "Message");
            toastBox = t.rectTransform.Place(Top, Top, new Vector2(0f, -30f), new Vector2(400f, 70f));
            toastGroup = t.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toast = UIFactory.Label(t.transform, "", 29);
            toast.rectTransform.Place(Middle, Middle, Vector2.zero, new Vector2(600f, 50f));

            BuildClock(root);
            BuildDialogue(root);
            BuildCard(root);
            BuildTouch();
        }

        void BuildHotbar(Transform root)
        {
            const float size = 96f, gap = 6f;
            float width = Inventory.SlotCount * size + (Inventory.SlotCount - 1) * gap;
            var tray = UIFactory.Panel(root, "Barre d'objets", UIFactory.PanelColor);
            tray.rectTransform.Place(Bottom, Bottom, new Vector2(0f, 10f), new Vector2(width + 56f, size + 52f));
            var bar = UIFactory.Rect("Cases", tray.transform).Place(Middle, Middle, Vector2.zero, new Vector2(width, size));
            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                int index = i;
                var btn = UIFactory.MakeButton(bar, null, () => inventory.Select(index), 24, $"Case {i + 1}");
                btn.GetComponent<Image>().Skin(UIArt.Slot(), Color.white);
                slots[i] = btn.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * (size + gap), 0f), new Vector2(size, size));

                slotIcon[i] = UIFactory.Icon(btn.transform, "Icône", null);
                slotIcon[i].rectTransform.Stretch(16f);

                slotCount[i] = UIFactory.Label(btn.transform, "", 26, TextAnchor.LowerRight, "Nombre");
                slotCount[i].rectTransform.Stretch(10f);

                var key = UIFactory.Label(btn.transform, ((i + 1) % 10).ToString(), 18, TextAnchor.UpperLeft, "Touche");
                key.rectTransform.Stretch(11f);
                key.color = new Color(1f, 0.9f, 0.7f, 0.55f);

                var frame = UIFactory.Panel(btn.transform, "Choisie", Color.white).Skin(UIArt.SlotSelected(), Color.white);
                frame.raycastTarget = false;
                frame.rectTransform.Stretch(-4f);
                slotFrame[i] = frame.gameObject;
            }

            var name = UIFactory.Plate(root, "Objet en main");
            nameBox = name.rectTransform.Place(Bottom, Bottom, new Vector2(0f, 164f), new Vector2(300f, 48f));
            selectedName = UIFactory.Label(name.transform, "", 25);
            selectedName.color = UIFactory.Gold;
            selectedName.rectTransform.Place(Middle, Middle, Vector2.zero, new Vector2(300f, 40f));

            var h = UIFactory.Plate(root, "Aide");
            hintBox = h.rectTransform.Place(Bottom, Bottom, new Vector2(0f, 222f), new Vector2(600f, 66f));
            hintGroup = h.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hint = UIFactory.Label(h.transform, "", 29);
            hint.rectTransform.Place(Middle, Middle, Vector2.zero, new Vector2(600f, 40f));
            var cap = UIFactory.Panel(h.transform, "Touche E", Color.white).Skin(UIArt.Button(), UIFactory.AccentColor);
            cap.raycastTarget = false;
            hintKey = cap.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(46f, 46f));
            hintKeyText = UIFactory.Label(cap.transform, "E", 27);
            hintKeyText.rectTransform.Stretch();
        }

        void BuildClock(Transform root)
        {
            var box = UIFactory.Panel(root, "Horloge", UIFactory.PanelColor);
            box.raycastTarget = false;
            box.rectTransform.Place(TopRight, TopRight, new Vector2(-20f, -20f), new Vector2(600f, 112f)); // jour, heure + saison, météo
            var window = UIFactory.Panel(box.transform, "Ciel", Color.white).Skin(UIArt.Slot(), Color.white);
            window.raycastTarget = false;
            window.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(76f, 64f));
            sky = UIFactory.Icon(window.transform, "Astre", UIArt.Icon("soleil"));
            sky.rectTransform.Place(Middle, Middle, Vector2.zero, new Vector2(40f, 40f));
            clock = UIFactory.Label(box.transform, "", 25);
            clock.rectTransform.anchorMin = Vector2.zero;
            clock.rectTransform.anchorMax = Vector2.one;
            clock.rectTransform.offsetMin = new Vector2(108f, 8f);
            clock.rectTransform.offsetMax = new Vector2(-24f, -8f);

            var purse = UIFactory.Plate(root, "Pièces");
            purse.rectTransform.Place(TopRight, TopRight, new Vector2(-20f, -138f), new Vector2(210f, 60f));
            UIFactory.Icon(purse.transform, "Pièce", UIArt.Icon("piece")).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(42f, 42f));
            coins = UIFactory.Label(purse.transform, "", 30, TextAnchor.MiddleRight);
            coins.color = UIFactory.Gold;
            coins.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(130f, 50f));
        }

        void BuildDialogue(Transform root)
        {
            var dlg = UIFactory.Panel(root, "Dialogue", UIFactory.PanelColor);
            dlg.raycastTarget = false;
            dlg.rectTransform.Place(Top, Top, new Vector2(0f, -DialogueTop), new Vector2(DialogueWidth, 150f));
            dialogueRoot = dlg.gameObject;
            var tag = UIFactory.Panel(dlg.transform, "Ruban", Color.white).Skin(UIArt.Ribbon(), Color.white);
            tag.raycastTarget = false;
            tag.rectTransform.Place(TopLeft, new Vector2(0f, 0.5f), new Vector2(20f, -4f), new Vector2(300f, 52f));
            dialogueName = UIFactory.Label(tag.transform, "", 25, TextAnchor.MiddleCenter, "Nom");
            dialogueName.horizontalOverflow = HorizontalWrapMode.Wrap;
            dialogueName.resizeTextForBestFit = true; // un long titre de quête rapetisse au lieu de dépasser
            dialogueName.resizeTextMinSize = 15;
            dialogueName.resizeTextMaxSize = 25;
            dialogueName.rectTransform.Stretch(4f);
            dialogueText = UIFactory.Label(dlg.transform, "", 25, TextAnchor.UpperLeft, "Texte");
            dialogueText.rectTransform.Place(TopLeft, TopLeft, new Vector2(32f, -36f), new Vector2(DialogueWidth - 64f, 90f));
            dialogueRoot.SetActive(false);
        }

        void BuildCard(Transform root)
        {
            var c = UIFactory.Panel(root, "Fiche du joueur", UIFactory.PanelColor);
            c.raycastTarget = false;
            card = c.rectTransform.Place(TopLeft, TopLeft, new Vector2(20f, -20f), new Vector2(360f, 124f));
            playerName = UIFactory.Label(c.transform, "", 31, TextAnchor.MiddleLeft, "Nom du joueur");
            playerName.color = UIFactory.AccentColor;
            playerName.rectTransform.Place(TopLeft, TopLeft, new Vector2(30f, -18f), new Vector2(400f, 44f));

            // Les menus : une icône, son nom, et sa touche. (Sur téléphone il n'y a pas de clavier : ces boutons sont indispensables.)
            // Sous la fiche : Perso, Journal, Carte. À droite de la fiche : Menu, Sac, Construction (qui contient aussi Fabriquer).
            menuRow = UIFactory.Rect("Menus", root).Place(TopLeft, TopLeft, new Vector2(20f, -154f), new Vector2(300f, 96f));
            MenuIcon(menuRow, 0, "perso", "Perso", "P", () => CharacterCreatorUI.Instance?.Open());
            MenuIcon(menuRow, 1, "journal", "Journal", "J", () => Plus.JournalUI.Instance?.Toggle());
            MenuIcon(menuRow, 2, "carte", "Carte", "M", () => Plus.MapUI.Instance?.Toggle());
            sideRow = UIFactory.Rect("Menus à droite", root).Place(TopLeft, TopLeft, new Vector2(392f, -34f), new Vector2(300f, 96f));
            MenuIcon(sideRow, 0, "menu", "Menu", "Échap", () => { if (!VillageGame.UIBlocking) GameMenus.Instance?.OpenPause(); });
            MenuIcon(sideRow, 1, "sac", "Inventaire", "I", () => Plus.BagUI.Instance?.Toggle());
            MenuIcon(sideRow, 2, "construire", "Construction", "B", () => { if (!VillageGame.UIBlocking) BuildMode.Instance?.Toggle(); });
        }

        void MenuIcon(RectTransform row, int index, string icon, string label, string key, System.Action click)
        {
            var b = UIFactory.MakeButton(row, null, click, 20, $"Bouton {label}");
            b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(index * 102f, 0f), new Vector2(96f, 96f));
            UIFactory.Icon(b.transform, "Icône", UIArt.Icon(icon)).rectTransform.Place(Top, Top, new Vector2(0f, -9f), new Vector2(52f, 52f));
            UIFactory.Label(b.transform, label, label.Length > 9 ? 14 : 17).rectTransform.Place(Bottom, Bottom, new Vector2(0f, 10f), new Vector2(96f, 24f));
            var k = UIFactory.Label(b.transform, key, key.Length > 1 ? 13 : 17, TextAnchor.UpperRight);
            k.color = UIFactory.Gold;
            k.rectTransform.Stretch(9f);
        }

        /// <summary>Les boutons ronds pour jouer au doigt, à côté du joystick.</summary>
        void BuildTouch()
        {
            if (mobileControls == null || mobileControls.controlsRoot == null) return;
            actionText = TouchButton("Action", () => player.Use(), 38, new Color(0.97f, 0.55f, 0.66f, 0.88f), new Vector2(-220f, 290f), 220f);
            specialText = TouchButton("Spécial", () => Plus.Weapons.Special(player), 28, new Color(0.5f, 0.7f, 0.98f, 0.88f), new Vector2(-420f, 255f), 150f);
            welcomeButton = TouchButton("Accueillir", () => player.Welcome(), 23, new Color(1f, 0.82f, 0.4f, 0.92f), new Vector2(-400f, 565f), 140f).transform.parent.gameObject;
            welcomeButton.SetActive(false);
            mountButton = TouchButton("Monter", Spirits.Mount.Toggle, 25, new Color(1f, 0.62f, 0.3f, 0.9f), new Vector2(-565f, 520f), 130f).transform.parent.gameObject;
            mountButton.SetActive(false);
            TouchButton("Esquive", () => Plus.Weapons.Dash(player), 28, new Color(0.6f, 0.85f, 0.58f, 0.88f), new Vector2(-220f, 490f), 150f);
        }

        /// <summary>Le bouton Action de l'écran tactile est maintenu (pour creuser dans la mine).</summary>
        public bool ActionHeld => Touch && actionText != null && (actionFeel != null || actionText.transform.parent.TryGetComponent(out actionFeel)) && actionFeel.Down;
        ButtonFeel actionFeel;

        Text TouchButton(string label, System.Action click, int font, Color color, Vector2 pos, float size)
        {
            var b = UIFactory.MakeButton(mobileControls.controlsRoot.transform, label, click, font);
            var img = b.GetComponent<Image>();
            img.sprite = UIArt.Round();
            img.type = Image.Type.Simple;
            img.color = color;
            b.GetComponent<RectTransform>().Place(new Vector2(1f, 0f), Middle, pos, new Vector2(size, size));
            return b.GetComponentInChildren<Text>();
        }
    }
}
