using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.UI;

namespace Village.Character
{
    /// <summary>
    /// Écran de création du perso : prénom, modèle (16 designs prêts à l'emploi), puis formes et couleurs une par une.
    /// Un grand aperçu montre le perso qui marche et tourne sur lui-même.
    /// S'ouvre au début d'une nouvelle partie, puis avec la touche P ou le bouton "Perso".
    /// </summary>
    public class CharacterCreatorUI : MonoBehaviour
    {
        public static CharacterCreatorUI Instance { get; private set; }

        public CharacterVisual character;

        /// <summary>Appelé quand le joueur valide son perso.</summary>
        public event Action<CharacterAppearance> Confirmed;

        GameObject root;
        InputField nameField;
        Image preview;
        Text presetPitch;
        Button firstButton;
        CharacterAppearance working;
        int presetIndex;

        class Row
        {
            public Func<string> text;
            public Func<Color?> swatch;
            public Action<int> change;
            public Text valueText;
            public Image valueImage;
        }
        readonly List<Row> rows = new List<Row>();

        public bool IsOpen => root != null && root.activeSelf;

        // Pour créer un coéquipier de la bande (voir Plus/Band) : un aperçu à part, et ce qu'on fait du résultat
        CharacterVisual mate;
        Action<CharacterAppearance> made;
        Text title;
        CharacterVisual Shown => made != null ? mate : character;

        void Awake() => Instance = this;

        void Start()
        {
            Build();
            root.SetActive(false);
            if (character != null) character.Apply(AppearanceStore.Load());
        }

        void Update()
        {
            if (!IsOpen)
            {
                var kb0 = Keyboard.current;
                if (kb0 != null && !VillageGame.UIBlocking && kb0.pKey.wasPressedThisFrame) Open();
                return;
            }

            // Aperçu : le perso marche en tournant sur lui-même
            if (Shown != null)
            {
                int dir = Mathf.FloorToInt(Time.unscaledTime / 0.9f) % 8;
                var order = new[] { CharacterArt.Dir.Down, CharacterArt.Dir.DownRight, CharacterArt.Dir.Right, CharacterArt.Dir.UpRight,
                                    CharacterArt.Dir.Up, CharacterArt.Dir.UpLeft, CharacterArt.Dir.Left, CharacterArt.Dir.DownLeft };
                preview.sprite = Shown.GetFrame(order[dir], Mathf.FloorToInt(Time.unscaledTime * 6f));
            }

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && (AppearanceStore.HasSaved || made != null) && !nameField.isFocused)
            {
                VillageGame.ConsumeEscape();
                Close();
            }
        }

        public void Open()
        {
            made = null;
            if (title != null) title.text = "Crée ton personnage";
            working = character != null ? character.Current : CharacterAppearance.Default;
            nameField.text = working.name;
            Refresh();
            root.SetActive(true);
            VillageGame.SetBlocking(this, true);
            if (EventSystem.current != null && firstButton != null)
                EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }

        /// <summary>Le même écran, pour créer quelqu'un d'autre (un coéquipier) : le perso du joueur ne change pas.</summary>
        public void OpenFor(CharacterAppearance start, string heading, Action<CharacterAppearance> done)
        {
            if (mate == null)
            {
                var go = new GameObject("Aperçu du coéquipier");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.enabled = false; // on ne le voit que dans l'aperçu de l'écran
                mate = go.AddComponent<CharacterVisual>();
                mate.target = sr;
                mate.external = true;
                mate.externalMoving = true;
            }
            made = done;
            working = start;
            nameField.text = start.name;
            if (title != null) title.text = heading;
            Refresh();
            root.SetActive(true);
            VillageGame.SetBlocking(this, true);
            if (EventSystem.current != null && firstButton != null)
                EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }

        void Close()
        {
            if (made != null) { made = null; root.SetActive(false); VillageGame.SetBlocking(this, false); return; }
            if (character != null) character.Apply(AppearanceStore.Load()); // on annule l'aperçu
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Confirm()
        {
            if (made != null)
            {
                // Un coéquipier : on ne touche pas au perso du joueur
                working.name = nameField.text.Trim();
                var done = made;
                made = null;
                root.SetActive(false);
                VillageGame.SetBlocking(this, false);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                done(working);
                return;
            }
            working.name = string.IsNullOrWhiteSpace(nameField.text) ? "Voyageur" : nameField.text.Trim();
            AppearanceStore.Save(working);
            if (character != null) character.Apply(working);
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            HUD.Instance?.Toast($"Bienvenue au village, {working.name} !");
            Confirmed?.Invoke(working);
        }

        void ApplyPreset(int delta)
        {
            int n = CharacterArt.Presets.Length;
            presetIndex = ((presetIndex + delta) % n + n) % n;
            var look = CharacterArt.Presets[presetIndex].look;
            look.name = working.name;
            working = look;
        }

        void Randomize()
        {
            var r = CharacterAppearance.Random();
            r.name = working.name;
            working = r;
            Refresh();
        }

        static int Wrap(int v, int n) => ((v % n) + n) % n;

        void Refresh()
        {
            foreach (var r in rows)
            {
                if (r.valueText != null) r.valueText.text = r.text();
                var c = r.swatch?.Invoke();
                if (r.valueImage != null) r.valueImage.color = c ?? new Color(1f, 1f, 1f, 0.08f);
            }
            presetPitch.text = working.style != CharacterAppearance.StyleCustom
                ? "Vrais graphismes Ninja Adventure. Choisis « Sur mesure » pour modifier formes et couleurs."
                : CharacterArt.Presets[presetIndex].pitch;
            if (Shown != null) Shown.Apply(working);
        }

        // ------------------------------------------------------------------ Construction de l'écran

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("Écran création du perso", 50);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;

            var dim = UIFactory.Panel(canvas.transform, "Fond", new Color(0.04f, 0.02f, 0.07f, 0.55f));
            dim.rectTransform.Stretch();

            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 1000f));
            var p = panel.transform;

            title = UIFactory.Label(p, "Crée ton personnage", 54).AsTitle();
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(1000f, 70f));

            // Aperçu à gauche
            var previewBg = UIFactory.Panel(p, "Aperçu", Color.white).Skin(UIArt.Slot(), Color.white);
            UIFactory.Panel(previewBg.transform, "Herbe", new Color(0.46f, 0.66f, 0.36f, 1f)).rectTransform.Stretch(14f);
            var ground = UIFactory.Icon(previewBg.transform, "Ombre", Decor.VillageArt.Shadow(3));
            ground.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(260f, 70f));
            ground.preserveAspect = false;
            previewBg.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -120f), new Vector2(420f, 420f));
            preview = UIFactory.Icon(previewBg.transform, "Perso", null);
            preview.rectTransform.Stretch(20f);

            presetPitch = UIFactory.Label(p, "", 26);
            presetPitch.fontStyle = FontStyle.Italic;
            presetPitch.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -555f), new Vector2(420f, 60f));

            UIFactory.Label(p, "Prénom", 30, TextAnchor.MiddleLeft)
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -640f), new Vector2(420f, 44f));
            nameField = UIFactory.MakeInputField(p, "Ton prénom…");
            nameField.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(50f, -690f), new Vector2(420f, 64f));

            // Options à droite
            AddRow(p, 0, "Style", () => CharacterAppearance.Styles[working.style], null,
                d => working.style = Wrap(working.style + d, CharacterAppearance.Styles.Length));
            AddRow(p, 1, "Modèle", () => CharacterArt.Presets[presetIndex].name, null, d => ApplyPreset(d));
            AddRow(p, 2, "Coiffure", () => CharacterArt.HairStyles[working.hairStyle], null,
                d => working.hairStyle = Wrap(working.hairStyle + d, CharacterArt.HairStyles.Length));
            AddRow(p, 3, "Couvre-chef", () => CharacterArt.Headwears[working.headwear], null,
                d => working.headwear = Wrap(working.headwear + d, CharacterArt.Headwears.Length));
            AddRow(p, 4, "Tenue", () => CharacterArt.Outfits[working.outfitType], null,
                d => working.outfitType = Wrap(working.outfitType + d, CharacterArt.Outfits.Length));
            AddRow(p, 5, "Accessoire", () => CharacterArt.Accessories[working.accessory], null,
                d => working.accessory = Wrap(working.accessory + d, CharacterArt.Accessories.Length));
            for (int c = 0; c < 4; c++)
            {
                int cat = c;
                AddRow(p, 6 + c, CharacterPalettes.Categories[c],
                    () => $"{CharacterPalettes.Get(working, cat) + 1}/{CharacterPalettes.ForCategory(cat).Length}",
                    () => (Color)CharacterPalettes.ForCategory(cat)[CharacterPalettes.Get(working, cat)],
                    d => working = CharacterPalettes.With(working, cat, CharacterPalettes.Get(working, cat) + d));
            }

            var random = UIFactory.MakeButton(p, "Aléatoire", Randomize, 32);
            random.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(50f, 46f), new Vector2(420f, 80f));

            var ok = UIFactory.MakeButton(p, "C'est parti !", Confirm, 34);
            ok.GetComponent<Image>().color = new Color(0.42f, 0.72f, 0.42f, 1f);
            ok.GetComponent<RectTransform>().Place(new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-50f, 46f), new Vector2(360f, 80f));
        }

        void AddRow(Transform parent, int index, string label, Func<string> text, Func<Color?> swatch, Action<int> change)
        {
            float y = -110f - index * 76f;
            float x0 = 530f;

            UIFactory.Label(parent, label, 30, TextAnchor.MiddleLeft)
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0, y), new Vector2(230f, 74f));

            var row = new Row { text = text, swatch = swatch, change = change };

            var left = UIFactory.MakeButton(parent, "<", () => { row.change(-1); Refresh(); }, 38);
            left.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0 + 240f, y), new Vector2(74f, 74f));
            if (index == 0) firstButton = left;

            row.valueImage = UIFactory.Card(parent, "Valeur", Color.white);
            row.valueImage.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0 + 326f, y), new Vector2(480f, 74f));
            row.valueText = UIFactory.Label(row.valueImage.transform, "", 28);
            row.valueText.rectTransform.Stretch(4f);

            var right = UIFactory.MakeButton(parent, ">", () => { row.change(+1); Refresh(); }, 38);
            right.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0 + 818f, y), new Vector2(74f, 74f));

            rows.Add(row);
        }
    }
}
