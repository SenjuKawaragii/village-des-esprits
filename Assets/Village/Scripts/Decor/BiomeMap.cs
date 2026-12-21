using UnityEngine;

namespace Village.Decor
{
    public enum Biome { Village = -1, Cote, Erables, Neiges, Champignons, Marais, Jungle, Desert, Cendres }

    /// <summary>Ce qu'il y a par terre. L'ordre compte : le plus grand passe par-dessus le plus petit, aux bords.</summary>
    public enum Ground : byte { Herbe, Mer, Vase, Lave, Glace, Plage, Sable, Cendre, Marais, Jungle, Automne, Mousse, Neige, Chemin, Mouvant, Prairie, Savane, Aiguilles, Petales, Ocre, Eboulis, Roche, Hautfond, Pont } // toujours ajouter à la fin

    /// <summary>Le paysage : plus précis que le biome (les huit premiers ont le même numéro que leur biome). Rien n'est enregistré.</summary>
    public enum Paysage { Village = -1, Cote, Erables, Neiges, Champignons, Marais, Jungle, Desert, Cendres, Taiga, Savane, Mangrove, Montagnes, Glacier, Prairie, Bambous, Cerisiers, Canyon }

    /// <summary>
    /// Le plan du monde (680 × 680 cases), tout autour du village et de ses terres. Rien n'est enregistré : chaque point de la carte
    /// se calcule toujours de la même façon (même carte à chaque partie, et chez tous les joueurs en coop).
    /// - Au milieu, l'ancien plan (jusqu'à 158 cases du centre environ) : les huit biomes rangés comme une horloge
    ///   (côte à l'est, érables au nord-est, neiges au nord, champignons au nord-ouest, marais à l'ouest, jungle au sud-ouest,
    ///   désert au sud, cendres au sud-est). Tous les lieux y restent à leur place.
    /// - Autour, le nouveau monde suit le climat : froid au nord, chaud au sud, humide à l'ouest, et la grande baie à l'est.
    ///   Les paysages (Paysage) n'ont que des voisins logiques : glacier, neiges, taïga, champignons, érables, cerisiers, prairie,
    ///   bambous, marais, mangrove, jungle, savane, désert, canyon, cendres. Des chaînes de montagnes (sommets infranchissables),
    ///   des rivières avec des gués, et des ponts là où passent les chemins.
    /// - Chaque paysage dépend d'un des huit biomes (le froid, la renommée, l'exploration… restent par biome).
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

        // ------------------------------------------------------------------ Le grand monde

        /// <summary>Jusque-là (en carré, avec un bord irrégulier) : l'ancien plan en huit parts, qui ne bouge pas (tous les lieux y sont).</summary>
        const float OldWorld = 158f;

        public static readonly string[] PaysageNames =
        {
            "La côte", "La forêt d'érables", "Les terres de neige", "La forêt aux champignons", "Les marais", "La jungle", "Le désert", "Les terres de cendres",
            "La taïga", "La savane", "La mangrove", "Les montagnes", "Le glacier", "La prairie", "La forêt de bambous", "La forêt de cerisiers", "Le canyon rouge",
        };

        /// <summary>Le biome (pour le froid, la renommée, l'exploration…) dont dépend chaque paysage.</summary>
        static readonly Biome[] Parents =
        {
            Biome.Cote, Biome.Erables, Biome.Neiges, Biome.Champignons, Biome.Marais, Biome.Jungle, Biome.Desert, Biome.Cendres,
            Biome.Neiges, Biome.Desert, Biome.Marais, Biome.Village /* montagnes : celui d'en dessous */, Biome.Neiges, Biome.Erables, Biome.Champignons, Biome.Erables, Biome.Desert,
        };

        static bool Old(Vector2 p) => Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) + (N(p, 23f, 900f) - 0.5f) * 24f < OldWorld;

        /// <summary>De 0 (très froid) à 1 (très chaud) : plus froid vers le nord, plus chaud vers le sud, avec de grandes langues de bruit.</summary>
        public static float Temperature(Vector2 p) => 0.5f - p.y / 430f + (N(p, 60f, 610f) - 0.5f) * 0.6f + (N(p, 18f, 640f) - 0.5f) * 0.14f;

        /// <summary>De 0 (sec) à 1 (humide) : plus humide vers l'ouest, plus sec loin dans le sud.</summary>
        public static float Humidity(Vector2 p) => 0.45f - p.x / 900f - Mathf.Max(0f, -p.y - 60f) / 800f + (N(p, 70f, 810f) - 0.5f) * 0.8f + (N(p, 22f, 840f) - 0.5f) * 0.18f;

        static float Volcano(Vector2 p) => N(p, 70f, 1010f) * 0.8f + (p.x - Mathf.Abs(p.y) * 0.2f) / 600f;

        /// <summary>La grande baie de l'est : en dessous de 1, c'est la mer.</summary>
        static float Bay(Vector2 p)
        {
            float dx = (p.x - 210f) / 92f, dy = p.y / 150f;
            return dx * dx + dy * dy + (N(p, 14f, 1110f) - 0.5f) * 0.35f;
        }

        /// <summary>Les chaînes de montagnes : près de 1 sur la crête.</summary>
        static float Ridge(Vector2 p) => 1f - Mathf.Abs(2f * N(p, 95f, 5100f) - 1f);

        static Biome OldAt(Vector2 p)
        {
            float a = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg / 45f + (N(p, 17f, 520f) - 0.5f) * 0.5f + (N(p, 6f, 730f) - 0.5f) * 0.16f;
            return (Biome)((Mathf.RoundToInt(a) + 16) % 8);
        }

        /// <summary>Le paysage d'après le climat (dans le nouveau monde) : chaque biome n'a que des voisins logiques.</summary>
        static Paysage Climate(Vector2 p, float t, float h)
        {
            if (t < -0.13f) return Paysage.Glacier;
            if (t < 0.05f) return Paysage.Neiges;
            if (t < 0.3f) return h > 0.62f ? Paysage.Champignons : Paysage.Taiga;
            if (t > 0.75f && Volcano(p) > 0.78f) return Paysage.Cendres;
            if (t >= 0.7f)
            {
                if (h < 0.25f) return N(p, 26f, 1400f) > 0.66f ? Paysage.Canyon : Paysage.Desert;
                return h < 0.55f ? Paysage.Savane : Paysage.Jungle;
            }
            if (h < 0.33f) return Paysage.Prairie;
            if (h < 0.6f) return N(p, 24f, 1300f) > 0.62f ? Paysage.Cerisiers : Paysage.Erables;
            return h < 0.76f ? Paysage.Bambous : Paysage.Marais;
        }

        /// <summary>Le biome et le paysage d'un point. old = dans l'ancien plan en huit parts.</summary>
        public static void Classify(Vector2 p, out Biome biome, out Paysage look, out bool old)
        {
            old = true;
            float r = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
            if (r < Inner || r + (N(p, 11f, 310f) - 0.5f) * 13f < 68f) { biome = Biome.Village; look = Paysage.Village; return; }
            if (Old(p))
            {
                // L'ancien plan, avec quelques nuances : la taïga au bord des neiges, des cerisiers chez les érables, la savane au bord du désert
                biome = OldAt(p);
                look = (Paysage)(int)biome;
                if (biome == Biome.Neiges && Temperature(p) > 0.24f) look = Paysage.Taiga;
                else if (biome == Biome.Erables && N(p, 24f, 1300f) > 0.7f) look = Paysage.Cerisiers;
                else if (biome == Biome.Desert && Humidity(p) > 0.45f) look = Paysage.Savane;
                return;
            }
            old = false;
            if (Bay(p) < 1f) { biome = Biome.Cote; look = Paysage.Cote; return; }
            float t = Temperature(p), h = Humidity(p);
            look = Climate(p, t, h);
            if (Bay(p) < 1.12f && t > 0.25f) look = t > 0.6f && h > 0.55f ? Paysage.Mangrove : Paysage.Cote; // le bord de la baie
            if ((look == Paysage.Marais && t > 0.55f) || (look == Paysage.Jungle && h > 0.82f)) look = Paysage.Mangrove;
            biome = Parents[(int)look];
            if (Ridge(p) > 0.93f && N(p, 40f, 5200f) > 0.4f) look = Paysage.Montagnes; // le biome reste celui d'en dessous
        }

        public static Biome At(Vector2 p) { Classify(p, out var b, out _, out _); return b; }

        /// <summary>Le paysage (plus précis que le biome) : taïga, savane, mangrove, montagnes…</summary>
        public static Paysage PaysageAt(Vector2 p) { Classify(p, out _, out var l, out _); return l; }

        // ------------------------------------------------------------------ Les chemins

        static (Vector2 from, Vector2 dir, float len, int wave)[] roads;

        /// <summary>
        /// Les chemins : du village au grand lieu de chaque biome (les huit anciens), puis du grand lieu jusqu'au bout du monde
        /// (sauf vers la mer), et une grande route en cercle qui fait le tour (coupée par la baie).
        /// </summary>
        static (Vector2, Vector2, float, int)[] Roads()
        {
            var list = new System.Collections.Generic.List<(Vector2, Vector2, float, int)>();
            void Add(Vector2 a, Vector2 b, int wave) { float l = (b - a).magnitude; list.Add((a, (b - a) / l, l, wave)); }
            for (int i = 0; i < 8; i++)
            {
                Vector2 to = Centers[i];
                Add(to * (Inner / Mathf.Max(Mathf.Abs(to.x), Mathf.Abs(to.y))), to, i);
            }
            for (int i = 1; i < 8; i++)
            {
                Vector2 to = Centers[i].normalized * 318f;
                float m = Mathf.Max(Mathf.Abs(to.x), Mathf.Abs(to.y));
                if (m > 318f) to *= 318f / m;
                Add(Centers[i], to, 10 + i);
            }
            const float Round = 232f;
            for (int k = 0; k < 32; k++)
            {
                float a0 = k * Mathf.PI * 2f / 32f, a1 = (k + 1) * Mathf.PI * 2f / 32f;
                var a = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * Round;
                var b = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * Round;
                if (Bay((a + b) / 2f) < 1.25f) continue;
                Add(a, b, 20 + k);
            }
            return list.ToArray();
        }

        /// <summary>Sur un chemin ?</summary>
        public static bool OnRoad(Vector2 p, float width)
        {
            var all = roads ??= Roads(); // d'un coup : la carte se calcule sur un autre fil
            for (int i = 0; i < all.Length; i++)
            {
                var (from, d, len, wave) = all[i];
                float qx = p.x - from.x, qy = p.y - from.y, t = qx * d.x + qy * d.y;
                if (t < -1f || t > len) continue;
                float side = qx * -d.y + qy * d.x;
                if (side > 4f + width || side < -4f - width) continue;
                float k = Mathf.Clamp01(t / len);
                if (Mathf.Abs(side - Mathf.Sin(k * 9f + wave) * 4f * Mathf.Sin(k * Mathf.PI)) < width) return true;
            }
            return false;
        }

        /// <summary>Les trois villages de la grande histoire (actes IX à XI) : Kazeno dans la prairie, Takemura dans les bambous, Sakurazaka sous les cerisiers.</summary>
        public static readonly Vector2[] Villages = { new Vector2(-6f, -172f), new Vector2(-231f, 37f), new Vector2(142f, 142f) };
        public static readonly string[] VillageNames = { "Kazeno", "Takemura", "Sakurazaka" };

        /// <summary>Le nom du village le plus proche.</summary>
        public static string VillageNear(Vector2 p)
        {
            int best = 0;
            for (int i = 1; i < Villages.Length; i++) if (Vector2.Distance(p, Villages[i]) < Vector2.Distance(p, Villages[best])) best = i;
            return VillageNames[best];
        }

        /// <summary>Près d'un grand lieu, d'un village, d'un coffre, d'un donjon, d'une cascade, d'une stèle, d'un temple ou d'une cachette : pas d'eau, pas de lave, et rien ne pousse.</summary>
        public static bool Cleared(Vector2 p, float extra = 0f)
        {
            foreach (var c in Centers) if (Vector2.Distance(p, c) < 12f + extra) return true;
            foreach (var c in Villages) if (Vector2.Distance(p, c) < 20f + extra) return true;
            foreach (var c in Hamlets.Centers) if (Vector2.Distance(p, c) < 23f + extra) return true; // les villages de la grande route
            foreach (var c in Plus.BiomeFestivals.Grounds) if (Vector2.Distance(p, c) < 11f + extra) return true; // les terrains de fête
            foreach (var c in Cities.Centers) if (Mathf.Abs(p.x - c.x) < 40f + extra && Mathf.Abs(p.y - c.y) < 31f + extra) return true; // les grandes cités et leurs camps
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
            Classify(p, out var b, out var look, out bool old);
            bool road = OnRoad(p, 1.35f);
            if (b == Biome.Village) return road ? Ground.Chemin : Ground.Herbe;
            var g = Base(p, b, look, old);
            if (!road) return g;
            if (!old && Bay(p) < 1f) return g; // pas de chemin dans la mer
            return Liquid(g) || g == Ground.Hautfond ? Ground.Pont : Ground.Chemin; // un pont au-dessus de l'eau
        }

        /// <summary>Les rivières du nouveau monde (pas dans les terres trop sèches).</summary>
        static bool River(Vector2 p, float h) => h >= 0.2f && (Mathf.Abs(N(p, 110f, 4200f) - 0.5f) < 0.0065f || Mathf.Abs(N(p, 75f, 4400f) - 0.5f) < 0.005f);

        static Ground Base(Vector2 p, Biome b, Paysage look, bool old)
        {
            bool dry = Cleared(p, (N(p, 4f, 90f) - 0.5f) * 3f);
            float pool = N(p, 9f, 1200f) * 0.75f + N(p, 4f, 1500f) * 0.25f;
            if (old)
            {
                // L'ancien plan : exactement comme avant (seuls les sols de la taïga, des cerisiers et de la savane changent)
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
                    case Biome.Erables: return look == Paysage.Cerisiers ? Ground.Petales : Ground.Automne;
                    case Biome.Neiges: return !dry && pool > 0.66f ? Ground.Glace : look == Paysage.Taiga ? Ground.Aiguilles : Ground.Neige;
                    case Biome.Champignons: return Ground.Mousse;
                    case Biome.Marais: return !dry && pool > 0.6f ? Ground.Vase : Ground.Marais;
                    case Biome.Jungle: return !dry && Mathf.Abs(N(p, 15f, 2100f) - 0.5f) < 0.045f && N(p, 8f, 2300f) > 0.3f ? Ground.Mer : Ground.Jungle;
                    case Biome.Desert:
                        Vector2 o = p - Oasis;
                        if (o.x * o.x / 30f + o.y * o.y / 12f < 1f) return Ground.Mer;
                        if (look == Paysage.Savane) return Ground.Savane;
                        return Quicksand(p) && !dry ? Ground.Mouvant : Ground.Sable;
                    default: return !dry && pool > 0.72f ? Ground.Lave : Ground.Cendre;
                }
            }

            // Le nouveau monde
            float bay = Bay(p);
            if (bay < 1f) return bay < 0.6f && N(p, 11f, 1210f) > 0.92f ? Ground.Plage : Ground.Mer; // la baie, et ses îlots
            float t = Temperature(p);
            if (look == Paysage.Montagnes && !dry && Ridge(p) > 0.975f && N(p, 30f, 5300f) > 0.38f) return Ground.Roche; // les sommets : on ne passe pas
            if (!dry && look != Paysage.Cote && River(p, Humidity(p)))
            {
                if (N(p, 9f, 4100f) > 0.72f) return Ground.Hautfond; // un gué
                return t < 0.15f ? Ground.Glace : Ground.Mer;
            }
            switch (look)
            {
                case Paysage.Montagnes: return t < 0.25f ? Ground.Neige : Ground.Eboulis;
                case Paysage.Cote: return Ground.Plage;
                case Paysage.Mangrove: return pool > 0.5f ? Ground.Hautfond : Ground.Marais;
                case Paysage.Erables: return Ground.Automne;
                case Paysage.Cerisiers: return Ground.Petales;
                case Paysage.Prairie: return !dry && pool > 0.84f ? Ground.Mer : Ground.Prairie;
                case Paysage.Bambous: return Ground.Jungle;
                case Paysage.Neiges: return !dry && pool > 0.66f ? Ground.Glace : Ground.Neige;
                case Paysage.Glacier: return !dry && pool > 0.5f ? Ground.Glace : Ground.Neige;
                case Paysage.Taiga: return !dry && pool > 0.8f ? Ground.Glace : Ground.Aiguilles;
                case Paysage.Champignons: return Ground.Mousse;
                case Paysage.Marais: return !dry && pool > 0.6f ? Ground.Vase : Ground.Marais;
                case Paysage.Jungle: return Ground.Jungle;
                case Paysage.Desert: return Quicksand(p) && !dry ? Ground.Mouvant : !dry && pool > 0.88f ? Ground.Mer : Ground.Sable;
                case Paysage.Savane: return !dry && pool > 0.86f ? Ground.Mer : Ground.Savane;
                case Paysage.Canyon: return !dry && Mathf.Abs(N(p, 16f, 1500f) - 0.5f) < 0.04f && N(p, 7f, 1600f) > 0.35f ? Ground.Roche : Ground.Ocre;
                default: return !dry && pool > 0.72f ? Ground.Lave : Ground.Cendre;
            }
        }

        /// <summary>Des sables mouvants : de petites taches dans le désert, loin du chemin et de l'oasis (voir BiomeLife).</summary>
        public static bool Quicksand(Vector2 p) => N(p, 4f, 3300f) > 0.8f && N(p, 23f, 3500f) > 0.45f && !OnRoad(p, 4f) && Vector2.Distance(p, Oasis) > 12f;

        public static bool Liquid(Ground g) => g == Ground.Mer || g == Ground.Vase || g == Ground.Lave;

        /// <summary>On ne passe pas : de l'eau, de la lave ou un rocher de montagne.</summary>
        public static bool Solid(Ground g) => Liquid(g) || g == Ground.Roche;

        /// <summary>Rien ne doit être posé là : de l'eau, de la lave ou un sommet, à cet endroit ou juste à côté.</summary>
        public static bool Blocked(Vector2 p) => Solid(GroundAt(p)) || Solid(GroundAt(p + new Vector2(0.9f, 0f))) || Solid(GroundAt(p - new Vector2(0.9f, 0f)))
            || Solid(GroundAt(p + new Vector2(0f, 0.9f))) || Solid(GroundAt(p - new Vector2(0f, 0.9f)));

        /// <summary>De l'eau ou de la lave à cet endroit, ou juste à côté ?</summary>
        public static bool Wet(Vector2 p) => Liquid(GroundAt(p)) || Liquid(GroundAt(p + new Vector2(0.9f, 0f))) || Liquid(GroundAt(p - new Vector2(0.9f, 0f)))
            || Liquid(GroundAt(p + new Vector2(0f, 0.9f))) || Liquid(GroundAt(p - new Vector2(0f, 0.9f)));
    }
}
