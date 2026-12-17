using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Farming;
using Village.Life;
using Village.Plus;
using Village.Story;

namespace Village.Decor
{
    /// <summary>Marque le décor : on a le droit de construire par-dessus (il s'efface tout seul).</summary>
    public class DecorItem : MonoBehaviour { }

    /// <summary>
    /// Le décor vivant du village. Il s'enrichit à chaque ruine réparée (lanternes, parterres, guirlandes, porte…),
    /// change avec les saisons, et s'efface là où le joueur construit. Rien n'est sauvegardé : tout se recalcule.
    /// </summary>
    public partial class VillageDecor : MonoBehaviour
    {
        class Piece
        {
            public GameObject go;
            public int level;              // nombre de réparations nécessaires
            public RectInt cells;          // cases occupées
            public SpriteRenderer tree, flower;
            public int kind;
        }

        readonly List<Piece> pieces = new List<Piece>();
        int shownLevel = -1, shownSeason = -1;
        float next;
        SpriteRenderer meadow;
        static VillageGame Game => VillageGame.Instance;

        static int Level => StoryManager.State.ruinsRepaired != null ? StoryManager.State.ruinsRepaired.Count : 0;

        void Start()
        {
            var a = VillageArt.MeadowArea;
            meadow = Game.CreateSprite("Prairie du village", VillageArt.Meadow(), new Vector3(a.x, a.y, 0f), transform, -99);
            Layout();
            BuildLands();
            gameObject.AddComponent<VillageCritters>();
            gameObject.AddComponent<CloudShadows>();
            foreach (var h in Harvestable.All) Shade(h);
        }

        /// <summary>Une ombre sous un arbre ou un rocher du village.</summary>
        static void Shade(Harvestable h)
        {
            var sr = h != null ? h.GetComponent<SpriteRenderer>() : null;
            if (sr == null || sr.sprite == null || h.transform.position.x > 100f) return;
            AddShadow(h.transform, Mathf.Clamp(Mathf.RoundToInt(sr.sprite.bounds.size.x), 1, 4));
        }

        public static void AddShadow(Transform parent, int cells, float y = 0.12f)
        {
            var s = Game.CreateSprite("Ombre", VillageArt.Shadow(cells), parent.position + new Vector3(0f, y, 0f), null, -58);
            s.transform.SetParent(parent, true);
        }

        // ------------------------------------------------------------------ Le plan

        Piece Add(string name, Sprite sprite, float x, float y, int level, int w = 1, int h = 1, float solid = 0f, int shadow = 0, int order = 0)
        {
            if (sprite == null) return null;
            var sr = Game.CreateSprite(name, sprite, new Vector3(x, y, 0f), transform, order);
            sr.gameObject.AddComponent<DecorItem>();
            if (solid > 0f) P.Solid(sr.gameObject, solid, 0.35f);
            if (shadow > 0) AddShadow(sr.transform, shadow, 0.08f);
            var p = new Piece { go = sr.gameObject, level = level, cells = new RectInt(Mathf.FloorToInt(x - w / 2f + 0.01f), Mathf.FloorToInt(y), w, h) };
            pieces.Add(p);
            return p;
        }

        static void Light(Piece p, float y, Color color, float radius, float intensity)
        {
            if (p != null) NightLight.Create(p.go.transform, new Vector3(0f, y, 0f), color, radius, intensity);
        }

        void Tree(float x, float y, int level)
        {
            var p = Add("Arbre de la place", PackArt.Load("Decor/GrandArbre0"), x, y, level, 2, 1, 0.8f, 3);
            if (p != null) p.tree = p.go.GetComponent<SpriteRenderer>();
        }

        void Layout()
        {
            var warm = new Color(1f, 0.78f, 0.45f);
            var paper = new Color(1f, 0.62f, 0.36f);

            // ---- Toujours là : jizos, roseaux, bambous, fleurs des champs
            for (int i = 0; i < 4; i++) Add("Jizo", VillageArt.Jizo(), -11.8f, 0.6f + i * 1.15f, 0, 1, 1, 0.5f, 1);
            foreach (var (x, y, v) in new[] { (12.6f, -6.6f, 0), (12.5f, -4.6f, 1), (19.4f, -5.8f, 2), (19.3f, -3.9f, 3), (14.2f, -2.8f, 4), (17.8f, -2.7f, 5) })
                Add("Roseaux", VillageArt.Reeds(v), x, y, 0, 1, 1);
            foreach (var (x, y, v) in new[] { (-15.4f, 3.2f, 0), (-14.2f, 2.1f, 1), (-15.8f, 1.2f, 0), (-14.6f, 0.1f, 1), (14.6f, 9.6f, 1), (15.8f, 8.4f, 0), (14.8f, 7.2f, 1), (15.9f, 6.2f, 0) })
                Add("Bambou", VillageArt.Bamboo(v), x, y, 0, 2, 1, 1.4f, 2);
            var rnd = new System.Random(77);
            for (int i = 0, made = 0; i < 400 && made < 110; i++)
            {
                var at = new Vector2(-24f + (float)rnd.NextDouble() * 48f, -18f + (float)rnd.NextDouble() * 36f);
                if (NearRoad(at)) continue;
                int kind = rnd.Next(6);
                var p = Add("Fleurs des champs", VillageArt.Wildflowers(kind), at.x, at.y, 0);
                p.flower = p.go.GetComponent<SpriteRenderer>();
                p.kind = kind;
                made++;
            }

            // ---- Les grands arbres (cerisiers au printemps, dorés en automne, enneigés en hiver)
            Tree(-6.5f, 1.2f, 0); Tree(6.6f, 0.9f, 0);
            Tree(-3.2f, -13f, 1); Tree(3.2f, -13f, 1);
            Tree(-5.6f, 6.4f, 2); Tree(5.8f, 6.6f, 2);

            // ---- Lanternes de pierre le long du grand chemin, puis des autres rues
            foreach (var (x, y, l) in new[] { (-1.75f, 5.2f, 1), (1.75f, 5.2f, 1), (-1.75f, 8f, 1), (1.75f, 8f, 1), (-1.75f, -9.2f, 1), (1.75f, -9.2f, 1), (-1.75f, -11.6f, 1), (1.75f, -11.6f, 1),
                (-8.4f, 2.4f, 3), (8.4f, 2.4f, 3), (-8.4f, 5.4f, 3), (8.4f, 5.4f, 3), (-9.6f, -3.7f, 4), (10.6f, -3.7f, 4), (9.6f, -8.6f, 4), (-8.8f, -8.8f, 4) })
                Light(Add("Lanterne de pierre", VillageArt.StoneLantern(), x, y, l, 1, 1, 0.6f, 1), 1.15f, warm, 3.2f, 0.95f);

            // ---- Parterres
            foreach (var (x, y, v, l) in new[] { (-7.4f, -3.9f, 0, 2), (8.6f, -3.9f, 1, 2), (-5.4f, -5.9f, 2, 2), (-6.4f, 4.2f, 1, 3), (6.2f, 4.4f, 2, 3), (-14.2f, 6.8f, 0, 5), (12.9f, 5.2f, 1, 5) })
                Add("Parterre", VillageArt.FlowerBed(v), x, y, l, 3, 1);

            // ---- Maison de thé, caisses du marché, bois de la forge, charrette
            Add("Banc et ombrelle", VillageArt.TeaBench(), 4.6f, -8.9f, 3, 3, 1, 2.2f, 3);
            Add("Caisses du marché", VillageArt.Crates(), 9.4f, -5.6f, 4, 2, 1, 1.6f, 2);
            Add("Bois empilé", VillageArt.WoodPile(), -14.4f, -5.2f, 2, 2, 1, 1.6f, 2);
            Add("Charrette fleurie", PackArt.Load("Decor/CharretteFleurs"), -5.2f, -9.1f, 5, 2, 1, 1.2f, 2);
            foreach (float x in new[] { -2.9f, 2.9f }) Add("Bannière", PackArt.Load("Decor/Banniere"), x, -14.4f, 4, 1, 1, 0f, 1);

            // ---- La porte du village, à l'entrée sud
            var gate = Add("Porte du village", VillageArt.Gate(), 0f, -14.7f, 5, 4, 1);
            if (gate != null)
            {
                foreach (float x in new[] { -1.62f, 1.62f })
                {
                    var c = gate.go.AddComponent<BoxCollider2D>();
                    c.size = new Vector2(0.6f, 0.4f);
                    c.offset = new Vector2(x, 0.2f);
                }
                foreach (float x in new[] { -1f, 1f }) NightLight.Create(gate.go.transform, new Vector3(x, 2.1f, 0f), paper, 2.6f, 1f);
            }

            // ---- Guirlandes de lampions
            Garland(-4.5f, 4.5f, -3.75f, 3);
            Garland(-2.8f, 2.8f, 6.5f, 5);
            Garland(-2.8f, 2.8f, -10.5f, 6);
        }

        void Garland(float x0, float x1, float y, int level)
        {
            foreach (float x in new[] { x0, x1 }) Add("Mât", VillageArt.Pole(), x, y, level, 1, 1, 0.3f, 1);
            int w = Mathf.RoundToInt((x1 - x0) * 16f);
            var g = Add("Guirlande", VillageArt.Garland(w), (x0 + x1) / 2f, y + 1.35f, level, 1, 1, 0f, 0, 320);
            g.cells = new RectInt(0, 999, 0, 0); // en l'air : rien ne la gêne
            int n = Mathf.Max(2, w / 48);
            for (int i = 0; i < n; i++)
                NightLight.Create(g.go.transform, new Vector3(((i + 0.5f) / n - 0.5f) * (x1 - x0), 0.7f, 0f), new Color(1f, 0.66f, 0.36f), 2.7f, 0.9f);
        }

        static bool NearRoad(Vector2 p)
        {
            foreach (var r in StoryWorld.Roads) if (p.x > r.xMin - 0.6f && p.x < r.xMax + 0.6f && p.y > r.yMin - 0.8f && p.y < r.yMax + 0.5f) return true;
            var z = StoryWorld.Plaza;
            if (p.x > z.xMin - 1f && p.x < z.xMax + 1f && p.y > z.yMin - 1f && p.y < z.yMax + 1f) return true;
            foreach (var s in StoryWorld.Sites) if (Mathf.Abs(p.x - s.Center.x) < 2.6f && p.y > s.origin.y - 0.8f && p.y < s.origin.y + 3f) return true;
            var w = LifeManager.PondRect;
            return p.x > w.xMin - 0.5f && p.x < w.xMax + 0.5f && p.y > w.yMin - 0.5f && p.y < w.yMax + 0.5f;
        }

        // ------------------------------------------------------------------ Mise à jour

        void Update()
        {
            LookAround();
            if (Time.time < next) return;
            next = Time.time + 0.5f;

            int season = (int)LifeManager.CurrentSeason;
            if (season != shownSeason) { shownSeason = season; Season(season); }

            int level = Level;
            bool grew = shownLevel >= 0 && level == shownLevel + 1;
            shownLevel = level;
            var bm = BuildMode.Instance;
            foreach (var p in pieces)
            {
                bool on = level >= p.level && Free(bm, p.cells);
                if (p.go.activeSelf == on) continue;
                p.go.SetActive(on);
                if (on && grew && p.level > 0) p.go.AddComponent<PopIn>(); // il apparaît en sautillant
            }
        }

        static bool Free(BuildMode bm, RectInt r)
        {
            if (bm == null) return true;
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++)
                    if (!bm.IsFree(BuildingId.Cloture, new Vector2Int(x, y))) return false;
            return true;
        }

        void Season(int s)
        {
            meadow.color = s == 0 ? Color.white : s == 1 ? new Color(1f, 1f, 0.88f) : s == 2 ? new Color(1f, 0.82f, 0.58f) : new Color(0.9f, 0.96f, 1f, 0.75f);
            foreach (var p in pieces)
            {
                if (p.tree != null) p.tree.sprite = PackArt.Load("Decor/GrandArbre" + s) ?? p.tree.sprite;
                // En hiver presque plus de fleurs ; en automne, les teintes chaudes
                if (p.flower != null)
                {
                    p.flower.enabled = s != 3;
                    p.flower.color = s == 2 ? new Color(1f, 0.8f, 0.6f) : Color.white;
                }
            }
        }
    }

    /// <summary>Petit rebond d'apparition.</summary>
    public class PopIn : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime / 0.45f;
            float s = t >= 1f ? 1f : Mathf.Sin(t * Mathf.PI * 0.5f) * (1f + 0.25f * Mathf.Sin(t * Mathf.PI));
            transform.localScale = new Vector3(1f, s, 1f);
            if (t >= 1f) Destroy(this);
        }
        void OnDisable() => transform.localScale = Vector3.one;
    }

    // ====================================================================== Ciel et petites bêtes

    /// <summary>De grandes ombres de nuages glissent sur le village, le jour.</summary>
    public class CloudShadows : MonoBehaviour
    {
        readonly List<SpriteRenderer> clouds = new List<SpriteRenderer>();

        void Start()
        {
            for (int i = 0; i < 8; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Ombre de nuage", VillageArt.CloudShadow(i % 4), Vector3.zero, transform, 440, lit: false);
                sr.transform.localScale = Vector3.one * 1.5f;
                clouds.Add(sr);
            }
        }

        void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            bool on = P.Outside && dark < 0.6f && LifeManager.Today != Weather.Pluie && LifeManager.Today != Weather.Orage;
            for (int i = 0; i < clouds.Count; i++)
            {
                clouds[i].enabled = on;
                if (!on) continue;
                float x = Mathf.Repeat(Time.time * 0.55f + i * 59f, 150f) - 75f;
                clouds[i].transform.position = new Vector3(x, -54f + i * 15f + x * 0.12f, 0f);
                clouds[i].color = new Color(1f, 1f, 1f, 0.11f * (1f - dark / 0.6f));
            }
        }
    }

    /// <summary>La petite vie du village : chats, chien, poules, papillons le jour, lucioles la nuit.</summary>
    public class VillageCritters : MonoBehaviour
    {
        class Flyer { public SpriteRenderer sr; public Vector2 home; public float seed; public int color; public UnityEngine.Rendering.Universal.Light2D light; }
        readonly List<Flyer> butterflies = new List<Flyer>(), fireflies = new List<Flyer>();
        readonly List<(Critter c, int level)> animals = new List<(Critter, int)>();

        void Start()
        {
            var rnd = new System.Random(5);
            for (int i = 0; i < 10; i++)
                butterflies.Add(new Flyer { sr = VillageGame.Instance.CreateSprite("Papillon", VillageArt.Butterfly(i, true), Vector3.zero, transform, 330), home = new Vector2(rnd.Next(-13, 14), rnd.Next(-12, 11)), seed = i * 3.7f, color = i });
            for (int i = 0; i < 16; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Luciole", GameArt.White(), Vector3.zero, transform, 340, lit: false);
                sr.transform.localScale = Vector3.one * 0.45f;
                var l = i % 2 == 0 ? sr.gameObject.AddComponent<UnityEngine.Rendering.Universal.Light2D>() : null;
                if (l != null)
                {
                    l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                    l.color = new Color(0.8f, 1f, 0.45f);
                    l.pointLightOuterRadius = 1.1f;
                }
                fireflies.Add(new Flyer { sr = sr, home = i < 7 ? new Vector2(16f + rnd.Next(-4, 5), -4f + rnd.Next(-3, 4)) : new Vector2(rnd.Next(-15, 16), rnd.Next(-13, 12)), seed = i * 2.3f, light = l });
            }

            Animal("ChatRoux", "le chat roux", "Mrrrou…", new Vector2(-1.2f, -4.4f), 0);
            Animal("ChatBlanc", "le chat blanc", "Miaou !", new Vector2(4.6f, -7.2f), 2);
            Animal("Chien", "le chien du village", "Ouaf ! Il remue la queue.", new Vector2(-6.5f, -1.8f), 3);
            Animal("PouleBlanche", "la poule blanche", "Cot cot cot…", new Vector2(6.8f, 2.6f), 1);
            Animal("PouleBrune", "la poule brune", "Cot… codêêêt !", new Vector2(7.8f, 3.4f), 1);
            Animal("PouleBrune", "la petite poule", "Piou ?", new Vector2(-6.2f, 3.2f), 4);
        }

        void Animal(string sheet, string name, string sound, Vector2 home, int level)
        {
            var image = PackArt.Load("Animaux/" + sheet);
            if (image == null) return;
            var go = new GameObject("Animal : " + name);
            go.transform.SetParent(transform, false);
            go.transform.position = home;
            var c = go.AddComponent<Critter>();
            c.Setup(image.texture, home, sheet.StartsWith("Poule") ? 2f : 4f, sheet.StartsWith("Poule") ? 0.9f : 1.5f);
            P.Prop(go, p => "Caresser " + name, p => { c.Pet(sound); return true; }, 0.4f);
            go.SetActive(false);
            animals.Add((c, level));
        }

        void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            bool outside = P.Outside;
            var season = LifeManager.CurrentSeason;
            bool wet = LifeManager.Today == Weather.Pluie || LifeManager.Today == Weather.Orage;
            float t = Time.time;

            bool day = outside && dark < 0.35f && !wet && season != Season.Hiver;
            foreach (var b in butterflies)
            {
                b.sr.enabled = day;
                if (!day) continue;
                b.sr.transform.position = b.home + new Vector2(Mathf.Sin(t * 0.43f + b.seed) * 2.6f + Mathf.Sin(t * 1.9f + b.seed) * 0.4f, 0.8f + Mathf.Sin(t * 0.61f + b.seed * 2f) * 1.5f + Mathf.Abs(Mathf.Sin(t * 5f + b.seed)) * 0.15f);
                b.sr.sprite = VillageArt.Butterfly(b.color, Mathf.Repeat(t * 7f + b.seed, 1f) < 0.55f);
            }

            bool night = outside && dark > 0.45f && !wet && season != Season.Hiver;
            foreach (var f in fireflies)
            {
                f.sr.enabled = night;
                if (f.light != null) f.light.enabled = night;
                if (!night) continue;
                f.sr.transform.position = f.home + new Vector2(Mathf.Sin(t * 0.31f + f.seed) * 1.8f, 0.6f + Mathf.Sin(t * 0.47f + f.seed * 1.7f) * 1.1f);
                float glow = Mathf.Clamp01(0.5f + 0.7f * Mathf.Sin(t * 1.6f + f.seed * 3f));
                f.sr.color = new Color(0.86f, 1f, 0.5f, glow);
                if (f.light != null) f.light.intensity = glow * 0.8f;
            }

            int level = StoryManager.State.ruinsRepaired != null ? StoryManager.State.ruinsRepaired.Count : 0;
            foreach (var (c, need) in animals)
            {
                bool on = level >= need;
                if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
            }
        }
    }

    /// <summary>Un animal qui se promène près de chez lui, s'arrête, et aime les caresses.</summary>
    public class Critter : MonoBehaviour
    {
        SpriteRenderer sr, heart;
        Sprite[] frames;
        Vector2 home, target;
        float range, speed, wait, heartUntil;
        readonly Collider2D[] hits = new Collider2D[6];

        public void Setup(Texture2D sheet, Vector2 at, float walkRange, float walkSpeed)
        {
            home = target = at;
            range = walkRange;
            speed = walkSpeed;
            frames = new Sprite[2];
            int fw = sheet.width / 2; // deux images côte à côte, de taille différente selon l'animal
            for (int i = 0; i < 2; i++) frames[i] = Sprite.Create(sheet, new Rect(i * fw, 0, fw, sheet.height),new Vector2(0.5f, 0.05f), 16f, 0, SpriteMeshType.FullRect);
            sr = VillageGame.Instance.CreateSprite("Corps", frames[0], at, transform);
            sr.transform.localPosition = Vector3.zero;
            VillageDecor.AddShadow(transform, 1, 0.02f);
            heart = VillageGame.Instance.CreateSprite("Cœur", VillageArt.Heart(), at, transform, 360, lit: false);
            heart.enabled = false;
            wait = Random.Range(0f, 4f);
        }

        public void Pet(string sound)
        {
            heartUntil = Time.time + 1.8f;
            wait = 2.5f;
            target = transform.position;
            AudioManager.Play(Sfx.Pickup);
            P.Toast(sound, 2f);
        }

        bool Blocked(Vector2 p)
        {
            int n = Physics2D.OverlapCircle(p, 0.3f, ContactFilter2D.noFilter, hits);
            for (int i = 0; i < n; i++) if (!hits[i].isTrigger) return true;
            return false;
        }

        void Update()
        {
            float left = heartUntil - Time.time;
            heart.enabled = left > 0f;
            if (left > 0f) heart.transform.localPosition = new Vector3(0f, 1.1f + (1.8f - left) * 0.25f, 0f);

            Vector2 p = transform.position, d = target - p;
            bool moving = d.magnitude > 0.08f;
            if (moving)
            {
                Vector2 step = d.normalized * speed * Time.deltaTime;
                if (Blocked(p + d.normalized * 0.35f)) { target = p; wait = 0.6f; }
                else transform.position = p + step;
                if (Mathf.Abs(d.x) > 0.05f) sr.flipX = d.x < 0f;
            }
            else if ((wait -= Time.deltaTime) <= 0f)
            {
                wait = Random.Range(1.5f, 6f);
                for (int i = 0; i < 6; i++)
                {
                    var to = home + Random.insideUnitCircle * range;
                    if (Blocked(to)) continue;
                    target = to;
                    break;
                }
            }
            sr.sprite = frames[Mathf.FloorToInt(Time.time * (moving ? 6f : 1.2f)) % 2];
        }
    }

    /// <summary>La fumée d'une cheminée : quelqu'un cuisine.</summary>
    public class ChimneySmoke : MonoBehaviour
    {
        public Vector2 from;
        readonly List<SpriteRenderer> puffs = new List<SpriteRenderer>();

        void Start()
        {
            for (int i = 0; i < 4; i++) puffs.Add(VillageGame.Instance.CreateSprite("Fumée", VillageArt.Smoke(), transform.position, transform, 345));
        }

        void Update()
        {
            for (int i = 0; i < puffs.Count; i++)
            {
                float k = Mathf.Repeat(Time.time * 0.16f + i * 0.25f + transform.position.x * 0.3f, 1f);
                puffs[i].transform.localPosition = new Vector3(from.x + k * 0.7f + Mathf.Sin(k * 7f) * 0.1f, from.y + k * 1.9f, 0f);
                puffs[i].transform.localScale = Vector3.one * (0.5f + k * 0.7f);
                puffs[i].color = new Color(1f, 1f, 1f, 0.75f * Mathf.Sin(k * Mathf.PI));
            }
        }
    }
}
