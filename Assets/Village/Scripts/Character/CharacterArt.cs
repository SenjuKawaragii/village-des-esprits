using System.Collections.Generic;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// Dessine un perso en pixel art 16x16 à partir de son apparence (coiffure, couvre-chef, tenue, accessoire, couleurs).
    /// Style « chibi », comme le pack Ninja Adventure : une grosse tête, un petit corps.
    /// - Trois vues dessinées à la main : de face, de dos, de profil (la gauche est le reflet de la droite).
    ///   Les diagonales sont des vues de trois quarts : la tête tourne d'un pixel, une main passe derrière.
    /// - Marche en 4 images : les pieds se lèvent l'un après l'autre, les bras se balancent, et le corps descend d'un pixel
    ///   à chaque pas (comme les planches du pack). À l'arrêt, une 5e image fait respirer le perso.
    /// - Ensuite, une passe d'ombres (lumière en haut à gauche), et un contour teinté par la couleur qu'il entoure.
    /// Planche produite : 8 colonnes (directions) x 5 lignes (4 images de marche, puis la respiration).
    /// Les mêmes dessins servent au joueur, aux villageois et aux coéquipiers.
    /// Toujours ajouter les nouvelles formes à la fin des listes (la sauvegarde garde leur numéro).
    /// </summary>
    public static class CharacterArt
    {
        public const int Size = 16;
        public const int Frames = 4;

        public enum Dir { Down = 0, Up = 1, Left = 2, Right = 3, DownLeft = 4, DownRight = 5, UpLeft = 6, UpRight = 7 }
        public const int DirCount = 8;

        public static readonly string[] HairStyles = { "Court", "Long", "Hérissé", "Queue-de-cheval", "Chignon", "Rasé", "Couettes", "Carré" };
        public static readonly string[] Headwears = { "Aucun", "Chapeau de paille", "Bandeau", "Masque de renard" };
        public static readonly string[] Outfits = { "Kimono", "Hakama", "Happi" };
        public static readonly string[] Accessories = { "Aucun", "Sabre", "Écharpe" };

        // ------------------------------------------------------------------ Les calques
        // Lettres : k contour, s peau, e yeux (E leur reflet), b joues, h cheveux, T haut, c col, w blanc, B ceinture, L bas, f pieds,
        // y/Y paille, W masque, r rouge, m bois, g métal, n fourreau, a couleur d'accent.
        // '.' = ne rien changer (les calques se superposent), ' ' = effacer.
        // Lignes 0 à 9 : la tête (avec les cheveux au-dessus) ; 10 à 15 : le corps, les pieds tout en bas.

        static readonly string[] HeadFront =
        {
            "................",
            "................",
            "....kkkkkkkk....",
            "...kssssssssk...",
            "..kssssssssssk..",
            "..kssssssssssk..",
            "..kssEessEessk..",
            "..ksseesseessk..",
            "..ksbssssssbsk..",
            "....kssssssk....",
        };

        static readonly string[] HeadSide =
        {
            "................",
            "................",
            ".....kkkkkk.....",
            "....kssssssk....",
            "...kssssssssk...",
            "...kssssssssk...",
            "...ksssssssEsk..",
            "...ksssssssesk..",
            "...kssssssbssk..",
            "....kkssssskk...",
        };

        // Le corps de face : 4 images (pieds et mains qui bougent)
        static readonly string[][] BodyFront =
        {
            new[] { "...kTTcTTcTTk...", "..kTTTTccTTTTk..", "..ksBBBBBBBBsk..", "...kLLLLLLLLk...", "...kLLLkkLLLk...", "....kffkkffk...." },
            new[] { "...kTTcTTcTTk...", "..kTTTTccTTTTk..", "..kTBBBBBBBBsk..", "..ksLLLLLLLLk...", "...kLLLkkffk....", "....kffk........" },
            new[] { "...kTTcTTcTTk...", "..kTTTTccTTTTk..", "..ksBBBBBBBBsk..", "...kLLLLLLLLk...", "...kLLLkkLLLk...", "....kffkkffk...." },
            new[] { "...kTTcTTcTTk...", "..kTTTTccTTTTk..", "..ksBBBBBBBBTk..", "...kLLLLLLLLsk..", "....kffkkLLLk...", "........kffk...." },
        };

        static readonly string[][] BodyBack =
        {
            new[] { "...kTTTTTTTTk...", "..kTTTTTTTTTTk..", "..ksBBBaaBBBsk..", "...kLLLLLLLLk...", "...kLLLkkLLLk...", "....kffkkffk...." },
            new[] { "...kTTTTTTTTk...", "..kTTTTTTTTTTk..", "..ksBBBaaBBBTk..", "...kLLLLLLLLsk..", "....kffkkLLLk...", "........kffk...." },
            new[] { "...kTTTTTTTTk...", "..kTTTTTTTTTTk..", "..ksBBBaaBBBsk..", "...kLLLLLLLLk...", "...kLLLkkLLLk...", "....kffkkffk...." },
            new[] { "...kTTTTTTTTk...", "..kTTTTTTTTTTk..", "..kTBBBaaBBBsk..", "..ksLLLLLLLLk...", "...kLLLkkffk....", "....kffk........" },
        };

        // De profil (vers la droite) : les jambes s'écartent, le bras va devant puis derrière
        static readonly string[][] BodySide =
        {
            new[] { ".....kTTTck.....", "....kTTTTTTk....", "....kBBsBBBk....", ".....kLLLLk.....", ".....kLLLLk.....", ".....kffffk....." },
            new[] { ".....kTTTck.....", "....kTTTTTTk....", "....kBBBBsBkk...", "....kLLLLLLk....", "...kLLkkkLLk....", "..kffk...kffk..." },
            new[] { ".....kTTTck.....", "....kTTTTTTk....", "....kBBsBBBk....", ".....kLLLLk.....", ".....kLLLLk.....", ".....kffffk....." },
            new[] { ".....kTTTck.....", "....kTTTTTTk....", "...kksBBBBBk....", "....kLLLLLLk....", "...kLLkkkLLk....", "..kffk...kffk..." },
        };

        // Les cheveux : de face, et de profil (vers la droite). De dos, toute la tête devient cheveux (voir Back).
        static readonly string[][] HairFront =
        {
            new[] // Court
            {
                "................", "....kkkkkkkk....", "...khhhhhhhhk...", "..khhhhhhhhhhk..", "..khhhhhhhhhhk..",
                "..khh.h..h.hhk..", "..kh........hk..",
            },
            new[] // Long
            {
                "................", "....kkkkkkkk....", "...khhhhhhhhk...", "..khhhhhhhhhhk..", "..khhhhhhhhhhk..",
                "..khh.h..h.hhk..", ".khh........hhk.", ".khh........hhk.", ".khh........hhk.", ".kh..........hk.",
                ".kh..........hk.", "..k..........k..",
            },
            new[] // Hérissé
            {
                "...k.k.kk.k.k...", "..khkhkhhkhkhk..", "..khhhhhhhhhhk..", ".khhhhhhhhhhhhk.", "..khhhhhhhhhhk..",
                "..khhh.hh.hhhk..", "..kh........hk..",
            },
            new[] // Queue-de-cheval
            {
                "................", "....kkkkkkkk....", "...khhhhhhhhkk..", "..khhhhhhhhhhhk.", "..khhhhhhhhhhkhk",
                "..khh.h..h.hhkhk", "..kh........hkhk", "............khk.", ".............kk.",
            },
            new[] // Chignon
            {
                ".....kkkkkk.....", "....khhhhhhk....", "...kkhhhhhhkk...", "..khhhhhhhhhhk..", "..khhhhhhhhhhk..",
                "..khh.h..h.hhk..", "..kh........hk..",
            },
            new string[0], // Rasé
            new[] // Couettes
            {
                "................", "....kkkkkkkk....", "...khhhhhhhhk...", "..khhhhhhhhhhk..", "kkkhhhhhhhhhhkkk",
                "khkhh.h..h.hhkhk", "khkh........hkhk", "khk..........khk", "khk..........khk", ".k............k.",
            },
            new[] // Carré
            {
                "................", "....kkkkkkkk....", "...khhhhhhhhk...", "..khhhhhhhhhhk..", "..khhhhhhhhhhk..",
                "..khhh.hh.hhhk..", "..khh......hhk..", "..khh......hhk..", "..khh......hhk..", "...kk......kk...",
            },
        };

        static readonly string[][] HairSide =
        {
            new[] // Court
            {
                "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "...khhhhhhhhk...",
                "...khhhhhh.hk...", "...khhhh....k...", "...khhh.........", "....kk..........",
            },
            new[] // Long
            {
                "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "...khhhhhhhhk...",
                "...khhhhhh.hk...", "..khhhhh....k...", "..khhhh.........", "..khhhh.........", "..khhhk.........",
                "..khhk..........", "...kk...........",
            },
            new[] // Hérissé
            {
                "....k.k.k.k.....", "...khkhkhkhk....", "..khhhhhhhhhk...", "..khhhhhhhhhhk..", "...khhhhhhhhk...",
                "...khhhhhh.hk...", "...khhhh....k...", "...khhh.........", "....kk..........",
            },
            new[] // Queue-de-cheval
            {
                "................", ".....kkkkkk.....", "....khhhhhhk....", "..kkhhhhhhhhk...", ".khhhhhhhhhhk...",
                ".khkkhhhhh.hk...", ".khk.khh....k...", ".khk.kh.........", "..kk.kk.........",
            },
            new[] // Chignon
            {
                "...kkkk.........", "..khhhhkkkk.....", "..khhhhhhhhk....", "...khhhhhhhhk...", "...khhhhhhhhk...",
                "...khhhhhh.hk...", "...khhhh....k...", "...khhh.........", "....kk..........",
            },
            new string[0], // Rasé
            new[] // Couettes
            {
                "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", ".kkkhhhhhhhhk...",
                ".khkhhhhhh.hk...", ".khkhhhh....k...", ".khkhhh.........", ".khkkk..........", "..k.............",
            },
            new[] // Carré
            {
                "................", ".....kkkkkk.....", "....khhhhhhk....", "...khhhhhhhhk...", "...khhhhhhhhk...",
                "...khhhhhhhhk...", "...khhhhh...k...", "...khhhhh.......", "...khhhhk.......", "....kkkk........",
            },
        };

        // Les couvre-chefs (de face, et de profil)
        static readonly string[][] HatFront =
        {
            new string[0], // Aucun
            new[] // Chapeau de paille
            {
                "......kkkk......", "....kkyyyykk....", "...kyyyyyyyyk...", "..kkyyyyyyyykk..", "kkYYYYYYYYYYYYkk", ".kkkkkkkkkkkkkk.",
            },
            new[] // Bandeau
            {
                "................", "................", "................", "................", "..kwwwwwwwwwwk..", ".............kw.", "..............w.",
            },
            new[] // Masque de renard (porté sur le côté)
            {
                "................", "...........k.k..", "..........kWkWk.", "..........kWWWk.", "..........kWrWk.", "...........kWk..",
            },
        };

        static readonly string[][] HatSide =
        {
            new string[0],
            new[]
            {
                ".....kkkk.......", "...kkyyyykk.....", "..kyyyyyyyyk....", ".kkyyyyyyyyykk..", "kYYYYYYYYYYYYYYk", ".kkkkkkkkkkkkkk.",
            },
            new[]
            {
                "................", "................", "................", "................", "...kwwwwwwwwk...", "..kwk...........", "..w.............",
            },
            new[] // de profil, le masque est derrière la tête
            {
                "................", "...k.k..........", "..kWkWk.........", "..kWWWk.........", "..kWrWk.........", "...kWk..........",
            },
        };

        static readonly string[][] GearFront =
        {
            new string[0], // Aucun
            new[] // Sabre à la hanche
            {
                "................", "................", "................", "................", "................",
                "................", "................", "................", "................", "................",
                "................", ".k..............", ".m..............", ".g..............", ".n..............", ".k..............",
            },
            new[] // Écharpe
            {
                "................", "................", "................", "................", "................",
                "................", "................", "................", "................",
                "................", "...kaaaaaaaak...", "..........kak...", "..........kak...", "...........k....",
            },
        };

        static readonly string[][] GearSide =
        {
            new string[0],
            new[] // le sabre dépasse derrière
            {
                "................", "................", "................", "................", "................",
                "................", "................", "................", "................", "................",
                "................", "..k.............", "...m............", "....gk..........", ".....nk.........",
            },
            new[] // l'écharpe flotte derrière
            {
                "................", "................", "................", "................", "................",
                "................", "................", "................", "................",
                "..kkkaaaak......", ".kaaaaaaaak.....", "kaak............", "kk..............",
            },
        };

        // ------------------------------------------------------------------ Modèles prêts à l'emploi

        public struct Preset
        {
            public string name;
            public string pitch;
            public CharacterAppearance look;
        }

        static Preset P(string name, string pitch, int hair, int head, int outfit, int acc, int skin, int hairCol, int outfitCol, int accent)
        {
            return new Preset
            {
                name = name,
                pitch = pitch,
                look = new CharacterAppearance
                {
                    style = CharacterAppearance.StyleCustom,
                    hairStyle = hair, headwear = head, outfitType = outfit, accessory = acc,
                    skin = skin, hair = hairCol, outfit = outfitCol, accent = accent,
                },
            };
        }

        public static readonly Preset[] Presets =
        {
            P("Gardien du sanctuaire", "Proche des esprits, il les apaise", 1, 0, 1, 0, 1, 1, 0, 2),
            P("Rônin bâtisseur", "Guerrier devenu constructeur", 0, 1, 0, 1, 2, 0, 1, 0),
            P("Porteur du masque renard", "Lié à un esprit renard", 0, 3, 0, 2, 1, 2, 9, 1),
            P("Apprenti charpentier", "Vif et bricoleur", 2, 2, 2, 0, 2, 5, 1, 4),
            P("Moine errant", "Calme, voyage léger", 5, 0, 0, 2, 3, 1, 4, 1),
            P("Kunoichi des toits", "Discrète et agile", 3, 2, 0, 2, 1, 1, 6, 2),
            P("Jardinière des esprits", "Fait pousser l'impossible", 4, 1, 1, 0, 0, 2, 2, 3),
            P("Forgeronne", "Bras solides, cœur tendre", 3, 2, 2, 0, 4, 1, 0, 4),
            P("Pêcheur de la rivière", "Patient comme l'eau", 0, 1, 2, 0, 3, 2, 1, 3),
            P("Prêtresse de la lune", "Veille sur les nuits", 1, 0, 1, 2, 0, 4, 3, 6),
            P("Samouraï déchu", "Cherche une nouvelle voie", 3, 0, 1, 1, 2, 1, 6, 2),
            P("Enfant du renard", "Espiègle et curieux", 2, 3, 2, 0, 1, 3, 4, 2),
            P("Messager rapide", "Toujours pressé", 0, 2, 2, 2, 2, 7, 5, 2),
            P("Herboriste", "Connaît chaque plante", 4, 0, 0, 2, 1, 8, 2, 5),
            P("Garde du village", "Veille sur tout le monde", 0, 1, 1, 1, 4, 1, 1, 0),
            P("Rêveuse des nuages", "La tête dans le ciel", 1, 3, 0, 0, 0, 6, 7, 7),
        };

        // ------------------------------------------------------------------ Les couleurs

        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Color32 Shade(Color32 c, float k) =>
            new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);

        /// <summary>Plus clair : vers le blanc chaud.</summary>
        static Color32 Light(Color32 c, float k) =>
            new Color32((byte)(c.r + (255 - c.r) * k), (byte)(c.g + (248 - c.g) * k), (byte)(c.b + (230 - c.b) * k), 255);

        /// <summary>Plus sombre : vers le violet nuit (les ombres ne sont pas grises).</summary>
        static Color32 Dark(Color32 c, float k) =>
            new Color32((byte)(c.r * (1 - k) + 40 * k), (byte)(c.g * (1 - k) + 24 * k), (byte)(c.b * (1 - k) + 60 * k), 255);

        static Dictionary<char, Color32> Palette(CharacterAppearance a)
        {
            Color32 outfit = CharacterPalettes.Outfit[Mathf.Clamp(a.outfit, 0, CharacterPalettes.Outfit.Length - 1)];
            Color32 accent = CharacterPalettes.Accent[Mathf.Clamp(a.accent, 0, CharacterPalettes.Accent.Length - 1)];
            Color32 hair = CharacterPalettes.Hair[Mathf.Clamp(a.hair, 0, CharacterPalettes.Hair.Length - 1)];
            Color32 skin = CharacterPalettes.Skin[Mathf.Clamp(a.skin, 0, CharacterPalettes.Skin.Length - 1)];
            Color32 white = H("f4ecd8");

            Color32 torso, collar, legs;
            switch (a.outfitType)
            {
                case 1: torso = white; collar = outfit; legs = outfit; break;              // hakama : haut blanc, col et pantalon de couleur
                case 2: torso = outfit; collar = white; legs = H("3a3a48"); break;          // happi : veste courte, pantalon sombre
                default: torso = outfit; collar = white; legs = Shade(outfit, 0.86f); break; // kimono
            }

            var p = new Dictionary<char, Color32>
            {
                { 'k', H("2b1d2a") }, { 's', skin }, { 'e', H("2a1f33") }, { 'E', H("fffaf0") }, { 'b', Color32.Lerp(skin, H("f07a8a"), 0.45f) },
                { 'h', hair }, { 'T', torso }, { 'c', collar }, { 'w', white }, { 'B', accent }, { 'L', legs },
                { 'f', H("4a3028") }, { 'y', H("e2c06a") }, { 'Y', H("b08c3e") }, { 'W', H("f7f3ea") },
                { 'r', H("d94a3d") }, { 'm', H("6b4226") }, { 'g', H("c4c8d4") }, { 'n', H("2a2233") }, { 'a', accent },
            };
            // Les ombres et les reflets (voir Light)
            p['S'] = Dark(skin, 0.22f);
            p['H'] = Light(hair, 0.3f);
            p['d'] = Dark(hair, 0.35f);
            p['t'] = Dark(torso, 0.28f);
            p['U'] = Light(torso, 0.25f);
            p['l'] = Dark(legs, 0.3f);
            p['F'] = Light(H("4a3028"), 0.2f);
            p['G'] = Dark(accent, 0.3f);
            return p;
        }

        // ------------------------------------------------------------------ Dessin

        static string[] Pick(string[][] list, int i) => list[Mathf.Clamp(i, 0, list.Length - 1)];

        static void Paint(char[,] g, string[] layer, int top = 0)
        {
            for (int y = 0; y < layer.Length && y + top < Size; y++)
                for (int x = 0; x < Size && x < layer[y].Length; x++)
                {
                    char c = layer[y][x];
                    if (c == '.') continue;
                    g[y + top, x] = c == ' ' ? '\0' : c;
                }
        }

        /// <summary>Une vue du perso : 0 de face, 1 de dos, 2 de profil (vers la droite). Grille [ligne, colonne], ligne 0 en haut.</summary>
        static char[,] Draw(CharacterAppearance a, int view, int frame)
        {
            var g = new char[Size, Size];
            frame %= Frames;
            bool side = view == 2;
            Paint(g, side ? HeadSide : HeadFront);
            Paint(g, (view == 0 ? BodyFront : view == 1 ? BodyBack : BodySide)[frame], 10);

            if (view == 1)
            {
                // De dos : le visage disparaît sous les cheveux (ou reste peau, sans les yeux, si on est rasé)
                bool bald = a.hairStyle == 5;
                for (int y = 0; y < 10; y++)
                    for (int x = 0; x < Size; x++)
                        if (g[y, x] == 's' || g[y, x] == 'e' || g[y, x] == 'E' || g[y, x] == 'b') g[y, x] = bald ? 's' : 'h';
                var hair = Pick(HairFront, a.hairStyle);
                Paint(g, Mirror(hair));
                Paint(g, Pick(GearFront, a.accessory));
                var hat = Pick(HatFront, a.headwear);
                Paint(g, a.headwear == 3 ? Mirror(hat) : hat); // le masque passe de l'autre côté
                if (a.headwear == 2) { g[5, 7] = 'w'; g[5, 8] = 'w'; g[6, 7] = 'w'; g[6, 9] = 'w'; } // le nœud du bandeau
                // La nuque : les cheveux descendent jusqu'au col
                for (int x = 5; x <= 10; x++) if (g[9, x] == 'h' || g[9, x] == 's') g[9, x] = bald ? 's' : 'h';
            }
            else
            {
                Paint(g, Pick(side ? GearSide : GearFront, a.accessory));
                Paint(g, Pick(side ? HairSide : HairFront, a.hairStyle));
                Paint(g, Pick(side ? HatSide : HatFront, a.headwear));
            }
            return g;
        }

        static string[] Mirror(string[] layer)
        {
            var r = new string[layer.Length];
            for (int i = 0; i < layer.Length; i++)
            {
                var c = layer[i].PadRight(Size, '.').ToCharArray();
                System.Array.Reverse(c);
                r[i] = new string(c);
            }
            return r;
        }

        /// <summary>Le perso vu de face, pour une image de marche (gardé pour les anciens appels).</summary>
        public static char[,] Compose(CharacterAppearance a, int frame) => Draw(a, 0, frame);

        /// <summary>L'image de respiration (à l'arrêt) : en plus des 4 images de marche.</summary>
        public const int Idle = Frames;

        /// <summary>Le corps est-il descendu d'un pixel sur cette image ? (pour que l'armure suive)</summary>
        public static bool Bobbed(int frame) => frame == 1 || frame == 3 || frame == Idle;

        /// <summary>La grille d'une direction et d'une image (0 à 3 : marche ; Idle : respiration), déjà tournée et ombrée.</summary>
        public static char[,] Grid(CharacterAppearance a, int dir, int frame)
        {
            var d = (Dir)dir;
            bool back = d == Dir.Up || d == Dir.UpLeft || d == Dir.UpRight;
            bool side = d == Dir.Left || d == Dir.Right;
            var g = Draw(a, back ? 1 : side ? 2 : 0, frame == Idle ? 0 : frame);
            if (Bobbed(frame)) Bob(g);
            if (dir >= 4) ThreeQuarter(g, d == Dir.DownRight || d == Dir.UpRight, back);
            if (d == Dir.Left) g = Flip(g);
            Light(g);
            return g;
        }

        /// <summary>Tout le haut du corps descend d'un pixel ; seuls les pieds restent par terre.</summary>
        static void Bob(char[,] g)
        {
            for (int y = 14; y >= 1; y--)
                for (int x = 0; x < Size; x++)
                {
                    char c = g[y - 1, x];
                    if (y == 14 && Empty(c) && !Empty(g[14, x])) continue; // un pied levé reste visible
                    g[y, x] = c;
                }
            for (int x = 0; x < Size; x++) g[0, x] = '\0';
        }

        static char[,] Flip(char[,] g)
        {
            var r = new char[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) r[y, x] = g[y, Size - 1 - x];
            return r;
        }

        /// <summary>
        /// Vue de trois quarts (diagonales) : la tête tourne d'un pixel vers le côté où l'on va,
        /// et la main de l'autre côté passe derrière le corps.
        /// </summary>
        static void ThreeQuarter(char[,] g, bool right, bool back)
        {
            int shift = right ? 1 : -1;
            for (int y = 0; y <= 9; y++)
            {
                var row = new char[Size];
                for (int x = 0; x < Size; x++)
                {
                    int sx = x - shift;
                    row[x] = sx >= 0 && sx < Size ? g[y, sx] : '\0';
                }
                for (int x = 0; x < Size; x++) g[y, x] = row[x];
            }
            int hidden = right != back ? 3 : 12; // la main du côté opposé à la marche
            if (g[12, hidden] == 's') g[12, hidden] = 'T';
            if (g[13, hidden] == 's') { g[13, hidden] = 'k'; }
        }

        static bool Empty(char c) => c == '\0' || c == '.';
        static bool Edge(char c) => Empty(c) || c == 'k';
        static bool IsHair(char c) => c == 'h' || c == 'H' || c == 'd';
        static bool IsHat(char c) => c == 'y' || c == 'Y' || c == 'w' || c == 'W' || c == 'r';

        /// <summary>Les ombres et les reflets : la lumière vient d'en haut à gauche.</summary>
        static void Light(char[,] g)
        {
            var src = (char[,])g.Clone();
            char At(int y, int x) => y < 0 || y >= Size || x < 0 || x >= Size ? '\0' : src[y, x];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    char c = src[y, x];
                    char up = At(y - 1, x), down = At(y + 1, x), left = At(y, x - 1), right = At(y, x + 1);
                    switch (c)
                    {
                        case 'h':
                            if (Edge(up) && x <= 9 && !Edge(right)) g[y, x] = 'H';                 // le reflet sur le dessus
                            else if (Edge(right) || (Edge(down) && y > 3) || down == 's') g[y, x] = 'd'; // l'ombre en bas et à droite
                            break;
                        case 's':
                            if (y < 10 && (IsHair(up) || IsHat(up))) g[y, x] = 'S';               // l'ombre de la frange
                            else if (Edge(right) && y < 10 && x > 8) g[y, x] = 'S';
                            break;
                        case 'T':
                            if (Edge(right) || x >= 11) g[y, x] = 't';
                            else if (Edge(up) && x <= 6) g[y, x] = 'U';
                            break;
                        case 'L':
                            if (Edge(right) || Edge(down)) g[y, x] = 'l';
                            break;
                        case 'f':
                            if (Edge(right) == false && Edge(up)) g[y, x] = 'F';
                            break;
                        case 'a':
                            if (Edge(right) || Edge(down)) g[y, x] = 'G';
                            break;
                    }
                }
        }

        /// <summary>La couleur d'un pixel. Le contour prend une teinte sombre de ce qu'il entoure (plus doux qu'un trait noir).</summary>
        static Color32 ColorAt(char[,] g, int y, int x, Dictionary<char, Color32> pal)
        {
            char c = g[y, x];
            if (c != 'k') return pal.TryGetValue(c, out var col) ? col : new Color32(0, 0, 0, 0);
            Color32 outline = pal['k'];
            int[] dy = { 0, 0, -1, 1 }, dx = { -1, 1, 0, 0 };
            for (int i = 0; i < 4; i++)
            {
                int ny = y + dy[i], nx = x + dx[i];
                if (ny < 0 || ny >= Size || nx < 0 || nx >= Size) continue;
                char n = g[ny, nx];
                if (Empty(n) || n == 'k' || n == 'e' || n == 'E') continue;
                if (pal.TryGetValue(n, out var inner)) return Color32.Lerp(outline, Dark(inner, 0.62f), 0.45f);
            }
            return outline;
        }

        /// <summary>Les 16x16 pixels d'une direction et d'une image (ligne 0 en bas, comme une texture).</summary>
        public static Color32[] Pixels(CharacterAppearance a, int dir, int frame, Dictionary<char, Color32> pal = null)
        {
            pal = pal ?? Palette(a);
            var g = Grid(a, dir, frame);
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (!Empty(g[y, x])) px[(Size - 1 - y) * Size + x] = ColorAt(g, y, x, pal);
            return px;
        }

        const int Rows = Frames + 1; // les 4 images de marche, puis la respiration

        /// <summary>
        /// Crée la planche d'animation (8 directions x 5 images) et ses 40 sprites.
        /// Index = direction * 4 + image pour la marche (0 à 31), puis 32 + direction pour la respiration.
        /// </summary>
        public static Sprite[] BuildSheet(CharacterAppearance a, out Texture2D texture)
        {
            var pal = Palette(a);
            texture = new Texture2D(Size * DirCount, Size * Rows, TextureFormat.RGBA32, false)
            {
                name = "Perso",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var all = new Color32[Size * DirCount * Size * Rows];
            int width = Size * DirCount;
            for (int f = 0; f < Rows; f++)
                for (int d = 0; d < DirCount; d++)
                {
                    var px = Pixels(a, d, f, pal);
                    int ox = d * Size, oy = (Rows - 1 - f) * Size;
                    for (int y = 0; y < Size; y++)
                        for (int x = 0; x < Size; x++) all[(oy + y) * width + ox + x] = px[y * Size + x];
                }
            texture.SetPixels32(all);
            texture.Apply();

            var sprites = new Sprite[DirCount * Rows];
            for (int d = 0; d < DirCount; d++)
                for (int f = 0; f < Rows; f++)
                {
                    var rect = new Rect(d * Size, (Rows - 1 - f) * Size, Size, Size);
                    sprites[SpriteIndex(d, f)] = Sprite.Create(texture, rect, new Vector2(0.5f, 0f), PixelCanvas.PPU, 0, SpriteMeshType.FullRect);
                }
            return sprites;
        }

        /// <summary>La place d'une image dans la liste rendue par BuildSheet.</summary>
        public static int SpriteIndex(int dir, int frame) => frame == Idle ? DirCount * Frames + dir : dir * Frames + frame;

        /// <summary>La direction et l'image d'un sprite de la liste rendue par BuildSheet.</summary>
        public static void SpriteInfo(int index, out int dir, out int frame)
        {
            if (index >= DirCount * Frames) { dir = index - DirCount * Frames; frame = Idle; }
            else { dir = index / Frames; frame = index % Frames; }
        }
    }
}
