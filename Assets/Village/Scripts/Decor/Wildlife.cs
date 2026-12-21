using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Farming;
using Village.Life;
using Village.Plus;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// Les animaux sauvages : autour du joueur, selon le paysage (lapins dans la prairie, crabes sur la plage, chèvres en montagne…).
    /// Ils se promènent, certains s'enfuient quand on arrive (puis se calment), et on peut les caresser.
    /// Chaque nouvelle espèce va dans le carnet des animaux (Journal → Carnet).
    /// Au-dessus des prairies fleuries, des papillons. Rien n'est envoyé en coop : chacun voit ses animaux.
    /// </summary>
    public class Wildlife : MonoBehaviour
    {
        static Wildlife instance;
        static PlusState S => P.S;

        const int MaxAnimals = 7, Butterflies = 3;
        const float Spawn = 13f, Gone = 34f;

        readonly List<WildAnimal> animals = new List<WildAnimal>();
        static readonly List<Vector2> meadows = new List<Vector2>();
        readonly Dictionary<Vector2, SpriteRenderer[]> flying = new Dictionary<Vector2, SpriteRenderer[]>();
        float next;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>Une prairie fleurie vient de pousser (Nature) : des papillons viendront.</summary>
        public static void Meadow(Vector2 at)
        {
            if (meadows.Contains(at)) return;
            meadows.Add(at);
            if (meadows.Count > 600) meadows.RemoveAt(0);
        }

        // ------------------------------------------------------------------ Qui vit où

        static readonly int[] Skittish = { 0, 1, 3, 5, 8, 13 };
        static readonly int[] Nocturnal = { 2, 6, 11, 12 };

        public static int[] Who(Paysage l)
        {
            switch (l)
            {
                case Paysage.Village: return new[] { 0, 3, 11, 4 };
                case Paysage.Cote: return new[] { 7, 7, 5 };
                case Paysage.Erables: return new[] { 0, 1, 3, 2 };
                case Paysage.Neiges: return new[] { 8, 8, 1 };
                case Paysage.Champignons: return new[] { 11, 2, 6 };
                case Paysage.Marais: return new[] { 4, 5, 6 };
                case Paysage.Jungle: return new[] { 10, 6, 12 };
                case Paysage.Desert: return new[] { 9, 9 };
                case Paysage.Cendres: return new[] { 9 };
                case Paysage.Taiga: return new[] { 1, 3, 8 };
                case Paysage.Savane: return new[] { 9, 12, 0 };
                case Paysage.Mangrove: return new[] { 7, 6, 4 };
                case Paysage.Montagnes: return new[] { 13, 13, 8 };
                case Paysage.Glacier: return new[] { 8 };
                case Paysage.Prairie: return new[] { 0, 1, 11, 5 };
                case Paysage.Bambous: return new[] { 2, 12, 10 };
                case Paysage.Cerisiers: return new[] { 0, 3, 5 };
                case Paysage.Canyon: return new[] { 9, 13 };
                default: return new[] { 0 };
            }
        }

        static readonly string[] Sounds =
        {
            "Le lapin remue le nez. Il a l'air d'accord.", "La biche te regarde avec ses grands yeux, puis baisse la tête.",
            "Le tanuki se met sur le dos. Il espère un gâteau.", "L'écureuil te présente une noisette… puis la garde.",
            "Coin ! Le canard n'a jamais été aussi content.", "La grue fait une petite révérence.", "Croâ. La grenouille cligne des yeux, très lentement.",
            "Le crabe lève une pince pour dire bonjour. Ou pour pincer. On ne sait pas.", "Le lièvre des neiges est tout chaud sous ta main.",
            "Le lézard ne bouge pas. Il fait semblant d'être une pierre.", "Le macaque te cherche des poux. C'est gentil.",
            "Le hérisson se met en boule, puis rouvre un œil.", "Le sanglier grogne… et se frotte contre ta jambe.", "La chèvre essaie de manger ta manche.",
        };

        // ------------------------------------------------------------------ Le carnet

        public static int Seen => S != null && S.animalsSeen != null ? S.animalsSeen.Count : 0;

        static void Meet(int kind)
        {
            if (S == null || S.animalsSeen == null || S.animalsSeen.Contains(kind)) return;
            S.animalsSeen.Add(kind);
            Skills.AddXp(10);
            P.Toast($"Nouvel animal dans ton carnet : {WildlifeArt.Names[kind]} ({Seen}/{WildlifeArt.Count})", 4f);
            if (Seen == WildlifeArt.Count) { P.Inv.AddCoins(300); P.Toast("Le carnet des animaux est complet ! +300 pièces", 5f); }
        }

        static string Where(int kind)
        {
            var places = new List<string>();
            foreach (Paysage l in System.Enum.GetValues(typeof(Paysage)))
                if (System.Array.IndexOf(Who(l), kind) >= 0)
                    places.Add(l == Paysage.Village ? "les terres du village" : BiomeMap.PaysageNames[(int)l].ToLower());
            return string.Join(", ", places);
        }

        public static void OpenCarnet()
        {
            var e = new List<ShopUI.Entry>
            {
                new ShopUI.Entry
                {
                    icon = GreatArt.EclipseIcon(),
                    label = () => "<b>L'album des merveilles</b>\n<size=18>Yokai chatoyants, animaux dorés, chasse au trésor, chroniques…</size>",
                    onClick = () => { ShopUI.Instance?.Close(); GreatEvents.OpenAlbum(); },
                },
            };
            for (int i = 0; i < WildlifeArt.Count; i++)
            {
                int k = i;
                bool met = S != null && S.animalsSeen.Contains(k);
                bool night = System.Array.IndexOf(Nocturnal, k) >= 0;
                e.Add(new ShopUI.Entry
                {
                    icon = met ? WildlifeArt.Frame(k, 0) : null,
                    label = () => met
                        ? $"<b>{WildlifeArt.Names[k]}</b>\n<size=18>Vit dans : {Where(k)}{(night ? "  ·  sort aussi la nuit" : "")}</size>"
                        : $"<b>? ? ?</b>\n<size=18>Pas encore vu. Indice : {Where(k)}</size>",
                    onClick = () => { },
                });
            }
            ShopUI.Instance?.Open($"Carnet des animaux ({Seen}/{WildlifeArt.Count})", e);
        }

        // ------------------------------------------------------------------ Faire vivre

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1.2f;
            var player = P.Player;
            bool outside = player != null && P.Started && P.Outside;
            Vector2 me = player != null ? (Vector2)player.transform.position : Vector2.zero;

            // Ceux qui sont trop loin rentrent chez eux
            for (int i = animals.Count - 1; i >= 0; i--)
            {
                var a = animals[i];
                if (a == null) { animals.RemoveAt(i); continue; }
                if (!outside || Vector2.Distance(a.transform.position, me) > Gone) { Destroy(a.gameObject); animals.RemoveAt(i); }
            }
            if (!outside) { ClearButterflies(); return; }

            // De nouveaux arrivent, hors de l'écran (moins la nuit, et pas au cœur du village)
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            bool night = dark > 0.45f;
            int max = night ? 3 : MaxAnimals;
            if (animals.Count < max && Mathf.Max(Mathf.Abs(me.x), Mathf.Abs(me.y)) > 14f) TrySpawn(me, night);

            Butterfly(me, night);
        }

        void TrySpawn(Vector2 me, bool night)
        {
            for (int t = 0; t < 4; t++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var p = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(Spawn, Spawn + 6f);
                if (Mathf.Abs(p.x) > BigMap.Half - 3f || Mathf.Abs(p.y) > BigMap.Half - 3f) continue;
                if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < 16f) continue; // pas dans les rues du village
                if (BiomeMap.Blocked(p) || Physics2D.OverlapCircle(p, 0.5f) != null) continue;
                var who = Who(BiomeMap.PaysageAt(p));
                if (night)
                {
                    var list = new List<int>();
                    foreach (int k in who) if (System.Array.IndexOf(Nocturnal, k) >= 0) list.Add(k);
                    if (list.Count == 0) return;
                    who = list.ToArray();
                }
                int kind = who[Random.Range(0, who.Length)];
                if ((kind == 4 || kind == 6) && !NearWater(p)) kind = who[0]; // les canards et les grenouilles restent près de l'eau
                animals.Add(WildAnimal.Create(kind, p, transform));
                return;
            }
        }

        static bool NearWater(Vector2 p)
        {
            if (BigMap.Lake.Contains(Vector2Int.RoundToInt(p)) || Vector2.Distance(p, BigMap.Lake.center) < 14f) return true;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                if (BiomeMap.Wet(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 5f)) return true;
            }
            return false;
        }

        /// <summary>Appelé par un animal tout proche du joueur.</summary>
        public static void Near(int kind) => Meet(kind);

        public static void Petted(int kind) => P.Toast(Sounds[Mathf.Clamp(kind, 0, Sounds.Length - 1)], 3f);

        // ------------------------------------------------------------------ Les papillons des prairies

        void Butterfly(Vector2 me, bool night)
        {
            var season = LifeManager.CurrentSeason;
            bool on = !night && season != Season.Hiver && LifeManager.Today != Weather.Pluie && LifeManager.Today != Weather.Orage;
            var keep = new List<Vector2>();
            if (on) foreach (var m in meadows) if (Vector2.Distance(m, me) < 24f) keep.Add(m);
            var drop = new List<Vector2>();
            foreach (var kv in flying) if (!keep.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var d in drop) { foreach (var sr in flying[d]) if (sr != null) Destroy(sr.gameObject); flying.Remove(d); }
            foreach (var m in keep)
            {
                if (flying.ContainsKey(m)) continue;
                var list = new SpriteRenderer[Butterflies];
                for (int i = 0; i < Butterflies; i++)
                {
                    list[i] = P.Game.CreateSprite("Papillon", VillageArt.Butterfly(i + (int)Mathf.Abs(m.x), true), m, transform, 330);
                    list[i].gameObject.AddComponent<Flutter>().Set(m, i * 2.1f + m.y, (i + (int)Mathf.Abs(m.x)) % 10);
                }
                flying[m] = list;
            }
        }

        void ClearButterflies()
        {
            foreach (var kv in flying) foreach (var sr in kv.Value) if (sr != null) Destroy(sr.gameObject);
            flying.Clear();
        }
    }

    /// <summary>Un papillon qui tourne au-dessus de sa prairie.</summary>
    public class Flutter : MonoBehaviour
    {
        Vector2 home;
        float seed;
        int color;
        SpriteRenderer sr;

        public void Set(Vector2 at, float s, int c) { home = at; seed = s; color = c; sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            float t = Time.time;
            transform.position = home + new Vector2(Mathf.Sin(t * 0.43f + seed) * 3f + Mathf.Sin(t * 1.9f + seed) * 0.4f, 0.8f + Mathf.Sin(t * 0.61f + seed * 2f) * 1.6f);
            if (sr != null) sr.sprite = VillageArt.Butterfly(color, Mathf.Repeat(t * 7f + seed, 1f) < 0.55f);
        }
    }

    /// <summary>Un animal sauvage : il flâne, s'enfuit parfois quand on arrive (une fois, puis il se calme), et aime les caresses.</summary>
    public class WildAnimal : MonoBehaviour
    {
        public int kind;
        SpriteRenderer sr, heart;
        Vector2 home, target;
        float wait, heartUntil, fleeUntil, speed;
        bool skittish, fled, met;
        readonly Collider2D[] hits = new Collider2D[6];

        public static WildAnimal Create(int kind, Vector2 at, Transform parent)
        {
            var go = new GameObject("Animal sauvage : " + WildlifeArt.Names[kind]);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var a = go.AddComponent<WildAnimal>();
            a.kind = kind;
            a.home = a.target = at;
            a.skittish = System.Array.IndexOf(new[] { 0, 1, 3, 5, 8, 13 }, kind) >= 0;
            a.speed = kind == 9 || kind == 3 ? 2.2f : kind == 6 || kind == 11 || kind == 7 ? 0.9f : 1.4f;
            a.sr = P.Game.CreateSprite("Corps", WildlifeArt.Frame(kind, 0), at, go.transform);
            a.sr.transform.localPosition = Vector3.zero;
            VillageDecor.AddShadow(go.transform, 1, 0.02f);
            a.heart = P.Game.CreateSprite("Cœur", VillageArt.Heart(), at, go.transform, 360, lit: false);
            a.heart.enabled = false;
            a.wait = Random.Range(0.5f, 3f);
            P.Prop(go, p => $"Caresser : {WildlifeArt.Names[kind].ToLower()}", p => { a.Pet(); return true; }, 0.5f);
            return a;
        }

        void Pet()
        {
            heartUntil = Time.time + 1.8f;
            wait = 3f;
            fleeUntil = 0f;
            fled = true; // apprivoisé : il ne s'enfuit plus
            target = transform.position;
            AudioManager.Play(Sfx.Pickup);
            Wildlife.Petted(kind);
        }

        bool Blocked(Vector2 p)
        {
            if (BiomeMap.Blocked(p)) return true;
            int n = Physics2D.OverlapCircle(p, 0.3f, ContactFilter2D.noFilter, hits);
            for (int i = 0; i < n; i++) if (!hits[i].isTrigger && hits[i].transform != transform && !hits[i].transform.IsChildOf(transform)) return true;
            return false;
        }

        void Update()
        {
            float left = heartUntil - Time.time;
            heart.enabled = left > 0f;
            if (left > 0f) heart.transform.localPosition = new Vector3(0f, 1.2f + (1.8f - left) * 0.25f, 0f);

            var player = P.Player;
            Vector2 p = transform.position;
            if (player != null)
            {
                Vector2 me = player.transform.position;
                float d = Vector2.Distance(p, me);
                if (!met && d < 7f) { met = true; Wildlife.Near(kind); }
                // On arrive : un animal craintif s'enfuit (une fois sur deux), puis il se calme
                if (skittish && !fled && d < 2.6f)
                {
                    fled = true;
                    if (Random.value < 0.55f)
                    {
                        var away = (p - me).normalized;
                        target = p + away * 5f + Random.insideUnitCircle;
                        fleeUntil = Time.time + 1.8f;
                    }
                }
            }

            bool fleeing = Time.time < fleeUntil;
            Vector2 dir = target - p;
            bool moving = dir.magnitude > 0.08f;
            if (moving)
            {
                Vector2 step = dir.normalized * (fleeing ? 4.2f : speed) * Time.deltaTime;
                if (Blocked(p + dir.normalized * 0.4f)) { target = p; wait = 0.6f; }
                else transform.position = p + step;
                if (Mathf.Abs(dir.x) > 0.05f) sr.flipX = dir.x < 0f;
            }
            else if ((wait -= Time.deltaTime) <= 0f)
            {
                wait = Random.Range(2f, 6f);
                for (int i = 0; i < 6; i++)
                {
                    var to = home + Random.insideUnitCircle * 4f;
                    if (Blocked(to)) continue;
                    target = to;
                    break;
                }
            }
            sr.sprite = WildlifeArt.Frame(kind, Mathf.FloorToInt(Time.time * (moving ? (fleeing ? 12f : 6f) : 1.2f)) % 2);
        }
    }
}
