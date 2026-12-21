using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Building;
using Village.Realms;
using Village.Life;
using Village.Story;
using Village.UI;
using Village.Villagers;

namespace Village.Plus
{
    /// <summary>Une fenêtre du jeu : un panneau centré, un titre, une croix. Échap (ou sa touche) la ferme.</summary>
    public abstract class PlusWindow : MonoBehaviour
    {
        protected GameObject root;
        protected RectTransform panel;
        protected Text title;
        public bool IsOpen => root != null && root.activeSelf;
        protected const float Margin = 24f;
        int openedFrame;
        static int closedFrame = -1; // la touche qui ferme ne doit pas rouvrir dans la même image

        protected abstract Vector2 Size { get; }
        protected abstract string Letter { get; }
        protected abstract void Build();
        protected abstract void Refresh();

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (!VillageGame.UIBlocking && P.Started && Time.frameCount != closedFrame) Open();
        }

        public virtual void Open()
        {
            if (root == null)
            {
                var canvas = UIFactory.CreateCanvas(GetType().Name, 45);
                canvas.transform.SetParent(transform, false);
                root = canvas.gameObject;
                UIFactory.Veil(canvas);
                var bg = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
                panel = bg.rectTransform;
                panel.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Size);
                panel = UIFactory.Rect("Dedans", panel).Stretch(Margin); // le contenu reste à l'intérieur du cadre
                title = UIFactory.Label(panel, "", 42).AsTitle();
                title.color = UIFactory.AccentColor;
                title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(Size.x - 200f, 58f));
                Build();
                var close = UIFactory.MakeButton(panel, "X", Close, 32);
                close.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(64f, 64f));
            }
            openedFrame = Time.frameCount;
            root.SetActive(true);
            // Sur un écran très allongé, la fenêtre rapetisse un peu pour rester entière
            float scale = Mathf.Sqrt(Screen.width / 1920f * (Screen.height / 1080f));
            panel.parent.localScale = Vector3.one * Mathf.Min(1f, Screen.width / scale / (Size.x + 20f), Screen.height / scale / (Size.y + 20f));
            VillageGame.SetBlocking(this, true);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            closedFrame = Time.frameCount;
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
        }

        protected virtual void OnDestroy() => VillageGame.SetBlocking(this, false);

        protected virtual void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); Close(); }
            else if (Letter != null && P.Pressed(Letter)) Close();
        }

        protected static void Clear(Transform t) { foreach (Transform c in t) Destroy(c.gameObject); }
    }

    // ====================================================================== Le journal

    /// <summary>
    /// Le journal (J) : quêtes, arbre de compétences, recettes, yokai rencontrés, collection, calendrier, coop.
    /// Chaque page est faite de fiches (une image, un titre, un texte, parfois une barre) ; les longues pages défilent.
    /// </summary>
    public partial class JournalUI : PlusWindow
    {
        public static JournalUI Instance { get; private set; }
        void Awake() => Instance = this;

        protected override Vector2 Size => new Vector2(1608f, 968f);
        protected override string Letter => "j";

        static readonly string[] Tabs = { "Quêtes", "Compétences", "Recettes", "Yokai", "Collection", "Calendrier", "Coop", "Équipement", "Autres mondes", "Métiers", "Renommée", "Guide" };
        const float W = 1260f, HPage = 810f;
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Paper = new Color(0.2f, 0.17f, 0.27f), Shade = new Color(0.14f, 0.12f, 0.2f);

        int tab;
        Skill picked = Skill.Force;
        RectTransform content;
        CanvasGroup fade;
        readonly List<Image> tabImages = new List<Image>();

        static Sprite TabIcon(int i)
        {
            switch (i)
            {
                case 0: return MapArt.Icon("quete");
                case 1: return JournalArt.SkillIcon(Skill.Esprit);
                case 2: return ItemDatabase.Icon(ItemId.Planche);
                case 3: return Combat.NightArt.Frames(Combat.YokaiKind.Lanterne)[0];
                case 4: return ItemArt.Relic(8);
                case 5: return UIArt.Icon("soleil");
                case 7: return ArsenalArt.ArmorIcon(1, 0);
                case 8: return CreatureDatabase.Portrait("Boulotte");
                case 9: return ItemDatabase.Icon(ItemId.LingotOr);
                case 10: return MemoryArt.Stone();
                case 11: return MapArt.Icon("direction");
                default: return UIArt.Icon("perso");
            }
        }

        protected override void Build()
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                var b = UIFactory.MakeButton(panel, null, () => { tab = index; fade.alpha = 0f; Refresh(); }, 26, Tabs[i]);
                b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(20f, -90f - i * 60f), new Vector2(240f, 56f)); // douze onglets : serrés, pour laisser la place aux boutons du bas
                UIFactory.Icon(b.transform, "Icône", TabIcon(i)).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 2f), new Vector2(40f, 40f));
                var t = UIFactory.Label(b.transform, Tabs[i], 25, TextAnchor.MiddleLeft);
                t.rectTransform.Stretch(6f);
                t.rectTransform.offsetMin = new Vector2(70f, 8f);
                tabImages.Add(b.GetComponent<Image>());
            }
            // En bas : la photo (F), la bande (L), et le carnet des animaux sauvages
            var photo = UIFactory.MakeButton(panel, "Photo", () => { Close(); PhotoMode.Toggle(); }, 19);
            photo.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 20f), new Vector2(76f, 72f));
            var band = UIFactory.MakeButton(panel, "Bande", () => { Close(); Band.Open(); }, 19);
            band.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(102f, 20f), new Vector2(76f, 72f));
            var book = UIFactory.MakeButton(panel, "Carnet", () => { Close(); Decor.Wildlife.OpenCarnet(); }, 19);
            book.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(184f, 20f), new Vector2(76f, 72f));
            content = UIFactory.Rect("Contenu", panel);
            content.Place(TopLeft, TopLeft, new Vector2(280f, -90f), new Vector2(W, HPage));
            fade = content.gameObject.AddComponent<CanvasGroup>();
        }

        protected override void Refresh()
        {
            Clear(content);
            title.text = "Journal — " + Tabs[tab];
            for (int i = 0; i < tabImages.Count; i++) tabImages[i].color = i == tab ? UIFactory.AccentColor * 0.8f : UIFactory.ButtonColor;
            switch (tab)
            {
                case 0: Quests(); break;
                case 1: SkillsTab(); break;
                case 2: Recipes(); break;
                case 3: Bestiary(); break;
                case 4: CollectionTab(); break;
                case 5: Calendar(); break;
                case 7: Equipment(); break;
                case 8: OtherWorlds(); break;
                case 9: JobsTab(); break;
                case 10: FameTab(); break;
                case 11: GuideTab(); break;
                default: Coop(); break;
            }
        }

        protected override void Update()
        {
            if (IsOpen && fade != null && fade.alpha < 1f) fade.alpha = Mathf.MoveTowards(fade.alpha, 1f, Time.unscaledDeltaTime * 6f);
            base.Update();
        }

        // ------------------------------------------------------------------ Les morceaux d'une page

        static Text Write(Transform parent, string text, int size, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.UpperLeft, bool fit = true)
        {
            var t = UIFactory.Label(parent, text, size, anchor);
            t.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            if (fit)
            {
                // Un long texte rapetisse au lieu de déborder de sa fiche
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 13;
                t.resizeTextMaxSize = size;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
            return t;
        }

        /// <summary>Une page plus haute que la fenêtre : elle défile (molette, ou en glissant).</summary>
        RectTransform Scroll(float height)
        {
            var view = UIFactory.Panel(content, "Page", new Color(0f, 0f, 0f, 0.01f));
            view.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(W, HPage));
            view.gameObject.AddComponent<RectMask2D>();
            var page = UIFactory.Rect("Dedans", view.transform);
            page.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(W - 28f, Mathf.Max(height, HPage)));
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.viewport = view.rectTransform;
            sr.content = page;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 45f;
            if (height <= HPage) return page;

            var rail = UIFactory.Card(view.transform, "Barre", Shade);
            rail.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(18f, HPage));
            var handle = UIFactory.Card(rail.transform, "Poignée", UIFactory.Gold * 0.9f);
            handle.rectTransform.sizeDelta = Vector2.zero;
            var bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            sr.verticalScrollbar = bar;
            return page;
        }

        /// <summary>Le titre d'une partie : un ruban et un filet doré.</summary>
        static void Section(Transform page, string text, float y)
        {
            var line = UIFactory.Panel(page, "Filet", new Color(0.85f, 0.66f, 0.3f, 0.5f));
            line.rectTransform.Place(TopLeft, TopLeft, new Vector2(0f, -y - 22f), new Vector2(W - 32f, 3f));
            var ribbon = UIFactory.Panel(page, "Ruban", Color.white).Skin(UIArt.Ribbon(), Color.white);
            var t = UIFactory.Label(ribbon.transform, text, 24);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.Stretch(4f);
            ribbon.rectTransform.Place(TopLeft, TopLeft, new Vector2(10f, -y), new Vector2(t.preferredWidth + 56f, 46f));
        }

        static void Bar(Transform parent, float x, float y, float w, float h, float k, Color color)
        {
            var back = UIFactory.Card(parent, "Jauge", new Color(0.08f, 0.06f, 0.12f));
            back.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            if (k <= 0.01f) return;
            var fill = UIFactory.Card(back.transform, "Rempli", color);
            fill.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(Mathf.Max(h - 6f, (w - 6f) * Mathf.Clamp01(k)), h - 6f));
        }

        /// <summary>Une fiche : un liseré de couleur, une image dans sa case, un titre et un texte.</summary>
        static Image Sheet(Transform page, float x, float y, float w, float h, Color tint, Sprite icon, string head, string text, int size = 21, float iconSize = 84f, bool known = true)
        {
            var card = UIFactory.Card(page, head, Color.Lerp(Paper, tint, known ? 0.1f : 0f));
            card.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            var edge = UIFactory.Card(card.transform, "Liseré", known ? tint : new Color(0.32f, 0.29f, 0.4f));
            edge.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(10f, h));
            var slot = UIFactory.Panel(card.transform, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
            slot.rectTransform.Place(TopLeft, TopLeft, new Vector2(20f, -(h - iconSize) / 2f), new Vector2(iconSize, iconSize));
            if (icon != null)
            {
                var img = UIFactory.Icon(slot.transform, "Image", icon);
                img.rectTransform.Stretch(9f);
                if (!known) img.color = new Color(0.05f, 0.04f, 0.08f, 0.9f); // une ombre : pas encore rencontré
            }
            float left = iconSize + 34f;
            string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(tint, Color.white, 0.45f));
            Write(card.transform, $"<b><color=#{(known ? hex : "8a8298")}>{head}</color></b>", size + 3, left, 8f, w - left - 12f, 32f, TextAnchor.MiddleLeft);
            Write(card.transform, text, size, left, 42f, w - left - 12f, h - 50f);
            return card;
        }

        static string Head(string s) => $"<color=#f08ca8>{s}</color>\n";

        Text Body(string text, int size = 25, float x = 0f, float w = 1250f, float y = 0f) => Write(content, text, size, x, y, w, 800f, TextAnchor.UpperLeft, false);

        // ------------------------------------------------------------------ Les quêtes

        void Quests()
        {
            var cards = new List<(Sprite icon, Color tint, string head, string text)>();
            Color pink = new Color(0.95f, 0.5f, 0.62f), blue = new Color(0.5f, 0.82f, 1f), gold = new Color(1f, 0.8f, 0.4f), green = new Color(0.55f, 0.85f, 0.5f), violet = new Color(0.72f, 0.55f, 1f);
            if (Surprises.Text != null) cards.Add((MapArt.Icon("rumeur"), gold, "La surprise du jour", Surprises.Text));
            if (RimuruStory.Task != null) cards.Add((RimuruNpc.Picture, blue, "L'histoire de Rimuru", RimuruStory.Task));
            else if (P.S.rimuruChapter >= 5) cards.Add((RimuruNpc.Picture, blue, "L'histoire de Rimuru", "✔ L'Ombre du Givre est vaincue."));
            for (int i = 0; i < Friends.Names.Length; i++)
                if (Friends.Save(i).met) cards.Add((Friends.Portrait(i), Friends.Tint(i), $"L'histoire de {Friends.Names[i]}", (Friends.Task(i) ?? "✔ Une amitié pour toujours.") + $"\nAmitié : {Friends.Hearts(i)}/10   ·   chapitre {Mathf.Min(3, Friends.Save(i).step + 1)}/3"));
            var swords = new StringBuilder();
            for (int i = 0; i < SwordChests.Total; i++) swords.Append(SwordChests.Opened(i) ? "<color=#8fe08f>✔ " : "• ").Append(ItemDatabase.Name(Combat.Blades.All[i].item)).Append(SwordChests.Opened(i) ? "</color>\n" : $" : {SwordChests.Place(i)}\n");
            cards.Add((JournalArt.SwordChest(0, false), pink, $"Les coffres scellés des grands yokai ({Vault.Count}/{Vault.Total})", swords.ToString().TrimEnd()));
            if (P.S.rumorHeard && VillageLife.RumorText != null) cards.Add((MapArt.Icon("rumeur"), violet, "Une rumeur", VillageLife.RumorText));
            if (Wishes.Summary != null) cards.Add((LifeArt.Bubble(true), pink, "Les souhaits des voisins", Wishes.Summary));
            if (Treasure.Clue != null) cards.Add((ItemArt.Relic(19), gold, "La carte au trésor", Treasure.Clue));
            cards.Add((ItemDatabase.Icon(ItemId.Papier), green, "Le tableau des demandes", VillageLife.BoardText));
            var forest = new StringBuilder("Entrée à l'ouest de la carte.\n");
            for (int i = 0; i < 3; i++) forest.Append((P.S.dungeonsDone & (1 << i)) != 0 ? "<color=#8fe08f>✔ " : "• ").Append(Zones.DungeonNames[i]).Append((P.S.dungeonsDone & (1 << i)) != 0 ? "</color>\n" : "\n");
            cards.Add((ItemArt.Relic(18), green, "La forêt profonde", forest.ToString().TrimEnd()));
            var deep = new StringBuilder("Une entrée par biome : énigme, gardiens, puis le grand yokai et son trophée.\n");
            for (int i = 0; i < 8; i++)
                deep.Append(Zones.BiomeDone(i) ? "<color=#8fe08f>✔ " : "• ").Append(Zones.BiomeDungeonNames[i]).Append(Zones.BiomeDone(i) ? "</color>" : "").Append(i % 2 == 0 ? "   " : "\n");
            cards.Add((ItemDatabase.Icon(ItemId.TropheePince), new Color(1f, 0.6f, 0.45f), $"Les donjons des biomes ({Zones.BiomeDoneCount}/8)", deep.ToString().TrimEnd()));

            const float story = 300f, h = 176f, gh = 74f;
            float half = (W - 28f - 14f) / 2f;
            var goals = Goals.Now;
            float top = goals.Count > 0 ? 66f + goals.Count * (gh + 8f) : 0f; // la place des buts du moment
            var page = Scroll(story + top + 66f + (cards.Count + 1) / 2 * (h + 12f));
            var (done, total) = StoryManager.QuestCount;
            var main = Sheet(page, 0f, 0f, W - 32f, story, gold, MapArt.Icon("quete"), "L'histoire du village", StoryManager.QuestText, 24, 120f);
            Bar(main.transform, 154f, story - 34f, W - 220f, 22f, total > 0 ? done / (float)total : 0f, gold);
            main.transform.GetChild(3).GetComponent<RectTransform>().sizeDelta = new Vector2(W - 200f, story - 84f); // place pour la jauge
            if (goals.Count > 0)
            {
                Section(page, "En ce moment (sous l'histoire, en haut à droite de l'écran)", story + 10f);
                for (int i = 0; i < goals.Count; i++)
                {
                    var row = UIFactory.Card(page, "But", Color.Lerp(Paper, blue, 0.1f));
                    row.rectTransform.Place(TopLeft, TopLeft, new Vector2(0f, -(story + 66f + i * (gh + 8f))), new Vector2(W - 32f, gh));
                    var edge = UIFactory.Card(row.transform, "Liseré", i == 0 ? gold : blue);
                    edge.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(10f, gh));
                    if (goals[i].icon != null) UIFactory.Icon(row.transform, "Image", goals[i].icon).rectTransform.Place(TopLeft, TopLeft, new Vector2(22f, -(gh - 54f) / 2f), new Vector2(54f, 54f));
                    Write(row.transform, goals[i].text + (goals[i].where.HasValue ? "  <color=#9fd8ff>(flèche bleue)</color>" : ""), 21, 92f, 6f, W - 140f, gh - 12f, TextAnchor.MiddleLeft);
                }
            }
            Section(page, "Autour du village", story + top + 10f);
            for (int i = 0; i < cards.Count; i++)
                Sheet(page, i % 2 * (half + 12f), story + top + 66f + i / 2 * (h + 12f), half, h, cards[i].tint, cards[i].icon, cards[i].head, cards[i].text);
        }

        // ------------------------------------------------------------------ L'arbre de compétences

        static readonly Color[] BranchColors = { new Color(0.89f, 0.38f, 0.48f), new Color(0.95f, 0.56f, 0.7f), new Color(0.49f, 0.76f, 0.95f), new Color(0.56f, 0.8f, 0.37f) };

        bool techPage; // l'arbre des techniques au lieu de celui des talents

        void SkillsTab()
        {
            if (Techniques.Is(picked) != techPage) picked = techPage ? Skill.Tourbillon : Skill.Force;
            var shown = techPage ? Techniques.Tree : Skills.Tree;
            const float k = 5f; // un pixel de l'arbre = 5 à l'écran
            int bloom = 0;
            for (int b = 0; b < 4; b++) for (int t = 0; t < 3; t++) if (Skills.Rank(shown[b, t]) > 0) bloom |= 1 << (b * 3 + t);
            var tree = UIFactory.Icon(content, "Arbre", JournalArt.Tree(bloom));
            tree.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(JournalArt.TreeW * k, JournalArt.TreeH * k));

            int branch = 0;
            for (int b = 0; b < 4; b++)
            {
                var top = JournalArt.Node(b, 2);
                var ribbon = UIFactory.Panel(tree.transform, "Branche", Color.white).Skin(UIArt.Ribbon(), Color.Lerp(BranchColors[b], Color.white, 0.35f));
                ribbon.rectTransform.Place(TopLeft, new Vector2(0.5f, 1f), new Vector2(top.x * k, -10f), new Vector2(150f, 42f));
                UIFactory.Label(ribbon.transform, (techPage ? Techniques.Branches : Skills.Branches)[b], 22).rectTransform.Stretch(4f);
                for (int t = 0; t < 3; t++)
                {
                    var s = shown[b, t];
                    if (s == picked) branch = b;
                    Node(tree.transform, s, BranchColors[b], new Vector2(JournalArt.Node(b, t).x * k, -(JournalArt.TreeH - JournalArt.Node(b, t).y) * k));
                }
            }

            // En bas de l'arbre : talents (toujours actifs) ou techniques (à déclencher)
            for (int i = 0; i < 2; i++)
            {
                bool tech = i == 1;
                var b = UIFactory.MakeButton(tree.transform, tech ? "Techniques (X, V, T)" : "Talents", () => { techPage = tech; Refresh(); }, 24);
                b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(tech ? 150f : -150f, 14f), new Vector2(290f, 62f));
                if (tech == techPage) b.GetComponent<Image>().color = new Color(0.86f, 0.6f, 0.3f);
            }

            // À droite : le niveau, puis la compétence choisie
            float x = JournalArt.TreeW * k + 16f, w = W - x;
            var level = UIFactory.Card(content, "Niveau", Paper);
            level.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, 0f), new Vector2(w, 216f));
            Write(level.transform, $"<b><color=#ffd98a>Niveau {Skills.Level}</color></b>", 38, 18f, 14f, w - 36f, 48f, TextAnchor.MiddleCenter);
            Bar(level.transform, 24f, 72f, w - 48f, 28f, Skills.LevelProgress, new Color(1f, 0.78f, 0.35f));
            Write(level.transform, $"expérience : {Skills.XpText}", 20, 18f, 104f, w - 36f, 28f, TextAnchor.MiddleCenter);
            Write(level.transform, Skills.Points > 0 ? $"<b><color=#a8e89a>{Skills.Points} point(s) à dépenser !</color></b>" : "Combats, récolte et finis des quêtes\npour gagner un point.", 23, 14f, 140f, w - 28f, 64f, TextAnchor.MiddleCenter);

            var info = Skills.All[(int)picked];
            int rank = Skills.Rank(picked);
            bool open = Skills.Unlocked(picked), full = rank >= info.max;
            var card = UIFactory.Card(content, "Compétence", Color.Lerp(Paper, BranchColors[branch], 0.16f));
            card.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, -230f), new Vector2(w, 580f));
            var medal = UIFactory.Panel(card.transform, "Médaillon", BranchColors[branch]);
            medal.sprite = UIArt.Round();
            medal.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(136f, 136f));
            UIFactory.Icon(medal.transform, "Icône", JournalArt.SkillIcon(picked)).rectTransform.Stretch(30f);
            Write(card.transform, $"<b>{info.name}</b>", 32, 14f, 170f, w - 28f, 44f, TextAnchor.MiddleCenter);
            Write(card.transform, Stars(rank, info.max), 34, 14f, 214f, w - 28f, 44f, TextAnchor.MiddleCenter);
            Write(card.transform, char.ToUpper(info.effect[0]) + info.effect.Substring(1) + "." + (techPage ? $"\n<color=#b8b0c8>Recharge : {Mathf.RoundToInt(Techniques.Cooldown(picked))} s</color>" : ""), techPage ? 22 : 25, 24f, 262f, w - 48f, 136f, TextAnchor.UpperCenter);
            if (techPage && rank > 0)
                for (int i = 0; i < Techniques.Slots; i++)
                {
                    int slot = i;
                    var key = UIFactory.MakeButton(card.transform, Techniques.Keys[i], () => { Techniques.Equip(picked, slot); Refresh(); }, 28);
                    key.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 96f, -402f), new Vector2(86f, 60f));
                    if (Techniques.SlotOf(picked) == i) key.GetComponent<Image>().color = new Color(0.86f, 0.6f, 0.3f);
                }
            string state = full ? "<color=#ffd98a>Au maximum !</color>" : !open ? $"<color=#ffb09a>Il faut d'abord : {Skills.All[(int)Skills.Before(picked).Value].name}</color>" : Skills.Points > 0 ? "Coûte 1 point." : "Il te faut un point.";
            if (!techPage || rank == 0) Write(card.transform, state, 22, 16f, 404f, w - 32f, 60f, TextAnchor.MiddleCenter);
            var learn = UIFactory.MakeButton(card.transform, full ? "Apprise ✔" : rank > 0 ? "Améliorer" : "Apprendre", () => { Skills.Buy(picked); Refresh(); }, 30);
            learn.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(w - 60f, 80f));
            learn.interactable = !full && open && Skills.Points > 0;
            if (learn.interactable) learn.GetComponent<Image>().color = new Color(0.4f, 0.68f, 0.4f);
        }

        static string Stars(int rank, int max) => $"<color=#ffd870>{new string('★', rank)}</color><color=#8a8298>{new string('☆', max - rank)}</color>";

        /// <summary>Un bourgeon de l'arbre : éteint (fermé), clair (on peut l'apprendre), coloré (appris), doré (au maximum).</summary>
        void Node(Transform tree, Skill s, Color color, Vector2 at)
        {
            var info = Skills.All[(int)s];
            int rank = Skills.Rank(s);
            bool open = Skills.Unlocked(s), full = rank >= info.max;
            if (s == picked)
            {
                var halo = UIFactory.Panel(tree, "Choisie", new Color(1f, 1f, 1f, 0.95f));
                halo.sprite = UIArt.Round();
                halo.raycastTarget = false;
                halo.rectTransform.Place(TopLeft, new Vector2(0.5f, 0.5f), at, new Vector2(104f, 104f));
            }
            var b = UIFactory.MakeButton(tree, null, () => { picked = s; Refresh(); }, 20, info.name);
            var img = b.GetComponent<Image>();
            img.sprite = UIArt.Round();
            img.type = Image.Type.Simple;
            img.color = full ? new Color(1f, 0.8f, 0.36f) : rank > 0 ? color : open ? new Color(0.72f, 0.68f, 0.8f) : new Color(0.3f, 0.27f, 0.38f);
            b.GetComponent<RectTransform>().Place(TopLeft, new Vector2(0.5f, 0.5f), at, new Vector2(88f, 88f));
            var icon = UIFactory.Icon(b.transform, "Icône", JournalArt.SkillIcon(s));
            icon.rectTransform.Stretch(20f);
            if (!open) icon.color = new Color(0.5f, 0.48f, 0.56f, 0.8f);
            var plate = UIFactory.Card(tree, "Nom", new Color(0.08f, 0.06f, 0.13f, 0.78f));
            plate.raycastTarget = false;
            plate.rectTransform.Place(TopLeft, new Vector2(0.5f, 1f), at + new Vector2(0f, -46f), new Vector2(172f, 52f));
            Write(plate.transform, $"{info.name}\n{Stars(rank, info.max)}", 18, 4f, 2f, 164f, 48f, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ Les recettes

        void Recipes()
        {
            var inv = P.Inv;
            const float h = 112f;
            float half = (W - 28f - 14f) / 2f;
            var bench = Workbench.Recipes;
            var menu = Interiors.CookingPot.Menu;
            int Rows(int n) => (n + 1) / 2;
            var page = Scroll(4 * 62f + (Rows(bench.Length) + Rows(5) + Rows(menu.Length) + 2) * (h + 10f) + 60f);
            float y = 0f;
            int col = 0;
            void Start(string name) { if (col > 0) { col = 0; y += h + 10f; } Section(page, name, y); y += 58f; }
            void Add(Color tint, Sprite icon, string head, string text, bool known = true)
            {
                Sheet(page, col * (half + 12f), y, half, h, tint, icon, head, text, 20, 80f, known);
                if (++col == 2) { col = 0; y += h + 10f; }
            }
            string Price(Cost[] cost) => $"<color={(inv != null && string.IsNullOrEmpty(inv.MissingText(cost)) ? "#a8e89a" : "#ffc0a0")}>{StoryWorld.CostText(cost)}</color>";

            Color wood = new Color(0.9f, 0.66f, 0.4f), red = new Color(0.95f, 0.5f, 0.45f), green = new Color(0.55f, 0.82f, 0.5f), steel = new Color(0.66f, 0.74f, 0.9f);
            Start("À l'établi");
            foreach (var (item, n, cost) in bench)
            {
                string effect = Gadgets.Effect(item);
                Add(wood, ItemDatabase.Icon(item), ItemDatabase.Name(item) + (n > 1 ? " x" + n : ""), Price(cost) + (effect != null ? $"\n{char.ToUpper(effect[0])}{effect.Substring(1)}." : ""));
            }
            Start("Les cinq épées (dans les coffres scellés des grands yokai)");
            foreach (var b in Combat.Blades.All)
                Add(b.color, Combat.NightArt.BladeIcon(b.index), ItemDatabase.Name(b.item) + (Combat.Blades.Owned(b) ? "  ✔" : ""),
                    (Combat.Blades.Known(b) ? Price(b.cost) : $"Gardée par {SwordChests.Place(b.index)}.") + $"\n{char.ToUpper(b.effect[0])}{b.effect.Substring(1)}.");
            Start("À la marmite");
            foreach (var (item, cost) in menu) Add(red, ItemDatabase.Icon(item), ItemDatabase.Name(item), $"{Price(cost)}\nÀ manger : {Gadgets.Effect(item)}.");
            Start("La forge et la défense");
            Add(steel, ItemDatabase.Icon(ItemId.Lingot), "Chez Genzo", "Lingot de fer : 2 minerai, 1 bois. Il forge aussi la hache, la pioche, le grand arrosoir, et les outils d'esprit.");
            Add(steel, PlusArt.Building(BuildingId.TourGarde), "Défendre le village", "Construire → Village : tour de garde, piège ofuda, clochette, brasero. Les yokai fuient la lumière.");
            Add(green, ItemDatabase.Icon(ItemId.Arc), "Se battre", "R : coup spécial. Maj : esquiver (au dernier moment, le coup suivant compte double). Le 3e coup est le plus fort.");
        }

        // ------------------------------------------------------------------ Les yokai

        static Sprite First(Sprite[] frames) => frames != null && frames.Length > 0 && frames[0] != null ? frames[0] : ItemDatabase.Icon(ItemId.AmeYokai);

        void Bestiary()
        {
            var k = P.S.kills;
            const float h = 158f;
            float half = (W - 28f - 14f) / 2f;
            var page = Scroll(2 * 60f + 6 * (h + 12f));
            void Entry(int slot, float y, Color tint, Sprite icon, bool known, string name, string count, string text) =>
                Sheet(page, slot % 2 * (half + 12f), y + slot / 2 * (h + 12f), half, h, tint, icon, known ? $"{name}   <size=18>{count}</size>" : "???", known ? text : "<color=#8a8298>Pas encore rencontré…</color>", 21, 126f, known);
            string N(int i) => $"apaisés : {k[i]}";

            Section(page, "Les créatures de la nuit", 0f);
            Entry(0, 58f, new Color(1f, 0.62f, 0.3f), Combat.NightArt.Frames(Combat.YokaiKind.Lanterne)[0], k[8] > 0, "Chōchin", N(8), "Une lanterne qui s'approche, puis explose tout autour d'elle. Recule, et frappe après.");
            Entry(1, 58f, new Color(0.9f, 0.4f, 0.5f), Combat.NightArt.Frames(Combat.YokaiKind.Parapluie)[0], k[5] > 0, "Kasabō", N(5), "Un parapluie sauteur. Il retombe dans le cercle rouge : n'y reste pas !");
            Entry(2, 58f, new Color(0.45f, 0.8f, 0.5f), Combat.NightArt.Frames(Combat.YokaiKind.Kappa)[0], k[6] > 0, "Kappa", N(6), "Il crache trois boules d'eau. Renvoie-les d'un coup de sabre. À partir du 2e jour.");
            Entry(3, 58f, new Color(0.45f, 0.55f, 0.95f), Combat.NightArt.Frames(Combat.YokaiKind.Tengu)[0], k[7] > 0, "Tengu", N(7), "Il vole, puis pique tout droit. Décale-toi sur le côté. À partir du 3e jour.");
            Entry(4, 58f, new Color(0.66f, 0.68f, 0.8f), Combat.NightArt.Frames(Combat.YokaiKind.Oni)[0], k[9] > 0, "Oni de pierre", N(9), "Lent, mais terrible. Seul un gros coup l'interrompt. À partir du 5e jour, et jamais deux à la fois.");
            Entry(5, 58f, new Color(1f, 0.35f, 0.35f), UIArt.Icon("lune"), k[3] > 0, "Les nuits rouges", N(3), "La dernière nuit de chaque saison, ils attaquent tous ensemble.");

            float y2 = 58f + 3 * (h + 12f);
            Section(page, "Dans les grottes et les donjons", y2);
            y2 += 58f;
            bool pack = PackArt.Has;
            Entry(0, y2, new Color(0.8f, 0.6f, 0.45f), First(pack ? PackArt.Instance.BoarFrames() : null), k[0] > 0, "Sanglier-esprit", N(0), "Rapide mais fragile. Il charge tout droit, puis reprend son souffle : frappe à ce moment-là.");
            Entry(1, y2, new Color(0.5f, 0.8f, 0.6f), First(pack ? PackArt.Instance.CharacterSheet(PackArt.Sheet.SamouraiVert) : null), k[1] > 0, "Samouraï possédé", N(1), "Résistant, et il frappe fort, parfois d'un bond. Seul ton troisième coup l'interrompt.");
            Entry(2, y2, new Color(0.75f, 0.5f, 1f), ItemDatabase.Icon(ItemId.AmeYokai), k[4] > 0, "Onibi", N(4), "Une flamme qui garde ses distances et crache du feu. Renvoie ses flammes d'un coup de sabre !");
            Entry(3, y2, new Color(0.6f, 0.55f, 0.75f), ItemArt.Relic(16), k[2] > 0, "Gardiens des profondeurs", N(2), "Ils veillent sur la grotte, la forêt profonde et les donjons. Le soleil ne les chasse pas.");
            Entry(4, y2, new Color(0.7f, 0.4f, 0.95f), ItemArt.Relic(18), (P.S.dungeonsDone & 4) != 0, "Le maître de la tour", "vaincu", "Une armure géante entourée de flammes violettes. Personne ne sait qui la portait.");
            Entry(5, y2, new Color(0.55f, 0.85f, 1f), ItemDatabase.Icon(ItemId.Cristal), P.S.rimuruChapter >= 5, "L'Ombre du Givre", "vaincue avec Rimuru", "Celle qui a amené la tempête. Elle dormait au sommet de la montagne.");
        }

        // ------------------------------------------------------------------ La collection

        void CollectionTab()
        {
            int found = 0;
            for (int i = 0; i < Collection.Count; i++) if (Collection.Known(i)) found++;
            Write(content, $"<color=#ffd98a><b>Découvertes : {found}/{Collection.Count}</b>   ·   exposées au musée : {P.S.museum.Count}</color>\n<size=20>{Collection.NextReward}</size>", 25, 4f, 0f, 760f, 64f);
            Bar(content, 790f, 16f, W - 800f, 30f, found / (float)Collection.Count, new Color(1f, 0.78f, 0.35f));
            const int cols = 4;
            const float h = 142f;
            float w = (W - (cols - 1) * 10f) / cols;
            for (int i = 0; i < Collection.Count; i++)
            {
                bool known = Collection.Known(i), shown = P.S.museum.Contains(i);
                Color tint = i < Collection.FishCount ? new Color(0.5f, 0.78f, 1f) : new Color(1f, 0.78f, 0.42f);
                Sheet(content, i % cols * (w + 10f), 76f + i / cols * (h + 6f), w, h, tint, ItemArt.Relic(i), known ? Collection.Name(i) : "???",
                    known ? Collection.Note(i) + (shown ? "\n<color=#8fe08f>✔ au musée</color>" : "\n<color=#ffd870>à exposer</color>") : $"<color=#8a8298>{(i < Collection.FishCount ? "un poisson" : "un objet ancien")}</color>", 18, 78f, known);
            }
        }

        // ------------------------------------------------------------------ Le calendrier

        void Calendar()
        {
            Color[] seasons = { new Color(0.95f, 0.6f, 0.75f), new Color(0.5f, 0.8f, 0.45f), new Color(0.95f, 0.6f, 0.3f), new Color(0.6f, 0.82f, 1f) };
            for (int d = 0; d < Birthdays.YearLength; d++)
            {
                int col = d % LifeManager.SeasonLength, row = d / LifeManager.SeasonLength;
                if (col == 0)
                {
                    var side = UIFactory.Card(content, "Saison", Color.Lerp(Paper, seasons[row], 0.45f));
                    side.rectTransform.Place(TopLeft, TopLeft, new Vector2(0f, -row * 178f), new Vector2(138f, 168f));
                    UIFactory.Label(side.transform, LifeManager.SeasonName((Season)row), 24).rectTransform.Stretch(4f);
                }
                bool today = d == Birthdays.YearDay;
                var box = UIFactory.Card(content, "Jour", today ? new Color(0.62f, 0.34f, 0.44f) : Color.Lerp(Paper, seasons[row], 0.08f));
                box.rectTransform.Place(TopLeft, TopLeft, new Vector2(146f + col * 158f, -row * 178f), new Vector2(150f, 168f));
                var top = UIFactory.Card(box.transform, "Bandeau", Color.Lerp(Shade, seasons[row], today ? 0.8f : 0.4f));
                top.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(150f, 36f));
                Write(top.transform, $"<b>{col + 1}</b>{(today ? "  aujourd'hui" : "")}", 21, 10f, 2f, 136f, 32f, TextAnchor.MiddleLeft);
                var sb = new StringBuilder();
                if (col == LifeManager.FestivalDayOfSeason - 1) sb.Append("<color=#ffd870>").Append(new[] { "Hanami", "Tanabata", "Tsukimi", "Nouvel an" }[row]).Append("</color>\n");
                if (col == LifeManager.SeasonLength - 1) sb.Append("<color=#ff7a7a>Nuit rouge</color>\n");
                if (LifeManager.State.rimuruArrived && Birthdays.Of(RimuruNpc.Name) == d) sb.Append("<color=#8fd8ff>Rimuru</color>\n");
                for (int i = 0; i < Friends.Names.Length; i++) if (Friends.Save(i).met && Birthdays.Of(Friends.Names[i]) == d) sb.Append("<color=#c8f0e8>").Append(Friends.Names[i]).Append("</color>\n");
                if (VillageManager.Instance != null)
                    foreach (var v in VillageManager.Instance.Residents)
                        if (v != null && Birthdays.Of(v.villagerName) == d) sb.Append("<color=#f7b0c8>").Append(v.villagerName).Append("</color>\n");
                Write(box.transform, sb.ToString(), 20, 10f, 42f, 134f, 120f);
            }
            Body("En rose : les anniversaires. Ce jour-là, ton cadeau compte triple !", 22, 0f, 1250f, 722f);
        }

        // ------------------------------------------------------------------ L'équipement : armures portées et armes trouvées

        void Equipment()
        {
            const float h = 104f, gap = 8f;
            float third = (W - 28f - 2 * gap) / 3f;
            const float block = 5 * (h + gap) + 124f; // une rangée de trois familles d'armure, et leurs bonus
            int rows = (Arsenal.SetNames.Length + 2) / 3;
            var page = Scroll(150f + 58f + rows * block + 58f + 8 * (h + gap) + 58f + 13 * (h + gap) + 158f);
            Color gold = new Color(1f, 0.8f, 0.4f);

            // Ce qu'on porte en ce moment
            for (int i = 0; i < 5; i++)
            {
                var a = Arsenal.On(i);
                int slot = i;
                var b = UIFactory.MakeButton(page, null, () => { if (Arsenal.On(slot) != null) { Arsenal.Toggle(Arsenal.On(slot)); Refresh(); } }, 20, Arsenal.Slots[i]);
                b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(i * 124f, 0f), new Vector2(116f, 136f));
                b.GetComponent<Image>().color = a != null ? Color.Lerp(Paper, Arsenal.SetColors[a.set], 0.4f) : Paper;
                if (a != null) UIFactory.Icon(b.transform, "Pièce", ArsenalArt.ArmorIcon(a.set, a.slot)).rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(80f, 80f));
                Write(b.transform, a != null ? Arsenal.Slots[i] : $"<color=#8a8298>{Arsenal.Slots[i]}\n(rien)</color>", 18, 4f, a != null ? 94f : 36f, 108f, a != null ? 32f : 60f, TextAnchor.MiddleCenter);
            }
            var total = UIFactory.Card(page, "Total", Paper);
            total.rectTransform.Place(TopLeft, TopLeft, new Vector2(628f, 0f), new Vector2(W - 660f, 136f));
            string sum = $"<b><color=#ffd98a>Défense {Arsenal.Defense}</color></b>   ·   +{Arsenal.Hearts} cœur(s)   ·   +{Arsenal.Damage} dégât(s)\nVitesse {(Arsenal.Speed >= 0f ? "+" : "−")}{Mathf.RoundToInt(Mathf.Abs(Arsenal.Speed) * 100f)} %   ·   coup spécial {Mathf.RoundToInt(Arsenal.Haste * 100f)} % plus rapide";
            for (int set = 0; set < Arsenal.SetNames.Length; set++)
            {
                int n = Arsenal.Pieces(set);
                if (n < 2) continue;
                sum += $"\n<color=#{ColorUtility.ToHtmlStringRGB(Arsenal.SetColors[set])}>{Arsenal.SetNames[set]} {n}/5</color> : {(n >= 3 ? "✔ " : "(à 3) ")}{Arsenal.Bonus3[set]}";
                if (n >= 3) sum += (n >= 5 ? " ; ✔ " : " ; (à 5) ") + Arsenal.Bonus5[set];
            }
            Write(total.transform, sum, 21, 18f, 8f, W - 696f, 120f, TextAnchor.MiddleLeft);

            float y = 150f;
            Section(page, "Les armures (clique pour mettre ou enlever)", y);
            y += 58f;
            foreach (var armor in Arsenal.Armors)
            {
                var a = armor;
                bool has = Arsenal.Has(a), on = Arsenal.Worn(a);
                var card = Sheet(page, a.set % 3 * (third + gap), y + a.set / 3 * block + a.slot * (h + gap), third, h, on ? gold : Arsenal.SetColors[a.set], ArsenalArt.ArmorIcon(a.set, a.slot), a.name + (on ? "  ✔" : ""),
                    has ? Arsenal.StatsOf(a) : $"<color=#a098b0>{Arsenal.StatsOf(a)}\n{StoryWorld.CostText(a.cost)}</color>", 18, 72f, has);
                if (!has) continue;
                var click = card.gameObject.AddComponent<Button>();
                click.targetGraphic = card;
                click.onClick.AddListener(() => { Arsenal.Toggle(a); Refresh(); });
            }
            for (int set = 0; set < Arsenal.SetNames.Length; set++)
                Write(page, $"<b><color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(Arsenal.SetColors[set], Color.white, 0.3f))}>{Arsenal.SetNames[set]}, armure {Arsenal.SetKinds[set]}</color></b>\n3 pièces : {Arsenal.Bonus3[set]}.\n5 pièces : {Arsenal.Bonus5[set]}.", 18, set % 3 * (third + gap) + 8f, y + set / 3 * block + 5 * (h + gap), third - 16f, 110f);
            y += rows * block;

            int owned = 0;
            foreach (var g in Arsenal.Weapons) if (Arsenal.Owned(g)) owned++;
            Section(page, $"Les quinze armes ({owned}/15)", y);
            y += 58f;
            float half = (W - 28f - 14f) / 2f;
            void WeaponSheet(Gear g, int i)
            {
                bool has = Arsenal.Owned(g);
                string how = has ? "<color=#8fe08f>Dans ton sac ou ton coffre</color>" : $"<color=#ffc0a0>{(g.cost != null ? StoryWorld.CostText(g.cost) : char.ToUpper(g.from[0]) + g.from.Substring(1))}</color>";
                Sheet(page, i % 2 * (half + 12f), y + i / 2 * (h + gap), half, h, PixelCanvas.Hex(Arsenal.RarityHex[g.rarity]), ArsenalArt.WeaponIcon(g.index), $"{ItemDatabase.Name(g.item)}{Upgrades.Suffix(g.item)}  <size=17>{g.type}, {Arsenal.RarityNames[g.rarity]}</size>{(has ? "  ✔" : "")}",
                    $"{char.ToUpper(g.effect[0])}{g.effect.Substring(1)}. R : {g.special}.\n{how}", 18, 78f);
            }
            for (int i = 0; i < Arsenal.Weapons.Length; i++) WeaponSheet(Arsenal.Weapons[i], i);
            y += 8 * (h + gap);
            Section(page, "Du bois à la lave, et l'arme de la tour", y);
            y += 58f;
            for (int i = 0; i < Tiers.Weapons.Length; i++) WeaponSheet(Tiers.Weapons[i], i);
            WeaponSheet(Arsenal.Unique[0], Tiers.Weapons.Length);
            y += 13 * (h + gap);
            Sheet(page, 0f, y, W - 32f, 88f, gold, ArsenalArt.PickIcon(Mathf.Max(0, Tiers.Pick - 1)), Tiers.PickName(Tiers.Pick), "Ta pioche pour la mine. Elle sert toute seule, et se fabrique avec le reste : établi, Genzo, ou Dosan dans la mine.", 18, 70f, Tiers.Pick > 0);
        }

        // ------------------------------------------------------------------ Les autres mondes : quêtes des personnages, lieux, grands ennemis

        void OtherWorlds()
        {
            var active = new List<(SideQuest quest, Giver giver)>(SideQuests.Active());
            const float h = 128f, gap = 10f;
            float half = (W - 28f - 14f) / 2f;
            int rows = Mathf.Max(1, (active.Count + 1) / 2);
            var page = Scroll(58f + rows * (h + gap) + 58f + 5 * (h + gap) + 58f + 5 * (h + gap) + 120f);
            Color violet = new Color(0.72f, 0.55f, 1f), gold = new Color(1f, 0.8f, 0.4f), blue = new Color(0.5f, 0.82f, 1f);

            float y = 0f;
            Section(page, $"Les quêtes des gens croisés ({SideQuests.DoneCount}/{SideQuests.All.Length} finies)", y);
            y += 58f;
            if (active.Count == 0)
                Sheet(page, 0f, y, W - 32f, h, violet, MapArt.Icon("quete"), "Aucune quête en cours", RealmManager.CanTravel ? "Parle aux voyageurs du village (un par jour, entre 7 h et 21 h ; touche H pour l'accueillir) et aux habitants des autres mondes : ceux qui ont un « ! » ont besoin de toi."
                    : "Yoru le passeur t'attend, juste à l'est de la place (à partir du deuxième jour).", 22);
            for (int i = 0; i < active.Count; i++)
            {
                var (q, g) = active[i];
                int n = SideQuests.Progress(q), max = SideQuests.Target(q);
                string home = g.world == "montagne" ? "montagne" : g.world == "ville" ? "Néo-Kaze" : g.world == "mer" ? "mer d'en bas" : g.world == "mine" ? "mine" : g.world == "volcan" ? "volcan" : "village";
                var card = Sheet(page, i % 2 * (half + 12f), y + i / 2 * (h + gap), half, h, n >= max ? gold : violet, SideQuests.Portrait(g), $"{q.title}  <size=17>({g.name}, {home})</size>",
                    n >= max ? $"<color=#a8e89a>C'est fait ! Retourne voir {g.name}.</color>" : $"{SideQuests.Goal(q)} ({n}/{max})\n<size=16><color=#b8b0c8>Récompense : {SideQuests.RewardText(q)}</color></size>", 20);
                Bar(card.transform, 118f, h - 22f, half - 140f, 14f, n / (float)max, gold);
            }
            y += rows * (h + gap);

            Section(page, "Les mondes (Yoru, le Transporteur, ou la touche G)", y);
            y += 58f;
            void World(int slot, int bit, Color tint, Sprite icon, string name, string text)
            {
                bool seen = (P.S.worldsSeen & (1 << bit)) != 0;
                Sheet(page, slot % 2 * (half + 12f), y + slot / 2 * (h + gap), half, h, tint, icon, seen ? name : "???", seen ? text : "<color=#8a8298>Pas encore visité.</color>", 19, 90f, seen);
            }
            World(0, 2, blue, RealmArt.SnowPine(0), "La montagne", "Refuge d'Iwao, forge de Yuna, source chaude. Glace éternelle près du lac, fer céleste dans les bois.");
            World(1, 3, new Color(1f, 0.5f, 0.85f), RealmArt.Sign(4), "Néo-Kaze", "Armes chez Kaito-9, nouilles chez Mei, échanges chez Nova. Circuits et cellules dans les chantiers de l'est.");
            World(2, 1, new Color(0.5f, 0.85f, 0.5f), CreatureDatabase.Portrait("Champidou"), "Le monde sauvage", "La forêt sans chemin. C'est là que vivent le plus d'espèces à capturer.");
            string dungeons = "";
            for (int i = 0; i < 3; i++) dungeons += (P.S.dungeonBest[i] > 0 ? $"<color=#8fe08f>✔ {RealmManager.DungeonNames[i]} ({RealmManager.Levels[P.S.dungeonBest[i] - 1].ToLower()})</color>" : $"• {RealmManager.DungeonNames[i]}") + "\n";
            World(3, 4, violet, RealmArt.Stone(2, true), "Les donjons", dungeons.TrimEnd());
            World(4, 5, new Color(0.3f, 0.85f, 0.88f), SeaArt.Coral(0), "Shinkai, la mer d'en bas", "Nami soigne ton équipe dans sa maison-coquillage. Perles dans les huîtres, corail rouge dans le sable, une épave à l'est.");
            World(5, 6, new Color(1f, 0.75f, 0.4f), ArsenalArt.PickIcon(2), $"La mine (étage {Mathf.Min(P.S.mineDepth, RealmManager.MineFloors - 1) + 1}/{RealmManager.MineFloors})", "Charbon, fer, or, et diamants tout en bas. Une meilleure pioche ouvre l'étage suivant. Les filons reviennent chaque matin.");
            World(6, 7, new Color(1f, 0.5f, 0.25f), VolcanoArt.Node(true), "Kazan, le volcan", "Pierres de feu partout, et la forge ancienne à l'est : elle seule fond l'acier de lave. Évite la lave, et les endroits qui fument.");
            World(7, 8, new Color(0.7f, 0.8f, 1f), TowerArt.Column(1), $"La tour sans fin (record : {P.S.towerBest}/{RealmManager.TowerFloors})", "Un gardien tous les dix étages, un coffre tous les cinq. Tout en haut, une lame qu'on ne trouve nulle part ailleurs.");
            World(8, 9, gold, TowerArt.Banner(2), $"L'arène (rang {Mathf.Min(P.S.arenaRank, RealmManager.Trainers.Length)}/{RealmManager.Trainers.Length})", "Dix dresseurs, de Pico le débutant à Hinata la championne. Change de créature avec Tab selon la nature d'en face.");
            y += 5 * (h + gap);

            Section(page, "Les grands yokai", y);
            y += 58f;
            string[] where = { "La crypte des racines", "Le palais de glace", "Le sanctuaire des ombres", "Au sommet de la montagne", "Au chantier nord de Néo-Kaze", "Dans la faille, à la fin de l'histoire", "Dans la fosse, au nord de la mer d'en bas", "Au dernier étage de la mine", "Dans le cratère du volcan" };
            string[] tips = { "Ses toiles collent aux pieds. Sors-en avant qu'elle bondisse.", "Son givre ralentit. Glisse-toi entre les bras de sa spirale.", "Le sol éclate en ligne droite : fais un pas de côté.", "Son souffle balaie de gauche à droite. Passe derrière lui.", "Son rayon suit le couloir rouge. Décale-toi, puis frappe.", "Cinq têtes, toutes les attaques. Garde Renaissance pour lui.", "Ses anneaux et sa pluie laissent toujours un trou. Reste en mouvement.", "Il charge tout droit, de tout son long. Attends qu'il passe, puis frappe.", "Elle fonce deux fois de suite. Garde le milieu du cratère : la lave est juste derrière." };
            for (int i = 0; i < CreatureDatabase.Bosses.Length; i++)
            {
                bool down = (P.S.bossesDown & (1 << i)) != 0;
                Sheet(page, i % 2 * (half + 12f), y + i / 2 * (h + gap), half, h, CreatureDatabase.Bosses[i].color, CreatureDatabase.Portrait(CreatureDatabase.Bosses[i].id), down ? CreatureDatabase.Bosses[i].name + "  ✔" : where[i], (down ? tips[i] : "<color=#8a8298>Quelque chose de grand t'attend ici…</color>\n" + tips[i]) + (Vault.Won(i) ? "\n<color=#8fe08f>✔ Coffre scellé ouvert</color>" : $"\n<color=#ffd98a>Coffre scellé : {Vault.How(i)}</color>"), 18, 104f, down);
            }
            var book = UIFactory.MakeButton(page, $"Ouvrir le carnet des créatures (C)\n{CreatureCollection.CapturedSpecies}/{CreatureDatabase.All.Length} espèces capturées", () => { Close(); CreatureCollection.Instance?.Open(); }, 24);
            book.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(0f, -y - 5 * (h + gap)), new Vector2(W - 32f, 76f));
        }

        // ------------------------------------------------------------------ Le guide

        void GuideTab()
        {
            var pages = Guide.Pages;
            const float h = 200f, gap = 12f;
            float half = (W - 28f - 14f) / 2f;
            var page = Scroll(70f + (pages.Length + 1) / 2 * (h + gap));
            Write(page, $"<color=#ffd98a><b>Fiches découvertes : {Guide.KnownCount}/{pages.Length}</b></color>   <size=19>Une nouvelle fiche s'ouvre quand tu découvres quelque chose.</size>", 24, 4f, 6f, W - 40f, 50f, TextAnchor.MiddleLeft);
            for (int i = 0; i < pages.Length; i++)
            {
                bool known = Guide.Known(i) || i < 3; // les trois premières, toujours
                Sprite icon = null;
                try { icon = pages[i].icon(); } catch { }
                Sheet(page, i % 2 * (half + 12f), 70f + i / 2 * (h + gap), half, h, pages[i].tint, icon, known ? pages[i].title : "???",
                    known ? pages[i].text : "<color=#8a8298>Pas encore découvert… continue l'histoire et explore !</color>", 19, 84f, known);
            }
        }

        // ------------------------------------------------------------------ La coop

        void Coop()
        {
            bool on = Network.NetSession.Active;
            Body(on ? "Choisis ton rôle dans l'équipe :" : "Les rôles, les cadeaux et le défi d'équipe marchent quand tu joues avec des amis (Menu → Inviter).\nTu peux déjà choisir ton rôle :", 25);
            for (int i = 0; i < Roles.Names.Length; i++)
            {
                int index = i;
                var b = UIFactory.MakeButton(content, $"{Roles.Names[i]} : {Roles.Effects[i]}", () => { P.S.role = index; Spirits.KitsuPowers.Apply(); Refresh(); }, 25);
                b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(0f, -80f - i * 84f), new Vector2(1240f, 74f));
                if ((int)Roles.Current == i) b.GetComponent<Image>().color = UIFactory.AccentColor * 0.8f;
            }
            if (!on) return;
            Body(Head("Le défi d'équipe du jour") + PlusNet.TeamText, 25, 0f, 1250f, 520f);
            var g = UIFactory.MakeButton(content, "Offrir quelque chose, écrire un mot…", () => { Close(); PlusNet.OpenSocial(); }, 27);
            g.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(0f, -640f), new Vector2(1240f, 80f));
        }
    }

    // ====================================================================== Le sac

    /// <summary>
    /// Le sac (I) : des pages de 4 rangées de 10. La première rangée de la première page, c'est la barre (1 à 0).
    /// Chaque sac acheté ajoute une page. On clique une pile, puis la case où la mettre (même sur une autre page).
    /// </summary>
    public class BagUI : PlusWindow
    {
        public static BagUI Instance { get; private set; }
        void Awake() => Instance = this;

        protected override Vector2 Size => new Vector2(1288f, 860f);
        protected override string Letter => "i";

        RectTransform grid, pages;
        Text info;
        int picked = -1, page;

        protected override void Build()
        {
            title.text = "Ton sac";
            pages = UIFactory.Rect("Pages", panel);
            pages.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(1170f, 60f));
            grid = UIFactory.Rect("Cases", panel);
            grid.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(1170f, 520f));
            info = UIFactory.Label(panel, "", 24);
            info.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1180f, 100f));
        }

        public override void Open() { picked = -1; page = 0; base.Open(); }

        /// <summary>Les pages à montrer : celles qu'on a, et celles où il reste des objets.</summary>
        static int PagesShown(Inventory inv)
        {
            int n = Mathf.Max(1, inv.Capacity / Inventory.PageSlots);
            for (int i = n * Inventory.PageSlots; i < Inventory.TotalSlots; i++)
                if (!inv.GetSlot(i).IsEmpty) n = i / Inventory.PageSlots + 1;
            return n;
        }

        protected override void Refresh()
        {
            Clear(grid);
            Clear(pages);
            var inv = P.Inv;
            int shown = PagesShown(inv);
            page = Mathf.Clamp(page, 0, shown - 1);

            // les onglets des pages (le suivant, grisé, montre qu'un sac de plus en ajoute une)
            int tabs = Mathf.Min(Inventory.MaxPages, shown + (shown < Inventory.MaxPages ? 1 : 0));
            for (int p = 0; p < tabs; p++)
            {
                int n = p;
                bool have = p < shown;
                var b = UIFactory.MakeButton(pages, have ? (p == 0 ? "Sac" : $"Sac {p + 1}") : "+ Sac " + (p + 1), () => { if (have) { page = n; Refresh(); } else P.Toast("La marchande vend un sac de plus : une nouvelle page de 40 cases."); }, 24, "Page");
                var img = b.GetComponent<Image>();
                img.color = !have ? new Color(0.4f, 0.37f, 0.44f) : p == page ? UIFactory.AccentColor : UIFactory.ButtonColor;
                img.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(p * 178f, 0f), new Vector2(168f, 56f));
            }

            int first = page * Inventory.PageSlots;
            for (int k = 0; k < Inventory.PageSlots; k++)
            {
                int i = first + k, index = i;
                bool open = i < inv.Capacity || !inv.GetSlot(i).IsEmpty;
                bool bar = i < Inventory.SlotCount;
                var b = UIFactory.MakeButton(grid, null, () => Click(index), 22, "Case");
                b.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2((k % 10) * 117f, -(k / 10) * 124f - (page == 0 && k >= 10 ? 14f : 0f)), new Vector2(110f, 110f));
                b.GetComponent<Image>().Skin(UIArt.Slot(), !open ? new Color(0.45f, 0.42f, 0.5f, 0.5f) : bar ? Color.white : new Color(0.86f, 0.82f, 0.9f));
                if (i == picked) UIFactory.Panel(b.transform, "Choisie", Color.white).Skin(UIArt.SlotSelected(), Color.white).rectTransform.Stretch(-4f);
                var s = inv.GetSlot(i);
                if (s.IsEmpty) continue;
                var icon = UIFactory.Icon(b.transform, "Icône", ItemDatabase.Icon(s.id));
                icon.rectTransform.Stretch(16f);
                UIFactory.Label(b.transform, s.count > 1 ? s.count.ToString() : "", 25, TextAnchor.LowerRight).rectTransform.Stretch(7f);
            }
            string sel = picked >= 0 && !inv.GetSlot(picked).IsEmpty ? $"{ItemDatabase.Name(inv.GetSlot(picked).id)} : clique la case où le ranger (tu peux changer de page)."
                : page == 0 ? "La première rangée, c'est ta barre (touches 1 à 0). Clique une pile, puis une autre case pour la déplacer." : "Clique une pile, puis une autre case pour la déplacer.";
            info.text = sel + (inv.Capacity < Inventory.TotalSlots ? "\nUn sac de plus chez la marchande = une page de 40 cases en plus." : "");
        }

        void Click(int i)
        {
            var inv = P.Inv;
            if (picked < 0) { if (!inv.GetSlot(i).IsEmpty) picked = i; }
            else
            {
                if (i < inv.Capacity) inv.Swap(picked, i);
                picked = -1;
            }
            Refresh();
        }
    }
}
