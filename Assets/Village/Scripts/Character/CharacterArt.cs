using System.Collections.Generic;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// Dessine un perso en pixel art 16x16 à partir de son apparence (coiffure, couvre-chef, tenue, accessoire, couleurs),
    /// avec l'animation de marche dans 4 directions.
    /// Planche produite : 4 colonnes (bas, haut, gauche, droite) x 4 lignes (images de marche).
    /// Les mêmes dessins servent au joueur et aux villageois.
    /// </summary>
    public static class CharacterArt
    {
        public const int Size = 16;
        public const int Frames = 4;

        public enum Dir { Down = 0, Up = 1, Left = 2, Right = 3, DownLeft = 4, DownRight = 5, UpLeft = 6, UpRight = 7 }
        public const int DirCount = 8;

        public static readonly string[] HairStyles = { "Court", "Long", "Hérissé", "Queue-de-cheval", "Chignon", "Rasé" };
        public static readonly string[] Headwears = { "Aucun", "Chapeau de paille", "Bandeau", "Masque de renard" };
        public static readonly string[] Outfits = { "Kimono", "Hakama", "Happi" };
        public static readonly string[] Accessories = { "Aucun", "Sabre", "Écharpe" };

        // ------------------------------------------------------------------ Modèles (vue de face)
        // Lettres : k contour, s peau, e yeux, T haut, C col, B ceinture, L bas, f pieds,
        // h cheveux, y/Y paille, w blanc, W masque, r rouge, m bois, g métal, n fourreau, a couleur d'accent.
        // '.' = ne rien changer (les calques se superposent).

        static readonly string[] Body =
        {
            "................",
            ".....kkkkkk.....",
            "....kssssssk....",
            "...kssssssssk...",
            "...kssssssssk...",
            "...ksessssesk...",
            "....kssssssk....",
            "...kTTCTTCTTk...",
            "..kTTTTCCTTTTk..",
            "..ksTTTTTTTTsk..",
            "...kBBBBBBBBk...",
            "...kLLLLLLLLk...",
            "...kLLLLLLLLk...",
            "...kLLLkkLLLk...",
            "....kffkkffk....",
            "................",
        };

        // Jambes pour chaque image de marche (lignes 13 à 15)
        static readonly string[][] Legs =
        {
            new[] { "...kLLLkkLLLk...", "....kffkkffk....", "................" },
            new[] { "...kLLLkkLLLk...", "....kLLkkffk....", "....kffk........" },
            new[] { "...kLLLkkLLLk...", "....kffkkffk....", "................" },
            new[] { "...kLLLkkLLLk...", "....kffkkLLk....", "........kffk...." },
        };

        static readonly string[][] Hair =
        {
            new[] // Court
            {
                "................",
                ".....kkkkkk.....",
                "....khhhhhhk....",
                "...khhhhhhhhk...",
                "...khhh..hhhk...",
                "...kh......hk...",
            },
            new[] // Long
            {
                "................",
                ".....kkkkkk.....",
                "....khhhhhhk....",
                "...khhhhhhhhk...",
                "...khhh..hhhk...",
                "..khh......hhk..",
                "..khk......khk..",
                "..kh........hk..",
                "..kh........hk..",
            },
            new[] // Hérissé
            {
                "....k.k..k.k....",
                "...khkhkkhkhk...",
                "...khhhhhhhhk...",
                "..khhhhhhhhhhk..",
                "...khhh..hhhk...",
                "...kh......hk...",
            },
            new[] // Queue-de-cheval
            {
                "................",
                ".....kkkkkk.....",
                "....khhhhhhkk...",
                "...khhhhhhhhhk..",
                "...khhh..hhhkhk.",
                "...kh......hkhk.",
                "............khk.",
                "............kk..",
            },
            new[] // Chignon
            {
                "......kkkk......",
                ".....khhhhk.....",
                "....khhhhhhk....",
                "...khhhhhhhhk...",
                "...khhh..hhhk...",
                "...kh......hk...",
            },
            new string[0], // Rasé
        };

        static readonly string[][] Headwear =
        {
            new string[0], // Aucun
            new[] // Chapeau de paille
            {
                "......kkkk......",
                "....kkyyyykk....",
                "..kkyyyyyyyykk..",
                ".kYYYYYYYYYYYYk.",
                "..kkkkkkkkkkkk..",
            },
            new[] // Bandeau
            {
                "................",
                "................",
                "................",
                "...kwwwwwwwwkw..",
                ".............ww.",
            },
            new[] // Masque de renard (porté sur le côté)
            {
                "................",
                "................",
                "............k.k.",
                "...........kWWWk",
                "...........kWrWk",
                "...........kWWk.",
            },
        };

        static readonly string[][] Accessory =
        {
            new string[0], // Aucun
            new[] // Sabre à la hanche
            {
                "................", "................", "................", "................",
                "................", "................", "................", "................",
                ".k..............",
                ".m..............",
                ".g..............",
                ".n..............",
                ".n..............",
                ".k..............",
            },
            new[] // Écharpe
            {
                "................", "................", "................", "................",
                "................", "................", "................",
                "...kaaaaaaaak...",
                "..kaaaaaaaaaak..",
                "..ka............",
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

        // ------------------------------------------------------------------ Dessin

        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Color32 Shade(Color32 c, float k) =>
            new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);

        static Dictionary<char, Color32> Palette(CharacterAppearance a)
        {
            Color32 outfit = CharacterPalettes.Outfit[Mathf.Clamp(a.outfit, 0, CharacterPalettes.Outfit.Length - 1)];
            Color32 accent = CharacterPalettes.Accent[Mathf.Clamp(a.accent, 0, CharacterPalettes.Accent.Length - 1)];
            Color32 hair = CharacterPalettes.Hair[Mathf.Clamp(a.hair, 0, CharacterPalettes.Hair.Length - 1)];
            Color32 white = H("f4ecd8");

            Color32 torso, collar, legs;
            switch (a.outfitType)
            {
                case 1: torso = white; collar = Shade(white, 0.82f); legs = outfit; break;          // hakama
                case 2: torso = outfit; collar = white; legs = H("3a3a44"); break;                  // happi
                default: torso = outfit; collar = white; legs = Shade(outfit, 0.82f); break;        // kimono
            }

            return new Dictionary<char, Color32>
            {
                { 'k', H("2b1d2a") }, { 's', CharacterPalettes.Skin[Mathf.Clamp(a.skin, 0, CharacterPalettes.Skin.Length - 1)] },
                { 'e', H("1a1a1a") }, { 'h', hair }, { 'T', torso }, { 'C', collar }, { 'B', accent }, { 'L', legs },
                { 'f', H("5b3a29") }, { 'y', H("d9b45a") }, { 'Y', H("a8843a") }, { 'w', white }, { 'W', H("f7f3ea") },
                { 'r', H("d94a3d") }, { 'm', H("6b4226") }, { 'g', H("9a9aa8") }, { 'n', H("2a2233") }, { 'a', accent },
            };
        }

        /// <summary>Grille de lettres du perso vu de face, pour une image de marche donnée.</summary>
        public static char[,] Compose(CharacterAppearance a, int frame)
        {
            var g = new char[Size, Size]; // [ligne, colonne], ligne 0 = en haut
            Paint(g, Body);
            var legs = Legs[frame % Frames];
            for (int i = 0; i < 3; i++)
                for (int x = 0; x < Size; x++)
                    g[13 + i, x] = legs[i][x];

            Paint(g, Pick(Accessory, a.accessory));
            Paint(g, Pick(Hair, a.hairStyle));
            Paint(g, Pick(Headwear, a.headwear));
            return g;
        }

        static string[] Pick(string[][] list, int i) => list[Mathf.Clamp(i, 0, list.Length - 1)];

        static void Paint(char[,] g, string[] layer)
        {
            for (int y = 0; y < layer.Length && y < Size; y++)
                for (int x = 0; x < Size && x < layer[y].Length; x++)
                    if (layer[y][x] != '.') g[y, x] = layer[y][x];
        }

        /// <summary>Crée la planche d'animation (8 directions x 4 images) et ses 32 sprites. Index = direction * 4 + image.</summary>
        public static Sprite[] BuildSheet(CharacterAppearance a, out Texture2D texture)
        {
            var pal = Palette(a);
            texture = new Texture2D(Size * DirCount, Size * Frames, TextureFormat.RGBA32, false)
            {
                name = "Perso",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(new Color32[Size * DirCount * Size * Frames]);

            bool bald = a.hairStyle == 5;
            for (int f = 0; f < Frames; f++)
            {
                var front = Compose(a, f);
                for (int d = 0; d < DirCount; d++)
                {
                    var g = (char[,])front.Clone();
                    var dir = (Dir)d;
                    if (dir == Dir.Up || dir == Dir.UpLeft || dir == Dir.UpRight) MakeBack(g, bald);
                    else if (dir == Dir.Left || dir == Dir.Right) MakeSide(g);
                    if (d >= 4) MakeThreeQuarter(g, dir == Dir.DownRight || dir == Dir.UpRight);

                    bool mirror = dir == Dir.Left;
                    int ox = d * Size, oy = (Frames - 1 - f) * Size;
                    for (int y = 0; y < Size; y++)
                        for (int x = 0; x < Size; x++)
                        {
                            char c = g[y, mirror ? Size - 1 - x : x];
                            if (c != '\0' && c != '.' && pal.TryGetValue(c, out var col))
                                texture.SetPixel(ox + x, oy + (Size - 1 - y), col);
                        }
                }
            }
            texture.Apply();

            var sprites = new Sprite[DirCount * Frames];
            for (int d = 0; d < DirCount; d++)
                for (int f = 0; f < Frames; f++)
                {
                    var rect = new Rect(d * Size, (Frames - 1 - f) * Size, Size, Size);
                    sprites[d * Frames + f] = Sprite.Create(texture, rect, new Vector2(0.5f, 0f), PixelCanvas.PPU, 0, SpriteMeshType.FullRect);
                }
            return sprites;
        }

        /// <summary>Vue de dos : le visage disparaît sous les cheveux, les mains sont cachées.</summary>
        static void MakeBack(char[,] g, bool bald)
        {
            for (int y = 1; y <= 6; y++)
                for (int x = 0; x < Size; x++)
                {
                    char c = g[y, x];
                    if (c == 's' || c == 'e') g[y, x] = bald ? 's' : 'h';
                }
            if (g[9, 3] == 's') g[9, 3] = 'T';
            if (g[9, 12] == 's') g[9, 12] = 'T';
        }

        /// <summary>
        /// Vue de trois quarts (diagonales) : la tête tourne d'un pixel vers le côté où l'on va,
        /// et la main de l'autre côté passe derrière le corps.
        /// </summary>
        static void MakeThreeQuarter(char[,] g, bool right)
        {
            int shift = right ? 1 : -1;
            for (int y = 0; y <= 8; y++)
            {
                var row = new char[Size];
                for (int x = 0; x < Size; x++)
                {
                    int sx = x - shift;
                    row[x] = sx >= 0 && sx < Size ? g[y, sx] : '\0';
                }
                for (int x = 0; x < Size; x++) g[y, x] = row[x];
            }
            int hidden = right ? 3 : 12;
            if (g[9, hidden] == 's') g[9, hidden] = 'T';
        }

        /// <summary>Vue de profil (vers la droite) : un seul œil, décalé vers l'avant ; une main cachée.</summary>
        static void MakeSide(char[,] g)
        {
            if (g[5, 5] == 'e') g[5, 5] = 's';
            if (g[9, 3] == 's') g[9, 3] = 'T';
        }
    }
}
