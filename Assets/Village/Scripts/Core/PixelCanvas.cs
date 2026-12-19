using UnityEngine;

namespace Village
{
    /// <summary>
    /// Petite "toile" pour dessiner du pixel art en code (sprites temporaires en attendant le vrai pack graphique).
    /// Coordonnées : (0,0) = en bas à gauche.
    /// </summary>
    public class PixelCanvas
    {
        public const float PPU = 16f;

        public readonly int W, H;
        readonly Color32[] px;

        public PixelCanvas(int w, int h)
        {
            W = w; H = h;
            px = new Color32[w * h];
        }

        public static Color32 Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public void Set(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            px[y * W + x] = c;
        }

        /// <summary>Remplit tout d'un coup (même taille).</summary>
        public PixelCanvas Paste(Color32[] all) { System.Array.Copy(all, px, px.Length); return this; }

        public Color32 Get(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? default : px[y * W + x];

        public bool IsEmpty(int x, int y) => Get(x, y).a == 0;

        public PixelCanvas Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, c);
            return this;
        }

        public PixelCanvas Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
            return this;
        }

        /// <summary>Remplace au hasard une partie des pixels d'une couleur par une autre (texture).</summary>
        public PixelCanvas Speckle(int seed, Color32 from, Color32 to, int percent)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < px.Length; i++)
                if (Same(px[i], from) && rnd.Next(100) < percent) px[i] = to;
            return this;
        }

        /// <summary>Ajoute un contour d'1 pixel autour de tout ce qui est dessiné.</summary>
        public PixelCanvas Outline(Color32 c)
        {
            var copy = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (copy[y * W + x].a != 0) continue;
                    bool near = (x > 0 && copy[y * W + x - 1].a != 0) || (x < W - 1 && copy[y * W + x + 1].a != 0)
                             || (y > 0 && copy[(y - 1) * W + x].a != 0) || (y < H - 1 && copy[(y + 1) * W + x].a != 0);
                    if (near) px[y * W + x] = c;
                }
            return this;
        }

        public static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        /// <param name="pivot">(0.5, 0) = milieu du bas, pratique en vue de dessus.</param>
        public Sprite ToSprite(string name, Vector2 pivot)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, W, H), pivot, PPU, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }
    }
}
