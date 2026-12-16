using System.Collections.Generic;
using UnityEngine;

namespace Village.Spirits
{
    /// <summary>Dessins de l'esprit-renard (vu de profil, tourné vers la droite) et de son sanctuaire (torii).</summary>
    public static class SpiritArt
    {
        static readonly Dictionary<char, Color32> palette = new Dictionary<char, Color32>
        {
            { 'k', PixelCanvas.Hex("2b1d2a") }, { 'o', PixelCanvas.Hex("e67e22") }, { 'O', PixelCanvas.Hex("b85f16") },
            { 'w', PixelCanvas.Hex("fbf3e4") }, { 'e', PixelCanvas.Hex("1a1a1a") }, { 'c', PixelCanvas.Hex("a8e6ff") },
            { 'r', PixelCanvas.Hex("c0392b") }, { 'R', PixelCanvas.Hex("8e2a20") }, { 'g', PixelCanvas.Hex("8e8e9c") },
        };

        static readonly string[] Fox =
        {
            "................",
            "................",
            "................",
            "................",
            "..........k.k...",
            ".........kokok..",
            ".........kooook.",
            "..kk.....koeowk.",
            ".kcck...kooookk.",
            ".kcok..kooooook.",
            "..kookkoooooook.",
            "...kooooooOOok..",
            "....kOOOOOOOOk..",
            "....kok..kok....",
            "....kk...kk.....",
            "................",
        };

        static readonly string[][] FoxLegs =
        {
            new[] { "....kok..kok....", "....kk...kk....." },
            new[] { "....kok..kok....", "....kk...kk....." },
            new[] { "...kok....kok...", "...kk......kk..." },
            new[] { ".....kokkok.....", ".....kk..kk....." },
        };

        static readonly string[] ToriiRows =
        {
            "................",
            "kkkkkkkkkkkkkkkk",
            "krrrrrrrrrrrrrrk",
            "kRRRRRRRRRRRRRRk",
            ".kkkkkkkkkkkkkk.",
            "..krk......krk..",
            ".kkrkkkkkkkkrkk.",
            ".krrrrrrrrrrrrk.",
            ".kkrkkkkkkkkrkk.",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..krk......krk..",
            "..kRk......kRk..",
            "..kRk......kRk..",
            "..kRk......kRk..",
            ".kgggk....kgggk.",
            ".kkkkk....kkkkk.",
            "................",
        };

        static Sprite[] foxFrames;
        static Sprite torii;

        /// <summary>0-1 : au repos (la queue bouge), 2-3 : course.</summary>
        public static Sprite[] FoxFrames()
        {
            if (foxFrames != null && foxFrames[0] != null) return foxFrames;
            foxFrames = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                var rows = (string[])Fox.Clone();
                rows[13] = FoxLegs[f][0];
                rows[14] = FoxLegs[f][1];
                var c = Draw(rows);
                if (f == 1) ShiftUp(c, 0, 5, 7, 10); // la queue se lève
                foxFrames[f] = c.ToSprite("Renard_" + f, new Vector2(0.5f, 0f));
            }
            return foxFrames;
        }

        public static Sprite Torii()
        {
            if (torii == null) torii = PackArt.Load("Decor/Torii") ?? Draw(ToriiRows).ToSprite("Torii", new Vector2(0.5f, 0f));
            return torii;
        }

        /// <summary>Vrai si le grand torii du pack complet (3 cases de large) est utilisé.</summary>
        public static bool BigTorii => Torii() != null && Torii().rect.width > 32f;

        static PixelCanvas Draw(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var c = new PixelCanvas(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w && x < rows[y].Length; x++)
                    if (palette.TryGetValue(rows[y][x], out var col))
                        c.Set(x, h - 1 - y, col);
            return c;
        }

        /// <summary>Remonte d'un pixel une zone (colonnes x0..x1, lignes du haut y0..y1) : petite animation.</summary>
        static void ShiftUp(PixelCanvas c, int x0, int x1, int rowTop, int rowBottom)
        {
            for (int row = rowTop; row <= rowBottom; row++)
            {
                int y = c.H - 1 - row;
                for (int x = x0; x <= x1; x++)
                {
                    c.Set(x, y + 1, c.Get(x, y));
                    if (row == rowBottom) c.Set(x, y, default);
                }
            }
        }
    }
}
