using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Farming;
using Village.Interiors;
using Village.Player;
using Village.UI;

namespace Village.Life
{
    /// <summary>
    /// Rimuru, le rôdeur du givre : le tout premier habitant, installé dans la vieille maison.
    /// - On lui parle chaque jour et on lui offre des cadeaux : l'amitié monte (0 à 10 cœurs).
    /// - 2 cœurs : il accepte de se balader avec toi (il te suit partout, même dans les maisons).
    /// - 4 cœurs : il combat les yokai à tes côtés.
    /// - 5 cœurs : il ose rester dehors avec toi la nuit.
    /// - 6 cœurs : il te laisse un petit cadeau chaque matin.
    /// - 8 cœurs : il t'aide à récolter (parfois une ressource en plus).
    /// - 10 cœurs : meilleurs amis !
    /// </summary>
    public class RimuruNpc : MonoBehaviour, IInteractable
    {
        public const string Name = "Rimuru";
        static RimuruNpc instance;

        static LifeState S => LifeManager.State;
        public static Vector2Int HomeOrigin => Story.StoryWorld.Sites[Story.StoryWorld.SiteOldHouse].origin;
        static Vector2 Door => new Vector2(HomeOrigin.x + 1.5f, HomeOrigin.y - 0.45f);

        public static int Hearts => Mathf.Clamp(S.rimuruFriend / 10, 0, 10);
        public static bool Following => instance != null && S.rimuruArrived && S.rimuruFollowing;
        public static Sprite Picture => instance != null && instance.body != null ? instance.body.sprite : null;
        public static Vector2? Position => instance != null ? (Vector2?)instance.transform.position : null;

        PlayerMotor motor;
        CharacterVisual visual;
        Rigidbody2D rb;
        Collider2D col;
        SpriteRenderer body;
        Vector2 wanderTarget;
        float timer, stuckTime, nextHit;
        bool walking, asleep;
        bool ignoredPlayer;

        static PlayerInteractor Player => VillageGame.Instance != null ? VillageGame.Instance.player : null;

        // ------------------------------------------------------------------ Création

        public static void EnsureSpawned()
        {
            if (VillageGame.Instance == null) return;
            if (!S.rimuruArrived) { Reset(); return; }
            if (instance != null) return;
            instance = Create(S.rimuruFollowing && Player != null ? (Vector2)Player.transform.position + new Vector2(-0.9f, -0.3f) : Door);
        }

        public static void Reset()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        /// <summary>Rimuru arrive au village (fin de la première quête).</summary>
        public static void Arrive(bool announce)
        {
            if (S.rimuruArrived) return;
            S.rimuruArrived = true;
            EnsureSpawned();
            if (announce)
            {
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.Toast("Rimuru s'installe dans la vieille maison ! Va lui parler.", 5f);
            }
        }

        static RimuruNpc Create(Vector2 pos)
        {
            var game = VillageGame.Instance;
            var go = new GameObject("Rimuru (premier habitant)");
            go.transform.position = pos;
            var bodySr = game.CreateSprite("Corps", null, pos, go.transform);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = 3f;
            var c = go.AddComponent<CapsuleCollider2D>();
            c.direction = CapsuleDirection2D.Horizontal;
            c.size = new Vector2(0.6f, 0.3f);
            c.offset = new Vector2(0f, 0.15f);

            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = 4.6f;

            var visual = go.AddComponent<CharacterVisual>();
            visual.target = bodySr;
            visual.motor = motor;
            var look = CharacterArt.Presets[0].look;
            look.name = Name;
            int idx = PackArt.VillagerIndexOf("Rimuru");
            look.style = idx >= 0 ? CharacterAppearance.StyleVillagerBase + idx : CharacterAppearance.StyleCustom;
            if (idx < 0) look.hair = 3; // sans son image : au moins des cheveux d'une autre couleur
            visual.Apply(look);

            return go.AddComponent<RimuruNpc>();
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            visual = GetComponent<CharacterVisual>();
            rb = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            body = visual != null ? visual.target : GetComponentInChildren<SpriteRenderer>();
        }

        void Start()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            Harvestable.Harvested += OnHarvested;
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            Harvestable.Harvested -= OnHarvested;
            if (instance == this) instance = null;
        }

        // ------------------------------------------------------------------ Amitié

        public static void AddFriendship(int points)
        {
            if (!S.rimuruArrived || points <= 0) return;
            int before = Hearts;
            S.rimuruFriend = Mathf.Min(100, S.rimuruFriend + points);
            int after = Hearts;
            for (int h = before + 1; h <= after; h++) Milestone(h);
        }

        static void Milestone(int hearts)
        {
            int bit = 1 << hearts;
            if ((S.rimuruRewards & bit) != 0) return;
            S.rimuruRewards |= bit;
            string text = null;
            switch (hearts)
            {
                case 2: text = "« Dis… ça te dirait qu'on se balade ensemble ? Je connais pas encore bien le coin. » (Rimuru peut te suivre)"; break;
                case 4: text = "« Les yokai ? Laisse-moi m'en occuper, j'ai mon sabre de givre ! » (Rimuru combat avec toi)"; break;
                case 5: text = "« La nuit ne me fait plus peur quand on est ensemble. » (Rimuru peut rester dehors la nuit)"; break;
                case 6: text = "« Je te laisserai des petites choses devant ta porte, le matin. » (un cadeau chaque matin)"; break;
                case 8: text = "« Je t'aide à récolter, on ira deux fois plus vite ! » (ressources en plus quand il est là)"; break;
                case 10:
                    text = "« T'es mon meilleur ami. Tiens… c'est tout ce que j'avais de précieux. » (+100 pièces, +3 cristaux d'esprit)";
                    Player?.Inventory.AddCoins(100);
                    Player?.Inventory.Add(ItemId.Cristal, 3);
                    break;
            }
            if (text == null) return;
            AudioManager.Play(Sfx.Spirit);
            HUD.Instance?.ShowDialogue($"Rimuru ({hearts} cœurs)", text, 8f);
        }

        static string Taste(ItemId id, out int points)
        {
            switch (id)
            {
                case ItemId.Sushi: case ItemId.Koi: case ItemId.Ragout: points = 12; return "« C'EST MON PLAT PRÉFÉRÉ ! Merci, merci ! »";
                case ItemId.Soupe: case ItemId.Poisson: case ItemId.FleurDeLune: case ItemId.Cristal: points = 7; return "« Oh, j'adore ça ! T'es génial. »";
                case ItemId.Pierre: case ItemId.Minerai: case ItemId.Bois: points = 1; return "« Euh… merci ? Je vais… le garder précieusement. »";
                default: points = 4; return "« C'est gentil, merci ! »";
            }
        }

        // ------------------------------------------------------------------ Interaction

        public string Hint(PlayerInteractor p) => asleep ? null : $"Parler à Rimuru (amitié {Hearts}/10)";

        public bool Interact(PlayerInteractor p)
        {
            if (asleep) return false;
            motor.SetMoveInput(Vector2.zero);
            if (Plus.HeartEvents.TryPlayRimuru()) return true;
            var inv = p.Inventory;
            var entries = new List<ShopUI.Entry>
            {
                new ShopUI.Entry { label = () => S.rimuruTalkDay == LifeManager.Day ? "Discuter (vous avez déjà parlé aujourd'hui)" : "Discuter", onClick = Talk },
                new ShopUI.Entry
                {
                    label = () => inv.SelectedItem == ItemId.None ? "Offrir un cadeau (prends un objet en main)"
                        : S.rimuruGiftDay == LifeManager.Day ? "Offrir un cadeau (déjà fait aujourd'hui)"
                        : $"Offrir : {ItemDatabase.Name(inv.SelectedItem)}",
                    onClick = () => Gift(inv),
                },
                new ShopUI.Entry
                {
                    label = () => S.rimuruFollowing ? "« Rentre te reposer, on se voit plus tard ! »"
                        : Hearts >= 2 ? "« Viens, on se balade ! »" : "« Viens, on se balade ! » (il faut 2 cœurs d'amitié)",
                    onClick = ToggleFollow,
                },
                new ShopUI.Entry { label = () => Plus.RimuruStory.Task != null ? "Son histoire…  (!)" : "Son histoire…", onClick = Plus.RimuruStory.Talk },
            };
            ShopUI.Instance?.Open($"Rimuru — amitié {Hearts}/10 — {Plus.RimuruStory.LevelText}" + (Plus.Birthdays.Today(Name) ? " — c'est son anniversaire !" : ""), entries);
            return true;
        }

        static readonly string[][] Lines =
        {
            new[] { "« Je suis arrivé avec la tempête… Je cherchais un endroit où recommencer. »", "« Ce village a l'air abîmé, mais je sens qu'il peut revivre. »" },
            new[] { "« J'adore les sushis. Si un jour tu pêches, pense à moi ! »", "« Tu as vu le renard du sanctuaire ? Il me regarde bizarrement… »" },
            new[] { "« Mes cheveux ? Ils sont bleus depuis toujours. Ma mère disait que c'était le givre. »", "« Quand je me bats, j'ai l'impression que le froid m'obéit. »" },
            new[] { "« Grâce à toi, je me sens enfin chez moi. »", "« Un jour, on passera le Transporteur ensemble, promis ? »" },
        };

        static void Talk()
        {
            ShopUI.Instance?.Close();
            var tier = Lines[Mathf.Clamp(Hearts / 3, 0, Lines.Length - 1)];
            HUD.Instance?.ShowDialogue("Rimuru", tier[Random.Range(0, tier.Length)], 6f);
            if (S.rimuruTalkDay != LifeManager.Day)
            {
                S.rimuruTalkDay = LifeManager.Day;
                AddFriendship(3);
            }
        }

        static void Gift(Inventory inv)
        {
            var item = inv.SelectedItem;
            if (item == ItemId.None) { HUD.Instance?.Toast("Prends d'abord un objet en main (touches 1 à 0)."); return; }
            if (Plus.Weapons.IsTool(item)) { HUD.Instance?.Toast("Garde tes outils et tes armes !"); return; }
            if (S.rimuruGiftDay == LifeManager.Day) { HUD.Instance?.Toast("Rimuru a déjà reçu un cadeau aujourd'hui."); return; }
            ShopUI.Instance?.Close();
            inv.RemoveFromSelected(1);
            S.rimuruGiftDay = LifeManager.Day;
            string line = Taste(item, out int pts);
            AudioManager.Play(Sfx.Pickup);
            HUD.Instance?.ShowDialogue("Rimuru", line, 5f);
            AddFriendship(pts * Plus.Birthdays.GiftFactor(Name));
        }

        static void ToggleFollow()
        {
            ShopUI.Instance?.Close();
            if (S.rimuruFollowing)
            {
                S.rimuruFollowing = false;
                HUD.Instance?.ShowDialogue("Rimuru", "« D'accord ! Je serai près de chez moi. Viens me chercher quand tu veux. »", 4f);
                return;
            }
            if (Hearts < 2)
            {
                HUD.Instance?.ShowDialogue("Rimuru", "« Hmm… on se connaît à peine. Parlons un peu d'abord ! » (discute avec lui chaque jour, offre-lui des cadeaux)", 6f);
                return;
            }
            if (!Night || Hearts >= 5)
            {
                S.rimuruFollowing = true;
                HUD.Instance?.ShowDialogue("Rimuru", "« C'est parti ! Je te suis. »", 3f);
            }
            else HUD.Instance?.ShowDialogue("Rimuru", "« La nuit ? Avec les yokai ?! Demain matin, promis ! »", 4f);
        }

        // ------------------------------------------------------------------ Chaque jour

        void OnNewDay(int day)
        {
            var p = Player;
            if (p == null || Hearts < 6) return;
            ItemId[] gifts = { ItemId.Soupe, ItemId.Poisson, ItemId.GraineLune, ItemId.Planche, ItemId.Radis };
            var g = gifts[Random.Range(0, gifts.Length)];
            int n = g == ItemId.Planche || g == ItemId.Radis ? 2 : 1;
            int left = p.Inventory.Add(g, n);
            if (left > 0) LifeStorage.Put(g, left);
            HUD.Instance?.Toast($"Rimuru t'a laissé {n} {ItemDatabase.Name(g)} devant ta porte.", 4f);
        }

        void OnHarvested(Harvestable h, PlayerInteractor p)
        {
            if (!Following || Hearts < 8 || Vector2.Distance(transform.position, p.transform.position) > 4f || Random.value > 0.3f) return;
            p.Inventory.Add(h.drop, 1);
            visual?.PlayAttack(0.2f);
            HUD.Instance?.Toast($"Rimuru t'aide : +1 {ItemDatabase.Name(h.drop)} !");
        }

        // ------------------------------------------------------------------ Déplacements

        static bool Night
        {
            get
            {
                var c = DayNightCycle.Instance;
                return c != null && (c.Hour >= 21f || c.Hour < 6.5f);
            }
        }

        void Update()
        {
            var p = Player;
            if (p == null) return;

            if (!ignoredPlayer)
            {
                // Rimuru ne bouscule pas le joueur (sinon il bloque les portes)
                foreach (var pc in p.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(col, pc, true);
                ignoredPlayer = true;
            }

            if (S.rimuruFollowing && Night && Hearts < 5)
            {
                S.rimuruFollowing = false;
                HUD.Instance?.ShowDialogue("Rimuru", "« Il se fait tard… je rentre avant que les yokai sortent ! Bonne nuit ! »", 4f);
            }

            if (S.rimuruFollowing) { SetAsleep(false); Follow(p); return; }
            if (Night) { GoToBed(); return; }
            if (asleep) { SetAsleep(false); Teleport(Door); }
            Wander();
        }

        void Follow(PlayerInteractor p)
        {
            Vector2 pos = transform.position;
            Vector2 pp = p.transform.position;
            Vector2 f = p.Motor.Facing;
            Vector2 side = new Vector2(-f.y, f.x) * 0.55f;
            Vector2 target = pp - f * 1.1f + side;

            // Pas dans la même pièce (ou trop loin) : il nous rejoint d'un coup
            bool sameZone = InteriorManager.RoomAt(pos) == InteriorManager.RoomAt(pp);
            if (!sameZone || Vector2.Distance(pos, pp) > 10f || stuckTime > 2f)
            {
                Teleport(target);
                stuckTime = 0f;
                return;
            }

            // Combat : il fonce sur le yokai le plus proche
            if (Hearts >= 4)
            {
                Yokai best = null;
                float bestD = 6.5f;
                foreach (var y in Yokai.All)
                {
                    if (y == null || !y.Alive || y.puppet) continue;
                    float d = Vector2.Distance(pos, y.transform.position);
                    if (d < bestD && Vector2.Distance(pp, y.transform.position) < 8f) { bestD = d; best = y; }
                }
                if (best != null)
                {
                    Vector2 yp = best.transform.position;
                    if (Plus.RimuruStory.TryIce(pos, best, bestD)) visual?.PlayAttack(0.25f);
                    if (bestD < 1.05f)
                    {
                        motor.SetMoveInput(Vector2.zero);
                        if (Time.time >= nextHit)
                        {
                            nextHit = Time.time + 0.85f;
                            visual?.PlayAttack(0.25f);
                            best.TakeHit(Plus.RimuruStory.Damage, pos);
                            AudioManager.Play(Sfx.Hit);
                        }
                    }
                    else motor.SetMoveInput((yp - pos).normalized);
                    return;
                }
            }

            float dist = Vector2.Distance(pos, target);
            if (dist > 0.45f)
            {
                motor.SetMoveInput((target - pos).normalized * (dist > 2.5f ? 1f : 0.75f));
                stuckTime = rb.linearVelocity.magnitude < 0.2f && dist > 3f ? stuckTime + Time.deltaTime : 0f;
            }
            else
            {
                motor.SetMoveInput(Vector2.zero);
                stuckTime = 0f;
            }
        }

        void Wander()
        {
            Vector2 pos = transform.position;
            if (InteriorManager.RoomAt(pos) != null) { Teleport(Door); return; }
            timer -= Time.deltaTime;
            if (walking)
            {
                Vector2 d = wanderTarget - pos;
                if (d.magnitude < 0.25f || timer <= 0f) { walking = false; timer = Random.Range(2f, 6f); motor.SetMoveInput(Vector2.zero); }
                else motor.SetMoveInput(d.normalized * 0.5f);
                return;
            }
            motor.SetMoveInput(Vector2.zero);
            if (timer > 0f) return;
            // Le jour, il traîne près de chez lui ou sur la place
            wanderTarget = Random.value < 0.3f ? LifeManager.StoryPlaza + Random.insideUnitCircle * 2f : Door + Random.insideUnitCircle * 3f + new Vector2(0f, -1.2f);
            walking = true;
            timer = 6f;
        }

        void GoToBed()
        {
            if (asleep) return;
            Vector2 pos = transform.position;
            if (Vector2.Distance(pos, Door) > 0.5f && InteriorManager.RoomAt(pos) == null)
            {
                motor.SetMoveInput((Door - pos).normalized * 0.6f);
                if (Vector2.Distance(pos, Door) > 14f) Teleport(Door);
                return;
            }
            // Arrivé à sa porte : il entre (on le voit chez lui, près de son futon)
            var house = BuildMode.Instance != null ? BuildMode.Instance.At(HomeOrigin) : null;
            var room = InteriorManager.RoomOf(house);
            if (room != null)
            {
                Teleport(new Vector2(room.floor.x + 4.5f, room.floor.yMax - 1.6f));
                SetAsleep(true, visible: true);
            }
            else SetAsleep(true, visible: false);
        }

        void SetAsleep(bool value, bool visible = true)
        {
            if (asleep == value) return;
            asleep = value;
            motor.SetMoveInput(Vector2.zero);
            walking = false;
            if (body != null) body.enabled = !value || visible;
            if (col != null) col.enabled = !value || visible;
            if (visual != null) { visual.external = value; visual.externalFacing = Vector2.down; visual.externalMoving = false; }
        }

        void Teleport(Vector2 to)
        {
            transform.position = to;
            if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
        }
    }
}
