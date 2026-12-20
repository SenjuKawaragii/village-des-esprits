using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Network;
using Village.Player;
using Village.UI;

namespace Village.Combat
{
    // (les nouveaux toujours à la fin : la coop envoie les numéros)
    public enum YokaiKind { Sanglier, Samourai, Onibi, Parapluie, Kappa, Tengu, Lanterne, Oni }

    /// <summary>
    /// Un yokai. La nuit, au village, cinq créatures (dessins : NightArt) :
    /// - Kasabō : un parapluie qui saute et retombe là où tu étais.
    /// - Chōchin : une lanterne qui s'approche, puis explose en flammes tout autour d'elle.
    /// - Kappa : garde ses distances et crache trois boules d'eau (à renvoyer au sabre).
    /// - Tengu : vole, puis traverse tout en piqué.
    /// - Oni de pierre : lent et costaud, il frappe le sol ; seul le troisième coup l'interrompt.
    /// Dans les grottes et les donjons : sanglier (charge), samouraï (sabre ou bond), onibi (flammes).
    /// Chaque attaque se voit venir (« ! » et zone rouge au sol) ; deux yokai au plus attaquent en même temps.
    /// Il poursuit le joueur le plus proche quand il le voit, mais les lanternes le repoussent.
    /// À l'aube, il disparaît. Vaincu, il laisse une âme de yokai (à vendre à la marchande).
    ///
    /// En coop, seul l'hôte fait réfléchir les yokai. Chez les invités, chaque yokai est une "marionnette"
    /// qui suit ce que l'hôte envoie ; un coup de sabre sur une marionnette est envoyé à l'hôte.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class Yokai : MonoBehaviour, IAfflicted, Plus.IStunnable
    {
        public YokaiKind kind;
        public int hp = 2;
        [Tooltip("Dégâts d'une attaque, en quarts de cœur.")]
        public int contactDamage = 2;
        public float sightRange = 7f;
        public float lanternRadius = 3.5f;

        /// <summary>Numéro du yokai, le même chez tous les joueurs.</summary>
        public int netId;
        /// <summary>Vrai chez un invité : le yokai est piloté par l'hôte.</summary>
        public bool puppet;

        /// <summary>Gardien de la grotte : il ne disparaît pas au lever du jour.</summary>
        public bool persistent;

        public static readonly List<Yokai> All = new List<Yokai>();
        static int nextId = 1;

        /// <summary>Le yokai disparaît (true = vaincu).</summary>
        public static event System.Action<Yokai, bool> Vanishing;

        public bool Alive => hp > 0 && !vanishing;
        public Vector2 Facing => puppet ? puppetFacing : act != Act.Libre ? aimDir : motor.Facing;
        public bool Moving { get; private set; }
        public bool Flashing => Time.time < flashUntil;

        const ulong LocalHitter = ulong.MaxValue;
        ulong lastHitter = LocalHitter;

        PlayerMotor motor;
        SpriteRenderer sr;
        Light2D aura;
        Sprite[] frames;
        Color tint;
        Vector2 wanderTarget, puppetTarget, puppetFacing = Vector2.left;
        float wanderTimer, animTime, flashUntil;
        bool vanishing;

        float barredFor;
        /// <summary>Dehors, sur la carte du village (les donjons et la grotte ne sont pas concernés).</summary>
        bool Guarded => VillageGame.Instance != null && VillageGame.Instance.InsideMap(transform.position, -2f);

        /// <summary>Plus aucun joueur dans les environs.</summary>
        public bool Lost
        {
            get
            {
                if (persistent || !Guarded) return false;
                Vector2 pos = transform.position;
                var player = VillageGame.Instance.player;
                if (player != null && Vector2.Distance(pos, player.transform.position) < 26f) return false;
                if (NetSync.Instance != null)
                    foreach (var rp in NetSync.Instance.Remotes) if (rp != null && Vector2.Distance(pos, rp.Position) < 26f) return false;
                return true;
            }
        }
        public void Fade() { if (!vanishing) StartCoroutine(Vanish(false)); }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDestroy() => All.Remove(this);

        public void Setup(YokaiKind k, SpriteRenderer body, int id = 0, bool isPuppet = false)
        {
            kind = k;
            sr = body;
            motor = GetComponent<PlayerMotor>();
            netId = id != 0 ? id : nextId++;
            puppet = isPuppet;
            puppetTarget = transform.position;

            if (k == YokaiKind.Samourai)
            {
                hp = 6; contactDamage = 4; motor.moveSpeed = 2.2f;
                frames = PackArt.Has ? PackArt.Instance.CharacterSheet(PackArt.Sheet.SamouraiVert) : null;
                tint = new Color(1f, 0.72f, 0.78f);
            }
            else if (k >= YokaiKind.Parapluie)
            {
                switch (k)
                {
                    case YokaiKind.Parapluie: hp = 3; contactDamage = 2; motor.moveSpeed = 2.8f; break;
                    case YokaiKind.Kappa: hp = 4; contactDamage = 2; motor.moveSpeed = 2.4f; break;
                    case YokaiKind.Tengu: hp = 4; contactDamage = 3; motor.moveSpeed = 3.2f; break;
                    case YokaiKind.Lanterne: hp = 3; contactDamage = 3; motor.moveSpeed = 2.5f; break;
                    default: hp = 10; contactDamage = 4; motor.moveSpeed = 1.6f; break;
                }
                frames = NightArt.Frames(k);
                tint = Color.white;
                sr.transform.localScale = Vector3.one * (k == YokaiKind.Oni ? 1f : 0.75f);
            }
            else if (k == YokaiKind.Onibi)
            {
                hp = 2; contactDamage = 2; motor.moveSpeed = 2.6f;
                frames = new[] { CombatFx.Wisp(0), CombatFx.Wisp(1), CombatFx.Wisp(2), CombatFx.Wisp(3) };
                tint = Color.white;
            }
            else
            {
                hp = 3; contactDamage = 2; motor.moveSpeed = 3.4f;
                frames = PackArt.Has ? PackArt.Instance.BoarFrames() : null;
                tint = new Color(0.85f, 0.72f, 1f);
            }
            if (frames == null || frames.Length == 0) frames = new[] { FallbackSprite() };
            sr.sprite = frames[0];
            sr.color = tint;
            nextAttack = Time.time + 0.6f;

            if (puppet)
            {
                // La marionnette ne pousse personne : l'hôte décide où elle est
                var rb = GetComponent<Rigidbody2D>();
                if (rb != null) { rb.bodyType = RigidbodyType2D.Kinematic; rb.interpolation = RigidbodyInterpolation2D.None; }
                foreach (var c in GetComponents<Collider2D>()) c.isTrigger = true;
            }

            var glowGo = new GameObject("Aura");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            aura = glowGo.AddComponent<Light2D>();
            aura.lightType = Light2D.LightType.Point;
            aura.color = k == YokaiKind.Lanterne || k == YokaiKind.Oni ? new Color(1f, 0.6f, 0.25f) : k == YokaiKind.Kappa ? new Color(0.4f, 0.8f, 1f) : new Color(0.7f, 0.35f, 1f);
            aura.pointLightOuterRadius = 1.6f;
            aura.intensity = 0.7f;
        }

        static Sprite fallback;
        static Sprite FallbackSprite()
        {
            if (fallback != null) return fallback;
            var c = new PixelCanvas(16, 16);
            c.Ellipse(8f, 7f, 6f, 5f, PixelCanvas.Hex("6b3fa0")).Rect(5, 8, 2, 2, PixelCanvas.Hex("ffd23a")).Rect(10, 8, 2, 2, PixelCanvas.Hex("ffd23a"));
            return fallback = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Yokai", new Vector2(0.5f, 0.1f));
        }

        void Update()
        {
            if (vanishing) return;
            var cycle = DayNightCycle.Instance;

            if (puppet)
            {
                Vector2 p = transform.position;
                transform.position = Vector2.Distance(p, puppetTarget) > 3f ? puppetTarget : Vector2.Lerp(p, puppetTarget, 1f - Mathf.Exp(-14f * Time.deltaTime));
                Animate();
                sr.color = Flashing ? new Color(1f, 0.3f, 0.3f) : tint;
                ShowAttack();
                if (aura != null && cycle != null) aura.intensity = 0.8f * cycle.Darkness;
                return;
            }

            if (!persistent && cycle != null && cycle.Darkness < 0.15f) { StartCoroutine(Vanish(false)); return; }

            // Le village est protégé : s'il y est poussé, il lâche tout et ressort ; s'il n'y arrive pas, il s'évapore
            bool barred = Guarded && VillageZone.Contains(transform.position);
            if (barred)
            {
                act = Act.Libre;
                barredFor += Time.deltaTime;
                if (barredFor > 3f && !persistent) { StartCoroutine(Vanish(false)); return; }
            }
            else barredFor = 0f;

            if (hp > maxHp) maxHp = hp; // les chefs reçoivent leur vie juste après leur création
            if (TickBurn()) return;
            Vector2 pos = transform.position;
            Vector2 move = Vector2.zero;
            bool seen = FindTarget(pos, out var targetPos, out _, out _);

            if (seen && Guarded && VillageZone.Contains(targetPos)) // il ne poursuit personne dans le village
            {
                seen = false;
                if (act == Act.Prepare) act = Act.Libre;
            }

            if (barred) move = VillageZone.WayOut(pos);
            else if (Acting(pos, seen, targetPos)) { }
            else if (NearLantern(pos, lanternRadius, out var lantern))
            {
                move = (pos - lantern).normalized; // la lumière le fait fuir
            }
            else if (seen)
            {
                // il ne suit pas le joueur jusque sous une lanterne
                Vector2 to = targetPos - pos;
                if (!NearLantern(targetPos, lanternRadius * 0.8f, out _) && !TryAttack(to)) move = Approach(to);
            }
            else
            {
                wanderTimer -= Time.deltaTime;
                if (wanderTimer <= 0f)
                {
                    wanderTimer = Random.Range(1.5f, 3.5f);
                    wanderTarget = pos + Random.insideUnitCircle * 3f;
                    if (Guarded && VillageZone.Contains(wanderTarget, 1f)) wanderTarget = pos + pos - wanderTarget;
                }
                Vector2 d = wanderTarget - pos;
                if (d.magnitude > 0.3f) move = d.normalized * 0.5f;
            }

            // Il s'arrête au bord du village
            if (!barred && Guarded && move.sqrMagnitude > 0.01f && VillageZone.Contains(pos + move.normalized * 0.8f)) move = Vector2.zero;

            // Kurama Givre gèle les yokai autour de lui
            bool cold = Spirits.KitsuPowers.Chills(pos);
            if (Time.time < slowUntil) cold = true; // ou la Lame des marées
            motor.SetMoveInput(cold ? move * 0.45f : move);
            Moving = move.sqrMagnitude > 0.01f;
            Animate();

            sr.color = Flashing ? new Color(1f, 0.3f, 0.3f) : cold ? Color.Lerp(tint, new Color(0.45f, 0.8f, 1f), 0.6f) : tint;
            ShowAttack();
            if (aura != null && cycle != null) aura.intensity = persistent ? 0.9f : 0.8f * cycle.Darkness;
        }

        // ------------------------------------------------------------------ Attaques

        /// <summary>Le coup de sabre en cours est un gros coup : il interrompt même un samouraï.</summary>
        public static bool Heavy;

        /// <summary>Ceux qu'on n'interrompt qu'avec un gros coup.</summary>
        bool Tough => kind == YokaiKind.Samourai || kind == YokaiKind.Oni;
        /// <summary>Ceux qui attaquent de loin : pas de zone au sol.</summary>
        bool Ranged => kind == YokaiKind.Onibi || kind == YokaiKind.Kappa;
        /// <summary>Le rayon du coup qui tombe au sol (0 = autre sorte d'attaque).</summary>
        float BlastRadius => kind == YokaiKind.Parapluie ? 1.15f : kind == YokaiKind.Lanterne ? 1.9f : kind == YokaiKind.Oni ? 1.7f : 0f;
        Vector2 aimPoint;
        Vector2 BlastCenter(Vector2 pos) => kind == YokaiKind.Parapluie ? aimPoint : kind == YokaiKind.Oni ? pos + aimDir * 1.4f : pos + new Vector2(0f, 0.3f);
        float Top => kind == YokaiKind.Oni ? 2.9f : kind == YokaiKind.Tengu ? 2.3f : kind == YokaiKind.Lanterne ? 2.2f : kind == YokaiKind.Parapluie ? 2f : kind == YokaiKind.Kappa ? 1.65f : 1.35f;

        // Les effets des épées
        int burnLeft;
        float nextBurn, slowUntil;

        /// <summary>Il brûle : un dégât de temps en temps (Lame de braise).</summary>
        public void Burn(int ticks)
        {
            if (!Alive || puppet) return;
            if (burnLeft <= 0) nextBurn = Time.time + 0.7f;
            burnLeft = Mathf.Max(burnLeft, ticks);
        }

        public float Life => maxHp > 0 ? (float)hp / maxHp : 1f;

        /// <summary>Il avance au ralenti (Lame des marées).</summary>
        public void Chill(float seconds) => slowUntil = Mathf.Max(slowUntil, Time.time + seconds);

        /// <returns>Vrai s'il vient d'être vaincu par les flammes.</returns>
        bool TickBurn()
        {
            if (burnLeft <= 0 || Time.time < nextBurn) return false;
            burnLeft--;
            nextBurn = Time.time + 0.7f;
            lastHitter = LocalHitter;
            hp--;
            barUntil = Time.time + 4f;
            flashUntil = Time.time + 0.1f;
            CombatFx.Hit(transform.position, 1, false);
            Building.Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { new Color(1f, 0.5f, 0.2f), new Color(1f, 0.8f, 0.35f) }, 6, 2f, 0.5f, -3f);
            if (hp > 0) return false;
            StartCoroutine(Vanish(true));
            return true;
        }

        enum Act { Libre, Prepare, Frappe, Repos }
        Act act;
        float actStart, actUntil, nextAttack;
        Vector2 aimDir = Vector2.down;
        bool leap, hitDone;
        int maxHp;
        float barUntil;
        SpriteRenderer zone, mark, barBack, barFill;

        /// <summary>Un chef (le maître de la tour, l'Ombre du Givre) : on ne le repousse pas et on ne l'interrompt pas.</summary>
        bool Boss => maxHp >= 15;
        float Size => Mathf.Max(0.5f, transform.localScale.x);
        /// <summary>Il prépare une attaque (envoyé aux invités en coop pour qu'ils la voient venir).</summary>
        public bool Winding => puppet ? puppetWinding : act == Act.Prepare;
        bool puppetWinding;

        static int Attackers(Yokai except)
        {
            int n = 0;
            foreach (var y in All) if (y != null && y != except && y.Alive && (y.act == Act.Prepare || y.act == Act.Frappe)) n++;
            return n;
        }

        void Go(Act a, float seconds)
        {
            act = a;
            actStart = Time.time;
            actUntil = Time.time + seconds;
        }

        /// <summary>Peut-il attaquer d'ici ? Si oui, il se prépare : on voit venir le coup.</summary>
        bool TryAttack(Vector2 to)
        {
            float d = to.magnitude;
            if (Time.time < nextAttack || Attackers(this) >= (Plus.RedMoon.Extra > 0 ? 3 : 2)) return false;
            float prepare;
            leap = false;
            switch (kind)
            {
                case YokaiKind.Samourai:
                    if (d < 1.6f * Size) prepare = 0.6f;
                    else if (d > 2.4f && d < 4.6f && Random.value < Time.deltaTime * 1.2f) { leap = true; prepare = 0.75f; }
                    else return false;
                    break;
                case YokaiKind.Onibi:
                case YokaiKind.Kappa:
                    if (d > 6.5f) return false;
                    prepare = 0.7f;
                    break;
                case YokaiKind.Tengu:
                    if (d > 5.5f) return false;
                    prepare = 0.65f;
                    break;
                case YokaiKind.Lanterne:
                    if (d > 1.8f) return false;
                    prepare = 0.8f;
                    break;
                case YokaiKind.Oni:
                    if (d > 2.6f) return false;
                    prepare = 0.95f;
                    break;
                default:
                    if (d > 4f) return false;
                    prepare = 0.6f;
                    break;
            }
            aimDir = to.normalized;
            aimPoint = (Vector2)transform.position + to;
            hitDone = false;
            Go(Act.Prepare, Boss ? prepare + 0.1f : prepare);
            return true;
        }

        void Launch()
        {
            AudioManager.Play(Sfx.Swing);
            switch (kind)
            {
                case YokaiKind.Samourai:
                    if (leap) motor.Knockback(aimDir * 14f, 0.2f);
                    Go(Act.Frappe, leap ? 0.2f : 0.05f);
                    break;
                case YokaiKind.Onibi:
                    Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.5f);
                    SpiritFlame.Shoot(from, aimDir, contactDamage, puppet);
                    if (Plus.RedMoon.Extra > 0)
                        foreach (float a in new[] { -22f, 22f }) SpiritFlame.Shoot(from, Quaternion.Euler(0f, 0f, a) * aimDir, contactDamage, puppet);
                    Go(Act.Repos, 0.5f);
                    break;
                case YokaiKind.Kappa:
                    Spit(aimDir, contactDamage, puppet);
                    Go(Act.Repos, 0.7f);
                    break;
                case YokaiKind.Parapluie: // un bond jusqu'à la zone rouge
                    motor.Knockback((aimPoint - (Vector2)transform.position) / 0.38f, 0.38f);
                    Go(Act.Frappe, 0.4f);
                    break;
                case YokaiKind.Tengu:
                    motor.Knockback(aimDir * 15f, 0.36f);
                    Go(Act.Frappe, 0.36f);
                    break;
                case YokaiKind.Lanterne:
                case YokaiKind.Oni:
                    Go(Act.Frappe, 0.06f);
                    break;
                default:
                    motor.Knockback(aimDir * 10f, 0.4f);
                    Go(Act.Frappe, 0.4f);
                    break;
            }
        }

        static readonly Color Water = new Color(0.4f, 0.8f, 1f);

        /// <summary>Trois boules d'eau en éventail (le kappa).</summary>
        void Spit(Vector2 dir, int damage, bool visualOnly)
        {
            Vector2 from = (Vector2)transform.position + new Vector2(0f, 0.6f);
            foreach (float a in new[] { -18f, 0f, 18f }) SpiritFlame.Shoot(from, Quaternion.Euler(0f, 0f, a) * dir, damage, visualOnly, Water);
        }

        /// <summary>Le choc au sol : l'onde, la poussière et le tremblement.</summary>
        void ShowBlast(Vector2 at)
        {
            Color c = kind == YokaiKind.Lanterne ? new Color(1f, 0.55f, 0.2f) : kind == YokaiKind.Oni ? new Color(1f, 0.75f, 0.45f) : new Color(1f, 0.6f, 0.7f);
            Plus.Weapons.Wave(at, BlastRadius, c, 0.3f);
            Building.Sparkles.Burst(at, kind == YokaiKind.Lanterne ? new[] { c, new Color(1f, 0.85f, 0.4f) } : Building.Sparkles.Dust, kind == YokaiKind.Parapluie ? 10 : 20, 5f, 0.5f, kind == YokaiKind.Lanterne ? -2f : 4f);
            CombatFx.Shake(kind == YokaiKind.Oni ? 0.16f : 0.06f);
            AudioManager.Play(kind == YokaiKind.Oni ? Sfx.Drum : Sfx.Hit);
        }

        /// <summary>Frappe tous les joueurs pris dans le coup (celui d'ici, et les amis en coop).</summary>
        void Strike(float reach, float minDot) => Strike(transform.position, reach, minDot);

        void Strike(Vector2 pos, float reach, float minDot)
        {
            bool In(Vector2 p)
            {
                Vector2 d = p - pos;
                return d.magnitude < reach && (d.magnitude < 0.5f || Vector2.Dot(d.normalized, aimDir) > minDot);
            }
            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            if (player != null && !VillageGame.UIBlocking && In(player.transform.position)) { hitDone = true; player.GetComponent<PlayerHealth>()?.Hurt(contactDamage, pos); }
            if (NetSync.Instance != null)
                foreach (var r in NetSync.Instance.Remotes)
                    if (r != null && In(r.Position)) { hitDone = true; NetSync.Instance.SendHurt(r.clientId, contactDamage, pos); }
        }

        /// <summary>Une attaque est en cours. Renvoie faux s'il est libre de marcher.</summary>
        bool Acting(Vector2 pos, bool seen, Vector2 target)
        {
            switch (act)
            {
                case Act.Prepare:
                    // Il suit sa cible au début, puis sa direction est fixée : c'est là qu'il faut s'écarter
                    if (seen && Time.time < actStart + (actUntil - actStart) * 0.6f) { aimDir = (target - pos).normalized; aimPoint = pos + Vector2.ClampMagnitude(target - pos, 4.5f); }
                    if (Time.time >= actUntil) Launch();
                    return true;
                case Act.Frappe:
                    if ((kind == YokaiKind.Sanglier || kind == YokaiKind.Tengu) && !hitDone) Strike(0.85f * Size, -1f);
                    if (Time.time < actUntil) return true;
                    if (kind == YokaiKind.Samourai)
                    {
                        CombatFx.Slash(transform, aimDir, 1.4f * Size, new Color(1f, 0.45f, 0.5f), 1);
                        Strike(1.95f * Size, 0.45f);
                    }
                    if (BlastRadius > 0f)
                    {
                        Vector2 at = kind == YokaiKind.Parapluie ? pos : BlastCenter(pos); // il a pu être arrêté par un obstacle
                        ShowBlast(at);
                        Strike(at, BlastRadius, -1f);
                    }
                    Go(Act.Repos, kind == YokaiKind.Oni ? 1.2f : kind == YokaiKind.Samourai ? 0.65f : 0.85f);
                    return true;
                case Act.Repos:
                    if (Time.time < actUntil || Time.time < stunUntil) return true; // (étourdi : il attend)
                    act = Act.Libre;
                    nextAttack = Time.time + Random.Range(0.8f, 1.7f);
                    return false;
            }
            return false;
        }

        /// <summary>Il tourne autour de sa cible en attendant son tour, au lieu de se coller à elle.</summary>
        Vector2 Approach(Vector2 to)
        {
            float d = to.magnitude, ring = Ranged ? 4.2f : kind == YokaiKind.Tengu ? 3.8f : kind == YokaiKind.Sanglier || kind == YokaiKind.Parapluie ? 3f : 2.2f;
            bool ready = (Tough || kind == YokaiKind.Lanterne) && Time.time >= nextAttack && Attackers(this) < 2;
            if (ready || d > ring + 1.2f) return to.normalized;
            Vector2 side = new Vector2(-to.y, to.x).normalized * (netId % 2 == 0 ? 1f : -1f);
            return (to.normalized * Mathf.Clamp(d - ring, -1f, 1f) + side * 0.6f) * 0.65f;
        }

        /// <summary>La zone rouge au sol, le « ! », le tremblement et la barre de vie.</summary>
        void ShowAttack()
        {
            bool on = Winding && !vanishing;
            if (on && mark == null)
            {
                mark = VillageGame.Instance.CreateSprite("Alerte", CombatFx.Mark(), transform.position, transform, 460, lit: false);
                zone = VillageGame.Instance.CreateSprite("Zone", CombatFx.Lane(), transform.position, transform, -55, lit: false);
            }
            if (mark != null)
            {
                mark.enabled = on;
                zone.enabled = on && !Ranged;
            }
            if (on)
            {
                float k = Mathf.Clamp01((Time.time - actStart) / Mathf.Max(0.1f, actUntil - actStart));
                mark.transform.localPosition = new Vector3(0f, Top + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 14f)), 0f);
                Vector2 dir = Facing;
                bool fan = kind == YokaiKind.Samourai && !leap;
                zone.sprite = fan ? CombatFx.Cone() : CombatFx.Lane();
                zone.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                zone.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                zone.transform.localScale = fan ? Vector3.one : new Vector3(kind == YokaiKind.Samourai ? 4.4f : kind == YokaiKind.Tengu ? 5.6f : 4.2f, 1.1f, 1f);
                if (BlastRadius > 0f)
                {
                    // Un cercle, là où le coup va tomber (chez un invité, on ne connaît que la direction)
                    if (puppet) { aimDir = dir; aimPoint = (Vector2)transform.position + dir * 2.5f; }
                    zone.sprite = Plus.PlusArt.Ring();
                    zone.transform.position = BlastCenter(transform.position);
                    zone.transform.localRotation = Quaternion.identity;
                    zone.transform.localScale = Vector3.one * (BlastRadius / 1.44f);
                }
                zone.color = new Color(1f, 0.25f, 0.25f, 0.2f + 0.6f * k);
                sr.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 55f) * 0.04f * k, 0f, 0f);
                if (!Flashing) sr.color = Color.Lerp(tint, new Color(1f, 0.55f, 0.5f), k);
            }
            else sr.transform.localPosition = Vector3.zero;
            sr.transform.localPosition += new Vector3(0f, Height(), 0f);

            // La barre de vie, après un coup
            bool bar = !puppet && !vanishing && maxHp > 0 && (Time.time < barUntil || (Boss && hp < maxHp));
            if (bar && barBack == null)
            {
                barBack = VillageGame.Instance.CreateSprite("Barre", GameArt.White(), transform.position, transform, 455, lit: false);
                barFill = VillageGame.Instance.CreateSprite("Vie", GameArt.White(), transform.position, transform, 456, lit: false);
                barBack.color = new Color(0.12f, 0.07f, 0.14f, 0.9f);
            }
            if (barBack == null) return;
            barBack.enabled = barFill.enabled = bar;
            if (!bar) return;
            float life = Mathf.Clamp01(hp / (float)maxHp), w = 0.95f;
            barBack.transform.localPosition = new Vector3(0f, Top - 0.15f, 0f);
            barBack.transform.localScale = new Vector3((w + 0.12f) * 4f, 0.19f * 4f, 1f); // l'image blanche fait un quart de case
            barFill.transform.localPosition = new Vector3(-w * (1f - life) / 2f, Top - 0.15f, 0f);
            barFill.transform.localScale = new Vector3(w * life * 4f, 0.1f * 4f, 1f);
            barFill.color = life > 0.5f ? new Color(0.85f, 0.4f, 1f) : new Color(1f, 0.4f, 0.45f);
        }

        /// <summary>À quelle hauteur il vole ou saute.</summary>
        float Height()
        {
            float wave = Mathf.Sin(Time.time * 3f + netId);
            switch (kind)
            {
                case YokaiKind.Onibi: return 0.2f + 0.1f * wave;
                case YokaiKind.Lanterne: return 0.25f + 0.1f * wave;
                case YokaiKind.Tengu: return act == Act.Frappe ? 0.15f : 0.5f + 0.12f * wave;
                case YokaiKind.Parapluie:
                    if (act == Act.Frappe) return 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.time - actStart) / Mathf.Max(0.1f, actUntil - actStart)));
                    return Moving ? 0.3f * Mathf.Abs(Mathf.Sin(Time.time * 7f + netId)) : 0f;
                default: return 0f;
            }
        }

        /// <summary>Teinte du yokai (les gardiens de la grotte sont plus sombres).</summary>
        public void SetTint(Color c) { tint = c; if (sr != null) sr.color = c; }

        /// <summary>Le joueur le plus proche qu'il voit : celui de cet écran, ou un ami (coop, chez l'hôte).</summary>
        bool FindTarget(Vector2 pos, out Vector2 target, out RemotePlayer remote, out PlayerInteractor local)
        {
            target = default; remote = null; local = null;
            float best = sightRange * Spirits.KitsuPowers.SightFactor;

            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            if (player != null && !VillageGame.UIBlocking)
            {
                float d = Vector2.Distance(pos, player.transform.position);
                if (d < best) { best = d; target = player.transform.position; local = player; }
            }
            if (NetSync.Instance != null)
                foreach (var rp in NetSync.Instance.Remotes)
                {
                    if (rp == null) continue;
                    float d = Vector2.Distance(pos, rp.Position);
                    if (d < best) { best = d; target = rp.Position; remote = rp; local = null; }
                }
            return local != null || remote != null;
        }

        void Animate()
        {
            animTime = Moving ? animTime + Time.deltaTime : 0f;
            Vector2 f = Facing;

            if (kind >= YokaiKind.Parapluie)
            {
                bool walker = kind == YokaiKind.Kappa || kind == YokaiKind.Oni;
                float rate = kind == YokaiKind.Tengu ? 9f : kind == YokaiKind.Oni ? 4f : 6f;
                sr.sprite = frames[walker && !Moving ? 0 : Mathf.FloorToInt(Time.time * rate + netId) & 3];
                if (Mathf.Abs(f.x) > 0.1f) sr.flipX = f.x > 0f; // l'image regarde vers la gauche
            }
            else if (kind == YokaiKind.Onibi)
            {
                sr.sprite = frames[Mathf.FloorToInt(Time.time * 7f + netId) & 3];
                sr.flipX = false;
            }
            else if (kind == YokaiKind.Samourai && frames.Length >= 16)
            {
                int dir = Mathf.Abs(f.x) > Mathf.Abs(f.y) ? (f.x < 0 ? 2 : 3) : (f.y > 0 ? 1 : 0);
                int frame = Moving ? Mathf.FloorToInt(animTime * 6f) % 4 : 0;
                bool strike = act == Act.Frappe || (act == Act.Repos && Time.time < actStart + 0.2f);
                sr.sprite = strike && frames.Length > 16 + dir ? frames[16 + dir] : frames[frame * 4 + dir];
                sr.flipX = false;
            }
            else
            {
                sr.sprite = frames[Moving ? Mathf.FloorToInt(animTime * 8f) % frames.Length : 0];
                if (Mathf.Abs(f.x) > 0.1f) sr.flipX = f.x > 0f; // l'image regarde vers la gauche
            }
        }

        /// <summary>Chez un invité : la position et l'allure envoyées par l'hôte.</summary>
        public void SetPuppetState(Vector2 pos, int dir, bool moving, bool flash, bool winding)
        {
            if (winding && !puppetWinding) Go(Act.Prepare, 0.6f);
            else if (!winding && puppetWinding)
            {
                // le coup part : on le montre ici aussi (les dégâts viennent de l'hôte)
                if (kind == YokaiKind.Onibi) SpiritFlame.Shoot((Vector2)transform.position + new Vector2(0f, 0.5f), puppetFacing, 0, true);
                else if (kind == YokaiKind.Kappa) Spit(puppetFacing, 0, true);
                else if (BlastRadius > 0f) { aimDir = puppetFacing; aimPoint = (Vector2)transform.position + puppetFacing * 2.5f; ShowBlast(BlastCenter(transform.position)); }
                act = Act.Libre;
            }
            puppetWinding = winding;
            puppetTarget = pos;
            puppetFacing = CharacterVisual.DirVector(dir);
            Moving = moving;
            if (flash && !Flashing) flashUntil = Time.time + 0.12f;
        }

        public void TakeHit(int damage, Vector2 from)
        {
            if (!Alive) return;
            CombatFx.Hit(transform.position, damage, Heavy || damage > Plus.Skills.Damage);
            if (puppet)
            {
                // C'est l'hôte qui compte les coups ; on fait juste rougir le yokai tout de suite
                flashUntil = Time.time + 0.12f;
                NetSync.Instance?.SendYokaiHit(netId, damage, from, Heavy);
                return;
            }
            TakeHitFrom(damage, from, LocalHitter, Heavy);
        }

        float stunUntil;
        /// <summary>Paré au bon moment (voir Plus/Parry) : il reste sur place, et prend deux fois plus de dégâts.</summary>
        public void Stun(float seconds)
        {
            if (!Alive || puppet) return;
            if (Boss) seconds = Mathf.Min(seconds, 1f);
            stunUntil = Time.time + seconds;
            Go(Act.Repos, seconds);
            motor.SetMoveInput(Vector2.zero);
            Plus.StunStars.Show(transform, seconds, 1.5f);
        }

        /// <summary>Un coup de sabre (d'ici, ou d'un ami en coop : "hitter" = son numéro).</summary>
        public void TakeHitFrom(int damage, Vector2 from, ulong hitter, bool heavy)
        {
            if (!Alive || puppet) return;
            if (Time.time < stunUntil) damage *= 2; // étourdi par une parade
            lastHitter = hitter;
            if (hp > maxHp) maxHp = hp;
            hp -= damage;
            barUntil = Time.time + 4f;
            flashUntil = Time.time + 0.12f;
            Vector2 away = ((Vector2)transform.position - from).normalized;
            if (hp <= 0)
            {
                if (hitter == LocalHitter && heavy) { CombatFx.Stop(0.1f); CombatFx.Shake(0.16f); }
                StartCoroutine(Vanish(true));
                return;
            }
            if (Boss) return;
            // Un samouraï qui a commencé son attaque ne s'arrête que sur un gros coup (le troisième)
            bool busy = act == Act.Prepare || act == Act.Frappe;
            if (busy && Tough && !heavy) return;
            motor.Knockback(away * (kind == YokaiKind.Oni ? (heavy ? 5f : 1.5f) : heavy ? 11f : kind == YokaiKind.Samourai ? 4.5f : 7f), 0.15f);
            Go(Act.Repos, heavy ? 0.7f : 0.35f); // le temps de reprendre ses esprits
        }

        /// <summary>Chez un invité : l'hôte annonce que ce yokai disparaît.</summary>
        public void VanishFromNetwork(bool defeated)
        {
            if (!vanishing) StartCoroutine(Vanish(defeated));
        }

        IEnumerator Vanish(bool defeated)
        {
            vanishing = true;
            Moving = false;
            motor.SetMoveInput(Vector2.zero);
            ShowAttack(); // range la zone rouge et la barre de vie
            if (defeated) Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.5f), CombatFx.Souls, 18, 5f, 0.8f, -2f);
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            if (!puppet) Vanishing?.Invoke(this, defeated);

            if (defeated)
            {
                AudioManager.Play(Sfx.YokaiDie);
                if (!puppet)
                {
                    if (lastHitter == LocalHitter || !NetSession.Active || lastHitter == NetSession.LocalId)
                        GiveLoot(VillageGame.Instance != null ? VillageGame.Instance.player : null, kind);
                    else
                        NetSync.Instance?.SendLoot(lastHitter, kind);
                }
            }

            // Il s'envole et s'efface
            Vector3 start = transform.position;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                transform.position = start + new Vector3(0f, k * 0.8f, 0f);
                var c = defeated ? Color.white : tint;
                c.a = 1f - k;
                sr.color = c;
                if (aura != null) aura.intensity *= 0.9f;
                yield return null;
            }
            Destroy(gameObject);
        }

        public static string NameOf(YokaiKind k)
        {
            switch (k)
            {
                case YokaiKind.Sanglier: return "Sanglier-esprit";
                case YokaiKind.Samourai: return "Samouraï possédé";
                case YokaiKind.Onibi: return "Onibi";
                case YokaiKind.Parapluie: return "Kasabō";
                case YokaiKind.Kappa: return "Kappa";
                case YokaiKind.Tengu: return "Tengu";
                case YokaiKind.Lanterne: return "Chōchin";
                default: return "Oni de pierre";
            }
        }

        /// <summary>Le butin d'un yokai vaincu, pour le joueur de cet écran.</summary>
        public static void GiveLoot(PlayerInteractor player, YokaiKind kind)
        {
            if (player == null) return;
            int souls = kind == YokaiKind.Oni ? 3 : kind == YokaiKind.Samourai || kind == YokaiKind.Tengu ? 2 : 1;
            Plus.P.Give(ItemId.AmeYokai, souls);
            Plus.PlusManager.OnLoot(kind);
            string msg = $"{NameOf(kind)} apaisé ! +{souls} {ItemDatabase.Name(ItemId.AmeYokai)}";
            if (Random.value < 0.2f) { Plus.P.Give(ItemId.GraineLune, 1); msg += "  +1 Graines de fleur de lune"; }
            HUD.Instance?.Toast(msg);
        }

        /// <summary>Y a-t-il une lanterne allumée près de ce point ?</summary>
        public static bool NearLantern(Vector2 p, float radius, out Vector2 lanternPos)
        {
            lanternPos = default;
            if (BuildMode.Instance == null) return false;
            float best = radius;
            bool found = false;
            foreach (var b in BuildMode.Instance.Buildings)
            {
                if (b == null || (b.id != BuildingId.Lanterne && b.id != BuildingId.Brasero && b.id != BuildingId.LanternePierre)) continue;
                Vector2 lp = new Vector2(b.origin.x + 0.5f, b.origin.y + 0.5f);
                float d = Vector2.Distance(p, lp);
                if (d < best) { best = d; lanternPos = lp; found = true; }
            }
            // La lueur de Kurama (2 queues et plus) : une petite lanterne qui le suit
            if (!found && Spirits.KitsuPowers.LightAt(p, out var kp)) { lanternPos = kp; found = true; }
            return found;
        }
    }
}
