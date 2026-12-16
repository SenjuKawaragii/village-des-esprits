using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Plus;
using Village.Spirits;
using Village.UI;

namespace Village.Realms
{
    /// <summary>
    /// L'équipe à l'écran :
    /// - à gauche, pendant le jeu : six cases (Kurama, puis les créatures), avec le niveau et la vie ;
    /// - la grande fenêtre (touche K, ou toucher une case) : la fiche de chacun, et les créatures en réserve.
    /// Tab : la créature suivante prend la place de celle qui se bat.
    /// </summary>
    public class TeamUI : MonoBehaviour
    {
        public static TeamUI Instance { get; private set; }
        const string Fox = "kurama";
        static readonly Vector2 TopLeft = new Vector2(0f, 1f), Middle = new Vector2(0.5f, 0.5f), Left = new Vector2(0f, 0.5f);
        static readonly Color Green = new Color(0.42f, 0.85f, 0.42f), Orange = new Color(1f, 0.75f, 0.3f), Red = new Color(1f, 0.36f, 0.32f), Blue = new Color(0.45f, 0.72f, 1f);
        static readonly Color Dark = new Color(0.2f, 0.16f, 0.3f, 0.9f), Picked = new Color(0.55f, 0.32f, 0.45f, 0.95f), Empty = new Color(0.1f, 0.08f, 0.14f, 0.45f);

        void Awake() => Instance = this;
        static bool FoxHere => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended;
        static Sprite FoxFace => KuramaArt.Portrait(KitsuPowers.Look, KitsuPowers.Tails);
        static string TailsText => KitsuPowers.Tails > 1 ? KitsuPowers.Tails + " queues" : "1 queue";

        void Update()
        {
            if (!P.Started) { if (strip != null) strip.gameObject.SetActive(false); return; }
            Team.Tick();
            if (strip == null) BuildStrip();
            if (strip != null && Time.unscaledTime > nextStrip) { nextStrip = Time.unscaledTime + 0.2f; RefreshStrip(); }

            var kb = Keyboard.current;
            if (IsOpen)
            {
                if (face != null && pose != null && pose.Length == 4) face.sprite = pose[Mathf.FloorToInt(Time.unscaledTime * 4f) % 4];
                bool typing = nickField != null && nickField.isFocused;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { VillageGame.ConsumeEscape(); Close(); }
                else if (!typing && P.Pressed("k")) Close();
                return;
            }
            if (VillageGame.UIBlocking || kb == null || (Building.BuildMode.Instance != null && Building.BuildMode.Instance.HasSelection)) return;
            if (P.Pressed("k")) Open(null);
            else if (kb.tabKey.wasPressedThisFrame && !kb.leftAltKey.isPressed) Team.Next();
        }

        // ------------------------------------------------------------------ À gauche, pendant le jeu

        class Box
        {
            public GameObject go;
            public Image card, icon, bar, back;
            public Text name, level;
        }
        RectTransform strip;
        readonly Box[] boxes = new Box[Team.Size + 1];
        float nextStrip;

        void BuildStrip()
        {
            var row = HUD.Instance != null ? HUD.Instance.MenuRow : null;
            if (row == null) return;
            strip = UIFactory.Rect("Équipe", row).Place(TopLeft, TopLeft, new Vector2(0f, -106f), new Vector2(236f, 480f));
            var head = UIFactory.MakeButton(strip, "Équipe (K)", () => Open(null), 19);
            head.GetComponent<RectTransform>().Place(TopLeft, TopLeft, Vector2.zero, new Vector2(236f, 38f));
            for (int i = 0; i < boxes.Length; i++)
            {
                int index = i;
                var b = boxes[i] = new Box();
                var btn = UIFactory.MakeButton(strip, null, () => Open(index == 0 ? Fox : IdAt(index - 1)), 18, "Équipier " + (i + 1));
                b.go = btn.gameObject;
                btn.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(0f, -42f - i * 72f), new Vector2(236f, 68f));
                b.card = btn.GetComponent<Image>().Skin(UIArt.Soft(), Color.white);
                b.icon = UIFactory.Icon(btn.transform, "Portrait", null);
                b.icon.rectTransform.Place(Left, Left, new Vector2(6f, 0f), new Vector2(58f, 58f));
                b.name = UIFactory.Label(btn.transform, "", 18, TextAnchor.UpperLeft);
                b.name.horizontalOverflow = HorizontalWrapMode.Overflow;
                b.name.rectTransform.Place(TopLeft, TopLeft, new Vector2(70f, -6f), new Vector2(160f, 24f));
                b.level = UIFactory.Label(btn.transform, "", 15, TextAnchor.UpperLeft);
                b.level.color = UIFactory.Gold;
                b.level.horizontalOverflow = HorizontalWrapMode.Overflow;
                b.level.rectTransform.Place(TopLeft, TopLeft, new Vector2(70f, -28f), new Vector2(160f, 20f));
                (b.back, b.bar) = Gauge(btn.transform, new Vector2(70f, -50f), new Vector2(154f, 9f));
            }
        }

        static string IdAt(int i)
        {
            var m = Team.Members;
            return i < m.Count ? m[i].id : null;
        }

        static (Image back, Image bar) Gauge(Transform parent, Vector2 at, Vector2 size)
        {
            var back = UIFactory.Panel(parent, "Jauge (fond)", new Color(0.08f, 0.05f, 0.1f, 0.9f));
            back.raycastTarget = false;
            back.rectTransform.Place(TopLeft, TopLeft, at, size);
            var bar = UIFactory.Panel(back.transform, "Jauge", Green);
            bar.raycastTarget = false;
            bar.rectTransform.Place(Left, Left, Vector2.zero, size);
            return (back, bar);
        }

        static void Fill(Image back, Image bar, float k, Color color)
        {
            var full = back.rectTransform.sizeDelta;
            bar.rectTransform.sizeDelta = new Vector2(full.x * Mathf.Clamp01(k), full.y);
            bar.color = color;
        }
        static Color Life(float k) => k > 0.5f ? Green : k > 0.25f ? Orange : Red;

        void RefreshStrip()
        {
            var team = Team.Members;
            bool on = FoxHere || team.Count > 0;
            if (strip.gameObject.activeSelf != on) strip.gameObject.SetActive(on);
            if (!on) return;
            strip.localScale = Vector3.one * (HUD.Instance.Touch ? 0.72f : 1f); // au téléphone, il faut laisser la place du joystick
            for (int i = 0; i < boxes.Length; i++)
            {
                var b = boxes[i];
                var c = i > 0 && i <= team.Count ? team[i - 1] : null;
                bool show = i == 0 ? FoxHere : c != null;
                // Une seule case vide, pour montrer qu'il reste de la place
                b.go.SetActive(show || (i > 0 && i == team.Count + 1));
                b.icon.enabled = show;
                b.back.gameObject.SetActive(show);
                if (!show)
                {
                    b.card.color = Empty;
                    b.name.text = "Place libre";
                    b.level.text = "capture une créature";
                    continue;
                }
                if (i == 0)
                {
                    b.card.color = new Color(0.62f, 0.32f, 0.16f, 0.85f);
                    b.icon.sprite = FoxFace;
                    b.name.text = "Kurama";
                    b.level.text = TailsText;
                    Fill(b.back, b.bar, KitsuPowers.Progress, Orange);
                    continue;
                }
                bool outside = c.role == CreatureRole.Compagnon, tired = Team.Tired(c);
                float k = Team.Hp(c) / (float)Team.MaxHp(c);
                b.card.color = outside ? new Color(0.22f, 0.42f, 0.34f, 0.9f) : new Color(0.13f, 0.1f, 0.2f, 0.75f);
                b.icon.sprite = Evolution.PortraitOf(c);
                b.icon.color = tired ? new Color(0.5f, 0.5f, 0.55f) : Color.white;
                b.name.text = Team.NameOf(c);
                b.level.text = "Nv. " + Team.Level(c) + (tired ? " · fatigué" : outside ? " · avec toi" : "");
                Fill(b.back, b.bar, k, Life(k));
            }
        }

        // ------------------------------------------------------------------ La grande fenêtre

        GameObject panel;
        Transform body;
        string selected = Fox;
        Image face;
        Sprite[] pose;
        InputField nickField;
        public bool IsOpen => panel != null && panel.activeSelf;

        public void Open(string id)
        {
            if (VillageGame.UIBlocking || !P.Started) return;
            if (!FoxHere && CreatureCollection.Data.creatures.Count == 0) { P.Toast("Ton équipe est vide. Un renard affamé t'attend près du sanctuaire…", 4f); return; }
            if (id != null) selected = id;
            if (panel == null) Build();
            AudioManager.Play(Sfx.Click);
            panel.SetActive(true);
            VillageGame.SetBlocking(this, true);
            Draw();
        }

        public void Close()
        {
            if (panel == null) return;
            panel.SetActive(false);
            VillageGame.SetBlocking(this, false);
        }

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("Fenêtre de l'équipe", 61);
            canvas.transform.SetParent(transform, false);
            var bg = UIFactory.Panel(canvas.transform, "Fenêtre", UIFactory.PanelColor);
            bg.rectTransform.Stretch();
            panel = bg.gameObject;
            body = UIFactory.Rect("Contenu", bg.transform).Place(Middle, Middle, Vector2.zero, new Vector2(1840f, 1020f));
        }

        static Text Write(Transform parent, string text, int size, float x, float y, float w, float h)
        {
            var t = UIFactory.Label(parent, text, size, TextAnchor.UpperLeft);
            t.rectTransform.Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        void Press(Transform parent, string text, float x, float y, float w, float h, System.Action click, int size = 22, Color? color = null)
        {
            var b = UIFactory.MakeButton(parent, text, () => { click(); if (IsOpen) Draw(); }, size);
            b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            if (color.HasValue) b.GetComponent<Image>().color = color.Value;
        }

        void Draw()
        {
            foreach (Transform child in body) Destroy(child.gameObject);
            face = null;
            pose = null;
            nickField = null;
            var team = Team.Members;
            var pick = CreatureCollection.Find(selected);
            if (pick == null) selected = Fox;
            if (selected == Fox && !FoxHere) { pick = team.Count > 0 ? team[0] : CreatureCollection.Data.creatures[0]; selected = pick.id; }

            Write(body, "Ton équipe", 46, 0f, 4f, 700f, 60f).AsTitle().color = UIFactory.AccentColor;
            Write(body, "Kurama et cinq créatures. Une seule se bat avec toi : Tab pour changer.", 20, 560f, 22f, 1000f, 40f);
            var close = UIFactory.MakeButton(body, "Fermer (K)", Close, 26);
            close.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(1620f, -2f), new Vector2(220f, 60f));

            for (int i = 0; i <= Team.Size; i++) Member(i, team);
            if (selected == Fox) FoxSheet(); else CreatureSheet(pick);
            Reserve();
        }

        /// <summary>Une des six places, à gauche de la fenêtre.</summary>
        void Member(int i, List<CapturedSave> team)
        {
            var c = i > 0 && i <= team.Count ? team[i - 1] : null;
            bool fox = i == 0 && FoxHere;
            string id = fox ? Fox : c?.id;
            var b = UIFactory.MakeButton(body, null, () => { if (id == null) return; selected = id; Draw(); }, 20, "Place " + i);
            b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(0f, -80f - i * 118f), new Vector2(400f, 110f));
            b.GetComponent<Image>().Skin(UIArt.Soft(), id == null ? Empty : id == selected ? Picked : Dark);
            if (id == null)
            {
                Write(b.transform, i == 0 ? "La place de Kurama" : "Place libre", 22, 24f, 38f, 350f, 34f).color = new Color(1f, 1f, 1f, 0.5f);
                return;
            }
            UIFactory.Icon(b.transform, "Portrait", fox ? FoxFace : Evolution.PortraitOf(c)).rectTransform.Place(Left, Left, new Vector2(12f, 0f), new Vector2(90f, 90f));
            Write(b.transform, fox ? "Kurama" : Team.NameOf(c), 26, 116f, 10f, 270f, 34f);
            string state = fox ? TailsText : "Nv. " + Team.Level(c) + (Team.Tired(c) ? "  ·  fatigué" : c.role == CreatureRole.Compagnon ? "  ·  avec toi" : "");
            Write(b.transform, state, 19, 116f, 44f, 270f, 26f).color = UIFactory.Gold;
            var (back, bar) = Gauge(b.transform, new Vector2(116f, -80f), new Vector2(264f, 12f));
            float k = fox ? KitsuPowers.Progress : Team.Hp(c) / (float)Team.MaxHp(c);
            Fill(back, bar, k, fox ? Orange : Life(k));
        }

        // ------------------------------------------------------------------ Les fiches

        Transform Sheet(string title, Kind kind, string under, Sprite[] frames)
        {
            var card = UIFactory.Card(body, "Fiche", new Color(1f, 1f, 1f, 0.08f));
            card.rectTransform.Place(TopLeft, TopLeft, new Vector2(424f, -80f), new Vector2(1416f, 700f));
            var t = card.transform;
            var window = UIFactory.Panel(t, "Cadre", Color.white).Skin(UIArt.Slot(), Color.Lerp(Color.white, Team.KindColor(kind), 0.55f));
            window.rectTransform.Place(TopLeft, TopLeft, new Vector2(26f, -26f), new Vector2(330f, 330f));
            pose = frames;
            face = UIFactory.Icon(window.transform, "Portrait", frames[0]);
            face.rectTransform.Stretch(34f);
            Write(t, title, 44, 386f, 24f, 900f, 58f);
            var chip = UIFactory.Card(t, "Nature", Team.KindColor(kind));
            chip.rectTransform.Place(TopLeft, TopLeft, new Vector2(386f, -92f), new Vector2(146f, 40f));
            UIFactory.Label(chip.transform, Team.KindName(kind), 22).rectTransform.Stretch(2f);
            Write(t, under, 21, 546f, 99f, 860f, 32f);
            return t;
        }

        static void Stat(Transform t, string name, string value, float k, Color color, float y)
        {
            Write(t, name, 22, 386f, y, 150f, 30f);
            var (back, bar) = Gauge(t, new Vector2(540f, -y - 7f), new Vector2(560f, 16f));
            Fill(back, bar, k, color);
            Write(t, value, 22, 1116f, y, 290f, 30f);
        }

        void FoxSheet()
        {
            int tails = KitsuPowers.Tails;
            var t = Sheet("Kurama", Team.KuramaKind, "Esprit-renard · forme : " + KitsuPowers.CurrentLookName, new[] { FoxFace });
            Stat(t, "Queues", tails + " / 9", tails / 9f, Orange, 150f);
            Stat(t, "Esprit", tails >= 9 ? "forme ultime" : KitsuPowers.NextShort, KitsuPowers.Progress, Blue, 188f);
            Write(t, "<color=#ffd870>Le pouvoir de cette forme</color>\n" + KitsuPowers.FormPower(KitsuPowers.Look) + ".", 21, 386f, 236f, 1000f, 64f);
            Write(t, "Il marche toujours à côté de toi, et personne ne prend sa place. Mets-toi face à lui : il s'assoit et attend une caresse.", 21, 386f, 308f, 1000f, 60f);
            Write(t, "Ses pouvoirs, une queue après l'autre", 26, 26f, 380f, 900f, 36f).color = UIFactory.AccentColor;
            for (int i = 0; i < 9; i++)
            {
                bool has = i < tails;
                var line = Write(t, has ? "✔ " + KitsuPowers.PowerName(i) : (i + 1) + " queues : ???", 18, 26f + i % 2 * 690f, 420f + i / 2 * 38f, 680f, 36f);
                if (!has) line.color = new Color(1f, 1f, 1f, 0.4f);
            }
            Press(t, "Caresser, nourrir, transformer", 26f, 622f, 480f, 62f, () => { Close(); if (P.Player != null) KitsuPowers.OpenMenu(SpiritCompanion.Instance, P.Player); }, 24, new Color(0.75f, 0.45f, 0.2f));
        }

        void CreatureSheet(CapturedSave c)
        {
            var info = CreatureDatabase.Get(c.id);
            if (info == null) return;
            var kind = Team.KindOf(c.id);
            int level = Team.Level(c), hp = Team.Hp(c), max = Team.MaxHp(c);
            var (have, need) = Team.XpBar(c);
            string species = string.IsNullOrWhiteSpace(c.nick) ? "" : " · " + info.name;
            string rarity = $"<color=#{CreatureDatabase.RarityHex(info.rarity)}>{CreatureDatabase.RarityName(info.rarity)}</color>";
            var t = Sheet(Team.NameOf(c), kind, $"Nv. {level} · {rarity}{species} · ×{c.count} · vit {CreatureCollection.WorldName(info.world)}", Evolution.FramesOf(c));

            Stat(t, "Vie", hp + " / " + max + " PV" + (Team.Tired(c) ? " (fatigué)" : ""), hp / (float)max, Life(hp / (float)max), 150f);
            Stat(t, "Expérience", level >= Team.MaxLevel ? "niveau maximum" : have + " / " + need, have / (float)need, Blue, 186f);
            Stat(t, "Attaque", Team.Attack(c).ToString(), Team.Attack(c) / 10f, Orange, 222f);
            Stat(t, "Défense", Team.Defense(c).ToString(), Team.Defense(c) / 5f, new Color(0.65f, 0.6f, 0.8f), 258f);
            Stat(t, "Vitesse", Team.Speed(c).ToString(), Team.Speed(c) / 40f, new Color(0.5f, 0.9f, 0.8f), 294f);
            Write(t, Team.KindName(kind) + " : " + Team.StrongText(kind), 19, 386f, 332f, 1010f, 30f).color = UIFactory.Gold;

            Write(t, "« " + info.description + " »", 22, 26f, 378f, 1360f, 60f);
            Write(t, "Attaques", 26, 26f, 440f, 400f, 34f).color = UIFactory.AccentColor;
            string moves = info.moves.Length == 0 ? "<b>Coup de tête</b> : petit, mais plein de bonne volonté" : "";
            foreach (var m in info.moves)
            {
                var (n, about) = Team.About(m);
                moves += (moves == "" ? "" : "\n") + $"<b>{n}</b> : {about}";
            }
            Write(t, moves, 20, 26f, 476f, 640f, 84f);
            Write(t, "En plus", 26, 700f, 440f, 400f, 34f).color = UIFactory.AccentColor;
            string gift = CreatureCollection.GiftText(info);
            Write(t, (info.heal > 0 ? "Avec toi : te soigne toutes les 8 secondes\n" : "") + (gift != "" ? gift : "Au village : tient compagnie à tout le monde") + (c.evolved ? $"\n<color=#ffd870>{Evolution.SpecialName(kind)} : {Evolution.SpecialText(kind)}</color>" : $"\n<color=#ffd870>Évolue au niveau {Evolution.LevelFor(info.rarity)} en {Evolution.NameOf(info)}</color>"), 20, 700f, 476f, 690f, 84f);

            // Ce qu'on peut faire
            bool inTeam = Team.In(c);
            const float y = 622f;
            if (c.role == CreatureRole.Compagnon) Press(t, "Rappeler", 26f, y, 250f, 62f, Team.Recall, 23);
            else Press(t, "Au combat avec moi !", 26f, y, 250f, 62f, () => Team.Send(c), 20, new Color(0.25f, 0.55f, 0.36f));
            if (inTeam) Press(t, "Mettre en réserve", 284f, y, 230f, 62f, () => { Team.Leave(c, CreatureRole.Repos); CreatureCollection.Instance.Refresh(); }, 20);
            else Press(t, "Dans l'équipe", 284f, y, 230f, 62f, () => { if (Team.Join(c)) CreatureCollection.Instance.Refresh(); }, 21, new Color(0.25f, 0.45f, 0.6f));
            if (c.role != CreatureRole.Village) Press(t, "Au village", 522f, y, 170f, 62f, () => CreatureCollection.Instance.ToVillage(c), 21);
            if (c.hurt > 0 && P.Inv != null)
                Press(t, $"Un radis (+8 PV)\n<size=15>tu en as {P.Inv.Count(ItemId.Radis)}</size>", 700f, y, 200f, 62f, () =>
                {
                    if (!P.Inv.Remove(ItemId.Radis, 1)) { P.Toast("Tu n'as plus de radis."); return; }
                    Team.Heal(c, 8);
                    AudioManager.Play(Sfx.Pickup);
                }, 19);
            if (inTeam && Team.Members.Count > 1)
            {
                Press(t, "▲", 910f, y, 56f, 62f, () => Team.Shift(c, -1), 22);
                Press(t, "▼", 970f, y, 56f, 62f, () => Team.Shift(c, 1), 22);
            }
            var field = nickField = UIFactory.MakeInputField(t, "Surnom", 24);
            field.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(1040f, -y), new Vector2(220f, 62f));
            field.characterLimit = 14;
            field.text = c.nick ?? "";
            Press(t, "Renommer", 1266f, y, 130f, 62f, () => c.nick = field.text.Replace("<", "").Replace(">", "").Trim(), 19);
        }

        /// <summary>Toutes celles qui ne sont pas dans l'équipe, en bas.</summary>
        void Reserve()
        {
            Write(body, "En réserve (violet) et au village (vert)", 24, 0f, 796f, 900f, 34f).color = UIFactory.AccentColor;
            int i = 0;
            foreach (var c in CreatureCollection.Data.creatures)
            {
                if (Team.In(c)) continue;
                string id = c.id;
                var b = UIFactory.MakeButton(body, null, () => { selected = id; Draw(); }, 14, "Réserve " + id);
                b.GetComponent<RectTransform>().Place(TopLeft, TopLeft, new Vector2(i % 16 * 115f, -834f - i / 16 * 94f), new Vector2(110f, 90f));
                b.GetComponent<Image>().Skin(UIArt.Soft(), id == selected ? Picked : c.role == CreatureRole.Village ? new Color(0.2f, 0.4f, 0.28f, 0.9f) : Dark);
                UIFactory.Icon(b.transform, "Portrait", Evolution.PortraitOf(c)).rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -5f), new Vector2(60f, 58f));
                UIFactory.Label(b.transform, "Nv. " + Team.Level(c), 15).rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(106f, 20f));
                i++;
            }
            if (i == 0) Write(body, "Personne pour l'instant. Affaiblis une créature dans un autre monde, puis lance un talisman pour la capturer.", 21, 0f, 846f, 1500f, 40f);
        }
    }
}
