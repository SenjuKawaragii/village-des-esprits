using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// Les dessins des grands yokai du folklore japonais : Tsuchigumo l'araignée, Yuki-onna la dame des neiges,
    /// Gashadokuro le squelette géant, et Orochi le serpent à plusieurs têtes. (Ryūzan et Titan-9 sont dans CreatureArt.)
    /// De profil, tournés vers la droite, en 4 images, comme les créatures. Et leurs petits serviteurs.
    /// </summary>
    public static class YokaiBossArt
    {
        const float Pi = Mathf.PI;
        static string[] C(string dark, string mid, string light) => new[] { dark, mid, light };
        static float Sin(float v) => Mathf.Sin(v);
        static float Cos(float v) => Mathf.Cos(v);

        public static SoftCanvas Draw(string id, float a)
        {
            switch (id)
            {
                case "Tsuchigumo": return Spider(a);
                case "YukiOnna": return SnowLady(a);
                case "Gashadokuro": return Skeleton(a);
                case "Orochi": return Orochi(a);
                case "Kogumo": return LittleSpider(a);
                case "Hitodama": return Wisp(a);
                default: return SeaArt.Draw(id, a) ?? MineArt.Draw(id, a) ?? VolcanoArt.Draw(id, a) ?? BiomeBossArt.Draw(id, a);
            }
        }

        // ------------------------------------------------------------------ Tsuchigumo : l'araignée de terre

        static SoftCanvas Spider(float a)
        {
            var s = new SoftCanvas(108, 72, "160a1a");
            float b = Sin(a) * 1.2f;
            var fur = C("3a1c3e", "5e3060", "8e5290");
            var far = C("241228", "3a1c3e", "5e3060");
            var stripe = C("a8641c", "e89a34", "ffd080");
            var bone = C("b8a488", "ecdcc0", "ffffff");

            void Leg(float hipX, float hipY, float kneeX, float kneeY, float footX, float phase, string[] c)
            {
                float lift = Mathf.Max(0f, Sin(a + phase)) * 4f, push = Cos(a + phase) * 3f;
                s.Shape(SoftCanvas.Limb(hipX, hipY + b, kneeX + push * 0.4f, kneeY + lift * 0.6f, 3f, 2.4f), c);
                s.Shape(SoftCanvas.Limb(kneeX + push * 0.4f, kneeY + lift * 0.6f, footX + push, 2.4f + lift, 2.4f, 0.9f), c, true, (x, y) => Mathf.Repeat(y, 9f) < 2.6f ? stripe : null);
            }
            // les pattes du fond
            Leg(50f, 26f, 34f, 50f, 22f, Pi, far); Leg(56f, 26f, 50f, 54f, 43f, 0f, far);
            Leg(62f, 26f, 70f, 54f, 75f, Pi, far); Leg(66f, 26f, 86f, 50f, 95f, 0f, far);

            // l'abdomen, avec son visage d'oni
            s.Shape(SoftCanvas.Ball(27f, 33f + b * 0.6f, 23f, 20f), fur, true, (x, y) => Mathf.Abs(Sin((x - 4f) * 0.34f + (y - 33f) * 0.06f)) > 0.94f ? stripe : null);
            s.Shape(SoftCanvas.Ball(26f, 35f + b * 0.6f, 12f, 11f), C("7a1824", "b82c34", "e85a50"));
            s.Shape(SoftCanvas.Tri(17f, 42f + b * 0.6f, 14f, 52f + b * 0.6f, 22f, 45f + b * 0.6f), bone).Shape(SoftCanvas.Tri(30f, 45f + b * 0.6f, 38f, 52f + b * 0.6f, 35f, 42f + b * 0.6f), bone);
            s.Dot(19f, 35f + b * 0.6f, 5, 3, "ffe45a").Dot(29f, 35f + b * 0.6f, 5, 3, "ffe45a").Dot(21f, 35f + b * 0.6f, 2, 3, "160a1a").Dot(31f, 35f + b * 0.6f, 2, 3, "160a1a");
            s.Dot(18f, 39f + b * 0.6f, 6, 1, "160a1a").Dot(29f, 39f + b * 0.6f, 6, 1, "160a1a").Dot(20f, 28f + b * 0.6f, 13, 3, "160a1a");
            for (int i = 0; i < 4; i++) s.Dot(21f + i * 3f, 29f + b * 0.6f, 2, 2, "ecdcc0");

            s.Shape(SoftCanvas.Ball(57f, 27f + b, 15f, 12f), fur);
            // les pattes de devant
            Leg(50f, 24f, 41f, 46f, 33f, 0f, fur); Leg(54f, 22f, 52f, 49f, 48f, Pi, fur);
            Leg(60f, 22f, 64f, 47f, 62f, 0f, fur); Leg(64f, 22f, 88f, 44f, 101f, Pi, fur);
            // la tête
            float hx = 76f, hy = 27f + b;
            s.Shape(SoftCanvas.Ball(hx, hy, 12.5f, 11f), fur);
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Tri(hx - 12f + i * 4.4f, hy + 8f, hx - 14f + i * 4.4f, hy + 15f + Sin(a + i) * 1.2f, hx - 7f + i * 4.4f, hy + 8.6f), C("c8c0d8", "eae4f4", "ffffff")); // crinière blanche
            foreach (var (ex, ey, r) in new[] { (3f, 2f, 3.2f), (9f, 2.4f, 2.6f), (-2f, 5f, 1.8f), (6f, 6.6f, 1.8f), (-2.6f, -0.4f, 1.4f) })
                s.Shape(SoftCanvas.Ball(hx + ex, hy + ey, r, r), C("c01a2c", "ff4a4a", "ffd0a0")).Dot(hx + ex, hy + ey, 1, r > 2f ? 3 : 1, "160a1a");
            s.Shape(SoftCanvas.Limb(hx + 6f, hy - 7f, hx + 12f, hy - 12f + Sin(a * 2f), 2.6f, 1f), bone).Shape(SoftCanvas.Limb(hx + 1f, hy - 8f, hx + 4f, hy - 14f - Sin(a * 2f), 2.6f, 1f), bone);
            return s;
        }

        static SoftCanvas LittleSpider(float a)
        {
            var s = new SoftCanvas(30, 20, "160a1a");
            var fur = C("3a1c3e", "6a3a6c", "a064a2");
            for (int i = 0; i < 4; i++)
            {
                float k = Sin(a + i * Pi) * 1.4f, x = 7f + i * 5f;
                s.Shape(SoftCanvas.Limb(x + (1.5f - i) * 1.4f, 8f, x + (i - 1.5f) * 2f, 14f + k * 0.5f, 1.1f, 0.9f), fur).Shape(SoftCanvas.Limb(x + (i - 1.5f) * 2f, 14f + k * 0.5f, x + (i - 1.5f) * 3.6f + k, 2f, 0.9f, 0.5f), fur);
            }
            s.Shape(SoftCanvas.Ball(10f, 8.4f, 6.6f, 5.4f), fur, true, (x, y) => Mathf.Repeat(x, 4f) < 1.2f ? C("a8641c", "e89a34", "ffd080") : null).Shape(SoftCanvas.Ball(19.4f, 7.6f, 4.8f, 4.4f), fur);
            return s.Eye(18f, 7f, 2, 3, "ff5a4a").Eye(21f, 7f, 2, 3, "ff5a4a").Dot(20f, 3.4f, 1, 2, "ffffff").Dot(22f, 3.6f, 1, 2, "ffffff");
        }

        // ------------------------------------------------------------------ Yuki-onna : la dame des neiges

        static SoftCanvas SnowLady(float a)
        {
            var s = new SoftCanvas(80, 92, "1c2c58");
            float y = 4f + Sin(a) * 1.6f, w = Sin(a + 0.8f);
            var robe = C("a4bce8", "e0ecff", "ffffff");
            var blue = C("3c64b8", "6a9ae8", "b4dcff");
            var hair = C("1c2450", "34407c", "6878c0");
            var skin = C("c8d4f0", "f2f6ff", "ffffff");
            var ice = C("5aa8e0", "a4e4ff", "ffffff");

            // les cheveux, portés par le vent, derrière elle
            for (int i = 0; i < 5; i++)
            {
                float o = i * 3.4f;
                s.Shape(SoftCanvas.Limb(38f, 70f + y - o * 0.5f, 24f - i, 60f + y - o + w * 2f, 5f, 4f), hair).Shape(SoftCanvas.Limb(24f - i, 60f + y - o + w * 2f, 9f + i * 1.4f, 52f + y - o * 1.6f - w * 3f, 4f, 1f), hair);
            }
            // la robe, qui finit en brume de neige
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Limb(34f + i * 4f, 24f + y, 22f + i * 7f + w * 3f, 5f + y + Mathf.Abs(i - 2) * 2f, 6f, 1.4f), i % 2 == 0 ? robe : blue);
            s.Shape(SoftCanvas.Limb(42f, 52f + y, 40f, 24f + y, 9f, 14f), robe, true, (x, yy) => yy < 22f + y + Sin(x * 0.7f) * 2f ? blue : null);
            s.Shape(SoftCanvas.Box(42f, 41f + y, 10f, 4.4f, 1.4f), blue).Dot(40f, 41f + y, 5, 2, "ffffff").Dot(42f, 39f + y, 1, 6, "ffffff");
            // la manche arrière et la manche avant, levée : elle tient un éclat de glace
            s.Shape(SoftCanvas.Limb(36f, 52f + y, 26f, 38f + y + w, 5f, 7f), robe, true, (x, yy) => yy < 35f + y + w ? blue : null);
            s.Shape(SoftCanvas.Limb(47f, 53f + y, 60f, 54f + y + w * 1.5f, 5f, 4.4f), robe).Shape(SoftCanvas.Tri(54f, 54f + y + w * 1.5f, 57f, 36f + y + w * 2f, 64f, 55f + y + w * 1.5f), robe).Shape(SoftCanvas.Ball(65f, 56f + y + w * 1.5f, 2.8f, 2.6f), skin);
            for (int i = 0; i < 6; i++)
            {
                float t = i * Pi / 3f + a * 0.25f;
                s.Shape(SoftCanvas.Limb(68f, 67f + y + w, 68f + Cos(t) * 8f, 67f + y + w + Sin(t) * 8f, 1.3f, 0.6f), ice);
            }
            s.Shape(SoftCanvas.Ball(68f, 67f + y + w, 3f, 3f), ice);
            // le col, la tête, la frange
            s.Shape(SoftCanvas.Tri(37f, 56f + y, 43f, 48f + y, 49f, 56f + y), blue).Shape(SoftCanvas.Limb(43f, 57f + y, 43f, 60f + y, 3f, 3f), skin);
            s.Shape(SoftCanvas.Ball(43f, 70f + y, 11f, 11.4f), hair).Shape(SoftCanvas.Ball(46f, 67f + y, 7.6f, 8f), skin);
            s.Shape((x, yy) => Mathf.Max(SoftCanvas.Ball(44f, 71f + y, 10.6f, 10.6f)(x, yy), 70.4f + y - yy + Mathf.Abs(x - 47f) * 0.35f), hair, false);
            s.Shape(SoftCanvas.Limb(36.5f, 72f + y, 35f, 56f + y, 3f, 1.8f), hair);
            s.Dot(44f, 66f + y, 3, 3, "4ad0ff").Dot(50f, 66f + y, 3, 3, "4ad0ff").Dot(45f, 66f + y, 1, 3, "1c2c58").Dot(51f, 66f + y, 1, 3, "1c2c58").Dot(44f, 69f + y, 4, 1, "1c2c58").Dot(50f, 69f + y, 4, 1, "1c2c58").Dot(47f, 61.4f + y, 3, 1, "4a7ad0");
            // la couronne de givre
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(35f + i * 4.4f, 79f + y - Mathf.Abs(i - 1.5f), 36f + i * 4.2f, 87f + y - Mathf.Abs(i - 1.5f) * 2f, 39f + i * 4.4f, 79f + y - Mathf.Abs(i - 1.5f)), ice);
            foreach (var (fx, fy) in new[] { (12f, 24f), (70f, 30f), (60f, 14f), (18f, 76f), (74f, 46f), (8f, 40f) }) { float d = Sin(a + fx) * 2f; s.Dot(fx - 1f, fy + d, 3, 1, "ffffff").Dot(fx, fy - 1f + d, 1, 3, "ffffff"); }
            return s;
        }

        // ------------------------------------------------------------------ Gashadokuro : le squelette géant

        static SoftCanvas Skeleton(float a)
        {
            var s = new SoftCanvas(108, 98, "1a1426");
            float b = Sin(a) * 1.4f, arm = Sin(a + 0.7f) * 2.4f, jaw = Mathf.Max(0f, Sin(a)) * 2.6f;
            var bone = C("a89a90", "e8dccc", "ffffff");
            var far = C("6a6070", "a09498", "cfc4c0");
            var fire = C("8a1a5a", "ff4a9a", "ffd0e8");
            var rag = C("2a1c40", "443060", "6a5090");

            // le bras du fond, appuyé au sol
            s.Shape(SoftCanvas.Limb(34f, 50f + b, 17f, 34f, 3.2f, 2.8f), far).Shape(SoftCanvas.Limb(17f, 34f, 14f, 10f, 2.8f, 2.4f), far);
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Limb(14f, 9f, 5f + i * 5.4f, 2.6f, 1.8f, 1.2f), far);
            // la terre d'où il sort, et des flammes d'esprit
            for (int i = 0; i < 6; i++) { float x = 26f + i * 11f, h = 9f + Sin(a + i * 1.9f) * 3f; s.Shape(SoftCanvas.Tri(x - 4f, 3f, x - 1f, 3f + h, x + 5f, 3f), fire); }
            for (int i = 0; i < 7; i++) s.Shape(SoftCanvas.Ball(22f + i * 10f, 3.6f, 6f, 3.4f), C("3a2c3a", "5a4652", "7c6470"));
            // la colonne et la cage thoracique
            s.Shape(SoftCanvas.Limb(48f, 8f, 48f, 52f + b, 3.2f, 3.2f), far);
            s.Shape(SoftCanvas.Ball(50f, 37f + b, 8f, 10f), fire);
            for (int i = 0; i < 5; i++)
            {
                float ry = 22f + i * 6.4f + b, rw = 12f + i * 1.8f;
                for (int j = 0; j < 4; j++)
                {
                    float t = j / 4f, u = (j + 1) / 4f;
                    s.Shape(SoftCanvas.Limb(48f - rw * Cos(t * Pi), ry + 5f - Sin(t * Pi) * 5f, 48f - rw * Cos(u * Pi), ry + 5f - Sin(u * Pi) * 5f, 1.8f, 1.8f), bone);
                }
            }
            s.Shape(SoftCanvas.Limb(28f, 56f + b, 70f, 56f + b, 3f, 3f), bone).Shape(SoftCanvas.Ball(28f, 56f + b, 5f, 4.6f), bone);
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(26f + i * 5f, 58f + b, 23f + i * 5f, 44f + b + Sin(a + i) * 2f, 32f + i * 5f, 58f + b), rag);
            // le crâne
            float hx = 56f, hy = 75f + b;
            s.Shape(SoftCanvas.Box(hx + 6f, hy - 14f - jaw, 8.6f, 3.6f, 2f), bone);
            s.Shape(SoftCanvas.Ball(hx, hy, 17f, 15.6f), bone).Shape(SoftCanvas.Box(hx + 7f, hy - 8f, 9f, 5f, 2f), bone);
            s.Shape(SoftCanvas.Ball(hx + 3f, hy - 1f, 4.4f, 4.8f), C("0c0814", "1a1426", "1a1426"), false).Shape(SoftCanvas.Ball(hx + 13f, hy - 1f, 3.4f, 4.4f), C("0c0814", "1a1426", "1a1426"), false);
            s.Dot(hx + 2.6f, hy - 2f, 3, 3, "ff4a9a").Dot(hx + 12f, hy - 2f, 3, 3, "ff4a9a").Dot(hx + 3.4f, hy - 1f, 1, 1, "ffffff").Dot(hx + 13f, hy - 1f, 1, 1, "ffffff").Dot(hx + 8f, hy - 7f, 2, 2, "1a1426");
            for (int i = 0; i < 6; i++) s.Dot(hx + i * 3f, hy - 12f, 1, 3, "1a1426").Dot(hx + i * 3f, hy - 13f - jaw, 1, 2, "a89a90");
            s.Dot(hx - 8f, hy + 8f, 1, 5, "a89a90").Dot(hx - 7f, hy + 7f, 4, 1, "a89a90").Dot(hx - 4f, hy + 4f, 1, 3, "a89a90");
            // le bras de devant, la main levée
            s.Shape(SoftCanvas.Ball(70f, 56f + b, 5.4f, 5f), bone).Shape(SoftCanvas.Limb(70f, 55f + b, 85f, 42f + arm, 3.6f, 3f), bone).Shape(SoftCanvas.Limb(85f, 42f + arm, 93f, 62f + arm, 3f, 2.6f), bone);
            for (int i = 0; i < 5; i++)
            {
                float ang = (35f + i * 30f) * Pi / 180f, fx = 94f + Cos(ang) * 8f, fy = 66f + arm + Sin(ang) * 9f;
                s.Shape(SoftCanvas.Limb(94f, 66f + arm, fx, fy, 2.2f, 1.7f), bone).Shape(SoftCanvas.Limb(fx, fy, fx + 3f, fy + (i == 0 ? -3f : 5f), 1.6f, 0.9f), bone);
            }
            return s;
        }

        /// <summary>Un petit feu follet en forme de crâne.</summary>
        static SoftCanvas Wisp(float a)
        {
            var s = new SoftCanvas(24, 28, "3a1030");
            for (int i = 0; i < 4; i++) { float x = 6f + i * 4f; s.Shape(SoftCanvas.Tri(x - 3f, 12f, x + Sin(a + i) * 2f - 2f, 23f - Mathf.Abs(i - 1.5f) * 3f + Sin(a + i * 2f) * 2f, x + 3f, 12f), C("8a1a5a", "ff4a9a", "ffd0e8")); }
            s.Shape(SoftCanvas.Ball(12f, 10f, 8f, 7f), C("a89a90", "f0e6da", "ffffff")).Shape(SoftCanvas.Box(13f, 4.6f, 4.4f, 2.4f, 1f), C("a89a90", "f0e6da", "ffffff"));
            return s.Dot(11f, 8f, 3, 4, "3a1030").Dot(16f, 8f, 3, 4, "3a1030").Dot(12f, 9f, 1, 1, "ff4a9a").Dot(17f, 9f, 1, 1, "ff4a9a").Dot(12f, 3f, 1, 2, "3a1030").Dot(15f, 3f, 1, 2, "3a1030");
        }

        // ------------------------------------------------------------------ Orochi : le dévoreur de mondes

        static SoftCanvas Orochi(float a)
        {
            var s = new SoftCanvas(148, 116, "0c0a1e");
            var skin = C("1c2a4a", "2e4a72", "5a86b0");
            var back = C("141c38", "22345a", "3c5c88");
            var belly = C("a83a5a", "e8647a", "ffb8a8");
            var fin = C("6a1a6a", "b83ab0", "ff9af0");
            var horn = C("b89a68", "f0dcb0", "ffffff");

            void Head(float x, float y, float k, string eye, float open, string[] c)
            {
                s.Shape(SoftCanvas.Tri(x - 4f * k, y + 3f * k, x - 14f * k, y + 12f * k, x - 5f * k, y - 3f * k), fin).Shape(SoftCanvas.Tri(x - 5f * k, y, x - 15f * k, y + 2f * k, x - 4f * k, y - 5f * k), fin);
                s.Shape(SoftCanvas.Limb(x - 1f * k, y + 5f * k, x - 8f * k, y + 14f * k, 1.9f * k, 0.8f * k), horn).Shape(SoftCanvas.Limb(x + 3f * k, y + 5f * k, x - 1f * k, y + 14f * k, 1.7f * k, 0.7f * k), horn);
                s.Shape(SoftCanvas.Limb(x + 1f * k, y - 4f * k, x + 11f * k, y - (5f + open) * k, 2.8f * k, 1.6f * k), belly);
                s.Shape(SoftCanvas.Limb(x, y, x + 12f * k, y - 0.6f * k, 6f * k, 3.4f * k), c);
                s.Dot(x + 11f * k, y - 4.6f * k, 1, 3, "ffffff").Dot(x + 7f * k, y - 4.6f * k, 1, 2, "ffffff").Dot(x + 14f * k, y + 1f * k, 1, 1, "0c0a1e");
                s.Dot(x + 2f * k, y + 1f * k, Mathf.CeilToInt(3.4f * k), Mathf.CeilToInt(2.4f * k), eye).Dot(x + 3.4f * k, y + 1f * k, 1, Mathf.CeilToInt(2.4f * k), "0c0a1e").Dot(x + 1f * k, y + 4f * k, Mathf.CeilToInt(5f * k), 1, "0c0a1e");
            }
            void Neck(float x0, float y0, float x1, float y1, float bend, float phase, float r, float k, string eye, string[] c)
            {
                const int N = 8;
                float sway = Sin(a + phase) * 2.6f, open = 1.5f + Mathf.Max(0f, Sin(a + phase)) * 3f;
                float X(float t) => Mathf.Lerp(x0, x1 + sway, t) + Sin(t * Pi) * bend; float Y(float t) => Mathf.Lerp(y0, y1 + sway * 0.5f, t * (2f - t) * 0.6f + t * 0.4f);
                for (int i = 0; i < N; i++)
                {
                    float t = i / (float)N, u = (i + 1) / (float)N, rr = Mathf.Lerp(r, r * 0.62f, t);
                    s.Shape(SoftCanvas.Tri(X(t) - rr, Y(t) - 1f, X(t) - rr - 4.6f * k, Y(t) + 5f * k, X(u) - rr * 0.8f, Y(u)), fin);
                    s.Shape(SoftCanvas.Limb(X(t), Y(t), X(u), Y(u), rr, rr * 0.96f), c, i % 2 == 0, (x, y) => x > Mathf.Lerp(X(t), X(u), (y - Y(t)) / (Y(u) - Y(t) + 0.01f)) + rr * 0.4f ? belly : null);
                }
                Head(X(1f) + 2f * k, Y(1f) + 2f * k, k, eye, open, c);
            }

            // la queue et le corps enroulé
            s.Shape(SoftCanvas.Limb(30f, 10f, 10f, 14f + Sin(a) * 2f, 7f, 4f), back).Shape(SoftCanvas.Limb(10f, 14f + Sin(a) * 2f, 5f, 28f + Sin(a) * 3f, 4f, 1.2f), back);
            Neck(44f, 22f, 30f, 72f, -10f, 0.6f, 7f, 0.86f, "8aff6a", back);
            Neck(80f, 22f, 112f, 62f, 12f, 2.1f, 7f, 0.86f, "6ad0ff", back);
            s.Shape(SoftCanvas.Ball(62f, 15f, 42f, 13f), back).Shape(SoftCanvas.Ball(62f, 22f, 31f, 13f), skin, true, (x, y) => Mathf.Repeat(x + y * 0.4f, 8f) < 1.4f ? back : null);
            Neck(52f, 26f, 50f, 88f, -13f, 1.4f, 8f, 1f, "ffe04a", skin);
            Neck(76f, 26f, 98f, 84f, 9f, 3.3f, 8f, 1f, "ff9a4a", skin);
            Neck(66f, 26f, 76f, 94f, 14f, 4.6f, 9.4f, 1.28f, "ff3a5a", skin);
            s.Shape(SoftCanvas.Limb(28f, 7.6f, 96f, 7.6f, 7f, 6f), skin, true, (x, y) => y < 6f ? belly : Mathf.Repeat(x, 9f) < 1.4f ? back : null);
            for (int i = 0; i < 5; i++) s.Dot(40f + i * 11f, 24f + Sin(i * 2f) * 5f, 2, 2, "ff5ae0");
            return s;
        }
    }
}
