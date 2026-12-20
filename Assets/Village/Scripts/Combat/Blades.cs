using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Life;
using Village.Player;
using Village.Plus;
using Village.Story;
using Village.UI;

namespace Village.Combat
{
    /// <summary>La façon de frapper, et l'élément d'une arme.</summary>
    public enum WeaponKind { Epee, Lance, Hache, Faux }
    public enum Power { Aucun, Feu, Glace, Foudre, Lune, Lourd, Vent, Vide, Vol, Ombre }

    /// <summary>Une épée : on la prend en main, et l'enchaînement de trois coups change.</summary>
    public class Blade
    {
        public int index;            // le numéro du dessin (NightArt)
        public ItemId item;
        public string effect, special;
        public Cost[] cost;          // pour en refaire une, si on l'a perdue
        public int damage;           // dégâts en plus
        public float size = 1f;      // largeur du coup
        public float pace = 1f;      // temps entre deux coups (plus petit = plus rapide)
        public Color color;
        public Power power;
        public WeaponKind kind;
        public float reach;          // portée en plus (lances)
        public Gear gear;            // les armes de l'arsenal (Plus/Arsenal.cs), sinon null
    }

    /// <summary>
    /// Les cinq épées. Chacune est gardée par un grand yokai, dans son coffre scellé (Plus/SwordChests.cs).
    /// Une fois gagnée, on peut en refaire une à l'établi ou chez Genzo si on l'a perdue. Sans épée en main, on garde le sabre de toujours.
    /// </summary>
    public static class Blades
    {
        public static readonly Blade[] All =
        {
            new Blade { index = 0, power = Power.Feu, item = ItemId.LameBraise, color = new Color(1f, 0.55f, 0.2f),
                cost = new[] { new Cost(ItemId.Planche, 4), new Cost(ItemId.Pierre, 10), new Cost(ItemId.AmeYokai, 4) },
                effect = "les ennemis touchés brûlent", special = "un anneau de feu autour de toi" },
            new Blade { index = 1, power = Power.Glace, item = ItemId.LameMaree, size = 1.2f, color = new Color(0.4f, 0.8f, 1f),
                cost = new[] { new Cost(ItemId.Planche, 4), new Cost(ItemId.Brique, 4), new Cost(ItemId.AmeYokai, 5) },
                effect = "coup large, qui ralentit les ennemis", special = "une grande vague qui repousse tout" },
            new Blade { index = 2, power = Power.Foudre, item = ItemId.LameFoudre, pace = 0.72f, color = new Color(1f, 0.92f, 0.4f),
                cost = new[] { new Cost(ItemId.Lingot, 2), new Cost(ItemId.AmeYokai, 6) },
                effect = "très rapide, l'éclair saute d'un ennemi à l'autre", special = "la foudre tombe sur quatre ennemis" },
            new Blade { index = 3, power = Power.Lune, item = ItemId.LameLune, color = new Color(0.8f, 0.72f, 1f),
                cost = new[] { new Cost(ItemId.Planche, 3), new Cost(ItemId.Papier, 4), new Cost(ItemId.AmeYokai, 3) },
                effect = "+1 dégât la nuit, et le 3e coup te soigne un peu", special = "un croissant de lune qui traverse tout" },
            new Blade { index = 4, power = Power.Lourd, item = ItemId.LameOni, damage = 2, size = 1.35f, pace = 1.6f, color = new Color(1f, 0.6f, 0.5f),
                cost = new[] { new Cost(ItemId.Lingot, 4), new Cost(ItemId.Cristal, 1), new Cost(ItemId.AmeYokai, 8) },
                effect = "lente, énorme : chaque coup est un gros coup", special = "elle fracasse le sol" },
        };

        public static Blade Of(ItemId id)
        {
            foreach (var b in All) if (b.item == id) return b;
            return Arsenal.Of(id)?.blade;
        }

        /// <summary>L'épée en main (null = le sabre de toujours).</summary>
        public static Blade Held(PlayerInteractor p) => p != null && p.Inventory != null ? Of(p.Inventory.SelectedItem) : null;

        static bool Night => Farming.DayNightCycle.Instance != null && Farming.DayNightCycle.Instance.Darkness > 0.4f;
        public static int Bonus(Blade b) => b == null ? 0 : b.damage + (b.index == 3 && Night ? 1 : 0);

        // ------------------------------------------------------------------ Les effets

        /// <summary>Un ennemi vient d'être touché avec cette épée.</summary>
        public static void OnHit(Blade b, IDamageable foe, bool last, int damage = 1)
        {
            if (b != null) Touch(b.power, foe, last, damage);
        }

        /// <summary>L'effet d'un élément sur un ennemi (les créatures paisibles, qu'on veut capturer, ne risquent rien).</summary>
        public static void Touch(Power power, IDamageable foe, bool strong, int damage)
        {
            if (foe == null || (foe is Realms.RealmCreature c && !c.IsEnemy)) return;
            var y = foe as IAfflicted;
            switch (power)
            {
                case Power.Feu: y?.Burn(strong ? 3 : 2); break;
                case Power.Glace: y?.Chill(strong ? 4f : 2.5f); break;
                case Power.Foudre: if (strong || Random.value < 0.35f) Chain(foe, 2, 1); break;
                case Power.Vol: case Power.Ombre:
                    if (power == Power.Ombre && y != null && y.Alive && y.Life < 0.3f)
                    {
                        Sparkles.Burst(Middle(foe), new[] { new Color(0.6f, 0.3f, 0.9f), new Color(1f, 0.4f, 0.6f) }, 14, 5f, 0.5f);
                        foe.TakeHit(Mathf.Max(3, damage), Foes.At(foe));
                    }
                    if (strong || Random.value < 0.25f) P.Player?.GetComponent<PlayerHealth>()?.Heal(1);
                    break;
            }
        }

        /// <summary>Une fois par coup qui a touché quelque chose.</summary>
        public static void OnSwing(Blade b, PlayerInteractor p, bool last)
        {
            if (b == null || !last) return;
            if (b.power == Power.Vide || b.power == Power.Vent)
            {
                Vector2 hand = (Vector2)p.transform.position + new Vector2(0f, 0.5f);
                if (b.power == Power.Vide) Arsenal.Tear(hand, p.Motor.Facing, b.damage + 1);
                else Projectile.Shoot(PlusArt.Wind(), hand, p.Motor.Facing, 10f, 4f, b.damage + 1, true, 0.6f);
                return;
            }
            if (b.power != Power.Lune) return;
            var health = p.GetComponent<PlayerHealth>();
            if (health == null || health.IsFull) return;
            health.Heal(1);
            Sparkles.Burst((Vector2)p.transform.position + new Vector2(0f, 0.8f), new[] { b.color, Color.white }, 6, 1.6f, 0.7f, -1.5f);
        }

        static void Chain(IDamageable first, int jumps, int damage)
        {
            Vector2 from = Middle(first);
            foreach (var y in Foes.Near(Foes.At(first), 3.4f, first))
            {
                if (jumps-- <= 0) return;
                Vector2 to = Middle(y);
                Bolt(from, to);
                y.TakeHit(damage, from);
                from = to;
            }
        }

        static Vector2 Middle(IDamageable y) => Foes.At(y) + new Vector2(0f, 0.6f);

        /// <summary>Un éclair en zigzag entre deux points.</summary>
        static void Bolt(Vector2 a, Vector2 b)
        {
            if (PlusManager.Instance != null) PlusManager.Instance.StartCoroutine(BoltRoutine(a, b));
        }

        static IEnumerator BoltRoutine(Vector2 a, Vector2 b)
        {
            const int N = 6;
            var parts = new SpriteRenderer[N];
            Vector2 side = new Vector2(-(b - a).y, (b - a).x).normalized, prev = a;
            for (int i = 0; i < N; i++)
            {
                Vector2 next = i == N - 1 ? b : Vector2.Lerp(a, b, (i + 1f) / N) + side * Random.Range(-0.35f, 0.35f);
                Vector2 d = next - prev;
                parts[i] = P.Game.CreateSprite("Éclair", GameArt.White(), (prev + next) / 2f, null, 465, lit: false);
                parts[i].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                parts[i].transform.localScale = new Vector3(d.magnitude * 4f + 0.1f, 0.36f, 1f); // l'image blanche fait un quart de case
                prev = next;
            }
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                foreach (var sr in parts) if (sr != null) sr.color = new Color(1f, 0.95f, 0.5f, 1f - t / 0.2f);
                yield return null;
            }
            foreach (var sr in parts) if (sr != null) Object.Destroy(sr.gameObject);
        }

        /// <summary>Le coup spécial (R) avec cette épée en main.</summary>
        public static void Special(Blade b, PlayerInteractor p, Vector2 me, Vector2 dir, int damage)
        {
            Vector2 feet = p.transform.position;
            var health = p.GetComponent<PlayerHealth>();
            health?.Protect(0.35f);
            if (b.gear != null) { Arsenal.Special(b.gear, p, me, dir, damage); return; }
            damage += Bonus(b);
            switch (b.index)
            {
                case 0:
                    Weapons.Wave(me, 3f, b.color, 0.45f);
                    Sparkles.Burst(me, new[] { b.color, new Color(1f, 0.85f, 0.4f) }, 34, 7f, 0.7f, -2f);
                    foreach (var y in Foes.Near(feet, 3f)) (y as IAfflicted)?.Burn(4);
                    Weapons.HitAround(me, 3f, damage + 1, true);
                    CombatFx.Shake(0.15f);
                    break;
                case 1:
                    Weapons.Wave(me, 3.8f, b.color, 0.6f);
                    Weapons.Wave(me, 2.6f, Color.white, 0.5f);
                    Sparkles.Burst(me, new[] { b.color, Color.white }, 34, 8f, 0.7f, 5f);
                    foreach (var y in Foes.Near(feet, 3.8f)) (y as IAfflicted)?.Chill(5f);
                    Weapons.HitAround(me, 3.8f, damage, true);
                    AudioManager.Play(Sfx.Water);
                    break;
                case 2:
                    int n = 0;
                    foreach (var y in Foes.Near(feet, 6.5f))
                    {
                        if (n++ >= 4) break;
                        Vector2 at = Middle(y);
                        Bolt(at + new Vector2(Random.Range(-0.8f, 0.8f), 6f), at);
                        Sparkles.Burst(at, new[] { b.color, Color.white }, 10, 5f, 0.4f);
                        y.TakeHit(damage + 2, feet);
                    }
                    if (n == 0) { Bolt(me + dir * 2f + new Vector2(0f, 6f), me + dir * 2f); Weapons.HitAround(me + dir * 2f, 1.2f, damage + 2, true); }
                    CombatFx.Shake(0.18f);
                    AudioManager.Play(Sfx.YokaiDie);
                    break;
                case 3:
                    var moon = Projectile.Shoot(CombatFx.Crescent(), me, dir, 11f, 9f, damage + 1, pierce: true, radius: 0.9f);
                    var sr = moon.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = b.color;
                    health?.Heal(2);
                    break;
                default:
                    p.Motor.Knockback(dir * 10f, 0.12f);
                    Vector2 hit = feet + dir * 1.6f;
                    Weapons.Wave(hit, 2.5f, b.color, 0.45f);
                    Sparkles.Burst(hit, Sparkles.Dust, 30, 7f, 0.7f, 6f);
                    Weapons.HitAround(hit, 2.5f, damage + 2, true);
                    CombatFx.Shake(0.26f);
                    AudioManager.Play(Sfx.Drum);
                    break;
            }
        }

        // ------------------------------------------------------------------ La forge

        /// <summary>Déjà gagnée : on sait en refaire une.</summary>
        public static bool Known(Blade b) => SwordChests.Opened(b.index);
        public static bool Owned(Blade b) => P.Inv.Count(b.item) > 0 || LifeStorage.Count(b.item) > 0;

        /// <summary>L'entrée à ajouter au menu de l'établi et de Genzo.</summary>
        public static ShopUI.Entry Entry() => new ShopUI.Entry { label = () => "Les cinq épées…", onClick = Open };

        public static void Open() => ShopUI.Instance?.Open("Les cinq épées", Entries());

        /// <summary>Les cinq épées, prêtes pour une fenêtre (ShopUI ou la forge).</summary>
        public static List<ShopUI.Entry> Entries()
        {
            var entries = new List<ShopUI.Entry>();
            foreach (var blade in All)
            {
                var b = blade;
                string name = ItemDatabase.Name(b.item);
                entries.Add(new ShopUI.Entry
                {
                    icon = NightArt.BladeIcon(b.index),
                    label = () => Owned(b) ? $"✔ {name}\n<size=20><color=#ffd98a>{b.effect} · R : {b.special}</color></size>"
                        : Known(b) ? $"{name} : {StoryWorld.CostText(b.cost)}\n<size=20><color=#ffd98a>{b.effect} · R : {b.special}</color></size>"
                        : $"<color=#b8a8c4>{name} : gardée par {SwordChests.Place(b.index)}\n<size=20>{b.effect}</size></color>",
                    onClick = () =>
                    {
                        if (Owned(b)) { P.Toast($"Tu as déjà cette épée. {b.effect}."); return; }
                        if (!Known(b)) { P.Toast($"Cette épée ne se forge pas. Elle dort dans le coffre scellé de {SwordChests.Place(b.index)}.", 4f); return; }
                        if (!P.Inv.Pay(b.cost)) { P.Toast("Il manque : " + P.Inv.MissingText(b.cost)); return; }
                        P.Give(b.item, 1);
                        Skills.AddXp(15);
                        AudioManager.Play(Sfx.Build);
                        AudioManager.Play(Sfx.Spirit);
                        if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), new[] { b.color, Color.white }, 30, 6f, 1f);
                        ShopUI.Instance?.Close();
                        P.Say(name, $"L'épée est prête ! Prends-la en main pour l'utiliser.\nEn combat : {b.effect}.\nCoup spécial (R) : {b.special}.", 8f);
                    },
                });
            }
            return entries;
        }
    }
}