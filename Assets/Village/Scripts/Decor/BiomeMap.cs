using UnityEngine;

namespace Village.Decor
{
    public enum Biome { Village = -1, Cote, Erables, Neiges, Champignons, Marais, Jungle, Desert, Cendres }

    /// <summary>Ce qu'il y a par terre. L'ordre compte : le plus grand passe par-dessus le plus petit, aux bords.</summary>
    public enum Ground : byte { Herbe, Mer, Vase, Lave, Glace, Plage, Sable, Cendre, Marais, Jungle, Automne, Mousse, Neige, Chemin, Mouvant } // toujours ajouter à la fin

    /// <summary>
    /// Le plan des huit biomes, tout autour du village et de ses terres. Rien n'est enregistré : chaque point de la carte
    /// se calcule toujours de la même façon (même carte à chaque partie, et chez tous les joueurs en coop).
    /// Les biomes sont rangés comme une horloge : côte à l'est, érables au nord-est, neiges au nord, champignons au nord-ouest,
    /// marais à l'ouest, jungle au sud-ouest, désert au sud, cendres au sud-est.
    /// </summary>
    public static class BiomeMap
    {
        /// <summary>En dessous, on est encore sur les terres du village.</summary>
        public const float Inner = 60f;

        public static readonly string[] Names = { "La côte", "La forêt d'érables", "Les terres de neige", "La forêt aux champignons", "Les marais", "La jungle", "Le désert", "Les terres de cendres" };

        /// <summary>Le grand lieu de chaque biome (dans l'ordre des biomes).</summary>
        public static readonly Vector2[] Centers =
        {
            new Vector2(106f, 4f), new Vector2(100f, 100f), new Vector2(0f, 110f), new Vector2(-100f, 100f),
            new Vector2(-110f, 4f), new Vector2(-100f, -100f), new Vector2(4f, -112f), new Vector2(100f, -100f),
        };

        /// <summary>Le coffre ancien de chaque biome, loin du chemin.</summary>
        public static readonly Vector2[] Chests =
        {
            new Vector2(111f, 38f), new Vector2(70f, 132f), new Vector2(-34f, 134f), new Vector2(-134f, 72f),
            new Vector2(-134f, -32f), new Vector2(-72f, -134f), new Vector2(38f, -134f), new Vector2(134f, -70f),
        };

        /// <summary>L'entrée du mini-donjon de chaque biome (voir Plus/ZonesBiome), sur la ligne du biome, plus loin que le grand lieu.</summary>
        public static readonly Vector2[] Dungeons =
        {
            new Vector2(112f, -14f), new Vector2(126f, 124f), new Vector2(14f, 136f), new Vector2(-122f, 128f),
            new Vector2(-134f, 12f), new Vector2(-130f, -124f), new Vector2(-14f, -138f), new Vector2(126f, -128f),
        };

        /// <summary>Les îles au large de la côte (centre, rayon), qu'on rejoint en barque (voir Boat).</summary>
        public static readonly (Vector2 c, float r)[] Islands = { (new Vector2(138f, 13f), 4f), (new Vector2(139f, -13f), 4f), (new Vector2(145f, 0f), 3f) };
        public static readonly string[] IslandNames = { "L'île aux mouettes", "L'île aux tortues", "Le rocher aux perles" };

        /// <summary>Le ponton de la barque, au fond d'une petite baie de la côte (l'eau commence à x = 118).</summary>
        public static readonly Vector2 Pier = new Vector2(116.5f, 10f);

        static readonly Vector2 Oasis = new Vector2(-6f, -120f);

        /// <summary>Les cascades (idée 16) : deux dans les érables, les neiges, les champignons et la jungle. Seules quelques-unes cachent un passage.</summary>
        public static readonly Vector2[] Falls =
        {
            new Vector2(138f, 74f), new Vector2(74f, 62f), new Vector2(44f, 104f), new Vector2(-14f, 80f),
            new Vector2(-78f, 50f), new Vector2(-58f, 90f), new Vector2(-136f, -78f), new Vector2(-60f, -88f),
        };
        /// <summary>Le numéro du passage secret derrière chaque cascade (-1 = rien que de la roche).</summary>
        public static readonly int[] FallSecret = { 0, -1, -1, 1, -1, 2, 3, -1 };

        /// <summary>Les stèles de l'ancien monde (idée 17), une par biome, dans l'ordre des biomes.</summary>
        public static readonly Vector2[] Steles =
        {
            new Vector2(74f, -14f), new Vector2(82f, 28f), new Vector2(-66f, 138f), new Vector2(-102f, 68f),
            new Vector2(-80f, -10f), new Vector2(-106f, -64f), new Vector2(14f, -74f), new Vector2(90f, -56f),
        };

        /// <summary>Les temples à énigmes (idée 18) : neiges, jungle, désert, cendres.</summary>
        public static readonly Vector2[] Temples = { new Vector2(20f, 74f), new Vector2(-78f, -46f), new Vector2(-20f, -78f), new Vector2(48f, -80f) };
        public static readonly Biome[] TempleBiomes = { Biome.Neiges, Biome.Jungle, Biome.Desert, Biome.Cendres };

        /// <summary>Les cachettes des messages en bouteille (idée 15), deux par biome.</summary>
        public static readonly Vector2[] Hideouts =
        {
            new Vector2(114f, -42f), new Vector2(80f, 6f), new Vector2(108f, 68f), new Vector2(100f, 138f),
            new Vector2(-28f, 106f), new Vector2(42f, 134f), new Vector2(-136f, 102f), new Vector2(-94f, 130f),
            new Vector2(-112f, 36f), new Vector2(-104f, -26f), new Vector2(-104f, -138f), new Vector2(-54f, -114f),
            new Vector2(-40f, -138f), new Vector2(12f, -138f), new Vector2(82f, -138f), new Vector2(62f, -110f),
        };


        static float N(Vector2 p, float size, float shift) => VillageArt.Noise(p.x / size + shift, p.y / size + shift * 1.7f);

        public static Biome At(Vector2 p)
        {
            float r = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
            if (r < Inner) return Biome.Village;
            if (r + (N(p, 11f, 310f) - 0.5f) * 13f < 68f) return Biome.Village;
            float a = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg / 45f + (N(p, 17f, 520f) - 0.5f) * 0.5f + (N(p, 6f, 730f) - 0.5f) * 0.16f;
            return (Biome)((Mathf.RoundToInt(a) + 16) % 8);
        }

        static (Vector2 from, Vector2 dir, float len)[] roads;

        /// <summary>Sur le chemin qui va du village au grand lieu de ce biome ?</summary>
        public static bool OnRoad(Vector2 p, float width)
        {
            if (roads == null)
            {
                var all = new (Vector2, Vector2, float)[8];
                for (int i = 0; i < 8; i++)
                {
                    Vector2 to = Centers[i], start = to * (Inner / Mathf.Max(Mathf.Abs(to.x), Mathf.Abs(to.y)));
                    float length = (to - start).magnitude;
                    all[i] = (start, (to - start) / length, length);
                }
                roads = all; // d'un coup : la carte se calcule sur un autre fil
            }
            for (int i = 0; i < 8; i++)
            {
                var (from, d, len) = roads[i];
                float qx = p.x - from.x, qy = p.y - from.y, t = qx * d.x + qy * d.y;
                if (t < -1f || t > len) continue;
                float side = qx * -d.y + qy * d.x;
                if (side > 4f + width || side < -4f - width) continue;
                float k = Mathf.Clamp01(t / len);
                if (Mathf.Abs(side - Mathf.Sin(k * 9f + i) * 4f * Mathf.Sin(k * Mathf.PI)) < width) return true;
            }
            return false;
        }

        /// <summary>Près d'un grand lieu, d'un coffre, d'un donjon, d'une cascade, d'une stèle, d'un temple ou d'une cachette : pas d'eau, pas de lave, et rien ne pousse.</summary>
        public static bool Cleared(Vector2 p, float extra = 0f)
        {
            foreach (var c in Centers) if (Vector2.Distance(p, c) < 12f + extra) return true;
            foreach (var c in Chests) if (Vector2.Distance(p, c) < 4f + extra) return true;
            foreach (var c in Dungeons) if (Vector2.Distance(p, c) < 4.5f + extra) return true;
            foreach (var (c, _) in Islands) if (Vector2.Distance(p, c) < 2f + extra) return true;
            if (Vector2.Distance(p, Pier) < 3f + extra) return true;
            foreach (var c in Falls) if (Vector2.Distance(p, c) < 4.5f + extra) return true;
            foreach (var c in Steles) if (Vector2.Distance(p, c) < 2.5f + extra) return true;
            foreach (var c in Temples) if (Vector2.Distance(p, c) < 6f + extra) return true;
            foreach (var c in Hideouts) if (Vector2.Distance(p, c) < 2.5f + extra) return true;
            return false;
        }

        public static Ground GroundAt(Vector2 p)
        {
            if (Mathf.Abs(p.x) < Inner - 1.5f && Mathf.Abs(p.y) < Inner - 1.5f) return Ground.Herbe;
            if (OnRoad(p, 1.35f)) return Ground.Chemin;
            var b = At(p);
            if (b == Biome.Village) return Ground.Herbe;
            bool dry = Cleared(p, (N(p, 4f, 90f) - 0.5f) * 3f);
            float pool = N(p, 9f, 1200f) * 0.75f + N(p, 4f, 1500f) * 0.25f;
            switch (b)
            {
                case Biome.Cote:
                    foreach (var (c, r) in Islands)
                    {
                        float d = Vector2.Distance(p, c) + (N(p, 3f, 60f) - 0.5f) * 2f;
                        if (d < r) return Ground.Plage;
                    }
                    if (p.x > 118f && Mathf.Abs(p.y - Pier.y) < 3.5f) return Ground.Mer; // la baie du ponton
                    return p.x > 124f + (N(p, 13f, 40f) - 0.5f) * 14f ? Ground.Mer : !dry && pool > 0.8f ? Ground.Mer : Ground.Plage;
                case Biome.Erables: return Ground.Automne;
                case Biome.Neiges: return !dry && pool > 0.66f ? Ground.Glace : Ground.Neige;
                case Biome.Champignons: return Ground.Mousse;
                case Biome.Marais: return !dry && pool > 0.6f ? Ground.Vase : Ground.Marais;
                case Biome.Jungle: return !dry && Mathf.Abs(N(p, 15f, 2100f) - 0.5f) < 0.045f && N(p, 8f, 2300f) > 0.3f ? Ground.Mer : Ground.Jungle;
                case Biome.Desert:
                    Vector2 o = p - Oasis;
                    if (o.x * o.x / 30f + o.y * o.y / 12f < 1f) return Ground.Mer;
                    return Quicksand(p) && !dry ? Ground.Mouvant : Ground.Sable;
                default: return !dry && pool > 0.72f ? Ground.Lave : Ground.Cendre;
            }
        }

        /// <summary>Des sables mouvants : de petites taches dans le désert, loin du chemin et de l'oasis (voir BiomeLife).</summary>
        public static bool Quicksand(Vector2 p) => N(p, 4f, 3300f) > 0.8f && N(p, 23f, 3500f) > 0.45f && !OnRoad(p, 4f) && Vector2.Distance(p, Oasis) > 12f;

        public static bool Liquid(Ground g) => g == Ground.Mer || g == Ground.Vase || g == Ground.Lave;

        /// <summary>De l'eau ou de la lave à cet endroit, ou juste à côté ?</summary>
        public static bool Wet(Vector2 p) => Liquid(GroundAt(p)) || Liquid(GroundAt(p + new Vector2(0.9f, 0f))) || Liquid(GroundAt(p - new Vector2(0.9f, 0f)))
            || Liquid(GroundAt(p + new Vector2(0f, 0.9f))) || Liquid(GroundAt(p - new Vector2(0f, 0.9f)));
    }
}
