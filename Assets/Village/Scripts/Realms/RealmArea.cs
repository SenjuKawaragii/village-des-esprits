using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Player;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;

namespace Village.Realms
{
    /// <summary>
    /// Une zone du monde des esprits, construite à l'écart du village (même scène) :
    /// un sol en tuiles du pack, des murs invisibles tout autour et du décor au hasard.
    /// Détruire l'objet "root" efface toute la zone.
    /// </summary>
    public class RealmArea
    {
        public Transform root;
        public Vector2 origin;   // coin en bas à gauche
        public int width, height; // en cases
        public Rect Bounds => new Rect(origin.x, origin.y, width, height);
        public Vector2 Center => origin + new Vector2(width / 2f, height / 2f);

        readonly List<Vector2> occupied = new List<Vector2>();

        public RealmArea(string name, Vector2 origin, int width, int height, string groundTile, Color fallbackGround)
        {
            this.origin = origin;
            this.width = width;
            this.height = height;
            root = new GameObject(name).transform;
            BuildGround(groundTile, fallbackGround);
            BuildWalls();
        }

        /// <summary>Une zone dont le sol est déjà peint (RealmArt). edge = épaisseur du bord où l'on ne marche pas.</summary>
        public RealmArea(string name, Vector2 origin, Sprite ground, int width, int height, float edge = 0f)
        {
            this.origin = origin;
            this.width = width;
            this.height = height;
            root = new GameObject(name).transform;
            VillageGame.Instance.CreateSprite("Sol", ground, origin, root, -1000).spriteSortPoint = SpriteSortPoint.Center;
            BuildWalls();
            if (edge <= 0f) return;
            Wall(new Rect(0f, 0f, width, edge * 0.8f));
            Wall(new Rect(0f, height - edge - 0.4f, width, edge + 0.4f));
            Wall(new Rect(0f, 0f, edge, height));
            Wall(new Rect(width - edge, 0f, edge, height));
        }

        /// <summary>Un mur invisible (en cases, à partir du coin de la zone).</summary>
        public void Wall(Rect r)
        {
            var go = new GameObject("Mur");
            go.transform.SetParent(root, false);
            go.transform.position = origin + r.center;
            go.AddComponent<BoxCollider2D>().size = r.size;
        }

        /// <summary>Pose un décor solide, large de « width » cases au pied.</summary>
        public SpriteRenderer Place(Sprite sprite, Vector2 at, float width)
        {
            Reserve(at);
            var sr = VillageGame.Instance.CreateSprite(sprite.name, sprite, at, root);
            P.Solid(sr.gameObject, width, 0.45f);
            return sr;
        }

        /// <summary>Un bâtiment : on ne passe pas derrière.</summary>
        public void PlaceSolid(Sprite sprite, Vector2 at, float width, float depth)
        {
            var sr = VillageGame.Instance.CreateSprite(sprite.name, sprite, at, root);
            P.Solid(sr.gameObject, width, depth);
            for (float x = -width / 2f; x <= width / 2f; x += 1.5f) Reserve(at + new Vector2(x, depth / 2f));
        }

        /// <summary>Un décor qu'on ne peut pas toucher (au sol, ou une enseigne).</summary>
        public SpriteRenderer Flat(Sprite sprite, Vector2 at, int order = -60) => VillageGame.Instance.CreateSprite(sprite.name, sprite, at, root, order, lit: order < 0);

        public void Glow(Vector2 at, Color color, float radius)
        {
            var go = new GameObject("Lueur");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.intensity = 0.75f;
        }

        /// <summary>Un grand portail du carrefour.</summary>
        public void AddGate(Vector2 at, string label, string dark, string mid, string light, Func<PlayerInteractor, bool> onUse)
        {
            Reserve(at);
            var sr = VillageGame.Instance.CreateSprite("Portail " + label, RealmArt.Arch(dark, mid, light), at, root);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.8f, 1.6f);
            col.offset = new Vector2(0f, 0.5f);
            var p = sr.gameObject.AddComponent<RealmPortal>();
            p.label = label;
            p.onUse = onUse;
            p.color = PixelCanvas.Hex(mid);
            p.height = 1.8f;
        }

        /// <summary>Un filon à récolter une fois par jour (at = null : au hasard, dans la nature).</summary>
        public void AddNode(int kind, ItemId drop, string id, Vector2? at)
        {
            Vector2 p = at ?? Vector2.zero;
            if (at == null)
            {
                bool ok = false;
                var rnd = new System.Random(P.Hash(id + LifeManager.Day));
                for (int i = 0; i < 60 && !ok; i++)
                {
                    p = origin + new Vector2((float)rnd.NextDouble() * width, 4f + (float)rnd.NextDouble() * (height - 8f));
                    ok = IsFree(p, 1.7f);
                }
                if (!ok) return;
            }
            var sr = Place(RealmArt.Node(kind, true), p, 1.3f);
            var n = sr.gameObject.AddComponent<RealmNode>();
            n.kind = kind;
            n.drop = drop;
            n.id = id;
        }

        public void AddCar(int kind, float y, int side)
        {
            var sr = VillageGame.Instance.CreateSprite("Voiture volante", RealmArt.Car(kind), new Vector2(origin.x + UnityEngine.Random.value * width, y), root, 0, lit: false);
            sr.flipX = side < 0;
            var c = sr.gameObject.AddComponent<RealmTraffic>();
            c.speed = side * UnityEngine.Random.Range(3f, 5.5f);
            c.from = origin.x - 3f;
            c.to = origin.x + width + 3f;
            c.y = y;
        }

        /// <summary>Un petit poisson qui traverse le monde de la mer.</summary>
        public void AddFish(int kind, float y, int side)
        {
            var sr = VillageGame.Instance.CreateSprite("Poisson", SeaArt.Fish(kind), new Vector2(origin.x + UnityEngine.Random.value * width, y), root, 320);
            sr.flipX = side < 0;
            var c = sr.gameObject.AddComponent<RealmTraffic>();
            c.speed = side * UnityEngine.Random.Range(0.9f, 2.2f);
            c.from = origin.x - 2f;
            c.to = origin.x + width + 2f;
            c.y = y;
        }

        public void AddDrone(Vector2 at)
        {
            var sr = VillageGame.Instance.CreateSprite("Drone", RealmArt.Drone(0), at, root, 320, lit: false);
            var c = sr.gameObject.AddComponent<RealmTraffic>();
            c.drone = true;
            c.home = at;
            c.speed = UnityEngine.Random.Range(0.5f, 0.9f);
        }

        public void Destroy()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
            root = null;
        }

        // ------------------------------------------------------------------ Sol et murs

        void BuildGround(string tilePath, Color fallback)
        {
            var tile = PackArt.Load("Sols/" + tilePath);
            int tw = width * 16, th = height * 16;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Sol " + tilePath };
            var px = new Color[tw * th];
            Color[] t = null;
            if (tile != null && tile.texture.isReadable)
            {
                var r = tile.textureRect;
                t = tile.texture.GetPixels((int)r.x, (int)r.y, 16, 16);
            }
            var rnd = new System.Random(tilePath.GetHashCode());
            for (int cy = 0; cy < height; cy++)
                for (int cx = 0; cx < width; cx++)
                {
                    // légère variation de teinte d'une case à l'autre, pour que le sol ne fasse pas "papier peint"
                    float shade = 0.94f + (float)rnd.NextDouble() * 0.08f;
                    bool flip = rnd.Next(2) == 0;
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            Color c = t != null ? t[y * 16 + (flip ? 15 - x : x)] : fallback;
                            if (c.a < 0.5f) c = fallback;
                            px[(cy * 16 + y) * tw + cx * 16 + x] = new Color(c.r * shade, c.g * shade, c.b * shade, 1f);
                        }
                }
            tex.SetPixels(px);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
            var sr = VillageGame.Instance.CreateSprite("Sol", sprite, origin, root, -1000);
            sr.spriteSortPoint = SpriteSortPoint.Center;
        }

        void BuildWalls()
        {
            var go = new GameObject("Murs");
            go.transform.SetParent(root, false);
            go.transform.position = origin;
            void Wall(float x, float y, float w, float h)
            {
                var b = go.AddComponent<BoxCollider2D>();
                b.offset = new Vector2(x, y);
                b.size = new Vector2(w, h);
            }
            Wall(width / 2f, -0.5f, width + 2f, 1f);
            Wall(width / 2f, height + 0.2f, width + 2f, 1f);
            Wall(-0.5f, height / 2f, 1f, height + 2f);
            Wall(width + 0.5f, height / 2f, 1f, height + 2f);
        }

        // ------------------------------------------------------------------ Décor

        /// <summary>Réserve un endroit (portail, point d'arrivée…) pour que le décor ne s'y pose pas.</summary>
        public void Reserve(Vector2 p) => occupied.Add(p);
        /// <summary>Les endroits où rien ne doit apparaître (la lave).</summary>
        public Func<Vector2, bool> avoid;

        public bool IsFree(Vector2 p, float radius)
        {
            if (p.x < origin.x + 1.5f || p.y < origin.y + 1.5f || p.x > origin.x + width - 1.5f || p.y > origin.y + height - 2f) return false;
            foreach (var o in occupied) if (Vector2.Distance(o, p) < radius) return false;
            return true;
        }

        /// <summary>Pose du décor au hasard (arbres, rochers…). solid = on ne peut pas traverser.</summary>
        public void Scatter(Sprite sprite, int count, bool solid, float footprint = 0.6f, int seed = 0)
        {
            if (sprite == null) return;
            var rnd = new System.Random(seed != 0 ? seed : Environment.TickCount);
            for (int i = 0, tries = 0; i < count && tries < count * 20; tries++)
            {
                var p = origin + new Vector2((float)rnd.NextDouble() * width, (float)rnd.NextDouble() * height);
                p = new Vector2(Mathf.Floor(p.x) + 0.5f, Mathf.Floor(p.y));
                if (!IsFree(p, solid ? 2.2f : 1.2f)) continue;
                occupied.Add(p);
                i++;
                var sr = VillageGame.Instance.CreateSprite(sprite.name, sprite, p, root);
                if (!solid) { sr.sortingOrder = -500; continue; }
                var col = sr.gameObject.AddComponent<CapsuleCollider2D>();
                col.direction = CapsuleDirection2D.Horizontal;
                float w = Mathf.Max(0.6f, sprite.rect.width / 16f * footprint);
                col.size = new Vector2(w, 0.45f);
                col.offset = new Vector2(0f, 0.22f);
            }
        }

        /// <summary>Un endroit libre au hasard, loin d'un point donné.</summary>
        public bool RandomSpot(Vector2 awayFrom, float minDist, out Vector2 p)
        {
            for (int i = 0; i < 30; i++)
            {
                p = origin + new Vector2(UnityEngine.Random.Range(2f, width - 2f), UnityEngine.Random.Range(2f, height - 2f));
                if (Vector2.Distance(p, awayFrom) < minDist || (avoid != null && avoid(p))) continue;
                if (Physics2D.OverlapCircle(p + new Vector2(0f, 0.2f), 0.4f) != null) continue;
                return true;
            }
            p = default;
            return false;
        }

        // ------------------------------------------------------------------ Portails et coffres

        public RealmPortal AddPortal(Vector2 pos, string label, Color color, Func<PlayerInteractor, bool> onUse)
        {
            Reserve(pos);
            var sr = VillageGame.Instance.CreateSprite("Portail " + label, PortalSprite(color), pos, root);
            var col = sr.gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.7f;
            col.offset = new Vector2(0f, 1f);
            var p = sr.gameObject.AddComponent<RealmPortal>();
            p.label = label;
            p.onUse = onUse;
            p.color = color;
            return p;
        }

        public RealmChest AddChest(Vector2 pos, Action<PlayerInteractor> onOpen)
        {
            Reserve(pos);
            var sprite = PackArt.Load("Decor/Coffre") ?? GameArt.Building(BuildingId.Cloture);
            var sr = VillageGame.Instance.CreateSprite("Coffre", sprite, pos, root);
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.5f);
            col.offset = new Vector2(0f, 0.25f);
            var chest = sr.gameObject.AddComponent<RealmChest>();
            chest.onOpen = onOpen;
            return chest;
        }

        static readonly Dictionary<Color, Sprite> portalSprites = new Dictionary<Color, Sprite>();

        /// <summary>Un portail : un anneau de pierre avec un tourbillon de couleur (dessiné par le jeu).</summary>
        static Sprite PortalSprite(Color color)
        {
            if (portalSprites.TryGetValue(color, out var s) && s != null) return s;
            var c = new PixelCanvas(24, 32);
            Color32 stone = PixelCanvas.Hex("6f6a7d"), stoneLight = PixelCanvas.Hex("9c97ab"), stoneDark = PixelCanvas.Hex("45404f");
            Color32 inner = color, light = Color.Lerp(color, Color.white, 0.55f), deep = Color.Lerp(color, Color.black, 0.45f);
            c.Ellipse(12f, 15f, 11f, 14f, stone);
            c.Ellipse(11f, 17f, 9f, 12f, stoneLight);
            c.Ellipse(12f, 15f, 8f, 11f, deep);
            c.Ellipse(12f, 15f, 6.5f, 9.5f, inner);
            c.Ellipse(11f, 16f, 4f, 6f, light);
            c.Ellipse(12f, 15f, 1.8f, 2.8f, new Color32(255, 255, 255, 255));
            c.Rect(3, 0, 18, 2, stoneDark).Rect(4, 2, 16, 1, stone);
            s = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Portail", new Vector2(0.5f, 0f));
            portalSprites[color] = s;
            return s;
        }
    }

    /// <summary>Un portail : bouton d'action pour l'utiliser. Il brille et pulse doucement.</summary>
    public class RealmPortal : MonoBehaviour, IInteractable
    {
        public string label;
        public Color color;
        public float height = 1f;
        public Func<PlayerInteractor, bool> onUse;
        Light2D glow;

        void Start()
        {
            var g = new GameObject("Lueur");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, height, 0f);
            glow = g.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = color;
            glow.pointLightOuterRadius = 3f;
            glow.intensity = 1f;
        }

        void Update()
        {
            if (glow != null) glow.intensity = 0.8f + 0.3f * Mathf.Sin(Time.time * 3f);
        }

        public string Hint(PlayerInteractor p) => label;
        public bool Interact(PlayerInteractor p) => onUse != null && onUse(p);
    }

    /// <summary>Un filon : glace éternelle, fer céleste, circuits ou cellules. Trois coups, une fois par jour.</summary>
    public class RealmNode : MonoBehaviour, IInteractable
    {
        public int kind;
        public ItemId drop;
        public string id;
        int hits;
        static readonly HashSet<string> taken = new HashSet<string>();
        string Key => $"{id}_{LifeManager.Day}";
        /// <summary>Une autre partie est chargée : tous les filons sont pleins.</summary>
        public static void Reset() => taken.Clear();
        bool Empty => taken.Contains(Key);

        void Start() { if (Empty) GetComponent<SpriteRenderer>().sprite = RealmArt.Node(kind, false); }

        public string Hint(PlayerInteractor p) => Empty ? null : $"Récolter : {ItemDatabase.Name(drop)}";

        public bool Interact(PlayerInteractor p)
        {
            if (Empty) { P.Toast("Il n'y a plus rien aujourd'hui. Reviens demain !"); return false; }
            hits++;
            AudioManager.Play(Sfx.Stone);
            Color c = kind == 0 ? new Color(0.7f, 0.92f, 1f) : kind == 1 ? new Color(1f, 0.85f, 0.45f) : kind == 2 ? new Color(0.35f, 0.95f, 1f) : kind == 4 ? new Color(0.95f, 0.9f, 1f) : kind == 5 ? new Color(1f, 0.4f, 0.4f) : kind == 6 ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.45f, 0.8f);
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.7f), new[] { c, Color.white }, 10, 4.5f, 0.5f, 5f);
            if (hits < 3) return true;
            taken.Add(Key);
            GetComponent<SpriteRenderer>().sprite = RealmArt.Node(kind, false);
            int n = UnityEngine.Random.Range(2, 4);
            if (UnityEngine.Random.value < 0.15f * Skills.Rank(Skill.Recolte)) n++;
            P.Give(drop, n);
            Skills.AddXp(2);
            AudioManager.Play(Sfx.Pickup);
            P.Toast($"+{n} {ItemDatabase.Name(drop)}", 2f);
            return true;
        }
    }

    /// <summary>La source chaude de la montagne : on entre dans l'eau, et les cœurs reviennent.</summary>
    public class HotSpring : MonoBehaviour
    {
        float next;

        void Update()
        {
            if (Time.time < next || P.Player == null) return;
            next = Time.time + 0.6f;
            Vector2 at = transform.position;
            Sparkles.Burst(at + new Vector2(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-0.3f, 0.6f)), new[] { new Color(1f, 1f, 1f, 0.7f) }, 2, 0.6f, 1.6f, -1f);
            Vector2 d = (Vector2)P.Player.transform.position - at;
            var h = P.Player.GetComponent<PlayerHealth>();
            if (Mathf.Abs(d.x) > 1.5f || Mathf.Abs(d.y) > 0.8f || h == null || h.IsFull) return;
            h.Heal(1);
            if (h.IsFull) P.Toast("Aaah… Tous tes cœurs sont revenus.");
        }
    }

    /// <summary>Les voitures qui filent dans les rues, et les drones qui tournent au-dessus des toits.</summary>
    public class RealmTraffic : MonoBehaviour
    {
        public float speed, from, to, y;
        public bool drone;
        public Vector2 home;
        float t;
        SpriteRenderer sr;

        void Start() { sr = GetComponent<SpriteRenderer>(); t = UnityEngine.Random.value * 20f; }

        void Update()
        {
            t += Time.deltaTime;
            if (drone)
            {
                transform.position = home + new Vector2(Mathf.Sin(t * speed) * 5f, Mathf.Sin(t * speed * 1.7f) * 2f);
                sr.sprite = RealmArt.Drone(Mathf.FloorToInt(t * 14f) % 2);
                return;
            }
            float x = transform.position.x + speed * Time.deltaTime;
            if (speed > 0f && x > to) x = from;
            else if (speed < 0f && x < from) x = to;
            transform.position = new Vector3(x, y + 0.06f * Mathf.Sin(t * 5f), 0f);
        }
    }

    /// <summary>Une enseigne au néon : elle grésille de temps en temps.</summary>
    public class NeonBlink : MonoBehaviour
    {
        SpriteRenderer sr;
        float until, next;

        void Start() { sr = GetComponent<SpriteRenderer>(); next = Time.time + UnityEngine.Random.Range(1f, 5f); }

        void Update()
        {
            if (Time.time > next) { until = Time.time + 0.35f; next = Time.time + UnityEngine.Random.Range(2f, 7f); }
            sr.color = new Color(1f, 1f, 1f, Time.time < until && Mathf.FloorToInt(Time.time * 22f) % 2 == 0 ? 0.35f : 1f);
        }
    }

    /// <summary>La neige de la montagne, la pluie bleue de la ville, ou les bulles de la mer, autour de la caméra.</summary>
    public class RealmWeather : MonoBehaviour
    {
        public bool city, sea, ash;
        readonly List<SpriteRenderer> drops = new List<SpriteRenderer>();
        readonly List<Vector2> speeds = new List<Vector2>();
        Camera cam;

        void Start()
        {
            cam = Camera.main;
            for (int i = 0; i < (sea ? 34 : city ? 46 : 60); i++)
            {
                drops.Add(VillageGame.Instance.CreateSprite("Flocon", sea ? SeaArt.Bubble(3 + i % 4) : RealmArt.Flake(city), Vector2.zero, transform, 430, lit: false));
                speeds.Add(sea ? new Vector2(UnityEngine.Random.Range(-0.1f, 0.1f), UnityEngine.Random.Range(0.5f, 1.6f)) : city ? new Vector2(-0.6f, UnityEngine.Random.Range(-11f, -8f)) : new Vector2(UnityEngine.Random.Range(-0.9f, -0.2f), UnityEngine.Random.Range(-2.2f, -1f)));
                if (ash)
                {
                    bool ember = i % 4 == 0; // une braise monte, la cendre tombe
                    drops[i].color = ember ? new Color(1f, 0.55f, 0.2f) : new Color(0.62f, 0.56f, 0.56f, 0.8f);
                    if (ember) speeds[i] = new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(0.8f, 1.8f));
                }
                if (cam != null) drops[i].transform.position = (Vector2)cam.transform.position + new Vector2(UnityEngine.Random.Range(-12f, 12f), UnityEngine.Random.Range(-8f, 8f));
            }
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float h = cam.orthographicSize + 1f, w = h * cam.aspect + 1f;
            Vector2 c = cam.transform.position;
            for (int i = 0; i < drops.Count; i++)
            {
                Vector2 p = (Vector2)drops[i].transform.position + speeds[i] * Time.deltaTime;
                if (!city) p.x += Mathf.Sin(Time.time * 1.3f + i) * 0.4f * Time.deltaTime;
                // Ce qui sort de l'écran rentre de l'autre côté
                p.x = c.x - w + Mathf.Repeat(p.x - c.x + w, w * 2f);
                p.y = c.y - h + Mathf.Repeat(p.y - c.y + h, h * 2f);
                drops[i].transform.position = p;
            }
        }
    }

    /// <summary>Le coffre d'un grand ennemi.</summary>
    public class RealmChest : MonoBehaviour, IInteractable
    {
        public Action<PlayerInteractor> onOpen;
        bool opened;

        public string Hint(PlayerInteractor p) => opened ? null : "Ouvrir le coffre";

        public bool Interact(PlayerInteractor p)
        {
            if (opened) return false;
            opened = true;
            onOpen?.Invoke(p);
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = new Color(0.6f, 0.6f, 0.6f);
            return true;
        }
    }
}
