using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Interiors;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Villagers
{
    public enum VillagerJob { Marchande, Jardinier, Bucheron, TailleurDePierre }

    /// <summary>
    /// Un villageois installé dans une maison. Il a une vraie journée :
    /// - le matin (6h30–12h), il travaille à son poste et on le voit faire
    ///   (la marchande tient son étal, le jardinier arrose les parcelles, le bûcheron coupe, le tailleur taille) ;
    /// - l'après-midi (12h–17h), il se promène près de chez lui ;
    /// - le soir (17h–20h30), il retrouve les autres sur la place ;
    /// - la nuit, il rentre : on le voit chez lui, à côté de son lit.
    /// On peut lui parler et lui offrir un cadeau chaque jour (amitié, 0 à 10 cœurs),
    /// et il a parfois une demande (bulle « ! ») : l'aider rapporte des pièces et de l'amitié.
    /// Plus on est amis, plus il est généreux.
    /// </summary>
    public class Villager : MonoBehaviour, IInteractable
    {
        public string villagerName;
        public VillagerJob job;
        public Vector2Int home;
        public Vector2 door;

        // Amitié et demandes (sauvegardées)
        public int friendship, talkDay, giftDay;
        public ItemId requestItem;
        public int requestCount, requestDay;
        /// <summary>Scènes déjà vues (3, 6, 9 cœurs) et ami déjà invité : voir Plus/VillageLife.</summary>
        public int heartSeen;
        /// <summary>La construction qu'il aimerait près de chez lui (numéro + 1, 0 = aucune), et le jour du prochain souhait.</summary>
        public int wish, wishDay;
        public bool wishHeard;
        public bool HasWish => wish > 0;
        public BuildingId Wish => (BuildingId)(wish - 1);

        PlayerMotor motor;
        CharacterVisual visual;
        SpriteRenderer body, bubble;
        Collider2D col;
        Rigidbody2D rb;

        Vector2 target;
        float timer, nextWork;
        bool walking;
        bool inside;         // rentré chez lui (dans sa pièce, ou caché s'il n'y en a pas)
        Vector2 workSpot;

        public int Hearts => Mathf.Clamp(friendship / 10, 0, 10);
        bool HasRequest => requestCount > 0 && requestDay == LifeManager.Day;

        public CharacterAppearance Look => visual != null ? visual.Current : default;
        public static string JobName(VillagerJob j)
        {
            switch (j)
            {
                case VillagerJob.Marchande: return "marchande";
                case VillagerJob.Jardinier: return "jardinier";
                case VillagerJob.Bucheron: return "bûcheron";
                default: return "tailleur de pierre";
            }
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            visual = GetComponent<CharacterVisual>();
            col = GetComponent<Collider2D>();
            rb = GetComponent<Rigidbody2D>();
            body = visual != null ? visual.target : GetComponentInChildren<SpriteRenderer>();
        }

        void Start()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            timer = Random.Range(0.5f, 3f);
            workSpot = PickWorkSpot();
            bubble = VillageGame.Instance.CreateSprite("Bulle", LifeArt.Bubble(false), (Vector2)transform.position + new Vector2(0f, 1.55f), transform, 400, lit: false);
        }

        void OnDestroy()
        {
            if (seat != null) Leisure.Free(seat, this);
            if (circle != null) Destroy(circle.gameObject);
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
        }

        // ------------------------------------------------------------------ La journée

        enum Moment { Travail, Promenade, Place, Nuit }

        static Moment Now
        {
            get
            {
                var c = DayNightCycle.Instance;
                float h = c != null ? c.Hour : 12f;
                if (h >= 20.5f || h < 6.5f) return Moment.Nuit;
                if (h < 12f) return Moment.Travail;
                if (h < 17f) return Moment.Promenade;
                return Moment.Place;
            }
        }

        Vector2 PickWorkSpot()
        {
            switch (job)
            {
                case VillagerJob.Marchande:
                    // À l'étal s'il est réparé, sinon sur la place
                    var stall = Story.StoryWorld.Sites[Story.StoryWorld.SiteStall].origin;
                    return BuildMode.Instance != null && BuildMode.Instance.At(stall) != null
                        ? new Vector2(stall.x + 1f, stall.y - 0.6f) : LifeManager.StoryPlaza + new Vector2(2f, 0f);
                case VillagerJob.Jardinier:
                    var plot = RandomPlot();
                    return plot != null ? (Vector2)plot.transform.position + new Vector2(0f, -0.6f) : door + new Vector2(2f, -2f);
                default:
                    // Le bûcheron va vers l'arbre le plus proche de chez lui, le tailleur vers le rocher le plus proche
                    var want = job == VillagerJob.Bucheron ? ItemId.Bois : ItemId.Pierre;
                    Harvestable best = null;
                    float bestD = 18f;
                    foreach (var h in Harvestable.All)
                    {
                        if (h == null || h.drop != want) continue;
                        float d = Vector2.Distance(h.transform.position, door);
                        if (d < bestD) { bestD = d; best = h; }
                    }
                    return best != null ? (Vector2)best.transform.position + new Vector2(0.9f, -0.2f) : door + new Vector2(-2f, -2f);
            }
        }

        // ------------------------------------------------------------------ Se détendre (banc, balançoire, feu de camp)

        Seat seat;
        float seatUntil, nextSeat;
        /// <summary>Installé sur un banc, la balançoire ou près du feu.</summary>
        public bool Seated { get; private set; }

        void GoSit(Seat s)
        {
            seat = s;
            Leisure.Take(s, this);
            walking = false;
            seatUntil = Time.time + 12f; // le temps d'y aller ; s'il est bloqué en route, il renonce
        }

        void UpdateSeat(Vector2 pos)
        {
            if (seat.building == null) { LeaveSeat(); return; }
            if (!Seated)
            {
                Vector2 d = seat.front - pos;
                if (d.magnitude > 0.3f && Time.time < seatUntil) { motor.SetMoveInput(d.normalized * 0.6f); return; }
                if (d.magnitude > 0.3f || (seat.swing != null && seat.swing.Busy)) { LeaveSeat(); return; }
                Seated = true;
                seatUntil = Time.time + Random.Range(14f, 26f);
                if (col != null) col.isTrigger = true; // on peut toujours lui parler, mais il ne pousse personne
                if (visual != null) { visual.external = true; visual.externalFacing = seat.look; visual.externalMoving = false; }
                if (body != null) body.sortingOrder = seat.building.id == BuildingId.FeuDeCamp ? 0 : 1; // devant le dossier
                if (seat.swing != null) seat.swing.guest = this;
            }
            motor.SetMoveInput(Vector2.zero);
            if (seat.swing == null) SitAt(seat.at); // la balançoire le déplace elle-même
            if (Time.time >= seatUntil) LeaveSeat();
        }

        public void SitAt(Vector2 at)
        {
            transform.position = at;
            if (rb != null) { rb.position = at; rb.linearVelocity = Vector2.zero; }
        }

        public void LeaveSeat()
        {
            if (seat == null) return;
            var s = seat;
            seat = null;
            Leisure.Free(s, this);
            nextSeat = Time.time + Random.Range(18f, 40f);
            timer = Random.Range(1f, 3f);
            if (!Seated) return;
            Seated = false;
            if (s.swing != null && s.swing.guest == this) s.swing.guest = null;
            if (col != null) col.isTrigger = false;
            if (visual != null) visual.external = false;
            if (body != null) body.sortingOrder = 0;
            Teleport(s.front);
        }

        // ------------------------------------------------------------------ Son souhait

        float nextWishCheck;
        int wishSeen;
        SpriteRenderer circle;

        /// <summary>Le cercle autour de chez lui pendant qu'on tient la bonne construction ; et quand elle est posée, il est ravi.</summary>
        void UpdateWish()
        {
            bool show = HasWish && BuildMode.Instance != null && BuildMode.Instance.Holding(Wish) && !VillageGame.UIBlocking && Plus.P.Outside;
            if (show && circle == null) circle = VillageGame.Instance.CreateSprite("Cercle du souhait", Plus.PlusArt.Ring(), door, null, -55, lit: false);
            if (circle != null)
            {
                circle.enabled = show;
                circle.transform.position = door;
                circle.transform.localScale = Vector3.one * (Wishes.Radius * 2f / 3f); // l'image fait 3 cases
                circle.color = new Color(1f, 0.8f, 0.4f, 0.28f + 0.1f * Mathf.Sin(Time.time * 3f));
            }

            if (!HasWish || inside || Time.time < nextWishCheck) return;
            nextWishCheck = Time.time + 1f;
            if (Network.NetSession.IsClientOnly || VillageGame.UIBlocking || !Plus.P.Started || BuildMode.Instance == null || BuildMode.Instance.HasSelection) return;
            var b = Wishes.Near(Wish, door);
            if (b == null) { wishSeen = 0; return; }
            if (++wishSeen < 3) return; // on laisse le temps de se raviser

            var id = Wish;
            int coins = Wishes.Reward(id);
            wish = 0;
            wishSeen = 0;
            wishHeard = false;
            wishDay = LifeManager.Day + Random.Range(2, 5);
            nextSeat = 0f;
            timer = 0f;
            Plus.P.Inv?.AddCoins(coins);
            Plus.Skills.AddXp(10);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst((Vector2)b.transform.position + new Vector2(0f, 0.8f), Sparkles.Party, 30, 6f, 1.2f, 5f);
            if (body != null && body.GetComponent<Hop>() == null) body.gameObject.AddComponent<Hop>();
            HUD.Instance?.ShowDialogue(villagerName, $"« {Wishes.Name(id)} ! Juste à côté de chez moi ! Tu t'en es souvenu… Merci ! » (+{coins} pièces)", 6f);
            AddFriendship(15);
        }

        float nextGreet, greetUntil;

        /// <summary>Quand tu passes près de lui : un petit cœur, et le bavard sautille de joie.</summary>
        void Greet(Vector2 pos)
        {
            nextGreet = Time.time + 0.5f;
            var p = Plus.P.Player;
            if (p == null || Vector2.Distance(pos, p.transform.position) > 2.4f) return;
            nextGreet = Time.time + Random.Range(40f, 70f);
            if (!Personality.Greets(this)) return;
            greetUntil = Time.time + 1.8f;
            if (Seated) return;
            if (Personality.Of(this) == Trait.Bavard && body != null && body.GetComponent<Hop>() == null) body.gameObject.AddComponent<Hop>();
        }

        static CropPlot RandomPlot()
        {
            if (BuildMode.Instance == null) return null;
            var plots = new List<CropPlot>();
            foreach (var b in BuildMode.Instance.Buildings)
            {
                var c = b != null ? b.GetComponent<CropPlot>() : null;
                if (c != null) plots.Add(c);
            }
            return plots.Count > 0 ? plots[Random.Range(0, plots.Count)] : null;
        }

        bool away; // parti avec la bande (voir Plus/Band)

        void Update()
        {
            if (Plus.Band.Away(villagerName))
            {
                if (!away) { away = true; if (seat != null) LeaveSeat(); SetInside(true, visible: false); }
                if (bubble != null) bubble.enabled = false;
                if (circle != null) circle.enabled = false;
                motor.SetMoveInput(Vector2.zero);
                return;
            }
            if (away) { away = false; SetInside(false); Teleport(door); }
            Vector2 pos = transform.position;
            bool call = HasRequest || (HasWish && !wishHeard) || Plus.HeartEvents.Waiting(this);
            // Deux voisins installés côte à côte : de temps en temps, un petit cœur
            bool chat = !call && Seated && Mathf.Repeat(Time.time + (seat != null ? seat.index * 3f : 0f), 6f) < 2f && Leisure.HasCompany(seat, this);
            if (bubble != null)
            {
                bool hello = !call && Time.time < greetUntil;
                bubble.enabled = (call || chat || hello) && !inside && !VillageGame.UIBlocking;
                if (bubble.enabled) bubble.sprite = LifeArt.Bubble(chat || hello);
            }
            if (Time.time >= nextGreet && !inside && !VillageGame.UIBlocking) Greet(pos);
            UpdateWish();

            var moment = Now;
            if (seat != null)
            {
                if (moment == Moment.Nuit || moment == Moment.Travail || inside) { LeaveSeat(); return; }
                UpdateSeat(pos);
                return;
            }
            if (moment == Moment.Nuit)
            {
                if (inside) { motor.SetMoveInput(Vector2.zero); return; }
                if (Vector2.Distance(pos, door) < 0.45f) { GoInside(); return; }
                if (Vector2.Distance(pos, door) > 16f) { Teleport(door); return; }
                motor.SetMoveInput((door - pos).normalized * 0.65f);
                return;
            }

            if (inside) { SetInside(false); Teleport(door); return; }

            Vector2 anchor = moment == Moment.Travail ? workSpot
                : moment == Moment.Place ? LifeManager.StoryPlaza + new Vector2((Mathf.Abs(villagerName.GetHashCode()) % 5) - 2f, 0.3f)
                : door + new Vector2(0f, -1.5f);
            float radius = moment == Moment.Travail ? 0.6f : moment == Moment.Place ? 1.4f : 3.5f;

            // Loin de son but (le matin, le soir) : il y va d'un pas décidé
            if (Vector2.Distance(pos, anchor) > radius + 2.5f)
            {
                walking = false;
                if (Vector2.Distance(pos, anchor) > 22f) { Teleport(anchor); return; }
                motor.SetMoveInput((anchor - pos).normalized * 0.7f);
                return;
            }

            if (moment == Moment.Travail && Time.time >= nextWork && !walking) DoWork();

            timer -= Time.deltaTime;
            if (walking)
            {
                Vector2 d = target - pos;
                if (d.magnitude < 0.2f || timer <= 0f) { walking = false; timer = Random.Range(2f, 6f); motor.SetMoveInput(Vector2.zero); }
                else motor.SetMoveInput(d.normalized * 0.5f);
            }
            else
            {
                motor.SetMoveInput(Vector2.zero);
                if (timer <= 0f && moment != Moment.Travail && Time.time >= nextSeat && !Plus.P.Busy)
                {
                    nextSeat = Time.time + 8f;
                    var s = Random.value < 0.7f ? Leisure.Find(this, pos, 14f) : null;
                    if (s != null) { GoSit(s); return; }
                }
                if (timer <= 0f)
                {
                    target = anchor + Random.insideUnitCircle * radius;
                    if (VillageGame.Instance != null && !VillageGame.Instance.InsideMap(target, 1f)) target = anchor;
                    walking = true;
                    timer = 5f;
                }
            }
        }

        /// <summary>On le voit travailler : un geste, et parfois un vrai coup de main.</summary>
        void DoWork()
        {
            nextWork = Time.time + Random.Range(1.6f, 3f);
            if (job == VillagerJob.Marchande) return; // elle attend les clients à son étal
            visual?.PlayAttack(0.3f);
            if (job != VillagerJob.Jardinier) return;
            // Le jardinier arrose une parcelle plantée près de lui
            if (BuildMode.Instance == null) return;
            foreach (var b in BuildMode.Instance.Buildings)
            {
                var c = b != null ? b.GetComponent<CropPlot>() : null;
                if (c == null || c.IsEmpty || c.Watered || Vector2.Distance(c.transform.position, transform.position) > 2.5f) continue;
                c.WaterFromWell();
                AudioManager.Play(Sfx.Water);
                return;
            }
            workSpot = PickWorkSpot(); // tout est arrosé ici : il change de parcelle
        }

        public void HomeMoved(Vector2Int newHome, Vector2 newDoor)
        {
            home = newHome;
            door = newDoor;
            if (inside) GoInside();
        }

        void GoInside()
        {
            var house = BuildMode.Instance != null ? BuildMode.Instance.At(home) : null;
            var room = InteriorManager.RoomOf(house);
            if (room != null)
            {
                // On le voit chez lui, à côté de son lit
                Teleport(new Vector2(room.floor.x + 2.2f + Mathf.Abs(villagerName.GetHashCode()) % 3, room.floor.yMax - 1.7f));
                SetInside(true, visible: true);
            }
            else SetInside(true, visible: false);
        }

        void SetInside(bool value, bool visible = false)
        {
            inside = value;
            if (body != null) body.enabled = !value || visible;
            if (col != null) col.enabled = !value || visible;
            walking = false;
            motor.SetMoveInput(Vector2.zero);
            if (visual != null) { visual.external = value; visual.externalFacing = Vector2.down; visual.externalMoving = false; }
        }

        void Teleport(Vector2 p)
        {
            transform.position = p;
            if (rb != null) { rb.position = p; rb.linearVelocity = Vector2.zero; }
        }

        // ------------------------------------------------------------------ Interaction

        public string Hint(PlayerInteractor player)
        {
            if (away) return null;
            if (inside) return Now == Moment.Nuit ? $"{villagerName} se repose. Chut !" : null;
            return $"Parler à {villagerName} ({JobName(job)}, amitié {Hearts}/10)" + (Plus.HeartEvents.Waiting(this) ? " — veut te parler !" : HasRequest ? " — a besoin d'aide !" : HasWish && !wishHeard ? " — a un souhait !" : "");
        }

        public bool Interact(PlayerInteractor player)
        {
            if (inside)
            {
                HUD.Instance?.ShowDialogue(villagerName, "Zzz… Hmm ? Il est tard… Reviens demain matin…", 3f);
                return true;
            }
            motor.SetMoveInput(Vector2.zero);
            walking = false;
            timer = 4f;
            var inv = player.Inventory;
            if (Plus.HeartEvents.TryPlay(this)) return true;

            var entries = new List<ShopUI.Entry>();
            // Le métier
            switch (job)
            {
                case VillagerJob.Marchande:
                    // Seulement ce qu'on a dans le sac, pour une liste courte
                    foreach (var (item, price) in Prices) if (inv.Count(item) > 0) entries.Add(SellEntry(inv, item, price));
                    if (entries.Count == 0) entries.Add(new ShopUI.Entry { label = () => "Vendre (rapporte-lui récoltes, poissons, âmes de yokai…)", onClick = () => { } });
                    if (inv.Capacity < Inventory.TotalSlots) entries.Add(BagEntry(inv));
                    break;
                case VillagerJob.Jardinier:
                    entries.Add(BuyEntry(inv, ItemId.GraineRadis, 3));
                    entries.Add(BuyEntry(inv, ItemId.GraineLune, 8));
                    break;
                case VillagerJob.Bucheron:
                    entries.Add(BuyEntry(inv, ItemId.Planche, 4));
                    break;
                default:
                    entries.Add(BuyEntry(inv, ItemId.Brique, 4));
                    break;
            }
            // La vie sociale
            entries.Add(new ShopUI.Entry { label = () => talkDay == LifeManager.Day ? "Discuter (déjà fait aujourd'hui)" : "Discuter", onClick = Talk });
            entries.Add(new ShopUI.Entry
            {
                label = () => inv.SelectedItem == ItemId.None ? "Offrir un cadeau (prends un objet en main)"
                    : giftDay == LifeManager.Day ? "Offrir un cadeau (déjà fait aujourd'hui)"
                    : $"Offrir : {ItemDatabase.Name(inv.SelectedItem)}",
                onClick = () => Gift(inv),
            });
            if (HasRequest)
                entries.Add(new ShopUI.Entry
                {
                    label = () => $"Sa demande : {requestCount} {ItemDatabase.Name(requestItem)}  (tu en as {inv.Count(requestItem)}) → {RequestReward} pièces",
                    onClick = () => Fulfill(inv),
                });

            if (HasWish)
                entries.Add(new ShopUI.Entry
                {
                    label = () => $"Son souhait : {Wishes.Name(Wish).ToLower()}, près de chez lui → {Wishes.Reward(Wish)} pièces",
                    onClick = () =>
                    {
                        ShopUI.Instance?.Close();
                        wishHeard = true;
                        HUD.Instance?.ShowDialogue(villagerName, $"{Wishes.Text(Wish)}\n(Construire → {Wishes.Name(Wish)}, dans le cercle autour de sa maison)", 8f);
                    },
                });

            if (Plus.VillageLife.CanInvite(this) && !Network.NetSession.IsClientOnly)
                entries.Add(new ShopUI.Entry { label = () => "« Tu aurais un ami qui voudrait vivre ici ? »", onClick = () => Plus.VillageLife.Invite(this) });

            string spouse = Plus.VillageLife.SpouseName(this);
            ShopUI.Instance?.Open($"{villagerName} ({JobName(job)}, {Personality.Name(this)}) — amitié {Hearts}/10" + (spouse != null ? $" — en couple avec {spouse}" : "")
                + (Plus.Birthdays.Today(villagerName) ? " — c'est son anniversaire !" : ""), entries);
            return true;
        }

        static readonly (ItemId item, int price)[] Prices =
        {
            (ItemId.Radis, 6), (ItemId.FleurDeLune, 20), (ItemId.Poisson, 9), (ItemId.Koi, 60), (ItemId.Sushi, 30), (ItemId.AmeYokai, 15), (ItemId.Bois, 1), (ItemId.Pierre, 1),
        };

        static readonly (int coins, Cost[] cost)[] Bags =
        {
            (60, new[] { new Cost(ItemId.Papier, 4) }), (150, new[] { new Cost(ItemId.Papier, 6), new Cost(ItemId.Lingot, 2) }),
            (400, new[] { new Cost(ItemId.Papier, 8), new Cost(ItemId.Lingot, 4), new Cost(ItemId.LingotOr, 1) }),
            (900, new[] { new Cost(ItemId.Papier, 10), new Cost(ItemId.LingotOr, 3), new Cost(ItemId.Cristal, 3) }),
        };

        /// <summary>Un sac de plus : une page de 40 cases de plus à chaque fois.</summary>
        static ShopUI.Entry BagEntry(Inventory inv) => new ShopUI.Entry
        {
            label = () =>
            {
                int level = LifeManager.State.plus.bagLevel;
                return level >= Bags.Length ? "Ton sac est aussi grand que possible ✔" : $"Un sac de plus (page {level + 2}, +40 cases) : {Bags[level].coins} pièces + {Story.StoryWorld.CostText(Bags[level].cost)}";
            },
            onClick = () =>
            {
                var plus = LifeManager.State.plus;
                if (plus.bagLevel >= Bags.Length) return;
                var (coins, cost) = Bags[plus.bagLevel];
                if (inv.Coins < coins || !inv.CanAfford(cost)) { HUD.Instance?.Toast($"Il faut {coins} pièces et {Story.StoryWorld.CostText(cost)}."); return; }
                inv.SpendCoins(coins);
                inv.Pay(cost);
                plus.bagLevel++;
                AudioManager.Play(Sfx.Build);
                HUD.Instance?.Toast($"Ton sac a maintenant {inv.Capacity / Inventory.PageSlots} pages, {inv.Capacity} cases ! (touche I, ou bouton Sac)", 4f);
            },
        };

        int SellPrice(int basePrice) => (basePrice + (Hearts >= 5 ? Mathf.Max(1, basePrice / 5) : 0)) * LifeManager.SellMultiplier;

        ShopUI.Entry SellEntry(Inventory inv, ItemId item, int basePrice) => new ShopUI.Entry
        {
            label = () => $"Vendre {ItemDatabase.Name(item)} : {SellPrice(basePrice)} pièce(s) l'unité  (tu en as {inv.Count(item)})",
            onClick = () =>
            {
                int n = inv.Count(item);
                if (n == 0) { HUD.Instance?.Toast($"Tu n'as pas de {ItemDatabase.Name(item)}."); return; }
                int price = SellPrice(basePrice);
                inv.Remove(item, n);
                inv.AddCoins(n * price);
                AudioManager.Play(Sfx.Coin);
                HUD.Instance?.Toast($"Vendu : {n} {ItemDatabase.Name(item)} pour {n * price} pièces");
            },
        };

        int BuyPrice(int basePrice) => Hearts >= 5 ? Mathf.Max(1, basePrice - Mathf.Max(1, basePrice / 4)) : basePrice;

        ShopUI.Entry BuyEntry(Inventory inv, ItemId item, int basePrice) => new ShopUI.Entry
        {
            label = () => $"Acheter 1 {ItemDatabase.Name(item)} : {BuyPrice(basePrice)} pièces  (tu as {inv.Coins} pièces)",
            onClick = () =>
            {
                if (!inv.SpendCoins(BuyPrice(basePrice))) { HUD.Instance?.Toast("Pas assez de pièces."); return; }
                LifeStorage.Put(item, inv.Add(item, 1));
                AudioManager.Play(Sfx.Coin);
            },
        };

        // ------------------------------------------------------------------ Amitié

        public void AddFriendship(int points)
        {
            int before = Hearts;
            friendship = Mathf.Clamp(friendship + points, 0, 100);
            if (Hearts > before && (Hearts == 3 || Hearts == 5 || Hearts == 8 || Hearts == 10))
            {
                string perk = Hearts == 3 ? "Il te salue joyeusement quand tu passes."
                    : Hearts == 5 ? (job == VillagerJob.Marchande ? "Elle te paie un peu mieux tes récoltes." : job == VillagerJob.Jardinier ? "Il te fait un prix sur les graines." : "Il t'en dépose davantage chaque matin, et te fait un prix.")
                    : Hearts == 8 ? "Il te laisse parfois un petit cadeau le matin."
                    : "Vous êtes les meilleurs amis du monde !";
                AudioManager.Play(Sfx.Spirit);
                HUD.Instance?.Toast($"{villagerName} : {Hearts} cœurs d'amitié ! {perk}", 5f);
            }
        }

        static readonly string[] Chatter =
        {
            "Il fait bon vivre ici, maintenant.", "Tu as vu le renard du sanctuaire ? Il est de plus en plus beau.",
            "La nuit, j'entends les yokai rôder… heureusement que tu es là.", "Tu devrais essayer l'onsen, c'est divin !",
            "On raconte qu'il y a des koïs dorés dans l'étang. Les jours de pluie, ils mordent mieux.",
            "Rimuru est arrivé avec la tempête… un drôle de garçon, mais gentil.", "J'ai hâte à la prochaine fête !",
        };

        string JobLine()
        {
            switch (job)
            {
                case VillagerJob.Marchande: return "Le matin je tiens mon étal. Apporte-moi tes récoltes et tes poissons !";
                case VillagerJob.Jardinier: return "Le matin j'arrose tes parcelles, ne t'inquiète pas.";
                case VillagerJob.Bucheron: return "Je coupe du bois chaque matin. Je t'en dépose un peu devant ta porte !";
                default: return "Ces rochers sont pleins de belle pierre. Je t'en apporte chaque matin.";
            }
        }

        void Talk()
        {
            ShopUI.Instance?.Close();
            bool rumor = Plus.VillageLife.TellRumor(villagerName);
            string line = Random.value < 0.15f ? JobLine() : Random.value < 0.12f ? Chatter[Random.Range(0, Chatter.Length)] : Personality.Line(this);
            if (Seated && seat.Line != null) line = seat.Line;
            if (LifeManager.FestivalToday) line = "C'est la fête aujourd'hui ! Tu viens sur la place ?";
            if (!rumor) HUD.Instance?.ShowDialogue(villagerName, line, 5f);
            if (talkDay != LifeManager.Day) { talkDay = LifeManager.Day; AddFriendship(3); }
        }

        ItemId Favorite => job == VillagerJob.Marchande ? ItemId.Koi : job == VillagerJob.Jardinier ? ItemId.FleurDeLune
            : job == VillagerJob.Bucheron ? ItemId.Ragout : ItemId.Sushi;

        void Gift(Inventory inv)
        {
            var item = inv.SelectedItem;
            if (item == ItemId.None) { HUD.Instance?.Toast("Prends d'abord un objet en main (touches 1 à 0)."); return; }
            if (Plus.Weapons.IsTool(item)) { HUD.Instance?.Toast("Garde tes outils et tes armes !"); return; }
            if (giftDay == LifeManager.Day) { HUD.Instance?.Toast($"{villagerName} a déjà reçu un cadeau aujourd'hui."); return; }
            ShopUI.Instance?.Close();
            inv.RemoveFromSelected(1);
            giftDay = LifeManager.Day;
            int pts;
            string line;
            if (item == Favorite) { pts = 12; line = "C'est exactement ce que j'adore ! Comment tu as deviné ?!"; }
            else if (item == ItemId.Soupe || item == ItemId.Sushi || item == ItemId.Ragout || item == ItemId.FleurDeLune || item == ItemId.Koi) { pts = 7; line = "Oh, c'est délicieux, merci beaucoup !"; }
            else if (item == ItemId.Bois || item == ItemId.Pierre || item == ItemId.AmeYokai) { pts = 1; line = "Euh… merci ?"; }
            else { pts = 4; line = "C'est gentil, merci !"; }
            // Son caractère compte aussi
            bool food = item == ItemId.Soupe || item == ItemId.Sushi || item == ItemId.Ragout || item == ItemId.Poisson || item == ItemId.Koi || item == ItemId.Radis;
            if (Personality.Of(this) == Trait.Gourmand && food) { pts += 3; line = "À manger ! Pour moi ?! Tu es la meilleure personne du monde."; }
            else if (Personality.Of(this) == Trait.Brave && item == ItemId.AmeYokai) { pts = 8; line = "Une âme de yokai ! Un vrai trophée ! Je la montrerai à tout le monde."; }
            else if (Personality.Of(this) == Trait.Reveur && (item == ItemId.Cristal || item == ItemId.FleurDeLune)) { pts += 4; line = "On dirait un morceau de lune… Je vais la regarder toute la nuit."; }
            AudioManager.Play(Sfx.Pickup);
            HUD.Instance?.ShowDialogue(villagerName, line, 4f);
            AddFriendship(pts * Plus.Birthdays.GiftFactor(villagerName));
            if (Plus.Birthdays.Today(villagerName)) HUD.Instance?.Toast($"Joyeux anniversaire, {villagerName} ! (amitié ×3)", 4f);
        }

        int RequestReward => requestCount * (requestItem == ItemId.Poisson ? 14 : requestItem == ItemId.FleurDeLune ? 26 : requestItem == ItemId.Soupe ? 25 : 8) + 5;

        void Fulfill(Inventory inv)
        {
            if (!HasRequest) return;
            if (inv.Count(requestItem) < requestCount) { HUD.Instance?.Toast($"Il te faut {requestCount} {ItemDatabase.Name(requestItem)}."); return; }
            ShopUI.Instance?.Close();
            inv.Remove(requestItem, requestCount);
            inv.AddCoins(RequestReward);
            requestCount = 0;
            AudioManager.Play(Sfx.Coin);
            HUD.Instance?.ShowDialogue(villagerName, $"Merci mille fois ! Tiens, {RequestRewardText}.", 4f);
            AddFriendship(10);
        }

        string RequestRewardText => "voilà pour ta peine";

        static readonly ItemId[] RequestPool = { ItemId.Radis, ItemId.Bois, ItemId.Pierre, ItemId.Poisson, ItemId.Soupe, ItemId.FleurDeLune, ItemId.Planche };

        void NewRequest()
        {
            requestItem = RequestPool[Random.Range(0, RequestPool.Length)];
            requestCount = requestItem == ItemId.Bois || requestItem == ItemId.Pierre ? Random.Range(5, 11)
                : requestItem == ItemId.Radis ? Random.Range(2, 5) : requestItem == ItemId.Planche ? Random.Range(2, 4) : 1;
            requestDay = LifeManager.Day;
        }

        // ------------------------------------------------------------------ Chaque matin

        void OnNewDay(int day)
        {
            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            workSpot = PickWorkSpot();
            if (Network.NetSession.IsClientOnly) return;
            if (Random.value < 0.4f) NewRequest(); else requestCount = 0;
            if (!HasWish && day >= wishDay && Random.value < 0.5f && Wishes.Pick(this, out var dream))
            {
                wish = (int)dream + 1;
                wishHeard = false;
            }
            if (player == null) return;

            bool generous = Hearts >= 5;
            if (job == VillagerJob.Bucheron)
            {
                int n = generous ? 5 : 3;
                LifeStorage.Put(ItemId.Bois, player.Inventory.Add(ItemId.Bois, n));
                HUD.Instance?.Toast($"{villagerName} t'a déposé {n} Bois.");
            }
            else if (job == VillagerJob.TailleurDePierre)
            {
                int n = generous ? 4 : 2;
                LifeStorage.Put(ItemId.Pierre, player.Inventory.Add(ItemId.Pierre, n));
                HUD.Instance?.Toast($"{villagerName} t'a déposé {n} Pierre.");
            }
            if (Hearts >= 8 && Random.value < 0.4f)
            {
                var g = Favorite == ItemId.Koi ? ItemId.Sushi : ItemId.Soupe;
                LifeStorage.Put(g, player.Inventory.Add(g, 1));
                HUD.Instance?.Toast($"{villagerName} t'a laissé un cadeau : 1 {ItemDatabase.Name(g)}.");
            }
        }
    }
}
