using UnityEngine;

namespace Village.Plus
{
    /// <summary>
    /// Le brouillard de la carte (idée 11) : tout est poussiéreux sur la carte (M) tant qu'on n'est pas passé à côté.
    /// La carte est coupée en 136 × 136 cases de 5 × 5 tuiles ; chaque case découverte est un bit de la sauvegarde (fog).
    /// Au début, les terres du village sont déjà connues. Une ancienne partie découvre aussi les lieux déjà trouvés.
    /// </summary>
    public class Fog : MonoBehaviour
    {
        public const int Size = 136, Words = (Size * Size + 31) / 32; // 680 cases de côté, une case de brouillard = 5 × 5 tuiles
        const int OldSize = 60, OldWords = (OldSize * OldSize + 31) / 32; // l'ancienne carte (300 cases), au milieu de la nouvelle
        public const float Step = 5f; // tuiles par case
        const float Sight = 14f;      // ce que l'on voit autour de soi, en tuiles

        static PlusState S => P.S;
        float next;

        static float Half => BigMap.Half;

        public static bool Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return true;
            if (S == null || S.fog == null || S.fog.Length != Words) return true;
            int i = y * Size + x;
            return (S.fog[i >> 5] & (1 << (i & 31))) != 0;
        }

        static void Set(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) return;
            int i = y * Size + x;
            S.fog[i >> 5] |= 1 << (i & 31);
        }

        /// <summary>
        /// Après un chargement : une partie faite avec l'ancienne carte (60 × 60 cases) garde ce qu'elle avait découvert,
        /// recopié au milieu de la nouvelle (les cases ont la même taille, il suffit de les décaler).
        /// </summary>
        public static int[] Upgrade(int[] fog)
        {
            if (fog != null && fog.Length == Words) return fog;
            var fresh = new int[Words];
            if (fog == null || fog.Length != OldWords) return fresh;
            int shift = (Size - OldSize) / 2;
            for (int y = 0; y < OldSize; y++)
                for (int x = 0; x < OldSize; x++)
                {
                    int i = y * OldSize + x;
                    if ((fog[i >> 5] & (1 << (i & 31))) == 0) continue;
                    int j = (y + shift) * Size + x + shift;
                    fresh[j >> 5] |= 1 << (j & 31);
                }
            return fresh;
        }

        /// <summary>Cet endroit de la carte est-il découvert ?</summary>
        public static bool Seen(Vector2 world) => Get(Mathf.FloorToInt((world.x + Half) / Step), Mathf.FloorToInt((world.y + Half) / Step));

        /// <summary>Découvre un cercle autour d'un point (en tuiles).</summary>
        public static void Reveal(Vector2 center, float radius)
        {
            if (S == null || S.fog == null || S.fog.Length != Words) return;
            int x0 = Mathf.FloorToInt((center.x - radius + Half) / Step), x1 = Mathf.FloorToInt((center.x + radius + Half) / Step);
            int y0 = Mathf.FloorToInt((center.y - radius + Half) / Step), y1 = Mathf.FloorToInt((center.y + radius + Half) / Step);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var c = new Vector2((x + 0.5f) * Step - Half, (y + 0.5f) * Step - Half);
                    if (Vector2.Distance(c, center) <= radius + Step * 0.5f) Set(x, y);
                }
        }

        /// <summary>La part de la carte découverte, de 0 à 100.</summary>
        public static int Percent
        {
            get
            {
                if (S == null || S.fog == null) return 0;
                int n = 0;
                for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (Get(x, y)) n++;
                return n * 100 / (Size * Size);
            }
        }

        void Update()
        {
            if (!P.Started || Time.time < next || P.Player == null) return;
            next = Time.time + 0.5f;
            if (!S.fogReady) Begin();
            if (P.Outside) Reveal(P.Player.transform.position, Sight);
        }

        /// <summary>La première fois : le village est connu, et (ancienne partie) les lieux déjà découverts aussi.</summary>
        static void Begin()
        {
            S.fogReady = true;
            Reveal(Vector2.zero, 42f);
            for (int i = 0; i < BigMap.Lands.Length; i++)
                if ((S.landsSeen & (1 << i)) != 0) Reveal(BigMap.Lands[i].center, BigMap.Lands[i].radius + 6f);
            if (S.campSet) Reveal(new Vector2(S.campX, S.campY), 10f);
        }

        /// <summary>Recouvre de poussière ce qui n'est pas découvert, sur le dessin de la carte (1 pixel = 1/cell de tuile).</summary>
        public static void Dust(PixelCanvas c, int cell)
        {
            int n = c.W;
            // Combien chaque case est découverte (0 ou 1), lissé entre les cases voisines
            var seen = new float[Size, Size];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) seen[x, y] = Get(x, y) ? 1f : 0f;
            float pxPerCase = Step * cell;
            var dust = PixelCanvas.Hex("bfae8a");
            var dark = PixelCanvas.Hex("8f7f62");
            for (int py = 0; py < n; py++)
            {
                float gy = py / pxPerCase - 0.5f;
                int y0 = Mathf.Clamp(Mathf.FloorToInt(gy), 0, Size - 1), y1 = Mathf.Min(y0 + 1, Size - 1);
                float ty = Mathf.Clamp01(gy - y0);
                for (int px = 0; px < n; px++)
                {
                    float gx = px / pxPerCase - 0.5f;
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, Size - 1), x1 = Mathf.Min(x0 + 1, Size - 1);
                    float tx = Mathf.Clamp01(gx - x0);
                    float k = Mathf.Lerp(Mathf.Lerp(seen[x0, y0], seen[x1, y0], tx), Mathf.Lerp(seen[x0, y1], seen[x1, y1], tx), ty);
                    if (k >= 0.999f) continue;
                    // Un bord un peu irrégulier, et de petits grains de poussière
                    int h = (px * 73856093) ^ (py * 19349663);
                    float grain = ((h >> 8) & 255) / 255f;
                    float f = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - k) * 1.6f - 0.25f + (grain - 0.5f) * 0.25f));
                    if (f <= 0f) continue;
                    var col = c.Get(px, py);
                    var d = grain > 0.93f ? dark : dust;
                    float a = f * 0.94f;
                    c.Set(px, py, new Color32((byte)(col.r + (d.r - col.r) * a), (byte)(col.g + (d.g - col.g) * a), (byte)(col.b + (d.b - col.b) * a), 255));
                }
            }
        }
    }
}
