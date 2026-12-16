using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;

namespace Village.Plus
{
    /// <summary>Quelque chose qui vole tout droit et touche les ennemis (flèche, glace, vent, boule de neige…).</summary>
    public class Projectile : MonoBehaviour
    {
        Vector2 dir;
        float speed, left, radius;
        int damage;
        bool pierce;
        Func<Collider2D, bool> onTouch; // renvoie vrai = le projectile s'arrête
        readonly HashSet<object> done = new HashSet<object>();

        public static Projectile Shoot(Sprite sprite, Vector2 from, Vector2 direction, float speed, float range, int damage,
            bool pierce = false, float radius = 0.3f, Func<Collider2D, bool> onTouch = null)
        {
            var sr = P.Game.CreateSprite(sprite.name, sprite, from, null, 340, lit: false);
            var pr = sr.gameObject.AddComponent<Projectile>();
            pr.dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.down;
            pr.speed = speed;
            pr.left = range;
            pr.damage = damage;
            pr.pierce = pierce;
            pr.radius = radius;
            pr.onTouch = onTouch;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(pr.dir.y, pr.dir.x) * Mathf.Rad2Deg);
            return pr;
        }

        void Update()
        {
            float step = speed * Time.deltaTime;
            left -= step;
            transform.position += (Vector3)(dir * step);
            if (left <= 0f) { Destroy(gameObject); return; }
            foreach (var c in Physics2D.OverlapCircleAll(transform.position, radius))
            {
                if (onTouch != null && onTouch(c)) { Destroy(gameObject); return; }
                if (damage <= 0) continue;
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || !d.Alive || !done.Add(d)) continue;
                d.TakeHit(damage, (Vector2)transform.position - dir);
                AudioManager.Play(Sfx.Hit);
                if (!pierce) { Destroy(gameObject); return; }
            }
        }
    }

    /// <summary>
    /// Les armes : prends-en une en main pour t'en servir (bouton d'action). Sans arme en main, c'est le sabre.
    /// - Arc : vise tout seul l'ennemi le plus proche, de loin.
    /// - Bâton : un grand moulinet qui touche tout autour.
    /// - Éventail : une rafale qui repousse et traverse les ennemis.
    /// - Ofuda de feu : un talisman qui explose (il se consomme).
    /// Coup spécial (R, ou bouton Spécial) : un par arme, toutes les 6 secondes.
    /// Boules de neige : en hiver, dehors, avec une case vide en main.
    /// </summary>
    public static class Weapons
    {
        public const float SpecialCooldown = 6f;
        static float nextUse, nextSpecial, nextDash;

        public static bool IsWeapon(ItemId id) => id == ItemId.Arc || id == ItemId.Baton || id == ItemId.Eventail || id == ItemId.OfudaFeu || Arsenal.IsShooter(id);
        /// <summary>Les objets qu'on garde : jamais offerts, ni rangés par « Tout ranger ».</summary>
        public static bool IsTool(ItemId id) => id == ItemId.Canne || id == ItemId.Arc || id == ItemId.Baton || id == ItemId.Eventail || Blades.Of(id) != null || Arsenal.Of(id) != null;

        static Vector2 Hand(PlayerInteractor p) => (Vector2)p.transform.position + new Vector2(0f, 0.5f);

        /// <summary>L'ennemi le plus proche (null = aucun).</summary>
        public static Transform Nearest(Vector2 from, float range)
        {
            Transform best = null;
            foreach (var c in Physics2D.OverlapCircleAll(from, range))
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || !d.Alive) continue;
                float dist = Vector2.Distance(from, c.transform.position);
                if (dist < range) { range = dist; best = c.transform; }
            }
            return best;
        }

        static Vector2 Aim(PlayerInteractor p, float range)
        {
            var t = Nearest(Hand(p), range);
            return t != null ? (Vector2)t.position + new Vector2(0f, 0.4f) - Hand(p) : p.Motor.Facing;
        }

        /// <summary>Touche tout le monde dans un cercle. Renvoie le nombre d'ennemis touchés.</summary>
        public static int HitAround(Vector2 center, float radius, int damage, bool heavy = false)
        {
            Yokai.Heavy = heavy;
            var done = new HashSet<IDamageable>();
            foreach (var c in Physics2D.OverlapCircleAll(center, radius))
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d != null && d.Alive && done.Add(d)) d.TakeHit(damage, center);
            }
            Yokai.Heavy = false;
            if (done.Count > 0) AudioManager.Play(Sfx.Hit);
            return done.Count;
        }

        /// <summary>Un cercle qui grandit et s'efface (moulinet, explosion, onde de glace).</summary>
        public static void Wave(Vector2 center, float radius, Color color, float seconds = 0.3f)
        {
            if (PlusManager.Instance != null) PlusManager.Instance.StartCoroutine(WaveRoutine(center, radius, color, seconds));
        }

        static IEnumerator WaveRoutine(Vector2 center, float radius, Color color, float seconds)
        {
            var sr = P.Game.CreateSprite("Onde", PlusArt.Ring(), center, null, 330, lit: false);
            for (float t = 0f; t < seconds && sr != null; t += Time.deltaTime)
            {
                float k = t / seconds;
                sr.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, radius * 2f / 3f, k); // l'image fait 3 cases
                sr.color = new Color(color.r, color.g, color.b, 1f - k);
                yield return null;
            }
            if (sr != null) UnityEngine.Object.Destroy(sr.gameObject);
        }

        /// <summary>Appelé par le bouton d'action. Renvoie vrai si l'objet en main a servi.</summary>
        public static bool TryUse(PlayerInteractor p)
        {
            var item = p.Inventory.SelectedItem;
            bool target = p.Current != null;
            bool enemy = Nearest(p.transform.position, item == ItemId.Arc || item == ItemId.OfudaFeu || Arsenal.IsShooter(item) ? 6.5f : 2.2f) != null;

            if (IsWeapon(item))
            {
                if (target && !enemy) return false; // rien à combattre : on parle, on récolte…
                Attack(p, item);
                return true;
            }
            if (Gadgets.Is(item) && (!target || enemy)) { Gadgets.Use(p, item); return true; }
            if (target || Nearest(p.transform.position, 2f) != null) return false;
            if (item == ItemId.FeuArtifice && P.Outside) { LaunchFirework(p); return true; }
            if (item == ItemId.None && SnowTime) { ThrowSnowball(p); return true; }
            return false;
        }

        static void Attack(PlayerInteractor p, ItemId weapon)
        {
            if (Time.time < nextUse) return;
            var visual = p.GetComponent<CharacterVisual>();
            visual?.PlayAttack(0.22f);
            AudioManager.Play(Sfx.Swing);
            Vector2 me = Hand(p);
            int dmg = Skills.RollDamage();
            switch (weapon)
            {
                case ItemId.Arc:
                    nextUse = Time.time + 0.55f;
                    Projectile.Shoot(PlusArt.Arrow(), me, Aim(p, 7f), 13f, 8f, dmg);
                    break;
                case ItemId.Baton:
                    nextUse = Time.time + 0.6f;
                    Wave(me, 1.7f, new Color(1f, 0.85f, 0.55f));
                    if (HitAround(me, 1.7f, dmg, true) > 0) { Charge(0.5f); CombatFx.Stop(0.07f); CombatFx.Shake(0.12f); }
                    break;
                case ItemId.Eventail:
                    nextUse = Time.time + 0.8f;
                    Projectile.Shoot(PlusArt.Wind(), me, Aim(p, 4f), 8f, 4.5f, dmg, pierce: true, radius: 0.6f);
                    break;
                case ItemId.OfudaFeu:
                    nextUse = Time.time + 0.7f;
                    if (!p.Inventory.RemoveFromSelected(1)) return;
                    ThrowOfuda(me, Aim(p, 7f), dmg + 2);
                    break;
                default:
                    var gear = Arsenal.Of(weapon);
                    if (gear == null) break;
                    int held = Upgrades.Held;
                    nextUse = Time.time + Arsenal.Shoot(gear, p, me, Aim(p, gear.range), dmg + Upgrades.Bonus(held)) * Upgrades.Pace(held);
                    Upgrades.Shine(me + p.Motor.Facing * 0.8f);
                    break;
            }
        }

        static void ThrowOfuda(Vector2 from, Vector2 dir, int damage)
        {
            Projectile pr = null;
            void Boom()
            {
                Wave(pr.transform.position, 1.8f, new Color(1f, 0.5f, 0.2f), 0.4f);
                HitAround(pr.transform.position, 1.8f, damage, true);
                CombatFx.Shake(0.15f);
                AudioManager.Play(Sfx.YokaiDie);
            }
            pr = Projectile.Shoot(LifeItem(ItemId.OfudaFeu), from, dir, 10f, 7f, 0, onTouch: c =>
            {
                var d = c.GetComponentInParent<IDamageable>();
                if (d == null || !d.Alive) return false;
                Boom();
                return true;
            });
        }

        static Sprite LifeItem(ItemId id) => ItemDatabase.Icon(id);

        // ------------------------------------------------------------------ Coup spécial et esquive

        public static float SpecialLeft => Mathf.Max(0f, nextSpecial - Time.time);
        /// <summary>Un coup porté recharge un peu le coup spécial.</summary>
        public static void Charge(float seconds) => nextSpecial -= seconds;

        public static void Special(PlayerInteractor p)
        {
            if (p == null || VillageGame.UIBlocking) return;
            if (SpecialLeft > 0f) { P.Toast($"Coup spécial prêt dans {Mathf.CeilToInt(SpecialLeft)} s", 1f); return; }
            nextSpecial = Time.time + SpecialCooldown * (Spirits.KitsuPowers.Is(4) ? 0.5f : 1f) * (1f - 0.15f * Skills.Rank(Skill.Esprit)) * (1f - Arsenal.Haste);
            p.GetComponent<CharacterVisual>()?.PlayAttack(0.35f);
            AudioManager.Play(Sfx.Spirit);
            Vector2 me = Hand(p);
            int dmg = Skills.RollDamage() + Upgrades.Bonus(Upgrades.Held);
            switch (p.Inventory.SelectedItem)
            {
                case ItemId.Arc: // trois flèches en éventail
                    Vector2 a = Aim(p, 8f);
                    foreach (float angle in new[] { -14f, 0f, 14f })
                        Projectile.Shoot(PlusArt.Arrow(), me, Quaternion.Euler(0f, 0f, angle) * a, 14f, 9f, dmg, pierce: true);
                    break;
                case ItemId.Baton: // onde de choc
                    Wave(me, 3.2f, new Color(1f, 0.8f, 0.4f), 0.5f);
                    HitAround(me, 3.2f, dmg + 1, true);
                    CombatFx.Shake(0.2f);
                    break;
                case ItemId.Eventail: // quatre tourbillons
                    foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                        Projectile.Shoot(PlusArt.Wind(), me, d, 7f, 5f, dmg, pierce: true, radius: 0.7f);
                    break;
                default: // sabre : on traverse les ennemis en un éclair
                    Vector2 dir = Aim(p, 5f).normalized;
                    var gun = Arsenal.Of(p.Inventory.SelectedItem);
                    if (gun != null && gun.blade == null) { Arsenal.Special(gun, p, me, Aim(p, 8f), dmg); break; }
                    var blade = Blades.Held(p);
                    if (blade != null) { CombatFx.Slash(p.transform, dir, 1.6f, blade.color, 1); Blades.Special(blade, p, me, dir, dmg); break; }
                    p.GetComponent<PlayerHealth>()?.Protect(0.35f);
                    p.Motor.Knockback(dir * 18f, 0.16f);
                    CombatFx.Ghosts(p.GetComponent<CharacterVisual>()?.target);
                    CombatFx.Slash(p.transform, dir, 1.6f, new Color(0.7f, 0.95f, 1f), 1);
                    bool frost = P.S.frostSword;
                    Projectile.Shoot(frost ? PlusArt.Ice() : PlusArt.Wind(), me, dir, 18f, frost ? 7f : 3.5f, dmg + 1, pierce: true, radius: 0.6f);
                    break;
            }
        }

        public static void Dash(PlayerInteractor p)
        {
            if (p == null || VillageGame.UIBlocking || Time.time < nextDash) return;
            int rank = Skills.Rank(Skill.Dash);
            nextDash = Time.time + (rank >= 2 ? 0.6f : rank == 1 ? 0.9f : 1.3f) * Arsenal.DashFactor;
            Vector2 d = p.Motor.IsMoving ? p.Motor.MoveInput.normalized : p.Motor.Facing;
            p.GetComponent<PlayerHealth>()?.Dodge(0.28f);
            CombatFx.Ghosts(p.GetComponent<CharacterVisual>()?.target);
            p.Motor.Knockback(d * 15f, 0.15f);
            AudioManager.Play(Sfx.Swing);
        }

        public static void ReadKeys(PlayerInteractor p)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (P.Pressed("r") || (pad != null && pad.rightTrigger.wasPressedThisFrame)) Special(p);
            if ((kb != null && kb.leftShiftKey.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame)) Dash(p);
        }

        // ------------------------------------------------------------------ Boules de neige

        public static bool SnowTime => P.Outside && LifeManager.CurrentSeason == Season.Hiver;

        static void ThrowSnowball(PlayerInteractor p)
        {
            if (Time.time < nextUse) return;
            nextUse = Time.time + 0.45f;
            p.GetComponent<CharacterVisual>()?.PlayAttack(0.2f);
            AudioManager.Play(Sfx.Swing);
            Vector2 from = Hand(p) + p.Motor.Facing * 0.5f;
            Projectile.Shoot(PlusArt.Ball("f4f9ff"), from, p.Motor.Facing, 10f, 6f, 0, radius: 0.35f, onTouch: c =>
            {
                var v = c.GetComponentInParent<Villagers.Villager>();
                var r = c.GetComponentInParent<RimuruNpc>();
                if (v == null && r == null) return false;
                Vector2 at = c.transform.position;
                Wave(at + new Vector2(0f, 0.5f), 0.8f, Color.white);
                AudioManager.Play(Sfx.Plant);
                P.Say(v != null ? v.villagerName : "Rimuru", "Hé ! Tu vas voir… PRENDS ÇA !", 2.5f);
                if (P.S.snowDay != LifeManager.Day)
                {
                    P.S.snowDay = LifeManager.Day;
                    if (v != null) v.AddFriendship(5); else RimuruNpc.AddFriendship(5);
                }
                PlusManager.Instance?.StartCoroutine(ThrowBack(c.transform));
                return true;
            });
        }

        static IEnumerator ThrowBack(Transform who)
        {
            yield return new WaitForSeconds(0.6f);
            var p = P.Player;
            if (who == null || p == null) yield break;
            Vector2 from = (Vector2)who.position + new Vector2(0f, 0.6f);
            Projectile.Shoot(PlusArt.Ball("f4f9ff"), from, Hand(p) - from, 9f, 8f, 0, radius: 0.3f, onTouch: c =>
            {
                if (c.GetComponentInParent<PlayerInteractor>() == null) return false;
                Wave(Hand(p), 0.8f, Color.white);
                AudioManager.Play(Sfx.Plant);
                return true;
            });
        }

        // ------------------------------------------------------------------ Feux d'artifice

        static void LaunchFirework(PlayerInteractor p)
        {
            if (Time.time < nextUse || !p.Inventory.RemoveFromSelected(1)) return;
            nextUse = Time.time + 0.5f;
            AudioManager.Play(Sfx.Swing);
            PlusManager.Instance?.StartCoroutine(Firework((Vector2)p.transform.position + p.Motor.Facing * 0.8f));
            if (P.S.fireDay == LifeManager.Day) return;
            P.S.fireDay = LifeManager.Day;
            bool summerNight = LifeManager.CurrentSeason == Season.Ete && Farming.DayNightCycle.Instance != null && Farming.DayNightCycle.Instance.IsNight;
            Villagers.VillageManager.Instance?.BefriendAll(summerNight ? 4 : 1);
            RimuruNpc.AddFriendship(summerNight ? 4 : 1);
            P.Say("Le village", summerNight ? "« Ooooh ! » Tout le village lève les yeux vers le ciel d'été. (amitié avec tout le monde)" : "« Oh, un feu d'artifice ! » C'est encore plus beau les nuits d'été.", 4f);
        }

        public static IEnumerator Firework(Vector2 from)
        {
            string[] colors = { "ff6a6a", "ffd24a", "6ad0ff", "b98aff", "7ef0a0" };
            string color = colors[UnityEngine.Random.Range(0, colors.Length)];
            var rocket = P.Game.CreateSprite("Fusée", PlusArt.Ball(color, 4), from, null, 470, lit: false);
            Vector2 top = from + new Vector2(UnityEngine.Random.Range(-0.6f, 0.6f), 4.5f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { rocket.transform.position = Vector2.Lerp(from, top, Mathf.Sqrt(t / 0.8f)); yield return null; }
            UnityEngine.Object.Destroy(rocket.gameObject);
            AudioManager.Play(Sfx.YokaiDie);

            var root = new GameObject("Feu d'artifice");
            root.transform.position = top;
            ColorUtility.TryParseHtmlString("#" + color, out var rgb);
            var l = root.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = rgb;
            l.pointLightOuterRadius = 8f;
            const int N = 28;
            var parts = new SpriteRenderer[N];
            for (int i = 0; i < N; i++) parts[i] = P.Game.CreateSprite("Étincelle", PlusArt.Ball(color, 4), top, root.transform, 470, lit: false);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = t / 1.5f, r = 2.8f * (1f - Mathf.Pow(1f - k, 3f));
                for (int i = 0; i < N; i++)
                {
                    float ang = i * Mathf.PI * 2f / N, rr = r * (i % 2 == 0 ? 1f : 0.6f);
                    parts[i].transform.position = top + new Vector2(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr - k * k * 1.2f);
                    parts[i].color = new Color(1f, 1f, 1f, 1f - k * k);
                }
                l.intensity = 1.6f * (1f - k);
                yield return null;
            }
            UnityEngine.Object.Destroy(root);
        }
    }

    // ====================================================================== Défenses du village

    /// <summary>Tour de garde : la nuit, elle tire des flèches sur les yokai proches.</summary>
    public class GuardTower : MonoBehaviour, IInteractable
    {
        const float Range = 7f;
        float next;

        void Update()
        {
            if (Time.time < next || Network.NetSession.IsClientOnly) return;
            next = Time.time + 1.6f;
            Vector2 top = (Vector2)transform.position + new Vector2(0f, 2.3f);
            var y = Defense.NearestYokai(transform.position, Range);
            if (y == null) return;
            Projectile.Shoot(PlusArt.Arrow(), top, (Vector2)y.transform.position + new Vector2(0f, 0.4f) - top, 12f, Range + 3f, 1);
            AudioManager.Play(Sfx.Swing);
        }

        public string Hint(PlayerInteractor p) => "Tour de garde : elle tire sur les yokai proches";
        public bool Interact(PlayerInteractor p) { P.Say("Tour de garde", "La nuit, un villageois monte la garde et tire sur les yokai à 7 cases à la ronde.", 4f); return true; }
    }

    /// <summary>Piège ofuda : il explose sous un yokai, puis se recharge au matin.</summary>
    public class OfudaTrap : MonoBehaviour
    {
        SpriteRenderer sr;
        int usedDay = -1;

        void Start() => sr = GetComponent<SpriteRenderer>();

        void Update()
        {
            bool armed = usedDay != LifeManager.Day;
            if (sr != null) sr.sprite = PlusArt.Trap(armed);
            if (!armed || Network.NetSession.IsClientOnly) return;
            Vector2 me = (Vector2)transform.position + new Vector2(0f, 0.4f);
            if (Defense.NearestYokai(me, 0.9f) == null) return;
            usedDay = LifeManager.Day;
            Weapons.Wave(me, 1.6f, new Color(1f, 0.45f, 0.3f), 0.4f);
            Weapons.HitAround(me, 1.6f, 3);
        }
    }

    /// <summary>Clochette : elle sonne quand un yokai approche.</summary>
    public class AlarmBell : MonoBehaviour, IInteractable
    {
        float next;

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            var y = Defense.NearestYokai(transform.position, 9f);
            if (y == null) return;
            next = Time.time + 14f;
            AudioManager.Play(Sfx.Coin);
            Vector2 d = y.transform.position - transform.position;
            string side = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? "à l'est" : "à l'ouest") : (d.y > 0 ? "au nord" : "au sud");
            P.Toast($"Ding ding ! Une clochette sonne : un yokai arrive {side} de la cloche.", 3f);
        }

        public string Hint(PlayerInteractor p) => "Clochette : elle sonne quand un yokai approche";
        public bool Interact(PlayerInteractor p) { AudioManager.Play(Sfx.Coin); return true; }
    }

    public static class Defense
    {
        public static Yokai NearestYokai(Vector2 from, float range)
        {
            Yokai best = null;
            foreach (var y in Yokai.All)
            {
                if (y == null || !y.Alive) continue;
                float d = Vector2.Distance(from, y.transform.position);
                if (d < range) { range = d; best = y; }
            }
            return best;
        }
    }

    /// <summary>
    /// La nuit rouge : la dernière nuit de chaque saison, les yokai attaquent en nombre.
    /// Il faut en vaincre assez avant l'aube, seul ou à plusieurs (le compte est commun en coop).
    /// </summary>
    public static class RedMoon
    {
        public static int Killed;
        static int announcedDay;

        /// <summary>Le numéro du soir : une nuit va de 20 h à 6 h, donc sur deux jours.</summary>
        static int NightDay => LifeManager.Hour < 6f ? LifeManager.Day - 1 : LifeManager.Day;
        public static bool IsRedDay(int day) => day > 0 && (day - 1) % LifeManager.SeasonLength == LifeManager.SeasonLength - 1;
        public static bool Active => P.Started && IsRedDay(NightDay) && (LifeManager.Hour >= 20f || LifeManager.Hour < 6f);
        static int Friends => Network.NetSync.Instance != null ? Network.NetSync.Instance.RemoteCount : 0;
        public static int Extra => Active && P.S.redMoonDone != NightDay ? 4 + 2 * Friends : 0;
        public static int Target => 8 + 5 * Friends;

        public static void Tick()
        {
            Farming.DayNightCycle.NightTint = Active ? new Color(1f, 0.55f, 0.55f) : Color.white;
            if (!P.Started) return;
            int day = LifeManager.Day;
            if (IsRedDay(day) && LifeManager.Hour >= 18f && announcedDay != day)
            {
                announcedDay = day;
                Killed = 0;
                P.Say("La lune se lève… rouge", $"Cette nuit, les yokai attaquent en nombre ! Vaincs-en {Target} avant l'aube. Tours, pièges et lanternes t'aideront.", 8f);
            }
        }

        /// <summary>Un yokai vaincu cette nuit (compté par l'hôte, partagé avec les amis).</summary>
        public static void Count(int total)
        {
            if (!Active || P.S.redMoonDone == NightDay) return;
            Killed = total;
            if (Killed < Target) { P.Toast($"Nuit rouge : {Killed}/{Target} yokai", 2f); return; }
            P.S.redMoonDone = NightDay;
            P.Inv?.AddCoins(80);
            P.Give(ItemId.Cristal, 2);
            Skills.AddXp(25);
            Villagers.VillageManager.Instance?.BefriendAll(5);
            AudioManager.Play(Sfx.Spirit);
            P.Say("Le village est sauvé !", "Les yokai reculent et la lune pâlit. (+80 pièces, +2 cristaux, tout le village t'admire)", 7f);
        }
    }
}
