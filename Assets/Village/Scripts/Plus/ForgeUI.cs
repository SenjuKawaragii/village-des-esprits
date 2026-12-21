using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// La grande fenêtre de la forge (chez Genzo, ou depuis l'onglet Forge de l'établi).
    /// En haut : ce qu'on a en minerais, lingots, charbon et pièces. À gauche : les onglets (Genzo, Four, Épées, Matières,
    /// Arsenal, Armures, Améliorer, Runes). Au milieu : des cartes, par pages de dix, avec parfois des pastilles (bois, pierre…).
    /// À droite : la forge qui brûle (elle s'emballe quand on forge), Genzo qui donne un conseil, et ce qu'on porte.
    /// Quand une forge réussit, la carte saute et des étincelles jaillissent.
    /// </summary>
    public class ForgeUI : MonoBehaviour
    {
        static ForgeUI instance;

        class Tab
        {
            public string name, tip, empty;
            public Sprite icon;
            public Func<string[]> chips;     // des sous-onglets (ou rien)
            public Func<int, List<ShopUI.Entry>> build;
        }

        class Card { public int slot; public ShopUI.Entry entry; public Image back; public RectTransform rt; public Text text; public float pop; }
        class Spark { public RectTransform rt; public Image img; public Vector2 speed; public float life, max; }

        const int PerPage = 10;
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Color Ember = new Color(0.93f, 0.5f, 0.24f), Coal = new Color(0.17f, 0.12f, 0.13f, 1f), CardColor = new Color(0.25f, 0.17f, 0.16f, 1f),
            CardHover = new Color(0.38f, 0.24f, 0.2f, 1f), TabOff = new Color(0.36f, 0.24f, 0.22f), Steel = new Color(0.78f, 0.82f, 0.9f);
        static readonly ItemId[] Stock = { ItemId.Minerai, ItemId.Charbon, ItemId.Lingot, ItemId.MineraiOr, ItemId.LingotOr, ItemId.Cristal, ItemId.PierreFeu };

        static readonly string[] Quotes =
        {
            "« Le fer n'aime pas qu'on le presse. Mais il aime qu'on le frappe ! »",
            "« Une bonne lame, c'est trois choses : du bon minerai, un feu juste, et de la patience. »",
            "« Le charbon de la mine brûle plus fort que le bois. Rapporte-m'en ! »",
            "« Chaque coup de marteau rend le forgeron un peu meilleur. »",
            "« Une rune posée sur une lame, c'est un esprit qui veille sur toi. »",
            "« Mon maître disait : on ne forge pas une épée, on la réveille. »",
        };

        GameObject root;
        Canvas canvas;
        RectTransform panel, grid, chipRow, fx;
        Text subtitle, level, pageText, tipText, gearText, quote;
        Image forgeImage;
        readonly List<Image> tabImages = new List<Image>();
        readonly List<(ItemId item, Text text)> stock = new List<(ItemId, Text)>();
        readonly List<Card> cards = new List<Card>();
        readonly List<Spark> sparks = new List<Spark>();
        readonly List<Image> chipImages = new List<Image>();
        Text coins;
        List<Tab> tabs = new List<Tab>();
        List<ShopUI.Entry> all = new List<ShopUI.Entry>();
        PlayerInteractor player;
        int tab, chip, page, openedAt = -1, closedAt = -1, frame;
        float fire, blaze, tick;
        bool hidden, genzo;

        bool IsOpen => root != null && root.activeSelf;

        /// <summary>Ouvre la forge. Avec les entrées de Genzo (outils), un onglet « Genzo » s'ajoute en premier.</summary>
        public static bool Open(PlayerInteractor p, List<ShopUI.Entry> genzoEntries = null)
        {
            if (p == null) return false;
            if (instance == null) instance = new GameObject("Fenêtre de la forge").AddComponent<ForgeUI>();
            if (instance.closedAt == Time.frameCount) return false;
            instance.Show(p, genzoEntries);
            return true;
        }

        // ------------------------------------------------------------------ Les onglets

        static List<Tab> MakeTabs(List<ShopUI.Entry> genzoEntries)
        {
            var list = new List<Tab>();
            if (genzoEntries != null)
                list.Add(new Tab { name = "Genzo", icon = ItemDatabase.Icon(ItemId.Lingot), tip = "Ce que seul Genzo sait faire : le lingot au feu de bois, et les outils de fer et d'esprit.", build = _ => genzoEntries });
            list.Add(new Tab { name = "Four", icon = ItemDatabase.Icon(ItemId.LingotOr), tip = "Fondre le minerai de la mine en lingots, avec du charbon.", build = _ => Tiers.FurnaceEntries(false) });
            list.Add(new Tab { name = "Épées", icon = Combat.NightArt.BladeIcon(0), tip = "Les cinq épées légendaires. On ne sait les refaire qu'une fois leur coffre scellé ouvert.", build = _ => Combat.Blades.Entries() });
            list.Add(new Tab
            {
                name = "Matières", icon = ArsenalArt.PickIcon(2), tip = "Du bois à la lave : une pioche, quatre armes et cinq pièces d'armure par matière.",
                chips = () => { var n = new string[Tiers.Count]; for (int t = 0; t < n.Length; t++) n[t] = $"{Tiers.Names[t]} {Tiers.Have(t)}/10"; return n; },
                build = t => Tiers.TierEntries(t),
            });
            list.Add(new Tab { name = "Arsenal", icon = ArsenalArt.WeaponIcon(6), tip = "Quinze armes rares : certaines se forgent, d'autres se gagnent au loin.", build = _ => Arsenal.WeaponEntries() });
            list.Add(new Tab
            {
                name = "Armures", icon = ArsenalArt.ArmorIcon(1, 0), tip = "Appuie sur une armure que tu as pour la mettre ou l'enlever.",
                chips = () => new[] { "Spéciales", "Climat", "Éléments" },
                build = k => Arsenal.ArmorEntries(k),
            });
            list.Add(new Tab { name = "Améliorer", icon = ItemDatabase.Icon(ItemId.Cristal), tip = "De +1 à +5 : chaque palier rend l'arme plus forte ou plus rapide, et elle brille.", empty = "Tu n'as pas encore d'arme à améliorer. Forge-en une d'abord !", build = _ => Upgrades.WeaponEntries() });
            list.Add(new Tab { name = "Runes", icon = ItemDatabase.Icon(ItemId.RuneFeu), tip = "Choisis une arme ou une pièce d'armure portée, puis la rune à poser. L'ancienne te revient.", empty = "Il te faut une arme, ou une pièce d'armure sur toi.", build = _ => Upgrades.RuneEntries() });
            return list;
        }

        // ------------------------------------------------------------------ La fenêtre

        void Awake()
        {
            canvas = UIFactory.CreateCanvas("Forge", 39); // sous les petites fenêtres (runes, matières…) qui s'ouvrent par-dessus
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            UIFactory.Veil(canvas);
            var mid = new Vector2(0.5f, 0.5f);
            var frameImg = UIFactory.Panel(canvas.transform, "Cadre", new Color(0.45f, 0.24f, 0.14f, 1f));
            frameImg.rectTransform.Place(mid, mid, Vector2.zero, new Vector2(1656f, 916f));
            var back = UIFactory.Panel(canvas.transform, "Panneau", new Color(0.1f, 0.07f, 0.08f, 0.97f));
            panel = back.rectTransform;
            panel.Place(mid, mid, Vector2.zero, new Vector2(1640f, 900f));

            // Une bande de braises en haut
            var band = UIFactory.Panel(panel, "Braises", new Color(0.32f, 0.13f, 0.08f, 1f));
            band.raycastTarget = false;
            band.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(1640f, 118f));

            UIFactory.Icon(panel, "Enclume", ItemDatabase.Icon(ItemId.Lingot)).rectTransform.Place(TopLeft, TopLeft, new Vector2(28f, -18f), new Vector2(82f, 82f));
            var title = UIFactory.Label(panel, "Forge", 50, TextAnchor.MiddleLeft).AsTitle();
            title.color = new Color(1f, 0.72f, 0.38f);
            title.rectTransform.Place(TopLeft, TopLeft, new Vector2(124f, -12f), new Vector2(520f, 62f));
            level = UIFactory.Label(panel, "", 22, TextAnchor.MiddleLeft);
            level.color = UIFactory.Gold;
            level.rectTransform.Place(TopLeft, TopLeft, new Vector2(126f, -74f), new Vector2(560f, 32f));

            // Les réserves : minerais, lingots, charbon, cristaux, pièces
            for (int i = 0; i < Stock.Length; i++)
            {
                var slot = UIFactory.Card(panel, "Réserve", new Color(0.18f, 0.1f, 0.09f, 1f));
                slot.raycastTarget = false;
                slot.rectTransform.Place(TopLeft, TopLeft, new Vector2(640f + i * 116f, -26f), new Vector2(108f, 66f));
                UIFactory.Icon(slot.transform, "Objet", ItemDatabase.Icon(Stock[i])).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(48f, 48f));
                var t = UIFactory.Label(slot.transform, "", 24, TextAnchor.MiddleRight);
                t.rectTransform.Stretch(6f);
                t.rectTransform.offsetMax = new Vector2(-10f, -4f);
                stock.Add((Stock[i], t));
            }
            var purse = UIFactory.Card(panel, "Bourse", new Color(0.18f, 0.1f, 0.09f, 1f));
            purse.raycastTarget = false;
            purse.rectTransform.Place(TopLeft, TopLeft, new Vector2(640f + Stock.Length * 116f, -26f), new Vector2(148f, 66f));
            UIFactory.Icon(purse.transform, "Pièce", UIArt.Icon("piece")).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(44f, 44f));
            coins = UIFactory.Label(purse.transform, "", 24, TextAnchor.MiddleRight);
            coins.color = UIFactory.Gold;
            coins.rectTransform.Stretch(6f);
            coins.rectTransform.offsetMax = new Vector2(-10f, -4f);
            UIFactory.MakeButton(panel, "X", Close, 34).GetComponent<RectTransform>().Place(Vector2.one, Vector2.one, new Vector2(-20f, -22f), new Vector2(72f, 72f));

            // Le milieu : un sous-titre (ou des pastilles), puis les cartes
            subtitle = UIFactory.Label(panel, "", 22, TextAnchor.MiddleLeft);
            subtitle.color = new Color(0.9f, 0.82f, 0.74f);
            subtitle.rectTransform.Place(TopLeft, TopLeft, new Vector2(304f, -132f), new Vector2(880f, 52f));
            chipRow = UIFactory.Rect("Pastilles", panel);
            chipRow.Place(TopLeft, TopLeft, new Vector2(304f, -134f), new Vector2(880f, 52f));
            grid = UIFactory.Rect("Cartes", panel);
            grid.Place(TopLeft, TopLeft, new Vector2(304f, -198f), new Vector2(880f, 610f));

            var prev = UIFactory.MakeButton(panel, "<", () => Turn(-1), 34);
            prev.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(560f, -820f), new Vector2(80f, 62f));
            var next = UIFactory.MakeButton(panel, ">", () => Turn(1), 34);
            next.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(848f, -820f), new Vector2(80f, 62f));
            pageText = UIFactory.Label(panel, "", 24);
            pageText.rectTransform.Place(TopLeft, TopLeft, new Vector2(644f, -820f), new Vector2(200f, 62f));

            // La droite : la forge qui brûle, le conseil de Genzo, ce qu'on porte
            var side = UIFactory.Card(panel, "Côté", Coal);
            side.raycastTarget = false;
            side.rectTransform.Place(TopLeft, TopLeft, new Vector2(1206f, -134f), new Vector2(410f, 744f));
            var glow = UIFactory.Panel(side.transform, "Lueur", new Color(1f, 0.5f, 0.2f, 0.16f));
            glow.sprite = UIArt.Round();
            glow.raycastTarget = false;
            glow.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(360f, 300f));
            forgeImage = UIFactory.Icon(side.transform, "La forge", global::Village.Building.ForgeArt.Frame(0));
            forgeImage.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(260f, 340f));
            var bubble = UIFactory.Card(side.transform, "Bulle", new Color(0.96f, 0.91f, 0.8f, 1f));
            bubble.raycastTarget = false;
            bubble.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -366f), new Vector2(380f, 150f));
            var who = UIFactory.Label(bubble.transform, "Genzo", 22, TextAnchor.UpperLeft);
            who.color = new Color(0.62f, 0.26f, 0.14f);
            who.fontStyle = FontStyle.Bold;
            who.rectTransform.Stretch(12f);
            quote = UIFactory.Label(bubble.transform, "", 20, TextAnchor.UpperLeft);
            quote.color = new Color(0.22f, 0.15f, 0.16f);
            quote.rectTransform.Stretch(12f);
            quote.rectTransform.offsetMax = new Vector2(-12f, -40f);
            tipText = UIFactory.Label(side.transform, "", 19, TextAnchor.UpperLeft);
            tipText.color = new Color(1f, 0.82f, 0.6f);
            tipText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -528f), new Vector2(376f, 70f));
            gearText = UIFactory.Label(side.transform, "", 20, TextAnchor.UpperLeft);
            gearText.color = Steel;
            gearText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -602f), new Vector2(376f, 130f));

            fx = UIFactory.Rect("Étincelles", panel);
            fx.Stretch();
            root.SetActive(false);
        }

        void OnDestroy() => VillageGame.SetBlocking(this, false);

        void Show(PlayerInteractor p, List<ShopUI.Entry> genzoEntries)
        {
            player = p;
            genzo = genzoEntries != null;
            openedAt = Time.frameCount;
            tabs = MakeTabs(genzoEntries);
            BuildTabs();
            root.SetActive(true);
            canvas.enabled = true;
            hidden = false;
            VillageGame.SetBlocking(this, true);
            quote.text = Quotes[UnityEngine.Random.Range(0, Quotes.Length)];
            Choose(Mathf.Clamp(genzo ? 0 : tab, 0, tabs.Count - 1));
        }

        void Close()
        {
            if (!IsOpen) return;
            closedAt = Time.frameCount;
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void BuildTabs()
        {
            foreach (var img in tabImages) if (img != null) Destroy(img.gameObject);
            tabImages.Clear();
            for (int i = 0; i < tabs.Count; i++)
            {
                int n = i;
                var b = UIFactory.MakeButton(panel, null, () => Choose(n), 24, "Onglet " + tabs[i].name);
                var img = b.GetComponent<Image>();
                img.rectTransform.Place(TopLeft, TopLeft, new Vector2(24f, -134f - i * 84f), new Vector2(256f, 76f));
                UIFactory.Icon(b.transform, "Image", tabs[i].icon).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(52f, 52f));
                var t = UIFactory.Label(b.transform, tabs[i].name, 26, TextAnchor.MiddleLeft);
                t.rectTransform.Stretch(6f);
                t.rectTransform.offsetMin = new Vector2(76f, 4f);
                tabImages.Add(img);
            }
            // retour à l'établi
            var bench = UIFactory.MakeButton(panel, null, () => { Close(); Life.Workbench.Open(player); }, 24, "Onglet Établi");
            var bi = bench.GetComponent<Image>();
            bi.color = new Color(0.34f, 0.46f, 0.62f);
            bi.rectTransform.Place(TopLeft, TopLeft, new Vector2(24f, -134f - tabs.Count * 84f - 10f), new Vector2(256f, 70f));
            UIFactory.Icon(bench.transform, "Image", UIArt.Icon("fabriquer")).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(48f, 48f));
            var bt = UIFactory.Label(bench.transform, "Établi", 24, TextAnchor.MiddleLeft);
            bt.rectTransform.Stretch(6f);
            bt.rectTransform.offsetMin = new Vector2(76f, 4f);
            tabImages.Add(bi);
        }

        void Choose(int n)
        {
            tab = Mathf.Clamp(n, 0, tabs.Count - 1);
            chip = 0;
            page = 0;
            for (int i = 0; i < tabs.Count; i++) tabImages[i].color = i == tab ? Ember : TabOff;
            Rebuild();
            if (cards.Count > 0 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cards[0].back.gameObject);
        }

        void Pick(int c)
        {
            chip = c;
            page = 0;
            Rebuild();
        }

        /// <summary>Les flèches du bas : la page suivante, et au bout, la matière (ou la sorte d'armure) suivante.</summary>
        void Turn(int d)
        {
            int pages = Mathf.Max(1, (all.Count + PerPage - 1) / PerPage);
            if (page + d >= 0 && page + d < pages) { page += d; FillCards(); return; }
            var names = tabs[tab].chips?.Invoke();
            if (names == null || names.Length < 2) return;
            chip = (chip + d + names.Length) % names.Length;
            page = 0;
            Rebuild();
            if (d < 0) { page = Mathf.Max(0, (all.Count - 1) / PerPage); FillCards(); }
        }

        /// <summary>Refait les pastilles et la liste de l'onglet.</summary>
        void Rebuild()
        {
            var t = tabs[tab];
            foreach (var img in chipImages) if (img != null) Destroy(img.gameObject);
            chipImages.Clear();
            var names = t.chips?.Invoke();
            subtitle.text = names == null ? t.tip : "";
            tipText.text = names == null ? "" : t.tip;
            if (names != null)
            {
                float w = Mathf.Min(170f, (880f - (names.Length - 1) * 8f) / names.Length);
                for (int i = 0; i < names.Length; i++)
                {
                    int k = i;
                    var b = UIFactory.MakeButton(chipRow, names[i], () => Pick(k), 20, "Pastille");
                    var img = b.GetComponent<Image>();
                    img.color = i == chip ? (tab < tabs.Count && t.name == "Matières" ? Color.Lerp(Tiers.Colors[i], Color.white, 0.1f) : Ember) : TabOff;
                    img.rectTransform.Place(TopLeft, TopLeft, new Vector2(i * (w + 8f), 0f), new Vector2(w, 52f));
                    var label = b.GetComponentInChildren<Text>();
                    if (label != null && i == chip && t.name == "Matières") label.color = new Color(0.16f, 0.1f, 0.1f);
                    chipImages.Add(img);
                }
            }
            all = t.build(chip) ?? new List<ShopUI.Entry>();
            FillCards();
        }

        void FillCards()
        {
            foreach (var c in cards) if (c.back != null) Destroy(c.back.gameObject);
            cards.Clear();
            foreach (Transform child in grid) Destroy(child.gameObject);
            int pages = Mathf.Max(1, (all.Count + PerPage - 1) / PerPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            var chipNames = tabs[tab].chips?.Invoke();
            string what = chipNames != null && chip < chipNames.Length ? tabs[tab].name == "Matières" ? Tiers.Names[chip] : chipNames[chip] : "";
            pageText.text = what.Length > 0 ? (pages > 1 ? $"{what} {page + 1}/{pages}" : what) : pages > 1 ? $"Page {page + 1} / {pages}" : "";
            if (all.Count == 0)
            {
                var none = UIFactory.Label(grid, tabs[tab].empty ?? "Rien ici pour l'instant.", 26);
                none.color = new Color(0.8f, 0.72f, 0.7f);
                none.rectTransform.Stretch(40f);
                return;
            }
            for (int i = page * PerPage; i < Mathf.Min(all.Count, (page + 1) * PerPage); i++)
            {
                int slotIndex = i - page * PerPage;
                var card = new Card { entry = all[i], slot = slotIndex };
                var b = UIFactory.MakeButton(grid, null, () => Use(card), 22, "Carte");
                card.back = b.GetComponent<Image>().Skin(UIArt.Soft(), CardColor);
                card.rt = card.back.rectTransform;
                card.rt.Place(TopLeft, TopLeft, new Vector2(slotIndex % 2 * 446f + 217f, -(slotIndex / 2) * 122f - 56f), new Vector2(434f, 112f));
                card.rt.pivot = new Vector2(0.5f, 0.5f);
                card.rt.anchoredPosition = new Vector2(slotIndex % 2 * 446f + 217f, -(slotIndex / 2) * 122f - 56f);
                var slot = UIFactory.Panel(card.back.transform, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
                slot.raycastTarget = false;
                slot.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(88f, 88f));
                UIFactory.Icon(slot.transform, "Image", card.entry.icon != null ? card.entry.icon : ItemDatabase.Icon(ItemId.Lingot)).rectTransform.Stretch(12f);
                card.text = UIFactory.Label(card.back.transform, "", 22, TextAnchor.MiddleLeft);
                card.text.resizeTextForBestFit = true;
                card.text.resizeTextMinSize = 13;
                card.text.resizeTextMaxSize = 22;
                card.text.rectTransform.Stretch(6f);
                card.text.rectTransform.offsetMin = new Vector2(112f, 6f);
                var hover = b.gameObject.AddComponent<ForgeHover>();
                hover.on = () => { if (card.back != null) card.back.color = CardHover; };
                hover.off = () => { if (card.back != null) card.back.color = CardColor; };
                cards.Add(card);
            }
            Refresh();
        }

        /// <summary>Un appui sur une carte : on forge, et si quelque chose a changé, la carte saute et les étincelles volent.</summary>
        void Use(Card card)
        {
            string before = Signature();
            card.entry.onClick?.Invoke();
            if (!IsOpen) return;
            if (ShopUI.Instance != null && ShopUI.Instance.IsOpen) { Hide(true); return; } // une petite fenêtre s'ouvre par-dessus
            all = tabs[tab].build(chip) ?? all;
            bool changed = Signature() != before;
            FillCards();
            if (!changed) return;
            blaze = 1.4f;
            quote.text = Quotes[UnityEngine.Random.Range(0, Quotes.Length)];
            // la carte a été refaite : on retrouve la nouvelle à la même place
            Vector2 at = Vector2.zero;
            foreach (var c in cards) if (c.slot == card.slot) { c.pop = 1f; at = panel.InverseTransformPoint(c.rt.position); }
            Burst(at, 30);
        }

        string Signature()
        {
            var inv = P.Inv;
            int sum = inv != null ? inv.Coins : 0;
            if (inv != null) foreach (var s in Stock) sum = sum * 7 + inv.Count(s);
            var text = new System.Text.StringBuilder(sum.ToString());
            foreach (var e in all) if (e.label != null) text.Append(e.label());
            return text.ToString();
        }

        void Hide(bool hide)
        {
            hidden = hide;
            canvas.enabled = !hide;
            if (!hide) Rebuild();
        }

        void Refresh()
        {
            var inv = P.Inv;
            if (inv == null) return;
            level.text = $"Forgeron niveau {Jobs.Level(Job.Forge)}   <size=18><color=#e8c8a8>{Jobs.XpText(Job.Forge)}</color></size>";
            foreach (var (item, text) in stock) { int n = inv.Count(item); text.text = n.ToString(); text.color = n > 0 ? Color.white : new Color(0.6f, 0.52f, 0.5f); }
            coins.text = inv.Coins.ToString();
            foreach (var c in cards) if (c.text != null && c.entry.label != null) c.text.text = c.entry.label();

            // ce qu'on porte
            var held = inv.SelectedItem;
            string hand = Upgrades.IndexOf(held) >= 0 ? $"{ItemDatabase.Name(held)}{Upgrades.Suffix(held)}" : "<color=#9a90a8>aucune arme en main</color>";
            gearText.text = $"<b>Sur toi</b>\nEn main : {hand}\n♥ +{Arsenal.Hearts}   Défense {Arsenal.Defense}   Dégâts +{Arsenal.Damage}";
        }

        void Burst(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var img = UIFactory.Panel(fx, "Étincelle", Color.white);
                img.sprite = UIArt.Round();
                img.raycastTarget = false;
                float size = UnityEngine.Random.Range(6f, 14f);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(size, size);
                img.rectTransform.anchoredPosition = at + UnityEngine.Random.insideUnitCircle * 30f;
                float a = UnityEngine.Random.Range(0.15f, 0.85f) * Mathf.PI;
                float speed = UnityEngine.Random.Range(260f, 620f);
                float life = UnityEngine.Random.Range(0.45f, 0.9f);
                sparks.Add(new Spark { rt = img.rectTransform, img = img, speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, life = life, max = life });
            }
        }

        void Update()
        {
            if (!IsOpen) return;
            float dt = Time.unscaledDeltaTime;

            // une petite fenêtre est par-dessus : on attend qu'elle se ferme, puis on revient
            if (hidden)
            {
                if (ShopUI.Instance == null || !ShopUI.Instance.IsOpen) Hide(false);
                return;
            }

            // la forge brûle, plus vite quand on vient de forger
            blaze = Mathf.MoveTowards(blaze, 0f, dt);
            fire += dt * (blaze > 0f ? 16f : 6f);
            int f = Mathf.FloorToInt(fire) % global::Village.Building.ForgeArt.Frames;
            if (f != frame) { frame = f; forgeImage.sprite = global::Village.Building.ForgeArt.Frame(f); }
            forgeImage.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Mathf.Min(blaze, 1f) * Mathf.PI * 3f));
            if (blaze > 0f && UnityEngine.Random.value < dt * 20f)
                Burst((Vector2)panel.InverseTransformPoint(forgeImage.rectTransform.position) + new Vector2(30f, 20f), 1);

            // les cartes qui sautent
            foreach (var c in cards)
            {
                if (c.rt == null || c.pop <= 0f) continue;
                c.pop = Mathf.MoveTowards(c.pop, 0f, dt * 2.5f);
                c.rt.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(c.pop * Mathf.PI));
                c.back.color = Color.Lerp(CardColor, new Color(0.85f, 0.55f, 0.22f, 1f), c.pop);
            }

            // les étincelles
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.life -= dt;
                if (s.life <= 0f || s.rt == null) { if (s.rt != null) Destroy(s.rt.gameObject); sparks.RemoveAt(i); continue; }
                s.speed += new Vector2(0f, -900f) * dt;
                s.rt.anchoredPosition += s.speed * dt;
                float k = s.life / s.max;
                s.img.color = Color.Lerp(new Color(1f, 0.3f, 0.1f, 0f), new Color(1f, 0.95f, 0.6f, 1f), k);
            }

            // de temps en temps, tout se remet à jour (ce qu'on a dans le sac a pu changer)
            tick -= dt;
            if (tick <= 0f) { tick = 0.5f; Refresh(); }

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            if (mouse != null && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.1f) Turn(mouse.scroll.ReadValue().y > 0 ? -1 : 1);
            if (pad != null && pad.leftShoulder.wasPressedThisFrame) Choose((tab + tabs.Count - 1) % tabs.Count);
            if (pad != null && pad.rightShoulder.wasPressedThisFrame) Choose((tab + 1) % tabs.Count);
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); Close(); }
            else if (Time.frameCount != openedAt && P.Pressed("o")) Close();
        }
    }

    /// <summary>La carte s'éclaire sous la souris ou la manette.</summary>
    public class ForgeHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public Action on, off;
        public void OnPointerEnter(PointerEventData e) => on?.Invoke();
        public void OnPointerExit(PointerEventData e) => off?.Invoke();
        public void OnSelect(BaseEventData e) => on?.Invoke();
        public void OnDeselect(BaseEventData e) => off?.Invoke();
    }
}
