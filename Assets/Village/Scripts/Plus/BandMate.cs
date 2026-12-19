using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;

namespace Village.Plus
{
    /// <summary>
    /// Un coéquipier de la bande, dans le monde : il te suit et se bat selon son talent.
    /// - Archer : tire des flèches de loin, et recule si l'ennemi s'approche.
    /// - Garde : frappe fort au contact ; tant qu'il est debout, tu prends moins de dégâts (voir Band.Guard).
    /// - Soigneur : te soigne (et soigne la bande) régulièrement ; frappe un peu.
    /// - Ninja : rapide, bondit sur l'ennemi, lance des shurikens.
    /// Les ennemis collés à lui l'abîment : à zéro, il est à terre un moment, puis se relève.
    /// Il traverse tout (c'est plus simple pour suivre) et te rejoint s'il est trop loin.
    /// </summary>
    public class BandMate : MonoBehaviour
    {
        public BandMember member;
        public int slot;

        SpriteRenderer body, barBack, barFill;
        CharacterVisual visual;
        int hp;
        float downUntil, nextAttack, nextHeal, nextBlow, nextDash, nextRegen, flashUntil, barUntil;
        bool down;
        Vector2 way = Vector2.down;

        public bool Up => !down;
        int Max => Band.MaxHp(member);
        bool Woken => member.quest >= 3; // talent éveillé (quête finie)

        public static BandMate Spawn(BandMember m, Vector2 at)
        {
            var go = new GameObject($"Coéquipier : {m.name}");
            go.transform.position = at;
            var sr = P.Game.CreateSprite("Corps", null, at, go.transform);
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = sr;
            visual.external = true;
            var look = m.look;
            look.name = m.name;
            visual.Apply(look);
            var mate = go.AddComponent<BandMate>();
            mate.member = m;
            mate.body = sr;
            mate.visual = visual;
            mate.hp = Band.MaxHp(m);
            mate.barBack = P.Game.CreateSprite("Vie (fond)", BandArt.Pixel(), at + new Vector2(-0.5f, 1.7f), go.transform, 395, lit: false);
            mate.barBack.color = new Color(0.1f, 0.05f, 0.1f, 0.8f);
            mate.barBack.transform.localScale = new Vector3(16f, 2f, 1f);
            mate.barFill = P.Game.CreateSprite("Vie", BandArt.Pixel(), at + new Vector2(-0.5f, 1.7f), go.transform, 396, lit: false);
            mate.barFill.color = new Color(0.45f, 0.9f, 0.45f);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { Color.white, new Color(1f, 0.85f, 0.4f) }, 10, 3f, 0.5f, 1f);
            return mate;
        }

        /// <summary>Le matin : reposé, toute sa vie.</summary>
        public void Rest() { hp = Max; down = false; }

        void Update()
        {
            var player = P.Player;
            if (player == null || member == null) return;
            Vector2 p = player.transform.position, pos = transform.position;

            if (Vector2.Distance(pos, p) > 12f) { pos = p + Side() - way * 0.9f; transform.position = pos; } // il te rejoint
            if (VillageGame.UIBlocking || P.Busy) { visual.externalMoving = false; ShowBar(); return; }

            if (down && Time.time >= downUntil)
            {
                down = false;
                hp = Max / 2;
                Sparkles.Burst(pos + new Vector2(0f, 0.6f), new[] { Color.white, new Color(0.6f, 1f, 0.6f) }, 10, 3f, 0.5f, 1f);
            }
            body.color = down ? new Color(1f, 1f, 1f, 0.45f) : Time.time < flashUntil ? new Color(1f, 0.4f, 0.4f) : Color.white;

            IDamageable foe = null;
            Vector2 foePos = default;
            if (!down)
            {
                HealTick(player);
                var list = Band.FoesNear(p, member.talent == 0 ? 8.5f : 7f);
                if (list.Count > 0) { foe = list[0]; foePos = Foes.At(foe); }
                Blows(pos);
                if (Time.time > nextRegen) { nextRegen = Time.time + 4f; if (foe == null && hp < Max) hp++; }
            }

            Vector2 move = Vector2.zero, face = visual.externalFacing;
            float speed = member.talent == 3 ? 5.8f : 4.5f;
            if (foe != null)
            {
                Vector2 to = foePos - pos;
                float d = to.magnitude;
                face = to;
                if (member.talent == 0) // l'archer garde ses distances
                {
                    if (d < 2.2f) move = -to.normalized * 0.8f;
                    else if (d > 6.5f) move = to.normalized;
                    if (d <= 7f) Attack(foe, foePos, pos, d);
                }
                else if (member.talent == 3 && d > 1.4f && d < 5f && Time.time > nextDash)
                {
                    // le ninja bondit derrière l'ennemi
                    nextDash = Time.time + (Woken ? 2.5f : 4f);
                    CombatFx.Ghosts(body);
                    pos = foePos - to.normalized * 0.7f;
                    transform.position = pos;
                    Attack(foe, foePos, pos, 0.7f);
                }
                else if (member.talent == 3 && d > 2f && d < 5.5f) { Attack(foe, foePos, pos, d); move = to.normalized * 0.5f; }
                else if (d <= 1f) Attack(foe, foePos, pos, d);
                else move = to.normalized;
            }
            else move = Follow(p, pos, player);
            if (down) move *= 0.6f;

            transform.position = pos + move * speed * Time.deltaTime;
            bool moving = move.sqrMagnitude > 0.01f;
            visual.externalMoving = moving;
            if (moving && foe == null) face = move;
            if (face.sqrMagnitude > 0.01f) visual.externalFacing = face;
            ShowBar();
        }

        Vector2 Side() => slot == 0 ? new Vector2(-1.1f, 0.35f) : new Vector2(1.1f, 0.35f);

        Vector2 Follow(Vector2 p, Vector2 pos, Village.Player.PlayerInteractor player)
        {
            bool still = !player.Motor.IsMoving;
            if (!still && player.Motor.MoveInput.sqrMagnitude > 0.01f) way = player.Motor.MoveInput.normalized;
            float dist = Vector2.Distance(pos, p);
            if (still && dist > 0.7f && dist < 2.4f) return Vector2.zero; // il ne tourne pas autour de toi
            Vector2 spot = p + Side() - way * 0.9f;
            Vector2 d = spot - pos;
            return d.magnitude > 0.3f ? d.normalized * Mathf.Clamp(d.magnitude, 0f, d.magnitude > 3f ? 1.35f : 1f) : Vector2.zero;
        }

        void Attack(IDamageable foe, Vector2 foePos, Vector2 pos, float d)
        {
            if (Time.time < nextAttack) return;
            int pow = Band.Power(member);
            Vector2 from = pos + new Vector2(0f, 0.6f), aim = foePos + new Vector2(0f, 0.4f) - from;
            switch (member.talent)
            {
                case 0:
                    nextAttack = Time.time + 1.3f - 0.1f * member.weapon;
                    Projectile.Shoot(PlusArt.Arrow(), from, aim, 11f, 8.5f, pow);
                    if (Woken) Projectile.Shoot(PlusArt.Arrow(), from, Quaternion.Euler(0f, 0f, 12f) * aim, 11f, 8.5f, pow);
                    AudioManager.Play(Sfx.Swing);
                    break;
                case 1:
                    nextAttack = Time.time + 1.1f;
                    Hit(foe, foePos, pos, pow, new Color(0.55f, 0.75f, 1f));
                    break;
                case 2:
                    nextAttack = Time.time + 1.4f;
                    Hit(foe, foePos, pos, Mathf.Max(1, pow - 1), new Color(0.6f, 1f, 0.6f));
                    break;
                default:
                    if (d > 1.3f)
                    {
                        nextAttack = Time.time + 1f;
                        Projectile.Shoot(BandArt.Shuriken(), from, aim, 13f, 6f, Mathf.Max(1, pow - 1));
                        AudioManager.Play(Sfx.Swing);
                    }
                    else
                    {
                        nextAttack = Time.time + 0.55f;
                        Hit(foe, foePos, pos, pow, new Color(0.8f, 0.7f, 1f));
                    }
                    break;
            }
            visual.PlayAttack(0.2f);
            Band.AddCharge(member.talent == 3 ? 3f : 5f);
        }

        void Hit(IDamageable foe, Vector2 foePos, Vector2 pos, int pow, Color color)
        {
            foe.TakeHit(pow, pos);
            Sparkles.Burst(foePos + new Vector2(0f, 0.5f), new[] { color, Color.white }, 6, 4f, 0.3f);
            AudioManager.Play(Sfx.Hit);
        }

        /// <summary>Le soigneur : soigne toi et la bande, régulièrement.</summary>
        void HealTick(Village.Player.PlayerInteractor player)
        {
            if (member.talent != 2 || Time.time < nextHeal) return;
            nextHeal = Time.time + Mathf.Max(4f, 11f - 1.5f * member.charm - 0.3f * member.level);
            var health = player.GetComponent<PlayerHealth>();
            bool healed = false;
            if (health != null && !health.IsFull)
            {
                health.Heal(Woken ? 2 : 1);
                healed = true;
                Sparkles.Burst((Vector2)player.transform.position + new Vector2(0f, 0.9f), new[] { new Color(0.5f, 1f, 0.55f), Color.white }, 10, 2.5f, 0.8f, -1.5f);
            }
            foreach (var m in Band.Mates)
                if (m != null && m.Up && m.hp < m.Max) { m.hp = Mathf.Min(m.Max, m.hp + (Woken ? 6 : 3)); healed = true; }
            if (healed) visual.PlayAttack(0.3f);
        }

        /// <summary>Un ennemi collé à lui l'abîme.</summary>
        void Blows(Vector2 pos)
        {
            if (Time.time < nextBlow) return;
            foreach (var y in Yokai.All)
                if (y != null && y.Alive && !y.puppet && Vector2.Distance(y.transform.position, pos) < 0.8f) { Hurt(2); return; }
            foreach (var c in Realms.RealmCreature.All)
                if (c != null && c.IsEnemy && Vector2.Distance(c.transform.position, pos) < 0.9f) { Hurt(2); return; }
        }

        /// <summary>Il prend un coup (aussi appelé par le rival).</summary>
        public void Hurt(int amount)
        {
            if (down) return;
            nextBlow = Time.time + 1.5f;
            hp -= Mathf.Max(1, amount - member.armor / 2);
            flashUntil = Time.time + 0.15f;
            barUntil = Time.time + 3f;
            if (hp > 0) return;
            hp = 0;
            down = true;
            downUntil = Time.time + 15f;
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { new Color(0.7f, 0.7f, 0.8f), Color.white }, 12, 3f, 0.6f, -1f);
            P.Toast($"{member.name} est à terre ! Il se relève dans un moment.", 2.5f);
        }

        void ShowBar()
        {
            bool show = hp < Max && (Time.time < barUntil || down || hp < Max / 2);
            barBack.enabled = barFill.enabled = show;
            if (!show) return;
            float k = Max > 0 ? Mathf.Clamp01((float)hp / Max) : 0f;
            barFill.transform.localScale = new Vector3(16f * k, 2f, 1f);
            barFill.color = k < 0.3f ? new Color(1f, 0.45f, 0.4f) : new Color(0.45f, 0.9f, 0.45f);
        }

        // ------------------------------------------------------------------ L'attaque combinée

        public void Combo(Vector2 at)
        {
            float k = Woken ? 1.5f : 1f;
            int pow = Mathf.RoundToInt((Band.Power(member) + 2) * k);
            var foes = Band.FoesNear(at, 6f);
            var health = P.Player != null ? P.Player.GetComponent<PlayerHealth>() : null;
            visual.PlayAttack(0.4f);
            switch (member.talent)
            {
                case 0: // une pluie de flèches tombe du ciel
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 target = i < foes.Count ? Foes.At(foes[i]) + new Vector2(0f, 0.3f) : at + Random.insideUnitCircle * 3f;
                        Vector2 from = target + new Vector2(0.6f, 6f);
                        Projectile.Shoot(PlusArt.Arrow(), from, target - from, 16f, 6.4f, pow);
                    }
                    break;
                case 1: // une onde qui repousse tout
                    Weapons.Wave(at, 3f, new Color(1f, 0.85f, 0.4f), 0.4f);
                    Yokai.Heavy = true;
                    foreach (var f in foes) if (Vector2.Distance(Foes.At(f), at) < 3f) f.TakeHit(pow, at);
                    Yokai.Heavy = false;
                    health?.Protect(2.5f);
                    break;
                case 2: // une lumière qui soigne et brûle les yokai
                    Weapons.Wave(at, 3.5f, new Color(0.55f, 1f, 0.6f), 0.5f);
                    health?.Heal(Woken ? 8 : 5);
                    foreach (var f in foes) if (Vector2.Distance(Foes.At(f), at) < 3.5f) f.TakeHit(Mathf.Max(1, pow - 2), at);
                    foreach (var m in Band.Mates) if (m != null) { m.hp = m.Max; m.down = false; }
                    break;
                default: // le ninja frappe tout le monde, d'ombre en ombre
                    StartCoroutine(Blink(foes, pow + (Woken ? 2 : 0)));
                    break;
            }
        }

        IEnumerator Blink(List<IDamageable> foes, int pow)
        {
            int n = 0;
            foreach (var f in foes)
            {
                if (n++ >= 5) break;
                if (!(f is Component c) || c == null || !f.Alive) continue;
                Vector2 at = Foes.At(f);
                CombatFx.Ghosts(body);
                transform.position = at + new Vector2(0.6f, 0f);
                Yokai.Heavy = true;
                f.TakeHit(pow, at + new Vector2(0.6f, 0f));
                Yokai.Heavy = false;
                Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { new Color(0.8f, 0.7f, 1f), Color.white }, 8, 5f, 0.3f);
                AudioManager.Play(Sfx.Hit);
                yield return new WaitForSeconds(0.12f);
            }
        }
    }
}
