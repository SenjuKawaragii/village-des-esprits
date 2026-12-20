using System;
using System.Collections.Generic;
using UnityEngine;
using static Village.SoftCanvas;

namespace Village.Decor
{
    /// <summary>
    /// Les animaux sauvages du grand monde (voir Wildlife), dessinés en code, tournés vers la droite, deux images chacun.
    /// L'ordre des espèces ne change pas : la sauvegarde garde leurs numéros (carnet des animaux).
    /// </summary>
    public static class WildlifeArt
    {
        public static readonly string[] Names =
        {
            "Lapin", "Biche", "Tanuki", "Écureuil", "Canard", "Grue", "Grenouille",
            "Crabe", "Lièvre des neiges", "Lézard", "Macaque", "Hérisson", "Sanglier", "Chèvre des montagnes",
        };
        public const int Count = 14;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Foot = new Vector2(0.5f, 0.04f);
        const string Ink = "2e2018";
        static string[] C(string a, string b, string c) => new[] { a, b, c };

        public static Sprite Frame(int kind, int f) => Cached($"animal_{kind}_{f}", () => Draw(kind, f & 1));

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static Sprite Draw(int kind, int f)
        {
            switch (kind)
            {
                case 0: return Rabbit(f, C("8a5a3a", "b07a50", "d4a070"), "Lapin");
                case 1: return Deer(f);
                case 2: return Tanuki(f);
                case 3: return Squirrel(f);
                case 4: return Duck(f);
                case 5: return Crane(f);
                case 6: return Frog(f);
                case 7: return Crab(f);
                case 8: return Rabbit(f, C("a8b8cc", "dce6f2", "ffffff"), "Lièvre des neiges");
                case 9: return Lizard(f);
                case 10: return Macaque(f);
                case 11: return Hedgehog(f);
                case 12: return Boar(f);
                default: return Goat(f);
            }
        }

        static Sprite Rabbit(int f, string[] fur, string name)
        {
            var s = new SoftCanvas(22, 18, Ink);
            float up = f == 1 ? 1.5f : 0f;
            s.Shape(Ball(7f, 3f + up, 3.2f, 2.2f), fur);                       // la patte arrière
            s.Shape(Ball(10f, 6.5f + up, 5.2f, 4f), fur);                      // le corps
            s.Shape(Ball(4.6f, 7.5f + up, 1.8f, 1.8f), C("d8d0c8", "f4eee8", "ffffff")); // la queue
            s.Shape(Limb(14f, 3f + up, 15.5f, 1.5f + up * 0.5f, 1f, 0.9f), fur); // la patte avant
            s.Shape(Limb(14.5f, 11f + up, 13.2f - up, 17f, 1.2f, 1f), fur);   // les oreilles
            s.Shape(Limb(16f, 11f + up, 17.2f - up, 16.4f, 1.2f, 1f), fur);
            s.Shape(Ball(15.5f, 9.5f + up, 3.4f, 3f), fur);                    // la tête
            s.Eye(16.6f, 10f + up, 1, 2, "2a1a14");
            s.Dot(18.6f, 9f + up, 1, 1, "e88a9a");
            return s.c.ToSprite(name, Foot);
        }

        static Sprite Deer(int f)
        {
            var s = new SoftCanvas(26, 26, Ink);
            var fur = C("8a5230", "b8743e", "dc9e60");
            float a = f == 1 ? 1.6f : -1.6f;
            foreach (var (x, k) in new[] { (7f, 1f), (9f, -1f), (16f, -1f), (18f, 1f) })
                s.Shape(Limb(x, 10f, x + a * k, 1.2f, 1.1f, 0.8f), fur);
            s.Shape(Ball(12.5f, 11.5f, 7.2f, 3.8f), fur, true, (x, y) => y < 10f ? C("c89a70", "e8c49a", "f6dcbc") : null);
            s.Shape(Ball(5.4f, 13f, 1.4f, 1.6f), C("d8d0c8", "f4eee8", "ffffff"));
            s.Shape(Limb(17f, 12.5f, 19.5f, 18.5f, 1.8f, 1.5f), fur);
            s.Shape(Tri(18.2f, 20f, 17f, 23.4f, 19.6f, 21f), fur);
            s.Shape(Ball(21f, 19f, 2.8f, 2.1f), fur);
            foreach (var (x, y) in new[] { (10f, 13f), (13f, 14f), (15.5f, 12.6f), (8f, 12f) }) s.Dot(x, y, 1, 1, "f6e4c8");
            s.Eye(21.4f, 19.6f, 1, 1, "2a1a14");
            s.Dot(23.4f, 18.6f, 1, 1, "2a1a14");
            return s.c.ToSprite("Biche", Foot);
        }

        static Sprite Tanuki(int f)
        {
            var s = new SoftCanvas(22, 18, Ink);
            var fur = C("6a5444", "8e7562", "b49a84");
            var dark = C("2e2420", "463830", "5e4c40");
            float a = f == 1 ? 1f : -1f;
            foreach (var (x, k) in new[] { (7f, 1f), (13f, -1f) }) s.Shape(Limb(x, 4f, x + a * k, 1f, 1.3f, 1.1f), dark);
            s.Shape(Ball(4f, 7f, 3f, 2.3f), fur, true, (x, y) => ((int)(x * 0.9f) & 1) == 0 ? dark : null); // la queue rayée
            s.Shape(Ball(10.5f, 6.5f, 6f, 4.2f), fur);
            s.Shape(Ball(16f, 9.5f, 1.3f, 1.3f), dark);
            s.Shape(Ball(19f, 9.8f, 1.3f, 1.3f), dark);
            s.Shape(Ball(17.2f, 7.8f, 3.6f, 3f), C("a8907a", "ccb49c", "eadac4"), true, (x, y) => y > 6.8f && y < 9f && Mathf.Abs(x - 17.6f) > 0.8f ? dark : null); // le masque
            s.Eye(16.2f, 7.8f, 1, 1, "f4ead8");
            s.Eye(18.6f, 7.8f, 1, 1, "f4ead8");
            s.Dot(20f, 6.8f, 1, 1, "1e1612");
            return s.c.ToSprite("Tanuki", Foot);
        }

        static Sprite Squirrel(int f)
        {
            var s = new SoftCanvas(18, 18, Ink);
            var fur = C("8e3e1e", "c0602c", "e08a48");
            float up = f == 1 ? 1f : 0f;
            s.Shape(Ball(4.6f, 9.5f + up * 0.5f, 3.4f, 5f), fur, true, (x, y) => (x - 4.6f) * (x - 4.6f) + (y - 11f) * (y - 11f) < 4f ? C("c0602c", "e08a48", "f4b070") : null);
            s.Shape(Ball(9f, 5f + up, 3.4f, 3.4f), fur, true, (x, y) => x > 10.2f && y < 5f + up ? C("d8b898", "f0d8b8", "fff0d8") : null);
            s.Shape(Limb(11f, 2.5f + up, 12f, 0.8f, 0.9f, 0.8f), fur);
            s.Shape(Tri(11.4f, 10.5f + up, 12f, 13.4f + up, 13.2f, 10.8f + up), fur);
            s.Shape(Ball(12.6f, 8.6f + up, 2.6f, 2.3f), fur);
            s.Eye(13.4f, 9f + up, 1, 1, "1e1612");
            return s.c.ToSprite("Écureuil", Foot);
        }

        static Sprite Duck(int f)
        {
            var s = new SoftCanvas(18, 16, Ink);
            float up = f == 1 ? 0.8f : 0f;
            s.Dot(6f, 0f, 2, 1, "e89a30");
            s.Dot(9f, 0f, 2, 1, "e89a30");
            s.Shape(Tri(1.5f, 7.5f + up, 5f, 5f + up, 4.5f, 8.5f + up), C("5e4a38", "7e6650", "a08a70"));
            s.Shape(Ball(8.5f, 5f + up, 5.4f, 3.3f), C("6e5a46", "96806a", "bca68e"), true, (x, y) => y < 4f + up ? C("b0a090", "d0c4b4", "ece4d8") : null);
            s.Shape(Limb(12f, 6.5f + up, 12.6f, 9.5f + up, 1.4f, 1.3f), C("1e5a3a", "2e7e50", "4ea070"));
            s.Shape(Ball(13f, 10.5f + up, 2.5f, 2.2f), C("1e5a3a", "2e7e50", "4ea070"));
            s.Shape(Box(16f, 10f + up, 1.4f, 0.7f, 0.5f), C("c88420", "eaa838", "ffd060"));
            s.Eye(13.6f, 11f + up, 1, 1, "101010");
            return s.c.ToSprite("Canard", Foot);
        }

        static Sprite Crane(int f)
        {
            var s = new SoftCanvas(20, 28, Ink);
            var white = C("b8c4cc", "e2e8ec", "ffffff");
            var leg = C("3a3a3a", "4a4a4a", "5a5a5a");
            float a = f == 1 ? 1.4f : 0f;
            s.Shape(Limb(9.5f, 11f, 9.5f - a, 0.8f, 0.6f, 0.6f), leg, false);
            s.Shape(Limb(11.5f, 11f, 11.5f + a, 0.8f, 0.6f, 0.6f), leg, false);
            s.Shape(Tri(2.5f, 15f, 6f, 11.5f, 6.5f, 14.8f), C("1a1a1a", "2a2a2a", "3e3e3e")); // les plumes noires
            s.Shape(Ball(10f, 13.5f, 5.4f, 3.4f), white);
            s.Shape(Limb(13.5f, 15f, 14.5f, 23f, 1f, 0.8f), white, true, (x, y) => y > 18f && y < 21.5f ? C("1a1a1a", "2a2a2a", "3e3e3e") : null);
            s.Shape(Ball(15f, 23.4f, 1.8f, 1.5f), white, true, (x, y) => y > 24f ? C("b01c24", "d8323a", "f05a60") : null); // la tache rouge
            s.Shape(Limb(16.4f, 23f, 19.2f, 22.3f, 0.5f, 0.3f), C("5a4a2a", "7a6838", "9a8848"), false);
            s.Eye(15.6f, 23.2f, 1, 1, "101010");
            return s.c.ToSprite("Grue", Foot);
        }

        static Sprite Frog(int f)
        {
            var s = new SoftCanvas(16, 14, Ink);
            var skin = C("3a7a2a", "5aa040", "88c860");
            float up = f == 1 ? 2f : 0f;
            if (f == 1) s.Shape(Limb(4f, 3f + up, 1f, 0.8f, 1.2f, 0.8f), skin);
            else s.Shape(Ball(4f, 2f, 2.4f, 1.3f), skin);
            s.Shape(Ball(8f, 4.2f + up, 4.6f, 3f), skin, true, (x, y) => y < 3.4f + up ? C("b8c880", "d8e4a0", "f0f8c0") : null);
            s.Shape(Ball(9.6f, 7.2f + up, 1.5f, 1.5f), skin);
            s.Shape(Ball(12.2f, 6.8f + up, 1.5f, 1.5f), skin);
            s.Shape(Limb(11.5f, 2.5f + up, 13f, 0.8f, 0.8f, 0.7f), skin);
            s.Eye(9.6f, 7.4f + up, 1, 1, "101010");
            s.Eye(12.2f, 7f + up, 1, 1, "101010");
            return s.c.ToSprite("Grenouille", Foot);
        }

        static Sprite Crab(int f)
        {
            var s = new SoftCanvas(18, 13, Ink);
            var shell = C("a02818", "d0442a", "f07a50");
            float up = f == 1 ? 1.2f : 0f;
            for (int i = 0; i < 3; i++)
            {
                s.Shape(Limb(6f - i, 3f, 3.5f - i * 1.2f, 0.6f, 0.5f, 0.4f), shell, false);
                s.Shape(Limb(12f + i, 3f, 14.5f + i * 1.2f, 0.6f, 0.5f, 0.4f), shell, false);
            }
            s.Shape(Ball(9f, 4.2f, 5f, 2.8f), shell);
            s.Shape(Ball(2.8f, 6.5f + up, 1.9f, 1.5f), shell);
            s.Shape(Ball(15.2f, 6.5f + up, 1.9f, 1.5f), shell);
            s.Dot(7f, 7f, 1, 2, "2a1a14");
            s.Dot(10f, 7f, 1, 2, "2a1a14");
            s.Eye(7f, 9f, 1, 1, "101010");
            s.Eye(10f, 9f, 1, 1, "101010");
            return s.c.ToSprite("Crabe", Foot);
        }

        static Sprite Lizard(int f)
        {
            var s = new SoftCanvas(22, 10, Ink);
            var skin = C("6a7a2a", "92a440", "bcc868");
            float a = f == 1 ? 1f : -1f;
            foreach (var (x, k) in new[] { (7f, 1f), (13f, -1f) })
            {
                s.Shape(Limb(x, 3f, x + 1.5f * a * k, 0.6f, 0.7f, 0.6f), skin, false);
                s.Shape(Limb(x + 0.5f, 3f, x + 0.5f - 1.5f * a * k, 0.6f, 0.7f, 0.6f), skin, false);
            }
            s.Shape(Limb(0.8f, 2.6f + a * 0.4f, 6f, 3.2f, 0.4f, 1.2f), skin);
            s.Shape(Limb(5f, 3.4f, 15f, 3.6f, 1.4f, 1.8f), skin, true, (x, y) => ((int)x % 3 == 0 && y > 3.6f) ? C("5a3a1a", "7a5428", "9a7040") : null);
            s.Shape(Ball(17f, 4f, 2.4f, 1.6f), skin);
            s.Eye(17.8f, 4.6f, 1, 1, "101010");
            return s.c.ToSprite("Lézard", Foot);
        }

        static Sprite Macaque(int f)
        {
            var s = new SoftCanvas(18, 20, Ink);
            var fur = C("6e6058", "958478", "bcaa9c");
            var face = C("c04848", "e06a6a", "f49090");
            s.Shape(Limb(4f, 4f, 2f, 9f, 0.9f, 0.7f), fur);                               // la queue
            s.Shape(Ball(7.5f, 6.5f, 4.4f, 5f), fur);
            s.Shape(Ball(6f, 2f, 2.6f, 1.6f), fur);                                       // les pattes assises
            s.Shape(Limb(10f, 8f, f == 1 ? 13.5f : 12f, f == 1 ? 11.5f : 4f, 1f, 0.9f), fur); // le bras
            s.Shape(Ball(10.5f, 13.5f, 3.6f, 3.4f), fur);
            s.Shape(Ball(11.6f, 13.2f, 2.3f, 2.2f), face);
            s.Eye(11f, 13.8f, 1, 1, "1e1612");
            s.Eye(12.8f, 13.8f, 1, 1, "1e1612");
            return s.c.ToSprite("Macaque", Foot);
        }

        static Sprite Hedgehog(int f)
        {
            var s = new SoftCanvas(16, 12, Ink);
            var spines = C("3e2a1e", "5e4230", "7e5c44");
            float a = f == 1 ? 0.8f : -0.8f;
            s.Shape(Limb(5f, 2f, 5f + a, 0.6f, 0.8f, 0.7f), C("8a6a50", "aa8a6a", "caa888"));
            s.Shape(Limb(10f, 2f, 10f - a, 0.6f, 0.8f, 0.7f), C("8a6a50", "aa8a6a", "caa888"));
            for (int i = 0; i < 6; i++) s.Shape(Tri(2.5f + i * 1.6f, 6f, 3f + i * 1.6f, 8.6f + (i % 2) * 0.6f, 4.4f + i * 1.6f, 6.4f), spines, false);
            s.Shape(Ball(7.5f, 4.4f, 5f, 3.2f), spines);
            s.Shape(Ball(12f, 3.6f, 2.4f, 2f), C("b8946e", "d8b48c", "f0d4ac"));
            s.Eye(12.6f, 4.2f, 1, 1, "101010");
            s.Dot(14.2f, 3.2f, 1, 1, "1e1612");
            return s.c.ToSprite("Hérisson", Foot);
        }

        static Sprite Boar(int f)
        {
            var s = new SoftCanvas(24, 18, Ink);
            var fur = C("3e2a1e", "5e4232", "806048");
            float a = f == 1 ? 1.2f : -1.2f;
            foreach (var (x, k) in new[] { (7f, 1f), (9.5f, -1f), (15f, -1f), (17f, 1f) }) s.Shape(Limb(x, 5f, x + a * k, 0.9f, 1.2f, 1f), fur);
            s.Shape(Ball(11.5f, 7.6f, 7.4f, 4.6f), fur, true, (x, y) => y > 10.8f ? C("2a1c14", "3e2a1e", "5e4232") : null); // la crinière
            s.Shape(Ball(18.5f, 7f, 3.6f, 3.2f), fur);
            s.Shape(Tri(17f, 9.5f, 17.4f, 12.2f, 18.8f, 9.8f), fur);
            s.Shape(Box(21.8f, 6.2f, 1.4f, 1.3f, 0.6f), C("b07070", "d09090", "eab0b0"));
            s.Dot(20.6f, 5f, 1, 2, "f4ead8");
            s.Eye(19.4f, 8.2f, 1, 1, "f4c040");
            return s.c.ToSprite("Sanglier", Foot);
        }

        static Sprite Goat(int f)
        {
            var s = new SoftCanvas(22, 22, Ink);
            var fur = C("a8a098", "d0cac2", "f2eee8");
            float a = f == 1 ? 1.4f : -1.4f;
            foreach (var (x, k) in new[] { (6f, 1f), (8f, -1f), (13.5f, -1f), (15.5f, 1f) }) s.Shape(Limb(x, 8f, x + a * k, 1f, 1f, 0.8f), fur);
            s.Shape(Ball(11f, 9.5f, 6f, 3.4f), fur);
            s.Shape(Limb(15f, 10.5f, 16.6f, 14.5f, 1.6f, 1.4f), fur);
            s.Shape(Limb(16f, 17f, 13.5f, 19.6f, 0.7f, 0.5f), C("4a3a2a", "6a5640", "8a7458"));   // la corne
            s.Shape(Ball(17.6f, 15.6f, 2.6f, 2f), fur);
            s.Shape(Limb(18.6f, 13.8f, 18.4f, 11.6f, 0.6f, 0.4f), C("8a8278", "aaa298", "cac2b8")); // la barbiche
            s.Eye(18f, 16f, 1, 1, "1e1612");
            return s.c.ToSprite("Chèvre des montagnes", Foot);
        }
    }
}
