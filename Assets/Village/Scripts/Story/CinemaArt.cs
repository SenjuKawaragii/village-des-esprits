using System;
using UnityEngine;

namespace Village.Story
{
    /// <summary>Le ton d'un plan : film (normal), passé (sépia), futur (bleuté, avec des lignes d'écran), photo.</summary>
    public enum CineLook { Film, Passe, Futur, Photo }

    /// <summary>
    /// Les images des cinématiques, peintes en code (320 × 180 pixels, agrandies à l'écran).
    /// Chaque image a un nom (« aube », « kagero »…) ; Paint la peint, avec le ton voulu.
    /// Rien ici ne dépend d'Unity sauf Color, Color32 et Mathf : on peut les essayer hors du jeu.
    /// </summary>
    public static class CinemaArt
    {
        public const int W = 320, H = 180;

        /// <summary>Peint une image. Les calques (« vitesse », « bords ») restent transparents autour.</summary>
        public static Color32[] Paint(string id, CineLook look)
        {
            var p = new Painter();
            switch (id)
            {
                case "aube": Dawn(p); break;
                case "brume": FogOpens(p); break;
                case "lumieres": FarLights(p); break;
                case "mille": ThousandLanterns(p); break;
                case "gardiens": Guardians(p); break;
                case "serpent": Serpent(p); break;
                case "renard": FireFox(p); break;
                case "kagero": Kagero(p); break;
                case "masque": Mask(p); break;
                case "envol": Rising(p); break;
                case "neokaze": NeoKaze(p); break;
                case "statue": Statue(p); break;
                case "place": Plaza(p); break;
                case "kazeno": Kazeno(p); break;
                case "frontiere": Frontier(p); break;
                case "lettres": Letters(p); break;
                case "moulins": StillMills(p); break;
                case "vent": WindGuardian(p); break;
                case "grande": GreatLantern(p); break;
                case "bambous": Bamboos(p); break;
                case "calligraphe": Calligrapher(p); break;
                case "encre": FleeingInk(p); break;
                case "sakurazaka": FestivalTown(p); break;
                case "danse": Dancer(p); break;
                case "scene": Stage(p); break;
                case "larme": KageroCries(p); break;
                case "forteresse": IronFortress(p); break;
                case "armee": IronArmy(p); break;
                case "paix": FourCities(p); break;
                case "duel": Duel(p); return p.px;          // teinté à l'écran par la couleur du boss
                case "vitesse": SpeedLines(p); return p.px; // calque transparent
                case "bords": Edges(p); return p.px;        // calque transparent
                default: p.Sky(C("1a1426"), C("3a2c48")); break;
            }
            if (look == CineLook.Passe) p.Sepia();
            else if (look == CineLook.Futur) p.Future();
            p.Vignette(look == CineLook.Photo ? 0.12f : 0.3f);
            return p.px;
        }

        static Color C(string hex) => Painter.Hex(hex);

        // ================================================================== Les plans

        /// <summary>Le village à l'aube, et le mur de brouillard au loin.</summary>
        static void Dawn(Painter p)
        {
            p.Sky3(C("2a3264"), C("e48a8c"), C("ffd08a"), 40f);
            p.Glow(250f, 62f, 70f, C("fff0b0"), 0.55f);
            p.Disc(250f, 62f, 11f, C("fff6d8"));
            p.Hills(70f, 10f, 0.02f, 3, C("8a84a8"));
            p.Mist(55f, 130f, C("f4ecf0"), 0.95f, 5, 0.012f);
            p.Hills(48f, 12f, 0.015f, 7, C("4a3c58"));
            // Les toits du village sur la colline
            p.House(70f, 40f, 30f, 12f, C("3a2c3c"), C("2a1f2e"));
            p.House(108f, 44f, 24f, 10f, C("3a2c3c"), C("2a1f2e"));
            p.House(140f, 38f, 34f, 13f, C("3a2c3c"), C("2a1f2e"));
            p.Torii(196f, 44f, 1.1f, C("2a1f2e"));
            for (int i = 0; i < 5; i++) p.Lantern(80f + i * 22f, 30f + (i % 2) * 6f, 1.6f, C("ffb060"));
            p.Hills(18f, 6f, 0.03f, 11, C("241a28"));
            p.Fox(232f, 22f, 1.3f, C("1a1220"), false);
        }

        /// <summary>Le brouillard s'ouvre : des montagnes inconnues apparaissent.</summary>
        static void FogOpens(Painter p)
        {
            p.Sky3(C("5a7ab8"), C("f2b0a0"), C("ffe0a0"), 30f);
            p.Glow(160f, 80f, 90f, C("fff4c8"), 0.5f);
            p.Peaks(80f, 60f, 0.018f, 21, C("7c86b4"), C("eef0ff"));
            p.Peaks(70f, 34f, 0.03f, 23, C("6a6e9c"), C("dfe4ff"));
            p.Hills(60f, 8f, 0.04f, 25, C("5c7a78"));
            p.River(60f, C("ffe8b0"));
            // Le brouillard se retire de chaque côté
            p.Mist(40f, 150f, C("f8f0f0"), 0.9f, 27, 0.01f, x => Mathf.Clamp01(Mathf.Abs(x - 160f) / 110f - 0.15f));
            p.Hills(32f, 10f, 0.02f, 29, C("3c4a3c"));
            p.Hills(14f, 6f, 0.03f, 31, C("1e2420"));
            p.Person(140f, 14f, 22f, C("15181a"));
            p.Fox(156f, 14f, 1.1f, C("15181a"), false);
        }

        /// <summary>La nuit, des centaines de petites lumières sur les terres revenues.</summary>
        static void FarLights(Painter p)
        {
            p.Sky3(C("0c0c24"), C("1c2050"), C("3a3a6a"), 60f);
            p.Stars(160, 41, 90f);
            p.Disc(60f, 140f, 14f, C("f4f0dc"));
            p.Glow(60f, 140f, 40f, C("d8e0ff"), 0.25f);
            p.Hills(95f, 14f, 0.012f, 43, C("2a2c58"));
            p.Hills(75f, 16f, 0.02f, 45, C("22224a"));
            p.Hills(52f, 14f, 0.028f, 47, C("1a1a3a"));
            var r = new Painter.Rng(49);
            for (int i = 0; i < 260; i++)
            {
                float x = r.F() * W, y = 40f + r.F() * 62f;
                if (!p.Inside(x, y)) continue;
                p.Lantern(x, y, 0.35f + r.F() * 0.45f, r.F() < 0.8f ? C("ffc070") : C("ffe8a0"));
            }
            p.Hills(18f, 8f, 0.02f, 51, C("0a0a16"));
            p.Person(150f, 18f, 24f, C("06060c"));
            p.Fox(170f, 18f, 1.15f, C("06060c"), true);
        }

        /// <summary>Il y a mille ans : la ville aux mille lanternes.</summary>
        static void ThousandLanterns(Painter p)
        {
            p.Sky3(C("140c28"), C("38204a"), C("70385a"), 50f);
            p.Stars(80, 61, 120f);
            var r = new Painter.Rng(63);
            for (int i = 0; i < 420; i++)
            {
                float x = r.F() * W, y = 60f + r.F() * 118f, s = 0.3f + r.F() * r.F() * 1.6f;
                p.Lantern(x, y, s, r.F() < 0.85f ? C("ffb058") : C("ffd88a"));
            }
            // Les pagodes
            for (int i = 0; i < 7; i++) p.Pagoda(20f + i * 46f + (i % 2) * 8f, 40f, 3 + (i * 5 % 3), 18f + i % 3 * 4f, C("1e1220"));
            p.Rect(0, 0, W, 40, C("140a18"));
            for (int i = 0; i < 40; i++) p.Lantern(r.F() * W, 5f + r.F() * 30f, 0.3f + r.F() * 0.4f, C("ff9a48"));
        }

        /// <summary>Les huit gardiens, et la petite flamme au milieu.</summary>
        static void Guardians(Painter p)
        {
            p.Sky3(C("1a1030"), C("3c2650"), C("7a4a60"), 50f);
            p.Disc(160f, 112f, 50f, C("f6e8c8"));
            p.Glow(160f, 112f, 100f, C("ffe8c0"), 0.3f);
            p.Poly(C("120a18"), (0f, 0f), (320f, 0f), (320f, 40f), (230f, 52f), (90f, 52f), (0f, 40f));
            string[] colors = { "ff7a5a", "7ad0ff", "9cf07a", "ffd85a", "c890ff", "ff9ad0", "7af0d8", "ffffff" };
            for (int i = 0; i < 8; i++)
            {
                float x = 70f + i * 26f + (i >= 4 ? 18f : 0f), h = 34f + (i * 7 % 5);
                p.Person(x, 52f, h, C("120a18"));
                p.Lantern(x + 5f, 52f + h * 0.62f, 1.3f, C(colors[i]));
            }
            p.Fox(160f, 52f, 1.1f, C("120a18"), true);
            p.Glow(166f, 62f, 18f, C("ffb040"), 0.6f);
        }

        /// <summary>Le serpent aux têtes multiples avale la ville.</summary>
        static void Serpent(Painter p)
        {
            p.Sky3(C("08040e"), C("2a0c34"), C("5a1838"), 40f);
            for (int k = 0; k < 5; k++)
            {
                float baseX = 30f + k * 64f, phase = k * 1.7f;
                p.Snake(baseX, 0f, 100f + (k % 2) * 28f, phase, 15f - k % 2 * 3f, C("060208"), C("ff3048"));
            }
            var r = new Painter.Rng(71);
            for (int i = 0; i < 80; i++) p.Lantern(r.F() * W, 20f + r.F() * 120f, 0.3f + r.F() * 0.5f, r.F() < 0.5f ? C("ff9a48") : C("5a3a48"));
            for (int i = 0; i < 6; i++) p.Pagoda(15f + i * 56f, 0f, 2 + i % 2, 16f, C("0a040c"));
            p.Mist(0f, 50f, C("6a2a5a"), 0.35f, 73, 0.03f);
        }

        /// <summary>Un renard de feu court vers le brouillard, une lanterne dans la gueule.</summary>
        static void FireFox(Painter p)
        {
            p.Sky3(C("06040a"), C("140c1a"), C("2a1824"), 40f);
            p.Mist(30f, 160f, C("c8c0d0"), 0.85f, 81, 0.015f, x => Mathf.Clamp01((x - 170f) / 60f));
            p.Hills(30f, 6f, 0.03f, 83, C("0e0a10"));
            var r = new Painter.Rng(85);
            for (int i = 0; i < 70; i++)
            {
                float t = r.F();
                float x = 20f + t * 120f, y = 34f + Mathf.Sin(t * 9f) * 4f + r.F() * 10f;
                p.Disc(x, y, 0.6f + r.F() * 1.2f, r.F() < 0.5f ? C("ff8a30") : C("ffd060"), 0.4f + t * 0.6f);
            }
            p.Glow(160f, 42f, 46f, C("ff9a3a"), 0.55f);
            p.Fox(160f, 32f, 2.4f, C("ff7a2a"), true);
            p.Lantern(186f, 52f, 2.2f, C("ffe8a0"));
        }

        /// <summary>Kagerō : une enfant à l'ombrelle, au milieu des lanternes noires.</summary>
        static void Kagero(Painter p)
        {
            p.Sky3(C("0a0a18"), C("1c1834"), C("3a3258"), 50f);
            p.Disc(160f, 116f, 40f, C("e8e4f4"));
            p.Glow(160f, 116f, 80f, C("c8c0ff"), 0.25f);
            p.Hills(36f, 6f, 0.03f, 91, C("141024"));
            p.Grass(36f, C("1c1630"), 93);
            var r = new Painter.Rng(95);
            for (int i = 0; i < 26; i++)
            {
                float a = r.F() * 6.28f, d = 40f + r.F() * 110f;
                float x = 160f + Mathf.Cos(a) * d * 1.2f, y = 80f + Mathf.Sin(a) * d * 0.45f;
                p.DarkLantern(x, y, 0.8f + r.F() * 1.2f);
            }
            p.Person(160f, 36f, 30f, C("0c0816"));
            p.Parasol(162f, 62f, 18f, C("2a1838"), C("8a6ab8"));
            for (int i = 0; i < 6; i++) p.Dragonfly(100f + r.F() * 120f, 50f + r.F() * 60f, C("9ae0ff"));
        }

        /// <summary>Le masque de libellule, de très près.</summary>
        static void Mask(Painter p)
        {
            p.Sky3(C("08060e"), C("1a1028"), C("2c1a3c"), 90f);
            p.Glow(160f, 84f, 120f, C("6a4a9a"), 0.35f);
            p.Oval(160f, 88f, 50f, 62f, C("120a18"));                  // les cheveux
            p.Oval(160f, 78f, 36f, 46f, C("e8e0ec"));                  // le visage
            p.Oval(160f, 70f, 30f, 36f, C("f6f0f6"), 0.5f);
            p.Rect(124, 104, 72, 22, C("120a18"));                       // la frange
            p.Wing(160f, 92f, -1, C("b8a8e0"), C("3a2a5a"));            // le masque : deux ailes de libellule
            p.Wing(160f, 92f, 1, C("b8a8e0"), C("3a2a5a"));
            p.Oval(160f, 92f, 4f, 8f, C("3a2a5a"));
            p.Oval(144f, 92f, 6f, 3f, C("08040c"));                    // les yeux, dans le masque
            p.Oval(176f, 92f, 6f, 3f, C("08040c"));
            p.Disc(145f, 92f, 1.2f, C("e0d8ff"));
            p.Disc(177f, 92f, 1.2f, C("e0d8ff"));
            p.Rect(155, 54, 10, 1, C("8a4a6a"));                         // la bouche, triste
            p.Rect(140, 60, 6, 1, C("e8a8c0"), 0.6f); p.Rect(174, 60, 6, 1, C("e8a8c0"), 0.6f);
            p.Parasol(160f, 140f, 150f, C("1e1028"), C("4a3068"), false);
            var r = new Painter.Rng(101);
            for (int i = 0; i < 12; i++) p.DarkLantern(r.F() < 0.5f ? 16f + r.F() * 70f : 234f + r.F() * 70f, 16f + r.F() * 110f, 0.8f + r.F());
        }

        /// <summary>Une lanterne monte dans la nuit : un nom revient.</summary>
        static void Rising(Painter p)
        {
            p.Sky3(C("0a1030"), C("1e2a5a"), C("3c3c70"), 40f);
            p.Stars(140, 111, 60f);
            var r = new Painter.Rng(113);
            for (int i = 0; i < 40; i++) p.Disc(150f + r.F() * 20f, 60f + r.F() * 70f, 0.5f, C("ffe8a0"), 0.6f);
            p.Glow(160f, 132f, 50f, C("ffd070"), 0.5f);
            p.Lantern(160f, 132f, 3.2f, C("ffd070"));
            p.House(40f, 20f, 50f, 18f, C("141428"), C("0c0c1c"));
            p.House(250f, 22f, 56f, 20f, C("141428"), C("0c0c1c"));
            p.Rect(0, 0, W, 20, C("0c0c1c"));
            for (int i = 0; i < 6; i++) p.Person(110f + i * 18f, 20f, 18f + i % 2 * 3f, C("06060e"));
            p.Fox(222f, 20f, 1f, C("06060e"), true);
        }

        /// <summary>Néo-Kaze, la ville du futur. Des fenêtres s'éteignent : les noms s'effacent.</summary>
        static void NeoKaze(Painter p)
        {
            p.Sky3(C("120a2a"), C("3a1a5a"), C("e05a8a"), 40f);
            p.Disc(240f, 120f, 22f, C("ffb0c8"), 0.8f);
            var r = new Painter.Rng(121);
            for (int i = 0; i < 26; i++)
            {
                float x = i * 13f - 6f + r.F() * 6f, h = 50f + r.F() * 100f, w = 10f + r.F() * 8f;
                bool fading = x > 170f && x < 260f;
                p.Rect((int)x, 0, (int)w, (int)h, fading ? C("4a4458") : C("1a1230"));
                for (int wy = 6; wy < h - 4; wy += 6)
                    for (int wx = 2; wx < w - 2; wx += 4)
                        if (r.F() < (fading ? 0.15f : 0.55f)) p.Rect((int)x + wx, wy, 2, 3, fading ? C("8a8498") : r.F() < 0.7f ? C("6ae8ff") : C("ff7ac0"));
            }
            p.Glow(215f, 90f, 60f, C("e8e8ff"), 0.3f);
            p.Rect(0, 0, W, 6, C("0a0618"));
        }

        /// <summary>La statue de la gardienne, sur la place de Néo-Kaze. Son nom s'efface de la plaque.</summary>
        static void Statue(Painter p)
        {
            p.Sky3(C("1a2a4a"), C("4a6a9a"), C("a8c8e8"), 40f);
            p.Tree(240f, 30f, 1.8f, C("3a2a2a"), C("ffb0c8"));
            p.Rect(120, 30, 80, 28, C("6a7088"));
            p.Rect(124, 34, 72, 20, C("8a90a8"));
            p.Rect(136, 40, 48, 8, C("e8ecf4"));                      // la plaque, presque blanche
            p.Rect(140, 43, 10, 2, C("9aa0b4"));
            p.Person(160f, 58f, 52f, C("8a90a8"));
            p.Poly(C("c8d0e0"), (166f, 80f), (190f, 112f), (192f, 110f), (168f, 78f)); // l'épée levée
            p.Rect(0, 0, W, 30, C("3a4258"));
            for (int x = 0; x < W; x += 16) p.Rect(x, 0, 1, 30, C("2e3448"));
        }

        /// <summary>La place du village, un jour de beau temps (fond des photos).</summary>
        static void Plaza(Painter p)
        {
            p.Sky3(C("7ab8f0"), C("a8d8f8"), C("e0f0ff"), 80f);
            p.Cloud(70f, 150f, 30f); p.Cloud(230f, 160f, 24f);
            p.Hills(96f, 10f, 0.02f, 131, C("6aa060"));
            p.House(40f, 80f, 60f, 26f, C("e8d8c0"), C("bd4046"));
            p.House(250f, 80f, 64f, 28f, C("e8d8c0"), C("516a90"));
            p.Torii(160f, 82f, 1.4f, C("c8403c"));
            p.Rect(0, 0, W, 80, C("c6bfc6"));
            for (int y = 0; y < 80; y += 10) for (int x = (y / 10 % 2) * 10; x < W; x += 20) p.Rect(x, y, 10, 10, C("b3abb5"));
            p.Tree(18f, 80f, 1.4f, C("5a3a28"), C("ffb0c8"));
            p.Tree(302f, 80f, 1.4f, C("5a3a28"), C("6fa04a"));
        }

        /// <summary>Kazeno, le village du vent, au crépuscule : des moulins, et des gens immobiles.</summary>
        static void Kazeno(Painter p)
        {
            p.Sky3(C("2a2a5a"), C("d07a7a"), C("ffc88a"), 40f);
            p.Glow(80f, 70f, 60f, C("ffe0a0"), 0.5f);
            p.Hills(64f, 12f, 0.015f, 141, C("8a8a6a"));
            p.Hills(46f, 10f, 0.025f, 143, C("6a7a4a"));
            p.Windmill(60f, 50f, 34f, C("2a2030"), 0.3f);
            p.Windmill(250f, 46f, 40f, C("2a2030"), 1.1f);
            p.Windmill(200f, 60f, 22f, C("3a3040"), 0.7f);
            p.House(110f, 40f, 30f, 12f, C("3a2c3a"), C("2a1f2e"));
            p.House(150f, 38f, 26f, 11f, C("3a2c3a"), C("2a1f2e"));
            for (int i = 0; i < 4; i++) { p.Rect(96 + i * 30, 28, 1, 16, C("2a2030")); p.Lantern(96.5f + i * 30f, 44f, 1.2f, i % 2 == 0 ? C("ffb060") : C("6a5a50")); }
            p.Hills(22f, 6f, 0.03f, 145, C("3a4a2a"));
            p.Grass(22f, C("4a5a30"), 147);
            for (int i = 0; i < 5; i++) p.Person(70f + i * 40f, 24f + (i % 2) * 3f, 18f, C("1a1420"));
        }

        /// <summary>Tetsugane, la forteresse de fer : un donjon noir sous un ciel rouge, des cheminées qui crachent, des étendards.</summary>
        static void IronFortress(Painter p)
        {
            p.Sky3(C("2a1018"), C("8a2a1a"), C("e0602a"), 46f);
            p.Glow(160f, 40f, 90f, C("ff7a2a"), 0.45f);
            p.Hills(58f, 10f, 0.02f, 201, C("3a1c1c"));
            p.Rect(70, 34, 180, 30, C("1e1418"));
            for (int x = 70; x < 250; x += 12) p.Rect(x, 64, 7, 5, C("1e1418")); // les créneaux
            p.Pagoda(160f, 64f, 4, 70f, C("140e12"));
            foreach (int x in new[] { 96, 120, 200, 226 })
            {
                p.Rect(x, 64, 7, 34, C("140e12"));
                p.Glow(x + 3.5f, 98f, 6f, C("ff8a3a"), 0.8f);
                p.Mist(100f, 170f, C("4a3a3a"), 0.35f, 203 + x, 0.03f, px => Mathf.Clamp01(Mathf.Abs(px - (x + 3.5f)) / 26f)); // la fumée, seulement au-dessus de la cheminée
            }
            for (int i = 0; i < 9; i++) p.Lantern(84f + i * 19f, 46f + (i % 2) * 6f, 1.3f, C("ff6a2a"));
            foreach (int x in new[] { 60, 262 }) { p.Rect(x, 22, 2, 56, C("140e12")); p.Rect(x + 2, 50, 12, 26, C("8a1e18")); p.Rect(x + 6, 60, 4, 8, C("140e12")); }
            p.Hills(24f, 6f, 0.03f, 207, C("1a1014"));
        }

        /// <summary>L'armée de fer en marche : des rangées de soldats, des lances, des étendards rouges.</summary>
        static void IronArmy(Painter p)
        {
            p.Sky3(C("1e1a2a"), C("6a3a3a"), C("c8743a"), 50f);
            p.Glow(250f, 64f, 50f, C("ffb060"), 0.4f);
            p.Disc(250f, 64f, 10f, C("ffd08a"));
            p.Hills(60f, 14f, 0.02f, 211, C("4a3a3a"));
            p.Hills(42f, 8f, 0.025f, 213, C("3a2a2e"));
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 16; i++)
                {
                    float x = 10f + i * 19f + row * 7f, y = 46f - row * 10f, h = 14f + row * 4f;
                    p.Person(x, y, h, C("140e14"));
                    p.Rect((int)x + 3, (int)y, 1, (int)(h * 1.6f), C("2a2228"));
                    p.Rect((int)x + 2, (int)(y + h * 1.6f), 3, 2, C("b8b0b8"));
                    if (i % 4 == row) { p.Rect((int)x - 2, (int)y, 1, (int)(h * 2f), C("140e14")); p.Rect((int)x - 1, (int)(y + h * 1.3f), 7, (int)(h * 0.6f), C("8a1e18")); }
                }
            p.Hills(14f, 4f, 0.03f, 215, C("1a1418"));
        }

        /// <summary>La paix : les quatre étendards des cités côte à côte, et des lanternes qui montent.</summary>
        static void FourCities(Painter p)
        {
            p.Sky3(C("1a2050"), C("5a4a8a"), C("e8a0a0"), 40f);
            p.Stars(60, 221, 90f);
            p.Hills(50f, 12f, 0.02f, 223, C("3a3a5a"));
            p.Pagoda(70f, 50f, 3, 40f, C("24203a"));
            p.Pagoda(250f, 50f, 4, 46f, C("24203a"));
            string[] cloth = { "8a1e18", "3a8ad0", "4a9a4a", "eef2f6" };
            for (int i = 0; i < 4; i++)
            {
                int x = 118 + i * 26;
                p.Rect(x, 26, 2, 60, C("1a1420"));
                p.Rect(x + 2, 58, 14, 26, C(cloth[i]));
            }
            for (int i = 0; i < 14; i++) p.Lantern(30f + i * 20f, 100f + (i * 37 % 50), 1.2f, C("ffb060"));
            p.Hills(22f, 6f, 0.03f, 225, C("1e1a2a"));
            for (int i = 0; i < 7; i++) p.Person(60f + i * 32f, 22f, 16f, C("141020"));
        }

        /// <summary>La limite de l'ancien monde : une vieille borne, et le brouillard qui se retire.</summary>
        static void Frontier(Painter p)
        {
            p.Sky3(C("8aa8d8"), C("d8d0e0"), C("f0e8e0"), 40f);
            p.Mist(30f, 170f, C("f8f4f4"), 0.75f, 151, 0.012f, x => Mathf.Clamp01(x / 200f));
            p.Hills(60f, 14f, 0.02f, 153, C("8aa888"));
            p.Hills(30f, 8f, 0.03f, 155, C("6a8a5a"));
            p.Grass(30f, C("5a7a4a"), 157);
            p.Rect(150, 30, 14, 40, C("8a8478"));
            p.Rect(152, 32, 10, 36, C("a49e92"));
            p.Poly(C("8a8478"), (148f, 70f), (157f, 78f), (166f, 70f));
            for (int i = 0; i < 4; i++) p.Rect(154, 40 + i * 7, 6, 2, C("6a645a"));
            p.Person(196f, 30f, 26f, C("4a3a3a"));                     // un voyageur sorti du brouillard
            p.Rect(203, 44, 8, 6, C("c8a06a"));                         // sa sacoche
        }

        /// <summary>Des lettres scellées, éparpillées dans l'herbe, qui attendent depuis mille ans.</summary>
        static void Letters(Painter p)
        {
            p.Sky3(C("6a8ab8"), C("a8c0d8"), C("d8e4e8"), 120f);
            p.Rect(0, 0, W, 120, C("6a8a4a"));
            p.Grass(120f, C("5a7a3a"), 161);
            var r = new Painter.Rng(163);
            for (int i = 0; i < 9; i++)
            {
                float x = 30f + r.F() * 260f, y = 20f + r.F() * 80f;
                p.Rect((int)x, (int)y, 26, 16, C("4a3a2a"));
                p.Rect((int)x + 1, (int)y + 1, 24, 14, C("f0e4c8"));
                p.Poly(C("d8c8a8"), (x + 1f, y + 15f), (x + 13f, y + 7f), (x + 25f, y + 15f));
                p.Disc(x + 13f, y + 7f, 2.4f, C("c83a3a"));
            }
            for (int i = 0; i < 5; i++) p.Dragonfly(40f + r.F() * 240f, 60f + r.F() * 50f, C("7ac8e8"));
        }

        // ------------------------------------------------------------------ Les villages (actes IX à XI)

        /// <summary>Kazeno en plein jour : les moulins ne tournent plus, un cerf-volant traîne dans l'herbe.</summary>
        static void StillMills(Painter p)
        {
            p.Sky3(C("8ab8e8"), C("c0dcf0"), C("eef4f0"), 70f);
            p.Cloud(60f, 150f, 26f); p.Cloud(250f, 140f, 34f);
            p.Hills(78f, 12f, 0.012f, 171, C("a8c088"));
            p.Hills(58f, 10f, 0.02f, 173, C("88a868"));
            p.Windmill(70f, 56f, 46f, C("e8dcc8"), 0.78f);
            p.Windmill(236f, 52f, 54f, C("e0d4c0"), 0.78f);
            p.Windmill(160f, 66f, 26f, C("c8bca8"), 0.78f);
            p.House(118f, 48f, 34f, 14f, C("e8d8c0"), C("8a5a3a"));
            p.House(190f, 46f, 30f, 13f, C("e8d8c0"), C("bd4046"));
            p.Grass(40f, C("6a9a4a"), 175);
            p.Rect(0, 0, W, 40, C("78a858"));
            p.Grass(20f, C("5a8a3a"), 177);
            p.Kite(110f, 14f, 1.4f, C("e84a3a"), C("ffd860"), 0.2f, false);
            p.Person(200f, 18f, 30f, C("5a4a4a"));
            p.Person(228f, 16f, 22f, C("6a5a5a"));
            for (int i = 0; i < 4; i++) p.Rect(20 + i * 70, 60, 30, 1, C("ffffff"), 0.15f); // le vent ne passe plus
        }

        /// <summary>Le passé : une jeune fille sur la colline, son cerf-volant tout là-haut, et le vent qui tourne autour d'elle.</summary>
        static void WindGuardian(Painter p)
        {
            p.Sky3(C("6a9ad8"), C("b0d0f0"), C("f0f0e0"), 60f);
            p.Hills(40f, 30f, 0.008f, 181, C("88b068"));
            p.Grass(40f, C("78a058"), 183);
            p.Windmill(36f, 40f, 40f, C("d8ccb8"), 0.2f);
            p.Windmill(286f, 36f, 44f, C("d8ccb8"), 1.0f);
            for (int k = 0; k < 7; k++)
            {
                float a0 = k * 0.9f;
                for (float t = 0f; t < 1f; t += 0.004f)
                {
                    float a = a0 + t * 5f, r = 20f + t * 90f;
                    p.Put((int)(160f + Mathf.Cos(a) * r * 1.4f), (int)(90f + Mathf.Sin(a) * r * 0.5f), C("ffffff"), 0.35f * (1f - t));
                }
            }
            p.Person(160f, 62f, 34f, C("3a2a3a"));
            p.Rect(164, 84, 30, 1, C("3a2a3a"));
            p.Kite(222f, 140f, 2f, C("e84a3a"), C("ffd860"), -0.3f, true);
            for (float t = 0f; t < 1f; t += 0.01f) p.Put((int)(194f + t * 26f), (int)(85f + t * 52f + Mathf.Sin(t * 9f) * 3f), C("3a2a3a"));
        }

        /// <summary>La grande lanterne se rallume au milieu du village, la nuit, et les moulins repartent.</summary>
        static void GreatLantern(Painter p)
        {
            p.Sky3(C("0c1030"), C("232a5a"), C("4a4070"), 50f);
            p.Stars(120, 191, 70f);
            p.Glow(160f, 92f, 110f, C("ffc060"), 0.45f);
            p.Windmill(50f, 34f, 50f, C("141428"), 0.5f);
            p.Windmill(268f, 30f, 56f, C("141428"), 1.3f);
            p.Rect(146, 30, 28, 8, C("4a4458")); p.Rect(152, 38, 16, 30, C("5a5468")); p.Rect(140, 68, 40, 6, C("5a5468"));
            p.Rect(144, 74, 32, 24, C("6a6478")); p.Rect(150, 78, 20, 16, C("ffd070")); p.Rect(157, 78, 6, 16, C("fff4c8"));
            p.Poly(C("4a4458"), (130f, 98f), (190f, 98f), (176f, 112f), (144f, 112f));
            p.Rect(156, 112, 8, 8, C("4a4458"));
            p.Rect(0, 0, W, 30, C("0c0c1c"));
            for (int i = 0; i < 9; i++) p.Person(40f + i * 30f + (i > 3 ? 40f : 0f), 26f + i % 2 * 2f, 18f + i % 3 * 3f, C("06060e"));
            var r = new Painter.Rng(193);
            for (int i = 0; i < 30; i++) p.Disc(80f + r.F() * 160f, 60f + r.F() * 100f, 0.7f, C("ffe8a0"), 0.7f);
        }

        /// <summary>Takemura : une forêt de bambous dans la brume, et les toits de l'école.</summary>
        static void Bamboos(Painter p)
        {
            p.Sky3(C("b8d0c0"), C("d8e8d8"), C("eef4ec"), 90f);
            var r = new Painter.Rng(201);
            for (int i = 0; i < 26; i++) p.Bamboo(r.F() * W, 50f, 130f, C("a8c8a0"), r.F());
            p.Mist(40f, 120f, C("f0f6f0"), 0.6f, 203, 0.02f);
            p.House(150f, 46f, 70f, 26f, C("e8e0d0"), C("3a4a3a"));
            p.House(222f, 44f, 40f, 18f, C("e8e0d0"), C("3a4a3a"));
            p.Pagoda(76f, 46f, 3, 34f, C("5a6a5a"));
            p.Rect(0, 0, W, 46, C("6a8a5a"));
            p.Grass(46f, C("5a7a4a"), 205);
            for (int i = 0; i < 14; i++) p.Bamboo(r.F() * W, 0f, 180f, i % 2 == 0 ? C("3a6a3a") : C("4a7a3a"), r.F());
            p.Rect(146, 54, 8, 14, C("f4ecd8")); p.Rect(149, 56, 2, 9, C("1a1a1a")); // une banderole écrite
        }

        /// <summary>Le passé : le vieux maître peint un seul grand mot, et le mot brille.</summary>
        static void Calligrapher(Painter p)
        {
            p.Sky3(C("e8dcc0"), C("f0e6d0"), C("f8f0e0"), 90f);
            p.Rect(0, 0, W, 50, C("8a6a4a"));
            for (int x = 0; x < W; x += 24) p.Rect(x, 0, 1, 50, C("6a4a30"));
            p.Rect(70, 50, 180, 110, C("f8f4ea"));
            p.Rect(70, 50, 180, 3, C("c8b898")); p.Rect(70, 157, 180, 3, C("c8b898"));
            // Le grand mot : trois traits d'encre
            p.Brush(110f, 140f, 210f, 132f, 7f, C("141014"));
            p.Brush(160f, 150f, 150f, 70f, 8f, C("141014"));
            p.Brush(118f, 110f, 196f, 78f, 6f, C("141014"));
            p.Glow(160f, 110f, 70f, C("fff0b0"), 0.25f);
            p.Person(276f, 30f, 60f, C("3a2a2a"));
            p.Brush(262f, 66f, 236f, 96f, 2f, C("6a4a2a"));
            p.Rect(20, 30, 30, 10, C("2a2020")); p.Oval(35f, 40f, 12f, 3f, C("141014")); // l'encrier
        }

        /// <summary>Les mots s'envolent des rouleaux comme des oiseaux d'encre, sous la lune.</summary>
        static void FleeingInk(Painter p)
        {
            p.Sky3(C("101828"), C("2a3a4a"), C("4a5a5a"), 60f);
            p.Disc(250f, 140f, 18f, C("e8ecdc"));
            var r = new Painter.Rng(211);
            for (int i = 0; i < 10; i++) p.Bamboo(r.F() * W, 0f, 170f, C("1a2a20"), r.F());
            for (int k = 0; k < 4; k++)
            {
                int x = 40 + k * 70;
                p.Rect(x, 20, 26, 60, C("e8e0cc"));
                for (int j = 0; j < 5; j++) p.Rect(x + 6 + (j % 2) * 8, 30 + j * 9, 6 + j % 3 * 3, 2, C("141014"), 0.4f);
            }
            for (int i = 0; i < 40; i++)
            {
                float x = 40f + r.F() * 260f, y = 70f + r.F() * 100f, s = 1.5f + r.F() * 2.5f;
                p.Poly(C("0a0a10"), (x - 3f * s, y + s), (x, y), (x + 3f * s, y + s), (x, y + 0.6f * s));
            }
            p.Person(160f, 4f, 30f, C("06060e"));
        }

        /// <summary>Sakurazaka, la veille de la fête : guirlandes de lanternes, cerisiers, et la scène vide.</summary>
        static void FestivalTown(Painter p)
        {
            p.Sky3(C("2a1a4a"), C("a05a8a"), C("ffb8a0"), 50f);
            p.Glow(160f, 60f, 90f, C("ffd0a0"), 0.35f);
            p.Hills(60f, 14f, 0.02f, 221, C("6a4a6a"));
            p.House(70f, 44f, 44f, 18f, C("5a3a4a"), C("3a2030"));
            p.House(250f, 44f, 48f, 20f, C("5a3a4a"), C("3a2030"));
            p.Rect(120, 40, 80, 28, C("4a2a3a")); p.Poly(C("2a1424"), (110f, 68f), (210f, 68f), (196f, 84f), (124f, 84f)); // le théâtre
            p.Rect(130, 44, 60, 20, C("8a2a3a"));
            p.Tree(24f, 34f, 1.6f, C("3a2030"), C("ffb0d0"));
            p.Tree(300f, 34f, 1.8f, C("3a2030"), C("ffa8c8"));
            for (int g = 0; g < 2; g++)
                for (int i = 0; i <= 16; i++)
                {
                    float t = i / 16f, x = t * W, y = 120f - g * 18f - Mathf.Sin(t * Mathf.PI) * 18f;
                    p.Lantern(x, y, 1.3f, i % 3 == 0 ? C("ff6a5a") : C("ffc060"));
                }
            p.Rect(0, 0, W, 34, C("3a2434"));
            for (int i = 0; i < 7; i++) p.Person(50f + i * 36f, 30f, 16f + i % 3 * 2f, C("1a0c18"));
        }

        /// <summary>Le passé : une danseuse et ses deux éventails, sous une pluie de pétales.</summary>
        static void Dancer(Painter p)
        {
            p.Sky3(C("f0c8d8"), C("f8e0e8"), C("fff4f4"), 90f);
            p.Tree(40f, 30f, 2.2f, C("5a3a3a"), C("ffb8d0"));
            p.Tree(284f, 34f, 2f, C("5a3a3a"), C("ffc0d8"));
            p.Rect(0, 0, W, 34, C("c8a0a8"));
            p.Rect(80, 30, 160, 6, C("8a5a4a"));
            p.Person(160f, 36f, 64f, C("8a2a4a"));
            p.Poly(C("8a2a4a"), (140f, 36f), (180f, 36f), (172f, 64f), (148f, 64f)); // la robe qui tourne
            p.Fan(124f, 88f, 30f, 2.2f, C("ff8aa8"), C("fff0f4"));
            p.Fan(198f, 94f, 30f, 0.6f, C("ff8aa8"), C("fff0f4"));
            var r = new Painter.Rng(231);
            for (int i = 0; i < 80; i++) p.Oval(r.F() * W, r.F() * H, 1.6f, 1f, C("ffc8d8"), 0.8f);
        }

        /// <summary>Le théâtre des pétales : le rideau s'ouvre, la salle est pleine.</summary>
        static void Stage(Painter p)
        {
            p.Rect(0, 0, W, H, C("1a0c14"));
            p.Rect(40, 60, 240, 100, C("3a1a24"));
            p.Glow(160f, 100f, 90f, C("ffd8a0"), 0.45f);
            p.Rect(40, 56, 240, 6, C("6a3a2a"));
            for (int x = 40; x < 280; x += 2) { int h = x < 90 || x > 230 ? 104 : 14; p.Rect(x, 160 - h, 2, h, (x / 6) % 2 == 0 ? C("a82a3a") : C("8a1a2a")); }
            p.Rect(36, 160, 248, 12, C("a82a3a"));
            p.Person(160f, 62f, 50f, C("2a0c1a"));
            p.Fan(140f, 98f, 14f, 2.4f, C("ff8aa8"), C("fff0f4"));
            p.Fan(182f, 100f, 14f, 0.6f, C("ff8aa8"), C("fff0f4"));
            for (int i = 0; i < 5; i++) p.Lantern(60f + i * 50f, 150f, 1.3f, C("ffc060"));
            for (int i = 0; i < 16; i++) p.Disc(10f + i * 20f, 14f + (i % 2) * 4f, 9f, C("0a0408"));
            var r = new Painter.Rng(241);
            for (int i = 0; i < 30; i++) p.Oval(60f + r.F() * 200f, 60f + r.F() * 100f, 1.4f, 0.9f, C("ffc8d8"), 0.8f);
        }

        /// <summary>Kagerō, seule sous la pluie, serre un vieux ruban à libellule.</summary>
        static void KageroCries(Painter p)
        {
            p.Sky3(C("0c0c18"), C("1c1c30"), C("2c2a40"), 60f);
            p.Rect(0, 0, W, 50, C("14121e"));
            p.Glow(160f, 80f, 70f, C("6a5a9a"), 0.3f);
            p.Person(160f, 40f, 70f, C("0a0612"));
            p.Parasol(160f, 104f, 60f, C("2a1838"), C("4a3068"), false);
            p.Rect(150, 72, 20, 4, C("8ac8e8"));                             // le ruban
            p.Dragonfly(160f, 74f, C("bfe8ff"));
            p.Disc(154f, 90f, 1.2f, C("c8d8ff")); p.Disc(153f, 86f, 1f, C("c8d8ff"), 0.7f); // une larme
            var r = new Painter.Rng(251);
            for (int i = 0; i < 300; i++) { int x = (int)(r.F() * W), y = (int)(r.F() * H); p.Rect(x, y, 1, 4, C("8a9ab8"), 0.35f); }
            for (int i = 0; i < 8; i++) p.DarkLantern(30f + i * 38f, 130f + (i % 3) * 12f, 1f);
        }

        /// <summary>Le fond de la fin d'un combat : des traits de vitesse qui partent du centre (teinté à l'écran).</summary>
        static void Duel(Painter p)
        {
            p.Sky3(C("000000"), C("202020"), C("404040"), 90f);
            var r = new Painter.Rng(171);
            for (int i = 0; i < 90; i++)
            {
                float a = r.F() * 6.283f, from = 30f + r.F() * 40f, to = 200f;
                p.Ray(160f, 90f, a, from, to, 0.6f + r.F() * 1.6f, Color.white, 0.25f + r.F() * 0.5f);
            }
        }

        /// <summary>Calque : des traits blancs tout autour, au ralenti.</summary>
        static void SpeedLines(Painter p)
        {
            p.Clear();
            var r = new Painter.Rng(181);
            for (int i = 0; i < 70; i++)
            {
                float a = r.F() * 6.283f;
                p.Ray(160f, 90f, a, 110f + r.F() * 30f, 260f, 0.5f + r.F() * 1.4f, Color.white, 0.5f + r.F() * 0.4f);
            }
        }

        /// <summary>Calque : les bords de l'écran assombris.</summary>
        static void Edges(Painter p)
        {
            p.Clear();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - 160f) / 160f, dy = (y - 90f) / 90f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((d - 0.65f) * 1.6f);
                    if (a > 0f) p.Put(x, y, Color.black, a * a);
                }
        }
    }

    /// <summary>Un petit pinceau pour les cinématiques (y vers le haut, comme PixelCanvas).</summary>
    class Painter
    {
        const int W = CinemaArt.W, H = CinemaArt.H;
        public readonly Color32[] px = new Color32[W * H];
        static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static float Dither(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

        public Painter() { for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 255); }

        public void Clear() { for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0); }

        public static Color Hex(string hex)
        {
            int v = Convert.ToInt32(hex, 16);
            return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f, 1f);
        }

        public bool Inside(float x, float y) => x >= 0f && y >= 0f && x < W && y < H;

        /// <summary>Pose une couleur par-dessus, avec sa transparence.</summary>
        public void Put(int x, int y, Color c, float a = 1f)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
            a = Mathf.Clamp01(a);
            int i = y * W + x;
            Color32 d = px[i];
            float da = d.a / 255f, oa = a + da * (1f - a);
            if (oa <= 0f) return;
            float k = da * (1f - a);
            px[i] = new Color32(
                (byte)Mathf.Clamp((c.r * a * 255f + d.r * k) / oa, 0f, 255f),
                (byte)Mathf.Clamp((c.g * a * 255f + d.g * k) / oa, 0f, 255f),
                (byte)Mathf.Clamp((c.b * a * 255f + d.b * k) / oa, 0f, 255f),
                (byte)Mathf.Clamp(oa * 255f, 0f, 255f));
        }

        // ------------------------------------------------------------------ Hasard et bruit (toujours les mêmes)

        public class Rng
        {
            uint s;
            public Rng(int seed) { s = (uint)seed * 2654435761u + 1013904223u; }
            public float F() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xffffff) / 16777216f; }
        }

        static float Hash(int x, int seed)
        {
            uint h = (uint)(x * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        static float Hash(int x, int y, int seed) => Hash(x * 7919 + y * 104729, seed);

        /// <summary>Un bruit doux à une dimension, entre 0 et 1.</summary>
        public static float Noise(float x, int seed)
        {
            int i = Mathf.FloorToInt(x);
            float f = x - i, t = f * f * (3f - 2f * f);
            return Hash(i, seed) * (1f - t) + Hash(i + 1, seed) * t;
        }

        /// <summary>Un bruit doux à deux dimensions, entre 0 et 1.</summary>
        public static float Noise(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float fx = x - i, fy = y - j, tx = fx * fx * (3f - 2f * fx), ty = fy * fy * (3f - 2f * fy);
            float a = Hash(i, j, seed) * (1f - tx) + Hash(i + 1, j, seed) * tx;
            float b = Hash(i, j + 1, seed) * (1f - tx) + Hash(i + 1, j + 1, seed) * tx;
            return a * (1f - ty) + b * ty;
        }

        static float Fbm(float x, float y, int seed) => Noise(x, y, seed) * 0.55f + Noise(x * 2.1f, y * 2.1f, seed + 1) * 0.3f + Noise(x * 4.3f, y * 4.3f, seed + 2) * 0.15f;

        // ------------------------------------------------------------------ Fonds

        public void Sky(Color top, Color bottom) => Sky3(top, Color.Lerp(top, bottom, 0.5f), bottom, H / 2f);

        /// <summary>Un ciel en dégradé, par bandes tramées (comme un vrai jeu en pixels). horizon = hauteur de la couleur du bas.</summary>
        public void Sky3(Color top, Color mid, Color bottom, float horizon)
        {
            const float steps = 10f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float t = Mathf.Clamp01((y - horizon) / (H - horizon));
                    float q = Mathf.Floor(t * steps + Dither(x, y)) / steps;
                    Color c = q < 0.5f ? Color.Lerp(bottom, mid, q * 2f) : Color.Lerp(mid, top, (q - 0.5f) * 2f);
                    if (y < horizon) c = bottom;
                    Put(x, y, c);
                }
        }

        public void Stars(int n, int seed, float minY)
        {
            var r = new Rng(seed);
            for (int i = 0; i < n; i++)
            {
                int x = (int)(r.F() * W), y = (int)(minY + r.F() * (H - minY));
                float b = r.F();
                Put(x, y, Color.white, 0.4f + b * 0.6f);
                if (b > 0.93f) { Put(x + 1, y, Color.white, 0.4f); Put(x - 1, y, Color.white, 0.4f); Put(x, y + 1, Color.white, 0.4f); Put(x, y - 1, Color.white, 0.4f); }
            }
        }

        public void Cloud(float cx, float cy, float w)
        {
            for (int k = 0; k < 5; k++) Disc(cx - w * 0.5f + k * w * 0.25f, cy + (k % 2) * w * 0.12f, w * (0.22f + (k == 2 ? 0.1f : 0f)), Color.white, 0.9f);
        }

        /// <summary>Des collines : tout ce qui est sous une ligne qui ondule.</summary>
        public void Hills(float baseY, float amp, float scale, int seed, Color c)
        {
            for (int x = 0; x < W; x++)
            {
                float h = baseY + amp * (Noise(x * scale, seed) - 0.5f) * 2f + amp * 0.3f * (Noise(x * scale * 5f, seed + 9) - 0.5f);
                for (int y = 0; y < h && y < H; y++) Put(x, y, c);
            }
        }

        /// <summary>Des montagnes pointues, avec de la neige en haut.</summary>
        public void Peaks(float baseY, float amp, float scale, int seed, Color c, Color snow)
        {
            for (int x = 0; x < W; x++)
            {
                float n = Noise(x * scale, seed), ridge = 1f - Mathf.Abs(2f * n - 1f);
                float h = baseY + amp * ridge * ridge + 3f * (Noise(x * 0.3f, seed + 5) - 0.5f);
                float snowLine = baseY + amp * 0.62f + 4f * Noise(x * 0.2f, seed + 7);
                for (int y = 0; y < h && y < H; y++) Put(x, y, y > snowLine ? snow : c);
            }
        }

        /// <summary>Une rivière qui brille, vers l'horizon.</summary>
        public void River(float topY, Color c, float a = 0.8f)
        {
            for (int y = 0; y < topY; y++)
            {
                float w = 1f + (topY - y) * 0.3f, cx = 160f + Mathf.Sin(y * 0.15f) * (topY - y) * 0.25f;
                for (int x = (int)(cx - w); x <= cx + w; x++) if ((x + y * 3) % 7 != 0) Put(x, y, c, a * (0.5f + 0.5f * Dither(x, y)));
            }
        }

        /// <summary>Une bande de brouillard qui ondule. fade(x) : 0 = plein, 1 = rien.</summary>
        public void Mist(float y0, float y1, Color c, float a, int seed, float scale, Func<float, float> fade = null)
        {
            for (int y = (int)Mathf.Max(0f, y0); y < y1 && y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float band = Mathf.Sin(Mathf.Clamp01((y - y0) / (y1 - y0)) * Mathf.PI);
                    float n = Fbm(x * scale * 3f, y * scale * 6f, seed);
                    float k = a * Mathf.Clamp01(band * 1.4f) * Mathf.Clamp01(n * 1.6f - 0.1f);
                    if (fade != null) k *= 1f - fade(x);
                    k = Mathf.Floor(k * 6f + Dither(x, y)) / 6f;
                    Put(x, y, c, k);
                }
        }

        public void Grass(float topY, Color c, int seed)
        {
            var r = new Rng(seed);
            for (int i = 0; i < 260; i++)
            {
                int x = (int)(r.F() * W), h = 1 + (int)(r.F() * 3f), y = (int)(topY - r.F() * topY);
                for (int k = 0; k < h; k++) Put(x, y + k, c);
            }
        }

        // ------------------------------------------------------------------ Formes

        public void Rect(int x, int y, int w, int h, Color c, float a = 1f)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Put(i, j, c, a);
        }

        public void Disc(float cx, float cy, float r, Color c, float a = 1f)
        {
            for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r * r) Put(x, y, c, a);
                }
        }

        public void Oval(float cx, float cy, float rx, float ry, Color c, float a = 1f)
        {
            for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
                for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Put(x, y, c, a);
                }
        }

        /// <summary>Un halo de lumière doux.</summary>
        public void Glow(float cx, float cy, float r, Color c, float a)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    float dx = x - cx, dy = y - cy, d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    if (d >= 1f) continue;
                    float k = a * (1f - d) * (1f - d);
                    k = Mathf.Floor(k * 8f + Dither(x, y)) / 8f;
                    Put(x, y, c, k);
                }
        }

        /// <summary>Un polygone plein (points en tournant).</summary>
        public void Poly(Color c, params (float x, float y)[] pts)
        {
            float minX = W, maxX = 0f, minY = H, maxY = 0f;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            for (int y = (int)minY; y <= maxY; y++)
                for (int x = (int)minX; x <= maxX; x++)
                {
                    float px0 = x + 0.5f, py0 = y + 0.5f;
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if ((pts[i].y > py0) != (pts[j].y > py0) && px0 < (pts[j].x - pts[i].x) * (py0 - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                    if (inside) Put(x, y, c);
                }
        }

        /// <summary>Un trait qui part d'un centre (pour les traits de vitesse).</summary>
        public void Ray(float cx, float cy, float angle, float from, float to, float width, Color c, float a)
        {
            float dx = Mathf.Cos(angle), dy = Mathf.Sin(angle);
            for (float d = from; d < to; d += 0.5f)
            {
                float w = width * (d - from) / (to - from) + 0.3f;
                for (float k = -w; k <= w; k += 0.5f) Put((int)(cx + dx * d - dy * k), (int)(cy + dy * d + dx * k), c, a);
            }
        }

        // ------------------------------------------------------------------ Décors et silhouettes

        /// <summary>Une maison japonaise : mur, et grand toit aux bouts relevés.</summary>
        public void House(float x, float y, float w, float h, Color wall, Color roof)
        {
            Rect((int)(x - w * 0.4f), (int)y, (int)(w * 0.8f), (int)(h * 0.7f), wall);
            float top = y + h * 0.7f;
            Poly(roof, (x - w * 0.56f, top), (x + w * 0.56f, top), (x + w * 0.36f, top + h * 0.6f), (x - w * 0.36f, top + h * 0.6f));
            Rect((int)(x - w * 0.6f), (int)top, 3, 2, roof);
            Rect((int)(x + w * 0.6f) - 3, (int)top, 3, 2, roof);
        }

        public void Pagoda(float x, float y, int floors, float w, Color c)
        {
            float yy = y;
            for (int f = 0; f < floors; f++)
            {
                float ww = w * (1f - f * 0.18f);
                Rect((int)(x - ww * 0.3f), (int)yy, (int)(ww * 0.6f), 8, c);
                Poly(c, (x - ww * 0.6f, yy + 8f), (x + ww * 0.6f, yy + 8f), (x + ww * 0.3f, yy + 13f), (x - ww * 0.3f, yy + 13f));
                yy += 13f;
            }
            Rect((int)x, (int)yy, 1, 8, c);
        }

        public void Torii(float x, float y, float s, Color c)
        {
            Rect((int)(x - 12f * s), (int)y, (int)(2f * s) + 1, (int)(22f * s), c);
            Rect((int)(x + 10f * s), (int)y, (int)(2f * s) + 1, (int)(22f * s), c);
            Rect((int)(x - 16f * s), (int)(y + 22f * s), (int)(32f * s), (int)(3f * s) + 1, c);
            Rect((int)(x - 13f * s), (int)(y + 16f * s), (int)(26f * s), (int)(2f * s) + 1, c);
        }

        public void Tree(float x, float y, float s, Color trunk, Color leaves)
        {
            Rect((int)(x - 1.5f * s), (int)y, (int)(3f * s) + 1, (int)(14f * s), trunk);
            Disc(x, y + 20f * s, 11f * s, leaves);
            Disc(x - 9f * s, y + 15f * s, 8f * s, leaves);
            Disc(x + 9f * s, y + 16f * s, 8f * s, leaves);
            Disc(x - 3f * s, y + 24f * s, 6f * s, Color.Lerp(leaves, Color.white, 0.25f));
        }

        public void Windmill(float x, float y, float h, Color c, float angle)
        {
            Poly(c, (x - h * 0.16f, y), (x + h * 0.16f, y), (x + h * 0.08f, y + h), (x - h * 0.08f, y + h));
            for (int k = 0; k < 4; k++)
            {
                float a = angle + k * Mathf.PI * 0.5f, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                for (float d = 0f; d < h * 0.6f; d += 0.5f)
                {
                    float w = d > h * 0.15f ? h * 0.07f : 0.6f;
                    for (float q = -w; q <= w; q += 0.5f) Put((int)(x + dx * d - dy * q), (int)(y + h + dy * d + dx * q), c);
                }
            }
        }

        /// <summary>Une silhouette debout (h = taille en pixels), les pieds en (x, y).</summary>
        public void Person(float x, float y, float h, Color c)
        {
            Poly(c, (x - h * 0.17f, y), (x + h * 0.17f, y), (x + h * 0.12f, y + h * 0.7f), (x - h * 0.12f, y + h * 0.7f));
            Disc(x, y + h * 0.82f, h * 0.14f, c);
            Rect((int)(x - h * 0.2f), (int)(y + h * 0.5f), (int)(h * 0.4f), (int)(h * 0.12f) + 1, c);
        }

        /// <summary>Un renard assis, de profil, tourné vers la droite (flamme = avec du feu au bout de la queue).</summary>
        public void Fox(float x, float y, float s, Color c, bool flame)
        {
            Disc(x, y + 5f * s, 5f * s, c);                                    // le corps
            Disc(x + 4f * s, y + 11f * s, 3.4f * s, c);                        // la tête
            Poly(c, (x + 6f * s, y + 11f * s), (x + 11f * s, y + 9.5f * s), (x + 6f * s, y + 8.5f * s)); // le museau
            Poly(c, (x + 2f * s, y + 13f * s), (x + 3f * s, y + 18f * s), (x + 5f * s, y + 13.5f * s)); // les oreilles
            Poly(c, (x + 5f * s, y + 13.5f * s), (x + 7f * s, y + 17.5f * s), (x + 7.5f * s, y + 12f * s));
            for (int k = 0; k < 6; k++) Disc(x - 5f * s - k * 1.6f * s, y + 3f * s + k * k * 0.5f * s, (3.2f - k * 0.2f) * s, c); // la queue
            if (!flame) return;
            float tx = x - 14f * s, ty = y + 15.5f * s;
            Glow(tx, ty, 9f * s, Hex("ffb040"), 0.7f);
            Disc(tx, ty, 2.6f * s, Hex("ff8a30"));
            Disc(tx, ty + 1f * s, 1.4f * s, Hex("ffe8a0"));
        }

        /// <summary>Une lanterne de papier qui luit.</summary>
        public void Lantern(float x, float y, float s, Color c)
        {
            Glow(x, y, 6f * s + 1f, c, 0.45f);
            if (s < 0.6f) { Put((int)x, (int)y, Color.Lerp(c, Color.white, 0.4f)); return; }
            Rect((int)(x - 1.5f * s), (int)(y - 2f * s), (int)(3f * s) + 1, (int)(4f * s) + 1, c);
            Rect((int)(x - 1f * s), (int)(y - 1f * s), (int)(2f * s) + 1, (int)(2f * s) + 1, Color.Lerp(c, Color.white, 0.5f));
            Rect((int)(x - 1f * s), (int)(y + 2f * s), (int)(2f * s) + 1, 1, Hex("2a1a1a"));
        }

        /// <summary>Une lanterne noire de Kagerō : sombre, avec une petite lueur pâle dedans (un nom volé).</summary>
        public void DarkLantern(float x, float y, float s)
        {
            Glow(x, y, 5f * s, Hex("8a7ab8"), 0.25f);
            Rect((int)(x - 2f * s), (int)(y - 3f * s), (int)(4f * s) + 1, (int)(6f * s) + 1, Hex("140c1c"));
            Disc(x, y, 1f * s, Hex("c8c0f0"), 0.8f);
            Rect((int)x, (int)(y + 3f * s), 1, (int)(3f * s) + 1, Hex("140c1c"));
        }

        public void Parasol(float x, float y, float w, Color c, Color light, bool stem = true)
        {
            for (int k = 0; k <= (int)w; k++)
            {
                float t = k / w, hx = x - w * 0.5f + k, hy = y + Mathf.Sin(t * Mathf.PI) * w * 0.28f;
                for (int j = (int)y; j <= hy; j++) Put((int)hx, j, (k / 4) % 2 == 0 ? c : light);
            }
            if (stem) Rect((int)x, (int)(y - w * 0.5f), 1, (int)(w * 0.5f), c);
        }

        public void Dragonfly(float x, float y, Color c)
        {
            Rect((int)x, (int)y - 3, 1, 6, c);
            Put((int)x - 1, (int)y + 1, c, 0.6f); Put((int)x - 2, (int)y + 1, c, 0.6f); Put((int)x + 1, (int)y + 1, c, 0.6f); Put((int)x + 2, (int)y + 1, c, 0.6f);
            Put((int)x - 1, (int)y, c, 0.5f); Put((int)x + 1, (int)y, c, 0.5f);
            Glow(x, y, 4f, c, 0.3f);
        }

        /// <summary>Une aile de libellule, d'un côté (-1 gauche, 1 droite), pour le masque.</summary>
        public void Wing(float x, float y, int side, Color c, Color line)
        {
            for (int j = -10; j <= 10; j++)
                for (int i = 0; i <= 50; i++)
                {
                    float t = i / 50f, half = 10f * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.3f);
                    if (Mathf.Abs(j - t * 4f) > half) continue;
                    bool vein = i % 9 == 0 || Mathf.Abs(j - t * 4f) > half - 1f;
                    Put((int)(x + side * (4 + i)), (int)(y + j), vein ? line : c, vein ? 1f : 0.85f);
                }
        }

        /// <summary>Un cerf-volant en losange, avec sa queue (penché de « tilt » ; posé dans l'herbe si « up » est faux).</summary>
        public void Kite(float x, float y, float s, Color c, Color light, float tilt, bool up)
        {
            float ca = Mathf.Cos(tilt), sa = Mathf.Sin(tilt);
            (float, float) P(float dx, float dy) => (x + (dx * ca - dy * sa) * s, y + (dx * sa + dy * ca) * s);
            Poly(c, P(0f, 10f), P(7f, 0f), P(0f, -8f), P(-7f, 0f));
            Poly(light, P(0f, 10f), P(7f, 0f), P(0f, 0f));
            Poly(light, P(0f, -8f), P(-7f, 0f), P(0f, 0f));
            for (int k = 0; k < 14; k++)
            {
                var (qx, qy) = P(Mathf.Sin(k * 0.8f) * 2f, -8f - k * 1.6f);
                if (!up) qy = y - 2f; // la queue traîne par terre
                if (!up) qx = x - 8f * s - k * 1.6f * s;
                Put((int)qx, (int)qy, c);
                if (k % 4 == 2) Disc(qx, qy, 1.2f * s, light);
            }
        }

        /// <summary>Une tige de bambou, avec ses nœuds et quelques feuilles (v : un peu de hasard).</summary>
        public void Bamboo(float x, float y, float h, Color c, float v)
        {
            float lean = (v - 0.5f) * 0.12f;
            for (float t = 0f; t < h; t += 1f)
            {
                int px0 = (int)(x + t * lean);
                bool knot = Mathf.Repeat(t + v * 20f, 22f) < 1.2f;
                Rect(px0 - 2, (int)(y + t), knot ? 5 : 4, 1, knot ? Color.Lerp(c, Color.black, 0.25f) : c);
                if (Mathf.Repeat(t + v * 31f, 37f) < 1f)
                    for (int k = 0; k < 9; k++) { Put(px0 + 2 + k, (int)(y + t - k * 0.4f), c, 0.8f); Put(px0 - 3 - k, (int)(y + t - k * 0.3f + 2f), c, 0.8f); }
            }
        }

        /// <summary>Un éventail ouvert (r : rayon ; angle : où il pointe).</summary>
        public void Fan(float x, float y, float r, float angle, Color c, Color light)
        {
            for (int k = 0; k <= 96; k++)
            {
                float a = angle - 1.1f + k * 2.2f / 96f, dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                for (float d = r * 0.25f; d < r; d += 0.5f) Put((int)(x + dx * d), (int)(y + dy * d), (k / 8) % 2 == 0 ? c : light);
                if (k % 16 == 0) for (float d = 0f; d < r * 0.25f; d += 0.5f) Put((int)(x + dx * d), (int)(y + dy * d), Hex("4a2a1a"));
            }
        }

        /// <summary>Un trait de pinceau épais, d'un point à un autre, qui s'affine au bout.</summary>
        public void Brush(float x0, float y0, float x1, float y1, float w, Color c)
        {
            for (float t = 0f; t <= 1f; t += 0.005f)
                Disc(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), w * Mathf.Clamp01(0.55f + t * 3f) * (1f - t * 0.75f), c);
        }

        /// <summary>Un cou de serpent géant qui se dresse, avec sa tête et ses yeux rouges.</summary>
        public void Snake(float x, float y, float h, float phase, float r, Color c, Color eye)
        {
            float hx = x, hy = y;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                hx = x + Mathf.Sin(t * 5f + phase) * 18f * (1f - t * 0.5f);
                hy = y + t * h;
                Disc(hx, hy, r * (1f - t * 0.35f), c);
            }
            Disc(hx + 6f, hy + 2f, r * 0.9f, c);
            Poly(c, (hx + 4f, hy + 6f), (hx + 22f, hy - 2f), (hx + 4f, hy - 4f));
            Glow(hx + 9f, hy + 4f, 7f, eye, 0.6f);
            Disc(hx + 9f, hy + 4f, 1.8f, eye);
        }

        // ------------------------------------------------------------------ Tons

        /// <summary>Le passé : sépia, avec un peu de grain.</summary>
        public void Sepia()
        {
            var r = new Rng(7);
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float l = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f + (r.F() - 0.5f) * 0.06f;
                var s = Color.Lerp(Hex("2a1a10"), Hex("f4dcb0"), Mathf.Clamp01(l * 1.1f));
                px[i] = new Color32((byte)(s.r * 255f), (byte)(s.g * 255f), (byte)(s.b * 255f), c.a);
            }
        }

        /// <summary>Le futur : bleuté, avec des lignes d'écran.</summary>
        public void Future()
        {
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                int y = i / W;
                float k = y % 3 == 0 ? 0.82f : 1f;
                px[i] = new Color32((byte)(c.r * 0.82f * k), (byte)Mathf.Min(255f, c.g * 0.98f * k + 8f), (byte)Mathf.Min(255f, c.b * k + 22f), c.a);
            }
        }

        public void Vignette(float strength)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - 160f) / 160f, dy = (y - 90f) / 90f, d = dx * dx + dy * dy;
                    float k = Mathf.Clamp01((d - 0.5f) * strength);
                    if (k > 0f) Put(x, y, Color.black, Mathf.Floor(k * 5f + Dither(x, y)) / 5f);
                }
        }
    }
}
