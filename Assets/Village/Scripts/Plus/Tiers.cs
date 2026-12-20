using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// L'équipement par matière : bois, pierre, fer, or, diamant, lave.
    /// Dans chaque matière : une épée, une lance, une hache, un arc, une pioche et cinq pièces d'armure.
    /// Tout se fabrique (établi, Genzo, artisans des autres mondes, Dosan dans la mine). Les matières viennent surtout de la mine (Realms/Mine.cs).
    /// Les numéros : armes 15 à 38 (matière x 4 + sorte), familles d'armure 3 à 8.
    /// </summary>
    public static class Tiers
    {
        public const int Count = 6, FirstSet = 3, FirstGear = 15;
        public static readonly string[] Names = { "Bois", "Pierre", "Fer", "Or", "Diamant", "Lave" };
        public static readonly string[] Of = { "de bois", "de pierre", "de fer", "d'or", "de diamant", "de lave" };
        static readonly ItemId[] Materials = { ItemId.Planche, ItemId.Pierre, ItemId.Lingot, ItemId.LingotOr, ItemId.Diamant, ItemId.AcierLave };
        public static readonly Color[] Colors = { new Color(0.82f, 0.6f, 0.36f), new Color(0.68f, 0.71f, 0.78f), new Color(0.82f, 0.87f, 0.95f), new Color(1f, 0.8f, 0.3f), new Color(0.42f, 0.92f, 0.95f), new Color(1f, 0.48f, 0.22f) };

        /// <summary>Ce que coûte une pièce : « units » parts de la matière, et un manche s'il en faut un.</summary>
        static Cost[] Price(int tier, int units, int planks = 0, int paper = 0)
        {
            var list = new List<Cost> { new Cost(Materials[tier], units * (tier == 1 ? 4 : 1) + (tier == 0 ? planks : 0)) };
            if (planks > 0 && tier > 0) list.Add(new Cost(ItemId.Planche, planks));
            if (paper > 0) list.Add(new Cost(ItemId.Papier, paper));
            return list.ToArray();
        }

        // ------------------------------------------------------------------ Les armes

        static readonly string[] Kinds = { "Épée", "Lance", "Hache", "Arc" };
        static readonly int[] Rarity = { 0, 0, 1, 1, 2, 3 };
        static readonly int[,] Power = { { 0, 1, 2, 2, 3, 5 }, { 0, 1, 1, 2, 3, 5 }, { 1, 2, 3, 3, 4, 6 }, { 0, 1, 1, 1, 2, 3 } };
        static readonly float[,] Pace = { { 0.9f, 1.05f, 1f, 0.76f, 0.95f, 0.9f }, { 0.95f, 1.05f, 1f, 0.8f, 0.95f, 0.92f }, { 1.4f, 1.5f, 1.45f, 1.2f, 1.4f, 1.35f }, { 0.52f, 0.58f, 0.5f, 0.44f, 0.5f, 0.48f } };
        static readonly float[] Size = { 1f, 1.05f, 1.12f, 1.12f, 1.25f, 1.32f };

        public static readonly Gear[] Weapons = MakeWeapons();

        static Gear[] MakeWeapons()
        {
            string[] feel = { "légère, pour commencer", "lourde mais solide", "bien équilibrée", "très rapide", "la plus puissante, le 3e coup lance une bourrasque", "forgée au cœur du volcan : tout ce qu'elle touche brûle" };
            string[] shots = { "simple et rapide, pour commencer", "des flèches plus lourdes", "tire plus loin et plus fort", "deux flèches à la fois", "ses flèches traversent tous les ennemis", "trois flèches de feu qui traversent tout" };
            var list = new Gear[Count * 4];
            for (int t = 0; t < Count; t++)
                for (int k = 0; k < 4; k++)
                {
                    var g = new Gear
                    {
                        index = FirstGear + t * 4 + k, item = ItemId.EpeeBois + t * 4 + k, type = Kinds[k], rarity = Rarity[t], color = Colors[t],
                        cost = Price(t, k == 2 ? 4 : 3, 2, k == 3 ? 2 : 0), effect = k == 3 ? shots[t] : feel[t],
                        special = k == 0 ? "une traversée éclair" : k == 1 ? "une charge, lance en avant" : k == 2 ? "elle fend le sol" : "trois flèches qui traversent",
                    };
                    if (k < 3)
                        g.blade = new Blade
                        {
                            damage = Power[k, t], pace = Pace[k, t], size = Size[t] * (k == 1 ? 0.92f : k == 2 ? 1.06f : 1f), color = Colors[t], kind = (WeaponKind)k,
                            reach = k == 1 ? 1f + 0.06f * t : 0f, power = t == 4 ? Combat.Power.Vent : t == 5 ? Combat.Power.Feu : Combat.Power.Aucun,
                        };
                    else
                    {
                        g.damage = Power[k, t];
                        g.pace = Pace[k, t];
                        g.range = 7f + 0.5f * t;
                        g.shots = t == 3 ? 2 : t == 5 ? 3 : 1;
                        g.spread = 9f;
                        g.pierce = t >= 4;
                        if (t == 5) g.power = Combat.Power.Feu;
                    }
                    list[t * 4 + k] = g;
                }
            return list;
        }

        // ------------------------------------------------------------------ Les armures

        static readonly string[] Capes = { "Cape de feuilles", "Cape grise", "Cape de mailles", "Cape brodée d'or", "Cape d'étoiles", "Cape de braises" };
        static readonly int[,] Defense = { { 1, 1, 0, 1, 0 }, { 1, 2, 1, 1, 1 }, { 2, 4, 1, 2, 1 }, { 2, 3, 1, 1, 1 }, { 3, 6, 3, 3, 2 }, { 4, 7, 4, 4, 3 } };
        static readonly int[] Units = { 3, 5, 2, 3, 3 };

        public static readonly Armor[] Armors = MakeArmors();

        static Armor[] MakeArmors()
        {
            var list = new Armor[Count * 5];
            for (int t = 0; t < Count; t++)
                for (int s = 0; s < 5; s++)
                    list[t * 5 + s] = new Armor
                    {
                        set = FirstSet + t, slot = s, defense = Defense[t, s],
                        name = s == 4 ? Capes[t] : (s == 0 ? "Casque " : s == 1 ? "Plastron " : s == 2 ? "Gants " : "Bottes ") + Of[t],
                        hearts = t >= 4 && s == 1 ? t - 3 : 0,
                        damage = t >= 4 && s == 2 ? 1 : 0,
                        speed = t == 0 ? (s == 2 || s == 4 ? 0.02f : 0.01f) : t == 1 && (s == 1 || s == 3) ? -0.01f : 0f,
                        special = t == 3 ? 0.04f : 0f,
                        cost = Price(t, Units[s], 0, s == 4 ? 2 : 0),
                    };
            return list;
        }

        // ------------------------------------------------------------------ La pioche

        /// <summary>La meilleure pioche qu'on a : 0 = aucune, 1 = bois …  5 = diamant, 6 = lave. Elle sert toute seule, sans la prendre en main.</summary>
        public static int Pick => P.S.pickTier;
        public static string PickName(int tier) => tier <= 0 ? "Aucune pioche" : "Pioche " + Of[tier - 1];
        static Cost[] PickCost(int tier) => Price(tier - 1, 3, 2);
        static readonly string[] PickText = { "casse la roche et le charbon", "casse aussi le fer", "casse aussi l'or", "casse aussi le diamant", "casse tout en deux coups, et trouve plus de minerai", "casse presque tout d'un seul coup" };

        static ShopUI.Entry PickEntry(int tier)
        {
            var cost = PickCost(tier);
            return new ShopUI.Entry
            {
                icon = ArsenalArt.PickIcon(tier - 1),
                label = () => $"{(Pick >= tier ? "✔ " : "")}<b>{PickName(tier)}</b>  <size=17>{PickText[tier - 1]}</size>\n<size=17>{(Pick >= tier ? "Tu l'as déjà." : Arsenal.CostLine(cost))}</size>",
                onClick = () =>
                {
                    if (Pick >= tier) { P.Toast("Tu as déjà cette pioche, ou une meilleure."); return; }
                    if (!P.Inv.Pay(cost)) { P.Toast("Il manque : " + P.Inv.MissingText(cost)); return; }
                    P.S.pickTier = tier;
                    Jobs.Forged(cost, 6 * tier);
                    Skills.AddXp(8 * tier);
                    AudioManager.Play(Sfx.Build);
                    P.Say(PickName(tier), $"Elle {PickText[tier - 1]}. Dans la mine, elle sert toute seule : pas besoin de la prendre en main.", 5f);
                },
            };
        }

        // ------------------------------------------------------------------ Les menus

        /// <summary>Combien de pièces de cette matière on a déjà, sur dix.</summary>
        public static int Have(int t)
        {
            int n = Pick > t ? 1 : 0;
            for (int k = 0; k < 4; k++) if (Arsenal.Owned(Weapons[t * 4 + k])) n++;
            for (int s = 0; s < 5; s++) if (Arsenal.Has(Armors[t * 5 + s])) n++;
            return n;
        }

        public static ShopUI.Entry Entry() => new ShopUI.Entry { icon = ArsenalArt.WeaponIcon(FirstGear + 8), label = () => "<b>Équipement par matière</b>\n<size=18>Du bois à la lave : armes, armures, pioches</size>", onClick = Open };

        public static void Open()
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < Count; i++)
            {
                int t = i;
                entries.Add(new ShopUI.Entry
                {
                    icon = ArsenalArt.ArmorIcon(FirstSet + t, 1),
                    label = () => $"<b><color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(Colors[t], Color.white, 0.3f))}>{Names[t]}</color></b>   <size=18>{Have(t)}/10</size>\n<size=17>3 pièces d'armure : {Arsenal.Bonus3[FirstSet + t]}. 5 pièces : {Arsenal.Bonus5[FirstSet + t]}.</size>",
                    onClick = () => OpenTier(t),
                });
            }
            entries.Add(MeltEntry());
            ShopUI.Instance?.Open("Équipement par matière", entries);
        }

        /// <summary>Tout ce qui se forge dans une matière : la pioche, quatre armes, cinq pièces d'armure.</summary>
        public static List<ShopUI.Entry> TierEntries(int t)
        {
            var entries = new List<ShopUI.Entry> { PickEntry(t + 1) };
            for (int k = 0; k < 4; k++) entries.Add(Arsenal.WeaponEntry(Weapons[t * 4 + k]));
            for (int s = 0; s < 5; s++) entries.Add(Arsenal.ArmorEntry(Armors[t * 5 + s]));
            return entries;
        }

        static void OpenTier(int t)
        {
            var entries = TierEntries(t);
            entries.Add(new ShopUI.Entry { label = () => "Retour", onClick = Open });
            ShopUI.Instance?.Open($"Équipement {Of[t]}", entries);
        }

        static readonly Cost[] IronCost = { new Cost(ItemId.Minerai, 2), new Cost(ItemId.Charbon, 1) }, GoldCost = { new Cost(ItemId.MineraiOr, 2), new Cost(ItemId.Charbon, 1) },
            LavaCost = { new Cost(ItemId.PierreFeu, 3), new Cost(ItemId.LingotOr, 1), new Cost(ItemId.Charbon, 1) };

        public static ShopUI.Entry MeltEntry() => new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.LingotOr), label = () => "Fondre des lingots…\n<size=18>Fer ou or, avec du charbon</size>", onClick = OpenFurnace };

        public static void OpenFurnace() => Furnace(false);
        /// <summary>La forge ancienne du volcan : la seule assez chaude pour l'acier de lave.</summary>
        public static void OpenAncientForge() => Furnace(true);

        static void Furnace(bool ancient) => ShopUI.Instance?.Open(ancient ? "La forge ancienne" : "Le four", FurnaceEntries(ancient));

        /// <summary>Les lingots à fondre (fer, or ; l'acier de lave seulement à la forge ancienne).</summary>
        public static List<ShopUI.Entry> FurnaceEntries(bool ancient)
        {
            ShopUI.Entry Melt(ItemId result, Cost[] cost) => new ShopUI.Entry
            {
                icon = ItemDatabase.Icon(result),
                label = () => $"<b>{ItemDatabase.Name(result)}</b>   <size=18>(tu en as {P.Inv.Count(result)})</size>\n<size=19>{Arsenal.CostLine(cost)}</size>",
                onClick = () =>
                {
                    if (!P.Inv.Pay(cost)) { P.Toast("Il manque : " + P.Inv.MissingText(cost)); return; }
                    P.Give(result, Jobs.Ingots);
                    Jobs.Forged(cost, result == ItemId.AcierLave ? 5 : 2);
                    AudioManager.Play(Sfx.Build);
                },
            };
            var entries = new List<ShopUI.Entry> { Melt(ItemId.Lingot, IronCost), Melt(ItemId.LingotOr, GoldCost) };
            if (ancient) { entries.Insert(0, Melt(ItemId.AcierLave, LavaCost)); entries.Add(new ShopUI.Entry { icon = ArsenalArt.WeaponIcon(FirstGear + 20), label = () => "<b>Forger l'équipement de lave…</b>", onClick = () => OpenTier(5) }); }
            else entries.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.AcierLave), label = () => "<color=#b8a8c4><b>Acier de lave</b>\n<size=18>Ce four n'est pas assez chaud : il faut la forge ancienne du volcan</size></color>", onClick = () => P.Toast("L'acier de lave ne fond que dans la forge ancienne, au volcan.", 3.5f) });
            return entries;
        }
    }
}
