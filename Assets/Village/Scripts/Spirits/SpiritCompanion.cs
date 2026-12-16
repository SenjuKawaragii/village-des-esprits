using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.Spirits
{
    /// <summary>
    /// Kurama, l'esprit-renard.
    /// - Au début, il attend affamé devant son sanctuaire (torii) : offre-lui un radis ou une fleur de lune.
    /// - Ensuite, il te suit partout, brille doucement la nuit et t'aide :
    ///   parfois +1 ressource quand tu récoltes, et un petit cadeau chaque nuit.
    /// </summary>
    public class SpiritCompanion : MonoBehaviour, IInteractable
    {
        public static SpiritCompanion Instance { get; private set; }

        /// <summary>Le torii du sanctuaire (l'histoire le montre brisé au début, puis réparé).</summary>
        public static SpriteRenderer Shrine { get; private set; }

        public string spiritName = "Kurama";
        public PlayerInteractor player;
        public Vector2 homePosition;

        [Range(0f, 1f)] public float harvestBonusChance = 0.35f;
        public float followSpeed = 6f;

        public bool Befriended { get; private set; }

        SpriteRenderer sr;
        Light2D glow;
        Vector2 velocity;
        float animTime;

        static readonly string[] petLines =
        {
            "Kurama remue la queue, tout content.",
            "Kurama : « Le village revit grâce à toi ! »",
            "Kurama : « Les arbres d'ici cachent parfois des graines magiques… »",
            "Kurama : « La nuit, les fleurs de lune chantent. Tu les entends ? »",
            "Kurama se frotte contre ta jambe.",
        };

        void Awake()
        {
            Instance = this;
            sr = GetComponent<SpriteRenderer>();
        }

        void Start()
        {
            var glowGo = new GameObject("Lueur");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            glow = glowGo.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(0.65f, 0.9f, 1f);
            glow.pointLightOuterRadius = 2.2f;
            glow.pointLightInnerRadius = 0.2f;
            glow.intensity = 0f;

            Harvestable.Harvested += OnHarvested;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
        }

        void OnDestroy()
        {
            Harvestable.Harvested -= OnHarvested;
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        /// <summary>Utilisé au chargement d'une sauvegarde.</summary>
        public void SetBefriended(bool value)
        {
            Befriended = value;
            if (value && player != null) transform.position = player.transform.position + new Vector3(-0.8f, 0f, 0f);
            else transform.position = homePosition;
        }

        // ------------------------------------------------------------------ Ce qu'il est en train de faire

        int act = -1, actFrames;      // la première image de l'animation en cours (-1 = aucune) et leur nombre
        float actFps, actUntil, actStart;
        float air, stillTime, nextIdle, nextHop, nextPounce, nextZ;
        bool busy;                    // un bond : il ne suit plus, la coroutine le déplace
        Vector2? errand;              // un petit tour dans les environs
        Vector2 way = Vector2.down;   // la direction dans laquelle le joueur a marché en dernier
        Transform shadow;
        Vector3 shadowHome;

        static bool Asleep => Interiors.InteriorManager.Instance != null && Interiors.InteriorManager.Instance.Sleeping;
        bool Resting => act == KuramaArt.Sleep || act == KuramaArt.Sit;

        /// <summary>Joue une animation un moment (voir les numéros dans KuramaArt).</summary>
        public void Play(int first, int frames, float fps, float seconds)
        {
            act = first;
            actFrames = frames;
            actFps = fps;
            actStart = Time.time;
            actUntil = Time.time + seconds;
        }

        /// <summary>Content : il saute sur place, les yeux plissés.</summary>
        public void Cheer(float seconds = 1.6f) { if (!busy) Play(KuramaArt.Happy, 2, 7f, seconds); }
        /// <summary>Il lève la tête et ouvre ses queues : un pouvoir, une transformation.</summary>
        public void Cast(float seconds = 0.9f) { if (!busy) Play(KuramaArt.Howl, 2, 7f, seconds); }
        public void Feed() { if (!busy) Play(KuramaArt.Eat, 2, 6f, 1.8f); }

        Vector2 Ground { get => (Vector2)transform.position - new Vector2(0f, air); set => transform.position = value + new Vector2(0f, air); }

        void Lift(float height)
        {
            Vector2 g = Ground;
            air = height;
            Ground = g;
            if (shadow == null) { shadow = transform.Find("Ombre"); if (shadow != null) shadowHome = shadow.localPosition; }
            if (shadow != null) shadow.localPosition = shadowHome + new Vector3(0f, -air, 0f);
        }

        void Update()
        {
            int look = KitsuPowers.Look;
            bool old = look <= 0, moving = false;
            if (act >= 0 && Time.time >= actUntil && !busy) { act = -1; Lift(0f); }

            if (Mount.On && player != null) moving = Carry();
            else if (Befriended && player != null && !busy) moving = Follow(old);
            else if (!Befriended && act < 0 && Time.time > nextIdle)
            {
                // Affamé devant son sanctuaire : il attend, renifle, s'endort
                nextIdle = Time.time + Random.Range(6f, 10f);
                float r = Random.value;
                if (r < 0.5f) Play(KuramaArt.Sit, 2, 1.5f, 6f);
                else if (r < 0.75f) Play(KuramaArt.Sniff, 2, 4f, 2f);
                else Play(KuramaArt.Sleep, 2, 1.2f, 7f);
            }

            animTime += Time.deltaTime;
            Show(look, old, moving);

            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            glow.intensity = (Befriended ? 0.9f : 0.5f) * dark * (KitsuPowers.Has(2) ? 1.4f : 1f);
            glow.enabled = glow.intensity > 0.01f;
        }

        /// <summary>Le joueur est sur son dos : il va où va le joueur. Vrai = il court.</summary>
        bool Carry()
        {
            if (busy) { StopAllCoroutines(); busy = false; }
            act = -1;
            errand = null;
            stillTime = 0f;
            bool going = player.Motor.IsMoving;
            velocity = going ? player.Motor.MoveInput * 6f : Vector2.zero;
            Lift(going ? Mathf.Abs(Mathf.Sin(animTime * 10f)) * 0.07f : 0f);
            Ground = (Vector2)player.transform.position + new Vector2(0f, -0.06f);
            if (Mathf.Abs(velocity.x) > 0.1f) sr.flipX = velocity.x < 0f;
            return going;
        }

        /// <summary>Suit le joueur, ou s'occupe tout seul quand il ne se passe rien. Vrai = il se déplace.</summary>
        bool Follow(bool old)
        {
            Vector2 me = Ground, him = player.transform.position;
            bool still = !player.Motor.IsMoving;
            stillTime = still ? stillTime + Time.deltaTime : 0f;

            if (Asleep) { errand = null; if (act != KuramaArt.Sleep) Play(KuramaArt.Sleep, 2, 1.2f, 1.5f); actUntil = Time.time + 1.5f; }
            else if (act == KuramaArt.Sleep && Vector2.Distance(me, him) > 2.2f) { Play(KuramaArt.Stretch, 1, 1f, 0.45f); nextIdle = Time.time + 5f; }
            else if (act >= 0 && act != KuramaArt.Stretch && Vector2.Distance(me, him) > 2.6f) { act = -1; Lift(0f); } // on s'éloigne : il arrête de jouer
            if (!still && errand.HasValue && Vector2.Distance(me, him) > 2.2f) errand = null;

            if (!still) way = player.Motor.MoveInput.normalized;
            Look4Trouble(me);
            if (busy) return false;

            // On le regarde de près : il s'assoit, tourné vers toi, et attend
            Vector2 between = me - him;
            if (still && between.magnitude < 1.9f && Vector2.Dot(player.Motor.Facing, between.normalized) > 0.7f && (act < 0 || act == KuramaArt.Sit))
            {
                errand = null;
                velocity = Vector2.zero;
                Lift(0f);
                if (Mathf.Abs(between.x) > 0.15f) sr.flipX = between.x > 0f;
                if (act < 0) Play(KuramaArt.Sit, 2, 1.6f, 0.6f); else actUntil = Mathf.Max(actUntil, Time.time + 0.4f);
                nextIdle = Mathf.Max(nextIdle, Time.time + 1.5f);
                return false;
            }
            if (act < 0 && stillTime > 3.5f && Time.time > nextIdle && !VillageGame.UIBlocking) Idle(me, him);

            if (act >= 0)
            {
                velocity = Vector2.zero;
                if (act == KuramaArt.Sleep && Time.time > nextZ) { nextZ = Time.time + 1.4f; StartCoroutine(Zzz()); }
                // Content : il sautille. Endormi ou assis : il reste posé
                Lift(act == KuramaArt.Happy ? Mathf.Abs(Mathf.Sin((Time.time - actStart) * 11f)) * 0.22f : 0f);
                return false;
            }

            // Se place un peu derrière le joueur (ou va voir quelque chose)
            // (d'après la direction de ta marche, pas de ton regard : si tu te retournes, il reste où il est)
            Vector2 goal = errand ?? him - way * 1f + new Vector2(0f, -0.05f);
            if (!errand.HasValue && still && between.magnitude > 0.7f && between.magnitude < 1.6f) goal = me;
            float dist = Vector2.Distance(me, goal);
            if (dist > 6f) // trop loin : il « apparaît » à côté (c'est un esprit !)
            {
                me = goal;
                velocity = Vector2.zero;
                Building.Sparkles.Burst(me + new Vector2(0f, 0.4f), new[] { new Color(1f, 0.75f, 0.4f), Color.white }, 8, 2.5f, 0.5f, -1f);
            }
            me = Vector2.SmoothDamp(me, goal, ref velocity, errand.HasValue ? 0.45f : 0.25f, errand.HasValue ? 2.2f : followSpeed);
            Ground = me;
            if (errand.HasValue && dist < 0.25f)
            {
                errand = null;
                if (Random.value < 0.5f) Play(KuramaArt.Sniff, 2, 4f, 1.8f); else DigHere(1.6f);
            }
            if (Mathf.Abs(velocity.x) > 0.1f) sr.flipX = velocity.x < 0f;

            // En pleine course, il bondit de temps en temps
            float speed = velocity.magnitude;
            if (speed > 3.6f && air <= 0f && Time.time > nextHop) { nextHop = Time.time + Random.Range(1.4f, 3.2f); StartCoroutine(Hop(0.36f, 0.42f)); }
            return speed > 0.4f;
        }

        void Idle(Vector2 me, Vector2 him)
        {
            bool night = DayNightCycle.Instance != null && DayNightCycle.Instance.Darkness > 0.4f;
            nextIdle = Time.time + Random.Range(1.5f, 4f);
            if (stillTime > (night ? 14f : 32f)) { Play(KuramaArt.Sleep, 2, 1.2f, 9999f); return; }
            switch (Random.Range(0, 11))
            {
                case 0: case 1: case 2: Play(KuramaArt.Sit, 2, 1.6f, Random.Range(4f, 7f)); break;
                case 3: Play(KuramaArt.Scratch, 2, 12f, 1.5f); break;
                case 4: Play(KuramaArt.Stretch, 1, 1f, 1f); break;
                case 5: Play(KuramaArt.Yawn, 1, 1f, 1.1f); break;
                case 6: Play(KuramaArt.Shake, 2, 16f, 0.7f); break;
                case 7: Play(KuramaArt.Sniff, 2, 4f, 1.8f); break;
                case 8: if (night) Cast(1.6f); else Cheer(1.2f); break;
                default: errand = him + Random.insideUnitCircle.normalized * Random.Range(1.2f, 2f); break; // un petit tour
            }
        }

        void DigHere(float seconds)
        {
            Play(KuramaArt.Dig, 2, 10f, seconds);
            Building.Sparkles.Burst(Ground + new Vector2(sr.flipX ? -0.5f : 0.5f, 0.1f), Building.Sparkles.Dust, 12, 3f, 0.6f, 7f, 0.1f, true);
        }

        // ------------------------------------------------------------------ Au combat

        /// <summary>Un ennemi tout près : il se tapit, puis lui saute dessus (1 dégât). Il épargne les créatures à capturer.</summary>
        void Look4Trouble(Vector2 me)
        {
            if (busy || VillageGame.UIBlocking || Time.time < nextPounce) return;
            nextPounce = Time.time + 0.4f;
            var foe = Plus.Weapons.Nearest(me, 3.2f);
            if (foe == null) return;
            var creature = foe.GetComponentInParent<Realms.RealmCreature>();
            if (creature != null && !creature.IsEnemy) return;
            nextPounce = Time.time + 4f;
            StartCoroutine(Pounce(foe));
        }

        System.Collections.IEnumerator Pounce(Transform foe)
        {
            busy = true;
            Play(KuramaArt.Crouch, 1, 1f, 5f);
            if (foe != null) sr.flipX = foe.position.x < transform.position.x;
            yield return new WaitForSeconds(0.3f);
            Vector2 from = Ground, to = foe != null ? (Vector2)foe.position + new Vector2(sr.flipX ? 0.5f : -0.5f, -0.05f) : from;
            Play(KuramaArt.Leap, 1, 1f, 5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                if (t > 0.6f) act = KuramaArt.Bite;
                Ground = Vector2.Lerp(from, to, t);
                Lift(Mathf.Sin(t * Mathf.PI) * 0.6f);
                yield return null;
            }
            Lift(0f);
            Play(KuramaArt.Bite, 2, 8f, 0.4f);
            var d = foe != null ? foe.GetComponentInParent<Combat.IDamageable>() : null;
            if (d != null && d.Alive && Vector2.Distance(foe.position, Ground) < 1.3f)
            {
                d.TakeHit(1, Ground);
                AudioManager.Play(Sfx.Hit);
                Building.Sparkles.Burst((Vector2)foe.position + new Vector2(0f, 0.4f), new[] { new Color(1f, 0.7f, 0.3f), Color.white }, 7, 3.5f, 0.35f);
            }
            yield return new WaitForSeconds(0.28f);
            busy = false;
            act = -1;
        }

        System.Collections.IEnumerator Hop(float height, float seconds)
        {
            for (float t = 0f; t < 1f && !busy && act < 0; t += Time.deltaTime / seconds) { Lift(Mathf.Max(0.01f, Mathf.Sin(t * Mathf.PI) * height)); yield return null; }
            if (!busy) Lift(0f);
        }

        // ------------------------------------------------------------------ Les images

        void Show(int look, bool old, bool moving)
        {
            float run = velocity.magnitude;
            if (old)
            {
                // Le petit renard d'origine n'a que quatre images : on joue avec sa silhouette
                var f = SpiritArt.FoxFrames();
                sr.sprite = moving ? f[2 + Mathf.FloorToInt(animTime * (run > 3.4f ? 14f : 10f)) % 2] : f[act >= 0 && !Resting ? Mathf.FloorToInt(animTime * 8f) % 2 : Mathf.FloorToInt(animTime * 1.5f) % 2];
                float squash = act == KuramaArt.Sleep ? 0.72f + 0.03f * Mathf.Sin(animTime * 2f) : act == KuramaArt.Sit || act == KuramaArt.Crouch || act == KuramaArt.Dig ? 0.86f : air > 0.05f ? 1.08f : 1f;
                transform.localScale = new Vector3(2f - squash, squash, 1f) * (0.8f * (Mount.On ? Mount.Scale : 1f));
                return;
            }
            Vector3 size = Vector3.one * (Mount.On ? Mount.Scale : 1f);
            if (transform.localScale != size) transform.localScale = size;

            int frame;
            if (act >= 0)
            {
                frame = act + Mathf.FloorToInt((Time.time - actStart) * actFps) % Mathf.Max(1, actFrames);
                if (act == KuramaArt.Sit && Mathf.Repeat(animTime, 3.1f) < 0.14f) frame = KuramaArt.Sit + 2; // il cligne des yeux
            }
            else if (air > 0.05f) frame = velocity.sqrMagnitude > 0.1f && animTime % 0.42f < 0.24f ? KuramaArt.Leap : KuramaArt.Land;
            else if (moving) frame = run > 3.4f ? KuramaArt.Run + Mathf.FloorToInt(animTime * 12f) % 4 : KuramaArt.Walk + Mathf.FloorToInt(animTime * 9f) % 4;
            else frame = Mathf.Repeat(animTime, 3.7f) < 0.14f ? KuramaArt.Blink : Mathf.FloorToInt(animTime * 4f) % KuramaArt.Idle;
            sr.sprite = KuramaArt.Frame(look - 1, Befriended ? KitsuPowers.Tails : 1, frame);
        }

        static Sprite zed;
        System.Collections.IEnumerator Zzz()
        {
            if (zed == null)
            {
                var c = new PixelCanvas(7, 7);
                var w = new Color32(235, 240, 255, 255);
                c.Rect(1, 5, 5, 1, w).Rect(1, 1, 5, 1, w);
                for (int i = 0; i < 3; i++) c.Set(2 + i, 2 + i, w);
                zed = c.Outline(PixelCanvas.Hex("3a3560")).ToSprite("Z", new Vector2(0.5f, 0.5f));
            }
            Vector2 from = Ground + new Vector2(sr.flipX ? -0.7f : 0.7f, 0.7f);
            var z = VillageGame.Instance.CreateSprite("Zzz", zed, from, null, 360, lit: false);
            for (float t = 0f; t < 1f && z != null; t += Time.deltaTime / 1.8f)
            {
                z.transform.position = from + new Vector2(Mathf.Sin(t * 6f) * 0.12f, t * 0.9f);
                z.transform.localScale = Vector3.one * (0.6f + 0.6f * t);
                z.color = new Color(1f, 1f, 1f, 1f - t * t);
                yield return null;
            }
            if (z != null) Destroy(z.gameObject);
        }
        // ------------------------------------------------------------------ Interaction

        static bool HasOffering(Inventory inv) => inv.Has(ItemId.Radis, 1) || inv.Has(ItemId.FleurDeLune, 1);

        public string Hint(PlayerInteractor p)
        {
            if (Befriended) return $"Kurama ({KitsuPowers.Tails} queue(s)) : caresser, nourrir, pouvoirs";
            return HasOffering(p.Inventory)
                ? "Offrir à manger à l'esprit renard"
                : "Un esprit renard affamé… (il aimerait un radis)";
        }

        public bool Interact(PlayerInteractor p)
        {
            if (Befriended)
            {
                KitsuPowers.OpenMenu(this, p);
                return true;
            }

            var inv = p.Inventory;
            if (!HasOffering(inv))
            {
                HUD.Instance?.ShowDialogue("Esprit renard", "… (Il fixe ton sac avec envie. Un radis lui ferait plaisir.)", 4f);
                return false;
            }

            if (!inv.Remove(ItemId.Radis, 1)) inv.Remove(ItemId.FleurDeLune, 1);
            Befriended = true;
            player = p;
            Feed();
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.ShowDialogue(spiritName, "Merci, voyageur ! Je m'appelle Kurama. Je vais t'aider à faire revivre ce village.", 6f);
            HUD.Instance?.Toast($"{spiritName} l'esprit-renard te suit désormais !");
            return true;
        }

        /// <summary>Une caresse : une petite phrase.</summary>
        public void Pet()
        {
            HUD.Instance?.ShowDialogue(spiritName, petLines[Random.Range(0, petLines.Length)], 3.5f);
            AudioManager.Play(Sfx.Spirit);
            Cheer(2.4f);
            Building.Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.5f, 0.6f), new Color(1f, 0.8f, 0.85f) }, 8, 1.6f, 0.9f, -1.5f);
        }

        void OnHarvested(Harvestable h, PlayerInteractor p)
        {
            if (!Befriended || Vector2.Distance(transform.position, p.transform.position) > 5f) return;
            if (Random.value > harvestBonusChance) return;

            p.Inventory.Add(h.drop, 1);
            HUD.Instance?.Toast($"{spiritName} a trouvé +1 {ItemDatabase.Name(h.drop)} !");
            if (!busy) DigHere(0.9f);
        }

        void OnNewDay(int day)
        {
            if (!Befriended || player == null) return;

            ItemId[] gifts = { ItemId.GraineRadis, ItemId.GraineLune, ItemId.Bois, ItemId.Pierre };
            var gift = gifts[Random.Range(0, gifts.Length)];
            int amount = gift == ItemId.GraineLune ? 1 : Random.Range(1, 3);
            player.Inventory.Add(gift, amount);
            HUD.Instance?.Toast($"Pendant la nuit, {spiritName} t'a apporté {amount} {ItemDatabase.Name(gift)}.");
        }

        // ------------------------------------------------------------------ Création

        /// <summary>Crée le sanctuaire et le renard dans le monde.</summary>
        public static SpiritCompanion Spawn(Vector2 shrinePosition, PlayerInteractor player)
        {
            var game = VillageGame.Instance;
            var shrine = game.CreateSprite("Sanctuaire du renard", SpiritArt.Torii(), shrinePosition);
            Shrine = shrine;
            if (SpiritArt.BigTorii)
            {
                // Grand torii du pack : on bloque seulement les deux piliers, on peut passer sous l'arche
                foreach (float x in new[] { -0.66f, 0.72f })
                {
                    var post = shrine.gameObject.AddComponent<BoxCollider2D>();
                    post.size = new Vector2(0.3f, 0.3f);
                    post.offset = new Vector2(x, 0.15f);
                }
            }
            else
            {
                var col = shrine.gameObject.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.9f, 0.3f);
                col.offset = new Vector2(0f, 0.15f);
            }

            Vector2 home = shrinePosition + new Vector2(0f, -0.6f);
            var foxSr = game.CreateSprite("Kurama (esprit renard)", SpiritArt.FoxFrames()[0], home);
            Decor.VillageDecor.AddShadow(foxSr.transform, 1, 0.04f);
            var trigger = foxSr.gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.4f;
            trigger.offset = new Vector2(0f, 0.35f);
            var rb = foxSr.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var fox = foxSr.gameObject.AddComponent<SpiritCompanion>();
            fox.player = player;
            fox.homePosition = home;
            foxSr.gameObject.AddComponent<KitsuPowerRunner>();
            foxSr.gameObject.AddComponent<KitsuTailsVisual>(); // l'apparence des queues (séparée des pouvoirs)
            return fox;
        }
    }
}
