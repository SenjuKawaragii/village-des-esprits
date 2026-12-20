using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>Les huit runes, dans l'ordre des objets (ItemId.RuneFeu…).</summary>
    public enum Rune { Aucune, Feu, Glace, Foudre, Vie, Vent, Force, Garde, Chance }

    /// <summary>
    /// Améliorer ses armes (+1 à +5) et les enchanter avec des runes, à l'établi ou chez un forgeron.
    /// Le niveau et la rune restent attachés à la sorte d'arme : si on la perd et qu'on la refait, elle garde tout.
    /// Chaque arme a un numéro : 0 à 4 pour les cinq épées, 10 + numéro de dessin pour les autres.
    /// </summary>
    public static class Upgrades
    {
        public const int Max = 5, Slots = 64;

        // ------------------------------------------------------------------ Quelle arme ?

        /// <summary>Le numéro d'une arme (-1 = ce n'est pas une arme qu'on améliore).</summary>
        public static int IndexOf(ItemId id)
        {
            var g = Arsenal.Of(id);
            if (g != null) return 10 + g.index;
            foreach (var b in Blades.All) if (b.item == id) return b.index;
            return -1;
        }

        static int Safe(int i) => i >= 0 && i < Slots ? i : -1;
        public static int Level(int weapon) => Safe(weapon) < 0 ? 0 : Mathf.Clamp(P.S.gearUp[weapon], 0, Max);
        public static Rune On(int weapon) => Safe(weapon) < 0 ? Rune.Aucune : (Rune)Mathf.Clamp(P.S.gearRune[weapon], 0, 8);
        public static Rune OnArmor(int armor) => Safe(armor) < 0 ? Rune.Aucune : (Rune)Mathf.Clamp(P.S.armorRune[armor], 0, 8);

        static int held = -1;
        static ItemId heldItem;
        /// <summary>Le numéro de l'arme en main.</summary>
        public static int Held
        {
            get
            {
                if (P.Inv == null) return -1;
                var item = P.Inv.SelectedItem;
                if (item != heldItem) { heldItem = item; held = IndexOf(item); }
                return held;
            }
        }

        /// <summary>Dégâts en plus : +1, +1, +2, +2, +3, et +1 avec une rune de force.</summary>
        public static int Bonus(int weapon) => (Level(weapon) + 1) / 2 + (On(weapon) == Rune.Force ? 1 : 0);
        /// <summary>Le temps entre deux coups.</summary>
        public static float Pace(int weapon) => (1f - 0.02f * Level(weapon)) * (On(weapon) == Rune.Vent ? 0.88f : 1f);

        /// <summary>« +3 » à ajouter derrière un nom.</summary>
        public static string Suffix(ItemId id)
        {
            int w = IndexOf(id), l = Level(w);
            string s = l > 0 ? $" <color=#{ColorUtility.ToHtmlStringRGB(Glow(l))}>+{l}</color>" : "";
            var r = On(w);
            return r == Rune.Aucune ? s : s + $" <color=#{ColorUtility.ToHtmlStringRGB(Colors[(int)r])}>◆</color>";
        }

        static readonly Color[] Glows = { Color.white, new Color(0.75f, 0.95f, 1f), new Color(0.45f, 0.8f, 1f), new Color(0.75f, 0.55f, 1f), new Color(1f, 0.6f, 0.3f), new Color(1f, 0.86f, 0.35f) };
        public static Color Glow(int level) => Glows[Mathf.Clamp(level, 0, Max)];

        // ------------------------------------------------------------------ Les runes

        public static readonly Color[] Colors = { Color.white, new Color(1f, 0.5f, 0.25f), new Color(0.55f, 0.88f, 1f), new Color(1f, 0.92f, 0.4f), new Color(0.5f, 0.95f, 0.5f), new Color(0.65f, 1f, 0.88f), new Color(1f, 0.4f, 0.45f), new Color(0.65f, 0.72f, 0.95f), new Color(1f, 0.75f, 0.95f) };
        static readonly string[] OnWeapon = { "", "brûle souvent l'ennemi", "ralentit souvent l'ennemi", "un éclair saute parfois vers les autres", "un coup sur huit te rend un peu de vie", "tes coups partent 12 % plus vite", "+1 dégât", "un coup sur dix te protège un instant", "un coup sur dix fait le double" };
        static readonly string[] OnArmour = { "", "qui te touche prend feu", "qui te touche est gelé", "le coup spécial revient 6 % plus vite", "+1 cœur", "tu marches 3 % plus vite", "+1 dégât", "+2 points de défense", "4 % de chance d'éviter un coup" };

        public static ItemId Item(Rune r) => ItemId.RuneFeu + ((int)r - 1);
        static string NameOf(Rune r) => ItemDatabase.Name(Item(r));

        /// <summary>Combien de cette rune sur l'armure portée (deux comptent au maximum).</summary>
        public static int Worn(Rune r)
        {
            int n = 0;
            for (int i = 0; i < 5; i++) { var a = Arsenal.On(i); if (a != null && OnArmor(a.Id) == r) n++; }
            return Mathf.Min(2, n);
        }

        /// <summary>Un ennemi vient d'être touché avec cette arme.</summary>
        public static void OnHit(int weapon, IDamageable foe, int damage)
        {
            var r = On(weapon);
            if (r == Rune.Aucune || foe == null || (foe is Realms.RealmCreature c && !c.IsEnemy)) return;
            switch (r)
            {
                case Rune.Feu: if (Random.value < 0.4f) Blades.Touch(Combat.Power.Feu, foe, false, damage); break;
                case Rune.Glace: if (Random.value < 0.4f) Blades.Touch(Combat.Power.Glace, foe, false, damage); break;
                case Rune.Foudre: if (Random.value < 0.25f) Blades.Touch(Combat.Power.Foudre, foe, true, damage); break;
                case Rune.Vie: if (Random.value < 0.125f) P.Player?.GetComponent<PlayerHealth>()?.Heal(1); break;
                case Rune.Garde: if (Random.value < 0.1f) P.Player?.GetComponent<PlayerHealth>()?.Protect(0.8f); break;
                case Rune.Chance:
                    if (!foe.Alive || Random.value >= 0.1f) break;
                    Sparkles.Burst(Foes.At(foe) + new Vector2(0f, 0.7f), new[] { Colors[8], Color.white }, 10, 5f, 0.4f);
                    foe.TakeHit(damage, P.Player != null ? (Vector2)P.Player.transform.position : Foes.At(foe));
                    break;
            }
        }

        /// <summary>Le joueur vient de prendre un coup : les runes de feu et de glace de l'armure répondent.</summary>
        public static void OnHurt(Vector2 at)
        {
            int fire = Worn(Rune.Feu), ice = Worn(Rune.Glace);
            if (fire + ice == 0) return;
            Weapons.Wave(at + new Vector2(0f, 0.5f), 2.4f, Colors[fire > 0 ? 1 : 2], 0.35f);
            foreach (var d in Foes.Near(at, 2.6f))
            {
                if (fire > 0) (d as IAfflicted)?.Burn(1 + fire);
                if (ice > 0) (d as IAfflicted)?.Chill(1f + ice);
            }
        }

        /// <summary>Donne une rune au hasard. Renvoie son nom.</summary>
        public static string Drop(int n = 1)
        {
            string text = "";
            for (int i = 0; i < n; i++)
            {
                var r = (Rune)Random.Range(1, 9);
                P.Give(Item(r), 1);
                text += (i > 0 ? ", " : "") + NameOf(r).ToLower();
            }
            return text;
        }

        // ------------------------------------------------------------------ L'éclat dans la main

        static float nextSpark;
        /// <summary>L'arme en main brille : plus elle est améliorée, plus elle étincelle.</summary>
        public static void Shine(Vector2 hand)
        {
            int l = Level(Held);
            var r = On(Held);
            if ((l == 0 && r == Rune.Aucune) || Time.time < nextSpark) return;
            nextSpark = Time.time + 0.05f;
            Color a = l > 0 ? Glow(l) : Colors[(int)r], b = r != Rune.Aucune ? Colors[(int)r] : Color.white;
            Sparkles.Burst(hand, new[] { a, b, Color.white }, 2 + l * 2, 1.6f + l * 0.4f, 0.35f + l * 0.05f, -0.5f, 0.06f + l * 0.008f);
        }

        // ------------------------------------------------------------------ Les menus

        static readonly Cost[][] Prices =
        {
            new[] { new Cost(ItemId.Charbon, 4), new Cost(ItemId.Minerai, 4) },
            new[] { new Cost(ItemId.Lingot, 3), new Cost(ItemId.Charbon, 4) },
            new[] { new Cost(ItemId.LingotOr, 3), new Cost(ItemId.AmeYokai, 4) },
            new[] { new Cost(ItemId.Diamant, 2), new Cost(ItemId.LingotOr, 2) },
            new[] { new Cost(ItemId.Diamant, 5), new Cost(ItemId.Cristal, 2) },
        };

        static Cost[] Price(int level)
        {
            var list = (Cost[])Prices[level].Clone();
            for (int i = 0; i < list.Length; i++) list[i].amount = Mathf.Max(1, Mathf.CeilToInt(list[i].amount * Jobs.UpgradePrice));
            return list;
        }

        static Sprite IconOf(ItemId id) { var g = Arsenal.Of(id); return g != null ? ArsenalArt.WeaponIcon(g.index) : ItemDatabase.Icon(id); }

        public static void AddEntries(List<ShopUI.Entry> entries)
        {
            entries.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.LingotOr), label = () => "<b>Améliorer mes armes…</b>\n<size=18>De +1 à +5, avec les minerais de la mine</size>", onClick = OpenWeapons });
            entries.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.RuneFeu), label = () => "<b>Poser des runes…</b>\n<size=18>Enchanter une arme ou une pièce d'armure</size>", onClick = OpenRunes });
        }

        /// <summary>Toutes les armes qu'on possède.</summary>
        static List<ItemId> Mine()
        {
            var list = new List<ItemId>();
            foreach (var b in Blades.All) if (Blades.Owned(b)) list.Add(b.item);
            foreach (var set in new[] { Arsenal.Weapons, Tiers.Weapons, Arsenal.Unique }) foreach (var g in set) if (Arsenal.Owned(g)) list.Add(g.item);
            // l'arme en main d'abord, puis les plus améliorées
            list.Sort((a, b) =>
            {
                int x = (a == P.Inv.SelectedItem ? 100 : 0) + Level(IndexOf(a)), y = (b == P.Inv.SelectedItem ? 100 : 0) + Level(IndexOf(b));
                return x != y ? y.CompareTo(x) : ((int)a).CompareTo((int)b);
            });
            if (list.Count > 17) list.RemoveRange(17, list.Count - 17);
            return list;
        }

        public static void OpenWeapons()
        {
            var entries = WeaponEntries();
            if (entries.Count == 0) { P.Toast("Tu n'as pas encore d'arme à améliorer. Fabrique-en une d'abord !", 3.5f); return; }
            entries.Add(new ShopUI.Entry { label = () => "Retour à l'établi", onClick = () => Workbench.Open(P.Player) });
            ShopUI.Instance?.Open("Améliorer une arme", entries);
        }

        /// <summary>Les armes qu'on possède, à améliorer (vide si on n'en a pas).</summary>
        public static List<ShopUI.Entry> WeaponEntries()
        {
            var mine = Mine();
            var entries = new List<ShopUI.Entry>();
            foreach (var item in mine)
            {
                var id = item;
                int w = IndexOf(id);
                entries.Add(new ShopUI.Entry
                {
                    icon = IconOf(id),
                    label = () =>
                    {
                        int l = Level(w);
                        string name = $"<b>{ItemDatabase.Name(id)}</b>{Suffix(id)}";
                        if (l >= Max) return $"{name}\n<size=18><color=#ffd98a>Au maximum : elle brille comme un soleil</color></size>";
                        if (l >= Jobs.MaxUpgrade) return $"{name}\n<size=18><color=#b8a8c4>+{l + 1} : il faut être forgeron niveau {(l == 3 ? 5 : 10)} (tu es niveau {Jobs.Level(Job.Forge)})</color></size>";
                        return $"{name}   <size=18>vers +{l + 1}{((l + 2) / 2 > (l + 1) / 2 ? ", +1 dégât" : ", plus rapide")}</size>\n<size=18>{Arsenal.CostLine(Price(l))}</size>";
                    },
                    onClick = () => Improve(id),
                });
            }
            return entries;
        }

        static void Improve(ItemId id)
        {
            int w = IndexOf(id), l = Level(w);
            if (w < 0 || l >= Max) return;
            if (l >= Jobs.MaxUpgrade) { P.Toast($"Pour aller plus loin, deviens forgeron niveau {(l == 3 ? 5 : 10)} (Journal, onglet Métiers).", 4f); return; }
            var cost = Price(l);
            if (!P.Inv.Pay(cost)) { P.Toast("Il manque : " + P.Inv.MissingText(cost)); return; }
            P.S.gearUp[w] = l + 1;
            Jobs.Gain(Job.Forge, 6 + 5 * l);
            Skills.AddXp(5 + 5 * l);
            AudioManager.Play(Sfx.Build);
            AudioManager.Play(Sfx.Spirit);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), new[] { Glow(l + 1), Color.white }, 20 + l * 8, 6f, 0.9f);
            P.Toast($"{ItemDatabase.Name(id)} +{l + 1} !" + (l + 1 == Max ? " Elle ne peut pas être plus belle." : ""), 3f);
        }

        public static void OpenRunes()
        {
            var entries = RuneEntries();
            if (entries.Count == 0) { P.Toast("Il te faut une arme, ou une pièce d'armure sur toi.", 3.5f); return; }
            entries.Add(new ShopUI.Entry { label = () => "Retour à l'établi", onClick = () => Workbench.Open(P.Player) });
            ShopUI.Instance?.Open("Poser une rune", entries);
        }

        /// <summary>Les armes et les pièces d'armure portées, où poser une rune (vide s'il n'y en a pas).</summary>
        public static List<ShopUI.Entry> RuneEntries()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var item in Mine())
            {
                var id = item;
                int w = IndexOf(id);
                if (entries.Count >= 11) break;
                entries.Add(new ShopUI.Entry
                {
                    icon = IconOf(id),
                    label = () => $"<b>{ItemDatabase.Name(id)}</b>{Suffix(id)}\n<size=18>{Describe(On(w), OnWeapon)}</size>",
                    onClick = () => PickRune(ItemDatabase.Name(id), OnWeapon, () => On(w), r => P.S.gearRune[w] = (int)r),
                });
            }
            for (int i = 0; i < 5; i++)
            {
                var a = Arsenal.On(i);
                if (a == null) continue;
                entries.Add(new ShopUI.Entry
                {
                    icon = ArsenalArt.ArmorIcon(a.set, a.slot),
                    label = () => $"<b>{a.name}</b>  <size=17>(portée)</size>\n<size=18>{Describe(OnArmor(a.Id), OnArmour)}</size>",
                    onClick = () => PickRune(a.name, OnArmour, () => OnArmor(a.Id), r => P.S.armorRune[a.Id] = (int)r),
                });
            }
            return entries;
        }

        static string Describe(Rune r, string[] texts) => r == Rune.Aucune ? "<color=#b8a8c4>pas de rune</color>" : $"<color=#{ColorUtility.ToHtmlStringRGB(Colors[(int)r])}>{NameOf(r)}</color> : {texts[(int)r]}";

        static void PickRune(string what, string[] texts, System.Func<Rune> get, System.Action<Rune> set)
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 1; i <= 8; i++)
            {
                var r = (Rune)i;
                var item = Item(r);
                entries.Add(new ShopUI.Entry
                {
                    icon = ItemDatabase.Icon(item),
                    label = () => $"{(get() == r ? "✔ " : "")}<b>{NameOf(r)}</b>   <size=18>(tu en as {P.Inv.Count(item)})</size>\n<size=18><color={(P.Inv.Count(item) > 0 || get() == r ? "#ffd98a" : "#a098b0")}>{texts[(int)r]}</color></size>",
                    onClick = () =>
                    {
                        var old = get();
                        if (old == r) { P.Toast("Cette rune y est déjà."); return; }
                        if (!P.Inv.Remove(item, 1)) { P.Toast("Tu n'as pas cette rune. On en gagne dans les donjons, la tour, l'arène, les contrats et les trésors de la mine.", 4f); return; }
                        if (old != Rune.Aucune) P.Give(Item(old), 1); // l'ancienne te revient
                        set(r);
                        Jobs.Gain(Job.Forge, 5);
                        Arsenal.Dress();
                        AudioManager.Play(Sfx.Spirit);
                        if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), new[] { Colors[(int)r], Color.white }, 24, 5f, 0.9f);
                        P.Toast($"{what} : {texts[(int)r]}.", 3.5f);
                    },
                });
            }
            entries.Add(new ShopUI.Entry { label = () => "Retour", onClick = OpenRunes });
            ShopUI.Instance?.Open($"Rune pour : {what}", entries);
        }
    }
}
