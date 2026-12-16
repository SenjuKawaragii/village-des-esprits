using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.UI;
using Village.Villagers;

namespace Village.Plus
{
    /// <summary>
    /// Les surprises du jour. Certains matins, il se passe quelque chose au village :
    /// 1 un marchand de passage, 2 un enfant perdu, 3 un trésor enterré, 4 un petit lapin de lune blessé, 5 un tanuki farceur.
    /// Elle s'annonce en haut de l'écran, elle est marquée sur la carte, et elle disparaît à 19 h.
    /// </summary>
    public class Surprises : MonoBehaviour
    {
        static Surprises instance;
        static PlusState S => P.S;

        const float From = 7f, To = 19f;
        const int Merchant = 1, Child = 2, Dig = 3, Rabbit = 4, Trickster = 5;

        GameObject root;
        SpriteRenderer body;
        PlayerMotor motor;
        bool following, announced;
        float nextSparkle, calmUntil;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        static bool Running => S.surprise > 0 && S.surpriseDay == LifeManager.Day && LifeManager.Hour >= From && LifeManager.Hour < To;

        /// <summary>Pour la carte (null = rien aujourd'hui).</summary>
        public static Vector2? Target => instance != null && instance.root != null && Running ? (Vector2?)instance.root.transform.position : null;

        /// <summary>Pour le journal (null = rien aujourd'hui).</summary>
        public static string Text
        {
            get
            {
                if (!Running) return null;
                switch (S.surprise)
                {
                    case Merchant: return "Un marchand de passage a posé sa charrette près de la place. Il repart à 19 h.";
                    case Child: return instance != null && instance.following ? "Ramène l'enfant perdu sur la place du village." : "Un enfant s'est perdu autour du village. Retrouve-le avant ce soir !";
                    case Dig: return "De la terre qui brille… Quelque chose est enterré là. Creuse !";
                    case Rabbit: return S.surpriseStep > 0 ? "Le lapin de lune va mieux. Il se repose encore un peu." : "Un petit lapin de lune est blessé. Apporte-lui un radis, une soupe ou une fleur de lune.";
                    default: return $"Un tanuki farceur a volé des pièces au village ! Attrape-le 3 fois. ({S.surpriseStep}/3)";
                }
            }
        }

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.Clear();
            instance.announced = false;
        }

        void Clear()
        {
            if (root != null) Destroy(root);
            root = null;
            body = null;
            motor = null;
            following = false;
        }

        public static void NewDay(int day)
        {
            if (instance == null || Network.NetSession.IsClientOnly) return;
            instance.Clear();
            instance.announced = false;

            // Le lapin soigné dit merci le lendemain
            if (S.rabbitDay > 0 && day > S.rabbitDay)
            {
                S.rabbitDay = 0;
                P.Give(ItemId.Cristal, 1);
                P.Give(ItemId.GraineLune, 3);
                AudioManager.Play(Sfx.Spirit);
                P.Say("Devant ta porte…", "De petites traces de pattes, et un cadeau posé sur une feuille : le lapin de lune va mieux ! (+1 cristal d'esprit, +3 graines de fleur de lune)", 8f);
            }

            int before = S.surprise;
            S.surprise = 0;
            if (day < 2 || LifeManager.FestivalToday || Random.value > 0.6f) return;
            int kind = Random.Range(1, 6);
            if (kind == before) kind = kind % 5 + 1; // jamais deux fois la même de suite
            S.surprise = kind;
            S.surpriseDay = day;
            S.surpriseStep = 0;
            S.surprisePos = kind == Merchant ? LifeManager.StoryPlaza + new Vector2(4.5f, -1f)
                : kind == Trickster ? LifeManager.StoryPlaza + new Vector2(-4f, -3f) : VillageLife.RandomPlace().pos;
        }

        void Update()
        {
            if (!P.Started || P.Player == null || Network.NetSession.IsClientOnly) return;
            if (!Running)
            {
                if (root == null) return;
                // La journée est finie : chacun rentre chez soi
                if (P.Outside && S.surprise == Child) P.Toast("L'enfant perdu a été retrouvé par ses parents. Ouf !", 4f);
                else if (P.Outside && S.surprise == Merchant) P.Toast("Le marchand de passage reprend la route.", 3f);
                S.surprise = 0;
                Clear();
                return;
            }
            if (!P.Outside || VillageGame.UIBlocking) { if (motor != null) motor.SetMoveInput(Vector2.zero); return; }
            if (root == null) Spawn();
            if (root == null) return;
            if (!announced)
            {
                announced = true;
                AudioManager.Play(Sfx.Spirit);
                P.Say("Une surprise au village !", Text + "\n(L'endroit est marqué sur ta carte.)", 8f);
            }

            Vector2 me = root.transform.position, player = P.Player.transform.position;
            switch (S.surprise)
            {
                case Dig:
                    if (Time.time < nextSparkle) return;
                    nextSparkle = Time.time + 1.1f;
                    Sparkles.Burst(me + new Vector2(0f, 0.3f), new[] { new Color(1f, 0.85f, 0.35f), Color.white }, 4, 1.4f, 0.8f, -1f, 0.09f);
                    break;
                case Child: Follow(me, player); break;
                case Trickster: Flee(me, player); break;
            }
        }

        // ------------------------------------------------------------------ Les apparitions

        /// <summary>Un endroit libre, le plus près possible de ce point.</summary>
        public static Vector2 FreeSpot(Vector2 around, float room, float min = 0f)
        {
            for (int i = 0; i < 80; i++)
            {
                Vector2 p = around + Random.insideUnitCircle.normalized * (min + i * 0.1f);
                if (!P.Game.InsideMap(p, 2f)) continue;
                if (BuildMode.Instance != null && BuildMode.Instance.At(VillageGame.Cell(p)) != null) continue;
                if (Physics2D.OverlapCircle(p + new Vector2(0f, room * 0.5f), room) == null) return p;
            }
            return around;
        }

        void Spawn()
        {
            int kind = S.surprise;
            Vector2 at = FreeSpot(S.surprisePos, kind == Merchant ? 1.5f : 0.6f);
            S.surprisePos = at;
            switch (kind)
            {
                case Merchant:
                    root = P.Game.CreateSprite("Marchand de passage", NightArt.Cart(), at, transform).gameObject;
                    P.Solid(root, 2.6f, 0.7f);
                    P.Prop(root, p => "Parler au marchand de passage", p => { OpenShop(); return true; }, 1.5f);
                    var sheet = Person("Hunter", "Master", "OldMan");
                    if (sheet != null) P.Game.CreateSprite("Marchand", sheet, at + new Vector2(1.9f, -0.1f), root.transform);
                    break;
                case Dig:
                    root = P.Game.CreateSprite("Terre qui brille", PlusArt.Dirt(), at, transform, -20).gameObject;
                    P.Prop(root, p => $"Creuser ({S.surpriseStep}/3)", p => { DigHere(); return true; }, 0.7f);
                    break;
                case Rabbit:
                    body = P.Game.CreateSprite("Lapin de lune", NightArt.Rabbit(false), at, transform);
                    body.transform.localScale = Vector3.one * 0.8f;
                    root = body.gameObject;
                    P.Prop(root, p => S.surpriseStep > 0 ? "Caresser le lapin de lune" : "Soigner le lapin de lune", p => { Heal(p); return true; }, 0.9f);
                    break;
                case Child:
                    Walker("Enfant perdu", at, 4.4f);
                    root.transform.localScale = Vector3.one * 0.72f;
                    var visual = root.AddComponent<CharacterVisual>();
                    visual.target = body;
                    visual.motor = motor;
                    var look = CharacterArt.Presets[LifeManager.Day % CharacterArt.Presets.Length].look;
                    look.name = "Enfant";
                    int boy = PackArt.VillagerIndexOf(LifeManager.Day % 2 == 0 ? "Boy" : "Princess");
                    if (boy >= 0) look.style = CharacterAppearance.StyleVillagerBase + boy;
                    visual.Apply(look);
                    P.Prop(root, p => following ? "Rassurer l'enfant" : "Aider l'enfant perdu", p => { Comfort(); return true; }, 0.8f);
                    break;
                default:
                    Walker("Tanuki farceur", at, 4.3f);
                    body.sprite = NightArt.Tanuki(0);
                    body.transform.localScale = Vector3.one * 0.8f;
                    P.Prop(root, p => "Attraper le tanuki !", p => { Catch(); return true; }, 0.9f);
                    break;
            }
        }

        static Sprite Person(params string[] names)
        {
            if (!PackArt.Has) return null;
            foreach (var n in names)
            {
                int i = PackArt.VillagerIndexOf(n);
                var sheet = i >= 0 ? PackArt.Instance.CharacterSheet(PackArt.VillagerTexture(i)) : null;
                if (sheet != null && sheet.Length > 0) return sheet[0];
            }
            return null;
        }

        void Walker(string name, Vector2 at, float speed)
        {
            root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = at;
            body = P.Game.CreateSprite("Corps", null, at, root.transform);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            motor = root.AddComponent<PlayerMotor>();
            motor.moveSpeed = speed;
            // Il ne bloque pas le joueur
            foreach (var c in P.Player.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, c);
        }

        void Jump(Vector2 to)
        {
            root.transform.position = to;
            var rb = root.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = to; rb.linearVelocity = Vector2.zero; }
        }

        static void Finish(string title, string text, int coins, int friendship)
        {
            S.surprise = 0;
            if (coins > 0) P.Inv.AddCoins(coins);
            Skills.AddXp(12);
            if (friendship > 0) VillageManager.Instance?.BefriendAll(friendship);
            AudioManager.Play(Sfx.Coin);
            P.Say(title, text, 7f);
        }

        // ------------------------------------------------------------------ 1. Le marchand de passage

        static readonly (ItemId item, int n, int price)[] Stock =
        {
            (ItemId.GraineLune, 5, 30), (ItemId.OfudaFeu, 3, 35), (ItemId.FeuArtifice, 3, 25), (ItemId.Lingot, 1, 40), (ItemId.Cristal, 1, 70), (ItemId.Planche, 6, 30),
        };

        static void OpenShop()
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i;
                var (item, n, price) = Stock[(LifeManager.Day + i) % Stock.Length]; // l'étalage change à chaque visite
                entries.Add(Offer(bit, $"{n} {ItemDatabase.Name(item)}", price, () => P.Give(item, n)));
                entries[i].icon = ItemDatabase.Icon(item);
            }
            entries.Add(Offer(1 << 4, "Le paquet mystère (« Sans regarder, hein ! »)", 45, Mystery));
            ShopUI.Instance?.Open("Le marchand de passage", entries);
        }

        static ShopUI.Entry Offer(int bit, string name, int price, System.Action give) => new ShopUI.Entry
        {
            label = () => (S.surpriseStep & bit) != 0 ? $"✔ {name} : vendu !" : $"{name} : {price} pièces  (tu as {P.Inv.Coins} pièces)",
            onClick = () =>
            {
                if ((S.surpriseStep & bit) != 0) return;
                if (!P.Inv.SpendCoins(price)) { P.Toast("« Pas de pièces, pas de merveilles ! »"); return; }
                S.surpriseStep |= bit;
                AudioManager.Play(Sfx.Coin);
                give();
            },
        };

        static void Mystery()
        {
            var (item, n) = new[] { (ItemId.Cristal, 2), (ItemId.Koi, 1), (ItemId.AmeYokai, 5), (ItemId.Lingot, 2), (ItemId.Radis, 9) }[Random.Range(0, 5)];
            P.Give(item, n);
            P.Toast($"Dans le paquet : {n} {ItemDatabase.Name(item)} !", 4f);
        }

        // ------------------------------------------------------------------ 2. L'enfant perdu

        void Comfort()
        {
            AudioManager.Play(Sfx.Pickup);
            if (following) { P.Say("L'enfant", "« On est bientôt arrivés ? Je reconnais cet arbre ! … Ou peut-être pas. »", 4f); return; }
            following = true;
            P.Say("L'enfant", "« Je suivais un papillon, et puis… et puis je ne savais plus où j'étais. Tu me ramènes sur la place ? »", 6f);
        }

        void Follow(Vector2 me, Vector2 player)
        {
            if (!following) { motor.SetMoveInput(Vector2.zero); return; }
            if (Vector2.Distance(me, LifeManager.StoryPlaza) < 4f)
            {
                Sparkles.Burst(me + new Vector2(0f, 0.8f), Sparkles.Party, 26, 5f, 1f, 5f);
                Finish("Retrouvé !", "« Maman ! Papa ! J'ai vécu une aventure ! » Toute la place t'applaudit. (+40 pièces, amitié avec tout le village)", 40, 4);
                Clear();
                return;
            }
            Vector2 d = player - me;
            if (d.magnitude > 9f) Jump(player + new Vector2(-0.6f, -0.2f)); // coincé derrière un arbre : il te rejoint
            motor.SetMoveInput(d.magnitude > 1.3f ? d.normalized : Vector2.zero);
        }

        // ------------------------------------------------------------------ 3. Le trésor enterré

        void DigHere()
        {
            P.Player.GetComponent<CharacterVisual>()?.PlayAttack(0.2f);
            AudioManager.Play(Sfx.Stone);
            Vector2 at = root.transform.position;
            Sparkles.Burst(at + new Vector2(0f, 0.2f), Sparkles.Dust, 12, 3.5f, 0.5f, 8f);
            if (++S.surpriseStep < 3) return;
            Sparkles.Burst(at + new Vector2(0f, 0.4f), Sparkles.Party, 34, 6f, 1.1f, 5f);
            var (item, n, text) = new[]
            {
                (ItemId.Cristal, 2, "Un vieux coffre, et deux cristaux d'esprit encore tièdes"), (ItemId.Lingot, 3, "Une caisse de forgeron, oubliée depuis la tempête"),
                (ItemId.GraineLune, 6, "Un bocal de graines, gardé par quelqu'un qui aimait la lune"), (ItemId.AmeYokai, 4, "Une boîte scellée. Dedans, de petites lueurs endormies"),
            }[Random.Range(0, 4)];
            P.Give(item, n);
            Finish("Un trésor !", $"{text}. (+{n} {ItemDatabase.Name(item)}, +30 pièces)", 30, 0);
            Clear();
        }

        // ------------------------------------------------------------------ 4. Le lapin de lune

        void Heal(PlayerInteractor p)
        {
            Vector2 at = (Vector2)root.transform.position + new Vector2(0f, 0.7f);
            if (S.surpriseStep > 0)
            {
                AudioManager.Play(Sfx.Pickup);
                Sparkles.Burst(at, new[] { new Color(1f, 0.6f, 0.75f), Color.white }, 6, 1.5f, 0.8f, -1.5f);
                return;
            }
            foreach (var food in new[] { ItemId.Radis, ItemId.Soupe, ItemId.FleurDeLune })
            {
                if (!p.Inventory.Remove(food, 1)) continue;
                S.surpriseStep = 1;
                S.rabbitDay = LifeManager.Day;
                body.sprite = NightArt.Rabbit(true);
                if (body.GetComponent<Hop>() == null) body.gameObject.AddComponent<Hop>();
                AudioManager.Play(Sfx.Spirit);
                Sparkles.Burst(at, new[] { new Color(1f, 0.9f, 0.5f), new Color(0.8f, 0.75f, 1f), Color.white }, 24, 4f, 1f, -1f);
                Skills.AddXp(12);
                P.Say("Le lapin de lune", $"Il grignote ton cadeau (1 {ItemDatabase.Name(food)}), remue une oreille, puis l'autre… Il va mieux ! On dit que les lapins de lune n'oublient jamais.", 7f);
                return;
            }
            P.Say("Le lapin de lune", "Il tremble, une patte bandée avec une feuille. Il lui faudrait un radis, une soupe ou une fleur de lune.", 5f);
        }

        // ------------------------------------------------------------------ 5. Le tanuki farceur

        void Flee(Vector2 me, Vector2 player)
        {
            Vector2 d = me - player;
            Vector2 move = Vector2.zero;
            if (Time.time < calmUntil) { } // il reprend son souffle : c'est le moment !
            else if (d.magnitude < 3.6f)
            {
                // Il fuit en zigzag, et s'essouffle de temps en temps
                Vector2 side = new Vector2(-d.y, d.x).normalized * Mathf.Sin(Time.time * 2.2f);
                move = (d.normalized + side * 0.7f).normalized;
                Vector2 home = LifeManager.StoryPlaza - me;
                if (home.magnitude > 13f) move = (move + home.normalized * 1.5f).normalized; // il ne quitte pas le village
                if (Mathf.Repeat(Time.time, 4.5f) < Time.deltaTime * 1.5f) calmUntil = Time.time + 1.4f;
            }
            motor.SetMoveInput(move);
            bool run = move.sqrMagnitude > 0.01f;
            body.sprite = NightArt.Tanuki(run ? Mathf.FloorToInt(Time.time * 9f) & 1 : 0);
            if (Mathf.Abs(motor.Facing.x) > 0.1f) body.flipX = motor.Facing.x > 0f; // l'image regarde vers la gauche
        }

        void Catch()
        {
            Vector2 at = (Vector2)root.transform.position + new Vector2(0f, 0.6f);
            AudioManager.Play(Sfx.Coin);
            Sparkles.Burst(at, new[] { new Color(0.42f, 0.75f, 0.3f), new Color(0.9f, 0.9f, 0.9f), Color.white }, 20, 4.5f, 0.7f, -1f);
            if (++S.surpriseStep >= 3)
            {
                Finish("Attrapé !", "« D'accord, d'accord, tu gagnes ! Tiens, tout est là. … C'était drôle, non ? » Le tanuki rend les pièces, te salue et disparaît dans un nuage de feuilles. (+50 pièces, amitié avec tout le village)", 50, 3);
                Clear();
                return;
            }
            P.Toast(S.surpriseStep == 1 ? "« Hi hi ! Ce n'était qu'une feuille ! » Pouf ! (1/3)" : "« Encore raté ! Enfin… presque ! » (2/3)", 3f);
            Jump(FreeSpot(at, 0.5f, 5f));
            calmUntil = 0f;
        }
    }
}