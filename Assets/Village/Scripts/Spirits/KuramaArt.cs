using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Spirits
{
    /// <summary>
    /// Les apparences de Kurama (dessins originaux, faits par le jeu). Les queues (1 à 9) font partie du dessin.
    /// Il est vu de profil, tourné vers la droite.
    /// Pour changer une couleur ou une proportion : modifier la liste Looks.
    /// </summary>
    public static class KuramaArt
    {
        // images 0-3 : repos, 4 : yeux fermés, puis chaque animation commence à son numéro
        public const int Idle = 4, Blink = 4, Walk = 5, Run = 9, Sit = 13, Sleep = 16, Stretch = 18, Yawn = 19, Scratch = 20, Dig = 22, Sniff = 24,
            Crouch = 26, Leap = 27, Land = 28, Happy = 29, Bite = 31, Howl = 33, Eat = 35, Shake = 37, Count = 39;

        /// <summary>La taille de Kurama (1 = celle d'avant). Le dessin est refait à cette taille : il reste net.</summary>
        public const float Size = 0.6f;

        public class Look
        {
            public string name, about;
            public string ink, eye;                 // contour, œil
            public string[] fur, belly, tip, sock;  // sombre, normal, clair
            public float head = 6f, body = 4.8f, leg = 8f, tail = 17f, fat = 3.5f;
            public bool marks, collar, moon, mane, glow, flower;
        }

        public static readonly Look[] Looks =
        {
            new Look { name = "Braise", about = "petit, tout rond, joueur", ink = "3a1c24", eye = "2a1620", head = 7.2f, body = 4.4f, leg = 5f, tail = 14f, fat = 3.8f,
                fur = new[] { "c4501e", "ee7d2c", "ffab55" }, belly = new[] { "e3bf9b", "fff0d8", "ffffff" }, tip = new[] { "e3bf9b", "fff0d8", "ffffff" }, sock = new[] { "3e2028", "5c3036", "7a4444" } },
            new Look { name = "Gardien blanc", about = "le messager du sanctuaire", ink = "3b2c46", eye = "b3252f",
                fur = new[] { "b9b4d0", "ece9f5", "ffffff" }, belly = new[] { "d2cee2", "ffffff", "ffffff" }, tip = new[] { "a3222f", "d93a42", "f5736b" }, sock = new[] { "a3222f", "d93a42", "f5736b" }, marks = true, collar = true },
            new Look { name = "Minuit", about = "un esprit de la nuit, aux flammes bleues", ink = "0e0f24", eye = "8ff4ff",
                fur = new[] { "23264f", "383d78", "5a63a8" }, belly = new[] { "6f7ab8", "9fb0e2", "c9d6f7" }, tip = new[] { "2a8fd0", "5fd6f5", "d6fcff" }, sock = new[] { "15173a", "23264f", "383d78" }, moon = true, glow = true },
            new Look { name = "Grand Ancien", about = "majestueux, avec une crinière et des queues de feu", ink = "2c1018", eye = "ffd24a", head = 6.8f, body = 6.3f, leg = 10.5f, tail = 21f, fat = 4.3f,
                fur = new[] { "7c1f22", "b03a2a", "d9603a" }, belly = new[] { "c98a55", "f0c88a", "ffe8bd" }, tip = new[] { "f0742a", "ffb63c", "fff0a0" }, sock = new[] { "2c1018", "45191f", "6a2a2a" }, mane = true, glow = true },
            new Look { name = "Sakura", about = "doux comme le printemps, une fleur à l'oreille", ink = "4a1f38", eye = "5a1f3e", head = 6.6f, body = 4.6f, leg = 6.6f, tail = 16f, fat = 4f,
                fur = new[] { "d9708f", "f7a3ba", "ffd0dc" }, belly = new[] { "e8c4cc", "fff2f2", "ffffff" }, tip = new[] { "c9447a", "ee6c9c", "ffa4c4" }, sock = new[] { "8a3458", "b44a74", "d46c94" }, flower = true },
            new Look { name = "Givre", about = "né du sommet, sa crinière est de glace", ink = "1c3150", eye = "2fe0ff", head = 6.4f, body = 5.4f, leg = 9f, tail = 19f, fat = 3.9f,
                fur = new[] { "7fa8cc", "bfe0f2", "f0fbff" }, belly = new[] { "c4d4e6", "f4faff", "ffffff" }, tip = new[] { "3f8fd0", "74c8f0", "e0faff" }, sock = new[] { "3a6496", "5688b8", "86b4d8" }, mane = true, glow = true, moon = true },
        };

        const int W = 72, H = 56;
        static readonly Dictionary<int, Sprite[]> cache = new Dictionary<int, Sprite[]>();

        /// <summary>Une image d'une apparence, avec le bon nombre de queues (dessinée la première fois qu'on en a besoin).</summary>
        public static Sprite Frame(int look, int tails, int frame)
        {
            look = Mathf.Clamp(look, 0, Looks.Length - 1);
            tails = Mathf.Clamp(tails, 1, 9);
            int key = look * 10 + tails;
            if (!cache.TryGetValue(key, out var s)) cache[key] = s = new Sprite[Count];
            frame = Mathf.Clamp(frame, 0, Count - 1);
            if (s[frame] == null) s[frame] = new Painter(Looks[look]).Fox(frame, tails).ToSprite("Kurama " + Looks[look].name + " " + frame, new Vector2(34f * Size / W, 1f / H));
            return s[frame];
        }

        static readonly Dictionary<int, Sprite> faces = new Dictionary<int, Sprite>();
        /// <summary>Son portrait, sans le vide autour. look = KitsuPowers.Look (0 = le petit renard d'origine).</summary>
        public static Sprite Portrait(int look, int tails)
        {
            if (look <= 0) return SpiritArt.FoxFrames()[0];
            int key = look * 10 + tails;
            if (faces.TryGetValue(key, out var f) && f != null) return f;
            return faces[key] = Sprite.Create(Frame(look - 1, tails, 0).texture, new Rect(0f, 0f, 36f, 28f), new Vector2(0.5f, 0f), 16f, 0, SpriteMeshType.FullRect);
        }

        // ------------------------------------------------------------------ Le dessin

        /// <summary>Dessine des formes rondes avec une lumière venant d'en haut à gauche et un contour.</summary>
        class Painter
        {
            readonly PixelCanvas c = new PixelCanvas(W, H);
            readonly Look k;
            readonly Color32 ink;
            public Painter(Look look) { k = look; ink = PixelCanvas.Hex(look.ink); }

            static Color32[] Ramp(string[] r) => new[] { PixelCanvas.Hex(r[0]), PixelCanvas.Hex(r[1]), PixelCanvas.Hex(r[2]) };

            float turn, turnX, turnY; // la tête inclinée : toutes les formes tournent autour de ce point

            /// <summary>Le pixel où tombe un point du dessin (taille et inclinaison comprises).</summary>
            void Spot(float x, float y, out int px, out int py)
            {
                float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), dx = x - turnX, dy = y - turnY;
                if (turn != 0f) { x = turnX + dx * ca - dy * sa; y = turnY + dx * sa + dy * ca; }
                px = Mathf.RoundToInt(x * Size); py = Mathf.RoundToInt(y * Size);
            }

            /// <summary>Une forme : distance négative = dedans.</summary>
            void Shape(Func<float, float, float> d, string[] colors, bool outline = true, Func<float, float, string[]> other = null)
            {
                var main = Ramp(colors);
                var alone = d;
                float ca = Mathf.Cos(turn), sa = Mathf.Sin(turn), ox = turnX, oy = turnY;
                bool spin = turn != 0f;
                void Back(ref float x, ref float y)
                {
                    x /= Size; y /= Size;
                    if (!spin) return;
                    float dx = x - ox, dy = y - oy;
                    x = ox + dx * ca + dy * sa; y = oy - dx * sa + dy * ca;
                }
                d = (x, y) => { Back(ref x, ref y); return alone(x, y) * Size; };
                if (other != null) { var plain = other; other = (x, y) => { Back(ref x, ref y); return plain(x, y); }; }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f, v = d(px, py);
                        if (v >= 1f) continue;
                        if (v >= 0f) { if (outline) c.Set(x, y, ink); continue; }
                        var alt = other != null ? other(px, py) : null;
                        var ramp = alt != null ? Ramp(alt) : main;
                        float gx = d(px + 0.5f, py) - d(px - 0.5f, py), gy = d(px, py + 0.5f) - d(px, py - 0.5f);
                        float light = (gx * -0.45f + gy * 0.9f) * Mathf.Clamp01(1f + v / 3.6f);
                        c.Set(x, y, light > 0.34f ? ramp[2] : light < -0.22f ? ramp[0] : ramp[1]);
                    }
            }

            static Func<float, float, float> Ball(float cx, float cy, float rx, float ry) => (x, y) =>
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
            };

            static Func<float, float, float> Limb(float ax, float ay, float bx, float by, float ra, float rb) => (x, y) =>
            {
                float vx = bx - ax, vy = by - ay;
                float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy + 0.001f));
                float dx = x - ax - vx * t, dy = y - ay - vy * t;
                return Mathf.Sqrt(dx * dx + dy * dy) - (ra + (rb - ra) * t);
            };

            static Func<float, float, float> Triangle(float ax, float ay, float bx, float by, float cx, float cy)
            {
                float E(float x, float y, float x0, float y0, float x1, float y1)
                {
                    float ex = x1 - x0, ey = y1 - y0;
                    return ((x - x0) * ey - (y - y0) * ex) / Mathf.Sqrt(ex * ex + ey * ey);
                }
                float sign = E(cx, cy, ax, ay, bx, by) < 0f ? 1f : -1f;
                float top = Mathf.Max(ay, Mathf.Max(by, cy)), left = Mathf.Min(ax, Mathf.Min(bx, cx));
                // (sans la limite du haut et de la gauche, le contour des pointes ferait de longues antennes)
                return (x, y) => Mathf.Max(Mathf.Max(E(x, y, ax, ay, bx, by) * sign, Mathf.Max(E(x, y, bx, by, cx, cy) * sign, E(x, y, cx, cy, ax, ay) * sign)), Mathf.Max(y - top + 0.6f, left - x + 0.6f));
            }

            void Tail(float rx, float ry, float angle, float length, float fat, float bend)
            {
                float a = angle * Mathf.PI / 180f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                // Courbe : part de la croupe, s'ouvre, puis la pointe se redresse
                float mx = rx + ca * length * 0.55f - sa * bend, my = ry + sa * length * 0.55f + ca * bend;
                float ex = rx + ca * length, ey = ry + sa * length + 2.5f;
                const int N = 18;
                var pts = new (float x, float y, float r)[N + 1];
                for (int i = 0; i <= N; i++)
                {
                    float t = i / (float)N, u = 1f - t;
                    float r = t < 0.6f ? Mathf.Lerp(0.38f, 1f, t / 0.6f) : Mathf.Lerp(1f, 0.1f, (t - 0.6f) / 0.4f * ((t - 0.6f) / 0.4f));
                    pts[i] = (u * u * rx + 2f * u * t * mx + t * t * ex, u * u * ry + 2f * u * t * my + t * t * ey, r * fat);
                }
                float Near(float x, float y, out float at)
                {
                    float best = 99f; at = 0f;
                    for (int i = 0; i <= N; i++)
                    {
                        float dx = x - pts[i].x, dy = y - pts[i].y, d = Mathf.Sqrt(dx * dx + dy * dy) - pts[i].r;
                        if (d < best) { best = d; at = i / (float)N; }
                    }
                    return best;
                }
                Shape((x, y) => Near(x, y, out _), k.fur, true, (x, y) =>
                {
                    Near(x, y, out float t);
                    return t > 0.66f + 0.07f * (((int)(x + y) & 1) == 0 ? 1f : -0.2f) ? k.tip : null; // pointe en dents de scie
                });
            }

            /// <summary>Une attitude : où sont le bassin, les épaules, la tête, les pattes et les queues.</summary>
            class Pose
            {
                public float phase, bob, headBob;
                public float rear, front;        // 0 = debout, 1 = au ras du sol, négatif = plus haut
                public float hx, hy, tilt;       // la tête : avance, monte (en rayons de tête), s'incline (degrés)
                public bool rest;                // la tête posée par terre
                public bool sit, lie, scratch;
                public readonly float[] foot = new float[4], lift = new float[4]; // arrière loin, avant loin, arrière près, avant près
                public int eye;                  // 0 ouvert, 1 fermé, 2 content, 3 fâché
                public bool mouth;
                public float tail, fan = 1f, wag = 4f;
            }

            static Pose PoseOf(int f)
            {
                var p = new Pose { eye = f == Blink ? 1 : 0 };
                if (f < Walk) { p.phase = f % Idle / 4f * Mathf.PI * 2f; p.headBob = Mathf.Sin(p.phase) * 0.45f; return p; }
                if (f < Run)
                {
                    p.phase = (f - Walk) / 4f * Mathf.PI * 2f;
                    p.bob = Mathf.Abs(Mathf.Sin(p.phase)) * 1.2f;
                    p.wag = 5f;
                    for (int i = 0; i < 4; i++)
                    {
                        float a = p.phase + (i == 0 || i == 3 ? Mathf.PI : 0f);
                        p.foot[i] = Mathf.Sin(a) * 2.6f;
                        p.lift[i] = Mathf.Max(0f, Mathf.Cos(a)) * 1.6f;
                    }
                    return p;
                }
                if (f < Sit) // la course : on s'étire, on atterrit, on se ramasse, on repart
                {
                    int i = f - Run;
                    p.phase = i / 4f * Mathf.PI * 2f;
                    float[] reach = { 1f, 0.2f, -1f, -0.2f };
                    float r = reach[i];
                    p.foot[0] = -5.5f * r; p.foot[2] = -7f * r;
                    p.foot[1] = 5.5f * r; p.foot[3] = 7f * r;
                    float up = i == 0 ? 2.6f : i == 2 ? 2f : 0.4f;
                    for (int j = 0; j < 4; j++) p.lift[j] = up;
                    p.bob = i == 0 ? 1.6f : i == 2 ? 1.2f : 0f;
                    p.front = i == 1 ? 0.22f : i == 3 ? -0.12f : 0f;
                    p.rear = i == 3 ? 0.15f : 0f;
                    p.hx = 0.22f; p.hy = -0.22f; p.tail = 27f; p.fan = 0.45f; p.wag = 7f;
                    return p;
                }
                switch (f)
                {
                    case Sit: case Sit + 1: case Sit + 2:
                        Seated(p);
                        p.phase = f == Sit + 1 ? Mathf.PI : 0f;
                        p.eye = f == Sit + 2 ? 1 : 0;
                        p.headBob = f == Sit + 1 ? 0.5f : 0f;
                        break;
                    case Sleep: case Sleep + 1:
                        p.rear = p.front = 1f; p.lie = p.rest = true; p.eye = 1;
                        p.bob = f == Sleep ? 0f : 0.7f;
                        p.tail = 14f; p.fan = 0.5f; p.phase = f == Sleep ? 0f : 0.8f; p.wag = 2f;
                        break;
                    case Stretch:
                        p.front = 0.95f; p.rear = -0.12f; p.hy = -0.35f; p.hx = 0.25f; p.eye = 1; p.tail = -22f; p.fan = 0.8f;
                        p.foot[1] = 6f; p.foot[3] = 7f;
                        break;
                    case Yawn:
                        Seated(p); p.eye = 1; p.mouth = true; p.tilt = 16f; p.hy = 0.12f;
                        break;
                    case Scratch: case Scratch + 1:
                        Seated(p); p.scratch = true; p.eye = 1; p.tilt = f == Scratch ? -9f : -3f; p.hy = -0.22f; p.hx = -0.1f;
                        p.lift[2] = f == Scratch ? 0f : 2.4f;
                        break;
                    case Dig: case Dig + 1:
                        bool left = f == Dig;
                        p.front = 0.55f; p.rear = -0.06f; p.hy = -0.75f; p.hx = 0.25f; p.tilt = -20f; p.tail = -20f; p.wag = 12f; p.phase = left ? 1.5f : -1.5f;
                        p.foot[1] = left ? 4.5f : 0.5f; p.foot[3] = left ? 0f : 5f; p.lift[1] = left ? 1.6f : 0f; p.lift[3] = left ? 0f : 1.6f;
                        break;
                    case Sniff: case Sniff + 1:
                        p.front = 0.3f; p.rest = true; p.tilt = f == Sniff ? -16f : -9f; p.hx = f == Sniff ? 0f : 0.14f; p.foot[3] = -1.5f; p.foot[0] = 1.5f; p.phase = f == Sniff ? 0f : 1f;
                        break;
                    case Crouch:
                        p.front = 0.7f; p.rear = 0.35f; p.hy = -0.45f; p.hx = 0.2f; p.eye = 3; p.tail = 18f; p.fan = 0.5f;
                        p.foot[1] = 2f; p.foot[3] = 3f; p.foot[0] = -1f; p.foot[2] = -2f;
                        break;
                    case Leap:
                        p.rear = 0.1f; p.front = -0.4f; p.hx = 0.2f; p.tail = 24f; p.fan = 0.5f; p.eye = 3;
                        p.foot[0] = -6f; p.foot[2] = -7.5f; p.foot[1] = 6.5f; p.foot[3] = 7.5f; p.lift[0] = p.lift[2] = 1.5f; p.lift[1] = p.lift[3] = 5.5f;
                        break;
                    case Land:
                        p.rear = -0.2f; p.front = 0.3f; p.hy = -0.2f; p.hx = 0.1f; p.tail = -12f; p.fan = 0.9f;
                        p.foot[0] = -3f; p.foot[2] = -4f; p.lift[0] = p.lift[2] = 3.5f; p.foot[1] = 3f; p.foot[3] = 4f;
                        break;
                    case Happy: case Happy + 1:
                        p.eye = 2; p.mouth = true; p.wag = 13f; p.phase = f == Happy ? 1.2f : -1.2f; p.tail = -16f; p.tilt = f == Happy ? 6f : -6f;
                        p.front = f == Happy ? -0.12f : 0.06f; p.lift[f == Happy ? 3 : 1] = 2.6f; p.foot[f == Happy ? 3 : 1] = 2f;
                        break;
                    case Bite: case Bite + 1:
                        p.eye = 3; p.mouth = f == Bite + 1; p.hx = f == Bite ? -0.15f : 0.55f; p.hy = -0.25f; p.front = 0.18f; p.tail = 20f; p.fan = 0.6f;
                        p.foot[1] = f == Bite ? 1f : 5f; p.foot[3] = f == Bite ? 2f : 6f; p.foot[0] = -2f; p.foot[2] = -3f;
                        break;
                    case Howl: case Howl + 1:
                        p.eye = 1; p.mouth = true; p.tilt = f == Howl ? 34f : 40f; p.hy = 0.1f; p.hx = -0.15f; p.front = -0.12f; p.tail = -14f; p.fan = 1.25f; p.wag = 8f; p.phase = f == Howl ? 0f : 2f;
                        break;
                    case Eat: case Eat + 1:
                        p.front = 0.42f; p.rest = true; p.eye = f == Eat ? 0 : 2; p.mouth = f == Eat; p.tilt = f == Eat ? -14f : -6f; p.wag = 9f; p.phase = f == Eat ? 1f : -1f;
                        break;
                    case Shake: case Shake + 1:
                        float s = f == Shake ? 1f : -1f;
                        p.eye = 1; p.tilt = 14f * s; p.hx = 0.12f * s; p.phase = 1.5f * s; p.wag = 16f; p.front = 0.1f; p.rear = 0.1f;
                        p.foot[0] = p.foot[2] = -1f; p.foot[1] = p.foot[3] = 1f;
                        break;
                }
                return p;
            }

            static void Seated(Pose p) { p.sit = true; p.rear = 1f; p.front = -0.06f; p.hx = -0.28f; p.foot[1] = -1f; p.foot[3] = 0f; p.fan = 0.72f; p.tail = 4f; }

            public PixelCanvas Fox(int frame, int tails)
            {
                var p = PoseOf(frame);
                float phase = p.phase;
                float stand = k.leg + k.body * 0.55f, low = k.body * 0.86f + 1f;
                float Height(float down) => stand + (low - stand) * down + p.bob;
                float hip = Height(p.rear), chest = Height(p.front);
                const float back = 27f, front = 37f;
                float shoulder = p.sit ? front - 1.6f : front;

                // ---- Les queues, en éventail (celles des bords derrière)
                float spread = Mathf.Min(168f, 25f * (tails - 1)) * p.fan, rootX = back - k.body * 0.6f, rootY = hip + 0.5f;
                float thin = k.fat * (tails <= 3 ? 1f : tails <= 6 ? 0.9f : 0.8f);
                for (int pass = tails - 1; pass >= 0; pass--)
                {
                    // ordre : du bord vers le milieu
                    int order = pass % 2 == 0 ? pass / 2 : tails - 1 - pass / 2;
                    float f = tails == 1 ? 0.5f : order / (float)(tails - 1);
                    float angle = (tails == 1 ? 140f : 128f) + p.tail + (f - 0.5f) * spread + Mathf.Sin(phase + order * 0.9f) * p.wag;
                    if (p.sit || p.lie) angle = Mathf.Min(angle, 172f); // les queues ne s'enfoncent pas dans le sol
                    float len = k.tail * (1f - 0.1f * Mathf.Abs(f - 0.5f) * 2f);
                    Tail(rootX, rootY, angle, len, thin, (f < 0.5f ? -2.5f : 2.5f) + Mathf.Sin(phase + order) * 1.2f);
                }

                // ---- Les pattes (celles du fond d'abord)
                var shade = new[] { k.fur[0], k.fur[0], k.fur[1] };
                void Leg(float x, float y, int i, bool far)
                {
                    float foot = x + p.foot[i], lift = p.lift[i];
                    float sockTop = 1.5f + k.leg * 0.5f + lift;
                    Shape(Limb(x, y, foot + 0.3f, 2.4f + lift, 2.3f, 1.35f), far ? shade : k.fur, true, (px, py) => py < sockTop ? k.sock : null);
                }
                void Paw(float x, float length, bool far) => Shape(Limb(x, 2.6f, x + length, 2.1f, 1.9f, 1.5f), far ? shade : k.fur, true, (px, py) => px > x + length * 0.45f ? k.sock : null);

                if (p.sit) Paw(back + 4.5f, 4.5f, true);
                else if (!p.lie) Leg(back + 3.6f, hip, 0, true);
                if (p.lie) Paw(shoulder + 1.5f, 8f, true); else Leg(shoulder + 2.6f, chest, 1, true);
                if (!p.sit && !p.lie) Leg(back - 1.6f, hip, 2, false);
                if (!p.lie) Leg(shoulder - 2.6f, chest, 3, false);

                // ---- Le corps et le poitrail
                float Belly(float x) => Mathf.Lerp(hip, chest, (x - back) / (shoulder - back));
                Shape(Limb(back, hip + 0.4f, shoulder - 1f, chest + 1f, k.body, k.body * 0.94f), k.fur, true, (x, y) => y < Belly(x) - k.body * 0.5f && x > back + 1f ? k.belly : null);
                if (p.sit || p.lie)
                {
                    Shape(Ball(back + 0.8f, hip - 0.2f, k.body * 1.02f, k.body * 0.92f), k.fur, true); // la cuisse repliée
                    if (p.scratch) Shape(Limb(back + 3f, hip + 0.5f, shoulder + 1.5f, chest + k.body * 0.9f + p.lift[2], 2.2f, 1.4f), k.fur, true, (x, y) => x > shoulder - 2.5f ? k.sock : null);
                    else Paw(back + 2.6f, p.lie ? 5f : 5.6f, false);
                }
                float r = k.head;
                float hx = shoulder + 3.2f + p.hx * r, hy = chest + k.body + r * 0.75f + p.headBob + p.hy * r;
                if (p.rest) { hx = shoulder + 5.6f + p.hx * r; hy = r * 0.9f + 1.4f + p.headBob + (p.lie ? p.bob * 0.4f : 0f); }
                if (k.mane)
                    for (int i = 3; i >= 0; i--)
                        Shape(Limb(hx - 2.5f - i * 0.4f, hy + 1.5f - i * 3f, hx - 10f + i * 0.4f, hy + 3.5f - i * 4f + Mathf.Sin(phase + i) * 0.6f, 3f, 0.5f), k.fur, true, (x, y) => x < hx - 7.6f ? k.tip : null);
                Shape(Limb(shoulder - 1.5f, chest + 1.5f, hx - 1.4f, hy - (p.rest ? 0f : 2f), k.body * 0.82f, r * 0.6f), k.fur, false);
                if (!p.rest) Shape(Ball(shoulder + 1.8f, chest + 2.1f, k.body * 0.62f, k.body * 0.82f), k.belly, false);
                if (p.lie) Paw(shoulder - 0.5f, 9f, false);

                // ---- La tête (elle peut s'incliner autour de son centre)
                turn = p.tilt * Mathf.PI / 180f; turnX = hx; turnY = hy;
                Shape(Triangle(hx - r * 0.95f, hy + r * 0.4f, hx - r * 0.72f, hy + r * 1.75f, hx + r * 0.05f, hy + r * 0.8f), k.fur);
                Shape(Triangle(hx - r * 0.05f, hy + r * 0.75f, hx + r * 0.55f, hy + r * 1.8f, hx + r * 0.85f, hy + r * 0.4f), k.fur);
                Shape(Triangle(hx + r * 0.2f, hy + r * 0.8f, hx + r * 0.52f, hy + r * 1.4f, hx + r * 0.66f, hy + r * 0.7f), new[] { k.sock[0], k.sock[1], k.sock[1] }, false);
                Shape(Triangle(hx - r * 0.5f, hy - r * 0.1f, hx - r * 1.35f, hy - r * 0.55f, hx - r * 0.3f, hy - r * 0.8f), k.belly); // touffe de la joue
                if (p.mouth)
                {
                    Shape(Ball(hx + r * 0.62f, hy - r * 0.86f, r * 0.46f, r * 0.32f), k.belly); // la mâchoire
                    Shape(Ball(hx + r * 0.74f, hy - r * 0.72f, r * 0.4f, r * 0.24f), new[] { "7a2230", "c8485a", "f08a92" }, false);
                }
                Shape(Ball(hx + r * 0.78f, hy - r * 0.36f, r * 0.58f, r * 0.36f), k.belly);
                Shape(Ball(hx, hy, r, r * 0.86f), k.fur, true, (x, y) => y < hy - r * 0.2f - (x - hx) * 0.12f ? k.belly : null);
                Shape(Ball(hx + r * 0.8f, hy - r * 0.34f, r * 0.5f, r * 0.31f), k.belly, false);
                Spot(hx + r * 1.28f, hy - r * 0.2f, out int nx, out int ny);
                c.Rect(nx - 1, ny - 1, 2, 2, ink);

                // ---- L'œil
                Spot(hx + r * 0.32f, hy - r * 0.12f, out int ex, out int ey);
                var eye = PixelCanvas.Hex(k.eye);
                if (p.eye == 1) c.Rect(ex, ey, 3, 1, ink);
                else if (p.eye == 2) { c.Set(ex - 1, ey, ink); c.Set(ex, ey + 1, ink); c.Set(ex + 1, ey + 1, ink); c.Set(ex + 2, ey, ink); }
                else if (k.glow || k.marks) { c.Rect(ex - 1, ey, 4, 3, ink).Rect(ex, ey, 2, 2, eye); c.Set(ex + 1, ey + 1, new Color32(255, 255, 255, 255)); c.Set(ex - 1, ey, k.marks ? eye : ink); }
                else { c.Rect(ex, ey - 1, 2, 3, eye); c.Set(ex + 1, ey + 1, new Color32(255, 255, 255, 255)); c.Set(ex + 3, ey - 2, PixelCanvas.Hex("ff9a8a")); c.Set(ex + 2, ey - 2, PixelCanvas.Hex("ff9a8a")); }
                if (p.eye == 3) { c.Set(ex - 1, ey + 3, ink); c.Set(ex, ey + 3, ink); c.Set(ex + 1, ey + 2, ink); c.Set(ex + 2, ey + 2, ink); }

                // ---- Les signes particuliers
                if (k.marks)
                {
                    var red = PixelCanvas.Hex(k.tip[1]);
                    Spot(hx + r * 0.1f, hy + r * 0.42f, out int fx, out int fy);
                    c.Rect(fx, fy, 2, 2, red).Rect(ex - 3, ey + 1, 2, 1, red);
                    Spot(hx - r * 0.5f, hy - r * 0.12f, out int jx, out int jy);
                    c.Set(jx, jy - 2, red); c.Set(jx - 1, jy - 1, red);
                }
                if (k.moon)
                {
                    var m = PixelCanvas.Hex(k.tip[2]);
                    Spot(hx + r * 0.12f, hy + r * 0.4f, out int fx, out int fy);
                    c.Rect(fx, fy, 1, 3, m); c.Set(fx + 1, fy - 1, m); c.Set(fx + 1, fy + 3, m); c.Set(fx + 2, fy + 3, m);
                }
                if (k.flower)
                {
                    Spot(hx - r * 0.55f, hy + r * 0.95f, out int fx, out int fy);
                    var petal = PixelCanvas.Hex("fff2f6");
                    c.Rect(fx - 2, fy - 2, 5, 5, ink).Rect(fx - 1, fy - 3, 3, 7, ink).Rect(fx - 3, fy - 1, 7, 3, ink);
                    c.Rect(fx - 2, fy - 1, 5, 3, petal).Rect(fx - 1, fy - 2, 3, 5, petal).Rect(fx, fy, 1, 1, PixelCanvas.Hex("ffc24a")).Rect(fx - 1, fy, 1, 1, PixelCanvas.Hex("f58ab0")).Rect(fx + 1, fy, 1, 1, PixelCanvas.Hex("f58ab0"));
                }
                turn = 0f;
                if (k.collar && !p.rest)
                {
                    float kx = hx - 2.6f, ky = hy - r * 1.02f;
                    Shape(Limb(kx - 2.8f, ky + 0.8f, kx + 4.6f, ky - 0.6f, 1.1f, 1.1f), new[] { "8c1f2c", "c8343c", "ea6a62" });
                    Shape(Ball(kx + 3.4f, ky - 2.4f, 1.7f, 1.7f), new[] { "c8902e", "ffcf5a", "fff1b0" });
                }
                return c;
            }
        }
    }
}
