using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Player;
using Village.Plus;
using Village.UI;

namespace Village.Life
{
    /// <summary>
    /// La fenêtre de l'établi : des onglets à gauche, les objets en cases au milieu, et à droite la fiche de l'objet choisi
    /// (ce qu'il fait, ce qu'il coûte, ce qu'on a déjà) avec un gros bouton Fabriquer.
    /// </summary>
    public class WorkbenchUI : MonoBehaviour
    {
        static WorkbenchUI instance;

        static readonly (string name, ItemId icon, ItemId[] items)[] Tabs =
        {
            ("Tout", ItemId.Planche, null),
            ("Matériaux", ItemId.Brique, new[] { ItemId.Planche, ItemId.Brique, ItemId.Papier }),
            ("Armes et outils", ItemId.Arc, new[] { ItemId.Canne, ItemId.Arc, ItemId.Baton, ItemId.Eventail, ItemId.Tente }),
            ("Magie", ItemId.PerleBraise, new[] { ItemId.OfudaFeu, ItemId.FeuArtifice, ItemId.ElixirLune, ItemId.Encens, ItemId.Fumigene, ItemId.PerleBraise, ItemId.PerleMaree, ItemId.PerleFoudre, ItemId.Talisman }),
            ("Forge", ItemId.Lingot, null),
        };
        const int Forge = 4;

        static readonly Color Good = new Color(0.66f, 0.91f, 0.6f), Bad = new Color(1f, 0.69f, 0.6f), Soft = new Color(0.2f, 0.16f, 0.25f, 1f), Chosen = new Color(0.45f, 0.3f, 0.26f, 1f);

        class Tile { public int recipe; public Image card, icon, mark; public Text count; }

        GameObject root;
        RectTransform body;
        Text level;
        readonly Image[] tabs = new Image[Tabs.Length];
        readonly List<Tile> tiles = new List<Tile>();
        readonly List<(ShopUI.Entry entry, Text text)> lines = new List<(ShopUI.Entry, Text)>();
        readonly List<(Cost cost, Text text)> costs = new List<(Cost, Text)>();
        RectTransform sheet, bigIcon;
        Text owned;
        Button make, makeFive;
        PlayerInteractor player;
        int tab, chosen, openedAt = -1, closedAt = -1;
        float pop;

        static Vector2 TopLeft => new Vector2(0f, 1f);
        bool IsOpen => root != null && root.activeSelf;

        public static bool Open(PlayerInteractor p)
        {
            if (p == null) return false;
            if (instance == null) instance = new GameObject("Fenêtre de l'établi").AddComponent<WorkbenchUI>();
            if (instance.closedAt == Time.frameCount) return false; // on vient de la fermer avec la même touche
            instance.Show(p);
            return true;
        }

        void Awake()
        {
            var canvas = UIFactory.CreateCanvas("Établi", 40);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            UIFactory.Veil(canvas);
            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            var mid = new Vector2(0.5f, 0.5f);
            panel.rectTransform.Place(mid, mid, Vector2.zero, new Vector2(1540f, 860f));

            UIFactory.Icon(panel.transform, "Meuble", WorkbenchArt.Bench()).rectTransform.Place(TopLeft, TopLeft, new Vector2(44f, -22f), new Vector2(120f, 120f));
            var title = UIFactory.Label(panel.transform, "Établi", 48, TextAnchor.MiddleLeft).AsTitle();
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(TopLeft, TopLeft, new Vector2(186f, -30f), new Vector2(500f, 64f));
            level = UIFactory.Label(panel.transform, "", 24, TextAnchor.MiddleLeft);
            level.color = UIFactory.Gold;
            level.rectTransform.Place(TopLeft, TopLeft, new Vector2(188f, -94f), new Vector2(800f, 36f));
            UIFactory.MakeButton(panel.transform, "X", Close, 34).GetComponent<RectTransform>().Place(Vector2.one, Vector2.one, new Vector2(-30f, -30f), new Vector2(76f, 76f));

            for (int i = 0; i < Tabs.Length; i++)
            {
                int n = i;
                var b = UIFactory.MakeButton(panel.transform, null, () => Choose(n), 26, "Onglet " + Tabs[i].name);
                tabs[i] = b.GetComponent<Image>();
                tabs[i].rectTransform.Place(TopLeft, TopLeft, new Vector2(40f, -164f - i * 102f), new Vector2(280f, 92f));
                UIFactory.Icon(b.transform, "Image", ItemDatabase.Icon(Tabs[i].icon)).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(56f, 56f));
                var t = UIFactory.Label(b.transform, Tabs[i].name, 26, TextAnchor.MiddleLeft);
                t.rectTransform.Stretch(6f);
                t.rectTransform.offsetMin = new Vector2(86f, 4f);
            }
            // L'établi fait partie de la construction : un onglet pour y revenir
            var back = UIFactory.MakeButton(panel.transform, null, () =>
            {
                Close();
                var build = global::Village.Building.BuildMode.Instance;
                if (build != null && !build.MenuOpen) build.Toggle();
            }, 26, "Onglet Construire");
            var backImg = back.GetComponent<Image>();
            backImg.color = new Color(0.34f, 0.46f, 0.62f);
            backImg.rectTransform.Place(TopLeft, TopLeft, new Vector2(40f, -164f - Tabs.Length * 102f - 12f), new Vector2(280f, 92f));
            UIFactory.Icon(back.transform, "Image", UIArt.Icon("construire")).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(56f, 56f));
            var bt = UIFactory.Label(back.transform, "Construire (B)", 26, TextAnchor.MiddleLeft);
            bt.rectTransform.Stretch(6f);
            bt.rectTransform.offsetMin = new Vector2(86f, 4f);

            body = UIFactory.Rect("Contenu", panel.transform);
            body.Place(TopLeft, TopLeft, new Vector2(344f, -164f), new Vector2(1156f, 660f));
            root.SetActive(false);
        }

        void OnDestroy() => VillageGame.SetBlocking(this, false);

        void Show(PlayerInteractor p)
        {
            player = p;
            openedAt = Time.frameCount;
            root.SetActive(true);
            VillageGame.SetBlocking(this, true);
            Choose(tab);
        }

        void Close()
        {
            if (!IsOpen) return;
            closedAt = Time.frameCount;
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------------ Les onglets

        void Choose(int n)
        {
            if (n == Forge)
            {
                // la forge a sa propre grande fenêtre
                var who = player;
                Close();
                ForgeUI.Open(who);
                if (tab == Forge) tab = 0;
                return;
            }
            tab = n;
            foreach (Transform c in body) Destroy(c.gameObject);
            tiles.Clear(); lines.Clear(); costs.Clear();
            sheet = bigIcon = null;
            for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == n ? new Color(0.86f, 0.55f, 0.32f) : new Color(0.42f, 0.3f, 0.3f);
            if (n == Forge) BuildForge(); else BuildGrid();
            Refresh();
        }

        void BuildGrid()
        {
            int first = -1;
            bool kept = false;
            for (int r = 0; r < Workbench.Recipes.Length; r++)
            {
                var item = Workbench.Recipes[r].item;
                if (Tabs[tab].items != null && System.Array.IndexOf(Tabs[tab].items, item) < 0) continue;
                int recipe = r, i = tiles.Count;
                if (first < 0) first = r;
                kept |= r == chosen;
                var b = UIFactory.MakeButton(body, null, () => Pick(recipe), 20, "Case " + item);
                var card = b.GetComponent<Image>().Skin(UIArt.Soft(), Soft);
                card.rectTransform.Place(TopLeft, TopLeft, new Vector2(i % 4 * 164f, -(i / 4) * 164f), new Vector2(156f, 156f));
                var icon = UIFactory.Icon(card.transform, "Objet", ItemDatabase.Icon(item));
                icon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(82f, 82f));
                var name = UIFactory.Label(card.transform, ItemDatabase.Name(item), 20);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 13;
                name.resizeTextMaxSize = 20;
                name.verticalOverflow = VerticalWrapMode.Truncate;
                name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(146f, 48f));
                var count = UIFactory.Label(card.transform, "", 20, TextAnchor.UpperRight);
                count.color = UIFactory.Gold;
                count.rectTransform.Place(Vector2.one, Vector2.one, new Vector2(-10f, -8f), new Vector2(70f, 28f));
                var mark = UIFactory.Panel(card.transform, "Possible", Good);
                mark.sprite = UIArt.Round();
                mark.raycastTarget = false;
                mark.rectTransform.Place(TopLeft, TopLeft, new Vector2(12f, -12f), new Vector2(16f, 16f));
                tiles.Add(new Tile { recipe = r, card = card, icon = icon, mark = mark, count = count });
            }
            Pick(kept ? chosen : first);
            foreach (var t in tiles) if (t.recipe == chosen && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(t.card.gameObject);
        }

        /// <summary>L'onglet Forge : de grandes cartes vers les autres fenêtres (lingots, épées, équipement, runes…).</summary>
        void BuildForge()
        {
            var entries = new List<ShopUI.Entry> { Tiers.MeltEntry() };
            var swords = Combat.Blades.Entry();
            swords.icon = Combat.NightArt.BladeIcon(0);
            entries.Add(swords);
            Arsenal.AddEntries(entries);
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var b = UIFactory.MakeButton(body, null, () =>
                {
                    e.onClick();
                    if (ShopUI.Instance != null && ShopUI.Instance.IsOpen) Close(); // une autre fenêtre a pris la place
                    else if (IsOpen) Refresh();
                }, 24, "Carte");
                var card = b.GetComponent<Image>().Skin(UIArt.Soft(), Soft);
                card.rectTransform.Place(TopLeft, TopLeft, new Vector2(i % 2 * 582f, -(i / 2) * 156f), new Vector2(570f, 144f));
                var slot = UIFactory.Panel(card.transform, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
                slot.raycastTarget = false;
                slot.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(108f, 108f));
                UIFactory.Icon(slot.transform, "Image", e.icon).rectTransform.Stretch(16f);
                var text = UIFactory.Label(card.transform, "", 27, TextAnchor.MiddleLeft);
                text.rectTransform.Stretch(10f);
                text.rectTransform.offsetMin = new Vector2(146f, 8f);
                lines.Add((e, text));
                if (i == 0 && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
            }
        }

        // ------------------------------------------------------------------ La fiche

        static string About(ItemId id)
        {
            switch (id)
            {
                case ItemId.Planche: return "sert à construire, et à fabriquer presque tout";
                case ItemId.Brique: return "sert aux bâtiments les plus solides";
                case ItemId.Papier: return "pour les talismans, les lampions et les perles de magie";
                case ItemId.Talisman: return "à lancer sur une créature épuisée pour la capturer";
                default: return Gadgets.Effect(id) ?? "";
            }
        }

        void Pick(int recipe)
        {
            if (recipe < 0) return;
            chosen = recipe;
            costs.Clear();
            if (sheet != null) Destroy(sheet.gameObject);
            var (item, amount, cost) = Workbench.Recipes[recipe];

            var card = UIFactory.Card(body, "Fiche", new Color(0.15f, 0.11f, 0.19f, 1f));
            sheet = card.rectTransform;
            sheet.Place(TopLeft, TopLeft, new Vector2(672f, 0f), new Vector2(484f, 648f));
            Vector2 top = new Vector2(0.5f, 1f);

            var slot = UIFactory.Panel(sheet, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
            slot.raycastTarget = false;
            slot.rectTransform.Place(top, top, new Vector2(0f, -22f), new Vector2(160f, 160f));
            bigIcon = UIFactory.Icon(slot.transform, "Objet", ItemDatabase.Icon(item)).rectTransform;
            bigIcon.Stretch(22f);

            var name = UIFactory.Label(sheet, ItemDatabase.Name(item) + (amount > 1 ? $"  <color=#ffd973>x{amount}</color>" : ""), 34);
            name.fontStyle = FontStyle.Bold;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 20;
            name.resizeTextMaxSize = 34;
            name.rectTransform.Place(top, top, new Vector2(0f, -190f), new Vector2(450f, 44f));
            string about = About(item);
            var text = UIFactory.Label(sheet, about.Length > 0 ? char.ToUpper(about[0]) + about.Substring(1) + "." : "", 22);
            text.color = new Color(0.86f, 0.8f, 0.9f);
            text.rectTransform.Place(top, top, new Vector2(0f, -236f), new Vector2(440f, 58f));
            owned = UIFactory.Label(sheet, "", 21);
            owned.color = UIFactory.Gold;
            owned.rectTransform.Place(top, top, new Vector2(0f, -298f), new Vector2(440f, 28f));

            for (int i = 0; i < cost.Length; i++)
            {
                var row = UIFactory.Card(sheet, "Coût", new Color(0.25f, 0.19f, 0.3f, 1f));
                row.raycastTarget = false;
                row.rectTransform.Place(top, top, new Vector2(0f, -336f - i * 66f), new Vector2(440f, 60f));
                UIFactory.Icon(row.transform, "Matière", ItemDatabase.Icon(cost[i].item)).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(44f, 44f));
                var what = UIFactory.Label(row.transform, ItemDatabase.Name(cost[i].item), 24, TextAnchor.MiddleLeft);
                what.rectTransform.Stretch(4f);
                what.rectTransform.offsetMin = new Vector2(70f, 2f);
                var have = UIFactory.Label(row.transform, "", 26, TextAnchor.MiddleRight);
                have.rectTransform.Stretch(4f);
                have.rectTransform.offsetMax = new Vector2(-18f, -2f);
                costs.Add((cost[i], have));
            }

            Vector2 bottom = new Vector2(0.5f, 0f);
            make = UIFactory.MakeButton(sheet, "Fabriquer", () => Make(1), 32);
            make.GetComponent<RectTransform>().Place(bottom, bottom, new Vector2(-66f, 24f), new Vector2(308f, 88f));
            makeFive = UIFactory.MakeButton(sheet, "x5", () => Make(5), 30);
            makeFive.GetComponent<RectTransform>().Place(bottom, bottom, new Vector2(156f, 24f), new Vector2(124f, 88f));
            Refresh();
        }

        void Make(int times)
        {
            var (item, amount, cost) = Workbench.Recipes[chosen];
            int done = 0;
            while (done < times && Workbench.Make(player.Inventory, item, amount, cost)) done++;
            if (done > 0) { pop = 1f; AudioManager.Play(Sfx.Build); }
            else HUD.Instance?.Toast("Il manque : " + player.Inventory.MissingText(cost));
            Refresh();
        }

        static bool Enough(Inventory inv, Cost[] cost)
        {
            foreach (var c in cost) if (inv.Count(c.item) < c.amount) return false;
            return true;
        }

        void Refresh()
        {
            if (player == null) return;
            var inv = player.Inventory;
            level.text = $"Forgeron niveau {Jobs.Level(Job.Forge)}  <size=20><color=#c8bcd0>Fabriquer fait monter ce métier</color></size>";
            foreach (var (entry, text) in lines) text.text = entry.label();
            foreach (var t in tiles)
            {
                var (item, _, cost) = Workbench.Recipes[t.recipe];
                bool can = Enough(inv, cost);
                int have = inv.Count(item);
                t.mark.enabled = can;
                t.icon.color = can ? Color.white : new Color(0.62f, 0.58f, 0.66f, 0.85f);
                t.card.color = t.recipe == chosen ? Chosen : Soft;
                t.count.text = have > 0 ? have.ToString() : "";
            }
            if (sheet == null) return;
            foreach (var (cost, text) in costs)
            {
                int have = inv.Count(cost.item);
                text.text = $"{have} / {cost.amount}";
                text.color = have >= cost.amount ? Good : Bad;
            }
            var now = Workbench.Recipes[chosen];
            owned.text = $"Dans ton sac : {inv.Count(now.item)}";
            bool ok = Enough(inv, now.cost);
            make.GetComponent<Image>().color = ok ? new Color(0.36f, 0.62f, 0.34f) : new Color(0.4f, 0.36f, 0.4f);
            makeFive.GetComponent<Image>().color = ok ? new Color(0.36f, 0.5f, 0.62f) : new Color(0.4f, 0.36f, 0.4f);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (bigIcon != null) // l'objet saute de joie quand il est prêt
            {
                pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 3f);
                bigIcon.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI));
            }
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); Close(); }
            else if (Time.frameCount != openedAt && P.Pressed("o")) Close();
        }
    }
}
