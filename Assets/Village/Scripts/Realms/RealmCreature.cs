using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Player;
using Village.Plus;
using Village.UI;

namespace Village.Realms
{
    public enum CreatureMode
    {
        Hostile,   // créature ensorcelée : elle t'attaque
        Boss,      // un grand ennemi
        Wild,      // créature du monde sauvage : elle se promène, on peut la capturer
        Companion, // créature capturée qui te suit et se bat avec toi
        Helper,    // créature capturée qui vit au village
    }

    /// <summary>
    /// Une créature du monde des esprits (ou une créature capturée, au village).
    /// Elle se déplace avec un PlayerMotor, comme le joueur et les yokai.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class RealmCreature : MonoBehaviour, IAfflicted, Plus.IStunnable
    {
        public CreatureInfo info;
        public CreatureMode mode;
        public int hp, maxHp, damage;
        public Vector2 home;
        /// <summary>Plus grande que les autres (une évolution, la cible d'un contrat).</summary>
        public float grow = 1f;
        /// <summary>Elle appartient à un dresseur de l'arène : elle n'est pas ensorcelée.</summary>
        public bool rival;
        public bool Evolved { get; private set; }

        /// <summary>Elle change de forme.</summary>
        public void Evolve()
        {
            if (Evolved) return;
            Evolved = true;
            frames = Evolution.Frames(info.id);
            sr.sprite = frames[0];
            grow *= 1.35f;
        }

        public static readonly List<RealmCreature> All = new List<RealmCreature>();

        /// <summary>Un monstre (ou un grand ennemi) vient d'être vaincu.</summary>
        public static event System.Action<RealmCreature> Defeated;

        PlayerMotor motor;
        SpriteRenderer sr;
        Sprite[] frames;
        SpriteRenderer barBack, barFill;
        float animTime, flashUntil, nextContact, nextAttack, wanderTimer, angryUntil, fleeUntil, barUntil;
        Vector2 wanderTarget, velocity;
        bool leaving;

        public bool Alive => hp > 0 && !leaving && (mode == CreatureMode.Hostile || mode == CreatureMode.Boss || mode == CreatureMode.Wild);
        public bool IsEnemy => !leaving && hp > 0 && (mode == CreatureMode.Hostile || mode == CreatureMode.Boss);
        public float HpRatio => maxHp > 0 ? (float)hp / maxHp : 0f;

        static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDestroy() => All.Remove(this);

        // ------------------------------------------------------------------ Création

        /// <summary>Crée une créature dans le monde.</summary>
        public static RealmCreature Spawn(CreatureInfo info, CreatureMode mode, Vector2 pos, Transform parent, float hpMult = 1f, float dmgMult = 1f)
        {
            var go = new GameObject(info.name);
            if (parent != null) go.transform.SetParent(parent);
            go.transform.position = pos;
            var body = VillageGame.Instance.CreateSprite("Corps", null, pos, go.transform);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = mode == CreatureMode.Boss ? 20f : 2f;
            bool ghost = mode == CreatureMode.Companion || mode == CreatureMode.Helper;
            if (ghost) rb.bodyType = RigidbodyType2D.Kinematic; // les amis ne bousculent personne

            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            bool boss = mode == CreatureMode.Boss;
            float foot = boss ? Mathf.Clamp(info.size * 0.45f, 1.2f, 2.2f) : Mathf.Clamp(0.3f + info.size * 0.3f, 0.6f, 1.2f);
            col.size = new Vector2(foot, boss ? 0.8f : 0.32f);
            col.offset = new Vector2(0f, boss ? 0.4f : 0.16f);
            col.isTrigger = ghost;

            if (!ghost)
            {
                // zone touchable par le sabre et par les talismans
                var hit = go.AddComponent<BoxCollider2D>();
                hit.isTrigger = true;
                float k = info.size; // grandes créatures : zone touchable plus haute
                hit.size = new Vector2((boss ? 0.7f : 0.8f) * (0.5f + k * 0.5f) + (info.flies ? 0.3f : 0f), 0.85f * k + (info.flies ? 0.35f : 0f));
                hit.offset = new Vector2(0f, hit.size.y * 0.5f);
            }

            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = info.speed;
            var c = go.AddComponent<RealmCreature>();
            c.Setup(info, mode, body, hpMult, dmgMult);
            c.home = pos;
            return c;
        }

        void Setup(CreatureInfo i, CreatureMode m, SpriteRenderer body, float hpMult, float dmgMult)
        {
            info = i;
            mode = m;
            sr = body;
            motor = GetComponent<PlayerMotor>();
            maxHp = hp = Mathf.Max(1, Mathf.RoundToInt(i.hp * hpMult));
            damage = Mathf.Max(1, Mathf.RoundToInt(i.damage * dmgMult));

            frames = CreatureDatabase.Frames(i.id);
            sr.sprite = frames[0];
            nextMove = Time.time + Random.Range(0.8f, 2f);
            VillageGame.Instance.CreateSprite("Ombre", Decor.VillageArt.Shadow(Mathf.Clamp(Mathf.CeilToInt(i.size), 1, 4)), transform.position, transform, -54);

            if (m == CreatureMode.Boss || m == CreatureMode.Wild || m == CreatureMode.Hostile) BuildBar(m == CreatureMode.Boss ? 3f : 1f, 0.35f + i.size + (i.flies ? 0.35f : 0f));
        }

        void BuildBar(float width, float height)
        {
            barBack = VillageGame.Instance.CreateSprite("Vie (fond)", GameArt.White(), transform.position, transform, 60, lit: false);
            barBack.color = new Color(0.1f, 0.05f, 0.1f, 0.8f);
            barY = height;
            barBack.transform.localPosition = new Vector3(0f, height, 0f);
            barBack.transform.localScale = new Vector3(width * 4f, 0.5f, 1f);
            barFill = VillageGame.Instance.CreateSprite("Vie", GameArt.White(), transform.position, transform, 61, lit: false);
            barFill.transform.localPosition = new Vector3(0f, height, 0f);
            barFill.transform.localScale = new Vector3(width * 4f, 0.5f, 1f);
            barFill.color = new Color(0.4f, 0.9f, 0.4f);
            SetBarVisible(mode == CreatureMode.Boss);
        }

        float barY;
        void SetBarVisible(bool on)
        {
            if (barBack != null) barBack.enabled = on;
            if (barFill != null) barFill.enabled = on;
        }

        void RefreshBar()
        {
            if (barFill == null) return;
            barBack.transform.localPosition = new Vector3(0f, barY * grow, 0f);
            float w = barBack.transform.localScale.x;
            float k = HpRatio;
            barFill.transform.localScale = new Vector3(w * k, 0.5f, 1f);
            barFill.transform.localPosition = new Vector3(-(w - w * k) / 8f, barBack.transform.localPosition.y, 0f);
            barFill.color = k > 0.5f ? new Color(0.4f, 0.9f, 0.4f) : k > 0.25f ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f);
            if (mode != CreatureMode.Boss) SetBarVisible(Time.time < barUntil);
        }

        // ------------------------------------------------------------------ Comportement

        float stunUntil;
        /// <summary>Paré au bon moment (voir Plus/Parry) : il reste sur place, et prend deux fois plus de dégâts.</summary>
        public void Stun(float seconds)
        {
            if (!IsEnemy) return;
            if (BossMode) seconds = Mathf.Min(seconds, 1f);
            stunUntil = Time.time + seconds;
            Go(Act.Repos, seconds);
            motor.SetMoveInput(Vector2.zero);
            Plus.StunStars.Show(transform, seconds, 1.2f + info.size * 0.3f);
        }

        void Update()
        {
            if (leaving) return;
            if (TickBurn()) return;
            if (Time.time < stunUntil) { motor.SetMoveInput(Vector2.zero); RefreshBar(); return; }
            var player = Player;
            Vector2 pos = transform.position;
            Vector2 move = Vector2.zero;

            switch (mode)
            {
                case CreatureMode.Hostile:
                case CreatureMode.Boss:
                    move = Chase(pos, player, mode == CreatureMode.Boss ? 30f : sight);
                    break;
                case CreatureMode.Wild:
                    if (player != null && Vector2.Distance(pos, player.transform.position) < 6f) CreatureCollection.MarkSeen(info.id);
                    if (Time.time < tiredUntil) break; // épuisée : c'est le moment de lancer un talisman
                    if (Time.time < fleeUntil && player != null) move = (pos - (Vector2)player.transform.position).normalized;
                    else if (Time.time < angryUntil || act != Act.Libre) move = Chase(pos, player, 12f);
                    else move = Wander(pos, 4f, 0.45f);
                    break;
                case CreatureMode.Companion:
                    move = Assist(pos, player);
                    break;
                case CreatureMode.Helper:
                    move = Wander(home, 4f, 0.35f);
                    break;
            }

            bool cold = Time.time < slowUntil;
            motor.SetMoveInput(cold ? move * 0.45f : move);
            Animate(move);
            RefreshBar();
            if (act != Act.Ombre) sr.color = Time.time < flashUntil ? new Color(1f, 0.35f, 0.35f) : cold ? new Color(0.6f, 0.85f, 1f) : mode == CreatureMode.Hostile && !rival ? Corrupted : enraged ? Color.Lerp(Color.white, new Color(1f, 0.5f, 0.45f), 0.6f + 0.4f * Mathf.Sin(Time.time * 5f)) : Color.white;
        }

        static readonly Color Corrupted = new Color(1f, 0.72f, 0.86f); // les créatures ensorcelées sont un peu roses
        public float sight = 9f;
        /// <summary>Un grand yokai réveillé en fureur : plus rapide, et il garde son coffre scellé.</summary>
        public bool enraged;

        Vector2 Chase(Vector2 pos, PlayerInteractor player, float range)
        {
            if (player == null || VillageGame.UIBlocking) { nextMove += Time.deltaTime; return act == Act.Libre ? Wander(pos, 3f, 0.4f) : Vector2.zero; }
            Vector2 at = player.transform.position, to = at - pos;
            if (act != Act.Libre) return Acting(pos, at);
            if (Furious && !raged)
            {
                raged = true;
                P.Toast($"{info.name.Split(',')[0]} entre en fureur !", 2.5f);
                Plus.Weapons.Wave(pos + new Vector2(0f, 1f), 5f, info.color, 0.7f);
                CombatFx.Shake(0.3f);
                AudioManager.Play(Sfx.Drum);
            }
            if (to.magnitude > range) return Wander(home, 3f, 0.4f);

            float reach = mode == CreatureMode.Boss ? Mathf.Max(1.1f, info.size * 0.36f) : 0.75f;
            if (to.magnitude < reach && Time.time > nextContact)
            {
                nextContact = Time.time + 0.9f;
                player.GetComponent<PlayerHealth>()?.Hurt(damage, pos);
            }
            if (info.moves.Length > 0 && Time.time > nextMove && TryMove(pos, to)) return Vector2.zero;

            // Ceux qui tirent gardent leurs distances
            if (info.moves.Length > 0 && info.moves[0] == Move.Tir && to.magnitude < 3f) return -to.normalized * 0.8f;
            return to.magnitude < reach * 0.6f ? Vector2.zero : to.normalized;
        }

        // ------------------------------------------------------------------ Les attaques

        enum Act { Libre, Prepare, Frappe, Ombre, Repos }
        Act act;
        Move current;
        float actStart, actUntil, nextMove;
        Vector2 aimDir = Vector2.right, aimPoint;
        bool hitDone, raged;
        SpriteRenderer lane, mark;

        /// <summary>La moitié de sa vie est partie : un grand ennemi devient plus rapide et plus violent.</summary>
        bool Furious => mode == CreatureMode.Boss && HpRatio < 0.5f;
        bool BossMode => mode == CreatureMode.Boss;

        void Go(Act a, float seconds) { act = a; actStart = Time.time; actUntil = Time.time + seconds; }

        static int Busy(RealmCreature except)
        {
            int n = 0;
            foreach (var c in All) if (c != null && c != except && (c.act == Act.Prepare || c.act == Act.Frappe)) n++;
            return n;
        }

        bool TryMove(Vector2 pos, Vector2 to)
        {
            if (!BossMode && Busy(this) >= 2) return false; // jamais plus de trois attaques à la fois
            var m = info.moves[Random.Range(0, info.moves.Length)];
            float d = to.magnitude, prepare;
            switch (m)
            {
                case Move.Charge: if (d > 6f) return false; prepare = 0.65f; break;
                case Move.Bond: if (d > 5f) return false; prepare = 0.55f; break;
                case Move.Onde: if (d > Blast + 0.8f) return false; prepare = 0.8f; break;
                case Move.Tir: case Move.Eventail: if (d > 7.5f) return false; prepare = 0.6f; break;
                case Move.Souffle: if (d > 7f) return false; prepare = 0.8f; break;
                case Move.Ombre: if (d > 8f) return false; prepare = 0.45f; break;
                case Move.Ligne: if (d > 9f) return false; prepare = 0.65f; break;
                case Move.Rayon: if (d > 10f) return false; prepare = 1.1f; break;
                case Move.Spirale: if (d > 9f) return false; prepare = 0.8f; break;
                case Move.Appel:
                    int friends = 0;
                    foreach (var c in All) if (c != null && c != this && c.IsEnemy) friends++;
                    if (friends >= 3 || minion == null) return false;
                    prepare = 0.8f;
                    break;
                default: prepare = 0.7f; break; // pluie
            }
            current = m;
            aimDir = to.normalized;
            aimPoint = pos + to;
            hitDone = false;
            Go(Act.Prepare, Furious ? prepare * 0.75f : prepare);
            if (m == Move.Onde) Danger.Circle(pos + new Vector2(0f, 0.3f), Blast, actUntil - Time.time, damage, info.color);
            return true;
        }

        float Blast => BossMode ? (Furious ? 3.6f : 3f) : info.size > 1.5f ? 2f : 1.5f;

        /// <summary>L'espèce que ce grand ennemi appelle à l'aide.</summary>
        public CreatureInfo minion;

        void Strike()
        {
            AudioManager.Play(Sfx.Swing);
            Vector2 pos = transform.position, hand = pos + new Vector2(0f, 0.3f + info.size * 0.3f);
            Vector2 aim = (aimPoint + new Vector2(0f, 0.4f) - hand).normalized;
            switch (current)
            {
                case Move.Charge:
                    motor.Knockback(aimDir * (BossMode ? 17f : 13f), 0.42f);
                    Go(Act.Frappe, 0.42f);
                    break;
                case Move.Bond:
                    aimPoint = pos + Vector2.ClampMagnitude(aimPoint - pos, 5f);
                    Danger.Circle(aimPoint, BossMode ? 2.2f : 1.2f, 0.5f, damage, info.color);
                    motor.Knockback((aimPoint - pos) / 0.48f, 0.48f);
                    Go(Act.Frappe, 0.5f);
                    break;
                case Move.Tir:
                    SpiritFlame.Shoot(hand, aim, damage, false, info.color);
                    Go(Act.Repos, 0.5f);
                    break;
                case Move.Eventail:
                    int n = Furious ? 12 : BossMode ? 7 : 3;
                    float step = Furious ? 30f : 17f; // en colère : tout autour de lui
                    for (int i = 0; i < n; i++) SpiritFlame.Shoot(hand, Quaternion.Euler(0f, 0f, (i - (n - 1) / 2f) * step) * aim, damage, false, info.color);
                    Go(Act.Repos, 0.7f);
                    break;
                case Move.Souffle:
                    StartCoroutine(Breath());
                    Go(Act.Repos, 1.3f);
                    break;
                case Move.Pluie:
                    int drops = BossMode ? (Furious ? 9 : 6) : 4;
                    for (int i = 0; i < drops; i++)
                        Danger.Circle(aimPoint + (i == 0 ? Vector2.zero : Random.insideUnitCircle * (BossMode ? 4.5f : 2.8f)), 1.05f, 0.8f + i * 0.14f, damage, info.color, true);
                    Go(Act.Repos, 0.9f);
                    break;
                case Move.Toile: // trois toiles tombent, et collent aux pieds
                    for (int i = 0; i < (Furious ? 5 : 3); i++)
                        Danger.Circle(aimPoint + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 3.6f), 1.5f, 0.75f + i * 0.12f, damage, Color.white, true).web = true;
                    Go(Act.Repos, 0.8f);
                    break;
                case Move.Gel: // un grand cercle de givre : touché, on marche au ralenti
                    for (int i = 0; i < (Furious ? 3 : 2); i++)
                        Danger.Circle(aimPoint + (i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * 3.2f), 2.1f, 0.85f + i * 0.25f, damage, info.color).slow = 2.5f;
                    Go(Act.Repos, 0.9f);
                    break;
                case Move.Ligne: // le sol éclate en ligne droite, jusqu'au joueur et plus loin
                    for (int r = Furious ? -1 : 0; r <= (Furious ? 1 : 0); r++)
                    {
                        Vector2 way = Quaternion.Euler(0f, 0f, r * 28f) * aimDir;
                        for (int i = 0; i < 6; i++) Danger.Circle(pos + way * (1.8f + i * 1.6f), 1.05f, 0.35f + i * 0.13f, damage, info.color);
                    }
                    Go(Act.Repos, 1.1f);
                    break;
                case Move.Spirale:
                    StartCoroutine(Spiral());
                    Go(Act.Repos, 2f);
                    break;
                case Move.Rayon:
                    StartCoroutine(Beam(pos, aimDir));
                    Go(Act.Repos, 0.9f);
                    break;
                case Move.Appel:
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 at = pos + new Vector2(i == 0 ? -2.2f : 2.2f, -0.6f);
                        if (Physics2D.OverlapCircle(at, 0.3f) != null && RealmManager.Instance != null && !RealmManager.Instance.Spot(pos, 1.5f, out at)) continue;
                        Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 14, 4f, 0.6f);
                        Spawn(minion, CreatureMode.Hostile, at, transform.parent).sight = 20f;
                    }
                    Go(Act.Repos, 0.8f);
                    break;
                case Move.Ombre: // il s'efface, puis revient dans le dos du joueur
                    Sparkles.Burst(hand, new[] { info.color, new Color(0.2f, 0.1f, 0.3f) }, 18, 4f, 0.6f);
                    Go(Act.Ombre, 0.45f);
                    break;
                default: // onde : la zone est déjà au sol, elle explose toute seule
                    if (BossMode) CombatFx.Shake(0.15f);
                    Go(Act.Repos, 0.5f);
                    break;
            }
        }

        IEnumerator Breath()
        {
            int n = BossMode ? (Furious ? 12 : 9) : 6;
            for (int i = 0; i < n && !leaving; i++)
            {
                Vector2 hand = (Vector2)transform.position + new Vector2(sr.flipX ? -0.6f : 0.6f, info.size * 0.45f);
                Vector2 aim = (aimPoint + new Vector2(0f, 0.4f) - hand).normalized;
                SpiritFlame.Shoot(hand, Quaternion.Euler(0f, 0f, Mathf.Sin(i * 0.9f) * 24f) * aim, damage, false, info.color);
                yield return new WaitForSeconds(0.1f);
            }
        }

        /// <summary>Deux bras de flammes qui tournent (trois quand il est en colère). On passe entre les deux.</summary>
        IEnumerator Spiral()
        {
            int arms = Furious ? 3 : 2;
            float start = Random.value * 360f;
            for (int i = 0; i < 14 && !leaving; i++)
            {
                Vector2 hand = (Vector2)transform.position + new Vector2(0f, info.size * 0.3f);
                for (int k = 0; k < arms; k++)
                    SpiritFlame.Shoot(hand, Quaternion.Euler(0f, 0f, start + i * 19f + k * 360f / arms) * Vector2.right, damage, false, info.color);
                if (i % 3 == 0) AudioManager.Play(Sfx.Swing);
                yield return new WaitForSeconds(0.13f);
            }
        }

        /// <summary>Un rayon tout droit, dans le couloir rouge qu'on vient de voir.</summary>
        IEnumerator Beam(Vector2 from, Vector2 dir)
        {
            AudioManager.Play(Sfx.YokaiDie);
            CombatFx.Shake(0.2f);
            var beam = VillageGame.Instance.CreateSprite("Rayon", CombatFx.Lane(), from, transform.parent, 335, lit: false);
            beam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            for (float t = 0f; t < 0.4f && beam != null; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                beam.transform.localScale = new Vector3(BeamLength, 2.4f * (1f - k * 0.7f), 1f);
                beam.color = Color.Lerp(Color.white, new Color(info.color.r, info.color.g, info.color.b, 0f), k);
                if (k < 0.5f && Player != null)
                {
                    Vector2 p = (Vector2)Player.transform.position - from;
                    float along = Vector2.Dot(p, dir);
                    if (along > 0f && along < BeamLength && (p - dir * along).magnitude < 0.85f) Player.GetComponent<PlayerHealth>()?.Hurt(damage, from);
                }
                yield return null;
            }
            if (beam != null) Destroy(beam.gameObject);
        }
        const float BeamLength = 12f;

        /// <summary>Une attaque est en cours.</summary>
        Vector2 Acting(Vector2 pos, Vector2 target)
        {
            switch (act)
            {
                case Act.Prepare:
                    // Il suit sa cible au début, puis sa direction est fixée : c'est là qu'il faut s'écarter
                    if (Time.time < actStart + (actUntil - actStart) * 0.6f) { aimDir = (target - pos).normalized; aimPoint = target; }
                    if (Time.time >= actUntil) Strike();
                    break;
                case Act.Frappe:
                    if (current == Move.Charge && !hitDone && Vector2.Distance(pos, target) < (BossMode ? 1.5f : 0.85f))
                    {
                        hitDone = true;
                        Player.GetComponent<PlayerHealth>()?.Hurt(damage, pos);
                    }
                    if (Time.time >= actUntil) Go(Act.Repos, BossMode ? 0.6f : 0.8f);
                    break;
                case Act.Ombre:
                    float k = Mathf.Clamp01((Time.time - actStart) / 0.3f);
                    sr.color = new Color(1f, 1f, 1f, 1f - k);
                    if (Time.time < actUntil) break;
                    Vector2 back = target - Player.Motor.Facing.normalized * 1.3f;
                    if (Physics2D.OverlapCircle(back + new Vector2(0f, 0.2f), 0.3f) == null)
                    {
                        transform.position = back;
                        var rb = GetComponent<Rigidbody2D>();
                        if (rb != null) { rb.position = back; rb.linearVelocity = Vector2.zero; }
                    }
                    Danger.Circle(transform.position + new Vector3(0f, 0.2f), BossMode ? 2.3f : 1.4f, 0.55f, damage, info.color);
                    Go(Act.Repos, 0.9f);
                    break;
                case Act.Repos:
                    if (Time.time < actUntil) break;
                    act = Act.Libre;
                    nextMove = Time.time + (BossMode ? (Furious ? 0.7f : enraged ? 0.95f : 1.3f) : Random.Range(1.6f, 3f));
                    break;
            }
            return Vector2.zero;
        }

        /// <summary>Le « ! » au-dessus de la tête, et le couloir rouge d'une charge.</summary>
        void ShowAttack()
        {
            bool on = act == Act.Prepare;
            if (on && mark == null)
            {
                mark = VillageGame.Instance.CreateSprite("Alerte", CombatFx.Mark(), transform.position, transform, 460, lit: false);
                lane = VillageGame.Instance.CreateSprite("Zone", CombatFx.Lane(), transform.position, transform, -55, lit: false);
            }
            if (mark == null) return;
            mark.enabled = on;
            lane.enabled = on && (current == Move.Charge || current == Move.Rayon);
            if (!on) return;
            mark.transform.localPosition = new Vector3(0f, info.size * grow + 0.35f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 14f)), 0f);
            lane.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg);
            lane.transform.localScale = new Vector3(current == Move.Rayon ? BeamLength : BossMode ? 6.5f : 5f, BossMode ? 2.4f : 1.2f, 1f);
            lane.color = new Color(1f, 0.3f, 0.3f, 0.35f + 0.4f * Mathf.InverseLerp(actStart, actUntil, Time.time));
        }

        // ------------------------------------------------------------------ Feu et glace

        int burnLeft;
        float nextBurn, slowUntil;
        public float Life => HpRatio;

        public void Burn(int ticks)
        {
            if (!IsEnemy) return;
            if (burnLeft <= 0) nextBurn = Time.time + 0.7f;
            burnLeft = Mathf.Max(burnLeft, ticks);
        }

        /// <summary>Au ralenti (les grands ennemis résistent à moitié).</summary>
        public void Chill(float seconds) { if (IsEnemy) slowUntil = Mathf.Max(slowUntil, Time.time + (BossMode ? seconds * 0.5f : seconds)); }

        bool TickBurn()
        {
            if (burnLeft <= 0 || Time.time < nextBurn) return false;
            burnLeft--;
            nextBurn = Time.time + 0.7f;
            hp--;
            flashUntil = Time.time + 0.1f;
            CombatFx.Hit(transform.position, 1, false);
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { new Color(1f, 0.5f, 0.2f), new Color(1f, 0.8f, 0.35f) }, 6, 2f, 0.5f, -3f);
            if (hp > 0) return false;
            Fall();
            return true;
        }

        // ------------------------------------------------------------------ Promenade et compagnon

        Vector2 Wander(Vector2 around, float radius, float speed)
        {
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                wanderTimer = Random.Range(1.5f, 4f);
                wanderTarget = around + Random.insideUnitCircle * radius;
            }
            Vector2 d = wanderTarget - (Vector2)transform.position;
            return d.magnitude > 0.3f ? d.normalized * speed : Vector2.zero;
        }

        bool Shooter => System.Array.Exists(info.moves, m => m == Move.Tir || m == Move.Eventail || m == Move.Souffle);
        float nextHeal;

        /// <summary>Compagnon : suit le joueur, attaque les ennemis proches avec son coup à elle, et te soigne parfois.</summary>
        Vector2 Assist(Vector2 pos, PlayerInteractor player)
        {
            if (player == null) return Vector2.zero;
            Vector2 p = player.transform.position;

            if (info.heal > 0 && Time.time > nextHeal)
            {
                nextHeal = Time.time + 8f;
                var health = player.GetComponent<PlayerHealth>();
                if (health != null && !health.IsFull)
                {
                    health.Heal(info.heal);
                    Sparkles.Burst(p + new Vector2(0f, 0.8f), new[] { info.color, Color.white }, 10, 2.5f, 0.8f, -1.5f);
                }
            }

            if (FindEnemy(p, 6f, out var enemy, out var enemyPos))
            {
                Vector2 to = enemyPos - pos;
                if (TakeBlow(enemy, to.magnitude)) return Vector2.zero;
                if (Evolved && to.magnitude < 5f && Time.time > nextSpecial) // son attaque de forme évoluée
                {
                    nextSpecial = Time.time + 7f;
                    Evolution.Special(this, enemyPos, Against(enemy));
                }
                if (to.magnitude < (Shooter ? 4.5f : 0.9f))
                {
                    if (Time.time > nextAttack)
                    {
                        nextAttack = Time.time + (Shooter ? 1.3f : 0.9f);
                        if (Shooter)
                        {
                            Vector2 from = pos + new Vector2(0f, 0.3f + info.size * 0.25f);
                            var shot = Plus.Projectile.Shoot(CombatFx.Flame(), from, enemyPos + new Vector2(0f, 0.4f) - from, 10f, 7f, Against(enemy)).GetComponent<SpriteRenderer>();
                            if (shot != null) shot.color = info.color;
                            AudioManager.Play(Sfx.Swing);
                        }
                        else
                        {
                            enemy.TakeHit(Against(enemy), pos);
                            Sparkles.Burst(enemyPos + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 6, 4f, 0.3f);
                            AudioManager.Play(Sfx.Hit);
                        }
                    }
                    motor.SetMoveInput(Vector2.zero);
                    if (Mathf.Abs(to.x) > 0.1f) sr.flipX = to.x < 0f && frames.Length == 4;
                    return Vector2.zero;
                }
                return to.normalized;
            }

            // Se place à côté du joueur (de l'autre côté de Kurama)
            bool still = !player.Motor.IsMoving;
            if (!still) way = player.Motor.MoveInput.normalized;
            if (still && Vector2.Distance(pos, p) > 0.8f && Vector2.Distance(pos, p) < 2f) return Vector2.zero; // elle ne tourne pas autour de toi
            Vector2 spot = p + new Vector2(0.9f + info.size * 0.2f, -0.1f) - way * 0.4f;
            if (Vector2.Distance(pos, spot) > 8f) { transform.position = spot; return Vector2.zero; } // c'est un esprit : il réapparaît
            Vector2 d = spot - pos;
            return d.magnitude > 0.35f ? d.normalized * Mathf.Clamp01(d.magnitude) : Vector2.zero;
        }

        Vector2 way = Vector2.down;

        /// <summary>Sa fiche dans l'équipe (compagnon seulement).</summary>
        public CapturedSave self;
        float nextBlow, nextSpecial;

        /// <summary>Les dégâts contre cet ennemi : la nature de chacun compte.</summary>
        int Against(IDamageable enemy) => (Jobs.CreatureDamage + (enemy is RealmCreature c ? Mathf.Max(1, Mathf.RoundToInt(damage * Team.Factor(Team.KindOf(info.id), Team.KindOf(c.info.id)))) : damage)) * (RealmManager.Duel ? 2 : 1);

        /// <summary>Un ennemi collé à elle lui fait mal. Vrai = elle rentre se reposer.</summary>
        bool TakeBlow(IDamageable enemy, float distance)
        {
            if (self == null || distance > 1.3f || Time.time < nextBlow) return false;
            nextBlow = Time.time + 1.2f;
            float power = enemy is RealmCreature c ? c.damage * Team.Factor(Team.KindOf(c.info.id), Team.KindOf(info.id)) : enemy is Yokai y ? y.contactDamage : 1f;
            flashUntil = Time.time + 0.12f;
            if (!Team.Hurt(self, Mathf.RoundToInt(power) - Team.Defense(self))) return false;
            CreatureCollection.Instance?.Faint(self);
            return true;
        }

        static bool FindEnemy(Vector2 around, float range, out IDamageable enemy, out Vector2 enemyPos)
        {
            enemy = null; enemyPos = default;
            foreach (var d in Plus.Foes.Near(around, range))
            {
                if (d is Yokai y && y.puppet) continue;
                enemy = d;
                enemyPos = Plus.Foes.At(d);
                return true;
            }
            return false;
        }

        void Animate(Vector2 move)
        {
            bool moving = move.sqrMagnitude > 0.01f;
            animTime += Time.deltaTime;
            ShowAttack();
            if (frames.Length == 4)
            {
                // De profil : 4 images, retournées quand elle va à gauche
                float fps = moving ? 5f + info.speed : info.flies ? 6f : 2f;
                bool tired = Time.time < tiredUntil;
                sr.sprite = frames[tired ? 0 : Mathf.FloorToInt(animTime * fps) % 4];
                float look = act == Act.Prepare || act == Act.Frappe ? aimDir.x : move.x;
                if (Mathf.Abs(look) > 0.1f) sr.flipX = look < 0f;
                float lift = act == Act.Frappe && current == Move.Bond ? Mathf.Sin(Mathf.InverseLerp(actStart, actUntil, Time.time) * Mathf.PI) * 1.4f
                    : info.flies && !tired ? 0.35f + 0.1f * Mathf.Sin(animTime * 2.6f) : 0f;
                float squash = act == Act.Prepare ? 0.06f * Mathf.Sin(Time.time * 26f) : tired ? -0.12f : 0f;
                sr.transform.localPosition = new Vector3(0f, lift, 0f);
                sr.transform.localScale = new Vector3(1f - squash, 1f + squash, 1f) * grow;
                return;
            }
            sr.transform.localScale = Vector3.one * grow;
            if (frames.Length < 16) { sr.sprite = frames[0]; return; }
            Vector2 f = moving ? move : motor.Facing;
            int dir = Mathf.Abs(f.x) > Mathf.Abs(f.y) ? (f.x < 0 ? 2 : 3) : (f.y > 0 ? 1 : 0);
            int frame = moving ? Mathf.FloorToInt(animTime * 7f) % 4 : Mathf.FloorToInt(animTime * 2f) % 2 * 2; // à l'arrêt : images 0 et 2 (cheveux et flammes qui bougent)
            sr.sprite = frames[frame * 4 + dir];
            sr.flipX = false;
        }

        // ------------------------------------------------------------------ Coups

        float tiredUntil;

        public void TakeHit(int dmg, Vector2 from)
        {
            if (!Alive || (mode == CreatureMode.Wild && act == Act.Ombre)) return;
            if (Time.time < stunUntil) dmg *= 2; // étourdi par une parade
            CombatFx.Hit(transform.position, dmg, dmg > Plus.Skills.Damage);
            flashUntil = Time.time + 0.12f;
            barUntil = Time.time + 4f;
            Vector2 away = ((Vector2)transform.position - from).normalized;
            if (mode != CreatureMode.Boss && act != Act.Frappe) motor.Knockback(away * (info.size > 2.5f ? 2f : 7f), 0.15f);
            nextContact = Mathf.Max(nextContact, Time.time + 0.5f);

            if (mode == CreatureMode.Wild)
            {
                if (Time.time < tiredUntil)
                {
                    if (Time.time < tiredUntil - 5f) return; // un combo déjà lancé ne la fait pas fuir
                    hp = 0;
                    HUD.Instance?.Toast($"{info.name} s'enfuit ! (Quand elle est épuisée, lance un talisman.)", 4f);
                    StartCoroutine(Leave(false));
                    return;
                }
                hp = Mathf.Max(1, hp - dmg);
                if (hp == 1)
                {
                    // Elle ne meurt jamais : elle s'épuise, et c'est là qu'on la capture
                    act = Act.Libre;
                    tiredUntil = Time.time + 6.5f;
                    angryUntil = fleeUntil = 0f;
                    barUntil = tiredUntil;
                    HUD.Instance?.Toast($"{info.name} est épuisée : lance un talisman !", 3f);
                }
                else if (info.shy) fleeUntil = Time.time + 2.5f;
                else angryUntil = Time.time + 8f;
                return;
            }

            hp -= dmg;
            // Un gros coup interrompt une petite créature ; pas un grand ennemi
            if (mode == CreatureMode.Hostile && act == Act.Prepare && (Yokai.Heavy || info.size < 1.5f)) Go(Act.Repos, 0.4f);
            if (hp <= 0) Fall();
        }

        void Fall()
        {
            if (leaving) return;
            hp = 0;
            AudioManager.Play(Sfx.YokaiDie);
            if (mode == CreatureMode.Boss)
            {
                Story.Cinema.FinalBlow(this); // ralenti, éclair et coup final
                CombatFx.Shake(0.35f);
                Sparkles.Burst((Vector2)transform.position + new Vector2(0f, info.size * 0.5f), new[] { info.color, Color.white, new Color(1f, 0.85f, 0.4f) }, 60, 9f, 1.4f);
            }
            else Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 12, 4f, 0.6f);
            Defeated?.Invoke(this);
            StartCoroutine(Leave(true));
        }

        /// <summary>Une créature vient d'être capturée (pour les quêtes).</summary>
        public static event System.Action<RealmCreature> Captured;

        /// <summary>
        /// Un talisman touche la créature. Chance de capture : plus elle est affaiblie, plus ça marche ;
        /// les créatures rares résistent davantage.
        /// </summary>
        public bool TryCapture()
        {
            if (mode != CreatureMode.Wild || leaving) return false;
            float chance = Mathf.Min(1f, (0.2f + 0.8f * (1f - HpRatio)) * CreatureDatabase.CaptureFactor(info.rarity) + (Time.time < tiredUntil ? 0.12f : 0f) + Jobs.CaptureBonus);
            if (Random.value < chance)
            {
                bool first = CreatureCollection.Find(info.id) == null;
                CreatureCollection.AddCapture(info.id);
                Captured?.Invoke(this);
                Jobs.Gain(Job.Dressage, 10 * (1 + (int)info.rarity));
                Plus.Skills.AddXp((first ? 10 : 4) * (1 + (int)info.rarity));
                AudioManager.Play(Sfx.Spirit);
                Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { info.color, Color.white, new Color(1f, 0.9f, 0.5f) }, 24, 5f, 0.9f);
                var mine = CreatureCollection.Find(info.id);
                string text = !first ? "Tu en avais déjà : la tienne gagne de l'expérience." : "Nv. " + Team.Level(mine) + (Team.In(mine) ? ". Ton équipe s'agrandit ! (K : sa fiche, Tab : changer de créature)" : ". Ton équipe est pleine : en réserve pour l'instant (K).");
                HUD.Instance?.ShowDialogue("Capture réussie !", $"{info.name} ({CreatureDatabase.RarityName(info.rarity)}, {Team.KindName(Team.KindOf(info.id))}). {text}", 6f);
                StartCoroutine(Leave(true, sealedAway: true));
                return true;
            }
            barUntil = Time.time + 4f;
            if (!info.shy && Time.time >= tiredUntil) angryUntil = Time.time + 6f;
            if (Jobs.TalismanBack) { P.Give(ItemId.Talisman, 1); HUD.Instance?.Toast($"{info.name} résiste, mais tu rattrapes ton talisman ! ({Mathf.RoundToInt(chance * 100f)} % de chances)", 3.5f); return false; }
            HUD.Instance?.Toast($"Le talisman se déchire… {info.name} résiste ! ({Mathf.RoundToInt(chance * 100f)} % de chances)", 3.5f);
            return false;
        }

        /// <summary>Fait disparaître la créature (vaincue, capturée ou rappelée).</summary>
        public void Remove() { if (!leaving) StartCoroutine(Leave(false)); }

        IEnumerator Leave(bool defeated, bool sealedAway = false)
        {
            leaving = true;
            act = Act.Libre;
            ShowAttack();
            motor.SetMoveInput(Vector2.zero);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            SetBarVisible(false);
            Vector3 start = transform.position;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                transform.position = start + new Vector3(0f, k * (sealedAway ? 0.3f : 0.8f), 0f);
                if (sealedAway) transform.localScale = Vector3.one * (1f - k * 0.8f);
                var col = defeated ? Color.white : new Color(0.8f, 0.8f, 1f);
                col.a = 1f - k;
                sr.color = col;
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Une zone dangereuse : un cercle rouge se remplit au sol, puis frappe. On a le temps de s'écarter.
    /// falls = quelque chose tombe du ciel (rocher, glaçon, braise).
    /// </summary>
    public class Danger : MonoBehaviour
    {
        float radius, start, end;
        int damage;
        Color color;
        SpriteRenderer disc, fill, rock;

        /// <summary>Touché : on marche au ralenti pendant ce temps.</summary>
        public float slow;
        /// <summary>Elle laisse une toile collante au sol.</summary>
        public bool web;

        public static Danger Circle(Vector2 at, float radius, float delay, int damage, Color color, bool falls = false)
        {
            var go = new GameObject("Danger");
            if (RealmManager.Root != null) go.transform.SetParent(RealmManager.Root);
            go.transform.position = at;
            var d = go.AddComponent<Danger>();
            d.radius = radius;
            d.damage = damage;
            d.color = color;
            d.start = Time.time;
            d.end = Time.time + delay;
            d.disc = VillageGame.Instance.CreateSprite("Zone", Disc(), at, go.transform, -56, lit: false);
            d.fill = VillageGame.Instance.CreateSprite("Zone qui se remplit", Disc(), at, go.transform, -55, lit: false);
            d.disc.transform.localScale = Vector3.one * radius * 2f / 3f;
            if (falls)
            {
                d.rock = VillageGame.Instance.CreateSprite("Ce qui tombe", CombatFx.Flame(), at + new Vector2(0f, 8f), go.transform, 345, lit: false);
                d.rock.color = color;
                d.rock.transform.localScale = Vector3.one * 1.5f;
            }
            return d;
        }

        static Sprite sprite;
        /// <summary>Un disque de 3 cases, plus marqué au bord.</summary>
        static Sprite Disc()
        {
            if (sprite != null) return sprite;
            var c = new PixelCanvas(48, 48);
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    float dx = x - 23.5f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 24f) c.Set(x, y, new Color32(255, 255, 255, (byte)(r > 22f ? 255 : 110)));
                }
            return sprite = c.ToSprite("Zone ronde", new Vector2(0.5f, 0.5f));
        }

        void Update()
        {
            float k = Mathf.InverseLerp(start, end, Time.time);
            disc.color = new Color(1f, 0.25f, 0.25f, 0.45f);
            fill.color = new Color(1f, 0.3f, 0.25f, 0.5f);
            fill.transform.localScale = Vector3.one * radius * 2f / 3f * k;
            if (rock != null) rock.transform.localPosition = new Vector3(0f, 8f * (1f - k * k) + 0.2f, 0f);
            if (Time.time < end) return;

            Vector2 at = transform.position;
            Plus.Weapons.Wave(at, radius, color, 0.3f);
            Sparkles.Burst(at, new[] { color, Color.white }, rock != null ? 8 : 16, 5f, 0.5f, 4f);
            if (radius > 1.5f) CombatFx.Shake(0.12f);
            AudioManager.Play(Sfx.Hit);
            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            if (player != null && Vector2.Distance(player.transform.position, at) < radius + 0.1f)
            {
                bool hurt = player.GetComponent<PlayerHealth>() is PlayerHealth h && h.Hurt(damage, at);
                if (hurt && slow > 0f) { player.Motor.Slow(slow); Plus.P.Toast("Brr… Tu es à moitié gelé !", 1.5f); }
            }
            if (web) StickyWeb.Create(at, radius);
            Destroy(gameObject);
        }
    }

    /// <summary>Une toile d'araignée au sol : on y marche deux fois moins vite. Elle disparaît toute seule.</summary>
    public class StickyWeb : MonoBehaviour
    {
        float radius, until;
        SpriteRenderer sr;
        static Sprite sprite;

        public static void Create(Vector2 at, float radius)
        {
            if (sprite == null)
            {
                var c = new PixelCanvas(48, 48);
                for (int y = 0; y < 48; y++)
                    for (int x = 0; x < 48; x++)
                    {
                        float dx = x - 23.5f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Repeat(Mathf.Atan2(dy, dx) / Mathf.PI * 4f, 1f);
                        float ring = Mathf.Repeat(r + 2.5f * Mathf.Abs(a - 0.5f) * r * 0.12f, 6f);
                        if (r < 23.5f && (Mathf.Min(a, 1f - a) * r < 1.1f || ring < 1.1f)) c.Set(x, y, new Color32(240, 240, 250, 210));
                    }
                sprite = c.ToSprite("Toile", new Vector2(0.5f, 0.5f));
            }
            var sr = VillageGame.Instance.CreateSprite("Toile collante", sprite, at, RealmManager.Root, -57);
            sr.transform.localScale = Vector3.one * radius * 2f / 3f;
            var w = sr.gameObject.AddComponent<StickyWeb>();
            w.sr = sr;
            w.radius = radius;
            w.until = Time.time + 6f;
        }

        void Update()
        {
            float left = until - Time.time;
            if (left <= 0f) { Destroy(gameObject); return; }
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left));
            var p = VillageGame.Instance.player;
            if (p != null && Vector2.Distance(p.transform.position, transform.position) < radius) p.Motor.Slow(0.15f);
        }
    }
}
