using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Player;
using Village.Spirits;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les douze techniques de l'arbre : de vrais pouvoirs, qu'on déclenche avec une touche (X, V, T) ou un bouton sur téléphone.
    /// On en équipe trois à la fois (Journal → Compétences → Techniques). Chaque rang les rend plus fortes et plus rapides à revenir.
    /// </summary>
    public static class Techniques
    {
        public const int Slots = 3;
        public static readonly string[] Keys = { "X", "V", "T" };

        /// <summary>L'arbre des techniques : mêmes branches que les talents, du tronc vers la cime.</summary>
        public static readonly string[] Branches = { "Lame", "Vie", "Vent", "Esprit" };
        public static readonly Skill[,] Tree =
        {
            { Skill.Tourbillon, Skill.Croissant, Skill.Dragon },
            { Skill.Source, Skill.Bouclier, Skill.Renaissance },
            { Skill.PasOmbre, Skill.Foudre, Skill.Temps },
            { Skill.Racines, Skill.PluieDeFeu, Skill.Meute },
        };

        public static bool Is(Skill s) => (int)s >= PlusState.PassiveCount;

        static readonly float[] Cooldowns = { 9f, 8f, 18f, 30f, 25f, 120f, 7f, 14f, 30f, 14f, 18f, 35f };
        /// <summary>Le temps de recharge, en secondes (10 % de moins par rang après le premier).</summary>
        public static float Cooldown(Skill s) => Cooldowns[(int)s - PlusState.PassiveCount] * (1f - 0.1f * Mathf.Max(0, Skills.Rank(s) - 1)) * (1f - Arsenal.Haste);

        static readonly float[] ready = new float[PlusState.SkillCount];
        public static float Left(Skill s) => Mathf.Max(0f, ready[(int)s] - Time.time);

        static MonoBehaviour Runner => PlusManager.Instance;
        static Vector2 Hand(PlayerInteractor p) => (Vector2)p.transform.position + new Vector2(0f, 0.5f);

        // ------------------------------------------------------------------ S'équiper

        /// <summary>La technique d'un emplacement (null = vide).</summary>
        public static Skill? At(int slot)
        {
            int v = P.S.techs[slot] - 1;
            return v >= PlusState.PassiveCount && v < PlusState.SkillCount && P.S.skills[v] > 0 ? (Skill?)v : null;
        }

        public static int SlotOf(Skill s) { for (int i = 0; i < Slots; i++) if (At(i) == s) return i; return -1; }

        public static void Equip(Skill s, int slot)
        {
            if (Skills.Rank(s) == 0) return;
            int old = SlotOf(s);
            if (old == slot) { P.S.techs[slot] = 0; return; } // un deuxième appui la retire
            if (old >= 0) P.S.techs[old] = P.S.techs[slot];   // on échange
            P.S.techs[slot] = (int)s + 1;
            AudioManager.Play(Sfx.Click);
        }

        /// <summary>Une technique tout juste apprise va dans le premier emplacement libre.</summary>
        public static void Learned(Skill s)
        {
            for (int i = 0; i < Slots; i++)
                if (At(i) == null) { P.S.techs[i] = (int)s + 1; P.Toast($"Technique apprise : {Skills.All[(int)s].name} ! (touche {Keys[i]})", 4f); return; }
            P.Toast($"Technique apprise : {Skills.All[(int)s].name} ! Choisis sa touche dans l'arbre.", 4f);
        }

        public static void ReadKeys(PlayerInteractor p)
        {
            for (int i = 0; i < Slots; i++) if (P.Pressed(Keys[i].ToLower())) Use(p, i);
        }

        /// <summary>Une autre partie est chargée.</summary>
        public static void Reset()
        {
            System.Array.Clear(ready, 0, ready.Length);
            reviveUntil = 0f;
        }

        // ------------------------------------------------------------------ Se servir d'une technique

        public static void Use(PlayerInteractor p, int slot)
        {
            if (p == null || VillageGame.UIBlocking) return;
            var t = At(slot);
            if (t == null) { P.Toast($"Aucune technique sur la touche {Keys[slot]} : Journal (J) → Compétences → Techniques.", 3f); return; }
            var s = t.Value;
            if (Left(s) > 0f) { P.Toast($"{Skills.All[(int)s].name} : encore {Mathf.CeilToInt(Left(s))} s", 1f); return; }
            if (Interiors.InteriorManager.Inside) { P.Toast("Pas à l'intérieur ! Tu vas casser la vaisselle.", 2f); return; }
            if (!Cast(s, p)) return;
            ready[(int)s] = Time.time + Cooldown(s);
            p.GetComponent<CharacterVisual>()?.PlayAttack(0.35f);
            AudioManager.Play(Sfx.Spirit);
        }

        static readonly Color Steel = new Color(0.75f, 0.95f, 1f), Fire = new Color(1f, 0.55f, 0.2f), Gold = new Color(1f, 0.88f, 0.4f), Leaf = new Color(0.55f, 0.95f, 0.45f), Violet = new Color(0.75f, 0.55f, 1f);

        /// <returns>Faux si la technique n'a pas pu partir (elle n'est pas dépensée).</returns>
        static bool Cast(Skill s, PlayerInteractor p)
        {
            int rank = Mathf.Max(1, Skills.Rank(s)), dmg = Skills.RollDamage();
            var health = p.GetComponent<PlayerHealth>();
            Vector2 me = Hand(p);
            var target = Weapons.Nearest(me, 9f);
            Vector2 aim = target != null ? ((Vector2)target.position + new Vector2(0f, 0.4f) - me).normalized : p.Motor.Facing.normalized;
            switch (s)
            {
                case Skill.Tourbillon: Runner.StartCoroutine(Whirl(p, dmg, 4 + rank * 2)); return true;
                case Skill.Croissant: Runner.StartCoroutine(Crescents(p, aim, dmg + rank, rank)); return true;
                case Skill.Dragon: Runner.StartCoroutine(DragonRoar(me, aim, dmg + 2 + rank)); return true;

                case Skill.Source:
                    if (health == null || health.IsFull) { P.Toast("Tes cœurs sont déjà pleins."); return false; }
                    Runner.StartCoroutine(Spring(p, health, 6 + rank * 3));
                    return true;
                case Skill.Bouclier:
                    float seconds = 2f + rank;
                    health?.Protect(seconds);
                    Runner.StartCoroutine(Orb(p.transform, seconds));
                    return true;
                case Skill.Renaissance:
                    reviveUntil = Time.time + 30f + rank * 15f;
                    Sparkles.Burst(me, new[] { Gold, Fire, Color.white }, 40, 5f, 1.4f, -2f);
                    P.Toast($"La flamme de renaissance veille sur toi ({30 + rank * 15} s).", 3f);
                    return true;

                case Skill.PasOmbre:
                    if (target == null) { P.Toast("Aucun ennemi assez proche."); return false; }
                    ShadowStep(p, target, health, dmg + 1 + rank * 2);
                    return true;
                case Skill.Foudre:
                    var near = Foes.Near(me, 9f);
                    if (near.Count == 0) { P.Toast("Aucun ennemi assez proche."); return false; }
                    Runner.StartCoroutine(Bolts(me, dmg + 1, 3 + rank * 2));
                    return true;
                case Skill.Temps:
                    Runner.StartCoroutine(Freeze(me, 3f + rank));
                    return true;

                case Skill.Racines: Runner.StartCoroutine(Roots(target != null ? (Vector2)target.position : me + aim * 2.5f, Mathf.Max(1, dmg / 2), 2.4f + rank * 0.3f)); return true;
                case Skill.PluieDeFeu:
                    if (!FoxReady()) return false;
                    Runner.StartCoroutine(FireRain(p, dmg + rank, 7 + rank * 3));
                    return true;
                default:
                    if (!FoxReady()) return false;
                    for (int i = 0; i < 2 + rank; i++) SpiritFox.Call(p, i, dmg, 9f);
                    return true;
            }
        }

        static bool FoxReady()
        {
            if (SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended) return true;
            P.Toast("Cette technique demande l'aide de Kurama : deviens d'abord son ami.", 3f);
            return false;
        }

        /// <summary>Un petit temps d'arrêt sans frapper quand un menu ou une scène est ouvert.</summary>
        static WaitForSeconds Beat(float s) => new WaitForSeconds(s);

        static IEnumerator Whirl(PlayerInteractor p, int dmg, int turns)
        {
            for (int i = 0; i < turns && p != null; i++)
            {
                float a = i * 110f * Mathf.Deg2Rad;
                CombatFx.Slash(p.transform, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 1.9f, Steel, i % 2 == 0 ? 1 : -1);
                Weapons.Wave(Hand(p), 2.2f, Steel, 0.2f);
                Weapons.HitAround(Hand(p), 2.2f, dmg, i == turns - 1);
                AudioManager.Play(Sfx.Swing);
                yield return Beat(0.15f);
            }
        }

        static IEnumerator Crescents(PlayerInteractor p, Vector2 aim, int dmg, int rank)
        {
            for (int i = 0; i < 2 + rank && p != null; i++)
            {
                var pr = Projectile.Shoot(CombatFx.Crescent(), Hand(p), aim, 13f, 10f, dmg, pierce: true, radius: 0.9f);
                pr.transform.localScale = Vector3.one * 1.6f;
                var sr = pr.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = Steel;
                AudioManager.Play(Sfx.Swing);
                yield return Beat(0.14f);
            }
        }

        static IEnumerator DragonRoar(Vector2 from, Vector2 aim, int dmg)
        {
            CombatFx.Shake(0.3f);
            AudioManager.Play(Sfx.Drum);
            for (int i = 0; i < 8; i++)
            {
                Vector2 at = from + aim * (1.4f + i * 1.15f) + new Vector2(-aim.y, aim.x) * Mathf.Sin(i * 1.1f) * 0.9f; // il ondule
                Weapons.Wave(at, 1.8f, Fire, 0.35f);
                Sparkles.Burst(at, new[] { Fire, Gold, Color.white }, 14, 5f, 0.6f, -3f);
                Weapons.HitAround(at, 1.7f, dmg, true);
                foreach (var d in Foes.Near(at, 1.9f)) (d as IAfflicted)?.Burn(3);
                yield return Beat(0.07f);
            }
            CombatFx.Shake(0.2f);
        }

        static IEnumerator Spring(PlayerInteractor p, PlayerHealth health, int quarters)
        {
            for (int i = 0; i < quarters && health != null; i++)
            {
                health.Heal(1);
                if (i % 2 == 0) Sparkles.Burst(Hand(p), new[] { Leaf, Color.white, new Color(0.6f, 0.95f, 1f) }, 5, 2f, 0.8f, -2f);
                yield return Beat(0.14f);
            }
        }

        static IEnumerator Orb(Transform who, float seconds)
        {
            var sr = P.Game.CreateSprite("Bouclier d'esprit", PlusArt.Ring(), who.position, who, 331, lit: false);
            sr.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            for (float t = 0f; t < seconds && sr != null; t += Time.deltaTime)
            {
                float left = seconds - t;
                sr.transform.localScale = Vector3.one * (0.62f + 0.04f * Mathf.Sin(Time.time * 8f));
                sr.color = new Color(0.55f, 0.9f, 1f, left < 1f && Mathf.FloorToInt(Time.time * 10f) % 2 == 0 ? 0.25f : 0.85f); // il clignote avant de partir
                yield return null;
            }
            if (sr != null) Object.Destroy(sr.gameObject);
        }

        static float reviveUntil;
        /// <summary>À zéro cœur : la flamme de renaissance rend la moitié des cœurs, une seule fois.</summary>
        public static bool TryRevive(PlayerHealth h)
        {
            if (Time.time > reviveUntil) return false;
            reviveUntil = 0f;
            h.Heal(h.MaxQuarters / 2);
            h.Protect(2.5f);
            Vector2 at = h.transform.position;
            Weapons.Wave(at, 4f, Gold, 0.6f);
            Weapons.HitAround(at, 4f, Skills.Damage + 3, true);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { Gold, Fire, Color.white }, 50, 7f, 1.2f, -2f);
            CombatFx.Stop(0.15f);
            AudioManager.Play(Sfx.Spirit);
            P.Toast("Renaissance ! Tu te relèves dans les flammes.", 3f);
            return true;
        }

        static void ShadowStep(PlayerInteractor p, Transform target, PlayerHealth health, int dmg)
        {
            Vector2 from = p.transform.position, foe = target.position, dir = (foe - from).normalized;
            Vector2 to = foe + dir * 1.1f;
            // Dans le dos de l'ennemi, sinon à côté, sinon devant
            foreach (float turn in new[] { 0f, 60f, -60f, 120f, -120f, 180f })
            {
                Vector2 spot = foe + (Vector2)(Quaternion.Euler(0f, 0f, turn) * dir) * 1.2f;
                bool free = true;
                foreach (var c in Physics2D.OverlapCircleAll(spot + new Vector2(0f, 0.2f), 0.25f))
                    if (!c.isTrigger && c.GetComponentInParent<PlayerInteractor>() != p && c.GetComponentInParent<IDamageable>() == null) free = false;
                if (!free) continue;
                to = spot;
                break;
            }
            CombatFx.Ghosts(p.GetComponent<CharacterVisual>()?.target);
            Sparkles.Burst(from + new Vector2(0f, 0.5f), new[] { Violet, new Color(0.2f, 0.12f, 0.3f) }, 16, 4f, 0.5f);
            health?.Protect(0.6f);
            p.transform.position = to;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
            CombatFx.Slash(p.transform, (foe - to).normalized, 1.8f, Violet, 1);
            Weapons.HitAround(foe + new Vector2(0f, 0.3f), 1f, dmg, true);
            CombatFx.Stop(0.1f);
            CombatFx.Shake(0.15f);
        }

        static IEnumerator Bolts(Vector2 from, int dmg, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var near = Foes.Near(from, 10f);
                if (near.Count == 0) yield break;
                var d = near[i % near.Count];
                Vector2 at = Foes.At(d);
                var sr = P.Game.CreateSprite("Éclair", CombatFx.Lane(), at + new Vector2(0f, 9f), null, 345, lit: false);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
                sr.transform.localScale = new Vector3(9f, 0.55f, 1f);
                sr.color = new Color(1f, 0.95f, 0.55f);
                Object.Destroy(sr.gameObject, 0.12f);
                d.TakeHit(dmg, at + new Vector2(0f, 1f));
                Weapons.Wave(at, 1.4f, Gold, 0.25f);
                Sparkles.Burst(at + new Vector2(0f, 0.4f), new[] { Gold, Color.white }, 10, 6f, 0.35f);
                AudioManager.Play(Sfx.Hit);
                CombatFx.Shake(0.1f);
                yield return Beat(0.16f);
            }
        }

        static IEnumerator Freeze(Vector2 from, float seconds)
        {
            Weapons.Wave(from, 10f, new Color(0.7f, 0.85f, 1f), 0.8f);
            CombatFx.Stop(0.25f, 0.2f);
            for (float t = 0f; t < seconds; t += 0.4f)
            {
                if (P.Player == null) yield break;
                foreach (var d in Foes.Near(P.Player.transform.position, 11f)) (d as IAfflicted)?.Chill(0.9f);
                // Les flammes ennemies s'éteignent
                foreach (var f in SpiritFlame.All.ToArray())
                    if (f != null) { Sparkles.Burst(f.transform.position, new[] { Color.white, new Color(0.7f, 0.85f, 1f) }, 4, 2f, 0.4f); Object.Destroy(f.gameObject); }
                yield return Beat(0.4f);
            }
        }

        static IEnumerator Roots(Vector2 at, int dmg, float radius)
        {
            for (int i = 0; i < 8; i++)
            {
                Weapons.Wave(at, radius, Leaf, 0.45f);
                for (int k = 0; k < 5; k++) Sparkles.Burst(at + Random.insideUnitCircle * radius, new[] { Leaf, new Color(0.45f, 0.3f, 0.2f) }, 3, 2.5f, 0.5f, 5f, 0.14f, true);
                foreach (var d in Foes.Near(at, radius + 0.3f))
                {
                    (d as IAfflicted)?.Chill(1f);
                    d.TakeHit(dmg, at);
                }
                yield return Beat(0.5f);
            }
        }

        static IEnumerator FireRain(PlayerInteractor p, int dmg, int drops)
        {
            for (int i = 0; i < drops && p != null; i++)
            {
                var near = Foes.Near(Hand(p), 8f);
                Vector2 at = near.Count > 0 ? Foes.At(near[Random.Range(0, near.Count)]) + Random.insideUnitCircle * 0.5f : (Vector2)p.transform.position + Random.insideUnitCircle * 4f;
                Runner.StartCoroutine(FireDrop(at, dmg));
                yield return Beat(0.16f);
            }
        }

        static IEnumerator FireDrop(Vector2 at, int dmg)
        {
            var sr = P.Game.CreateSprite("Braise de Kurama", CombatFx.Flame(), at + new Vector2(1.5f, 7f), null, 345, lit: false);
            sr.color = Fire;
            sr.transform.localScale = Vector3.one * 1.5f;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { sr.transform.position = Vector2.Lerp(at + new Vector2(1.5f, 7f), at, t / 0.4f); yield return null; }
            Object.Destroy(sr.gameObject);
            Weapons.Wave(at, 1.4f, Fire, 0.3f);
            Sparkles.Burst(at, new[] { Fire, Gold }, 10, 5f, 0.5f, -2f);
            Weapons.HitAround(at, 1.4f, dmg);
            foreach (var d in Foes.Near(at, 1.5f)) (d as IAfflicted)?.Burn(2);
        }

        // ------------------------------------------------------------------ Icônes (16 x 16)

        static readonly Dictionary<Skill, Sprite> icons = new Dictionary<Skill, Sprite>();
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        public static Sprite Icon(Skill s)
        {
            if (icons.TryGetValue(s, out var made) && made != null) return made;
            var c = new PixelCanvas(16, 16);
            switch (s)
            {
                case Skill.Tourbillon:
                    for (int i = 0; i < 40; i++) { float a = i * 0.33f, r = 1f + i * 0.14f; c.Rect(Mathf.RoundToInt(7.5f + Mathf.Cos(a) * r), Mathf.RoundToInt(7.5f + Mathf.Sin(a) * r), 2, 2, H(i > 26 ? "ffffff" : i > 12 ? "a8e4ff" : "5aa0e0")); }
                    break;
                case Skill.Croissant:
                    c.Ellipse(7f, 8f, 6.5f, 6.5f, H("bff0ff")).Ellipse(4.6f, 8f, 5.6f, 5.6f, default(Color32)).Rect(12, 7, 2, 3, H("ffffff"));
                    break;
                case Skill.Dragon:
                    c.Ellipse(7f, 8f, 5f, 4f, H("d0402e")).Ellipse(11f, 6.5f, 3.6f, 2.4f, H("ff7a4a")).Rect(4, 11, 2, 4, H("ffe08a")).Rect(7, 11, 2, 4, H("ffe08a")).Rect(8, 8, 2, 2, H("fff04a")).Rect(12, 3, 1, 2, H("ffffff")).Rect(10, 3, 1, 2, H("ffffff")).Rect(1, 5, 3, 5, H("ffcf4a"));
                    break;
                case Skill.Source:
                    for (int y = 0; y < 6; y++) c.Rect(8 - (6 - y) / 2, 8 + y, 6 - y, 1, H("7ad0ff"));
                    c.Ellipse(8f, 6f, 4.6f, 4.4f, H("4aa8e8")).Ellipse(6.5f, 7f, 1.4f, 1.6f, H("ffffff")).Rect(7, 4, 2, 4, H("d8ffe0")).Rect(6, 5, 4, 2, H("d8ffe0"));
                    break;
                case Skill.Bouclier: c.Ellipse(8f, 8f, 7f, 7f, H("4a9ad0")).Ellipse(8f, 8f, 5.6f, 5.6f, H("8ae0ff")).Ellipse(8f, 8f, 4f, 4f, H("d4f8ff")).Ellipse(6f, 10f, 1.4f, 1.4f, H("ffffff")); break;
                case Skill.Renaissance:
                    c.Ellipse(8f, 6f, 5f, 5f, H("e0602a")).Ellipse(8f, 5.4f, 3.4f, 3.6f, H("ffb04a")).Ellipse(8f, 5f, 1.8f, 2.2f, H("fff6c0"));
                    foreach (int x in new[] { 3, 7, 11 }) c.Rect(x, x == 7 ? 10 : 8, 2, x == 7 ? 5 : 4, H("e0602a"));
                    break;
                case Skill.PasOmbre: c.Ellipse(6f, 8f, 4f, 6f, H("3a2858")).Ellipse(10f, 8f, 4f, 6f, H("7a58c0")).Rect(9, 9, 1, 2, H("ffe04a")).Rect(12, 9, 1, 2, H("ffe04a")).Rect(1, 4, 3, 1, H("b89aff")).Rect(1, 8, 2, 1, H("b89aff")); break;
                case Skill.Foudre: for (int i = 0; i < 7; i++) c.Rect(9 - i / 2, 14 - i, 3, 1, H("fff6a0")).Rect(8 - i / 2, 7 - i, 3, 1, H("ffd24a")); c.Rect(5, 7, 7, 2, H("fff6a0")); break;
                case Skill.Temps: c.Ellipse(8f, 8f, 7f, 7f, H("6a7ad0")).Ellipse(8f, 8f, 5.6f, 5.6f, H("f0f4ff")).Rect(7, 8, 2, 5, H("34407c")).Rect(8, 7, 4, 2, H("34407c")).Rect(7, 14, 2, 1, H("ffffff")); break;
                case Skill.Racines: for (int i = 0; i < 12; i++) c.Rect(4 + Mathf.RoundToInt(2f * Mathf.Sin(i * 0.8f)), 1 + i, 2, 1, H("6a4630")).Rect(10 + Mathf.RoundToInt(2f * Mathf.Sin(i * 0.8f + 2f)), 1 + i, 2, 1, H("8a5f3c")); c.Ellipse(4f, 13f, 3f, 2f, H("6ccb5a")).Ellipse(11f, 13.4f, 3f, 2f, H("a8e87a")); break;
                case Skill.PluieDeFeu: foreach (var (x, y) in new[] { (4, 3), (9, 6), (6, 10) }) c.Ellipse(x, y, 2.6f, 2.6f, H("ff7a2a")).Ellipse(x, y - 0.4f, 1.4f, 1.4f, H("ffe48a")).Rect(x + 1, y + 2, 1, 2, H("ffb04a")).Rect(x + 2, y + 4, 1, 1, H("ffb04a")); break;
                default: // la meute : un renard et son étoile
                    c.Ellipse(8f, 6f, 5f, 4.4f, H("8ae0ff"));
                    for (int i = 0; i < 4; i++) c.Rect(3 + i / 2, 9 + i, 3 - i / 2, 1, H("8ae0ff")).Rect(10, 9 + i, 3 - i / 2, 1, H("8ae0ff"));
                    c.Rect(5, 6, 2, 2, H("1b3a5c")).Rect(9, 6, 2, 2, H("1b3a5c")).Rect(7, 3, 2, 1, H("1b3a5c")).Rect(4, 3, 2, 1, H("ffffff")).Rect(10, 3, 2, 1, H("ffffff"));
                    break;
            }
            return icons[s] = c.Outline(H("1b1626")).ToSprite("Technique " + s, new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>Un renard de lumière de la meute : il court d'un ennemi à l'autre et mord, puis s'efface.</summary>
    public class SpiritFox : MonoBehaviour
    {
        PlayerInteractor owner;
        SpriteRenderer sr;
        int index, damage;
        float until, nextBite;

        public static void Call(PlayerInteractor p, int index, int damage, float seconds)
        {
            Vector2 at = (Vector2)p.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, index * 72f) * Vector2.right) * 1.2f;
            var body = P.Game.CreateSprite("Renard de lumière", KuramaArt.Frame(0, 1, KuramaArt.Run), at, null, 0, lit: false);
            var f = body.gameObject.AddComponent<SpiritFox>();
            f.owner = p;
            f.sr = body;
            f.index = index;
            f.damage = damage;
            f.until = Time.time + seconds;
            f.nextBite = Time.time + 0.2f + index * 0.1f;
            Sparkles.Burst(at + new Vector2(0f, 0.4f), new[] { new Color(0.5f, 0.9f, 1f), Color.white }, 14, 4f, 0.6f);
        }

        void Update()
        {
            float left = until - Time.time;
            if (left <= 0f || owner == null)
            {
                Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.4f), new[] { new Color(0.5f, 0.9f, 1f), Color.white }, 10, 3f, 0.6f, -1f);
                Destroy(gameObject);
                return;
            }
            if (VillageGame.UIBlocking) return;
            Vector2 pos = transform.position, me = owner.transform.position;
            var near = Foes.Near(me, 9f);
            IDamageable foe = near.Count > 0 ? near[index % near.Count] : null;
            Vector2 goal = foe != null ? Foes.At(foe) : me + (Vector2)(Quaternion.Euler(0f, 0f, index * 72f + Time.time * 90f) * Vector2.right) * 1.6f;
            Vector2 d = goal - pos;
            if (foe != null && d.magnitude < 0.9f && Time.time > nextBite)
            {
                nextBite = Time.time + 0.6f;
                foe.TakeHit(damage, pos);
                Sparkles.Burst(goal + new Vector2(0f, 0.5f), new[] { new Color(0.5f, 0.9f, 1f), Color.white }, 6, 4f, 0.3f);
                AudioManager.Play(Sfx.Hit);
            }
            if (d.magnitude > (foe != null ? 0.6f : 0.15f)) transform.position = pos + Vector2.ClampMagnitude(d, 1f) * 9f * Time.deltaTime;
            if (Mathf.Abs(d.x) > 0.1f) sr.flipX = FacesRight ? d.x < 0f : d.x > 0f;
            sr.sprite = KuramaArt.Frame(0, 1, KuramaArt.Run + Mathf.FloorToInt(Time.time * 12f + index) % 4);
            sr.color = new Color(0.55f, 0.92f, 1f, Mathf.Clamp01(left) * 0.85f);
        }

        const bool FacesRight = true;
    }

    /// <summary>Les trois techniques équipées, en bas à droite : icône, touche, et temps de recharge. Sur téléphone, ce sont des boutons.</summary>
    public class TechniqueBar : MonoBehaviour
    {
        static readonly Vector2[] Desk = { new Vector2(-250f, 116f), new Vector2(-160f, 116f), new Vector2(-70f, 116f) };
        static readonly Vector2[] Finger = { new Vector2(-585f, 215f), new Vector2(-565f, 365f), new Vector2(-400f, 420f) };

        GameObject root;
        readonly Image[] icons = new Image[3], shades = new Image[3];
        readonly RectTransform[] boxes = new RectTransform[3];
        readonly Text[] texts = new Text[3], keys = new Text[3];
        bool touch;

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("Techniques", 6);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var b = UIFactory.MakeButton(canvas.transform, null, () => Techniques.Use(P.Player, slot), 20, "Technique " + (i + 1));
                var nav = b.navigation;
                nav.mode = Navigation.Mode.None; // la barre d'espace ne doit pas la déclencher
                b.navigation = nav;
                var img = b.GetComponent<Image>();
                img.sprite = UIArt.Round();
                img.type = Image.Type.Simple;
                img.color = new Color(0.36f, 0.28f, 0.56f, 0.92f);
                boxes[i] = b.GetComponent<RectTransform>();
                icons[i] = UIFactory.Icon(b.transform, "Icône", null);
                icons[i].rectTransform.Stretch(17f);
                shades[i] = UIFactory.Panel(b.transform, "Recharge", new Color(0.05f, 0.03f, 0.1f, 0.72f));
                shades[i].sprite = UIArt.Round();
                shades[i].raycastTarget = false;
                shades[i].rectTransform.Stretch();
                texts[i] = UIFactory.Label(b.transform, "", 30);
                texts[i].rectTransform.Stretch();
                texts[i].raycastTarget = false;
                keys[i] = UIFactory.Label(b.transform, Techniques.Keys[i], 20, TextAnchor.LowerRight);
                keys[i].color = UIFactory.Gold;
                keys[i].raycastTarget = false;
                keys[i].rectTransform.Stretch(2f);
            }
            Place(false);
        }

        void Place(bool finger)
        {
            touch = finger;
            for (int i = 0; i < 3; i++)
            {
                boxes[i].Place(new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), finger ? Finger[i] : Desk[i], Vector2.one * (finger ? 120f : 80f));
                keys[i].enabled = !finger;
            }
        }

        void Update()
        {
            bool show = P.Started && P.Player != null && !VillageGame.UIBlocking && !Interiors.InteriorManager.Inside && (BuildMode.Instance == null || !BuildMode.Instance.HasSelection);
            if (root.activeSelf != show) root.SetActive(show);
            if (!show) return;
            bool finger = HUD.Instance != null && HUD.Instance.Touch;
            if (finger != touch) Place(finger);
            for (int i = 0; i < 3; i++)
            {
                var s = Techniques.At(i);
                boxes[i].gameObject.SetActive(s != null);
                if (s == null) continue;
                icons[i].sprite = Techniques.Icon(s.Value);
                float left = Techniques.Left(s.Value);
                shades[i].enabled = left > 0f;
                texts[i].text = left > 0f ? Mathf.CeilToInt(left).ToString() : "";
            }
        }
    }
}
