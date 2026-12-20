using UnityEngine;
using Village.Combat;
using Village.Decor;
using Village.Realms;

namespace Village.Plus
{
    public enum Element { Aucun, Feu, Eau, Foudre, Glace }

    /// <summary>
    /// Les quatre éléments : l'eau éteint le feu, le feu fait fondre la glace, la glace arrête la foudre, la foudre électrise l'eau.
    /// - Ton sabre prend l'élément de l'arme en main (lame de braise, des marées, croc de foudre, armes de glace…),
    ///   sinon celui de l'armure des éléments complète, sinon celui d'une rune (feu, glace, foudre).
    /// - Les ennemis ont le leur : onibi et lanternes = feu, kappa et parapluies = eau, tengu = foudre ;
    ///   les autres prennent celui de leur pays (neiges = glace, cendres et désert = feu, côte et marais = eau, jungle = foudre).
    ///   Les créatures des autres mondes gardent leur type (feu, eau, glace, foudre).
    /// - Fort contre lui : une fois et demie les dégâts. Même élément : il résiste (moitié).
    /// </summary>
    public static class Elements
    {
        public static readonly string[] Names = { "aucun", "feu", "eau", "foudre", "glace" };
        public static readonly Color[] Colors = { Color.white, new Color(1f, 0.5f, 0.2f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.92f, 0.35f), new Color(0.7f, 0.93f, 1f) };

        /// <summary>a est-il fort contre b ?</summary>
        public static bool Beats(Element a, Element b) =>
            (a == Element.Eau && b == Element.Feu) || (a == Element.Feu && b == Element.Glace) || (a == Element.Glace && b == Element.Foudre) || (a == Element.Foudre && b == Element.Eau);

        /// <summary>L'élément d'un ennemi.</summary>
        public static Element Of(IDamageable d)
        {
            if (d is Yokai y)
            {
                switch (y.kind)
                {
                    case YokaiKind.Onibi: case YokaiKind.Lanterne: return Element.Feu;
                    case YokaiKind.Kappa: case YokaiKind.Parapluie: return Element.Eau;
                    case YokaiKind.Tengu: return Element.Foudre;
                }
                if (RealmManager.InRealm) return Element.Aucun;
                switch (BiomeMap.At(y.transform.position))
                {
                    case Biome.Neiges: return Element.Glace;
                    case Biome.Cendres: case Biome.Desert: return Element.Feu;
                    case Biome.Cote: case Biome.Marais: return Element.Eau;
                    case Biome.Jungle: return Element.Foudre;
                }
                return Element.Aucun;
            }
            if (d is RealmCreature c && c.info != null)
                switch (Team.KindOf(c.info.id))
                {
                    case Kind.Feu: return Element.Feu;
                    case Kind.Eau: return Element.Eau;
                    case Kind.Foudre: return Element.Foudre;
                    case Kind.Glace: return Element.Glace;
                }
            return Element.Aucun;
        }

        /// <summary>L'élément de ton sabre en ce moment.</summary>
        public static Element Held(Blade blade)
        {
            if (blade != null)
            {
                if (blade.item == ItemId.LameMaree) return Element.Eau;
                switch (blade.power)
                {
                    case Power.Feu: return Element.Feu;
                    case Power.Glace: return Element.Glace;
                    case Power.Foudre: return Element.Foudre;
                }
            }
            if (P.S != null && P.S.frostSword) return Element.Glace;
            var full = Arsenal.FullElement;
            if (full != Element.Aucun) return full;
            if (Upgrades.Worn(Rune.Feu) > 0) return Element.Feu;
            if (Upgrades.Worn(Rune.Glace) > 0) return Element.Glace;
            if (Upgrades.Worn(Rune.Foudre) > 0) return Element.Foudre;
            return Element.Aucun;
        }

        static float nextSay;

        /// <summary>Un coup de sabre sur un ennemi : plus fort, ou moins fort, selon les éléments.</summary>
        public static int Strike(int power, IDamageable target, Blade blade, Vector2 at)
        {
            var mine = Held(blade);
            var theirs = Of(target);
            if (mine == Element.Aucun || theirs == Element.Aucun) return power;
            if (Beats(mine, theirs))
            {
                Building.Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { Colors[(int)mine], Color.white }, 10, 5f, 0.4f);
                Say($"Efficace ! Le {Names[(int)mine]} est fort contre le {Names[(int)theirs]}.");
                return power + Mathf.Max(1, power / 2);
            }
            if (mine == theirs)
            {
                Building.Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { new Color(0.6f, 0.6f, 0.65f) }, 5, 2f, 0.3f);
                Say($"Il résiste : il est fait de {Names[(int)theirs]}, comme ton arme.");
                return Mathf.Max(1, power / 2);
            }
            return power;
        }

        static void Say(string text)
        {
            if (Time.time < nextSay) return;
            nextSay = Time.time + 6f;
            if (P.S != null && !P.S.elementsTold)
            {
                P.S.elementsTold = true;
                P.Say("Les éléments", text + "\nL'eau éteint le feu, le feu fait fondre la glace, la glace arrête la foudre, la foudre électrise l'eau.", 9f);
                return;
            }
            P.Toast(text, 1.6f);
        }

        /// <summary>Ce que l'armure des éléments retire d'un coup (en quarts de cœur) : 3 pièces de l'élément de l'ennemi = 1.</summary>
        public static int Resist(Vector2 from)
        {
            if (P.Player == null) return 0;
            var near = Band.FoesNear(from, 2.5f);
            if (near.Count == 0) near = Band.FoesNear(P.Player.transform.position, 8f); // un tir : l'ennemi est plus loin
            if (near.Count == 0) return 0;
            var e = Of(near[0]);
            return e != Element.Aucun && Arsenal.Pieces(Arsenal.SetOf(e)) >= 3 ? 1 : 0;
        }
    }
}
