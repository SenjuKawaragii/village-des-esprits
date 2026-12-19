using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// Les dessins des huit grands yokai des biomes (voir Plus/ZonesBiome) : Kanigami le crabe-roi, Kōyō le cerf d'érable,
    /// Hyōga le loup des glaces, Kinokobō le moine-champignon, Ōgama le crapaud géant, Shōjō le singe rouge,
    /// Sunagami le scarabée des sables et Hinezumi le rat de feu. Des créations du jeu.
    /// De profil, tournés vers la droite, en 4 images, comme les créatures. Le haut du dessin est en haut (y monte).
    /// </summary>
    public static class BiomeBossArt
    {
        static string[] C(string dark, string mid, string light) => new[] { dark, mid, light };
        static float Sin(float v) => Mathf.Sin(v);

        public static SoftCanvas Draw(string id, float a)
        {
            switch (id)
            {
                case "Kanigami": return Crab(a);
                case "Koyo": return Stag(a);
                case "Hyoga": return Wolf(a);
                case "Kinokobo": return Monk(a);
                case "Ogama": return Toad(a);
                case "Shojo": return Ape(a);
                case "Sunagami": return Scarab(a);
                case "Hinezumi": return FireRat(a);
                default: return null;
            }
        }

        // ------------------------------------------------------------------ Kanigami : le crabe-roi de l'épave

        static SoftCanvas Crab(float a)
        {
            var s = new SoftCanvas(84, 56, "2a0e12");
            float b = Sin(a) * 1f, open = (Sin(a * 2f) + 1f) * 1.5f;
            var shell = C("8a2a24", "d0503a", "ff9a70");
            var dark = C("5a1a18", "8a2a24", "c04838");
            var coral = C("a02a5a", "ff6a9a", "ffc0d8");
            var eye = C("b8b0a0", "f0ece0", "ffffff");
            for (int i = 0; i < 3; i++)
            {
                float lift = Mathf.Max(0f, Sin(a + i * 2f)) * 3f, lx = 30f - i * 7f, rx = 54f + i * 7f;
                s.Shape(SoftCanvas.Limb(lx, 18f + b, lx - 9f, 10f + lift, 2.6f, 2f), dark).Shape(SoftCanvas.Limb(lx - 9f, 10f + lift, lx - 11f, 2f + lift, 2f, 1f), dark);
                s.Shape(SoftCanvas.Limb(rx, 18f + b, rx + 9f, 10f + lift, 2.6f, 2f), dark).Shape(SoftCanvas.Limb(rx + 9f, 10f + lift, rx + 11f, 2f + lift, 2f, 1f), dark);
            }
            // la petite pince, derrière
            s.Shape(SoftCanvas.Limb(24f, 24f + b, 14f, 30f + b, 2.6f, 2.2f), dark).Shape(SoftCanvas.Ball(11f, 34f + b, 5f, 4f), shell);
            // la carapace, avec sa couronne de corail
            s.Shape(SoftCanvas.Limb(34f, 31f + b, 31f, 40f + b, 1.6f, 1f), coral).Shape(SoftCanvas.Limb(42f, 33f + b, 42f, 44f + b, 1.8f, 1.1f), coral).Shape(SoftCanvas.Limb(50f, 31f + b, 53f, 40f + b, 1.6f, 1f), coral);
            s.Shape(SoftCanvas.Ball(42f, 22f + b, 22f, 12f), shell, true, (x, y) => (x - 36f) * (x - 36f) / 9f + (y - 25f - b) * (y - 25f - b) / 4f < 1f || (x - 50f) * (x - 50f) / 6f + (y - 20f - b) * (y - 20f - b) / 4f < 1f ? C("a83a2c", "e8705a", "ffb090") : null);
            // les yeux sur leurs tiges
            s.Shape(SoftCanvas.Limb(48f, 30f + b, 48f, 37f + b, 1.2f, 1f), dark).Shape(SoftCanvas.Limb(56f, 29f + b, 57f, 36f + b, 1.2f, 1f), dark);
            s.Shape(SoftCanvas.Ball(48f, 38f + b, 2.6f, 2.6f), eye).Shape(SoftCanvas.Ball(57f, 37f + b, 2.6f, 2.6f), eye);
            s.Dot(48.5f, 37.5f + b, 2, 2, "2a0e12").Dot(57.5f, 36.5f + b, 2, 2, "2a0e12");
            // la grosse pince, devant, qui claque
            s.Shape(SoftCanvas.Limb(60f, 24f + b, 68f, 31f + b, 3.2f, 2.8f), dark);
            s.Shape(SoftCanvas.Limb(72f, 37f + b, 80f, 41f + open + b, 3f, 1.4f), shell).Shape(SoftCanvas.Limb(72f, 34f + b, 80f, 32f - open * 0.5f + b, 2.4f, 1.2f), shell);
            s.Shape(SoftCanvas.Ball(70f, 35f + b, 6f, 5f), shell);
            return s.Dot(58f, 18f + b, 4, 1, "2a0e12").Dot(55f, 16f + b, 2, 1, "2a0e12");
        }

        // ------------------------------------------------------------------ Kōyō : le cerf aux bois d'érable

        static SoftCanvas Stag(float a)
        {
            var s = new SoftCanvas(84, 76, "2a140a");
            float b = Sin(a * 2f) * 0.8f;
            var fur = C("7a3a1c", "b8642c", "e8a060");
            var far = C("5a2a14", "7a3a1c", "a8582a");
            var belly = C("c08a5a", "f0c890", "fff0d0");
            var antler = C("7a5a3a", "c8a070", "f0dcb0");
            var leaf = C("a8201c", "ff4a2a", "ffb070");
            void Leg(float x, float phase, string[] c)
            {
                float swing = Sin(a + phase) * 4f;
                s.Shape(SoftCanvas.Limb(x, 26f + b, x + swing * 0.6f, 12f, 2.8f, 2f), c).Shape(SoftCanvas.Limb(x + swing * 0.6f, 12f, x + swing, 3f, 2f, 1.5f), c);
                s.Dot(x + swing - 1.5f, 1.5f, 3, 2, "2a140a");
            }
            Leg(26f, Mathf.PI, far); Leg(48f, 0f, far);
            s.Shape(SoftCanvas.Limb(22f, 34f + b, 15f, 37f + b, 2.4f, 1.6f), belly); // la queue
            s.Shape(SoftCanvas.Ball(38f, 30f + b, 19f, 9f), fur, true, (x, y) => y < 26f + b ? belly : (x * 0.7f + y) % 9f < 1.6f && y > 32f + b ? C("b8642c", "f0c890", "fff0d0") : null);
            Leg(30f, 0f, fur); Leg(52f, Mathf.PI, fur);
            // le cou, la tête et les bois
            s.Shape(SoftCanvas.Limb(52f, 33f + b, 60f, 47f + b, 6f, 4.4f), fur);
            s.Shape(SoftCanvas.Limb(62f, 52f + b, 55f, 66f + b, 1.6f, 1f), antler).Shape(SoftCanvas.Limb(58f, 59f + b, 50f, 62f + b, 1.2f, 0.8f), antler).Shape(SoftCanvas.Limb(65f, 52f + b, 69f, 67f + b, 1.6f, 1f), antler).Shape(SoftCanvas.Limb(67f, 60f + b, 75f, 63f + b, 1.2f, 0.8f), antler);
            foreach (var p in new[] { new Vector2(55f, 67f), new Vector2(49f, 63f), new Vector2(69f, 68f), new Vector2(76f, 64f), new Vector2(61f, 64f) })
                s.Shape(SoftCanvas.Ball(p.x, p.y + b + Sin(a + p.x) * 0.6f, 3f, 2.4f), leaf);
            s.Shape(SoftCanvas.Ball(64f, 50f + b, 7f, 5f), fur).Shape(SoftCanvas.Limb(66f, 48f + b, 73f, 46f + b, 3.4f, 2.4f), fur);
            s.Shape(SoftCanvas.Tri(58f, 53f + b, 54f, 59f + b, 61f, 56f + b), fur);
            return s.Eye(65f, 50f + b, 2, 2, "ffd23a").Dot(73.5f, 46f + b, 2, 2, "2a140a").Dot(60f, 44f + b, 4, 1, "ff4a2a");
        }

        // ------------------------------------------------------------------ Hyōga : le loup des glaces

        static SoftCanvas Wolf(float a)
        {
            var s = new SoftCanvas(84, 62, "141c2e");
            float b = Sin(a * 2f) * 0.8f;
            var fur = C("7a90b0", "c8daf0", "ffffff");
            var far = C("5a6a88", "8aa0c0", "b8cce4");
            var ice = C("4a8ac8", "8fd6ec", "e2f6ff");
            void Leg(float x, float phase, string[] c)
            {
                float swing = Sin(a + phase) * 4f;
                s.Shape(SoftCanvas.Limb(x, 20f + b, x + swing * 0.6f, 9f, 3f, 2.2f), c).Shape(SoftCanvas.Limb(x + swing * 0.6f, 9f, x + swing, 3f, 2.2f, 2f), c);
            }
            Leg(24f, Mathf.PI, far); Leg(50f, 0f, far);
            // la queue en panache
            s.Shape(SoftCanvas.Limb(20f, 26f + b, 6f, 34f + b + Sin(a) * 2f, 4f, 3f), fur);
            // les pics de glace sur le dos
            for (int i = 0; i < 5; i++) { float x = 26f + i * 6f; s.Shape(SoftCanvas.Tri(x - 3f, 30f + b, x + 1f, 40f + b - i % 2 * 3f, x + 3f, 30f + b), ice); }
            s.Shape(SoftCanvas.Ball(38f, 24f + b, 19f, 9f), fur);
            Leg(28f, 0f, fur); Leg(54f, Mathf.PI, fur);
            // la tête
            s.Shape(SoftCanvas.Tri(58f, 36f + b, 60f, 45f + b, 64f, 37f + b), fur).Shape(SoftCanvas.Tri(64f, 36f + b, 67f, 44f + b, 69f, 36f + b), fur);
            s.Shape(SoftCanvas.Ball(63f, 31f + b, 9f, 7f), fur).Shape(SoftCanvas.Limb(66f, 28f + b, 77f, 26f + b, 4.4f, 2.6f), fur);
            s.Dot(70f, 23f + b, 1, 2, "ffffff").Dot(74f, 23f + b, 1, 2, "ffffff");
            return s.Eye(65f, 32f + b, 3, 2, "4ac8ff").Dot(78f, 27f + b, 2, 2, "141c2e").Dot(68f, 24f + b, 8, 1, "141c2e");
        }

        // ------------------------------------------------------------------ Kinokobō : le moine-champignon

        static SoftCanvas Monk(float a)
        {
            var s = new SoftCanvas(66, 76, "1e1430");
            float b = Sin(a) * 1f;
            var cap = C("5a3a90", "8a5ac8", "c0a0ff");
            var gills = C("a8988a", "e8dcc8", "ffffff");
            var face = C("c8b8a0", "f0e6d4", "ffffff");
            var robe = C("7a3a1c", "c8702c", "f0a860");
            var gold = C("a8781c", "ffc24a", "fff0a0");
            // les pieds et la robe
            s.Shape(SoftCanvas.Ball(26f + Sin(a) * 2f, 3f, 4f, 2.2f), C("3a2a1c", "5a4030", "7a5a40")).Shape(SoftCanvas.Ball(38f - Sin(a) * 2f, 3f, 4f, 2.2f), C("3a2a1c", "5a4030", "7a5a40"));
            s.Shape(SoftCanvas.Tri(16f, 4f, 32f, 38f + b, 48f, 4f), robe).Shape(SoftCanvas.Box(32f, 26f + b, 9f, 12f, 4f), robe);
            s.Shape(SoftCanvas.Limb(25f, 34f + b, 32f, 22f + b, 1.6f, 1.6f), C("8a1a1a", "c83a32", "ff7a5a")); // l'écharpe
            // le bâton à anneaux
            s.Shape(SoftCanvas.Limb(48f, 3f, 52f, 58f + b, 1.4f, 1.2f), C("5a3a28", "8a6038", "b8864c"));
            s.Shape(SoftCanvas.Ball(52f, 61f + b, 3.4f, 3.4f), gold).Dot(51f, 60f + b, 2, 2, "1e1430");
            s.Shape(SoftCanvas.Limb(38f, 32f + b, 47f, 30f + b, 2.6f, 2.2f), robe).Shape(SoftCanvas.Ball(49f, 30f + b, 2.6f, 2.6f), face);
            // la tête, sous le grand chapeau
            s.Shape(SoftCanvas.Ball(33f, 40f + b, 10f, 8f), face);
            s.Eye(34f, 41f + b, 3, 1, "1e1430", true).Eye(39f, 41f + b, 3, 1, "1e1430", true).Dot(36f, 36f + b, 3, 1, "a05a4a");
            s.Shape(SoftCanvas.Ball(33f, 47f + b, 22f, 3f), gills);
            s.Shape(SoftCanvas.Ball(33f, 54f + b, 24f, 10f), cap, true, (x, y) => y < 49f + b ? null : (Mathf.Repeat(x * 0.31f + y * 0.17f, 2.4f) < 0.5f && Mathf.Repeat(y * 0.4f, 2.2f) < 0.7f) ? gills : null);
            float puff = Mathf.Repeat(a / (Mathf.PI * 2f), 1f);
            return s.Dot(14f - puff * 4f, 50f + puff * 12f + b, 2, 2, "e0c8ff").Dot(54f + puff * 4f, 56f + puff * 10f + b, 2, 2, "e0c8ff");
        }

        // ------------------------------------------------------------------ Ōgama : le crapaud géant des marais

        static SoftCanvas Toad(float a)
        {
            var s = new SoftCanvas(82, 60, "142010");
            float b = Mathf.Abs(Sin(a)) * 2f, sac = 5f + Sin(a * 2f) * 1.6f;
            var skin = C("3a5a24", "6a9a3a", "a8d870");
            var belly = C("b8a860", "e8d890", "fff4c0");
            var eye = C("a87a14", "ffc83a", "fff0a0");
            // la patte arrière repliée
            s.Shape(SoftCanvas.Ball(22f, 12f + b * 0.5f, 11f, 9f), skin).Shape(SoftCanvas.Limb(20f, 4f, 34f, 3f, 3f, 2.4f), skin);
            // le corps, plein de pustules
            s.Shape(SoftCanvas.Ball(40f, 22f + b, 26f, 15f), skin, true, (x, y) => (Mathf.Repeat(x * 0.37f + y * 0.11f, 3.1f) < 0.7f && Mathf.Repeat(y * 0.29f + x * 0.05f, 2.7f) < 0.8f) ? C("2a4a18", "4a7a2a", "7aa848") : null);
            s.Shape(SoftCanvas.Ball(46f, 14f + b, 18f, 8f), belly);
            // la poche de la gorge qui se gonfle
            s.Shape(SoftCanvas.Ball(62f, 15f + b, sac, sac * 0.8f), belly);
            // les pattes avant
            s.Shape(SoftCanvas.Limb(56f, 16f + b, 60f, 3f, 3f, 2.4f), skin).Shape(SoftCanvas.Ball(62f, 2.6f, 4f, 1.8f), skin);
            // les yeux et la perle
            s.Shape(SoftCanvas.Ball(44f, 37f + b, 5f, 5f), skin).Shape(SoftCanvas.Ball(58f, 35f + b, 5.4f, 5.4f), skin);
            s.Shape(SoftCanvas.Ball(44f, 38f + b, 3.4f, 3.4f), eye).Shape(SoftCanvas.Ball(58.5f, 36f + b, 3.6f, 3.6f), eye);
            s.Dot(43f, 37f + b, 3, 2, "142010").Dot(58f, 35f + b, 3, 2, "142010");
            s.Shape(SoftCanvas.Ball(51f, 41f + b, 2.4f, 2.4f), C("a87a14", "b8e870", "ffffff"));
            return s.Dot(52f, 25f + b, 22, 1, "142010").Dot(70f, 26f + b, 3, 1, "142010");
        }

        // ------------------------------------------------------------------ Shōjō : le singe rouge masqué de la jungle

        static SoftCanvas Ape(float a)
        {
            var s = new SoftCanvas(72, 74, "2a0a0a");
            float b = Sin(a * 2f) * 1f, swing = Sin(a) * 5f;
            var fur = C("7a1a1a", "c83a32", "ff7a5a");
            var far = C("5a1010", "8a2420", "c04838");
            var mask = C("c8beb0", "f0e6da", "ffffff");
            // le bras et la jambe du fond
            s.Shape(SoftCanvas.Limb(28f, 40f + b, 20f - swing * 0.4f, 24f, 3.6f, 3f), far).Shape(SoftCanvas.Limb(20f - swing * 0.4f, 24f, 18f - swing * 0.6f, 9f, 3f, 3f), far);
            s.Shape(SoftCanvas.Limb(34f, 18f + b, 38f - swing * 0.3f, 3f, 4f, 3f), far);
            // la queue enroulée
            s.Shape(SoftCanvas.Limb(18f, 26f + b, 7f, 38f + b, 2.4f, 2f), fur).Shape(SoftCanvas.Limb(7f, 38f + b, 12f, 48f + b, 2f, 1.6f), fur);
            // le corps
            s.Shape(SoftCanvas.Ball(32f, 30f + b, 14f, 15f), fur, true, (x, y) => (x - 37f) * (x - 37f) / 40f + (y - 28f - b) * (y - 28f - b) / 70f < 1f ? C("c86a50", "f0a080", "ffd0b8") : null);
            s.Shape(SoftCanvas.Limb(28f, 18f + b, 24f + swing * 0.3f, 3f, 4f, 3f), fur);
            // la tête, son masque et ses mèches
            s.Shape(SoftCanvas.Tri(30f, 54f + b, 33f, 64f + b, 38f, 56f + b), fur).Shape(SoftCanvas.Tri(37f, 56f + b, 42f, 66f + b, 45f, 56f + b), fur);
            s.Shape(SoftCanvas.Ball(40f, 50f + b, 10f, 9f), fur);
            s.Shape(SoftCanvas.Ball(44f, 50f + b, 7f, 6.6f), mask);
            s.Dot(41f, 51f + b, 3, 2, "2a0a0a").Dot(46f, 51f + b, 3, 2, "2a0a0a").Dot(40f, 47f + b, 3, 1, "c83a32").Dot(47f, 47f + b, 3, 1, "c83a32").Dot(43f, 54f + b, 3, 1, "c83a32");
            // le grand bras de devant
            s.Shape(SoftCanvas.Limb(42f, 40f + b, 54f + swing * 0.4f, 26f, 3.8f, 3.2f), fur).Shape(SoftCanvas.Limb(54f + swing * 0.4f, 26f, 58f + swing * 0.6f, 8f, 3.2f, 3f), fur);
            return s.Dot(56f + swing * 0.6f, 5f, 5, 3, "c86a50");
        }

        // ------------------------------------------------------------------ Sunagami : le scarabée d'or

        static SoftCanvas Scarab(float a)
        {
            var s = new SoftCanvas(84, 58, "2a1a06");
            float b = Sin(a * 2f) * 0.6f;
            var shell = C("8a5a14", "e0a830", "fff0a0");
            var dark = C("3a2a10", "5a4018", "8a6828");
            for (int i = 0; i < 3; i++) // les pattes, trois derrière, trois devant
            {
                float lift = Mathf.Max(0f, Sin(a + i * 2.1f)) * 3f, x = 26f + i * 14f;
                s.Shape(SoftCanvas.Limb(x + 4f, 18f + b, x + 9f, 10f + lift, 2f, 1.6f), dark).Shape(SoftCanvas.Limb(x + 9f, 10f + lift, x + 12f, 2f + lift, 1.6f, 1f), dark);
            }
            // la carapace, avec son soleil gravé
            s.Shape(SoftCanvas.Ball(38f, 24f + b, 23f, 13f), shell, true, (x, y) =>
            {
                float dx = x - 36f, dy = y - 26f - b, r = Mathf.Sqrt(dx * dx + dy * dy * 2.4f);
                return r < 5f || (r > 7f && r < 8.6f && Mathf.Repeat(Mathf.Atan2(dy, dx) * 2.6f, 1f) < 0.5f) ? C("a86a14", "ffc24a", "ffffff") : Mathf.Abs(y - 24f - b - (x - 38f) * 0.15f) < 0.6f ? dark : null;
            });
            for (int i = 0; i < 3; i++)
            {
                float lift = Mathf.Max(0f, Sin(a + i * 2.1f + Mathf.PI)) * 3f, x = 22f + i * 14f;
                s.Shape(SoftCanvas.Limb(x + 4f, 16f + b, x + 8f, 9f + lift, 2.2f, 1.8f), dark).Shape(SoftCanvas.Limb(x + 8f, 9f + lift, x + 11f, 2f + lift, 1.8f, 1.2f), dark);
            }
            // la tête et la grande corne
            s.Shape(SoftCanvas.Ball(63f, 19f + b, 8f, 7f), C("6a4a14", "a8781c", "e0b050"));
            s.Shape(SoftCanvas.Limb(66f, 23f + b, 74f, 32f + b, 2.6f, 2f), shell).Shape(SoftCanvas.Limb(74f, 32f + b, 77f, 41f + b, 2f, 1f), shell);
            s.Shape(SoftCanvas.Limb(69f, 15f + b, 77f, 13f + b + Sin(a * 2f), 1.6f, 0.8f), dark);
            return s.Eye(65f, 21f + b, 2, 2, "7af0ff");
        }

        // ------------------------------------------------------------------ Hinezumi : le rat de feu

        static SoftCanvas FireRat(float a)
        {
            var s = new SoftCanvas(82, 58, "2a0a06");
            float b = Sin(a * 2f) * 0.8f;
            var fur = C("8a2a14", "d0582a", "ffa060");
            var far = C("5a1a0e", "8a3018", "b84a24");
            var fire = C("c8301a", "ff7a24", "ffe45a");
            string[] Flame(float k) => Sin(a * 2f + k) > 0f ? fire : C("c8301a", "ffb030", "ffffa0");
            void Leg(float x, float phase, string[] c)
            {
                float swing = Sin(a + phase) * 3f;
                s.Shape(SoftCanvas.Limb(x, 14f + b, x + swing, 3f, 2.6f, 1.8f), c).Dot(x + swing - 1f, 1.5f, 3, 2, "2a0a06");
            }
            // la queue qui brûle
            s.Shape(SoftCanvas.Limb(20f, 20f + b, 8f, 26f + b, 2f, 1.4f), fur).Shape(SoftCanvas.Limb(8f, 26f + b, 4f, 36f + b, 1.4f, 1f), fur);
            s.Shape(SoftCanvas.Tri(0.5f, 36f + b, 4f, 48f + Sin(a * 2f) * 2f + b, 8f, 36f + b), Flame(0f));
            Leg(26f, Mathf.PI, far); Leg(46f, 0f, far);
            // les flammes du dos
            for (int i = 0; i < 5; i++) { float x = 24f + i * 6f; s.Shape(SoftCanvas.Tri(x - 3f, 27f + b, x + Sin(a * 2f + i) * 2f, 38f + b + i % 2 * 3f, x + 3f, 27f + b), Flame(i)); }
            s.Shape(SoftCanvas.Ball(36f, 20f + b, 18f, 10f), fur, true, (x, y) => y < 15f + b ? C("c86a40", "ffb080", "ffe0c0") : null);
            Leg(30f, 0f, fur); Leg(50f, Mathf.PI, fur);
            // la tête
            s.Shape(SoftCanvas.Ball(52f, 30f + b, 4.4f, 4.4f), fur).Shape(SoftCanvas.Ball(52f, 30f + b, 2.4f, 2.4f), C("c85a6a", "ff8a9a", "ffc8d0"));
            s.Shape(SoftCanvas.Ball(57f, 23f + b, 9f, 7f), fur).Shape(SoftCanvas.Limb(61f, 21f + b, 73f, 18f + b, 4.4f, 1.6f), fur);
            s.Dot(73f, 18f + b, 2, 2, "ff8a9a").Dot(68f, 15f + b, 6, 1, "ffe45a").Dot(70f, 21f + b, 6, 1, "ffe45a");
            return s.Eye(60f, 24f + b, 2, 2, "ffe45a");
        }
    }
}
