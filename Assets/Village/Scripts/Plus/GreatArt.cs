using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>
    /// Les dessins des grands événements (voir GreatEvents) : le tanuki voleur, l'étoile tombée dans son cratère,
    /// les échoppes du marché de nuit et leurs marchands masqués, la croix de la chasse au trésor et le coffre.
    /// </summary>
    public static class GreatArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f), Foot = new Vector2(0.5f, 0.04f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = H("1e1620");

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Le tanuki voleur, masque noir et baluchon sur le dos (f : 0 ou 1 en courant, 2 essoufflé).</summary>
        public static Sprite Thief(int f) => Cached("voleur_" + f, () =>
        {
            var c = new PixelCanvas(24, 24);
            Color32 fur = H("8a6440"), furL = H("b08860"), furD = H("5a3e28"), belly = H("e8d4b0"), mask = H("1e1418"), sack = H("3a6ab0"), sackL = H("6a9ad8");
            int bob = f == 1 ? 1 : 0, tired = f == 2 ? 1 : 0;
            // le baluchon
            c.Ellipse(6f, 12f + bob, 5f, 5f, sack).Ellipse(5f, 13f + bob, 2.5f, 2.5f, sackL).Rect(5, 17 + bob, 3, 2, H("2a4a80"));
            for (int k = 0; k < 4; k++) c.Rect(3 + k * 2, 9 + bob + (k % 2), 1, 1, H("ffcf5a"));
            // la queue rayée
            c.Rect(2, 4, 5, 3, furD).Rect(3, 5, 1, 2, H("2a1e14")).Rect(1, 5, 1, 2, furD);
            // le corps et les pattes
            c.Ellipse(13f, 8f + bob - tired, 6f, 5f, fur).Ellipse(14f, 7f + bob - tired, 3f, 3f, belly);
            int lp = f == 0 ? 1 : 0;
            c.Rect(9 + lp, 0, 3, 4, furD).Rect(16 - lp, 0, 3, 4, furD);
            // la tête, le masque de bandit
            c.Ellipse(17f, 15f + bob - tired * 2, 5.5f, 5f, furL).Rect(12, 14 + bob - tired * 2, 11, 3, mask);
            c.Rect(14, 15 + bob - tired * 2, 2, 1, H("ffffff")).Rect(19, 15 + bob - tired * 2, 2, 1, H("ffffff"));
            c.Rect(13, 19 + bob - tired * 2, 3, 3, furD).Rect(19, 19 + bob - tired * 2, 3, 3, furD);
            c.Rect(17, 12 + bob - tired * 2, 3, 2, H("2a1e14"));
            if (f == 2) c.Rect(21, 22, 1, 2, H("a8e0ff")).Rect(22, 20, 1, 1, H("a8e0ff")); // une goutte de sueur
            return c.Outline(Ink).ToSprite("Tanuki voleur", Foot);
        });

        /// <summary>L'étoile tombée dans son cratère. left : ce qu'il en reste (de 0 à 3).</summary>
        public static Sprite FallenStar(int left) => Cached("etoile_tombee_" + left, () =>
        {
            var c = new PixelCanvas(64, 48);
            c.Ellipse(32f, 10f, 31f, 10f, H("4a3a30")).Ellipse(32f, 11f, 27f, 8f, H("6a5444")).Ellipse(32f, 10f, 22f, 6f, H("2a2026"));
            for (int i = 0; i < 18; i++) { float a = i / 18f * Mathf.PI * 2f; c.Rect(32 + (int)(Mathf.Cos(a) * 29f), 10 + (int)(Mathf.Sin(a) * 9f), 3, 2, H("8a7460")); }
            if (left <= 0) { c.Ellipse(32f, 10f, 6f, 2f, H("ffe9a0")); return c.Outline(Ink).ToSprite("Cratère", Bottom); }
            int big = 6 + left * 5;
            Color32 d = H("c89a2a"), m = H("ffd85a"), l = H("fff4c0"), w = H("ffffff");
            // un gros cristal d'étoile, et des éclats autour
            for (int y = 0; y < big * 2; y++)
            {
                int hw = y < big ? 2 + y * 2 / 3 : 2 + (big * 2 - y) * 2 / 3;
                c.Rect(32 - hw, 8 + y, hw * 2, 1, y % 4 == 0 ? d : m).Rect(32 - hw, 8 + y, 2, 1, l).Rect(32 + hw - 2, 8 + y, 2, 1, d);
            }
            c.Rect(30, 10, 2, big * 2 - 4, w);
            if (left >= 2) foreach (int x in new[] { 18, 44 }) { c.Rect(x, 8, 4, 8, m).Rect(x, 8, 1, 8, l).Rect(x + 1, 16, 2, 2, m); }
            if (left >= 3) foreach (int x in new[] { 24, 39 }) c.Rect(x, 7, 2, 5, l);
            return c.Outline(Ink).ToSprite("Étoile tombée", Bottom);
        });

        /// <summary>Une échoppe du marché de nuit : rideau bleu, lanterne, et un marchand masqué (mask : 0 renard, 1 oni, 2 tengu).</summary>
        public static Sprite NightStall(int mask) => Cached("echoppe_nuit_" + mask, () =>
        {
            var c = new PixelCanvas(44, 46);
            Color32 wood = H("4a2e22"), woodL = H("6a4630"), cloth = H("1e2a5a"), clothL = H("34508a");
            c.Rect(2, 0, 3, 34, wood).Rect(39, 0, 3, 34, wood);
            // le marchand, derrière le comptoir
            Color32 robe = mask == 0 ? H("5a2a4a") : mask == 1 ? H("2a3a2a") : H("3a2a5a");
            c.Ellipse(22f, 16f, 8f, 6f, robe).Rect(14, 12, 16, 6, robe);
            Color32 face = mask == 0 ? H("f4f0ea") : mask == 1 ? H("c83a2a") : H("c84a3a");
            c.Ellipse(22f, 24f, 5f, 5f, face);
            if (mask == 0) { c.Rect(17, 27, 2, 4, face).Rect(25, 27, 2, 4, face).Rect(19, 24, 2, 1, H("c8302a")).Rect(23, 24, 2, 1, H("c8302a")).Rect(21, 21, 2, 1, H("1e1418")); }
            else if (mask == 1) { c.Rect(18, 28, 2, 3, H("ffe9a0")).Rect(24, 28, 2, 3, H("ffe9a0")).Rect(19, 24, 2, 2, H("ffe060")).Rect(23, 24, 2, 2, H("ffe060")).Rect(19, 20, 6, 1, H("ffffff")); }
            else { c.Rect(22, 21, 6, 3, face).Rect(27, 20, 2, 2, face).Rect(19, 25, 2, 1, H("ffe060")).Rect(23, 25, 2, 1, H("ffe060")); }
            // le comptoir et ses bocaux qui brillent
            c.Rect(2, 0, 40, 12, woodL).Rect(2, 11, 40, 2, wood).Rect(2, 0, 40, 1, wood);
            foreach (int x in new[] { 6, 14, 30, 36 }) c.Rect(x, 13, 4, 5, H("3a4a6a")).Rect(x + 1, 14, 2, 3, x % 3 == 0 ? H("7af0ff") : H("ff9ad8"));
            // le toit de toile
            for (int r = 0; r < 8; r++) c.Rect(0 + r / 2, 34 + r, 44 - r, 1, r % 2 == 0 ? cloth : clothL);
            for (int x = 3; x < 41; x += 6) c.Rect(x, 30, 4, 4, cloth);
            c.Rect(20, 42, 4, 3, H("ffcf5a"));
            c.Rect(36, 22, 4, 6, H("7ab0ff")).Rect(37, 23, 2, 4, H("e0f0ff")).Rect(37, 28, 2, 2, wood); // la lanterne bleue
            return c.Outline(Ink).ToSprite("Échoppe du marché de nuit", Bottom);
        });

        /// <summary>La croix de la chasse au trésor, à creuser.</summary>
        public static Sprite DigMark() => Cached("croix_tresor", () =>
        {
            var c = new PixelCanvas(20, 14);
            c.Ellipse(10f, 6f, 9f, 5f, H("8a6a44")).Ellipse(10f, 6f, 7f, 3.5f, H("a8865a"));
            for (int i = 0; i < 9; i++) { c.Rect(5 + i, 2 + i * 9 / 10, 2, 1, H("c8302a")); c.Rect(13 - i, 2 + i * 9 / 10, 2, 1, H("c8302a")); }
            return c.Outline(Ink).ToSprite("Croix", new Vector2(0.5f, 0.3f));
        });

        /// <summary>Le coffre du trésor, ouvert, plein d'or.</summary>
        public static Sprite TreasureChest() => Cached("coffre_tresor", () =>
        {
            var c = new PixelCanvas(26, 24);
            c.Rect(2, 0, 22, 12, H("7a4a28")).Rect(2, 11, 22, 1, H("4a2a18")).Rect(2, 5, 22, 2, H("c8902e")).Rect(11, 3, 4, 6, H("ffcf5a"));
            c.Rect(2, 12, 22, 4, H("ffcf5a")).Rect(5, 14, 3, 3, H("ffe9a0")).Rect(14, 15, 4, 2, H("ffe9a0")).Rect(19, 13, 2, 3, H("7af0ff"));
            c.Rect(2, 16, 22, 7, H("8a5a30")).Rect(2, 21, 22, 2, H("c8902e")).Rect(2, 16, 22, 1, H("4a2a18"));
            return c.Outline(Ink).ToSprite("Coffre au trésor", Bottom);
        });

        /// <summary>Le soleil noir de l'éclipse, pour la fenêtre de l'album.</summary>
        public static Sprite EclipseIcon() => Cached("eclipse", () =>
        {
            var c = new PixelCanvas(24, 24);
            c.Ellipse(12f, 12f, 11f, 11f, H("ffcf5a")).Ellipse(12f, 12f, 9f, 9f, H("ffe9a0")).Ellipse(13f, 12f, 8.5f, 8.5f, H("1e1430"));
            return c.ToSprite("Éclipse", new Vector2(0.5f, 0.5f));
        });
    }
}
