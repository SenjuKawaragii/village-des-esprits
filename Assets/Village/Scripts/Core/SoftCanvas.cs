using System;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Dessine des formes rondes (boules, membres, triangles) avec une lumière venant d'en haut à gauche et un contour.
    /// C'est la même technique que pour Kurama (KuramaArt), mise à part pour les créatures et les décors.
    /// Une couleur est une liste de trois teintes : sombre, normale, claire. « scale » change la taille sans perdre la netteté.
    /// </summary>
    public class SoftCanvas
    {
        public readonly PixelCanvas c;
        public readonly int W, H;
        public readonly float scale;
        public Color32 ink;
        float turn, ox, oy;

        public SoftCanvas(int w, int h, string ink, float scale = 1f)
        {
            W = w; H = h;
            c = new PixelCanvas(w, h);
            this.ink = PixelCanvas.Hex(ink);
            this.scale = scale;
        }

        public delegate float Field(float x, float y);

        /// <summary>Incline tout ce qui suit autour d'un point (0 = fini).</summary>
        public SoftCanvas Turn(float degrees, float x = 0f, float y = 0f)
        {
            turn = degrees * Mathf.PI / 180f; ox = x; oy = y;
            return this;
        }

        static Color32[] Ramp(string[] r) => new[] { PixelCanvas.Hex(r[0]), PixelCanvas.Hex(r[1]), PixelCanvas.Hex(r[2]) };

        /// <summary>Une forme : distance négative = dedans. « other » donne d'autres couleurs à certains endroits.</summary>
        public SoftCanvas Shape(Field d, string[] colors, bool outline = true, Func<float, float, string[]> other = null)
        {
            var main = Ramp(colors);
            float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), s = scale;
            void Back(ref float x, ref float y)
            {
                x /= s; y /= s;
                if (turn == 0f) return;
                float dx = x - ox, dy = y - oy;
                x = ox + dx * ca + dy * sa; y = oy - dx * sa + dy * ca;
            }
            float D(float x, float y) { Back(ref x, ref y); return d(x, y) * s; }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, v = D(px, py);
                    if (v >= 1f) continue;
                    if (v >= 0f) { if (outline) c.Set(x, y, ink); continue; }
                    var ramp = main;
                    if (other != null)
                    {
                        float bx = px, by = py;
                        Back(ref bx, ref by);
                        var alt = other(bx, by);
                        if (alt != null) ramp = Ramp(alt);
                    }
                    float gx = D(px + 0.5f, py) - D(px - 0.5f, py), gy = D(px, py + 0.5f) - D(px, py - 0.5f);
                    float light = (gx * -0.45f + gy * 0.9f) * Mathf.Clamp01(1f + v / 3.6f);
                    c.Set(x, y, light > 0.34f ? ramp[2] : light < -0.22f ? ramp[0] : ramp[1]);
                }
            return this;
        }

        public static Field Ball(float cx, float cy, float rx, float ry) => (x, y) =>
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        };

        public static Field Limb(float ax, float ay, float bx, float by, float ra, float rb) => (x, y) =>
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy + 0.001f));
            float dx = x - ax - vx * t, dy = y - ay - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy) - (ra + (rb - ra) * t);
        };

        /// <summary>Un rectangle aux coins arrondis.</summary>
        public static Field Box(float cx, float cy, float hw, float hh, float round = 1f) => (x, y) =>
        {
            float dx = Mathf.Abs(x - cx) - hw + round, dy = Mathf.Abs(y - cy) - hh + round;
            float ax = Mathf.Max(dx, 0f), ay = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        };

        public static Field Tri(float ax, float ay, float bx, float by, float cx, float cy)
        {
            float E(float x, float y, float x0, float y0, float x1, float y1)
            {
                float ex = x1 - x0, ey = y1 - y0;
                return ((x - x0) * ey - (y - y0) * ex) / Mathf.Sqrt(ex * ex + ey * ey + 0.0001f);
            }
            float sign = E(cx, cy, ax, ay, bx, by) < 0f ? 1f : -1f;
            float top = Mathf.Max(ay, Mathf.Max(by, cy)), bottom = Mathf.Min(ay, Mathf.Min(by, cy)), left = Mathf.Min(ax, Mathf.Min(bx, cx)), right = Mathf.Max(ax, Mathf.Max(bx, cx));
            // (sans ces limites, le contour des pointes ferait de longues antennes)
            return (x, y) => Mathf.Max(Mathf.Max(E(x, y, ax, ay, bx, by) * sign, Mathf.Max(E(x, y, bx, by, cx, cy) * sign, E(x, y, cx, cy, ax, ay) * sign)),
                Mathf.Max(Mathf.Max(y - top, bottom - y), Mathf.Max(left - x, x - right)) + 0.4f);
        }

        /// <summary>Le pixel où tombe un point du dessin.</summary>
        public void Spot(float x, float y, out int px, out int py)
        {
            float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), dx = x - ox, dy = y - oy;
            if (turn != 0f) { x = ox + dx * ca - dy * sa; y = oy + dx * sa + dy * ca; }
            px = Mathf.RoundToInt(x * scale); py = Mathf.RoundToInt(y * scale);
        }

        /// <summary>Quelques pixels d'une couleur, sans ombre (œil, reflet, voyant).</summary>
        public SoftCanvas Dot(float x, float y, int w, int h, string color)
        {
            Spot(x, y, out int px, out int py);
            c.Rect(px, py, w, h, PixelCanvas.Hex(color));
            return this;
        }

        /// <summary>Un œil : blanc ou lumineux, avec son reflet. shut = fermé.</summary>
        public SoftCanvas Eye(float x, float y, int w, int h, string color, bool shut = false)
        {
            Spot(x, y, out int px, out int py);
            if (shut) { c.Rect(px, py, w, 1, ink); return this; }
            c.Rect(px, py, w, h, PixelCanvas.Hex(color));
            if (h > 1) c.Set(px + w - 1, py + h - 1, new Color32(255, 255, 255, 255));
            return this;
        }
    }
}
