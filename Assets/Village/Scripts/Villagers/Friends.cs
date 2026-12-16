using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Life;
using Village.Player;
using Village.Plus;
using Village.UI;
using Random = UnityEngine.Random;

namespace Village.Villagers
{
    /// <summary>Ce que la sauvegarde retient de Hayate et de Sora.</summary>
    [Serializable]
    public class FriendSave
    {
        public bool met;
        public int points, talkDay, giftDay, helpDay, step, best; // best = record de la course, en secondes
    }

    /// <summary>
    /// Deux personnages originaux, installés près de la place :
    /// - Hayate, messager du vent : il propose une course contre la montre. Présent de 6 h 30 à 20 h.
    /// - Sora, qui observe les étoiles : elle lit ton étoile une fois par jour. Présente de midi à minuit.
    /// Chacun a son histoire en trois étapes, et une récompense qui reste pour toujours.
    /// </summary>
    public class Friends : MonoBehaviour
    {
        public static readonly string[] Names = { "Hayate", "Sora" };
        static readonly Color[] Tints = { new Color(0.45f, 0.9f, 0.82f), new Color(0.8f, 0.7f, 1f) };
        static Friends instance;

        static PlusState S => P.S;
        public static FriendSave Save(int i) => S.friends[i];
        public static int Hearts(int i) => Mathf.Clamp(Save(i).points / 10, 0, 10);
        public static Color Tint(int i) => Tints[i];
        /// <summary>Son portrait, pour le journal et la carte.</summary>
        public static Sprite Portrait(int i)
        {
            var sheet = PackArt.Has ? PackArt.Instance.CharacterSheet(FriendArt.Sheet(i)) : null;
            return sheet != null && sheet.Length > 0 ? sheet[0] : null;
        }
        /// <summary>Où il est en ce moment (null = pas au village).</summary>
        public static Vector2? Position(int i) => instance != null && instance.npc[i] != null && instance.npc[i].Awake_ ? (Vector2?)instance.npc[i].transform.position : null;

        // Récompenses de leurs histoires, lues par Skills
        public static bool WindLesson => S.friends != null && S.friends.Length > 0 && S.friends[0].step >= 3;
        public static bool StarBlessing => S.friends != null && S.friends.Length > 1 && S.friends[1].step >= 3;

        class Step
        {
            public string ask, done, short_;
            public Cost[] cost;
            public bool race;
        }

        static readonly Step[][] Story =
        {
            new[]
            {
                new Step { short_ = "Réparer le grand cerf-volant de Hayate", cost = new[] { new Cost(ItemId.Papier, 4), new Cost(ItemId.Planche, 2) },
                    ask = "« Je portais le courrier des villages de la côte, accroché à mon cerf-volant. La tempête l'a déchiré. Avec un peu de papier et deux planches, il revolerait ! »",
                    done = "« Regarde-le claquer au vent ! Il n'attendait que ça. … Moi aussi, en fait. »" },
                new Step { short_ = "Finir la course du vent de Hayate", race = true,
                    ask = "« Un messager doit savoir courir. Montre-moi ! Finis ma course du vent, et je te raconterai la suite. »",
                    done = "« Pas mal du tout ! Ma première patronne disait : le vent ne va pas vite, il ne s'arrête pas, c'est tout. »" },
                new Step { short_ = "Forger l'ancre du cerf-volant de Hayate", cost = new[] { new Cost(ItemId.Lingot, 2), new Cost(ItemId.AmeYokai, 3) },
                    ask = "« Je pourrais repartir, maintenant. Mais je crois que je préfère rester. Il me faut une ancre, une vraie, pour le cerf-volant… et un peu pour moi. »",
                    done = "« Voilà. Je pose mon sac ici. Et pour toi, ma meilleure leçon : regarde devant, jamais tes pieds. » (Tu cours 5 % plus vite, pour toujours !)" },
            },
            new[]
            {
                new Step { short_ = "Consolider la longue-vue de Sora", cost = new[] { new Cost(ItemId.Planche, 3), new Cost(ItemId.Lingot, 1) },
                    ask = "« Je viens de très loin : là-bas, le ciel n'a pas les mêmes étoiles. Je dessine celles d'ici. Mais ma longue-vue tremble… Il lui faudrait un pied solide. »",
                    done = "« Elle ne tremble plus ! Oh. Il y a une étoile, là, juste au-dessus de ta maison. Je ne l'avais jamais vue. »" },
                new Step { short_ = "Trouver une lentille pour Sora", cost = new[] { new Cost(ItemId.Cristal, 2) },
                    ask = "« J'aimerais voir encore plus loin. Le cristal d'esprit laisse passer la lumière sans l'abîmer. Deux suffiraient pour une lentille. »",
                    done = "« Je la vois. Mon étoile. Celle de chez moi. Elle est toute petite, ici… mais elle est là. Merci. »" },
                new Step { short_ = "Offrir des fleurs de lune à Sora", cost = new[] { new Cost(ItemId.FleurDeLune, 3) },
                    ask = "« Chez moi, quand on choisit une nouvelle maison, on plante trois fleurs de lune. Je voudrais choisir celle-ci. »",
                    done = "« Voilà, c'est fait : ton ciel est aussi le mien. J'ai donné ton nom à l'étoile au-dessus de ta maison. Elle veillera sur toi. » (+1 cœur, pour toujours !)" },
            },
        };

        /// <summary>L'étape en cours, pour le journal (null = pas encore rencontré, ou histoire finie).</summary>
        public static string Task(int i) => Save(i).met && Save(i).step < 3 ? Story[i][Save(i).step].short_ + (Story[i][Save(i).step].cost != null ? " : " + Village.Story.StoryWorld.CostText(Story[i][Save(i).step].cost) : "") : null;

        // ------------------------------------------------------------------ Leur vie

        readonly FriendNpc[] npc = new FriendNpc[2];

        void Awake() => instance = this;

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.StopRace(null);
            for (int i = 0; i < 2; i++) { if (instance.npc[i] != null) Destroy(instance.npc[i].gameObject); instance.npc[i] = null; }
        }

        void Update()
        {
            if (!P.Started || P.Player == null || Network.NetSession.IsClientOnly || !Village.Story.StoryManager.State.introDone) return;
            for (int i = 0; i < 2; i++)
                if (npc[i] == null && LifeManager.Day >= (i == 0 ? 2 : 3) && PackArt.Has) npc[i] = FriendNpc.Create(i, LifeManager.StoryPlaza + (i == 0 ? new Vector2(7.5f, 3f) : new Vector2(-8.5f, -2f)), transform);
            TickRace();
        }

        // ------------------------------------------------------------------ Parler

        public static void AddFriendship(int i, int points)
        {
            int before = Hearts(i);
            Save(i).points = Mathf.Min(100, Save(i).points + points);
            if (Hearts(i) <= before) return;
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"{Names[i]} : {Hearts(i)} cœur(s) d'amitié !", 3f);
        }

        static readonly string[][] Lines =
        {
            new[]
            {
                "« Le vent vient de la mer, aujourd'hui. Ça sent le sel et les bonnes nouvelles ! »", "« Un jour, j'ai livré une lettre en volant au-dessus d'un orage. La lettre était sèche. Pas moi. »",
                "« Ces lunettes ? Contre le vent. Et pour avoir l'air mystérieux. Ça marche ? »", "« J'ai compté : du puits à la montagne, 212 pas. 180 si on court en riant. »",
                "« Les gens pensent que je suis pressé. Non ! J'aime juste arriver. »", "« Ton renard a essayé d'attraper mon cerf-volant. Il a presque réussi. Respect. »",
            },
            new[]
            {
                "« Cette constellation-là n'a pas de nom. Je l'appelle la Théière. Regarde, le bec est là. »", "« Les étoiles ne disent pas l'avenir. Elles disent : tu n'es pas tout seul à regarder. »",
                "« Le jour, je dors un peu. Le ciel est trop bavard avec tout ce bleu. »", "« Mon chapeau est grand pour que la lumière des lanternes ne me gêne pas. Et aussi parce que je l'adore. »",
                "« Dans mon pays, on compte les années en éclipses. J'ai donc environ… trois ans. »", "« Les créatures de la nuit ne sont pas méchantes. Elles sont perdues. Comme des comètes. »",
            },
        };

        static (ItemId best, ItemId good) Taste(int i) => i == 0 ? (ItemId.Onigiri, ItemId.Papier) : (ItemId.FleurDeLune, ItemId.Cristal);

        public static void Open(int i)
        {
            var s = Save(i);
            var inv = P.Inv;
            if (!s.met)
            {
                s.met = true;
                P.Say(Names[i], i == 0 ? "« Hé, salut ! Moi c'est Hayate, messager du vent. Je me suis posé ici à cause de la tempête. Joli village ! Tu cours vite, toi ? »"
                    : "« Oh, bonsoir. Je suis Sora. Je viens d'un pays si lointain que personne ici n'en connaît le nom. Tu veux que je lise ton étoile ? »", 7f);
                AddFriendship(i, 5);
                return;
            }
            var entries = new List<ShopUI.Entry>
            {
                new ShopUI.Entry { label = () => s.talkDay == LifeManager.Day ? "Discuter (vous avez déjà parlé aujourd'hui)" : "Discuter", onClick = () => Talk(i) },
                new ShopUI.Entry
                {
                    label = () => inv.SelectedItem == ItemId.None ? "Offrir un cadeau (prends un objet en main)" : s.giftDay == LifeManager.Day ? "Offrir un cadeau (déjà fait aujourd'hui)" : $"Offrir : {ItemDatabase.Name(inv.SelectedItem)}",
                    onClick = () => Gift(i),
                },
            };
            if (i == 0) entries.Add(new ShopUI.Entry { label = () => "La course du vent" + (s.best > 0 ? $" (ton record : {s.best} s)" : "") + (s.helpDay == LifeManager.Day ? " : pour le plaisir" : " : des pièces à gagner !"), onClick = () => instance.StartRace() });
            else entries.Add(new ShopUI.Entry { label = () => s.helpDay == LifeManager.Day ? "Lire mon étoile (demain, elle aura changé)" : "Lire mon étoile", onClick = ReadStar });
            if (s.step < 3) entries.Add(new ShopUI.Entry { label = () => Story[i][s.step].cost != null ? Task(i) : "Son histoire…  (!)", onClick = () => Tell(i) });
            ShopUI.Instance?.Open($"{Names[i]}, {(i == 0 ? "messager du vent" : "lectrice d'étoiles")} — amitié {Hearts(i)}/10", entries);
        }

        static void Talk(int i)
        {
            ShopUI.Instance?.Close();
            P.Say(Names[i], Lines[i][Random.Range(0, Lines[i].Length)], 6f);
            if (Save(i).talkDay == LifeManager.Day) return;
            Save(i).talkDay = LifeManager.Day;
            AddFriendship(i, 3);
        }

        static void Gift(int i)
        {
            var item = P.Inv.SelectedItem;
            if (item == ItemId.None) { P.Toast("Prends d'abord un objet en main (touches 1 à 0)."); return; }
            if (Weapons.IsTool(item)) { P.Toast("Garde tes outils et tes armes !"); return; }
            if (Save(i).giftDay == LifeManager.Day) { P.Toast($"{Names[i]} a déjà reçu un cadeau aujourd'hui."); return; }
            ShopUI.Instance?.Close();
            P.Inv.RemoveFromSelected(1);
            Save(i).giftDay = LifeManager.Day;
            var (best, good) = Taste(i);
            AudioManager.Play(Sfx.Pickup);
            P.Say(Names[i], item == best ? (i == 0 ? "« Un onigiri ! Le repas parfait : ça se mange en courant ! »" : "« Une fleur de lune… Elle brille comme chez moi. Je vais la garder dans mon carnet. »")
                : item == good ? "« Oh, tu t'en es souvenu ! Merci, ça me touche. »" : "« C'est gentil, merci ! »", 5f);
            AddFriendship(i, (item == best ? 12 : item == good ? 8 : 4) * Birthdays.GiftFactor(Names[i]));
        }

        static void Tell(int i)
        {
            var s = Save(i);
            var step = Story[i][s.step];
            var entries = new List<ShopUI.Entry>();
            if (step.race)
            {
                if (s.best > 0) { Finish(i, step); return; }
                ShopUI.Instance?.Close();
                P.Say(Names[i], step.ask, 7f);
                return;
            }
            if (!P.Inv.Pay(step.cost))
            {
                ShopUI.Instance?.Close();
                P.Say(Names[i], $"{step.ask}\nIl te faut : {Village.Story.StoryWorld.CostText(step.cost)}.", 9f);
                return;
            }
            Finish(i, step);
        }

        static void Finish(int i, Step step)
        {
            ShopUI.Instance?.Close();
            Save(i).step++;
            Skills.AddXp(20);
            P.Inv.AddCoins(40);
            AudioManager.Play(Sfx.Spirit);
            var at = Position(i);
            if (at.HasValue) Sparkles.Burst(at.Value + new Vector2(0f, 1f), new[] { Tints[i], Color.white }, 30, 5f, 1.1f, 2f);
            Spirits.KitsuPowers.Apply(); // vitesse et cœurs, si l'histoire est finie
            P.Say(Names[i], step.done + "\n(+40 pièces)", 9f);
            AddFriendship(i, 12);
        }

        // ------------------------------------------------------------------ Sora : lire son étoile

        static void ReadStar()
        {
            var s = Save(1);
            ShopUI.Instance?.Close();
            if (s.helpDay == LifeManager.Day) { P.Say("Sora", "« Laisse-lui le temps de tourner. Reviens demain. »", 4f); return; }
            s.helpDay = LifeManager.Day;
            AddFriendship(1, 2);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1.4f), new[] { new Color(1f, 0.92f, 0.55f), Color.white, Tints[1] }, 24, 3f, 1.2f, -1f);
            string text;
            switch (Random.Range(0, 5))
            {
                case 0: Skills.AddXp(15); text = "Elle monte ! Tu apprends vite, en ce moment. (+15 d'expérience)"; break;
                case 1: P.Give(ItemId.GraineLune, 3); text = "Elle est toute ronde. C'est le moment de semer. (+3 graines de fleur de lune)"; break;
                case 2: P.Player.GetComponent<Combat.PlayerHealth>()?.Heal(99); text = "Elle est douce et chaude. Respire… Voilà. (Tous tes cœurs reviennent)"; break;
                case 3: P.Inv.AddCoins(25); text = "Elle file vers l'ouest… et regarde, quelque chose brillait sous ton pied. (+25 pièces)"; break;
                default: P.Give(ItemId.AmeYokai, 2); text = "Elle clignote : deux petites âmes perdues te suivaient. Prends soin d'elles. (+2 âmes de yokai)"; break;
            }
            for (int i = 0; i < SwordChests.Total; i++)
                if (!SwordChests.Opened(i)) { text += $"\nEt sous elle, je vois une épée. Elle est gardée par {SwordChests.Place(i)}."; break; }
            P.Say("Sora", $"« {text} »", 9f);
        }

        // ------------------------------------------------------------------ Hayate : la course du vent

        const int Flags = 6;
        const float RaceTime = 45f;
        readonly List<Vector2> course = new List<Vector2>();
        SpriteRenderer flag, arrow;
        int nextFlag;
        float raceStart;
        public static bool Racing => instance != null && instance.course.Count > 0;

        void StartRace()
        {
            ShopUI.Instance?.Close();
            StopRace(null);
            Vector2 c = LifeManager.StoryPlaza;
            float turn = Random.value * 360f;
            for (int i = 0; i < Flags; i++)
            {
                // Les fanions tournent autour de la place, tantôt près, tantôt loin
                Vector2 dir = Quaternion.Euler(0f, 0f, turn + i * 360f / Flags * (i % 2 == 0 ? 1f : 1.2f)) * Vector2.right;
                course.Add(Surprises.FreeSpot(c + dir * (i % 2 == 0 ? 7f : 12f), 0.6f));
            }
            flag = P.Game.CreateSprite("Fanion", FriendArt.Flag(), course[0], transform);
            arrow = P.Game.CreateSprite("Vers le fanion", PlusArt.Arrow(), P.Player.transform.position, transform, 455, lit: false);
            nextFlag = 0;
            raceStart = Time.time;
            AudioManager.Play(Sfx.Drum);
            P.Say("Hayate", $"« Touche les {Flags} fanions en moins de {RaceTime:0} secondes ! Suis la flèche. Partez ! »", 4f);
        }

        void TickRace()
        {
            if (course.Count == 0) return;
            if (!P.Outside) { StopRace("La course s'arrête : tu es sorti du parcours."); return; }
            if (VillageGame.UIBlocking) { raceStart += Time.deltaTime; return; } // une fenêtre ouverte ne compte pas
            float t = Time.time - raceStart;
            if (t > RaceTime) { StopRace(null); P.Say("Hayate", "« Le vent a gagné, cette fois ! Reviens quand tu veux. » (Esquive avec Maj pour aller plus vite.)", 5f); return; }
            Vector2 me = P.Player.transform.position, to = course[nextFlag] - me;
            flag.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 8f));
            arrow.transform.position = me + new Vector2(0f, 0.5f) + to.normalized * 1.5f;
            arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            if (to.magnitude > 1.1f) return;

            Sparkles.Burst(course[nextFlag] + new Vector2(0f, 0.8f), Sparkles.Party, 16, 4.5f, 0.8f, 4f);
            AudioManager.Play(Sfx.Coin);
            if (++nextFlag < course.Count)
            {
                flag.transform.position = course[nextFlag];
                P.Toast($"Fanion {nextFlag}/{Flags} : encore {Mathf.CeilToInt(RaceTime - t)} secondes !", 1.6f);
                return;
            }
            StopRace(null);
            var s = Save(0);
            int secs = Mathf.Max(1, Mathf.CeilToInt(t));
            bool record = s.best == 0 || secs < s.best;
            if (record) s.best = secs;
            bool first = s.helpDay != LifeManager.Day;
            s.helpDay = LifeManager.Day;
            int coins = first ? 20 + Mathf.Max(0, Mathf.RoundToInt(RaceTime - t)) : 0;
            if (coins > 0) { P.Inv.AddCoins(coins); Skills.AddXp(8); AddFriendship(0, 4); }
            P.Say("Hayate", $"« {secs} secondes ! {(record ? "C'est ton record ! " : "")}Le vent t'a presque pris pour l'un des siens ! »" + (coins > 0 ? $" (+{coins} pièces)" : ""), 6f);
        }

        void StopRace(string why)
        {
            course.Clear();
            if (flag != null) Destroy(flag.gameObject);
            if (arrow != null) Destroy(arrow.gameObject);
            flag = arrow = null;
            if (why != null) P.Toast(why, 3f);
        }
    }

    /// <summary>Hayate ou Sora, au village : se promène près de son coin, et répond quand on lui parle.</summary>
    public class FriendNpc : MonoBehaviour, IInteractable
    {
        int who;
        Vector2 home, target;
        PlayerMotor motor;
        SpriteRenderer body, spot, mark;
        Collider2D col;
        CharacterVisual visual;
        float timer;
        bool walking;
        public bool Awake_ { get; private set; } = true;

        public static FriendNpc Create(int who, Vector2 around, Transform parent)
        {
            Vector2 home = Surprises.FreeSpot(around, 1.1f);
            var go = new GameObject(Friends.Names[who]);
            go.transform.SetParent(parent, false);
            go.transform.position = home;
            var body = P.Game.CreateSprite("Corps", null, home, go.transform);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = 3f;
            var c = go.AddComponent<CapsuleCollider2D>();
            c.direction = CapsuleDirection2D.Horizontal;
            c.size = new Vector2(0.6f, 0.3f);
            c.offset = new Vector2(0f, 0.15f);
            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = who == 0 ? 3.6f : 2.2f;
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = body;
            visual.motor = motor;
            visual.ApplySheet(FriendArt.Sheet(who));
            foreach (var pc in P.Player.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(c, pc); // ne bloque pas le passage

            var n = go.AddComponent<FriendNpc>();
            n.who = who;
            n.home = home;
            n.motor = motor;
            n.body = body;
            n.col = c;
            n.visual = visual;
            n.mark = P.Game.CreateSprite("Alerte", Combat.CombatFx.Mark(), home + new Vector2(0f, 1.35f), go.transform, 455, lit: false);
            n.mark.enabled = false;
            // Le cerf-volant ou la longue-vue, juste à côté
            n.spot = P.Game.CreateSprite(who == 0 ? "Grand cerf-volant" : "Longue-vue", FriendArt.Spot(who), home + new Vector2(1.5f, 0.5f), parent);
            P.Solid(n.spot.gameObject, 0.8f, 0.35f);
            return n;
        }

        void OnDestroy() { if (spot != null) Destroy(spot.gameObject); }

        public string Hint(PlayerInteractor p) => Awake_ ? Friends.Save(who).met ? $"Parler à {Friends.Names[who]} (amitié {Friends.Hearts(who)}/10)" : "Faire connaissance" : null;
        public bool Interact(PlayerInteractor p)
        {
            if (!Awake_) return false;
            motor.SetMoveInput(Vector2.zero);
            walking = false;
            timer = 6f;
            Friends.Open(who);
            return true;
        }

        void Update()
        {
            float h = LifeManager.Hour;
            bool here = who == 0 ? h >= 6.5f && h < 20f : h >= 12f;
            if (here != Awake_)
            {
                // Arrive ou s'en va dans un petit nuage d'étincelles
                Awake_ = here;
                body.enabled = col.enabled = here;
                Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new[] { Friends.Tint(who), Color.white }, 12, 2.5f, 0.8f, -1f);
                if (here) transform.position = home;
                motor.SetMoveInput(Vector2.zero);
            }
            mark.enabled = here && !Friends.Save(who).met;
            if (mark.enabled) mark.transform.localPosition = new Vector3(0f, 1.35f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 4f)), 0f);
            if (!here) return;

            Vector2 pos = transform.position;
            timer -= Time.deltaTime;
            if (walking)
            {
                Vector2 d = target - pos;
                if (d.magnitude < 0.2f || timer <= 0f) { walking = false; timer = Random.Range(2f, who == 0 ? 4f : 8f); motor.SetMoveInput(Vector2.zero); }
                else motor.SetMoveInput(d.normalized * 0.6f);
                return;
            }
            motor.SetMoveInput(Vector2.zero);
            if (timer > 0f) return;
            target = home + Random.insideUnitCircle * (who == 0 ? 3.5f : 1.6f);
            walking = true;
            timer = 4f;
        }
    }
}
