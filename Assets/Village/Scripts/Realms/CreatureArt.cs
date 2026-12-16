using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// Les dessins des 20 créatures des autres mondes et des cinq grands ennemis.
    /// Chacune est vue de profil, tournée vers la droite, en 4 images (le jeu la retourne quand elle va à gauche).
    /// Ryūzan et Titan-9 reprennent la silhouette d'une créature, avec des cornes et des crocs d'oni. Les autres grands yokai sont dans YokaiBossArt.
    /// </summary>
    public static class CreatureArt
    {
        const float Pi = Mathf.PI;
        static string[] C(string dark, string mid, string light) => new[] { dark, mid, light };
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

        /// <summary>Les 4 images d'une créature (null = pas dessinée ici).</summary>
        public static Sprite[] Frames(string id)
        {
            if (cache.TryGetValue(id, out var s) && s != null && s[0] != null) return s;
            if (Draw(id, 0) == null) return null;
            s = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                var c = Draw(id, f);
                s[f] = c.c.ToSprite(id + "_" + f, new Vector2(0.5f, 1.5f / c.H));
            }
            return cache[id] = s;
        }

        static SoftCanvas Draw(string id, int f)
        {
            float a = f / 4f * Pi * 2f;
            switch (id)
            {
                case "Boulotte": return Moss(a);
                case "Cailloupin": return StoneRabbit(a);
                case "Plumeau": return Bird(a);
                case "Champidou": return Mushroom(a, 1f, false);
                case "Rongecable": return Mouse(a);
                case "Boulon": return Bot(a);
                case "Gobeflaque": return Frog(a);
                case "Noctille": return Bat(a);
                case "Givrelune": return Wolf(a);
                case "Cornecristal": return Ibex(a);
                case "Neochat": return Cat(a);
                case "Meduvolt": return Jelly(a);
                case "Pinceroc": return Crab(a);
                case "Ondulys": return Serpent(a);
                case "Glaciaire": return Golem(a, 1f, false);
                case "Aurorelle": return Moth(a);
                case "Umbrave": return Panther(a, 1f, false);
                case "Kabutron": return Mecha(a, 1f, false);
                case "Solyphee": return Phoenix(a);
                case "Tatsunami": return Dragon(a, 1f, false);
                // Les grands ennemis
                case "Titan9": return Mecha(a, 1.5f, true);
                case "Ryuzan": return Dragon(a, 1.45f, true);
                default: return YokaiBossArt.Draw(id, a);
            }
        }

        static float Sin(float v) => Mathf.Sin(v);
        static float Abs(float v) => Mathf.Abs(v);
        static int Up(float v) => Mathf.CeilToInt(v);

        // ------------------------------------------------------------------ Les petites (communes)

        static SoftCanvas Moss(float a)
        {
            var s = new SoftCanvas(24, 24, "1c3420");
            float sq = Sin(a) * 0.7f;
            var green = C("3f7a3a", "62a84a", "a0d870");
            s.Shape(SoftCanvas.Limb(11f, 15f, 14f + Sin(a) * 0.8f, 20f, 0.7f, 0.5f), C("3f7a3a", "4f9040", "62a84a"));
            s.Shape(SoftCanvas.Ball(16.5f + Sin(a), 20f, 3.2f, 1.7f), C("5a9a3a", "86c850", "c0f088")).Shape(SoftCanvas.Ball(11.5f + Sin(a), 20.6f, 2.4f, 1.4f), C("5a9a3a", "86c850", "c0f088"));
            s.Shape(SoftCanvas.Ball(12f, 8f - sq * 0.4f, 8.6f + sq * 0.6f, 6.8f - sq), green);
            s.Dot(5f, 10f, 2, 1, "a0d870").Dot(9f, 13f, 2, 1, "c0f088").Dot(16f, 12f, 2, 1, "a0d870");
            return s.Eye(13f, 8f, 2, 3, "1c2418").Eye(17f, 8f, 2, 3, "1c2418").Dot(15f, 6f, 2, 1, "1c3420").Dot(11f, 6f, 2, 1, "f29a8a").Dot(19f, 6f, 1, 1, "f29a8a");
        }

        static SoftCanvas StoneRabbit(float a)
        {
            var s = new SoftCanvas(26, 28, "2a2734");
            float hop = Mathf.Max(0f, Sin(a)) * 2.4f;
            var stone = C("6b6878", "928ea2", "c4c0d0");
            s.Shape(SoftCanvas.Ball(4.5f, 8f + hop, 2.6f, 2.4f), C("8fa86a", "a8c47c", "cce49c"));
            s.Shape(SoftCanvas.Limb(12f, 16f + hop, 9f - Sin(a) * 0.8f, 24f + hop, 2f, 1.4f), C("565363", "7c788c", "a29eb2"));
            s.Shape(SoftCanvas.Limb(16f, 17f + hop, 16f - Sin(a) * 0.8f, 25f + hop, 2.1f, 1.5f), stone);
            s.Shape(SoftCanvas.Ball(8f, 3.2f + hop * 0.6f, 4f, 2f), stone);
            s.Shape(SoftCanvas.Box(11f, 8f + hop, 7f, 5.4f, 4f), stone).Shape(SoftCanvas.Box(16f, 13.5f + hop, 5.6f, 4.8f, 3.4f), stone);
            s.Shape(SoftCanvas.Ball(16.5f, 3f + hop * 0.8f, 2.6f, 1.8f), stone);
            s.Dot(8f, 11f + hop, 3, 1, "8fa86a").Dot(7f, 10f + hop, 2, 1, "8fa86a").Dot(10f, 6f + hop, 3, 1, "6b6878").Dot(12f, 5f + hop, 1, 2, "6b6878");
            return s.Eye(17f, 13f + hop, 2, 3, "2a2030").Dot(21f, 12f + hop, 1, 1, "f2a0a8").Dot(19f, 11f + hop, 1, 1, "f2a0a8");
        }

        static SoftCanvas Bird(float a)
        {
            var s = new SoftCanvas(26, 24, "4a3020");
            float flap = Sin(a) * 3.4f, y = 2.5f + Sin(a + 1.2f) * 1f;
            var down = C("e0a83a", "ffd460", "fff2b0");
            s.Shape(SoftCanvas.Limb(4f, 9f + y, 1.6f, 12f + y, 1.6f, 0.7f), C("c08028", "e0a83a", "ffd460"));
            s.Dot(11f, 1f + y, 1, 3, "e0743a").Dot(15f, 1f + y, 1, 3, "e0743a");
            s.Shape(SoftCanvas.Ball(12f, 10f + y, 8.4f, 7.4f), down).Shape(SoftCanvas.Ball(14f, 7.4f + y, 5f, 4f), C("f4dc98", "fffbe8", "ffffff"), false);
            s.Shape(SoftCanvas.Limb(8f, 11f + y, 5.5f, 11f + y + flap, 3f, 1.6f), C("c08028", "f0b848", "ffe48a"));
            s.Shape(SoftCanvas.Tri(19f, 12.6f + y, 24.5f, 10.2f + y, 19f, 8.4f + y), C("c85a28", "f0823c", "ffb070"));
            s.Dot(11f, 18f + y, 1, 3, "e0743a").Dot(13f, 18f + y, 1, 2, "ffb070");
            return s.Eye(15f, 11f + y, 2, 3, "2a1a18").Dot(13f, 9f + y, 2, 1, "ffa890");
        }

        static SoftCanvas Mushroom(float a, float k, bool king)
        {
            var s = new SoftCanvas(Up(26 * k), Up((king ? 32 : 26) * k), king ? "2a1030" : "3a1c24", k);
            float b = Abs(Sin(a)) * 1f, step = Sin(a) * 1.4f;
            var cap = king ? C("6a1f8a", "a03cc0", "e080f0") : C("a82a30", "dc4a44", "ff8a70");
            var stalk = C("d4bc98", "f4e6cc", "ffffff");
            s.Shape(SoftCanvas.Ball(9.5f - step * 0.5f, 2.4f, 2.8f, 1.6f), stalk).Shape(SoftCanvas.Ball(16f + step * 0.5f, 2.4f, 2.8f, 1.6f), stalk);
            if (king) { s.Shape(SoftCanvas.Limb(6f, 8f + b, 2.4f, 5f + b + step, 1.6f, 1.4f), stalk); s.Shape(SoftCanvas.Limb(20f, 8f + b, 23.4f, 6f + b - step, 1.6f, 1.4f), stalk); }
            s.Shape(SoftCanvas.Box(13f, 7f + b, 5.8f, 5f, 3.6f), stalk);
            s.Shape((x, y) => Mathf.Max(SoftCanvas.Ball(13f, 12f + b, 11.4f, 10.4f)(x, y), 11f + b - y), cap);
            foreach (var (x, y, r) in new[] { (7f, 15.5f, 1.8f), (13.5f, 18.6f, 2.2f), (19.5f, 14.8f, 1.6f) })
                s.Shape(SoftCanvas.Ball(x, y + b, r, r * 0.85f), king ? C("e8c84a", "ffe88a", "ffffff") : C("f0d8c8", "fff4ea", "ffffff"), false);
            if (king)
            {
                var gold = C("b8862a", "ffcf5a", "fff3b0");
                s.Shape(SoftCanvas.Box(13f, 23.2f + b, 4.6f, 1.4f, 0.4f), gold);
                foreach (float x in new[] { 9.6f, 13f, 16.4f }) s.Shape(SoftCanvas.Tri(x - 1.5f, 24f + b, x, 28f + b, x + 1.5f, 24f + b), gold);
                s.Dot(13f, 23f + b, 2, 2, "e0485a");
                s.Eye(13f, 7.6f + b, 4, 4, "ffe04a").Eye(17f, 7.6f + b, 4, 4, "ffe04a").Dot(14f, 8f + b, 2, 2, "3a1030").Dot(18f, 8f + b, 2, 2, "3a1030");
                s.Dot(12.6f, 10f + b, 4, 1, "2a1030").Dot(17f, 10f + b, 4, 1, "2a1030").Dot(13.6f, 4.4f + b, 9, 2, "6a1f3a").Dot(14f, 4.8f + b, 2, 1, "ffffff").Dot(16.8f, 4.8f + b, 2, 1, "ffffff");
                return s;
            }
            return s.Eye(13f, 6f + b, 2, 3, "2a1620").Eye(16.5f, 6f + b, 2, 3, "2a1620").Dot(11f, 5f + b, 2, 1, "f29a8a").Dot(18f, 5f + b, 1, 1, "f29a8a");
        }

        static SoftCanvas Mouse(float a)
        {
            var s = new SoftCanvas(34, 20, "22182e");
            float step = Sin(a) * 1.2f, w = Sin(a + 1f);
            var fur = C("6a4a8a", "9070b4", "bca0dc");
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Limb(9f - i * 2f, 5f + i * 0.6f + w * i * 0.3f, 7f - i * 2f, 5.6f + i * 0.6f + w * (i + 1) * 0.3f, 0.6f, 0.6f), C("20222e", "34384c", "5a6080"));
            s.Shape(SoftCanvas.Box(2.4f, 8.4f + w * 1.2f, 1.7f, 1.8f, 0.4f), C("4a5070", "7a84a8", "c0cae8")).Dot(0.6f, 11f + w * 1.2f, 1, 2, "ffd24a").Dot(3f, 11f + w * 1.2f, 1, 2, "ffd24a");
            s.Shape(SoftCanvas.Ball(12f + step, 2.4f, 2.2f, 1.3f), C("c88898", "f0b4c0", "ffd8e0")).Shape(SoftCanvas.Ball(20f - step, 2.4f, 2.2f, 1.3f), C("c88898", "f0b4c0", "ffd8e0"));
            s.Shape(SoftCanvas.Ball(15f, 7.4f, 7.6f, 5.2f), fur);
            s.Shape(SoftCanvas.Ball(20f, 14.6f, 3.6f, 3.6f), fur).Shape(SoftCanvas.Ball(20f, 14.6f, 2f, 2f), C("c88898", "f0b4c0", "ffd8e0"), false);
            s.Shape(SoftCanvas.Ball(24f, 8f, 5.6f, 4.6f), fur).Shape(SoftCanvas.Ball(28f, 6.8f, 2.6f, 2f), C("b898d0", "e0d0f0", "ffffff"), false);
            s.Dot(30f, 7f, 2, 2, "f08098").Dot(14f, 9f, 3, 1, "4ae8f0").Dot(12f, 7f, 2, 1, "4ae8f0").Dot(17f, 6f, 1, 1, "4ae8f0");
            return s.Eye(25f, 8f, 2, 3, "201428").Dot(29f, 4.6f, 1, 1, "ffffff");
        }

        static SoftCanvas Bot(float a)
        {
            var s = new SoftCanvas(24, 28, "141826");
            float y = Abs(Sin(a)) * 0.8f;
            var steel = C("6a7490", "a0acc8", "e4ecfa");
            s.Shape(SoftCanvas.Ball(12f, 4.4f, 4.6f, 4f), C("20243a", "3a405c", "6a7494")).Shape(SoftCanvas.Ball(12f, 4.4f, 1.8f, 1.6f), steel, false);
            s.Turn(Sin(a) * 4f, 12f, 6f);
            s.Shape(SoftCanvas.Limb(5f, 12f + y, 2.4f, 8f + y + Sin(a) * 1.4f, 1.2f, 1.4f), steel).Shape(SoftCanvas.Limb(19f, 12f + y, 21.6f, 8f + y - Sin(a) * 1.4f, 1.2f, 1.4f), steel);
            s.Shape(SoftCanvas.Limb(12f, 20f + y, 12f, 24f + y, 0.6f, 0.6f), steel).Shape(SoftCanvas.Ball(12f, 25f + y, 1.6f, 1.6f), C("c83a5a", "ff6a80", "ffc0c8"));
            s.Shape(SoftCanvas.Box(12f, 14f + y, 7.8f, 6.4f, 2.4f), steel).Shape(SoftCanvas.Box(13f, 15f + y, 5.4f, 3.6f, 1.4f), C("0e1a2a", "14283a", "1e3a50"));
            s.Dot(12f, 14f + y, 3, 3, "4ae8f0").Dot(16f, 14f + y, 2, 3, "4ae8f0").Dot(12f, 16f + y, 1, 1, "ffffff").Dot(16f, 16f + y, 1, 1, "ffffff").Dot(12f, 9f + y, 5, 1, "ffcf5a").Dot(6f, 18f + y, 1, 1, "56607e").Dot(6f, 9f + y, 1, 1, "56607e");
            return s.Turn(0f);
        }

        static SoftCanvas Frog(float a)
        {
            var s = new SoftCanvas(32, 22, "14304a");
            float sq = Sin(a) * 0.8f;
            var skin = C("2f7aa8", "4aa8d8", "94dcf8");
            s.Shape(SoftCanvas.Ball(16f, 1.8f, 14f + sq, 1.4f), C("5ab0d8", "8ad4f0", "d4f6ff"), false);
            s.Shape(SoftCanvas.Limb(8f, 6f, 2.4f, 10f + Sin(a + 1f) * 2f, 2.6f, 0.8f), skin);
            s.Shape(SoftCanvas.Ball(16f, 7.6f - sq * 0.3f, 10.6f + sq * 0.5f, 6.4f - sq * 0.7f), skin).Shape(SoftCanvas.Ball(18f, 4.6f, 7.4f, 3f), C("b4d8c8", "e4fbe8", "ffffff"), false);
            s.Shape(SoftCanvas.Ball(14f, 14.6f - sq, 3f, 3f), skin).Shape(SoftCanvas.Ball(21.4f, 14.6f - sq, 3f, 3f), skin);
            s.Shape(SoftCanvas.Ball(9f, 2.6f, 3f, 1.6f), skin).Shape(SoftCanvas.Ball(23f, 2.6f, 3f, 1.6f), skin);
            s.Dot(13f, 7f, 12, 1, "14304a").Dot(12f, 8f, 1, 1, "14304a").Dot(25f, 8f, 1, 1, "14304a").Dot(8f, 11f, 2, 1, "94dcf8").Dot(6f, 8f, 1, 1, "94dcf8");
            return s.Eye(14f, 14f - sq, 2, 3, "14203a").Eye(21f, 14f - sq, 2, 3, "14203a");
        }

        static SoftCanvas Bat(float a)
        {
            var s = new SoftCanvas(36, 28, "1a1228");
            float flap = Sin(a), y = 8f - flap * 1.6f;
            var skin = C("3a2c5c", "5c4a8c", "8a78c0");
            foreach (float side in new[] { -1f, 1f })
            {
                float cx = 18f, tip = cx + side * 15.5f;
                s.Shape(SoftCanvas.Tri(cx + side * 3f, y + 10f, tip, y + 8f + flap * 6f, cx + side * 5f, y + 2f), C("2c2046", "48386e", "6a5898"));
                s.Shape(SoftCanvas.Limb(cx + side * 4f, y + 9.4f, tip, y + 8.4f + flap * 6f, 0.9f, 0.5f), skin);
                s.Shape(SoftCanvas.Tri(cx + side * 1.4f, y + 12f, cx + side * 4.6f, y + 18f, cx + side * 6f, y + 11f), skin);
            }
            s.Shape(SoftCanvas.Ball(18f, y + 7f, 6.6f, 6.2f), skin).Shape(SoftCanvas.Ball(18f, y + 4.6f, 4f, 3f), C("a090c8", "d8ccec", "ffffff"), false);
            return s.Eye(16f, y + 7.6f, 2, 3, "ffe04a").Eye(20.6f, y + 7.6f, 2, 3, "ffe04a").Dot(17f, y + 4f, 1, 2, "ffffff").Dot(20f, y + 4f, 1, 2, "ffffff");
        }

        // ------------------------------------------------------------------ Les animaux à quatre pattes

        /// <summary>Quatre pattes qui marchent et un corps. Renvoie la hauteur du dos.</summary>
        static void Legs(SoftCanvas s, float a, float back, float front, float hip, float thick, string[] fur, string[] foot, bool far)
        {
            foreach (var (x, p) in far ? new[] { (back + 3f, Pi), (front + 2f, 0f) } : new[] { (back - 1f, 0f), (front - 2f, Pi) })
            {
                float swing = Sin(a + p) * 2.4f, lift = Mathf.Max(0f, Mathf.Cos(a + p)) * 1.6f;
                s.Shape(SoftCanvas.Limb(x, hip, x + swing, 2.6f + lift, thick, thick * 0.6f), far ? new[] { fur[0], fur[0], fur[1] } : fur, true, (px, py) => py < 4.6f + lift ? foot : null);
            }
        }

        static SoftCanvas Wolf(float a)
        {
            var s = new SoftCanvas(50, 40, "1c2a48");
            float b = Abs(Sin(a)) * 0.9f, hip = 13f + b;
            var fur = C("8aa6cc", "d4e4f6", "ffffff");
            var dark = C("4a6496", "6e8cc0", "a0bce4");
            s.Shape(SoftCanvas.Limb(12f, hip + 2f, 3.6f, hip + 8f + Sin(a) * 1.6f, 3.4f, 2f), fur, true, (x, y) => x < 5.6f ? dark : null);
            Legs(s, a, 13f, 29f, hip, 2.7f, fur, dark, true);
            Legs(s, a, 13f, 29f, hip, 2.8f, fur, dark, false);
            s.Shape(SoftCanvas.Limb(14f, hip + 1.5f, 29f, hip + 2.6f, 5.4f, 6f), fur, true, (x, y) => y > hip + 4.6f ? dark : null);
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(24f + i * 2.4f, hip + 6f, 24f + i * 2f, hip + 12.4f - i % 2 * 1.6f, 29f + i * 2f, hip + 7f), fur);
            float hx = 36f, hy = hip + 10f;
            s.Shape(SoftCanvas.Tri(hx - 5f, hy + 2f, hx - 4.4f, hy + 10.6f, hx - 0.4f, hy + 4.4f), dark).Shape(SoftCanvas.Tri(hx - 1f, hy + 3.4f, hx + 1.4f, hy + 11f, hx + 4f, hy + 2.6f), fur);
            s.Shape(SoftCanvas.Ball(hx + 5.6f, hy - 1.8f, 4.6f, 2.8f), fur).Shape(SoftCanvas.Ball(hx, hy, 5.8f, 5f), fur, true, (x, y) => y > hy + 1.6f ? dark : null).Shape(SoftCanvas.Ball(hx + 4.6f, hy - 1.6f, 3.8f, 2f), fur, false);
            s.Dot(hx + 9f, hy - 1.4f, 2, 2, "1c2a48").Dot(hx - 2f, hy + 2.6f, 3, 1, "bff4ff").Dot(hx - 1f, hy + 3.6f, 1, 1, "bff4ff");
            return s.Dot(hx + 1f, hy, 3, 2, "1c2a48").Dot(hx + 2f, hy, 2, 1, "4ae8ff");
        }

        static SoftCanvas Ibex(float a)
        {
            var s = new SoftCanvas(46, 46, "2c1e1c");
            float b = Abs(Sin(a)) * 0.8f, hip = 14f + b;
            var fur = C("7a5540", "a87c5c", "d8b08a");
            var white = C("cfc2b4", "f4ece2", "ffffff");
            var crystal = C("5a7ad8", "8fc4ff", "eefaff");
            s.Shape(SoftCanvas.Limb(9f, hip + 4f, 6f, hip + 6.6f, 2f, 1.2f), white);
            Legs(s, a, 12f, 27f, hip, 2.4f, fur, C("3a2a28", "5a443c", "7a6254"), true);
            Legs(s, a, 12f, 27f, hip, 2.5f, fur, C("3a2a28", "5a443c", "7a6254"), false);
            s.Shape(SoftCanvas.Limb(13f, hip + 2f, 27f, hip + 2.8f, 5.6f, 5.8f), fur, true, (x, y) => y < hip - 0.8f ? white : null);
            s.Shape(SoftCanvas.Limb(28f, hip + 4f, 32f, hip + 11f, 4.6f, 3.6f), fur);
            s.Shape(SoftCanvas.Ball(30f, hip + 3f, 4f, 5f), white);
            float hx = 33f, hy = hip + 13f;
            // Les cornes de cristal, en arrière
            foreach (float o in new[] { 1.6f, 0f })
                for (int i = 0; i < 5; i++)
                {
                    float t = i / 5f, u = (i + 1) / 5f;
                    s.Shape(SoftCanvas.Limb(hx - 1f + o - 9f * t * t, hy + 4f + 11f * Sin(t * 1.9f), hx - 1f + o - 9f * u * u, hy + 4f + 11f * Sin(u * 1.9f), 2.2f - t * 1.4f, 2.2f - u * 1.4f), o > 0f ? C("3a52a0", "5a7ad8", "8fc4ff") : crystal);
                }
            s.Shape(SoftCanvas.Tri(hx - 4f, hy + 1f, hx - 9f, hy + 3f, hx - 3.4f, hy + 4f), fur);
            s.Shape(SoftCanvas.Limb(hx, hy + 1f, hx + 6f, hy - 3f, 4.2f, 2.8f), fur, true, (x, y) => x > hx + 4.4f ? white : null);
            s.Shape(SoftCanvas.Tri(hx + 3f, hy - 5f, hx + 4f, hy - 10f, hx + 6f, hy - 5f), white);
            return s.Dot(hx + 8f, hy - 2.4f, 1, 2, "2c1e1c").Eye(hx + 1f, hy + 0.4f, 2, 3, "2a1a18").Dot(20f, hip + 4f, 2, 2, "8fc4ff").Dot(16f, hip + 6f, 1, 1, "eefaff");
        }

        static SoftCanvas Cat(float a)
        {
            var s = new SoftCanvas(46, 40, "0c0e1c");
            float b = Abs(Sin(a)) * 0.8f, hip = 11f + b;
            var fur = C("1c2040", "2e3462", "565ea0");
            string cyan = "4af0f8", pink = "ff5ac8";
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f, u = (i + 1) / 6f;
                float X(float k) => 10f - 6f * Sin(k * 2.4f); float Y(float k) => hip + 3f + k * 17f;
                s.Shape(SoftCanvas.Limb(X(t) + Sin(a) * t * 1.6f, Y(t), X(u) + Sin(a) * u * 1.6f, Y(u), 1.9f, 1.7f), i == 5 ? C("c02a90", pink, "ffc0ea") : i % 2 == 1 ? C("1a90a8", cyan, "ffffff") : fur);
            }
            Legs(s, a, 13f, 26f, hip, 2.2f, fur, C("1a90a8", cyan, "c8ffff"), true);
            Legs(s, a, 13f, 26f, hip, 2.3f, fur, C("1a90a8", cyan, "c8ffff"), false);
            s.Shape(SoftCanvas.Limb(13f, hip + 1.5f, 26f, hip + 2f, 4.6f, 4.8f), fur, true, (x, y) => Mathf.Repeat(x + (y - hip) * 0.5f, 5f) < 1.1f && y > hip + 0.6f ? C("1a90a8", cyan, "c8ffff") : null);
            float hx = 32f, hy = hip + 8.6f;
            s.Shape(SoftCanvas.Tri(hx - 5.6f, hy + 2f, hx - 5f, hy + 10f, hx - 0.8f, hy + 4.4f), fur).Shape(SoftCanvas.Tri(hx + 1f, hy + 4.4f, hx + 4.4f, hy + 10f, hx + 5.4f, hy + 2f), fur);
            s.Shape(SoftCanvas.Tri(hx + 2.2f, hy + 4f, hx + 4f, hy + 8f, hx + 4.6f, hy + 3f), C("c02a90", pink, "ffc0ea"), false);
            s.Shape(SoftCanvas.Ball(hx, hy, 6.6f, 5.6f), fur).Shape(SoftCanvas.Ball(hx + 3.4f, hy - 2.2f, 2.8f, 1.8f), C("4a5290", "8a94d0", "c8d0f8"), false);
            s.Dot(hx - 2f, hy + 3f, 4, 1, pink);
            return s.Dot(hx - 0.6f, hy - 0.4f, 3, 3, cyan).Dot(hx + 0.4f, hy - 0.4f, 1, 3, "0c0e1c").Dot(hx + 4f, hy - 0.4f, 2, 3, cyan).Dot(hx + 4f, hy - 0.4f, 1, 3, "0c0e1c").Dot(hx + 5.6f, hy - 1.8f, 1, 1, pink);
        }

        static SoftCanvas Panther(float a, float k, bool boss)
        {
            var s = new SoftCanvas(Up(58 * k), Up(44 * k), boss ? "0a0414" : "0e0a1e", k);
            float b = Abs(Sin(a)) * 1f, hip = 13f + b;
            var fur = boss ? C("140a26", "2c1650", "5a30a0") : C("1a1432", "32285a", "5c4e98");
            var flame = boss ? C("b01850", "ff4a7a", "ffd0d8") : C("5a30c0", "9a6aff", "e0ccff");
            string eye = boss ? "ffe04a" : "ff5a8a";
            for (int i = 0; i < 3; i++) s.Shape(SoftCanvas.Limb(12f - i * 3.4f, hip + 3f + i * 1.6f, 8.4f - i * 3.2f, hip + 5f + i * 2.4f + Sin(a + i) * 1.4f, 2.2f - i * 0.3f, 1.8f - i * 0.4f), i == 2 ? flame : fur);
            for (int i = 0; i < 6; i++) // des flammes le long du dos
            {
                float x = 14f + i * 3.6f, h = 5f + 2.4f * Sin(a + i * 1.7f);
                s.Shape(SoftCanvas.Tri(x - 2.4f, hip + 5f, x - 2.6f, hip + 8f + h, x + 2.6f, hip + 5f), flame);
            }
            Legs(s, a, 14f, 32f, hip, 2.9f, fur, flame, true);
            Legs(s, a, 14f, 32f, hip, 3f, fur, flame, false);
            s.Shape(SoftCanvas.Limb(15f, hip + 1.6f, 32f, hip + 2.6f, 5.4f, 6.2f), fur);
            float hx = 41f, hy = hip + 8f;
            s.Shape(SoftCanvas.Limb(34f, hip + 4f, hx - 1f, hy, 5f, 4f), fur, false);
            s.Shape(SoftCanvas.Ball(hx - 4f, hy + 5.4f, 2.4f, 2.6f), fur).Shape(SoftCanvas.Ball(hx + 1.6f, hy + 5.8f, 2.4f, 2.6f), fur);
            s.Shape(SoftCanvas.Ball(hx + 4.6f, hy - 2f, 4.4f, 3f), fur).Shape(SoftCanvas.Ball(hx, hy, 6.4f, 5.6f), fur);
            if (boss) foreach (float o in new[] { -3f, 2f }) s.Shape(SoftCanvas.Tri(hx + o - 1.6f, hy + 5f, hx + o - 3.4f, hy + 13f, hx + o + 2f, hy + 5.4f), flame);
            s.Dot(hx + 8f, hy - 0.8f, 2, 1, "8a78c0").Dot(hx + 5f, hy - 4.2f, 1, 2, "ffffff").Dot(hx + 7.4f, hy - 4.2f, 1, 2, "ffffff");
            s.Dot(hx + 0.6f, hy + 0.2f, Up(3 * k), Up(1.6f * k), eye).Dot(hx + 2f, hy + 0.2f, 1, Up(1.6f * k), "0a0414");
            return s.Dot(20f, hip + 3f, 2, 2, "9a6aff").Dot(26f, hip + 4f, 2, 1, "9a6aff").Dot(23f, hip + 1f, 1, 1, "9a6aff");
        }

        // ------------------------------------------------------------------ Les autres rares

        static SoftCanvas Jelly(float a)
        {
            var s = new SoftCanvas(34, 42, "102a4a");
            float y = 20f + Sin(a) * 1.4f, open = Sin(a) * 1f;
            var bell = C("3a8ad0", "6ad0f8", "d8faff");
            for (int i = 0; i < 5; i++)
            {
                float x = 8f + i * 4.5f;
                for (int j = 0; j < 4; j++)
                    s.Shape(SoftCanvas.Limb(x + Sin(a + i + j * 0.9f) * 1.6f, y - j * 4f, x + Sin(a + i + (j + 1) * 0.9f) * 1.6f, y - (j + 1) * 4f, 1.2f - j * 0.2f, 1f - j * 0.2f), i % 2 == 0 ? C("b048c8", "f080f0", "ffd0ff") : bell);
            }
            s.Shape((x, yy) => Mathf.Max(SoftCanvas.Ball(17f, y, 13f + open, 14f - open)(x, yy), y - 1f - yy), bell);
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Ball(7f + i * 5f, y + 0.4f, 2.8f, 2f), C("6ac0f0", "b4eeff", "ffffff"));
            s.Shape(SoftCanvas.Ball(17f, y + 8f, 4.6f, 3.4f), C("e0c040", "fff08a", "ffffff"), false);
            s.Dot(16f, y + 9f, 3, 1, "ffffff").Dot(15f, y + 7f, 3, 1, "ffffff").Dot(3f, y + 12f + open, 1, 3, "fff08a").Dot(4f, y + 11f + open, 1, 2, "fff08a").Dot(30f, y + 10f - open, 1, 3, "fff08a").Dot(29f, y + 12f - open, 1, 2, "fff08a");
            return s.Eye(19f, y + 3f, 2, 3, "102a4a").Eye(24f, y + 3f, 2, 3, "102a4a");
        }

        static SoftCanvas Crab(float a)
        {
            var s = new SoftCanvas(48, 36, "2a1418");
            float step = Sin(a) * 1.2f;
            var shell = C("a83a30", "e0644a", "ffa884");
            var rock = C("5a5668", "86829a", "b8b4c8");
            for (int i = 0; i < 3; i++)
            {
                s.Shape(SoftCanvas.Limb(16f - i * 2f, 8f, 8f - i * 1.6f + (i % 2 == 0 ? step : -step), 2.4f, 1.7f, 0.9f), shell);
                s.Shape(SoftCanvas.Limb(32f + i * 2f, 8f, 40f + i * 1.6f + (i % 2 == 0 ? -step : step), 2.4f, 1.7f, 0.9f), shell);
            }
            s.Shape(SoftCanvas.Ball(24f, 18f, 14f, 12f), rock).Shape(SoftCanvas.Ball(17f, 25f, 5f, 4.4f), rock).Shape(SoftCanvas.Ball(29f, 27f, 4.6f, 4f), rock);
            s.Shape(SoftCanvas.Tri(20f, 27f, 23f, 34f, 26f, 27f), C("4a9ad0", "8fd8f8", "f4feff")).Dot(13f, 20f, 4, 1, "8fa86a").Dot(12f, 21f, 3, 1, "a8c47c").Dot(32f, 23f, 4, 1, "8fa86a");
            s.Shape(SoftCanvas.Ball(25f, 9f, 13f, 5.6f), shell);
            s.Shape(SoftCanvas.Limb(34f, 10f, 40f, 15f + step, 2.2f, 2f), shell).Shape(SoftCanvas.Ball(41f, 19f + step, 5.4f, 4.8f), shell).Shape(SoftCanvas.Tri(40f, 19f + step, 46f, 24f + step, 47f, 18f + step), C("1a0a10", "2a1418", "2a1418"), false);
            s.Shape(SoftCanvas.Limb(14f, 10f, 8f, 14f - step, 2.2f, 2f), shell).Shape(SoftCanvas.Ball(6.6f, 17f - step, 4.4f, 4f), shell);
            s.Shape(SoftCanvas.Limb(27f, 12f, 27f, 16f, 0.8f, 0.8f), shell).Shape(SoftCanvas.Limb(32f, 12f, 32f, 16f, 0.8f, 0.8f), shell);
            return s.Dot(26f, 15f, 3, 3, "ffffff").Dot(31f, 15f, 3, 3, "ffffff").Dot(27f, 15f, 2, 2, "2a1418").Dot(32f, 15f, 2, 2, "2a1418").Dot(27f, 8f, 6, 1, "2a1418");
        }

        static SoftCanvas Serpent(float a)
        {
            var s = new SoftCanvas(48, 42, "0e2c34");
            var skin = C("1f7a78", "3ab8a4", "9af0d0");
            var fin = C("c86a3a", "ffa85a", "ffe0a0");
            float X(float t) => 4f + t * 30f; float Y(float t) => 5f + 4f * Sin(t * 9f + a) * (1f - t * 0.6f) + (t > 0.7f ? (t - 0.7f) * 52f : 0f);
            for (int i = 0; i < 16; i++)
            {
                float t = i / 16f, u = (i + 1) / 16f;
                if (i % 3 == 1) s.Shape(SoftCanvas.Tri(X(t) - 2.4f, Y(t) + 2f, X(t) - 2.4f, Y(t) + 7.4f, X(t) + 2.4f, Y(t) + 2f), fin);
                s.Shape(SoftCanvas.Limb(X(t), Y(t), X(u), Y(u), 1.4f + t * 3f, 1.4f + u * 3f), skin, i % 2 == 0, (x, y) => y < Mathf.Lerp(Y(t), Y(u), 0.5f) - 1.6f ? C("a8d8a0", "e0f8d0", "ffffff") : null);
            }
            float hx = X(1f) + 3f, hy = Y(1f) + 3f;
            s.Shape(SoftCanvas.Tri(hx - 3f, hy + 2f, hx - 10f, hy + 8f, hx - 5f, hy - 1f), fin).Shape(SoftCanvas.Tri(hx - 2f, hy + 4f, hx - 4f, hy + 12f, hx + 2f, hy + 4f), fin);
            s.Shape(SoftCanvas.Ball(hx + 4f, hy - 1.4f, 4.6f, 2.8f), skin).Shape(SoftCanvas.Ball(hx, hy, 5.8f, 4.8f), skin);
            s.Dot(hx + 8f, hy - 3.6f, 3, 1, "ff5a7a").Dot(hx + 7f, hy - 0.4f, 1, 1, "0e2c34");
            return s.Eye(hx + 1f, hy, 2, 3, "ffe04a").Dot(hx + 2f, hy, 1, 2, "0e2c34");
        }

        // ------------------------------------------------------------------ Les exceptionnelles

        static SoftCanvas Golem(float a, float k, bool boss)
        {
            var s = new SoftCanvas(Up(56 * k), Up(56 * k), boss ? "14102e" : "18305a", k);
            float b = Sin(a) * 0.8f, arm = Sin(a) * 2f;
            var ice = boss ? C("4a3a9a", "8a7ae0", "dcd4ff") : C("4a90c8", "96d4f4", "f0fcff");
            var deep = boss ? C("2a1f66", "4a3a9a", "8a7ae0") : C("2c5a94", "4a90c8", "96d4f4");
            string core = boss ? "ff5a8a" : "fff08a";
            foreach (var (x, y, h) in new[] { (16f, 40f, 11f), (23f, 44f, 10f), (36f, 42f, 11f) }) s.Shape(SoftCanvas.Tri(x - 3.4f, y + b, x - 2f, y + h + b, x + 4f, y + b), deep);
            s.Shape(SoftCanvas.Box(19f, 7f, 5.4f, 6f, 2f), deep).Shape(SoftCanvas.Box(35f, 7f, 5.4f, 6f, 2f), deep);
            s.Shape(SoftCanvas.Limb(10f, 32f + b, 6.4f, 16f + arm, 4.6f, 5.8f), deep);
            s.Shape(SoftCanvas.Box(27f, 26f + b, 15f, 15f, 6f), ice, true, (x, y) => Abs(x - 20f + (y - 26f) * 0.5f) < 0.9f || Abs(x - 37f - (y - 22f) * 0.4f) < 0.9f ? deep : null);
            s.Shape(SoftCanvas.Ball(28f, 23f + b, 4.6f, 4.6f), boss ? C("a01850", core, "ffd0e0") : C("e0b030", core, "ffffff"));
            s.Shape(SoftCanvas.Box(32f, 41f + b, 8.4f, 6.4f, 2.6f), ice).Shape(SoftCanvas.Tri(28f, 46f + b, 29f, 54f + b, 34f, 46f + b), ice).Shape(SoftCanvas.Tri(33f, 46f + b, 37f, 53f + b, 39f, 46f + b), ice);
            s.Shape(SoftCanvas.Limb(43f, 33f + b, 48f, 16f - arm, 5f, 6.2f), ice);
            s.Dot(32f, 40f + b, Up(3 * k), Up(2 * k), core).Dot(37f, 40f + b, Up(3 * k), Up(2 * k), core);
            return s.Dot(17f, 36f + b, 3, 1, "ffffff").Dot(16f, 35f + b, 1, 2, "ffffff").Dot(47f, 18f - arm, 2, 2, "ffffff");
        }

        static SoftCanvas Moth(float a)
        {
            var s = new SoftCanvas(62, 50, "2a1a4a");
            float f = 0.72f + 0.28f * Sin(a), y = 2f + Sin(a + 1f) * 1.4f;
            var wing = C("5a4ac8", "8f8af8", "d4e4ff");
            var rim = C("c84ab8", "ff8ae0", "ffd8f8");
            var glow = C("30b8a0", "7af8d0", "f0fff8");
            float cx = 31f;
            foreach (float side in new[] { -1f, 1f })
            {
                float W(float v) => cx + side * v * f;
                s.Shape(SoftCanvas.Ball(W(13f), 15f + y, 10f * f, 8f), wing, true, (x, yy) => Abs(x - cx) > 18f * f ? rim : null);
                s.Shape(SoftCanvas.Limb(W(13f), 9f + y, W(17f), 2f + y, 2.4f, 1.2f), rim);
                s.Shape(SoftCanvas.Ball(W(16f), 31f + y, 14f * f, 12f), wing, true, (x, yy) => { float dx = (x - W(16f)) / (14f * f), dy = (yy - 31f - y) / 12f; return dx * dx + dy * dy > 0.68f ? rim : null; });
                s.Shape(SoftCanvas.Ball(W(17f), 32f + y, 5f * f, 5f), glow).Shape(SoftCanvas.Ball(W(17f), 32f + y, 2.4f * f, 2.4f), C("2a1a4a", "2a1a4a", "4a3a7a"), false);
                s.Shape(SoftCanvas.Ball(W(12f), 15f + y, 2.6f * f, 2.6f), glow, false);
                for (int i = 0; i < 4; i++) s.Dot(cx + side * (2f + i * 1.6f), 37f + y + i * 1.8f, 1, 2, "2a1a4a");
                s.Dot(cx + side * 8f, 43f + y, 2, 2, "7af8d0");
            }
            s.Shape(SoftCanvas.Limb(cx, 12f + y, cx, 26f + y, 2.6f, 4f), C("b8a8d8", "f0e8ff", "ffffff")).Shape(SoftCanvas.Ball(cx, 32f + y, 5f, 4.8f), C("b8a8d8", "f0e8ff", "ffffff"));
            return s.Dot(cx - 2.6f, 31f + y, 2, 3, "2a1a4a").Dot(cx + 2.4f, 31f + y, 2, 3, "2a1a4a").Dot(cx - 2f, 18f + y, 4, 1, "ff8ae0").Dot(cx - 2f, 14f + y, 4, 1, "ff8ae0");
        }

        static SoftCanvas Mecha(float a, float k, bool boss)
        {
            var s = new SoftCanvas(Up(58 * k), Up(58 * k), "0e1020", k);
            float b = Abs(Sin(a)) * 1f, st = Sin(a) * 2f;
            var plate = boss ? C("7a1420", "c82c30", "ff7a5a") : C("6a1a34", "c03a58", "ff8a9a");
            var frame = C("2a2e48", "4a5278", "8a94c0");
            var gold = boss ? C("22263c", "3a405c", "6a7494") : C("b8862a", "ffcf5a", "fff3b0");
            string light = boss ? "ff4a3a" : "4af0f8";
            var beam = boss ? C("d02a2a", "ff6a4a", "ffffff") : C("1ab0d0", "6af4ff", "ffffff");
            // l'arme d'énergie, dans la main arrière
            if (boss)
            {
                // la massue à pointes des oni
                s.Shape(SoftCanvas.Limb(44f, 22f + st, 52f, 50f + st, 2f, 5f), C("2a2e48", "4a5278", "8a94c0"));
                for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Ball(47.6f + i * 1.2f + (i % 2 == 0 ? -2.4f : 2.4f), 32f + st + i * 4f, 1.3f, 1.3f), C("b89a68", "ffe08a", "ffffff"));
            }
            else s.Shape(SoftCanvas.Limb(45f, 24f + st, 55f, 48f + st, 1.5f, 1f), beam).Shape(SoftCanvas.Limb(43.4f, 20f + st, 45.4f, 25f + st, 1.6f, 1.6f), frame);
            s.Shape(SoftCanvas.Limb(22f, 16f + b, 19f - st, 6f, 3.4f, 3.2f), frame).Shape(SoftCanvas.Box(20f - st, 3.6f, 5f, 2.8f, 1f), plate);
            s.Shape(SoftCanvas.Limb(33f, 16f + b, 36f + st, 6f, 3.6f, 3.4f), frame).Shape(SoftCanvas.Box(37f + st, 3.6f, 5.4f, 2.8f, 1f), plate);
            s.Shape(SoftCanvas.Limb(16f, 31f + b, 10f, 18f - st, 3f, 3.4f), frame);
            foreach (float x in new[] { 19f, 27f, 35f }) s.Shape(SoftCanvas.Box(x, 16f + b, 4f, 4.6f, 1f), plate); // la jupe d'armure
            s.Shape(SoftCanvas.Box(27f, 27f + b, 11f, 8.6f, 3f), plate, true, (x, y) => Abs(Mathf.Repeat(y - b, 4.4f)) < 0.8f ? frame : null);
            s.Shape(SoftCanvas.Ball(29f, 28f + b, 3.4f, 3.4f), beam);
            s.Shape(SoftCanvas.Limb(38f, 31f + b, 43f, 21f + st, 3f, 3.4f), frame);
            s.Shape(SoftCanvas.Box(13f, 33f + b, 5.6f, 4.6f, 2f), plate).Shape(SoftCanvas.Box(41f, 33f + b, 5.6f, 4.6f, 2f), plate);
            s.Shape(SoftCanvas.Box(28f, 41f + b, 7f, 5.4f, 2.2f), frame).Shape((x, y) => Mathf.Max(SoftCanvas.Ball(28f, 43f + b, 10f, 8f)(x, y), 42.6f + b - y), plate).Shape(SoftCanvas.Box(28f, 43f + b, 11f, 1.3f, 0.6f), gold);
            if (boss)
            {
                // deux grandes cornes, et des crocs
                var ivory = C("b89a68", "f4e4c0", "ffffff");
                s.Shape(SoftCanvas.Limb(22f, 47f + b, 16f, 51f + b, 2.8f, 2.2f), ivory).Shape(SoftCanvas.Limb(16f, 51f + b, 16f, 56.6f + b, 2.2f, 0.7f), ivory);
                s.Shape(SoftCanvas.Limb(35f, 47f + b, 41f, 51f + b, 2.8f, 2.2f), ivory).Shape(SoftCanvas.Limb(41f, 51f + b, 42f, 56.6f + b, 2.2f, 0.7f), ivory);
                s.Shape(SoftCanvas.Tri(25f, 36.6f + b, 26f, 40.6f + b, 28f, 36.6f + b), ivory).Shape(SoftCanvas.Tri(32f, 36.6f + b, 34f, 40.6f + b, 35f, 36.6f + b), ivory);
            }
            else s.Shape(SoftCanvas.Limb(26f, 47f + b, 18f, 55f + b, 1.5f, 0.7f), gold).Shape(SoftCanvas.Limb(31f, 47f + b, 40f, 55f + b, 1.5f, 0.7f), gold).Shape(SoftCanvas.Ball(29f, 47f + b, 2f, 2f), gold);
            s.Dot(28f, 39.6f + b, Up(7 * k), Up(2 * k), light).Dot(30f, 40f + b, Up(2 * k), 1, "ffffff");
            return s.Dot(13f, 34f + b, 2, 2, light).Dot(41f, 34f + b, 2, 2, light);
        }

        static SoftCanvas Phoenix(float a)
        {
            var s = new SoftCanvas(74, 62, "5a1420");
            float f = Sin(a), y = 8f - f * 1.6f;
            var body = C("d8482a", "ff8a3a", "ffd870");
            var fire = C("f0a030", "ffe070", "ffffff");
            var red = C("9a1f30", "d8402e", "ff8a4a");
            for (int i = 0; i < 4; i++) // la traîne
            {
                float o = (i - 1.5f) * 3f;
                for (int j = 0; j < 4; j++)
                    s.Shape(SoftCanvas.Limb(26f - j * 6f, y + 14f + o * j * 0.35f + Sin(a + j + i) * 1.2f, 20f - j * 6f, y + 13f + o * (j + 1) * 0.35f + Sin(a + j + 1 + i) * 1.2f, 2.4f - j * 0.4f, 2f - j * 0.4f), j == 3 ? fire : i % 2 == 0 ? red : body);
                s.Shape(SoftCanvas.Ball(2.6f + i % 2 * 2f, y + 13f + o * 1.4f + Sin(a + 4 + i) * 1.2f, 2.2f, 1.8f), fire);
            }
            void Wing(float rx, float far, string[] c0, string[] c1)
            {
                for (int i = 0; i < 6; i++)
                {
                    float ang = (100f + i * 15f + f * 24f * far) * Pi / 180f, len = 27f - i * 2.6f;
                    float ex = rx + Mathf.Cos(ang) * len, ey = y + 20f + Sin(ang) * len;
                    s.Shape(SoftCanvas.Limb(rx, y + 20f, ex, ey, 2.4f, 2f), i % 2 == 0 ? c0 : c1, true, (x, yy) => { float dx = x - rx, dy = yy - y - 20f; return dx * dx + dy * dy > (len - 6f) * (len - 6f) ? fire : null; });
                }
                s.Shape(SoftCanvas.Ball(rx, y + 20f, 5f, 4f), c0);
            }
            Wing(38f, 0.8f, red, C("9a1f30", "b83030", "d8402e"));
            s.Dot(37f, y + 4f, 1, 4, "ffcf5a").Dot(42f, y + 4f, 1, 4, "ffcf5a");
            s.Shape(SoftCanvas.Limb(32f, y + 14f, 44f, y + 18f, 6.4f, 6f), body).Shape(SoftCanvas.Ball(43f, y + 15f, 4.6f, 4.6f), fire, false);
            s.Shape(SoftCanvas.Limb(46f, y + 20f, 52f, y + 28f, 4.4f, 3.4f), body);
            for (int i = 0; i < 3; i++) s.Shape(SoftCanvas.Limb(51f - i, y + 33f, 46f - i * 3f, y + 41f - i * 2.4f + f, 1.4f, 0.8f), i == 1 ? fire : red);
            s.Shape(SoftCanvas.Tri(57f, y + 33f, 65f, y + 29f, 57f, y + 27.6f), C("b8862a", "ffcf5a", "fff3b0")).Shape(SoftCanvas.Ball(53.6f, y + 30.6f, 5f, 4.6f), body);
            Wing(35f, 1f, body, red);
            return s.Eye(55f, y + 30.6f, 2, 3, "2a0a18").Dot(52f, y + 28f, 2, 1, "ffe070");
        }

        static SoftCanvas Dragon(float a, float k, bool boss)
        {
            var s = new SoftCanvas(Up(84 * k), Up(60 * k), boss ? "2a0a14" : "0c2444", k);
            var skin = boss ? C("8a1f28", "d0402e", "ff9a5a") : C("2a5ab8", "4a94e8", "a8e0ff");
            var belly = boss ? C("d8a040", "ffe08a", "fffbe0") : C("b8d8e8", "eefaff", "ffffff");
            var mane = boss ? C("c08a20", "ffcf4a", "fff6c0") : C("30b0a8", "7af0d8", "f0fffa");
            var horn = C("b89a68", "f0dcb0", "ffffff");
            float X(float t) => 5f + t * 56f + 5f * Sin(t * 10f + 1f);
            float Y(float t) => 13f + 9f * Sin(t * 8.6f + a * 1f) * (1f - t * 0.45f) + t * t * 24f;
            for (int i = 0; i < 3; i++) s.Shape(SoftCanvas.Tri(X(0f) + 1f, Y(0f) + 2f - i * 2f, X(0f) - 5f + i, Y(0f) + 7f - i * 6f, X(0f) + 2f, Y(0f) - 1f - i), mane);
            const int N = 26;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)N, u = (i + 1) / (float)N, r = 2f + 4.2f * Sin(Mathf.Min(1f, t * 1.5f + 0.15f) * Pi * 0.5f);
                if (i % 2 == 0) s.Shape(SoftCanvas.Tri(X(t) - 2.2f, Y(t) + r - 1f, X(t) - 2.6f, Y(t) + r + 4f, X(t) + 2.4f, Y(t) + r - 1f), mane);
                if (i == 8 || i == 18) // une patte griffue
                {
                    float lx = X(t), ly = Y(t) - r * 0.6f;
                    s.Shape(SoftCanvas.Limb(lx, ly, lx + 4f, ly - 6f + Sin(a + i), 2.2f, 1.6f), skin).Shape(SoftCanvas.Tri(lx + 3f, ly - 5f + Sin(a + i), lx + 9f, ly - 8.6f + Sin(a + i), lx + 4f, ly - 8.6f + Sin(a + i)), horn);
                }
                s.Shape(SoftCanvas.Limb(X(t), Y(t), X(u), Y(u), r, r + 0.15f), skin, i % 2 == 0 || i == N - 1, (x, y) => y < Mathf.Lerp(Y(t), Y(u), 0.5f) - r * 0.35f ? belly : null);
            }
            float hx = X(1f) + 6f, hy = Y(1f) + 4f;
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Limb(hx - 3f, hy + 3f - i * 2.4f, hx - 12f + i * 0.6f, hy + 8f - i * 4.6f + Sin(a + i) * 1.2f, 2.8f, 0.6f), mane);
            foreach (float o in new[] { -2f, 1.4f }) { s.Shape(SoftCanvas.Limb(hx + o, hy + 5f, hx + o - 5f, hy + 12f, 1.6f, 1.1f), horn); s.Shape(SoftCanvas.Limb(hx + o - 3f, hy + 9.4f, hx + o + 0.4f, hy + 13f, 1f, 0.6f), horn); }
            s.Shape(SoftCanvas.Limb(hx + 2f, hy - 4.4f, hx + 9f, hy - 5f, 2.6f, 1.8f), belly).Shape(SoftCanvas.Limb(hx + 2f, hy - 1f, hx + 11f, hy - 0.6f, 4f, 3f), skin).Shape(SoftCanvas.Ball(hx, hy + 1f, 6.2f, 5.4f), skin);
            for (int i = 0; i < 3; i++) s.Dot(hx + 5f + i * 2.6f, hy - 4f, 1, Up(1.4f * k), "ffffff");
            s.Shape(SoftCanvas.Limb(hx + 12f, hy - 1f, hx + 15f, hy - 8f + Sin(a) * 2f, 0.6f, 0.4f), mane).Shape(SoftCanvas.Limb(hx + 11f, hy + 1f, hx + 16f, hy + 5f + Sin(a + 1f) * 2f, 0.6f, 0.4f), mane);
            if (boss)
            {
                // un masque d'os fendu, et des feux follets qui tournent autour de lui
                s.Shape(SoftCanvas.Ball(hx + 1.6f, hy + 2.4f, 5.4f, 3.8f), C("b8a890", "f2e8d8", "ffffff")).Shape(SoftCanvas.Tri(hx + 1f, hy + 5f, hx + 4f, hy + 12f, hx + 5f, hy + 4f), C("8a1f28", "e0483a", "ffb08a"));
                s.Dot(hx - 1f, hy + 4f, 1, 3, "8a1f28").Dot(hx + 5f, hy - 0.4f, 2, 1, "8a1f28");
                for (int i = 0; i < 4; i++)
                {
                    float t = a * 0.25f + i * Pi / 2f, ox = 34f + Mathf.Cos(t) * 30f, oy = 36f + Sin(t) * 16f;
                    s.Shape(SoftCanvas.Tri(ox - 1.8f, oy + 1f, ox - 1f, oy + 6f, ox + 2f, oy + 1f), C("2a6ad0", "6ad0ff", "ffffff")).Shape(SoftCanvas.Ball(ox, oy, 2.3f, 2.1f), C("2a6ad0", "6ad0ff", "ffffff"));
                }
            }
            return s.Dot(hx + 12f, hy + 0.6f, 1, 1, "1a0a14").Dot(hx + 1.6f, hy + 1f, Up(3 * k), Up(2.2f * k), boss ? "fff04a" : "ffe04a").Dot(hx + 2.8f, hy + 1f, Up(k), Up(2.2f * k), "1a0a14").Dot(hx + 0.6f, hy + 4f, Up(4 * k), 1, boss ? "2a0a14" : "0c2444");
        }
    }
}
