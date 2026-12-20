using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.Realms;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>Une arme de l'arsenal : une épée, une lance, une hache ou une faux (blade), un arc ou un pistolet (sinon).</summary>
    public class Gear
    {
        public int index;          // le dessin (ArsenalArt)
        public ItemId item;
        public string type, effect, special;
        public int rarity;         // 0 commune, 1 rare, 2 épique, 3 légendaire
        public Cost[] cost;        // null = elle ne se fabrique pas
        public string from;        // où la trouver (quand elle ne se fabrique pas)
        public Blade blade;        // armes de mêlée
        // armes à distance
        public float pace = 0.5f, speed = 13f, range = 8f, spread;
        public int damage, shots = 1;
        public bool pierce, blast;
        public Power power;
        public Color color;
        public string ball;        // couleur du tir (null = une flèche)
    }

    /// <summary>Une pièce d'armure.</summary>
    public class Armor
    {
        public int set, slot;      // vent / cimes / néon ; tête, corps, mains, pieds, cape
        public string name;
        public int defense, damage, hearts;
        public float speed, special;
        public Cost[] cost;
        public int Id => set * 5 + slot;
    }

    /// <summary>
    /// Les 15 armes et les 15 pièces d'armure rares. (L'équipement par matière, du bois au diamant, est dans Plus/Tiers.cs.)
    /// - Les armes se prennent en main, comme les cinq épées. Elles se fabriquent (établi, Genzo, artisans des autres mondes)
    ///   ou tombent des grands ennemis.
    /// - Les armures se portent : 5 emplacements, 3 familles (vent : léger ; cimes : lourd ; néon : technologique).
    ///   Trois pièces de la même famille donnent un bonus, cinq en donnent un deuxième.
    /// </summary>
    public static class Arsenal
    {
        static Cost C(ItemId i, int n) => new Cost(i, n);
        static readonly Color Ice = new Color(0.65f, 0.9f, 1f), Fire = new Color(1f, 0.6f, 0.25f), Volt = new Color(1f, 0.92f, 0.4f), Void = new Color(0.75f, 0.45f, 1f), Wind = new Color(0.6f, 1f, 0.85f);

        public static readonly Gear[] Weapons =
        {
            new Gear { index = 0, item = ItemId.KatanaCimes, type = "Épée", rarity = 1, effect = "ses coups glacent les ennemis", special = "une traversée éclair qui gèle tout",
                cost = new[] { C(ItemId.Lingot, 2), C(ItemId.GlaceEternelle, 4), C(ItemId.Papier, 2) }, blade = new Blade { damage = 1, size = 1.1f, power = Power.Glace, color = Ice } },
            new Gear { index = 1, item = ItemId.SabreNeon, type = "Épée", rarity = 2, effect = "ultra rapide, l'électricité saute d'un ennemi à l'autre", special = "une traversée et une décharge",
                cost = new[] { C(ItemId.Circuit, 5), C(ItemId.CelluleEnergie, 3), C(ItemId.Lingot, 1) }, blade = new Blade { damage = 1, pace = 0.62f, power = Power.Foudre, color = new Color(0.4f, 0.95f, 1f) } },
            new Gear { index = 2, item = ItemId.LameVide, type = "Épée", rarity = 3, effect = "le 3e coup lance une déchirure qui traverse tout", special = "trois déchirures en éventail",
                from = "butin de Gashadokuro, le squelette géant (donjon)", blade = new Blade { damage = 3, size = 1.3f, pace = 1.1f, power = Power.Vide, color = Void } },

            new Gear { index = 3, item = ItemId.LanceBambou, type = "Lance", rarity = 0, effect = "longue portée : on touche de loin", special = "une charge, lance en avant",
                cost = new[] { C(ItemId.Planche, 4), C(ItemId.Pierre, 6) }, blade = new Blade { reach = 1.1f, kind = WeaponKind.Lance, size = 0.9f, color = Color.white } },
            new Gear { index = 4, item = ItemId.NaginataVent, type = "Lance", rarity = 1, effect = "longue et large, le 3e coup lance une bourrasque", special = "une charge portée par le vent",
                cost = new[] { C(ItemId.Planche, 5), C(ItemId.Lingot, 2), C(ItemId.FerCeleste, 2) }, blade = new Blade { damage = 1, reach = 1.1f, kind = WeaponKind.Lance, size = 1.15f, power = Power.Vent, color = Wind } },
            new Gear { index = 5, item = ItemId.LanceDragon, type = "Lance", rarity = 3, effect = "tout ce qu'elle touche brûle longtemps", special = "une charge qui laisse une traînée de feu",
                from = "butin de Ryūzan, le dragon yokai", blade = new Blade { damage = 3, reach = 1.2f, kind = WeaponKind.Lance, size = 1.1f, pace = 1.1f, power = Power.Feu, color = Fire } },

            new Gear { index = 6, item = ItemId.HacheGuerre, type = "Hache", rarity = 0, effect = "lente, mais chaque coup repousse", special = "elle fend le sol",
                cost = new[] { C(ItemId.Lingot, 2), C(ItemId.Planche, 3) }, blade = new Blade { damage = 2, pace = 1.5f, size = 1.1f, kind = WeaponKind.Hache, color = new Color(0.9f, 0.9f, 1f) } },
            new Gear { index = 7, item = ItemId.HacheGlace, type = "Hache", rarity = 1, effect = "gros coups glacés", special = "elle fend le sol et gèle les alentours",
                cost = new[] { C(ItemId.Lingot, 2), C(ItemId.GlaceEternelle, 6), C(ItemId.Fourrure, 2) }, blade = new Blade { damage = 3, pace = 1.5f, size = 1.2f, kind = WeaponKind.Hache, power = Power.Glace, color = Ice } },
            new Gear { index = 8, item = ItemId.HacheTonnerre, type = "Hache", rarity = 3, effect = "chaque coup fait tomber la foudre", special = "un orage au sol",
                from = "butin de Titan-9, l'oni de fer (Néo-Kaze)", blade = new Blade { damage = 4, pace = 1.5f, size = 1.3f, kind = WeaponKind.Hache, power = Power.Foudre, color = Volt } },

            new Gear { index = 9, item = ItemId.FauxMoissons, type = "Faux", rarity = 1, effect = "touche tout autour de toi, et te soigne parfois", special = "un grand tourbillon qui soigne",
                cost = new[] { C(ItemId.Lingot, 2), C(ItemId.Planche, 4), C(ItemId.FleurDeLune, 2) }, blade = new Blade { pace = 1.25f, kind = WeaponKind.Faux, power = Power.Vol, color = new Color(0.8f, 1f, 0.7f) } },
            new Gear { index = 10, item = ItemId.FauxOmbre, type = "Faux", rarity = 3, effect = "achève les ennemis affaiblis, et te soigne", special = "un tourbillon d'ombre",
                cost = new[] { C(ItemId.EclatPortail, 10), C(ItemId.AmeYokai, 15), C(ItemId.Lingot, 4), C(ItemId.Cristal, 3) }, blade = new Blade { damage = 2, pace = 1.2f, size = 1.15f, kind = WeaponKind.Faux, power = Power.Ombre, color = new Color(0.85f, 0.55f, 1f) } },

            new Gear { index = 11, item = ItemId.ArcGivre, type = "Arc", rarity = 1, effect = "ses flèches ralentissent", special = "cinq flèches de glace", pace = 0.55f, damage = 1, power = Power.Glace, color = Ice,
                cost = new[] { C(ItemId.Planche, 4), C(ItemId.GlaceEternelle, 5), C(ItemId.Fourrure, 1) } },
            new Gear { index = 12, item = ItemId.ArcSolaire, type = "Arc", rarity = 2, effect = "trois flèches de feu à la fois", special = "une pluie de huit flèches", pace = 0.7f, damage = 1, shots = 3, spread = 12f, power = Power.Feu, color = Fire,
                cost = new[] { C(ItemId.FerCeleste, 5), C(ItemId.Cristal, 2), C(ItemId.Planche, 6), C(ItemId.AmeYokai, 6) } },
            new Gear { index = 13, item = ItemId.PistoletImpulsion, type = "Pistolet", rarity = 1, effect = "tire très vite", special = "une rafale en cercle", pace = 0.2f, speed = 18f, range = 7f, power = Power.Aucun, color = new Color(0.4f, 0.95f, 1f), ball = "4ae8f0",
                cost = new[] { C(ItemId.Circuit, 4), C(ItemId.CelluleEnergie, 2), C(ItemId.Lingot, 2) } },
            new Gear { index = 14, item = ItemId.CanonPlasma, type = "Canon", rarity = 2, effect = "lent, mais son tir explose", special = "trois tirs explosifs", pace = 1.05f, speed = 10f, range = 8f, damage = 3, blast = true, power = Power.Foudre, color = new Color(1f, 0.45f, 0.85f), ball = "ff5ac8",
                cost = new[] { C(ItemId.Circuit, 8), C(ItemId.CelluleEnergie, 6), C(ItemId.Lingot, 4), C(ItemId.EclatPortail, 2) } },
        };

        /// <summary>Les armes qu'on ne gagne qu'à un seul endroit.</summary>
        public static readonly Gear[] Unique =
        {
            new Gear { index = 39, item = ItemId.LameAurore, type = "Épée", rarity = 3, effect = "la plus belle lame du monde : rapide, large, et le 3e coup déchire l'air", special = "trois déchirures de lumière",
                from = "tout en haut de la tour sans fin (étage 50)", blade = new Blade { damage = 6, size = 1.4f, pace = 0.8f, power = Power.Vide, color = new Color(1f, 0.8f, 0.95f) } },
        };

        static Arsenal()
        {
            foreach (var list in new[] { Weapons, Tiers.Weapons, Unique }) foreach (var g in list)
                if (g.blade != null) { g.blade.index = 10 + g.index; g.blade.item = g.item; g.blade.gear = g; g.blade.effect = g.effect; g.blade.special = g.special; g.power = g.blade.power; g.color = g.blade.color; }
        }

        public static readonly string[] RarityNames = { "commune", "rare", "épique", "légendaire" };
        public static readonly string[] RarityHex = { "d8d4e0", "8ac8ff", "d79aff", "ffcf5a" };
        static string Tag(int r) => $"<color=#{RarityHex[r]}>{RarityNames[r]}</color>";

        public static Gear Of(ItemId id)
        {
            if (id == ItemId.LameAurore) return Unique[0];
            if (id >= ItemId.EpeeBois && id <= ItemId.ArcLave) return Tiers.Weapons[id - ItemId.EpeeBois];
            if (id < ItemId.KatanaCimes || id > ItemId.CanonPlasma) return null;
            foreach (var g in Weapons) if (g.item == id) return g;
            return null;
        }
        public static bool IsShooter(ItemId id) { var g = Of(id); return g != null && g.blade == null; }
        public static bool Owned(Gear g) => P.Inv != null && (P.Inv.Count(g.item) > 0 || LifeStorage.Count(g.item) > 0);

        // ------------------------------------------------------------------ Les tirs

        static Sprite Shot(Gear g) => g.ball != null ? PlusArt.Ball(g.ball, g.blast ? 10 : 6) : PlusArt.Arrow();

        static void Fire1(Gear g, Vector2 from, Vector2 dir, int damage, bool pierce)
        {
            Projectile pr = null;
            pr = Projectile.Shoot(Shot(g), from, dir, g.speed, g.range, g.blast ? 0 : damage, pierce || g.pierce, g.blast ? 0.4f : 0.3f, c =>
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || !d.Alive) return false;
                if (g.blast)
                {
                    Vector2 at = pr.transform.position;
                    Village.Plus.Weapons.Wave(at, 1.7f, g.color, 0.35f);
                    Sparkles.Burst(at, new[] { g.color, Color.white }, 18, 6f, 0.5f, 0f);
                    foreach (var foe in Foes.Near(at, 1.7f)) Upgrades.OnHit(10 + g.index, foe, damage);
                    Village.Plus.Weapons.HitAround(at, 1.7f, damage, true);
                    CombatFx.Shake(0.14f);
                    return true;
                }
                Blades.Touch(g.power, d, false, damage);
                Upgrades.OnHit(10 + g.index, d, damage);
                return false;
            });
            var sr = pr.GetComponent<SpriteRenderer>();
            if (sr != null && g.ball == null) sr.color = Color.Lerp(Color.white, g.color, 0.6f);
        }

        /// <summary>Tire avec un arc ou un pistolet. Renvoie le temps avant le prochain tir.</summary>
        public static float Shoot(Gear g, PlayerInteractor p, Vector2 from, Vector2 dir, int damage)
        {
            p.GetComponent<PlayerCombat>()?.ShowHeld(ArsenalArt.WeaponHeld(g.index), dir, g.ball != null);
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            for (int i = 0; i < g.shots; i++)
                Fire1(g, from + dir * 0.35f, Quaternion.Euler(0f, 0f, (i - (g.shots - 1) / 2f) * g.spread) * dir, damage + g.damage, false);
            if (g.ball != null)
            {
                Sparkles.Burst(from + dir * 0.8f, new[] { g.color, Color.white }, 4, 3f, 0.2f, 0f, 0.08f);
                if (g.blast) { p.Motor.Knockback(-dir * 5f, 0.08f); CombatFx.Shake(0.08f); }
            }
            return g.pace;
        }

        public static void Special(Gear g, PlayerInteractor p, Vector2 me, Vector2 dir, int damage)
        {
            var health = p.GetComponent<PlayerHealth>();
            health?.Protect(0.4f);
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            Vector2 feet = p.transform.position;
            if (g.blade == null)
            {
                int n = g.index == 11 ? 5 : g.index == 12 ? 8 : g.index == 13 ? 12 : 3;
                float step = g.index == 13 ? 30f : g.index == 14 ? 22f : 11f;
                for (int i = 0; i < n; i++) Fire1(g, me, Quaternion.Euler(0f, 0f, (i - (n - 1) / 2f) * step) * dir, damage + g.damage + 1, true);
                CombatFx.Shake(0.15f);
                return;
            }
            damage += g.blade.damage;
            void Element(Vector2 at, float radius)
            {
                foreach (var d in Foes.Near(at, radius)) Blades.Touch(g.power, d, true, damage);
            }
            switch (g.blade.kind)
            {
                case WeaponKind.Lance: // une charge
                    p.Motor.Knockback(dir * 22f, 0.2f);
                    CombatFx.Ghosts(p.GetComponent<CharacterVisual>()?.target);
                    p.GetComponent<PlayerCombat>()?.ShowHeld(ArsenalArt.WeaponHeld(g.index), dir, false);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 at = feet + dir * (0.8f + i * 1.1f) + new Vector2(0f, 0.3f);
                        Village.Plus.Weapons.Wave(at, 0.9f, g.color, 0.25f + i * 0.08f);
                        Sparkles.Burst(at, new[] { g.color, Color.white }, 6, 3f, 0.4f, -1f);
                    }
                    Projectile.Shoot(g.power == Power.Vent ? PlusArt.Wind() : CombatFx.Crescent(), me, dir, 20f, 4.6f, damage + 2, true, 0.8f, c => { var d = c.GetComponentInParent<IDamageable>(); if (d != null && d.Alive) Blades.Touch(g.power, d, true, damage); return false; });
                    break;
                case WeaponKind.Hache: // elle fend le sol
                    Vector2 hit = feet + dir * 1.5f;
                    Village.Plus.Weapons.Wave(hit, 2.8f, g.color, 0.45f);
                    Sparkles.Burst(hit, Sparkles.Dust, 26, 7f, 0.7f, 6f);
                    Village.Plus.Weapons.HitAround(hit, 2.8f, damage + 2, true);
                    Element(hit, 3f);
                    CombatFx.Shake(0.28f);
                    AudioManager.Play(Sfx.Drum);
                    break;
                case WeaponKind.Faux: // un tourbillon
                    for (int i = 0; i < 4; i++) CombatFx.Slash(p.transform, Quaternion.Euler(0f, 0f, i * 90f) * dir, 2.2f, g.color, i % 2 == 0 ? 1 : -1);
                    Village.Plus.Weapons.Wave(me, 3.2f, g.color, 0.4f);
                    int touched = Village.Plus.Weapons.HitAround(me, 3.2f, damage + 2, true);
                    Element(me, 3.2f);
                    if (touched > 0) health?.Heal(Mathf.Min(6, touched * 2));
                    CombatFx.Shake(0.18f);
                    break;
                default: // épée : on traverse les ennemis
                    p.Motor.Knockback(dir * 18f, 0.16f);
                    CombatFx.Ghosts(p.GetComponent<CharacterVisual>()?.target);
                    if (g.power == Power.Vide)
                        foreach (float a in new[] { -24f, 0f, 24f }) Tear(me, Quaternion.Euler(0f, 0f, a) * dir, damage + 2);
                    else
                    {
                        Projectile.Shoot(g.power == Power.Glace ? PlusArt.Ice() : PlusArt.Wind(), me, dir, 18f, 5f, damage + 2, true, 0.7f);
                        Element(feet + dir * 1.5f, 3f);
                    }
                    break;
            }
        }

        /// <summary>La déchirure de la Lame du vide.</summary>
        public static void Tear(Vector2 from, Vector2 dir, int damage)
        {
            var sr = Projectile.Shoot(CombatFx.Crescent(), from, dir, 12f, 7f, damage, true, 0.8f).GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = Void;
        }

        // ------------------------------------------------------------------ Les armures

        public static readonly string[] SetNames = { "Vent", "Cimes", "Néon", "Bois", "Pierre", "Fer", "Or", "Diamant", "Lave", "Fourrure", "Soie", "Braise", "Marée", "Orage", "Givre" };
        public static readonly string[] SetKinds = { "légère", "lourde", "technologique", "de départ", "solide", "de soldat", "de riche", "presque parfaite", "du volcan", "contre le froid", "contre la chaleur", "du feu", "de l'eau", "de la foudre", "de la glace" };
        public static readonly string[] Slots = { "Tête", "Corps", "Mains", "Pieds", "Cape" };
        public static readonly Color[] SetColors = { new Color(0.45f, 0.9f, 0.8f), new Color(0.7f, 0.8f, 1f), new Color(1f, 0.5f, 0.85f), Tiers.Colors[0], Tiers.Colors[1], Tiers.Colors[2], Tiers.Colors[3], Tiers.Colors[4], Tiers.Colors[5], new Color(0.9f, 0.55f, 0.35f), new Color(0.55f, 0.85f, 1f), new Color(1f, 0.45f, 0.25f), new Color(0.3f, 0.6f, 1f), new Color(1f, 0.9f, 0.35f), new Color(0.75f, 0.95f, 1f) };
        public static readonly string[] Bonus3 = { "l'esquive revient plus vite", "chaque coup reçu fait un quart de cœur de moins", "12 % de coups critiques (dégâts doublés)", "tu marches 4 % plus vite", "2 points de défense de plus", "3 points de défense de plus", "les monstres des autres mondes donnent deux fois plus de pièces", "+1 dégât", "+2 dégâts", "le froid monte plus de deux fois moins vite (chaque pièce aide)", "la chaleur monte plus de deux fois moins vite (chaque pièce aide)", "les ennemis de feu te font un quart de cœur de moins", "les ennemis d'eau te font un quart de cœur de moins", "les ennemis de foudre te font un quart de cœur de moins", "les ennemis de glace te font un quart de cœur de moins" };
        public static readonly string[] Bonus5 = { "15 % de chance d'éviter un coup", "un quart de cœur revient toutes les 10 secondes", "+1 dégât, et le coup spécial revient 20 % plus vite", "un cœur de plus", "un cœur de plus", "+1 dégât", "le coup spécial revient 20 % plus vite", "deux cœurs de plus, et 10 % de chance d'éviter un coup", "trois cœurs de plus, et la lave ne te brûle plus", "tu n'as plus jamais froid", "tu n'as plus jamais trop chaud", "ton sabre prend le feu (s'il n'a pas d'élément), et +1 dégât", "ton sabre prend l'eau (s'il n'a pas d'élément), et +1 dégât", "ton sabre prend la foudre (s'il n'a pas d'élément), et +1 dégât", "ton sabre prend la glace (s'il n'a pas d'élément), et +1 dégât" };

        static readonly Armor[] Rare =
        {
            new Armor { set = 0, slot = 0, name = "Bandeau du vent", defense = 1, speed = 0.03f, cost = new[] { C(ItemId.Papier, 4), C(ItemId.AmeYokai, 2) } },
            new Armor { set = 0, slot = 1, name = "Tunique du vent", defense = 2, speed = 0.03f, cost = new[] { C(ItemId.Papier, 8), C(ItemId.AmeYokai, 4), C(ItemId.FleurDeLune, 1) } },
            new Armor { set = 0, slot = 2, name = "Mitaines du vent", speed = 0.02f, special = 0.05f, cost = new[] { C(ItemId.Papier, 4), C(ItemId.AmeYokai, 3) } },
            new Armor { set = 0, slot = 3, name = "Sandales du vent", defense = 1, speed = 0.06f, cost = new[] { C(ItemId.Planche, 3), C(ItemId.AmeYokai, 3) } },
            new Armor { set = 0, slot = 4, name = "Cape du vent", speed = 0.04f, special = 0.05f, cost = new[] { C(ItemId.Papier, 6), C(ItemId.AmeYokai, 4) } },

            new Armor { set = 1, slot = 0, name = "Casque des cimes", defense = 3, speed = -0.01f, cost = new[] { C(ItemId.FerCeleste, 3), C(ItemId.Lingot, 2) } },
            new Armor { set = 1, slot = 1, name = "Cuirasse des cimes", defense = 5, speed = -0.03f, hearts = 1, cost = new[] { C(ItemId.FerCeleste, 5), C(ItemId.Lingot, 3), C(ItemId.Fourrure, 2) } },
            new Armor { set = 1, slot = 2, name = "Gantelets des cimes", defense = 2, damage = 1, cost = new[] { C(ItemId.FerCeleste, 3), C(ItemId.GlaceEternelle, 3) } },
            new Armor { set = 1, slot = 3, name = "Bottes des cimes", defense = 2, speed = -0.01f, cost = new[] { C(ItemId.FerCeleste, 2), C(ItemId.Fourrure, 3) } },
            new Armor { set = 1, slot = 4, name = "Manteau des cimes", defense = 2, hearts = 1, cost = new[] { C(ItemId.Fourrure, 6), C(ItemId.GlaceEternelle, 2) } },

            new Armor { set = 2, slot = 0, name = "Visière néon", defense = 2, special = 0.1f, cost = new[] { C(ItemId.Circuit, 4), C(ItemId.CelluleEnergie, 1) } },
            new Armor { set = 2, slot = 1, name = "Combinaison néon", defense = 3, speed = 0.02f, special = 0.05f, hearts = 1, cost = new[] { C(ItemId.Circuit, 6), C(ItemId.CelluleEnergie, 3), C(ItemId.Lingot, 2) } },
            new Armor { set = 2, slot = 2, name = "Gants néon", defense = 1, damage = 1, special = 0.05f, cost = new[] { C(ItemId.Circuit, 4), C(ItemId.CelluleEnergie, 2) } },
            new Armor { set = 2, slot = 3, name = "Bottes néon", defense = 1, speed = 0.05f, cost = new[] { C(ItemId.Circuit, 3), C(ItemId.CelluleEnergie, 2) } },
            new Armor { set = 2, slot = 4, name = "Cape holographique", defense = 1, speed = 0.02f, special = 0.1f, cost = new[] { C(ItemId.Circuit, 5), C(ItemId.EclatPortail, 2) } },
        };

        /// <summary>Toutes les pièces, rangées par numéro (famille x 5 + emplacement).</summary>
        /// <summary>Les armures du climat (après celles par matière, pour garder les numéros de la sauvegarde) : chaque pièce portée
        /// fait monter le froid (fourrure) ou la chaleur (soie) 20 % moins vite ; les cinq pièces protègent complètement (voir Decor/BiomeLife).</summary>
        public const int WarmSet = Tiers.FirstSet + Tiers.Count, CoolSet = WarmSet + 1;

        static readonly Armor[] Climate =
        {
            new Armor { set = WarmSet, slot = 0, name = "Bonnet fourré", defense = 1, cost = new[] { C(ItemId.Fourrure, 2), C(ItemId.Papier, 2) } },
            new Armor { set = WarmSet, slot = 1, name = "Manteau fourré", defense = 2, cost = new[] { C(ItemId.Fourrure, 4), C(ItemId.Planche, 2), C(ItemId.PierreFeu, 1) } },
            new Armor { set = WarmSet, slot = 2, name = "Moufles fourrées", defense = 1, cost = new[] { C(ItemId.Fourrure, 2), C(ItemId.Papier, 1) } },
            new Armor { set = WarmSet, slot = 3, name = "Bottes fourrées", defense = 1, cost = new[] { C(ItemId.Fourrure, 2), C(ItemId.Planche, 1) } },
            new Armor { set = WarmSet, slot = 4, name = "Cape de laine", defense = 1, cost = new[] { C(ItemId.Fourrure, 3), C(ItemId.Papier, 2) } },

            new Armor { set = CoolSet, slot = 0, name = "Chapeau de paille", defense = 1, cost = new[] { C(ItemId.Papier, 3), C(ItemId.Planche, 1) } },
            new Armor { set = CoolSet, slot = 1, name = "Kimono de soie fraîche", defense = 2, cost = new[] { C(ItemId.Papier, 6), C(ItemId.GlaceEternelle, 2), C(ItemId.Perle, 1) } },
            new Armor { set = CoolSet, slot = 2, name = "Gants de soie", defense = 1, cost = new[] { C(ItemId.Papier, 3), C(ItemId.GlaceEternelle, 1) } },
            new Armor { set = CoolSet, slot = 3, name = "Sandales fraîches", defense = 1, cost = new[] { C(ItemId.Planche, 2), C(ItemId.Papier, 2) } },
            new Armor { set = CoolSet, slot = 4, name = "Voile de soie", defense = 1, cost = new[] { C(ItemId.Papier, 4), C(ItemId.Corail, 1) } },
        };

        /// <summary>Les armures des éléments (après celles du climat) : feu, eau, foudre, glace (voir Elements).
        /// 3 pièces : les ennemis de cet élément font moins mal ; 5 pièces : le sabre prend l'élément, +1 dégât.</summary>
        public const int ElementSet = CoolSet + 1;
        public static int SetOf(Element e) => ElementSet + (int)e - 1;

        static Armor[] MakeElemental()
        {
            string[][] names =
            {
                new[] { "Kabuto de braise", "Cuirasse de braise", "Gantelets de braise", "Jambières de braise", "Cape de braise" },
                new[] { "Coiffe des marées", "Plastron des marées", "Gants des marées", "Bottes des marées", "Voile des marées" },
                new[] { "Casque d'orage", "Armure d'orage", "Gants d'orage", "Bottes d'orage", "Cape d'orage" },
                new[] { "Heaume de givre", "Cuirasse de givre", "Gants de givre", "Bottes de givre", "Manteau de givre" },
            };
            ItemId[] main = { ItemId.PierreFeu, ItemId.Corail, ItemId.CelluleEnergie, ItemId.GlaceEternelle };
            ItemId[] second = { ItemId.Lingot, ItemId.Perle, ItemId.Circuit, ItemId.Fourrure };
            int[] defense = { 2, 3, 1, 1, 1 }, many = { 2, 4, 2, 2, 3 };
            var list = new Armor[20];
            for (int e = 0; e < 4; e++)
                for (int s = 0; s < 5; s++)
                    list[e * 5 + s] = new Armor
                    {
                        set = ElementSet + e, slot = s, name = names[e][s], defense = defense[s], hearts = s == 1 ? 1 : 0,
                        cost = new[] { C(main[e], many[s]), C(second[e], s == 1 ? 2 : 1), C(ItemId.AmeYokai, 2 + s % 2) },
                    };
            return list;
        }
        static readonly Armor[] Elemental = MakeElemental();

        public static readonly Armor[] Armors = Join(Join(Join(Rare, Tiers.Armors), Climate), Elemental);

        /// <summary>L'élément de l'armure des éléments complète (Aucun s'il n'y en a pas).</summary>
        public static Element FullElement { get { for (int e = 1; e <= 4; e++) if (Pieces(SetOf((Element)e)) >= 5) return (Element)e; return Element.Aucun; } }

        /// <summary>Combien le froid (ou la chaleur) monte moins vite grâce à l'armure : 1 = rien, 0 = plus du tout.</summary>
        public static float ClimateFactor(bool cold) => Mathf.Max(0f, 1f - 0.2f * Pieces(cold ? WarmSet : CoolSet));
        static Armor[] Join(Armor[] a, Armor[] b) { var all = new Armor[a.Length + b.Length]; a.CopyTo(all, 0); b.CopyTo(all, a.Length); return all; }

        public static bool Has(Armor a) => P.S.armors.Contains(a.Id);
        public static bool Worn(Armor a) => P.S.armorOn[a.slot] == a.Id + 1;
        /// <summary>La pièce portée à cet emplacement (null = rien).</summary>
        public static Armor On(int slot) { int v = P.S.armorOn[slot]; return v > 0 && v <= Armors.Length ? Armors[v - 1] : null; }
        public static int Pieces(int set) { int n = 0; for (int i = 0; i < 5; i++) { var a = On(i); if (a != null && a.set == set) n++; } return n; }

        static float Sum(System.Func<Armor, float> f) { float t = 0f; for (int i = 0; i < 5; i++) { var a = On(i); if (a != null) t += f(a); } return t; }
        public static int Defense => Mathf.RoundToInt(Sum(a => a.defense)) + (Pieces(4) >= 3 ? 2 : 0) + (Pieces(5) >= 3 ? 3 : 0) + 2 * Upgrades.Worn(Rune.Garde);
        public static int Hearts => Mathf.RoundToInt(Sum(a => a.hearts)) + (Pieces(3) >= 5 || Pieces(4) >= 5 ? 1 : 0) + (Pieces(7) >= 5 ? 2 : 0) + (Pieces(8) >= 5 ? 3 : 0);
        public static int Damage => Mathf.RoundToInt(Sum(a => a.damage)) + (Pieces(2) >= 5 || Pieces(5) >= 5 || Pieces(7) >= 3 ? 1 : 0) + (Pieces(8) >= 3 ? 2 : 0) + (FullElement != Element.Aucun ? 1 : 0);
        public static float Speed => Sum(a => a.speed) + (Pieces(3) >= 3 ? 0.04f : 0f);
        /// <summary>Le coup spécial revient plus vite (0 à 0,5).</summary>
        public static float Haste => Mathf.Min(0.5f, Sum(a => a.special) + (Pieces(2) >= 5 || Pieces(6) >= 5 ? 0.2f : 0f) + 0.06f * Upgrades.Worn(Rune.Foudre));
        public static float DashFactor => Pieces(0) >= 3 ? 0.7f : 1f;
        public static bool Critical => Pieces(2) >= 3 && Random.value < 0.12f;
        public static bool Dodges => (Pieces(0) >= 5 && Random.value < 0.15f) || (Pieces(7) >= 5 && Random.value < 0.1f) || Random.value < 0.04f * Upgrades.Worn(Rune.Chance);
        /// <summary>Armure de lave complète : la lave ne brûle plus.</summary>
        public static bool LavaProof => Pieces(8) >= 5;
        /// <summary>Armure d'or : les monstres des autres mondes donnent plus de pièces.</summary>
        public static int CoinFactor => Pieces(6) >= 3 ? 2 : 1;

        /// <summary>Ce que l'armure retire d'un coup, en quarts de cœur (6 points de défense = 1 quart, le reste au hasard).</summary>
        public static int Absorb()
        {
            float d = Defense / 6f;
            int n = Mathf.FloorToInt(d);
            if (Random.value < d - n) n++;
            return n + (Pieces(1) >= 3 ? 1 : 0);
        }

        static float nextHeal;
        /// <summary>Armure des cimes complète : les cœurs reviennent doucement.</summary>
        public static void Tick()
        {
            if (Time.time < nextHeal || P.Player == null || Pieces(1) < 5) return;
            nextHeal = Time.time + 10f;
            var h = P.Player.GetComponent<PlayerHealth>();
            if (h != null && !h.IsFull && h.Quarters > 0) h.Heal(1);
        }

        public static void Toggle(Armor a)
        {
            if (!Has(a)) return;
            P.S.armorOn[a.slot] = Worn(a) ? 0 : a.Id + 1;
            AudioManager.Play(Sfx.Build);
            Dress();
        }

        /// <summary>Met à jour l'apparence et les bonus.</summary>
        public static void Dress()
        {
            if (P.Player == null) return;
            int Set(int slot) { var a = On(slot); return a != null ? a.set : -1; }
            P.Player.GetComponent<CharacterVisual>()?.SetArmor(Set(0), Set(1), Set(4));
            Spirits.KitsuPowers.Apply();
        }

        /// <summary>Donne une pièce d'armure, et la met si l'emplacement est vide. Faux si on l'avait déjà.</summary>
        public static bool GiveArmor(int id)
        {
            var a = Armors[Mathf.Clamp(id, 0, Armors.Length - 1)];
            if (Has(a)) return false;
            P.S.armors.Add(a.Id);
            if (On(a.slot) == null) P.S.armorOn[a.slot] = a.Id + 1;
            Dress();
            return true;
        }

        /// <summary>Une pièce qu'on n'a pas encore, au hasard dans une famille (-1 = plus rien à donner).</summary>
        public static int Missing(int set)
        {
            var left = new List<int>();
            foreach (var a in Armors) if (a.set == set && !Has(a)) left.Add(a.Id);
            return left.Count == 0 ? -1 : left[Random.Range(0, left.Count)];
        }

        public static string StatsOf(Armor a)
        {
            var parts = new List<string>();
            if (a.defense > 0) parts.Add($"défense {a.defense}");
            if (a.hearts > 0) parts.Add($"+{a.hearts} cœur");
            if (a.damage > 0) parts.Add($"+{a.damage} dégât");
            if (a.speed != 0f) parts.Add($"vitesse {(a.speed > 0f ? "+" : "−")}{Mathf.RoundToInt(Mathf.Abs(a.speed) * 100f)} %");
            if (a.special > 0f) parts.Add($"coup spécial +{Mathf.RoundToInt(a.special * 100f)} %");
            if (a.set == WarmSet) parts.Add("tient chaud");
            if (a.set == CoolSet) parts.Add("tient frais");
            return string.Join(", ", parts);
        }

        // ------------------------------------------------------------------ Les menus de fabrication

        public static string CostLine(Cost[] cost) => $"<color={(string.IsNullOrEmpty(P.Inv.MissingText(cost)) ? "#a8e89a" : "#ffb09a")}>{StoryWorld.CostText(cost)}</color>";

        public static void AddEntries(List<ShopUI.Entry> entries)
        {
            entries.Add(Tiers.Entry());
            Upgrades.AddEntries(entries);
            entries.Add(new ShopUI.Entry { icon = ArsenalArt.WeaponIcon(6), label = () => "Armes spéciales…", onClick = OpenWeapons });
            entries.Add(new ShopUI.Entry { icon = ArsenalArt.ArmorIcon(1, 0), label = () => "Armures spéciales…", onClick = OpenArmors });
            entries.Add(new ShopUI.Entry { icon = ArsenalArt.ArmorIcon(WarmSet, 1), label = () => "Armures du climat…\n<size=18>Fourrure contre le froid, soie contre la chaleur</size>", onClick = OpenClimate });
            entries.Add(new ShopUI.Entry { icon = ArsenalArt.ArmorIcon(ElementSet, 1), label = () => "Armures des éléments…\n<size=18>Feu, eau, foudre, glace : cinq pièces donnent l'élément au sabre</size>", onClick = OpenElements });
        }

        /// <summary>Les armes de l'arsenal, prêtes pour une fenêtre.</summary>
        public static List<ShopUI.Entry> WeaponEntries()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var g in Weapons) entries.Add(WeaponEntry(g));
            return entries;
        }

        /// <summary>Les armures : 0 = spéciales, 1 = climat, 2 = éléments.</summary>
        public static List<ShopUI.Entry> ArmorEntries(int kind)
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var a in kind == 1 ? Climate : kind == 2 ? Elemental : Rare) entries.Add(ArmorEntry(a));
            return entries;
        }

        public static void OpenElements()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var a in Elemental) entries.Add(ArmorEntry(a));
            ShopUI.Instance?.Open("Armures des éléments : 3 pièces protègent, 5 donnent l'élément au sabre", entries);
        }

        public static void OpenClimate()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var a in Climate) entries.Add(ArmorEntry(a));
            ShopUI.Instance?.Open("Armures du climat : chaque pièce aide, les cinq protègent tout", entries);
        }

        public static void OpenWeapons()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var g in Weapons) entries.Add(WeaponEntry(g));
            ShopUI.Instance?.Open("L'arsenal : 15 armes", entries);
        }

        public static ShopUI.Entry WeaponEntry(Gear g)
        {
                string name = ItemDatabase.Name(g.item);
                return new ShopUI.Entry
                {
                    icon = ArsenalArt.WeaponIcon(g.index),
                    label = () => $"{(Owned(g) ? "✔ " : "")}<b>{name}</b>  <size=17>{g.type}, {Tag(g.rarity)}</size>\n<size=17>{(Owned(g) ? g.effect : g.cost != null ? CostLine(g.cost) : $"<color=#b8a8c4>{g.from}</color>")}</size>",
                    onClick = () =>
                    {
                        if (Owned(g)) { P.Toast($"{name} : {g.effect}. R : {g.special}.", 5f); return; }
                        if (g.cost == null) { P.Toast($"{name} ne se fabrique pas : {g.from}.", 4f); return; }
                        if (!P.Inv.Pay(g.cost)) { P.Toast("Il manque : " + P.Inv.MissingText(g.cost)); return; }
                        ShopUI.Instance?.Close();
                        GiveWeapon(g, "Elle est prête !");
                        Jobs.Forged(g.cost, 8 + 6 * g.rarity);
                    },
                };
        }

        public static void GiveWeapon(Gear g, string why)
        {
            P.Give(g.item, 1);
            Skills.AddXp(10 + g.rarity * 10);
            AudioManager.Play(Sfx.Build);
            AudioManager.Play(Sfx.Spirit);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), new[] { g.color, Color.white }, 26, 6f, 0.9f);
            P.Say(ItemDatabase.Name(g.item), $"{why} {g.type} {RarityNames[g.rarity]} : {g.effect}.\nPrends-la en main pour t'en servir. Coup spécial (R) : {g.special}.", 8f);
        }

        public static void OpenArmors()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var a in Rare) entries.Add(ArmorEntry(a));
            ShopUI.Instance?.Open("Les armures : 15 pièces", entries);
        }

        public static ShopUI.Entry ArmorEntry(Armor a)
        {
                return new ShopUI.Entry
                {
                    icon = ArsenalArt.ArmorIcon(a.set, a.slot),
                    label = () => $"{(Worn(a) ? "✔ " : "")}<b>{a.name}</b>  <size=17>{(Has(a) ? Worn(a) ? "(portée)" : "(dans ton armoire)" : "")}</size>\n<size=17>{(Has(a) ? StatsOf(a) : CostLine(a.cost))}</size>",
                    onClick = () =>
                    {
                        if (Has(a)) { Toggle(a); return; }
                        if (!P.Inv.Pay(a.cost)) { P.Toast($"{a.name} ({StatsOf(a)}). Il manque : {P.Inv.MissingText(a.cost)}", 4f); return; }
                        GiveArmor(a.Id);
                        Jobs.Forged(a.cost, 8 + Mathf.Max(0, a.set - 2) * 2);
                        Skills.AddXp(10);
                        AudioManager.Play(Sfx.Build);
                        P.Toast($"{a.name} : {StatsOf(a)} !", 3.5f);
                    },
                };
        }
    }

    /// <summary>Les ennemis, quels qu'ils soient : yokai du village et créatures des autres mondes.</summary>
    public static class Foes
    {
        public static Vector2 At(IDamageable d) => ((Component)d).transform.position;

        /// <summary>Les ennemis proches, du plus près au plus loin (les créatures paisibles n'en font pas partie).</summary>
        public static List<IDamageable> Near(Vector2 from, float range, IDamageable except = null)
        {
            var list = new List<IDamageable>();
            foreach (var y in Yokai.All) if (y != null && y.Alive && !ReferenceEquals(y, except) && Vector2.Distance(from, y.transform.position) < range) list.Add(y);
            foreach (var c in RealmCreature.All) if (c != null && c.IsEnemy && !ReferenceEquals(c, except) && Vector2.Distance(from, c.transform.position) < range) list.Add(c);
            list.Sort((a, b) => Vector2.Distance(from, At(a)).CompareTo(Vector2.Distance(from, At(b))));
            return list;
        }
    }
}
