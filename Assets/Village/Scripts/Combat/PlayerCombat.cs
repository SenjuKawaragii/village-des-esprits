using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Player;
using Village.Spirits;

namespace Village.Combat
{
    /// <summary>
    /// Le sabre du joueur (même bouton que l'action : E, clic, bouton tactile "Action").
    /// - Trois coups s'enchaînent si on appuie en rythme ; le troisième est plus large, plus fort et fait reculer.
    /// - Le coup part vers l'ennemi le plus proche devant soi, avec un petit pas vers lui.
    /// - Après une esquive parfaite, le prochain coup compte double.
    /// - Chaque coup porté recharge un peu le coup spécial. Le sabre renvoie les flammes des onibi.
    /// </summary>
    [RequireComponent(typeof(PlayerInteractor))]
    public class PlayerCombat : MonoBehaviour
    {
        public int damage = 1;
        [Tooltip("Distance du centre du coup devant le perso.")]
        public float reach = 0.8f;
        public float radius = 0.8f;
        [Tooltip("Temps entre deux coups de l'enchaînement, puis après le troisième.")]
        public float cooldown = 0.26f, lastCooldown = 0.46f;
        public float swordShowSeconds = 0.18f;

        CharacterVisual visual;
        PlayerMotor motor;
        SpriteRenderer sword;
        Sprite plainSword;
        SpriteRenderer halo; // la lueur d'une arme améliorée
        PlayerInteractor owner;
        float nextSwing, hideSwordAt, comboUntil, boostUntil;
        bool queued;
        readonly List<Collider2D> hits = new List<Collider2D>();

        /// <summary>Le coup en cours de l'enchaînement : 0, 1 ou 2 (le dernier, le plus fort).</summary>
        public int Combo { get; private set; }
        public bool Boosted => Time.time < boostUntil;

        void Start()
        {
            visual = GetComponent<CharacterVisual>();
            motor = GetComponent<PlayerMotor>();

            var s = PackArt.Has && PackArt.Instance.sabre != null ? PackArt.Instance.sabre : DrawSword();
            sword = VillageGame.Instance.CreateSprite("Sabre", s, transform.position, transform);
            sword.enabled = false;
            halo = VillageGame.Instance.CreateSprite("Lueur de l'arme", s, transform.position, sword.transform, 0, lit: false);
            halo.transform.localScale = new Vector3(1.5f, 1.08f, 1f);
            halo.enabled = false;
            plainSword = s;
            owner = GetComponent<PlayerInteractor>();
        }

        static Sprite DrawSword()
        {
            var c = new PixelCanvas(7, 12);
            c.Rect(2, 0, 3, 8, PixelCanvas.Hex("d8dee8")).Rect(3, 0, 1, 8, PixelCanvas.Hex("ffffff"));
            c.Rect(0, 8, 7, 1, PixelCanvas.Hex("e8b43a")).Rect(2, 9, 3, 3, PixelCanvas.Hex("c0392b"));
            return c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Sabre", new Vector2(0.5f, 1f));
        }

        Vector2 Hand => (Vector2)transform.position + new Vector2(0f, 0.4f);

        /// <summary>Vers où frapper : l'ennemi le plus proche s'il est devant ou à côté, sinon là où on regarde.</summary>
        Vector2 Aim(out float distance, bool anywhere = false)
        {
            distance = 0f;
            Vector2 facing = motor != null ? motor.Facing : Vector2.down;
            var held = Blades.Held(owner);
            var t = Plus.Weapons.Nearest(transform.position, 2.3f + (held != null ? held.reach : 0f));
            if (t == null) return facing;
            Vector2 d = t.position - transform.position;
            if (d.sqrMagnitude < 0.01f || (!anywhere && Vector2.Dot(d.normalized, facing) < -0.25f)) return facing;
            distance = d.magnitude;
            return d.normalized;
        }

        /// <summary>Se tourne vers l'ennemi le plus proche et le frappe. Renvoie faux s'il n'y en a pas.</summary>
        public bool SwingAtNearest(float range)
        {
            if (Plus.Weapons.Nearest(transform.position, range) == null) return false;
            Swing(true);
            return true;
        }

        /// <summary>Y a-t-il un ennemi à portée de sabre ?</summary>
        public bool EnemyInReach()
        {
            Collect(Aim(out _), 1f, Blades.Held(owner));
            if (hits.Count > 0) return true;
            foreach (var f in SpiritFlame.All) if (f != null && Vector2.Distance(f.transform.position, Hand) < 1.6f) return true;
            return false;
        }

        void Collect(Vector2 dir, float size, Blade blade = null)
        {
            hits.Clear();
            void Take(Vector2 center, float r)
            {
                foreach (var c in Physics2D.OverlapCircleAll(center, r))
                {
                    var d = c.GetComponentInParent<IDamageable>();
                    if (d != null && d.Alive) hits.Add(c);
                }
            }
            if (blade != null && blade.kind == WeaponKind.Faux) { Take(Hand, 1.6f * size); return; } // une faux balaie tout autour
            Take(Hand + dir * reach, radius * size);
            if (blade != null && blade.reach > 0f) Take(Hand + dir * (reach + blade.reach), radius * size * 0.8f); // une lance va plus loin
        }

        /// <summary>Montre une arme dans la main un court instant (arcs et pistolets). mirror = elle a un haut et un bas.</summary>
        public void ShowHeld(Sprite weapon, Vector2 dir, bool mirror)
        {
            if (sword == null || weapon == null) return;
            int d = CharacterVisual.DirOf(dir);
            sword.sprite = weapon;
            ShowSword(d);
            sword.flipX = mirror && (d == 2 || d == 4 || d == 6);
        }

        /// <summary>Donne un coup de sabre (même dans le vide). Renvoie vrai si un ennemi a été touché.</summary>
        public bool Swing(bool anywhere = false)
        {
            if (Time.time < nextSwing)
            {
                if (nextSwing - Time.time < 0.22f) queued = true; // appuyé un peu trop tôt : le coup part dès que possible
                return false;
            }
            queued = false;
            Plus.Parry.Swung(); // un coup juste avant celui de l'ennemi = une parade
            Combo = Time.time < comboUntil ? (Combo + 1) % 3 : 0;
            bool last = Combo == 2;
            var blade = Blades.Held(owner); // l'épée en main change tout l'enchaînement
            int weapon = Plus.Upgrades.Held;
            nextSwing = Time.time + (last ? lastCooldown : cooldown) * (blade != null ? blade.pace : 1f) * (1f - 0.08f * Plus.Skills.Rank(Plus.Skill.LameVive)) * Plus.Jobs.SwingFactor * Plus.Upgrades.Pace(weapon);
            comboUntil = nextSwing + 0.5f;

            Vector2 dir = Aim(out float distance, anywhere);
            if (distance > 0f && motor != null)
            {
                if (!motor.IsMoving) motor.Face(dir); // se tourne vers lui
                if (distance > 0.95f + (blade != null ? blade.reach : 0f)) motor.Knockback(dir * (last ? 9f : 6f), 0.08f);
            }

            visual?.PlayAttack(0.22f);
            sword.sprite = blade == null ? plainSword : blade.gear != null ? Plus.ArsenalArt.WeaponHeld(blade.gear.index) : NightArt.BladeHeld(blade.index);
            ShowSword(CharacterVisual.DirOf(dir));
            if (blade != null && blade.reach > 0f) sword.transform.localPosition += (Vector3)(dir * 0.4f);
            bool ember = KitsuPowers.Is(1), frost = Plus.P.S.frostSword;
            Color trace = Boosted ? new Color(1f, 0.85f, 0.35f) : blade != null ? blade.color : frost ? new Color(0.65f, 0.92f, 1f) : last && ember ? new Color(1f, 0.6f, 0.3f) : Color.white;
            float wide = (last ? 1.35f : 1f) * (blade != null ? blade.size : 1f);
            CombatFx.Slash(transform, dir, wide, trace, Combo == 1 ? -1 : 1);
            if (blade != null && blade.kind == WeaponKind.Faux) CombatFx.Slash(transform, -dir, wide, trace, Combo == 1 ? -1 : 1);
            if (blade != null && blade.reach > 0f) Sparkles.Burst(Hand + dir * (reach + blade.reach), new[] { trace, Color.white }, 3, 2.5f, 0.2f, 0f, 0.08f);
            AudioManager.Play(Sfx.Swing);
            Plus.Upgrades.Shine(Hand + dir * 1.1f);

            Collect(dir, wide, blade);
            var done = new HashSet<IDamageable>();
            int hit = damage - 1 + Plus.Skills.RollDamage();
            bool boosted = Boosted, big = last || boosted || (blade != null && (blade.index == 4 || blade.kind == WeaponKind.Hache));
            foreach (var c in hits)
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || !done.Add(d)) continue;
                // Les créatures à capturer ne prennent que le coup normal : on ne veut pas les mettre KO par surprise
                int power = d is Yokai || (d is Realms.RealmCreature rc && rc.IsEnemy) ? (hit + (last ? 1 : 0) + Blades.Bonus(blade) + Plus.Upgrades.Bonus(weapon)) * (boosted ? 2 : 1) : hit;
                if (d is Yokai || d is Plus.BandRival || (d is Realms.RealmCreature foe && foe.IsEnemy)) power = Plus.Elements.Strike(power, d, blade, Plus.Foes.At(d));
                Yokai.Heavy = big;
                d.TakeHit(power, transform.position);
                Yokai.Heavy = false;
                Blades.OnHit(blade, d, last, power);
                Plus.Upgrades.OnHit(weapon, d, power);
            }

            // Les flammes des onibi repartent
            bool sent = false;
            foreach (var f in SpiritFlame.All.ToArray())
                if (f != null && Vector2.Distance(f.transform.position, Hand + dir * 0.6f) < 1.25f) sent |= f.Return(dir);

            if (done.Count == 0)
            {
                if (sent) { AudioManager.Play(Sfx.Hit); CombatFx.Shake(0.06f); }
                return sent;
            }
            if (boosted) boostUntil = 0f;
            Blades.OnSwing(blade, owner, last);
            Plus.Band.OnPlayerHit(last, Hand); // la bande : la jauge de l'attaque combinée
            Plus.KuramaUltimate.Add(last ? 4f : 2f); // la jauge de l'attaque ultime avec Kurama
            Plus.Weapons.Charge(0.5f);
            AudioManager.Play(Sfx.Hit);
            if (big) AudioManager.Play(Sfx.Drum);
            CombatFx.Stop(big ? 0.08f : 0.035f);
            CombatFx.Shake(big ? 0.14f : 0.05f);

            // Kurama Braise : le troisième coup explose en flammes
            if (last && ember)
            {
                Vector2 at = Hand + dir * 1f;
                Plus.Weapons.Wave(at, 1.5f, new Color(1f, 0.5f, 0.2f), 0.3f);
                Sparkles.Burst(at, new[] { new Color(1f, 0.5f, 0.2f), new Color(1f, 0.8f, 0.35f) }, 14, 5f, 0.5f, -2f);
                Plus.Weapons.HitAround(at, 1.5f, 1);
            }
            return true;
        }

        /// <summary>Le coup a été évité au dernier moment : le temps ralentit, et le prochain coup compte double.</summary>
        public void PerfectDodge()
        {
            boostUntil = Time.time + 2.5f;
            Plus.Weapons.Charge(2f);
            CombatFx.Stop(0.3f, 0.25f);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst(Hand, new[] { new Color(0.5f, 0.9f, 1f), Color.white }, 16, 5f, 0.5f);
            Plus.P.Toast("Esquive parfaite ! Ton prochain coup compte double.", 1.8f);
        }

        void ShowSword(int d)
        {
            // L'image du sabre a la lame vers le bas : on la tourne selon la direction
            Vector3 pos; float angle; int order;
            switch (d)
            {
                case 1: pos = new Vector3(0.15f, 0.95f, 0f); angle = 180f; order = -1; break;
                case 2: pos = new Vector3(-0.35f, 0.45f, 0f); angle = -90f; order = 1; break;
                case 3: pos = new Vector3(0.35f, 0.45f, 0f); angle = 90f; order = 1; break;
                case 4: pos = new Vector3(-0.3f, 0.35f, 0f); angle = -45f; order = 1; break;  // bas-gauche
                case 5: pos = new Vector3(0.3f, 0.35f, 0f); angle = 45f; order = 1; break;    // bas-droite
                case 6: pos = new Vector3(-0.25f, 0.85f, 0f); angle = -135f; order = -1; break; // haut-gauche
                case 7: pos = new Vector3(0.25f, 0.85f, 0f); angle = 135f; order = -1; break;   // haut-droite
                default: pos = new Vector3(-0.15f, 0.35f, 0f); angle = 0f; order = 1; break;
            }
            sword.flipX = false;
            sword.transform.localPosition = pos;
            sword.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            sword.sortingOrder = order;
            sword.enabled = true;
            hideSwordAt = Time.time + swordShowSeconds;
            ShowHalo(order);
        }

        /// <summary>Une lueur derrière l'arme : de plus en plus vive, de +1 à +5.</summary>
        void ShowHalo(int order)
        {
            int weapon = Plus.Upgrades.Held, level = Plus.Upgrades.Level(weapon);
            var rune = Plus.Upgrades.On(weapon);
            halo.enabled = level > 0 || rune != Plus.Rune.Aucune;
            if (!halo.enabled) return;
            halo.sprite = sword.sprite;
            halo.flipX = sword.flipX;
            halo.sortingOrder = order - 1;
            Color c = level > 0 ? Plus.Upgrades.Glow(level) : Plus.Upgrades.Colors[(int)rune];
            c.a = 0.3f + 0.12f * level;
            halo.color = c;
        }

        void Update()
        {
            if (sword != null && sword.enabled && Time.time > hideSwordAt) { sword.enabled = false; halo.enabled = false; }
            if (!queued || Time.time < nextSwing) return;
            queued = false;
            if (!VillageGame.UIBlocking) Swing();
        }
    }
}
