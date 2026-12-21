using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Village.Building;
using Village.Character;
using Village.Interiors;
using Village.Life;
using Village.Story;
using Village.UI;
using Village.Villagers;

namespace Village.Plus
{
    /// <summary>
    /// La carte (M) : une vieille carte illustrée du village, avec toi, tes amis, les habitants et les quêtes.
    /// - Molette ou boutons + et − : zoomer. Glisser : se déplacer.
    /// - Cliquer : poser un repère, une flèche rose y mène dans le jeu. Recliquer dessus : l'enlever.
    /// - Les lignes à droite servent de légende, et cachent ou montrent chaque sorte d'icône.
    /// </summary>
    public class MapUI : PlusWindow
    {
        public static MapUI Instance { get; private set; }

        /// <summary>Le repère posé par le joueur (position dans le village), ou null.</summary>
        public static Vector2? Flag;

        void Awake()
        {
            Instance = this;
            Flag = null;
            gameObject.AddComponent<FlagArrow>();
        }

        protected override Vector2 Size => new Vector2(1840f, 1020f);
        protected override string Letter => "m";

        const float PicSize = 1360f; // l'image fait 1360 pixels : chaque pixel est agrandi 1 à 8 fois
        static readonly Vector2 View = new Vector2(1200f, 840f); // la fenêtre par laquelle on la regarde
        static float Half => P.Game.mapHalfSize;
        public int Zoom => zoom;
        static readonly string[] FilterNames = { "Habitants", "Quêtes et indices", "Lieux à visiter", "Noms des lieux" };
        static readonly bool[] shown = { true, true, true, true };

        RectTransform view, content, marks;
        Image picture;
        Text info, flagText, zoomText;
        readonly Image[] filterBack = new Image[FilterNames.Length];
        readonly List<RectTransform> pulses = new List<RectTransform>();
        Sprite drawn;
        int zoom = 3;
        float nextRefresh;

        static readonly (Vector2 pos, string name)[] Places =
        {
            (new Vector2(28f, 8.5f), "Hameau de l'est"), (new Vector2(-28f, 23.5f), "Vieux cimetière"), (new Vector2(2f, -36.5f), "Ferme du sud"),
            (new Vector2(0f, 29.5f), "Temple de la montagne"), (new Vector2(-29f, -29.5f), "Temple de la forêt"), (new Vector2(-32f, 10.5f), "Forêt profonde"),
            (new Vector2(-7.5f, 16f), "Ancien temple"),
        };

        // ------------------------------------------------------------------ La fenêtre

        protected override void Build()
        {
            title.text = "Carte du village";
            var frame = UIFactory.Panel(panel, "Cadre de la carte", Color.white).Skin(UIArt.Slot(), Color.white);
            frame.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(16f, 16f), View + new Vector2(32f, 32f));
            var hole = UIFactory.Panel(panel, "Vue", new Color(0.13f, 0.1f, 0.16f));
            view = hole.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(32f, 32f), View);
            hole.gameObject.AddComponent<RectMask2D>();
            hole.gameObject.AddComponent<MapPad>().map = this;
            content = UIFactory.Rect("Contenu", view).Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(PicSize, PicSize));
            picture = UIFactory.Panel(content, "Dessin", Color.white);
            picture.raycastTarget = false;
            picture.rectTransform.Stretch();
            marks = UIFactory.Rect("Repères", content).Stretch();

            // Colonne de droite
            const float x = 1276f, w = 496f;
            Vector2 top = new Vector2(0f, 1f);
            var card = UIFactory.Card(panel, "Aujourd'hui", new Color(1f, 1f, 1f, 0.09f));
            card.rectTransform.Place(top, top, new Vector2(x, -96f), new Vector2(w, 186f));
            info = UIFactory.Label(card.transform, "", 24, TextAnchor.UpperLeft);
            info.rectTransform.Stretch(18f);

            string[] icons = { "habitant", "quete", "lieu", "nom" };
            for (int i = 0; i < FilterNames.Length; i++)
            {
                int index = i;
                var b = UIFactory.MakeButton(panel, null, () => { shown[index] = !shown[index]; Markers(); }, 24, "Filtre " + FilterNames[i]);
                b.GetComponent<RectTransform>().Place(top, top, new Vector2(x, -300f - i * 72f), new Vector2(w, 66f));
                filterBack[i] = b.GetComponent<Image>();
                UIFactory.Icon(b.transform, "Icône", MapArt.Icon(icons[i])).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(40f, 40f));
                UIFactory.Label(b.transform, FilterNames[i], 25, TextAnchor.MiddleLeft).rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(74f, 0f), new Vector2(300f, 50f));
                UIFactory.Label(b.transform, "", 21, TextAnchor.MiddleRight, "État").rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(120f, 50f));
            }

            var minus = UIFactory.MakeButton(panel, "−", () => SetZoom(zoom - 1), 40);
            minus.GetComponent<RectTransform>().Place(top, top, new Vector2(x, -600f), new Vector2(76f, 70f));
            zoomText = UIFactory.Label(panel, "", 25);
            zoomText.rectTransform.Place(top, top, new Vector2(x + 80f, -600f), new Vector2(110f, 70f));
            var plus = UIFactory.MakeButton(panel, "+", () => SetZoom(zoom + 1), 40);
            plus.GetComponent<RectTransform>().Place(top, top, new Vector2(x + 194f, -600f), new Vector2(76f, 70f));
            var me = UIFactory.MakeButton(panel, "Où suis-je ?", () => { if (zoom < 5) SetZoom(5); Center(Here); }, 25);
            me.GetComponent<RectTransform>().Place(top, top, new Vector2(x + 284f, -600f), new Vector2(w - 284f, 70f));

            flagText = UIFactory.Label(panel, "", 23, TextAnchor.UpperLeft);
            flagText.rectTransform.Place(top, top, new Vector2(x + 4f, -690f), new Vector2(w, 130f));
            var remove = UIFactory.MakeButton(panel, "Enlever le repère", () => { Flag = null; Markers(); }, 24, "Enlever le repère");
            remove.GetComponent<RectTransform>().Place(top, top, new Vector2(x, -836f), new Vector2(w, 66f));
            removeButton = remove;
        }

        Button removeButton;

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            if (Time.unscaledTime >= nextRefresh) Markers();
            float s = 1f + 0.13f * Mathf.Sin(Time.unscaledTime * 5f);
            foreach (var p in pulses) if (p != null) p.localScale = Vector3.one * s;
        }

        protected override void Refresh()
        {
            if (drawn != null) { Destroy(drawn.texture); Destroy(drawn); }
            drawn = MapArt.Draw();
            picture.sprite = drawn;
            SetZoom(zoom);
            Center(Here);
            Markers();
        }

        // ------------------------------------------------------------------ Zoom et déplacement

        Vector2 Pos(Vector2 world) => (world + new Vector2(Half, Half)) / (Half * 2f) * PicSize * zoom;

        public void SetZoom(int z) => SetZoom(z, View / 2f);

        /// <summary>Change le zoom en gardant sous la souris le même endroit de la carte.</summary>
        public void SetZoom(int z, Vector2 fixedPoint)
        {
            z = Mathf.Clamp(z, 1, 8);
            Vector2 spot = (fixedPoint - content.anchoredPosition) / zoom;
            zoom = z;
            content.sizeDelta = new Vector2(PicSize, PicSize) * zoom;
            MoveTo(fixedPoint - spot * zoom);
            zoomText.text = "Zoom ×" + zoom;
            Markers();
        }

        void Center(Vector2 world) => MoveTo(View / 2f - Pos(world));

        void MoveTo(Vector2 p)
        {
            Vector2 min = View - new Vector2(PicSize, PicSize) * zoom;
            content.anchoredPosition = new Vector2(Mathf.Clamp(p.x, min.x, 0f), Mathf.Clamp(p.y, min.y, 0f));
        }

        public void Drag(Vector2 delta) => MoveTo(content.anchoredPosition + delta);

        /// <summary>Un clic sur la carte (en unités, depuis le coin en bas à gauche de la vue).</summary>
        public void Click(Vector2 point)
        {
            Vector2 world = (point - content.anchoredPosition) / (PicSize * zoom) * (Half * 2f) - new Vector2(Half, Half);
            if (Flag.HasValue && Vector2.Distance(Pos(Flag.Value), Pos(world)) < 34f) Flag = null;
            else if (P.Game.InsideMap(world, 1f)) Flag = world;
            Audio.AudioManager.Play(Audio.Sfx.Pickup);
            Markers();
        }

        // ------------------------------------------------------------------ Les icônes

        /// <summary>Où est le joueur sur la carte (devant la porte s'il est dans une maison ou un donjon).</summary>
        public static Vector2 Here => Zones.InZone ? Zones.ReturnPosition : CaveDungeon.InCave ? CaveDungeon.ReturnPosition
            : Realms.RealmManager.InRealm ? Realms.RealmManager.ReturnPosition
            : InteriorManager.SavePosition(out var door) ? door : (Vector2)P.Player.transform.position;

        Image Pin(Vector2 world, Sprite sprite, float size, bool pulse = false)
        {
            if (sprite == null || !P.Game.InsideMap(world, -1f)) return null;
            var img = UIFactory.Icon(marks, "Icône", sprite);
            img.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), Pos(world), new Vector2(size, size));
            if (pulse) pulses.Add(img.rectTransform);
            return img;
        }

        void Name(Vector2 world, string text, float dy, int size, Color color)
        {
            if (!P.Game.InsideMap(world, -1f)) return;
            var t = UIFactory.Label(marks, text, size);
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), Pos(world) + new Vector2(0f, dy), new Vector2(200f, 26f));
        }

        /// <summary>Le personnage dans un rond de couleur, avec son nom quand on a zoomé.</summary>
        void Face(Vector2 world, Sprite sprite, string name, Color ring, float size = 40f)
        {
            if (Pin(world, MapArt.Badge(), size) is Image back)
            {
                back.color = ring;
                if (sprite != null)
                {
                    var f = UIFactory.Icon(back.transform, "Tête", sprite);
                    f.rectTransform.Stretch(size * 0.14f);
                }
                if (zoom > 4 && !string.IsNullOrEmpty(name)) Name(world, name, -size * 0.5f - 11f, 19, UIFactory.TextColor);
            }
        }

        static Sprite SpriteOf(Component c)
        {
            if (c == null) return null;
            var v = c.GetComponentInChildren<CharacterVisual>();
            return v != null && v.target != null ? v.target.sprite : null;
        }

        static bool SeenLand(int i) => (P.S.landsSeen & (1 << i)) != 0;
        static bool Looted(int i) => P.S.ruinsSearched.Contains(i);

        void Markers()
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            Clear(marks);
            pulses.Clear();
            if (P.Player == null) return;

            for (int i = 0; i < filterBack.Length; i++)
            {
                filterBack[i].color = shown[i] ? UIFactory.ButtonColor : UIFactory.ButtonColor * new Color(0.55f, 0.55f, 0.6f, 1f);
                filterBack[i].transform.Find("État").GetComponent<Text>().text = shown[i] ? "affiché" : "caché";
            }

            if (shown[3])
            {
                if (zoom > 3) foreach (var (pos, name) in Places) Plate(pos, name);
                for (int i = 0; i < BigMap.Lands.Length; i++) if (zoom > 3 || i >= BigMap.FirstFar) Plate(BigMap.Lands[i].center, SeenLand(i) ? BigMap.Lands[i].name : "? ? ?");
                if (zoom > 3) Plate(LifeManager.PondRect.center + new Vector2(0f, -3f), "Étang");
                for (int i = 0; i < Decor.BiomeMap.Villages.Length; i++) if (Story.StoryVillages.Known(i)) Plate(Decor.BiomeMap.Villages[i] + new Vector2(0f, 6f), Decor.BiomeMap.VillageNames[i]);
                for (int i = 0; i < Decor.Hamlets.Centers.Length; i++) if (Decor.Hamlets.Found(i)) Plate(Decor.Hamlets.Centers[i] + new Vector2(0f, 14f), Decor.Hamlets.Names[i]);
                if (BiomeFestivals.Where(out var fest, out var festName)) Plate(fest + new Vector2(0f, 9f), festName);
                for (int i = 0; i < Decor.Cities.Centers.Length; i++) if (Decor.Cities.Found(i)) Plate(Decor.Cities.Centers[i] + new Vector2(0f, 26f), Decor.Cities.Names[i]);
            }

            int searched = 0, lands = 0;
            for (int i = 0; i < BigMap.Lands.Length; i++) if (SeenLand(i)) lands++;
            for (int i = 0; i < RuinRooms.All.Length; i++)
            {
                var d = RuinRooms.All[i];
                if (Looted(i)) searched++;
                bool repaired = d.site >= 0 && StoryManager.State.ruinsRepaired.Contains(d.site);
                if (shown[2] && !repaired && Fog.Seen(d.door)) Pin(d.door + new Vector2(0f, -1f), MapArt.Icon(Looted(i) ? "lieu_vu" : "lieu"), 26f);
            }

            if (shown[2]) for (int i = 0; i < 8; i++) if (SeenLand(BigMap.FirstFar + i) && !Decor.Biomes.Opened(i)) Pin(Decor.BiomeMap.Chests[i], JournalArt.SwordChest(i % 5, false), 34f);
            if (shown[2]) for (int i = 0; i < 8; i++) if (SeenLand(BigMap.FirstFar + i)) Pin(Decor.BiomeMap.Dungeons[i], Zones.GateSprite(i), 30f);
            if (shown[2]) for (int i = 0; i < Decor.BiomeMap.Temples.Length; i++) if (Fog.Seen(Decor.BiomeMap.Temples[i])) Pin(Decor.BiomeMap.Temples[i], LandmarkArt.TempleGate((int)Decor.BiomeMap.TempleBiomes[i]), 30f);
            if (shown[2]) for (int i = 0; i < Decor.BiomeMap.Falls.Length; i++) if (Fog.Seen(Decor.BiomeMap.Falls[i])) Pin(Decor.BiomeMap.Falls[i], LandmarkArt.Fall((int)Decor.BiomeMap.At(Decor.BiomeMap.Falls[i]), false, 0), 26f);
            if (shown[2]) for (int i = 0; i < Landmarks.OutdoorSteles; i++) if (Fog.Seen(Decor.BiomeMap.Steles[i])) Pin(Decor.BiomeMap.Steles[i], Story.StoryWorld.Stele(), 22f);
            if (shown[2]) foreach (var s in FoxStone.All) if (s != null && Fog.Seen(s.transform.position)) Pin((Vector2)s.transform.position + new Vector2(0f, 0.5f), s.GetComponent<SpriteRenderer>().sprite, 30f);

            if (shown[0])
            {
                if (VillageManager.Instance != null)
                    foreach (var v in VillageManager.Instance.Residents)
                        if (v != null) Face(P.Game.InsideMap(v.transform.position, -1f) ? (Vector2)v.transform.position : v.door, SpriteOf(v), v.villagerName, new Color(0.97f, 0.69f, 0.78f));
                var rim = RimuruNpc.Position;
                if (rim.HasValue) Face(Beside(rim.Value, -1f), RimuruNpc.Picture, "Rimuru", new Color(0.56f, 0.85f, 1f));
                for (int i = 0; i < Friends.Names.Length; i++)
                {
                    var at = Friends.Position(i);
                    if (at.HasValue) Face(at.Value, Friends.Portrait(i), Friends.Names[i], Friends.Tint(i));
                if (i > 0) continue;
                foreach (var (pos, face, name, tint) in Realms.SideQuests.OnMap()) Face(pos, face, name, tint); // Yoru et les voyageurs du jour
                }
                var fox = Spirits.SpiritCompanion.Instance;
                if (fox != null && fox.gameObject.activeSelf) Face(Beside(fox.transform.position, 1f), fox.GetComponent<SpriteRenderer>().sprite, fox.Befriended ? "Kurama" : "", new Color(1f, 0.72f, 0.36f));
                if (Network.NetSync.Instance != null)
                    foreach (var rp in Network.NetSync.Instance.Remotes)
                        if (rp != null) Face(rp.Position, SpriteOf(rp), rp.PlayerName, new Color(0.66f, 1f, 0.6f), 44f);
            }

            if (shown[1])
            {
                if (WorldEvents.Target.HasValue) Pin(WorldEvents.Target.Value, MapArt.Icon("rumeur"), 50f, true);
                if (Treasure.StepArea.HasValue) Pin(Treasure.StepArea.Value, MapArt.Icon("zone"), 44f * zoom);
                if (Bottles.Area.HasValue) Pin(Bottles.Area.Value, MapArt.Icon("zone"), 44f * zoom);
                if (VillageLife.RumorTarget.HasValue) Pin(VillageLife.RumorTarget.Value, MapArt.Icon("rumeur"), 44f, true);
                if (Surprises.Target.HasValue) Pin(Surprises.Target.Value, MapArt.Icon("rumeur"), 48f, true);
                if (NightQuests.Target.HasValue) Pin(NightQuests.Target.Value, MapArt.Icon("rumeur"), 48f, true);
                if (RimuruStory.Target.HasValue) Pin(RimuruStory.Target.Value, MapArt.Icon("quete_rimuru"), 48f, true);
                var q = StoryManager.MapTarget;
                if (q.HasValue) Pin(q.Value, MapArt.Icon("quete"), 48f, true);
                foreach (var o in Town.Pins()) Pin(o.at, MapArt.Icon("lieu"), 40f);
            }

            if (Flag.HasValue) Pin(Flag.Value + new Vector2(1.1f, 3.2f) / zoom, MapArt.Icon("repere"), 44f);
            Face(Here, SpriteOf(P.Player), zoom > 1 ? "Toi" : "", Color.white, 48f);
            var dir = P.Player.Motor.Facing;
            var arrow = Pin(Here, MapArt.Icon("direction"), 22f);
            if (arrow != null && dir.sqrMagnitude > 0.01f)
            {
                arrow.rectTransform.anchoredPosition += dir.normalized * 33f;
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            }

            info.text = $"<color=#ffd98a>{LifeManager.SeasonName(LifeManager.CurrentSeason)}, jour {LifeManager.DayOfSeason}/{LifeManager.SeasonLength}</color>\n"
                + $"{Town.RankName} · habitants : {(VillageManager.Instance != null ? VillageManager.Instance.Residents.Count : 0)}\n"
                + $"Maisons et lieux du village réparés : {StoryManager.State.ruinsRepaired.Count}/{StoryWorld.Sites.Length}\n"
                + $"Lieux abandonnés fouillés : {searched}/{RuinRooms.All.Length}  ·  terres : {lands}/{BigMap.Lands.Length}  ·  carte : {Fog.Percent} %\nCoffres des grands yokai : {Vault.Count}/{Vault.Total}  ·  épées : {SwordChests.Count}/{SwordChests.Total}";
            flagText.text = Flag.HasValue ? $"<color=#ff9ab8>Ton repère</color> : à {Mathf.RoundToInt(Vector2.Distance(Here, Flag.Value))} pas, {Direction(Flag.Value - Here)}.\nUne flèche rose t'y emmène."
                : "Clique sur la carte pour poser un repère.\nMolette : zoomer. Glisser : se déplacer.";
            removeButton.gameObject.SetActive(Flag.HasValue);
        }

        /// <summary>Un compagnon trop près de toi (ou avec toi dans une maison) est affiché juste à côté, pour que les ronds ne se cachent pas.</summary>
        Vector2 Beside(Vector2 p, float side)
        {
            float gap = 11f / zoom;
            return P.Game.InsideMap(p, -1f) && Vector2.Distance(p, Here) > gap ? p : Here + new Vector2(side * gap, 0f);
        }

        void Plate(Vector2 world, string text)
        {
            var bg = UIFactory.Panel(marks, "Nom de lieu", Color.white).Skin(UIArt.Soft(), new Color(0.95f, 0.87f, 0.68f, 0.92f));
            bg.raycastTarget = false;
            var t = UIFactory.Label(bg.transform, text, 18);
            t.color = new Color(0.27f, 0.17f, 0.12f);
            t.GetComponent<Outline>().enabled = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.Stretch();
            bg.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), Pos(world), new Vector2(t.preferredWidth + 22f, 28f));
        }

        public static string Direction(Vector2 d)
        {
            if (d.magnitude < 2f) return "juste à côté";
            string[] names = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };
            return names[(Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg / 45f) + 8) % 8];
        }
    }

    /// <summary>La surface de la carte : clic, glisser, molette.</summary>
    public class MapPad : MonoBehaviour, IPointerClickHandler, IDragHandler, IScrollHandler
    {
        public MapUI map;

        Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var p);
            return p; // le pivot est en bas à gauche
        }

        public void OnPointerClick(PointerEventData e) { if (!e.dragging) map.Click(Local(e)); }
        public void OnDrag(PointerEventData e) => map.Drag(e.delta / transform.lossyScale.x);
        public void OnScroll(PointerEventData e)
        {
            if (Mathf.Abs(e.scrollDelta.y) > 0.01f) map.SetZoom(MapZoomStep(e.scrollDelta.y), Local(e));
        }

        int MapZoomStep(float dy) => map.Zoom + (dy > 0f ? 1 : -1);
    }

    /// <summary>Dans le jeu : la flèche rose qui mène au repère posé sur la carte.</summary>
    public class FlagArrow : MonoBehaviour
    {
        SpriteRenderer arrow, flag;

        void Update()
        {
            bool on = MapUI.Flag.HasValue && P.Player != null && P.Outside && !VillageGame.UIBlocking;
            if (arrow == null)
            {
                if (!on) return;
                arrow = VillageGame.Instance.CreateSprite("Flèche du repère", MapArt.Icon("direction"), Vector3.zero, transform, 451, lit: false);
                flag = VillageGame.Instance.CreateSprite("Repère", MapArt.Icon("repere"), Vector3.zero, transform, 449, lit: false);
            }
            arrow.enabled = flag.enabled = on;
            if (!on) return;
            Vector2 from = (Vector2)P.Player.transform.position + new Vector2(0f, 0.6f), d = MapUI.Flag.Value - from;
            flag.transform.position = MapUI.Flag.Value + new Vector2(0f, 0.6f + Mathf.Abs(Mathf.Sin(Time.time * 2.5f)) * 0.15f);
            if (d.magnitude < 1.5f)
            {
                MapUI.Flag = null;
                arrow.enabled = flag.enabled = false;
                P.Toast("Tu es arrivé à ton repère.");
                return;
            }
            d.Normalize();
            arrow.transform.position = from + d * 1.15f;
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }
    }

    // ====================================================================== Les dessins de la carte

    public static class MapArt
    {
        const int N = 1360, Cell = 2; // 2 pixels par case, 680 cases
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("3b2a26");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Le rond blanc derrière un personnage (à teinter).</summary>
        public static Sprite Badge() => Cached("rond", () =>
        {
            var c = new PixelCanvas(24, 24);
            c.Ellipse(12f, 12f, 12f, 12f, new Color32(40, 28, 40, 255)).Ellipse(12f, 12f, 11f, 11f, new Color32(255, 255, 255, 255)).Ellipse(12f, 12f, 9f, 9f, new Color32(70, 62, 84, 255));
            return c.ToSprite("Rond", new Vector2(0.5f, 0.5f));
        });

        public static Sprite Icon(string id) => Cached("icone_" + id, () =>
        {
            var c = new PixelCanvas(18, 18);
            switch (id)
            {
                case "habitant": c.Ellipse(9f, 4f, 6f, 5f, H("e0607e")).Rect(0, 0, 18, 1, default).Ellipse(9f, 11.5f, 4f, 4f, H("f2c9a0")).Ellipse(9f, 13.6f, 4.4f, 2.6f, H("5a3428")); break;
                case "quete": Bang(c, "ffcf3a", "fff1b0"); break;
                case "quete_rimuru": Bang(c, "5fc8f5", "d6f6ff"); break;
                case "rumeur": c.Rect(5, 13, 8, 3, H("ff9a5a")).Rect(10, 9, 4, 5, H("ff9a5a")).Rect(7, 6, 4, 4, H("ff9a5a")).Rect(4, 11, 3, 3, H("ff9a5a")).Rect(7, 2, 4, 3, H("ff9a5a")).Rect(6, 14, 5, 1, H("ffd9b8")); break;
                case "lieu": c.Rect(4, 2, 10, 13, H("8a5a36")).Rect(6, 2, 6, 11, H("2a1a20")).Rect(6, 2, 3, 11, H("d9a35c")).Rect(7, 7, 1, 1, H("fff1b0")).Rect(3, 14, 12, 2, H("c98a50")); break;
                case "lieu_vu": c.Rect(4, 2, 10, 13, H("7d7884")).Rect(6, 2, 6, 11, H("4a4652")).Rect(3, 14, 12, 2, H("a39eab")).Rect(6, 6, 2, 2, H("9be07a")).Rect(8, 4, 2, 2, H("9be07a")).Rect(10, 6, 2, 3, H("9be07a")).Rect(11, 9, 2, 2, H("9be07a")); break;
                case "nom": c.Rect(2, 7, 14, 8, H("e8d09a")).Rect(2, 14, 14, 1, H("fff0c8")).Rect(4, 11, 10, 1, H("6a4a34")).Rect(4, 9, 7, 1, H("6a4a34")).Rect(8, 1, 2, 6, H("8a5a36")); break;
                case "repere": c.Rect(4, 1, 2, 15, H("8a5a36")).Rect(6, 9, 9, 7, H("f0608a")).Rect(6, 14, 9, 1, H("ffa8c0")).Rect(13, 11, 2, 3, default); break;
                case "direction": for (int y = 0; y < 11; y++) { int h = Mathf.Max(0, (11 - y) * 6 / 11); c.Rect(9 - h, 3 + y, h * 2, 1, H(y > 7 ? "ffc6d6" : "ff7fa4")); } break;
                case "zone":
                    c = new PixelCanvas(56, 56);
                    for (int a = 0; a < 24; a++) { if (a % 2 == 1) continue; for (int k = 0; k < 5; k++) { float t = (a + k / 5f) / 24f * Mathf.PI * 2f; c.Rect(Mathf.RoundToInt(27f + 25f * Mathf.Cos(t)), Mathf.RoundToInt(27f + 25f * Mathf.Sin(t)), 2, 2, H("d8343c")); } }
                    return c.ToSprite("Zone du trésor", new Vector2(0.5f, 0.5f));
            }
            return c.Outline(H("24161e")).ToSprite("Carte " + id, new Vector2(0.5f, 0.5f));
        });

        static void Bang(PixelCanvas c, string col, string light) =>
            c.Rect(6, 7, 6, 9, H(col)).Rect(7, 6, 4, 2, H(col)).Rect(7, 2, 4, 3, H(col)).Rect(7, 9, 1, 6, H(light)).Rect(7, 4, 2, 1, H(light));

        // ------------------------------------------------------------------ Le grand dessin

        static int X(float world) => Mathf.RoundToInt((world + BigMap.Half) * Cell);
        static readonly Dictionary<BuildingId, string> roofs = new Dictionary<BuildingId, string>
        {
            { BuildingId.Maison, "516a90" }, { BuildingId.MaisonOrange, "db7236" }, { BuildingId.MaisonRouge, "bd4046" }, { BuildingId.MaisonBois, "bf9850" }, { BuildingId.MaisonPierre, "5b7c62" },
            { BuildingId.GrandeMaison, "6b5598" }, { BuildingId.Echoppe, "c24a3e" }, { BuildingId.Auberge, "478478" }, { BuildingId.Musee, "45628c" },
        };

        /// <summary>Dessine toute la carte, avec l'état actuel du village.</summary>
        public static Sprite Draw()
        {
            int season = (int)LifeManager.CurrentSeason;
            var c = new PixelCanvas(N, N);
            if (ground == null || groundSeason != season) { ground = Ground(season); groundSeason = season; }
            return Stamps(c.Paste(ground), season);
        }

        static Color32[] ground; // l'herbe, l'eau et les chemins : longs à peindre, gardés pour toute la saison
        static int groundSeason = -1;

        const int M = N / 2;
        static System.Threading.Tasks.Task<Decor.Ground[]> landTask;

        /// <summary>Calcule le sol des biomes en arrière-plan, dès le lancement : la carte s'ouvre ensuite sans attendre. Il ne change jamais.</summary>
        public static void Prepare() => landTask ??= System.Threading.Tasks.Task.Run(() =>
        {
            var all = new Decor.Ground[M * M]; // un carré de 2 pixels à la fois
            for (int y = 0; y < M; y++)
                for (int x = 0; x < M; x++) all[y * M + x] = Decor.BiomeMap.GroundAt(new Vector2((x * 2f + 1f) / Cell - BigMap.Half, (y * 2f + 1f) / Cell - BigMap.Half));
            return all;
        });

        static readonly string[] LandColors = { null, "5aaed0", "5f7a54", "ee7440", "b4dcf0", "eedcaa", "e6bd74", "6e5f64", "84925c", "62a854", "d69a54", "7f7fb0", "e8eff6", "c9a06a", "b8904e",
            "7cbc58", "d2bc66", "4e6e56", "e8a8c0", "c86a42", "9a948c", "5a524c", "7cc0cc", "7a4a28" }; // prairie, savane, aiguilles, pétales, ocre, éboulis, roche, haut-fond, pont

        static Color32[] Ground(int season)
        {
            Prepare();
            var lands = landTask.Result;
            var landColors = new Color[LandColors.Length];
            for (int i = 1; i < landColors.Length; i++) landColors[i] = H(LandColors[i]);
            var px = new Color32[N * N];
            Color paper = H("ead8ac");
            Color[] grass = { H("94bd6a"), H("9dbb58"), H("c9a760"), H("e6ebee") };
            Color[] grass2 = { H("7fab5a"), H("88a94a"), H("b58f4c"), H("cfdbe4") };
            Color sand = H("dcb984"), sandD = H("a77f52");
            var waters = new[] { LifeManager.PondRect, BigMap.Lake };

            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float wx = (x + 0.5f) / Cell - BigMap.Half, wy = (y + 0.5f) / Cell - BigMap.Half;
                    if ((x & 1 | y & 1) != 0 && Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wy)) > 66f) { px[y * N + x] = px[(y & ~1) * N + (x & ~1)]; continue; } // au loin, deux fois moins fin
                    float n = Decor.VillageArt.Noise(wx * 0.28f + 60f, wy * 0.28f + 60f), fine = Decor.VillageArt.Noise(x * 0.4f, y * 0.4f);
                    Color col = n + fine * 0.12f > 0.58f ? grass[season] : grass2[season];
                    float d = 99f;
                    bool near = Mathf.Abs(wx) < 18f && Mathf.Abs(wy) < 18f; // les chemins sont tous au centre
                    if (near) foreach (var r in StoryWorld.Roads) d = Mathf.Min(d, Decor.VillageArt.BoxDistance(wx * 16f, wy * 16f, r, 8f));
                    d += (fine - 0.5f) * 5f;
                    if (d < -2.5f) col = sand; else if (d < 1.5f) col = sandD;
                    float pz = !near ? 99f : Decor.VillageArt.BoxDistance(wx * 16f, wy * 16f, StoryWorld.Plaza, 22f);
                    if (pz < 0f) col = pz > -5f ? H("6f6876") : (x / 3 + y / 3) % 2 == 0 ? H("c6bfc6") : H("b3abb5");
                    // L'étang, avec une rive claire et des vagues
                    foreach (var pond in waters)
                    {
                    float ex = (wx - pond.center.x) / (pond.width * 0.5f), ey = (wy - pond.center.y) / (pond.height * 0.5f), e = ex * ex + ey * ey;
                    if (e < 1.28f) col = e > 1.05f ? H("5a7a8a") : e > 0.82f ? H("8fd0e4") : y % 5 == 0 && (x + y * 3) % 9 < 4 ? H("b8e6f2") : H("5aaed0");
                    }
                    var land = lands[y / 2 * M + x / 2];
                    if (land != Decor.Ground.Herbe)
                    {
                        col = landColors[(int)land];
                        if (Decor.BiomeMap.Liquid(land) || land == Decor.Ground.Hautfond) { if (y % 5 == 0 && (x + y * 3) % 9 < 4) col = Color.Lerp(col, Color.white, 0.4f); }
                        else if (n + fine * 0.12f < 0.5f) col = Color.Lerp(col, Color.black, 0.07f);
                    }
                    col = Color.Lerp(col, paper, 0.16f + 0.05f * fine); // l'encre d'une vieille carte
                    // Bords de parchemin usés
                    float border = Mathf.Min(Mathf.Min(x, N - 1 - x), Mathf.Min(y, N - 1 - y)) - 5f + (fine - 0.5f) * 5f;
                    if (border < 0f) col = border < -3.4f ? (Color)H("a8834f") : border < -2f ? (Color)H("c9a46c") : paper;
                    px[y * N + x] = col;
                }
            return px;
        }

        static Sprite Stamps(PixelCanvas c, int season)
        {
            // Tout ce qui se dresse, du nord au sud
            var stamps = new List<(float y, Action draw)>();
            void Stamp(float x, float y, Action<int, int> draw)
            {
                int px = X(x), py = X(y);
                if (px < 12 || py < 10 || px > N - 13 || py > N - 22) return;
                stamps.Add((y, () => draw(px, py)));
            }

            // Les biomes : un petit dessin tous les quelques pas
            for (int gy = -48; gy <= 48; gy++)
                for (int gx = -48; gx <= 48; gx++)
                {
                    int v = P.Hash(gx + "/" + gy);
                    var w = new Vector2(gx * 7f + v % 40 * 0.1f, gy * 7f + v / 40 % 40 * 0.1f);
                    var b = Decor.BiomeMap.PaysageAt(w);
                    if (b == Decor.Paysage.Village || Decor.BiomeMap.Cleared(w, -3f) || Decor.BiomeMap.OnRoad(w, 3f) || Decor.BiomeMap.Wet(w)) continue;
                    int kind = v / 1600 % 10;
                    if ((b == Decor.Paysage.Savane || b == Decor.Paysage.Prairie || b == Decor.Paysage.Glacier) && kind > 5) continue; // des terres plus nues
                    Stamp(w.x, w.y, (x, y) =>
                    {
                        if (b == Decor.Paysage.Montagnes) Mountain(c, x, y, 11 + kind % 4, season);
                        else if (b == Decor.Paysage.Taiga) Pine(c, x, y, kind < 4 ? 3 : season);
                        else if (b == Decor.Paysage.Glacier) { if (kind < 2) Mountain(c, x, y, 9 + kind, 3); else Rock(c, x, y); }
                        else if (b == Decor.Paysage.Savane) c.Rect(x, y, 1, 5, Ink).Rect(x - 5, y + 5, 11, 3, Ink).Rect(x - 4, y + 6, 9, 1, H("7f9a40")).Rect(x - 2, y + 6, 4, 1, H("a8c060"));
                        else if (b == Decor.Paysage.Mangrove) { c.Rect(x - 2, y, 1, 2, Ink).Rect(x + 2, y, 1, 2, Ink); Tree(c, x, y + 2, 1, 1); }
                        else if (b == Decor.Paysage.Prairie) Tree(c, x, y, season, 1);
                        else if (b == Decor.Paysage.Bambous) { for (int k = -1; k <= 1; k++) c.Rect(x + k * 3 - 1, y, 3, 10 - k * k * 2, Ink).Rect(x + k * 3, y + 1, 1, 8 - k * k * 2, H("8cc05a")); }
                        else if (b == Decor.Paysage.Cerisiers) Tree(c, x, y, season == 3 ? 3 : 0, 0);
                        else if (b == Decor.Paysage.Canyon) { if (kind < 5) Mountain(c, x, y, 8 + kind, 0); else Rock(c, x, y); }
                        else if (b == Decor.Paysage.Neiges) { if (kind < 3) Mountain(c, x, y, 10 + kind, 3); else Pine(c, x, y, 3); }
                        else if (b == Decor.Paysage.Cendres) { if (kind < 4) Mountain(c, x, y, 9 + kind, 0); else Rock(c, x, y); }
                        else if (b == Decor.Paysage.Erables) Tree(c, x, y, 2, v);
                        else if (b == Decor.Paysage.Jungle) { Tree(c, x - 3, y + 2, 1, 1); Tree(c, x + 3, y, 1, 1); }
                        else if (b == Decor.Paysage.Marais) { if (kind < 6) Tree(c, x, y, 1, 1); else Rock(c, x, y); }
                        else if (b == Decor.Paysage.Champignons) c.Rect(x - 1, y, 3, 5, Ink).Rect(x - 5, y + 4, 11, 5, Ink).Rect(x - 3, y + 8, 7, 2, Ink).Rect(x, y, 1, 4, H("f6e9c8")).Rect(x - 4, y + 5, 9, 3, H(kind % 2 == 0 ? "dc4c54" : "9a62cc")).Rect(x - 2, y + 8, 5, 1, H(kind % 2 == 0 ? "ff8f80" : "d4a4f4")).Rect(x - 2, y + 6, 2, 1, H("fff6e4"));
                        else if (b == Decor.Paysage.Desert) { if (kind < 6) c.Rect(x - 1, y, 3, 9, Ink).Rect(x - 4, y + 3, 9, 3, Ink).Rect(x - 4, y + 4, 3, 4, Ink).Rect(x, y + 1, 1, 7, H("5aa868")).Rect(x - 3, y + 4, 7, 1, H("5aa868")).Rect(x - 3, y + 5, 1, 2, H("5aa868")); else Rock(c, x, y); }
                        else if (kind < 6) c.Rect(x, y, 2, 8, Ink).Rect(x - 4, y + 6, 10, 4, Ink).Rect(x - 3, y + 7, 8, 2, H("5cb85a")).Rect(x - 1, y + 8, 4, 1, H("a8e08a"));
                        else Rock(c, x, y);
                    });
                }
            foreach (var h in BigMap.Houses)
                if (h.id != BuildingId.Etal && h.look != "lanterne")
                {
                    var home = h;
                    Stamp(h.at.x, h.at.y, (x, y) => { if (home.id == BuildingId.Pagode) Temple(c, x, y); else House(c, x, y, 13, home.look == "refuge" ? "dfe9f0" : home.look != null ? "c85a38" : roofs.TryGetValue(home.id, out var r) ? r : "bd4046", false); });
                }

            foreach (var h in Harvestable.All)
            {
                if (h == null || h.IsDepleted || h.ownColor || !P.Game.InsideMap(h.transform.position)) continue;
                var w = h.transform.position;
                int v = Mathf.Abs(Mathf.RoundToInt(w.x * 7f + w.y * 13f));
                if (h.drop == ItemId.Bois) Stamp(w.x, w.y, (x, y) => Tree(c, x, y, season, v)); else Stamp(w.x, w.y, (x, y) => Rock(c, x, y));
            }

            if (BuildMode.Instance != null)
                foreach (var b in BuildMode.Instance.Buildings)
                {
                    if (b == null) continue;
                    var info = BuildingDatabase.Get(b.id);
                    if (info.Furniture) continue;
                    int w = info.size.x * Cell, hh = info.size.y * Cell, ox = X(b.origin.x), oy = X(b.origin.y);
                    var id = b.id;
                    bool gate = id == BuildingId.PetitTorii || id == BuildingId.PorteVillage || id == BuildingId.ArcheLampions;
                    float top = (info.walkable && !gate) || id == BuildingId.Ruisseau ? 90f : b.origin.y; // ce qui est plat d'abord
                    stamps.Add((top, () =>
                    {
                        if (roofs.TryGetValue(id, out var roof)) House(c, ox + w / 2, oy, w + 1, roof, info.size.y > 2 || id == BuildingId.Auberge || id == BuildingId.GrandeMaison);
                        else if (id == BuildingId.Parcelle) { c.Rect(ox, oy, w, hh, H("7a5636")).Rect(ox, oy + 1, w, 1, H("5c3f28")).Rect(ox, oy + 3, w, 1, H("5c3f28")); }
                        else if (id == BuildingId.Ruisseau) c.Rect(ox, oy, w, hh, H("5aaed0"));
                        else if (id == BuildingId.Passerelle) c.Rect(ox, oy, w, hh, H("c8503c")).Rect(ox + 1, oy, w - 2, hh, H("d6a268"));
                        else if (id == BuildingId.Haie) c.Rect(ox, oy, w, hh, H("4f8a40")).Rect(ox, oy + 3, w, 1, H("9cc766"));
                        else if (id == BuildingId.Muret) c.Rect(ox, oy, w, hh, H("7d7884")).Rect(ox, oy + 2, w, 2, H("b9b4c2"));
                        else if (id == BuildingId.GrandArbre || id == BuildingId.Bambous || id == BuildingId.Niwaki || id == BuildingId.ArbreVoeux) Tree(c, ox + w / 2, oy, season, id == BuildingId.GrandArbre ? 0 : 1);
                        else if (id == BuildingId.PetitTorii) Torii(c, ox + w / 2, oy);
                        else if (id == BuildingId.Pagode) Temple(c, ox + w / 2, oy);
                        else if (id == BuildingId.Chemin) c.Rect(ox, oy, w, hh, H("dcb984"));
                        else if (id == BuildingId.Dalles) c.Rect(ox, oy, w, hh, H("b9b2ba"));
                        else if (id == BuildingId.Etang || id == BuildingId.Onsen) { c.Rect(ox, oy + 1, w, hh - 2, H("3f5f72")).Rect(ox + 1, oy, w - 2, hh, H("3f5f72")).Rect(ox + 1, oy + 1, w - 2, hh - 2, H(id == BuildingId.Onsen ? "a8e0e6" : "5aaed0")); }
                        else if (info.walkable) c.Rect(ox + 1, oy + 1, w - 2, hh - 2, H("e58aae"));
                        else c.Rect(ox, oy, w, hh, Ink).Rect(ox + 1, oy + 1, w - 2, Mathf.Max(1, hh - 2), H("c98a50")).Rect(ox + 1, oy + hh - 2, w - 2, 1, H("f0c890"));
                    }));
                }

            for (int i = 0; i < StoryWorld.Sites.Length; i++)
                if (!StoryManager.State.ruinsRepaired.Contains(i)) { var s = StoryWorld.Sites[i]; Stamp(s.Center.x, s.origin.y, (x, y) => Ruin(c, x, y)); }
            foreach (var d in RuinRooms.All)
                if (d.site < 0) Stamp(d.scenePos.x, d.scenePos.y, d.temple ? (Action<int, int>)((x, y) => Temple(c, x, y)) : (x, y) => Ruin(c, x, y));
            Stamp(StoryWorld.ForestStairs.x, StoryWorld.ForestStairs.y + 2.4f, (x, y) => Temple(c, x, y));
            Stamp(-28f, 19.5f, (x, y) => { for (int k = 0; k < 4; k++) Tomb(c, x - 9 + k * 6, y + k % 2 * 4); });
            Stamp(StoryWorld.TombPos.x, StoryWorld.TombPos.y, (x, y) => Tomb(c, x, y));
            if (Spirits.SpiritCompanion.Shrine != null) { var t = Spirits.SpiritCompanion.Shrine.transform.position; Stamp(t.x, t.y, (x, y) => Torii(c, x, y)); }

            // Les lieux des nouvelles terres
            Vector2 At(int i) => BigMap.Lands[i].center;
            for (int i = 0; i < 14; i++) { float a = i / 14f * 6.283f; Vector2 p = At(1) + new Vector2(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 5.5f); Stamp(p.x, p.y, (x, y) => c.Rect(x - 1, y, 3, 8, Ink).Rect(x, y, 1, 8, H("a9cf62")).Rect(x - 1, y + 5, 3, 2, H("6f9f3c"))); }
            for (int i = 0; i < 12; i++) Stamp(At(2).x - 6.6f + i % 4 * 4.4f, At(2).y - 5.5f + i / 4 * 4.6f, (x, y) => Tree(c, x, y, season, 0));
            for (int i = 0; i < 8; i++) { float a = i / 8f * 6.283f; Stamp(At(3).x + Mathf.Cos(a) * 5.4f, At(3).y + Mathf.Sin(a) * 4.4f, (x, y) => Tomb(c, x, y)); }
            Stamp(At(4).x, At(4).y - 1f, (x, y) => c.Rect(x - 8, y + 1, 17, 8, H("5f5b6a")).Rect(x - 6, y, 13, 10, H("5f5b6a")).Rect(x - 6, y + 2, 13, 6, H("9ae6ec")));
            if (season != 3) for (int i = 0; i < 40; i++) { var r = At(5) + new Vector2(Mathf.Cos(i * 2.4f) * 9f, Mathf.Sin(i * 2.4f) * 6f) * Mathf.Sqrt((i + 1) / 40f); int k = i; Stamp(r.x, r.y, (x, y) => c.Rect(x, y, 2, 2, H(k % 3 == 0 ? "ff9ac0" : k % 3 == 1 ? "fff0a0" : "c8a0ff"))); }
            Stamp(At(6).x - 2f, At(6).y, (x, y) => c.Rect(x - 5, y, 11, 8, Ink).Rect(x - 4, y + 1, 9, 6, H("e0584e")).Rect(x - 1, y + 1, 3, 6, H("f6e9c8")));
            for (int i = 0; i < 3; i++) Stamp(At(7).x, At(7).y - 6f + i * 5f, (x, y) => Torii(c, x, y));

            stamps.Sort((a, b) => b.y.CompareTo(a.y));
            foreach (var s in stamps) s.draw();
            Fog.Dust(c, Cell); // ce qu'on n'a pas encore découvert reste poussiéreux
            Compass(c, N - 34, 34);
            return c.ToSprite("Carte", new Vector2(0.5f, 0.5f));
        }

        static int i1(float v) => Mathf.Abs(Mathf.RoundToInt(v));

        // ---- Petits dessins (x, y = milieu du bas)

        static void Tree(PixelCanvas c, int x, int y, int season, int v)
        {
            string[] leaf = { v % 4 == 0 ? "eaa0bc" : "6fa04a", "4f8a40", v % 2 == 0 ? "d9803a" : "c45a34", "dfe9f0" };
            string[] light = { v % 4 == 0 ? "ffd0de" : "9cc766", "7fb556", v % 2 == 0 ? "f2b05a" : "e58a50", "ffffff" };
            c.Rect(x, y, 1, 2, Ink).Rect(x - 2, y + 2, 5, 5, Ink).Rect(x - 3, y + 3, 7, 3, Ink).Rect(x - 2, y + 3, 5, 3, H(leaf[season])).Rect(x - 1, y + 2, 3, 4, H(leaf[season])).Rect(x - 1, y + 4, 2, 2, H(light[season]));
        }

        static void Pine(PixelCanvas c, int x, int y, int season)
        {
            string a = season == 3 ? "c2d3dc" : "3f6f46", b = season == 3 ? "ffffff" : "62945a";
            c.Rect(x, y, 1, 2, Ink);
            for (int k = 0; k < 10; k++) { int h = (10 - k) / 3 + (k % 3 == 0 ? 1 : 0); c.Rect(x - h - 1, y + 2 + k, h * 2 + 3, 1, Ink); }
            for (int k = 0; k < 9; k++) { int h = (10 - k) / 3 + (k % 3 == 0 ? 1 : 0); c.Rect(x - h, y + 2 + k, h * 2 + 1, 1, H(a)).Rect(x - h, y + 2 + k, Mathf.Max(1, h), 1, H(b)); }
        }

        static void Rock(PixelCanvas c, int x, int y) => c.Rect(x - 2, y, 5, 3, Ink).Rect(x - 1, y + 3, 3, 1, Ink).Rect(x - 1, y + 1, 3, 2, H("a7a1ab")).Rect(x - 1, y + 2, 2, 1, H("d0cbd2"));

        static void Mountain(PixelCanvas c, int x, int y, int h, int season)
        {
            for (int k = 0; k <= h; k++)
            {
                int half = h - k;
                c.Rect(x - half - 1, y + k, half * 2 + 3, 1, Ink);
                if (k == h) continue;
                bool snow = k > h * (season == 3 ? 0.3f : 0.62f) + (k + x) % 2;
                c.Rect(x - half, y + k, half * 2 + 1, 1, H(snow ? "d5dbe6" : "8b7f86")).Rect(x - half, y + k, half + 1, 1, H(snow ? "ffffff" : "aa9c98"));
            }
        }

        static void House(PixelCanvas c, int x, int y, int w, string roof, bool tall)
        {
            Color32 r = H(roof), rl = Color.Lerp(r, Color.white, 0.35f);
            int l = x - w / 2, wall = tall ? 9 : 6;
            c.Rect(l + 1, y, w - 2, wall + 1, Ink).Rect(l + 2, y + 1, w - 4, wall - 1, H("f6e9c8")).Rect(x - 1, y + 1, 3, 4, H("6a3a28"));
            if (w > 13) c.Rect(l + 3, y + 3, 2, 2, H("ffc85a")).Rect(l + w - 5, y + 3, 2, 2, H("ffc85a"));
            if (tall) c.Rect(l + 2, y + 6, w - 4, 1, r);
            for (int k = 0; k < 7; k++) { int inset = k * 2 / 3; c.Rect(l - 1 + inset, y + wall + k, w + 2 - inset * 2, 1, Ink); if (k > 0 && k < 6) c.Rect(l + inset, y + wall + k, w - inset * 2, 1, k % 2 == 0 ? rl : r); }
        }

        static void Ruin(PixelCanvas c, int x, int y)
        {
            // Murs cassés, un bout de toit qui tient encore à gauche, de la mousse
            int[] wall = { 6, 6, 6, 6, 5, 5, 4, 3, 2, 3, 4, 3, 2 };
            for (int i = 0; i < 13; i++) c.Rect(x - 7 + i, y, 3, wall[i] + 2, Ink);
            for (int i = 0; i < 13; i++) c.Rect(x - 6 + i, y + 1, 1, wall[i], H(i % 4 == 3 ? "a8937a" : "d2bf9c"));
            c.Rect(x - 1, y + 1, 3, 3, H("2a1a20")).Rect(x + 3, y + 1, 2, 1, H("7fa850")).Rect(x - 6, y + 1, 2, 2, H("7fa850"));
            int[] roof = { 9, 8, 6, 5, 3 };
            for (int k = 0; k < 5; k++) c.Rect(x - 9 + k, y + 6 + k, roof[k] + 2, 2, Ink);
            for (int k = 0; k < 4; k++) c.Rect(x - 8 + k, y + 7 + k, roof[k], 1, H(k % 2 == 0 ? "8f7a6c" : "6e5c54"));
            c.Rect(x - 6, y + 9, 2, 1, H("7fa850"));
        }

        static void Temple(PixelCanvas c, int x, int y)
        {
            c.Rect(x - 9, y, 19, 3, Ink).Rect(x - 8, y + 1, 17, 1, H("a7a1ab")).Rect(x - 7, y + 3, 15, 6, Ink).Rect(x - 6, y + 3, 13, 5, H("b5443c")).Rect(x - 2, y + 3, 5, 5, H("2a1a20"));
            for (int k = 0; k < 8; k++) { int half = 11 - k - (k > 2 ? 1 : 0); c.Rect(x - half, y + 8 + k, half * 2 + 1, 1, Ink); if (k > 0 && k < 7) c.Rect(x - half + 1, y + 8 + k, half * 2 - 1, 1, H(k % 2 == 0 ? "6f8f88" : "4f706c")); }
            c.Rect(x - 1, y + 16, 3, 2, H("e0b04a"));
        }

        static void Torii(PixelCanvas c, int x, int y) =>
            c.Rect(x - 5, y, 3, 10, Ink).Rect(x + 3, y, 3, 10, Ink).Rect(x - 8, y + 9, 17, 4, Ink).Rect(x - 5, y + 5, 11, 3, Ink).Rect(x - 4, y + 1, 1, 9, H("e0483e")).Rect(x + 4, y + 1, 1, 9, H("e0483e")).Rect(x - 7, y + 10, 15, 2, H("e0483e")).Rect(x - 4, y + 6, 9, 1, H("e0483e"));

        static void Tomb(PixelCanvas c, int x, int y) => c.Rect(x - 2, y, 5, 6, Ink).Rect(x - 1, y + 6, 3, 1, Ink).Rect(x - 1, y + 1, 3, 5, H("b0aab8")).Rect(x - 1, y + 4, 1, 2, H("dad6df"));

        static void Compass(PixelCanvas c, int x, int y)
        {
            c.Ellipse(x + 0.5f, y + 0.5f, 17f, 17f, Ink).Ellipse(x + 0.5f, y + 0.5f, 15.8f, 15.8f, H("ead8ac")).Ellipse(x + 0.5f, y + 0.5f, 13f, 13f, H("b98f5a")).Ellipse(x + 0.5f, y + 0.5f, 12f, 12f, H("f3e6c2"));
            for (int k = 0; k < 12; k++)
            {
                int h = (12 - k) / 4;
                c.Rect(x - h, y + k, h + 1, 1, H("d8444a")).Rect(x + 1, y + k, h, 1, H("8f2a34"));       // nord, en rouge
                c.Rect(x - h, y - k, h + 1, 1, H("6a5a66")).Rect(x + 1, y - k, h, 1, H("3b2a36"));
                c.Rect(x + k, y - h, 1, h + 1, H("3b2a36")).Rect(x + k, y + 1, 1, h, H("6a5a66"));
                c.Rect(x - k, y - h, 1, h + 1, H("3b2a36")).Rect(x - k, y + 1, 1, h, H("6a5a66"));
            }
            c.Rect(x, y, 1, 1, H("ffe39a"));
            // La lettre N
            c.Rect(x - 3, y + 19, 7, 9, Ink).Rect(x - 2, y + 20, 1, 7, H("f3e6c2")).Rect(x + 2, y + 20, 1, 7, H("f3e6c2")).Rect(x - 1, y + 24, 1, 2, H("f3e6c2")).Rect(x, y + 22, 1, 2, H("f3e6c2")).Rect(x + 1, y + 21, 1, 2, H("f3e6c2"));
        }
    }
}
