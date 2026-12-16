using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;

namespace Village.Plus
{
    public enum Job { Peche, Forge, Mine, Combat, Champs, Bois, Cuisine, Dressage } // toujours ajouter à la fin : la sauvegarde garde les numéros

    /// <summary>
    /// Les huit métiers. On les apprend tous en les faisant : pêcher fait monter la pêche, creuser fait monter la mine…
    /// - Niveau 1 à 20. Chaque niveau donne un petit plus, et les niveaux 5, 10, 15 et 20 un vrai pouvoir.
    /// - On choisit un métier principal (Journal, onglet Métiers) : il monte une fois et demie plus vite.
    /// - Chaque jour, une petite commande par métier : des pièces et de l'expérience.
    /// </summary>
    public static class Jobs
    {
        public const int Count = 8, MaxLevel = 20;

        public class Info
        {
            public string name, how, each, order; // order : « Pêcher {0} poissons »
            public string[] perks;                // niveaux 5, 10, 15, 20
            public int units;                     // la commande du jour
            public ItemId icon;
            public Color color;
        }

        public static readonly Info[] All =
        {
            new Info { name = "Pêcheur", icon = ItemId.Poisson, color = new Color(0.35f, 0.7f, 0.95f), how = "attrape des poissons", each = "plus de temps pour ferrer, et un peu plus de koïs", units = 3, order = "attraper {0} poissons",
                perks = new[] { "une fois sur quatre, deux poissons d'un coup", "les poissons mordent bien plus vite", "ta ligne remonte parfois un trésor", "deux fois plus de koïs dorés" } },
            new Info { name = "Forgeron", icon = ItemId.Lingot, color = new Color(1f, 0.58f, 0.3f), how = "fabrique des objets, des armes et des armures", each = "+2 % de chance de récupérer la moitié des matériaux", units = 2, order = "fabriquer {0} objets",
                perks = new[] { "tu peux améliorer une arme jusqu'à +4", "tu peux améliorer une arme jusqu'à +5", "améliorer une arme coûte un quart de moins", "chaque lingot fondu en donne deux" } },
            new Info { name = "Mineur", icon = ItemId.Minerai, color = new Color(0.72f, 0.66f, 0.85f), how = "creuse dans la mine", each = "ta pioche est 3 % plus forte", units = 15, order = "casser {0} blocs dans la mine",
                perks = new[] { "une fois sur cinq, un minerai de plus", "la roche toute simple cache parfois une gemme", "ton coup de pioche fait tomber la roche d'à côté", "chaque filon donne le double" } },
            new Info { name = "Guerrier", icon = ItemId.EpeeFer, color = new Color(0.95f, 0.38f, 0.38f), how = "bats des yokai et des monstres", each = "tes coups s'enchaînent un peu plus vite", units = 6, order = "vaincre {0} ennemis",
                perks = new[] { "+1 dégât", "+1 cœur", "tes coups partent encore 8 % plus vite", "+1 dégât de plus" } },
            new Info { name = "Fermier", icon = ItemId.Radis, color = new Color(0.55f, 0.82f, 0.35f), how = "récolte tes parcelles", each = "+2 % de chance d'un fruit de plus", units = 4, order = "récolter {0} parcelles",
                perks = new[] { "arroser une parcelle arrose aussi ses voisines", "un fruit de plus à chaque récolte", "tes plantes grandissent parfois de deux jours en une nuit", "deux graines à chaque récolte" } },
            new Info { name = "Bûcheron", icon = ItemId.Bois, color = new Color(0.75f, 0.55f, 0.34f), how = "coupe du bois et casse des rochers", each = "+2,5 % de chance d'en avoir un de plus", units = 8, order = "récolter {0} arbres ou rochers",
                perks = new[] { "une fois sur quatre, un de plus", "les arbres cachent parfois une graine de lune, les rochers un cristal", "toujours un de plus", "encore un de plus" } },
            new Info { name = "Cuisinier", icon = ItemId.Soupe, color = new Color(1f, 0.82f, 0.42f), how = "cuisine à la marmite", each = "+2 % de chance de faire deux plats d'un coup", units = 2, order = "cuisiner {0} plats",
                perks = new[] { "tes plats soignent un tiers de plus", "bien nourri : manger un plat donne +1 dégât pendant une minute", "une fois sur quatre, les ingrédients te restent", "toujours deux plats d'un coup" } },
            new Info { name = "Dresseur", icon = ItemId.Talisman, color = new Color(0.8f, 0.6f, 1f), how = "capture des créatures et bats-toi avec elles", each = "+1 % de chance de capture", units = 1, order = "capturer {0} créature",
                perks = new[] { "un talisman raté te revient une fois sur deux", "tes créatures apprennent un quart plus vite", "tes créatures font +1 dégât", "+15 % de capture, et tes créatures apprennent moitié plus vite" } },
        };

        static readonly string[] Titles = { "Débutant", "Apprenti", "Compagnon", "Maître", "Légende" };
        public static string Title(Job j) => Titles[Mathf.Clamp(Level(j) / 5, 0, 4)];

        // ------------------------------------------------------------------ Niveaux

        /// <summary>Expérience totale pour atteindre ce niveau.</summary>
        static int Needed(int level) => 4 * level * (level - 1);

        public static int Level(Job j)
        {
            int xp = P.S.jobXp[(int)j], l = 1;
            while (l < MaxLevel && xp >= Needed(l + 1)) l++;
            return l;
        }

        static bool Has(Job j, int level) => Level(j) >= level;
        static bool Roll(float chance) => Random.value < chance;

        public static float Progress(Job j) { int l = Level(j); return l >= MaxLevel ? 1f : Mathf.InverseLerp(Needed(l), Needed(l + 1), P.S.jobXp[(int)j]); }
        public static string XpText(Job j) { int l = Level(j); return l >= MaxLevel ? "au maximum" : $"{P.S.jobXp[(int)j] - Needed(l)} / {Needed(l + 1) - Needed(l)}"; }

        /// <summary>Le métier principal (null = pas encore choisi).</summary>
        public static Job? Main => P.S.jobMain > 0 && P.S.jobMain <= Count ? (Job?)(Job)(P.S.jobMain - 1) : null;

        public static void Choose(Job j)
        {
            if (Main == j) return;
            P.S.jobMain = (int)j + 1;
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"Ton métier principal : {All[(int)j].name}. Il monte une fois et demie plus vite !", 4f);
        }

        /// <summary>On vient de travailler. units = ce qui compte pour la commande du jour.</summary>
        public static void Gain(Job j, int xp, int units = 1)
        {
            if (!P.Started || xp <= 0) return;
            AddXp(j, Main == j ? xp + Mathf.Max(1, xp / 2) : xp);
            Today();
            int i = (int)j;
            if (units <= 0 || Delivered(j)) return;
            P.S.orderCount[i] += units;
            if (P.S.orderCount[i] < All[i].units) return;
            P.S.orderMask |= 1 << i;
            int l = Level(j), coins = 40 + 6 * l, bonus = 15 + l;
            P.Inv?.AddCoins(coins);
            AudioManager.Play(Sfx.Coin);
            P.Toast($"Commande du jour livrée ({All[i].name}) : +{coins} pièces, +{bonus} d'expérience !", 4f);
            AddXp(j, bonus);
        }

        static void AddXp(Job j, int xp)
        {
            int i = (int)j, before = Level(j);
            P.S.jobXp[i] += xp;
            int now = Level(j);
            if (now <= before) return;
            P.Inv?.AddCoins(10 * now);
            AudioManager.Play(Sfx.Spirit);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), new[] { All[i].color, Color.white }, 22, 5f, 0.9f);
            string text = $"{All[i].name} niveau {now} ! (+{10 * now} pièces)";
            for (int k = 0; k < 4; k++)
                if (before < 5 * (k + 1) && now >= 5 * (k + 1)) text += $"\n{Titles[k + 1]} : {All[i].perks[k]}.";
            P.Toast(text, now / 5 > before / 5 ? 6f : 3.5f);
            Spirits.KitsuPowers.Apply();
        }

        // ------------------------------------------------------------------ Les commandes du jour

        static void Today()
        {
            if (P.S.orderDay == LifeManager.Day) return;
            P.S.orderDay = LifeManager.Day;
            P.S.orderMask = 0;
            for (int i = 0; i < Count; i++) P.S.orderCount[i] = 0;
        }

        public static bool Delivered(Job j) { Today(); return (P.S.orderMask & (1 << (int)j)) != 0; }
        public static string OrderText(Job j)
        {
            Today();
            var a = All[(int)j];
            return Delivered(j) ? "<color=#8fe08f>Commande du jour livrée ✔</color>"
                : $"<color=#ffd98a>Commande du jour</color> : {string.Format(a.order, a.units)} ({Mathf.Min(P.S.orderCount[(int)j], a.units)}/{a.units}), {40 + 6 * Level(j)} pièces";
        }

        // ------------------------------------------------------------------ Pêcheur

        public static float BiteFactor => Has(Job.Peche, 10) ? 0.55f : 1f;
        public static float StrikeBonus => 0.02f * Level(Job.Peche);
        public static float Koi(float chance) => (chance + 0.004f * Level(Job.Peche)) * (Has(Job.Peche, 20) ? 2f : 1f);

        /// <summary>Un poisson est pris. Renvoie ce qu'il faut ajouter au message.</summary>
        public static string Fished(ItemId fish)
        {
            string text = "";
            if (Has(Job.Peche, 5) && Roll(0.25f)) { P.Give(fish, 1); text += "  Et un deuxième !"; }
            if (Has(Job.Peche, 15) && Roll(0.12f))
            {
                var prize = Roll(0.5f) ? ItemId.Perle : Roll(0.5f) ? ItemId.Cristal : ItemId.MineraiOr;
                P.Give(prize, 1);
                text += $"  Un trésor : {ItemDatabase.Name(prize)} !";
            }
            Gain(Job.Peche, fish == ItemId.Koi ? 14 : 5);
            return text;
        }

        // ------------------------------------------------------------------ Forgeron

        /// <summary>Quelque chose vient d'être fabriqué avec ces matériaux.</summary>
        public static void Forged(Cost[] cost, int xp)
        {
            if (cost != null && Roll(0.02f * Level(Job.Forge)))
            {
                bool any = false;
                foreach (var c in cost) if (c.amount >= 2) { P.Give(c.item, c.amount / 2); any = true; }
                if (any) P.Toast("Bon forgeron : la moitié des matériaux te revient !", 2.5f);
            }
            Gain(Job.Forge, xp);
        }

        public static int Ingots => Has(Job.Forge, 20) ? 2 : 1;
        public static int MaxUpgrade => Has(Job.Forge, 10) ? 5 : Has(Job.Forge, 5) ? 4 : 3;
        public static float UpgradePrice => Has(Job.Forge, 15) ? 0.75f : 1f;

        // ------------------------------------------------------------------ Mineur

        public static float PickPower => 1f + 0.03f * (Level(Job.Mine) - 1);
        public static bool Crumbles => Has(Job.Mine, 15);

        /// <summary>Un bloc vient de céder. Renvoie le nombre de minerais à donner.</summary>
        public static int Mined(int kind, int n)
        {
            if (kind > 0)
            {
                if (Has(Job.Mine, 5) && Roll(0.2f)) n++;
                if (Has(Job.Mine, 20)) n *= 2;
            }
            else if (Has(Job.Mine, 10) && Roll(0.02f))
            {
                var gem = Roll(0.3f) ? ItemId.Diamant : ItemId.Cristal;
                P.Give(gem, 1);
                P.Toast($"Une gemme cachée dans la roche : +1 {ItemDatabase.Name(gem)} !", 2.5f);
            }
            Gain(Job.Mine, kind == 0 ? 1 : kind >= 4 ? 5 : kind + 1);
            return n;
        }

        // ------------------------------------------------------------------ Guerrier

        public static int Damage => (Has(Job.Combat, 5) ? 1 : 0) + (Has(Job.Combat, 20) ? 1 : 0) + (Time.time < fedUntil ? 1 : 0);
        public static int Hearts => Has(Job.Combat, 10) ? 1 : 0;
        public static float SwingFactor => 1f - 0.005f * Level(Job.Combat) - (Has(Job.Combat, 15) ? 0.08f : 0f);

        // ------------------------------------------------------------------ Fermier

        public static bool WatersAround => Has(Job.Champs, 5);
        public static int Seeds => Has(Job.Champs, 20) ? 2 : 1;
        public static float SeedChance => Has(Job.Champs, 20) ? 1f : 0.6f;
        public static bool GrowsTwice => Has(Job.Champs, 15) && Roll(0.25f);
        public static int Harvested()
        {
            int n = (Roll(0.02f * Level(Job.Champs)) ? 1 : 0) + (Has(Job.Champs, 10) ? 1 : 0);
            Gain(Job.Champs, 4);
            return n;
        }

        // ------------------------------------------------------------------ Bûcheron

        public static void Gathered(ItemId drop)
        {
            int l = Level(Job.Bois), n = (Roll(0.025f * l) ? 1 : 0) + (l >= 15 ? 1 : l >= 5 && Roll(0.25f) ? 1 : 0) + (l >= 20 ? 1 : 0);
            if (n > 0) P.Give(drop, n);
            if (l >= 10 && Roll(0.04f))
            {
                var gift = drop == ItemId.Pierre ? ItemId.Cristal : ItemId.GraineLune;
                P.Give(gift, 1);
                P.Toast($"Bon bûcheron : +1 {ItemDatabase.Name(gift)} !", 2.5f);
            }
            Gain(Job.Bois, 2);
        }

        // ------------------------------------------------------------------ Cuisinier

        static float fedUntil;

        public static bool IsDish(ItemId id) => id == ItemId.Soupe || id == ItemId.Ragout || id == ItemId.Sushi || id == ItemId.Onigiri || id == ItemId.Dango;

        /// <summary>Un plat est prêt. Renvoie le nombre de portions.</summary>
        public static int Cooked(Cost[] cost)
        {
            int n = Has(Job.Cuisine, 20) || Roll(0.02f * Level(Job.Cuisine)) ? 2 : 1;
            if (Has(Job.Cuisine, 15) && Roll(0.25f)) foreach (var c in cost) P.Give(c.item, c.amount);
            Gain(Job.Cuisine, 6);
            return n;
        }

        /// <summary>On mange : combien de quarts de cœur reviennent.</summary>
        public static int Eat(ItemId id, int heal)
        {
            if (!IsDish(id)) return heal;
            if (Has(Job.Cuisine, 10)) { fedUntil = Time.time + 60f; P.Toast("Bien nourri : +1 dégât pendant une minute !", 3f); }
            return Has(Job.Cuisine, 5) ? Mathf.CeilToInt(heal * 1.34f) : heal;
        }

        /// <summary>Nouvelle partie ou chargement.</summary>
        public static void Reset() => fedUntil = 0f;

        // ------------------------------------------------------------------ Dresseur

        public static float CaptureBonus => 0.01f * Level(Job.Dressage) + (Has(Job.Dressage, 20) ? 0.15f : 0f);
        public static bool TalismanBack => Has(Job.Dressage, 5) && Roll(0.5f);
        public static int TeamXp(int xp) => Mathf.RoundToInt(xp * (Has(Job.Dressage, 20) ? 1.5f : Has(Job.Dressage, 10) ? 1.25f : 1f));
        public static int CreatureDamage => Has(Job.Dressage, 15) ? 1 : 0;
    }
}
