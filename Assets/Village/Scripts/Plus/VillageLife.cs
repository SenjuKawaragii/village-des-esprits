using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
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
    // ====================================================================== Petites scènes

    /// <summary>
    /// Une petite scène : bandes noires, répliques qu'on fait défiler (Action, Espace, clic), et parfois un choix à la fin.
    /// </summary>
    public class SceneUI : MonoBehaviour
    {
        public struct Line { public string who, text; public Line(string who, string text) { this.who = who; this.text = text; } }

        static SceneUI instance;
        public static bool Playing => instance != null && instance.root.activeSelf;

        GameObject root;
        Text who, text, next;
        Image face, frame;
        readonly List<Button> choices = new List<Button>();
        bool clicked;
        int chosen;

        static SceneUI Get()
        {
            if (instance == null) instance = new GameObject("Scènes").AddComponent<SceneUI>();
            return instance;
        }

        void Awake()
        {
            var canvas = UIFactory.CreateCanvas("Scène", 55);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            var black = new Color(0.03f, 0.02f, 0.05f, 0.96f);
            var top = UIFactory.Panel(root.transform, "Bande du haut", black);
            top.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 120f));
            var bottom = UIFactory.Panel(root.transform, "Bande du bas", black);
            bottom.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 330f));
            // Toucher n'importe où fait avancer la scène
            var tap = UIFactory.MakeButton(root.transform, null, () => clicked = true, 20, "Suite");
            tap.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            tap.GetComponent<RectTransform>().Stretch();
            who = UIFactory.Label(root.transform, "", 36, TextAnchor.UpperLeft);
            who.color = UIFactory.AccentColor;
            who.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 305f), new Vector2(1400f, 50f));
            text = UIFactory.Label(root.transform, "", 32, TextAnchor.UpperLeft);
            text.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 248f), new Vector2(1400f, 140f));
            frame = UIFactory.Panel(root.transform, "Cadre", Color.white).Skin(UIArt.Slot(), Color.white);
            frame.raycastTarget = false;
            frame.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-830f, 96f), new Vector2(196f, 196f));
            face = UIFactory.Icon(frame.transform, "Portrait", null);
            face.rectTransform.Stretch(16f);
            next = UIFactory.Label(root.transform, "▶ continuer", 24, TextAnchor.LowerRight);
            next.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1400f, 40f));
            root.SetActive(false);
        }

        public static void Play(List<Line> lines, string[] options, Action<int> done)
        {
            var s = Get();
            if (Playing) return;
            s.StartCoroutine(s.Run(lines, options, done));
        }

        bool Pressed()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool p = clicked || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { VillageGame.ConsumeEscape(); p = true; }
            clicked = false;
            return p;
        }

        IEnumerator Run(List<Line> lines, string[] options, Action<int> done)
        {
            root.SetActive(true);
            HUD.Instance?.HideDialogue();
            VillageGame.SetBlocking(this, true);
            AudioManager.Play(Sfx.Spirit);
            clicked = false;
            yield return null;
            foreach (var l in lines)
            {
                who.text = l.who;
                var portrait = Realms.SideQuests.Face(l.who);
                frame.gameObject.SetActive(portrait != null);
                face.sprite = portrait;
                // Le texte s'écrit lettre par lettre ; un appui l'affiche en entier
                for (float t = 0f; t * 45f < l.text.Length; t += Time.unscaledDeltaTime)
                {
                    text.text = l.text.Substring(0, Mathf.Min(l.text.Length, Mathf.FloorToInt(t * 45f)));
                    yield return null;
                    if (Pressed()) break;
                }
                text.text = l.text;
                next.enabled = true;
                yield return null;
                while (!Pressed()) yield return null;
            }

            chosen = options == null ? 0 : -1;
            if (options != null)
            {
                next.enabled = false;
                for (int i = 0; i < options.Length; i++)
                {
                    int index = i;
                    var b = UIFactory.MakeButton(root.transform, options[i], () => chosen = index, 28);
                    b.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - (options.Length - 1) / 2f) * 690f, 24f), new Vector2(670f, 86f));
                    choices.Add(b);
                }
                if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(choices[0].gameObject);
                while (chosen < 0) yield return null;
                foreach (var b in choices) Destroy(b.gameObject);
                choices.Clear();
            }
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            done?.Invoke(chosen);
        }

        void OnDestroy() => VillageGame.SetBlocking(this, false);
    }

    // ====================================================================== Les événements du cœur

    /// <summary>Une scène à 3, 6 et 9 cœurs avec chaque villageois (et avec Rimuru).</summary>
    public static class HeartEvents
    {
        class Scene
        {
            public (bool me, string text)[] lines; // me = c'est le joueur qui parle
            public string a, b;                    // les deux réponses possibles
            public string afterA, afterB;
        }

        static Scene S(string a, string afterA, string b, string afterB, params (bool, string)[] lines) =>
            new Scene { a = a, afterA = afterA, b = b, afterB = afterB, lines = lines };

        static readonly int[] Steps = { 3, 6, 9 };

        static readonly Scene[][] ByJob =
        {
            new[] // La marchande
            {
                S("« Ton étal est le plus beau ! »", "« Oh, arrête, je vais rougir… Merci. »", "« Baisse tes prix ? »", "« Ha ! Toi, tu as le sens des affaires ! »",
                    (false, "« Je peux te confier un secret ? Avant, j'avais une grande boutique, en ville. »"), (false, "« Des lustres, des clients riches… et personne à qui parler. Ici, j'ai trois planches et un toit qui fuit. »"), (true, "« Et tu préfères… ? »"), (false, "« Les trois planches. Sans hésiter. »")),
                S("« Je t'aide à l'ouvrir. »", "« Alors c'est décidé. On sera associés ! »", "« Garde l'argent pour toi. »", "« Tu es trop gentil avec moi… »",
                    (false, "« J'ai économisé tout l'hiver. Regarde : assez pour un vrai comptoir ! »"), (false, "« Mais j'ai peur. Et si tout s'écroulait encore, comme pendant la tempête ? »"), (true, "« On a déjà tout reconstruit une fois. »"), (false, "« … C'est vrai. On est doués pour ça. »")),
                S("« Tu fais partie de ma famille. »", "« Et toi de la mienne. Pour toujours. »", "« Merci pour tout. »", "« Non : merci à toi. »",
                    (false, "« Une lettre est arrivée de la ville. On me rend ma boutique. »"), (true, "« Tu vas… partir ? »"), (false, "« J'ai répondu ce matin. J'ai écrit un seul mot : non. »"), (false, "« Ma place est ici, à côté de gens qui connaissent mon prénom. »")),
            },
            new[] // Le jardinier
            {
                S("« Apprends-moi à les écouter. »", "« Ferme les yeux, pose la main sur la terre… Voilà. »", "« Les plantes ne parlent pas. »", "« Pas fort, non. Il faut tendre l'oreille. »",
                    (false, "« Chut ! Tu les entends ? »"), (true, "« Entendre quoi ? »"), (false, "« Les radis. Ils poussent plus vite quand on leur raconte sa journée. »")),
                S("« Plantons-la ensemble. »", "« Elle sera la première d'un grand champ. »", "« Tu devrais la garder. »", "« Une graine qu'on garde ne fleurit jamais. »",
                    (false, "« C'est la dernière graine du jardin de ma grand-mère. »"), (false, "« Je la garde depuis des années. J'ai toujours eu peur de la rater. »"), (true, "« Et aujourd'hui ? »"), (false, "« Aujourd'hui, la terre d'ici me donne confiance. »")),
                S("« Elle est magnifique. »", "« Elle porte ton nom, maintenant. »", "« Ta grand-mère serait fière. »", "« … Oui. Je crois que oui. »",
                    (false, "« Viens vite voir ! Elle a fleuri cette nuit ! »"), (false, "« Une fleur que plus personne n'avait vue depuis la tempête. »"), (true, "« Tu as réussi. »"), (false, "« On a réussi. »")),
            },
            new[] // Le bûcheron
            {
                S("« Tu as le cœur tendre. »", "« Ne le répète pas. J'ai une réputation. »", "« C'est juste un arbre. »", "« Un arbre, c'est cent ans de patience. »",
                    (false, "« Tu vois ce cerisier, là-bas ? Je ne le couperai jamais. »"), (true, "« Pourquoi celui-là ? »"), (false, "« Un oiseau y fait son nid chaque printemps. Il serait bien embêté. »")),
                S("« Montre-moi ! »", "« Doucement… Le bois te dit où tailler. »", "« Je préfère te regarder faire. »", "« Alors assieds-toi. Ça va prendre un moment. »",
                    (false, "« La nuit, quand je ne dors pas, je sculpte. »"), (false, "« Regarde : tout le village en petit. Ici la place, ici ta maison. »"), (true, "« Et ce personnage, au milieu ? »"), (false, "« C'est toi. Évidemment. »")),
                S("« Je le garderai toujours. »", "« Il est en cœur de chêne. Il tiendra cent ans. »", "« On le met sur la place ? »", "« Bonne idée. Que tout le monde le voie. »",
                    (false, "« Je ne suis pas doué avec les mots. Alors j'ai fait ça. »"), (true, "« Un renard en bois ? »"), (false, "« Pour que tu ne sois jamais seul, même quand Kurama fait la sieste. »")),
            },
            new[] // Le tailleur de pierre
            {
                S("« La patience, je note. »", "« Bien. Reviens dans dix ans me dire ce que tu as compris. »", "« Et si on tape plus fort ? »", "« Alors on a deux petits cailloux. »",
                    (false, "« Les gens croient qu'il faut de la force. »"), (false, "« Une pierre, on l'écoute, on attend, et on frappe une seule fois. »"), (true, "« Et si on se trompe ? »"), (false, "« On recommence avec la suivante. Il y a beaucoup de pierres. »")),
                S("« Gravons leurs noms. »", "« Oui. Comme ça, la pluie ne les effacera pas. »", "« Ils vivent encore en toi. »", "« Tu parles bien, pour quelqu'un de ton âge. »",
                    (false, "« Le vieux pont, avant la tempête… c'est mon père qui l'avait bâti. »"), (false, "« Il n'en reste rien. Mais je me souviens de chaque pierre. »"), (true, "« Parle-moi de lui. »")),
                S("« J'en suis honoré. »", "« Elle restera après nous. C'est ça, la pierre. »", "« C'est trop pour moi ! »", "« Non. C'est juste assez. »",
                    (false, "« J'ai posé une pierre à l'entrée du village, ce matin. »"), (true, "« Qu'est-ce qui est écrit dessus ? »"), (false, "« Ton nom, et : Ici, quelqu'un a tout reconstruit. »")),
            },
        };

        static readonly Scene[] Rimuru =
        {
            S("« Tu peux rester aussi longtemps que tu veux. »", "« … Merci. Vraiment. »", "« Raconte-moi ton voyage. »", "« Un jour, promis. C'est une longue histoire. »",
                (false, "« Dis… pourquoi tu m'as ouvert la porte, ce soir-là ? »"), (true, "« Tu étais trempé. »"), (false, "« Ailleurs, personne ne l'ouvrait. »")),
            S("« On est une équipe. »", "« La meilleure équipe du monde ! »", "« Tu ronfles trop fort. »", "« QUOI ?! C'est Kurama qui ronfle ! »",
                (false, "« J'ai rêvé de la tempête, cette nuit. Mais cette fois, tu étais là. »"), (true, "« Et alors ? »"), (false, "« Alors elle s'est arrêtée. »")),
            S("« Toi aussi, tu es mon meilleur ami. »", "« Alors c'est promis. Quoi qu'il arrive. »", "« Allez, viens manger. »", "« Des sushis ?! J'arrive ! »",
                (false, "« Toute ma vie, j'ai marché vers l'horizon, sans savoir ce que je cherchais. »"), (true, "« Et maintenant ? »"), (false, "« Maintenant je m'arrête de marcher. C'était ici. »")),
        };

        static string Me
        {
            get
            {
                var v = P.Player != null ? P.Player.GetComponent<CharacterVisual>() : null;
                return v != null && !string.IsNullOrEmpty(v.Current.name) ? v.Current.name : "Toi";
            }
        }

        static void PlayScene(Scene s, string name, Action<int> done)
        {
            var lines = new List<SceneUI.Line>();
            foreach (var (me, text) in s.lines) lines.Add(new SceneUI.Line(me ? Me : name, text));
            SceneUI.Play(lines, new[] { s.a, s.b }, c =>
            {
                P.Say(name, c == 0 ? s.afterA : s.afterB, 6f);
                done(c);
            });
        }

        static int Due(int hearts, int seen)
        {
            for (int i = 0; i < Steps.Length; i++) if (hearts >= Steps[i] && (seen & (1 << i)) == 0) return i;
            return -1;
        }

        public static bool Waiting(Villager v) => Due(v.Hearts, v.heartSeen) >= 0;

        /// <summary>En parlant à un villageois : joue la scène qui l'attend. Renvoie faux s'il n'y en a pas.</summary>
        public static bool TryPlay(Villager v)
        {
            int i = Due(v.Hearts, v.heartSeen);
            if (i < 0 || SceneUI.Playing) return false;
            v.heartSeen |= 1 << i;
            PlayScene(ByJob[(int)v.job][i], v.villagerName, c =>
            {
                v.AddFriendship(5);
                Skills.AddXp(8);
                if (i == 2) { P.Inv.AddCoins(60); P.Give(ItemId.Cristal, 1); P.Toast("+60 pièces, +1 cristal d'esprit", 4f); }
            });
            return true;
        }

        public static bool TryPlayRimuru()
        {
            int i = Due(RimuruNpc.Hearts, P.S.rimuruSeen);
            if (i < 0 || SceneUI.Playing) return false;
            P.S.rimuruSeen |= 1 << i;
            PlayScene(Rimuru[i], "Rimuru", c => { RimuruNpc.AddFriendship(4); Skills.AddXp(8); });
            return true;
        }
    }

    // ====================================================================== Calendrier et anniversaires

    public static class Birthdays
    {
        public const int YearLength = 28;
        public static int YearDay => (LifeManager.Day - 1) % YearLength;

        /// <summary>Le jour de l'année (0 à 27) où ce villageois fête son anniversaire. Jamais un jour de fête.</summary>
        public static int Of(string name)
        {
            int d = name == RimuruNpc.Name ? 22 : P.Hash(name) % YearLength;
            if (d % LifeManager.SeasonLength == LifeManager.FestivalDayOfSeason - 1) d++;
            return d;
        }

        public static bool Today(string name) => Of(name) == YearDay;
        /// <summary>Un cadeau le jour de son anniversaire compte triple.</summary>
        public static int GiftFactor(string name) => Today(name) ? 3 : 1;
    }

    // ====================================================================== Mariages, enfants, amis invités

    /// <summary>Un enfant du village : il joue près de la maison de ses parents.</summary>
    public class ChildNpc : MonoBehaviour, IInteractable
    {
        public string childName;
        public Vector2 home;
        PlayerMotor motor;
        SpriteRenderer body;
        Vector2 target;
        float timer;

        public static ChildNpc Create(string name, Vector2 home, Transform parent)
        {
            var go = new GameObject(name + " (enfant)");
            go.transform.SetParent(parent, false);
            go.transform.position = home;
            go.transform.localScale = Vector3.one * 0.72f;
            var body = P.Game.CreateSprite("Corps", null, home, go.transform);
            body.transform.localScale = Vector3.one;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = 3.2f;
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = body;
            visual.motor = motor;
            var look = CharacterArt.Presets[P.Hash(name) % CharacterArt.Presets.Length].look;
            look.name = name;
            int boy = PackArt.VillagerIndexOf(P.Hash(name) % 2 == 0 ? "Boy" : "Princess");
            if (boy >= 0) look.style = CharacterAppearance.StyleVillagerBase + boy;
            visual.Apply(look);
            var c = go.AddComponent<ChildNpc>();
            c.childName = name;
            c.home = home;
            c.motor = motor;
            c.body = body;
            return c;
        }

        static readonly string[] Lines =
        {
            "« T'as vu Kurama ? Il m'a laissé toucher sa queue ! »", "« Quand je serai grand, je serai gardien du village ! »", "« On joue à cache-cache ? … Non, tu triches ! »",
            "« J'ai trouvé de la terre toute retournée près des arbres. Y a un trésor dessous, je suis sûr ! »", "« Papa et maman disent que tu as tout reconstruit. Même ma chambre ? »",
        };

        public string Hint(PlayerInteractor p) => body.enabled ? $"Parler à {childName}" : null;
        public bool Interact(PlayerInteractor p)
        {
            P.Say(childName, Lines[UnityEngine.Random.Range(0, Lines.Length)], 5f);
            AudioManager.Play(Sfx.Pickup);
            return true;
        }

        void Update()
        {
            float h = LifeManager.Hour;
            bool asleep = h >= 20f || h < 7.5f;
            if (body.enabled == asleep)
            {
                body.enabled = !asleep;
                foreach (var c in GetComponents<Collider2D>()) c.enabled = !asleep;
                transform.position = home;
            }
            if (asleep) { motor.SetMoveInput(Vector2.zero); return; }
            timer -= Time.deltaTime;
            Vector2 d = target - (Vector2)transform.position;
            if (timer <= 0f || d.magnitude < 0.2f)
            {
                if (timer <= 0f) { timer = UnityEngine.Random.Range(1.5f, 4f); target = home + UnityEngine.Random.insideUnitCircle * 3.5f + new Vector2(0f, -1.5f); }
                else motor.SetMoveInput(Vector2.zero);
                return;
            }
            motor.SetMoveInput(d.normalized * 0.8f);
        }
    }

    /// <summary>
    /// La vie sociale du village : mariages et enfants, amis invités, tableau des demandes, rumeurs, courrier.
    /// </summary>
    public class VillageLife : MonoBehaviour
    {
        static VillageLife instance;
        Transform childrenRoot;
        int shownChildren = -1;
        static PlusState S => P.S;

        static readonly string[] ChildNames = { "Aki", "Kenta", "Mio", "Shun", "Rin", "Sho", "Yua", "Toma" };

        void Awake() => instance = this;
        void OnEnable() => Yokai.Vanishing += OnYokaiGone;
        void OnDisable() => Yokai.Vanishing -= OnYokaiGone;

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.shownChildren = -1;
            instance.ClearRumor();
        }

        static Villager At(Vector2Int home)
        {
            if (VillageManager.Instance != null) foreach (var v in VillageManager.Instance.Residents) if (v != null && v.home == home) return v;
            return null;
        }

        public static CoupleSave CoupleOf(Vector2Int home) => S.couples.Find(c => c.a == home || c.b == home);

        /// <summary>« marié(e) à … » pour le menu du villageois.</summary>
        public static string SpouseName(Villager v)
        {
            var c = CoupleOf(v.home);
            if (c == null) return null;
            var o = At(c.a == v.home ? c.b : c.a);
            return o != null ? o.villagerName : null;
        }

        // ------------------------------------------------------------------ Chaque matin

        public static void NewDay(int day)
        {
            if (instance == null || Network.NetSession.IsClientOnly) return;
            instance.Families(day);
            instance.NewRumor(day);
            foreach (var v in VillageManager.Instance.Residents)
                if (v != null && Birthdays.Today(v.villagerName)) P.Toast($"C'est l'anniversaire de {v.villagerName} ! Un cadeau comptera triple.", 6f);
            if (LifeManager.State.rimuruArrived && Birthdays.Today(RimuruNpc.Name)) P.Toast("C'est l'anniversaire de Rimuru ! Un cadeau comptera triple.", 6f);
        }

        void Families(int day)
        {
            // Un enfant, une semaine après le mariage
            foreach (var c in S.couples)
                if (string.IsNullOrEmpty(c.child) && day >= c.day + 7)
                {
                    var used = S.couples.ConvertAll(x => x.child);
                    c.child = Array.Find(ChildNames, n => !used.Contains(n)) ?? "Petit " + S.couples.Count;
                    P.Say("Heureux événement !", $"{At(c.a)?.villagerName} et {At(c.b)?.villagerName} ont accueilli un enfant : {c.child} ! Le village grandit encore.", 8f);
                    return;
                }

            // Un mariage entre deux villageois bien installés (7 cœurs avec toi)
            if (S.couples.Count >= ChildNames.Length || UnityEngine.Random.value > 0.35f) return;
            Villager first = null;
            foreach (var v in VillageManager.Instance.Residents)
            {
                if (v == null || v.Hearts < 7 || CoupleOf(v.home) != null) continue;
                if (first == null) { first = v; continue; }
                S.couples.Add(new CoupleSave { a = first.home, b = v.home, day = day });
                P.Inv.AddCoins(50);
                VillageManager.Instance.BefriendAll(6);
                AudioManager.Play(Sfx.Spirit);
                P.Say("Un mariage au village !", $"{first.villagerName} et {v.villagerName} se marient aujourd'hui ! Tout le monde fait la fête, et tu reçois ta part du festin. (+50 pièces, amitié avec tout le village)", 10f);
                StartCoroutine(Confetti());
                return;
            }
        }

        IEnumerator Confetti()
        {
            for (int i = 0; i < 5; i++)
            {
                StartCoroutine(Weapons.Firework(LifeManager.StoryPlaza + new Vector2(UnityEngine.Random.Range(-3f, 3f), 0f)));
                yield return new WaitForSeconds(0.7f);
            }
        }

        void ShowChildren()
        {
            int n = 0;
            foreach (var c in S.couples) if (!string.IsNullOrEmpty(c.child)) n++;
            if (n == shownChildren) return;
            shownChildren = n;
            if (childrenRoot != null) Destroy(childrenRoot.gameObject);
            childrenRoot = new GameObject("Enfants").transform;
            childrenRoot.SetParent(transform, false);
            foreach (var c in S.couples) if (!string.IsNullOrEmpty(c.child)) ChildNpc.Create(c.child, new Vector2(c.a.x + 1.5f, c.a.y - 0.8f), childrenRoot);
        }

        /// <summary>À 6 cœurs, un villageois peut faire venir un ami (une fois), s'il y a une maison vide.</summary>
        public static bool CanInvite(Villager v) => v.Hearts >= 6 && (v.heartSeen & 8) == 0;

        public static void Invite(Villager v)
        {
            ShopUI.Instance?.Close();
            var friend = VillageManager.Instance.InviteFriend();
            if (friend == null) { P.Say(v.villagerName, "« J'ai un ami qui adorerait vivre ici ! Mais il lui faudrait une maison vide… Tu peux en construire une ? »", 6f); return; }
            v.heartSeen |= 8;
            v.AddFriendship(5);
            AudioManager.Play(Sfx.Spirit);
            P.Say(v.villagerName, $"« Mon ami {friend.villagerName} est déjà en route ! … Tiens, le voilà ! » {friend.villagerName} s'installe au village ({Villager.JobName(friend.job)}).", 7f);
        }

        // ------------------------------------------------------------------ Le tableau des demandes

        static readonly (ItemId item, int min, int max, int price)[] Wanted =
        {
            (ItemId.Bois, 8, 15, 2), (ItemId.Pierre, 6, 12, 3), (ItemId.Radis, 3, 6, 9), (ItemId.Poisson, 2, 4, 14), (ItemId.Soupe, 1, 2, 28), (ItemId.Planche, 3, 6, 7),
            (ItemId.Brique, 2, 5, 9), (ItemId.FleurDeLune, 1, 3, 27), (ItemId.AmeYokai, 2, 4, 20), (ItemId.Papier, 3, 8, 4), (ItemId.Sushi, 1, 2, 42), (ItemId.Minerai, 2, 4, 14),
        };

        /// <summary>La demande n° i du jour : la même toute la journée.</summary>
        static (ItemId item, int count, int coins) Request(int i)
        {
            var r = new System.Random(LifeManager.Day * 101 + 7);
            var left = new List<int>();
            for (int k = 0; k < Wanted.Length; k++) left.Add(k);
            for (int k = 0; ; k++)
            {
                int j = r.Next(left.Count);
                var w = Wanted[left[j]];
                left.RemoveAt(j);
                int n = r.Next(w.min, w.max + 1);
                if (k == i) return (w.item, n, n * w.price + 5);
            }
        }

        const int WeekGoal = 6;

        static void SyncBoard()
        {
            int week = (LifeManager.Day - 1) / LifeManager.SeasonLength;
            if (S.weekIndex != week) { S.weekIndex = week; S.weekDone = 0; }
            if (S.boardDay != LifeManager.Day) { S.boardDay = LifeManager.Day; S.boardMask = 0; }
        }

        public static string BoardText
        {
            get
            {
                SyncBoard();
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 3; i++)
                {
                    var (item, n, coins) = Request(i);
                    sb.Append((S.boardMask & (1 << i)) != 0 ? "✔ " : "• ").Append($"{n} {ItemDatabase.Name(item)} → {coins} pièces\n");
                }
                if (Contracts.Line is string hunt) sb.Append(hunt + "\n");
                sb.Append(Bounty.Line + "\n").Append(Bounty.TallyLine + "\n");
                sb.Append($"Cette semaine : {Mathf.Min(S.weekDone, WeekGoal)}/{WeekGoal} demandes pour la grosse récompense");
                return sb.ToString();
            }
        }

        public static void OpenBoard(Action readQuest)
        {
            SyncBoard();
            var entries = new List<ShopUI.Entry> { new ShopUI.Entry { label = () => "Nouvelles du village et quête en cours", onClick = () => { ShopUI.Instance.Close(); readQuest(); } } };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var (item, n, coins) = Request(i);
                entries.Add(new ShopUI.Entry
                {
                    label = () => (S.boardMask & (1 << index)) != 0 ? $"✔ {n} {ItemDatabase.Name(item)} : livré, merci !" : $"On cherche {n} {ItemDatabase.Name(item)}  (tu en as {P.Inv.Count(item)}) → {coins} pièces",
                    onClick = () =>
                    {
                        if ((S.boardMask & (1 << index)) != 0) return;
                        if (!P.Inv.Remove(item, n)) { P.Toast($"Il te faut {n} {ItemDatabase.Name(item)}."); return; }
                        S.boardMask |= 1 << index;
                        P.Inv.AddCoins(coins);
                        Skills.AddXp(4);
                        AudioManager.Play(Sfx.Coin);
                        if (++S.weekDone != WeekGoal) return;
                        ShopUI.Instance.Close();
                        P.Inv.AddCoins(150);
                        P.Give(ItemId.Cristal, 2);
                        P.Give(ItemId.Lingot, 2);
                        VillageManager.Instance?.BefriendAll(5);
                        P.Say("Récompense de la semaine !", "Le village te remercie : +150 pièces, +2 cristaux, +2 lingots, et l'amitié de tous.", 7f);
                    },
                });
            }
            entries.Add(Contracts.Entry());
            entries.Add(Bounty.Entry());
            entries.Add(Bounty.TallyEntry());
            entries.Add(new ShopUI.Entry { label = () => $"Cette semaine : {Mathf.Min(S.weekDone, WeekGoal)}/{WeekGoal} demandes  →  150 pièces, 2 cristaux, 2 lingots", onClick = () => { } });
            entries.Add(new ShopUI.Entry { label = () => S.rumorKind < 0 || S.rumorLeft <= 0 ? "Rumeurs : rien de nouveau aujourd'hui" : "Écouter les rumeurs…", onClick = () => { if (HearRumor()) ShopUI.Instance.Close(); } });
            ShopUI.Instance?.Open("Tableau des demandes", entries);
        }

        // ------------------------------------------------------------------ Les rumeurs

        static readonly (Vector2 pos, string name)[] RumorPlaces =
        {
            (new Vector2(28f, 1f), "près du hameau de l'est"), (new Vector2(-28f, 16f), "au vieux cimetière de l'ouest"), (new Vector2(3f, -27f), "à la ferme du sud"),
            (new Vector2(2f, 28f), "sur le chemin de la montagne"), (new Vector2(-28f, -20f), "près du temple de la forêt"), (new Vector2(22f, 20f), "dans les bois du nord-est"),
        };

        /// <summary>Un endroit au hasard autour du village.</summary>
        public static (Vector2 pos, string name) RandomPlace() => RumorPlaces[UnityEngine.Random.Range(0, RumorPlaces.Length)];

        static string RumorPlace
        {
            get { foreach (var p in RumorPlaces) if (Vector2.Distance(p.pos, S.rumorPos) < 1f) return p.name; return "pas loin d'ici"; }
        }

        public static string RumorText
        {
            get
            {
                if (S.rumorKind < 0 || S.rumorLeft <= 0) return null;
                switch (S.rumorKind)
                {
                    case 0: return $"« On a vu des yokai en plein jour, {RumorPlace} ! Quelqu'un devrait aller voir… » (encore {S.rumorLeft} à chasser)";
                    case 1: return $"« J'ai perdu ma sacoche {RumorPlace}… Si tu la retrouves, je te le revaudrai ! »";
                    default: return $"« La nuit dernière, une étoile est tombée {RumorPlace}. On dit qu'elle brille encore. »";
                }
            }
        }

        public static Vector2? RumorTarget => S.rumorHeard && RumorText != null ? (Vector2?)S.rumorPos : null;

        static bool HearRumor()
        {
            if (RumorText == null) { P.Toast("Pas de rumeur aujourd'hui. Reviens demain !"); return false; }
            S.rumorHeard = true;
            P.Say("Rumeur du village", RumorText + "\n(L'endroit est marqué sur ta carte.)", 8f);
            return true;
        }

        /// <summary>En discutant : parfois, un villageois raconte la rumeur du jour.</summary>
        public static bool TellRumor(string who)
        {
            if (RumorText == null || S.rumorHeard) return false;
            S.rumorHeard = true;
            P.Say(who, RumorText + "\n(L'endroit est marqué sur ta carte.)", 8f);
            return true;
        }

        void NewRumor(int day)
        {
            if (S.rumorKind >= 0 && S.rumorLeft > 0 && day < S.rumorDay + 3) return; // elle court encore
            ClearRumor();
            S.rumorHeard = false;
            S.rumorKind = UnityEngine.Random.value < 0.65f ? UnityEngine.Random.Range(0, 3) : -1;
            S.rumorLeft = S.rumorKind == 0 ? 3 : 1;
            S.rumorDay = day;
            S.rumorPos = RumorPlaces[UnityEngine.Random.Range(0, RumorPlaces.Length)].pos;
        }

        GameObject rumorProp;
        readonly List<Yokai> rumorYokai = new List<Yokai>();

        void ClearRumor()
        {
            if (rumorProp != null) Destroy(rumorProp);
            rumorProp = null;
            foreach (var y in rumorYokai) if (y != null) Destroy(y.gameObject);
            rumorYokai.Clear();
        }

        void Update()
        {
            if (!P.Started || P.Player == null) return;
            ShowChildren();
            if (Network.NetSession.IsClientOnly || RumorTarget == null || !P.Outside) return;
            if (Vector2.Distance(P.Player.transform.position, S.rumorPos) > 11f) return;
            if (S.rumorKind == 0)
            {
                rumorYokai.RemoveAll(y => y == null);
                if (rumorYokai.Count > 0 || YokaiSpawner.Instance == null) return;
                for (int i = 0; i < S.rumorLeft; i++)
                {
                    var y = YokaiSpawner.Instance.Create(i == 0 && LifeManager.Day > 4 ? YokaiKind.Tengu : i == 1 ? YokaiKind.Kappa : YokaiKind.Parapluie, S.rumorPos + new Vector2(i * 1.3f - 1.3f, 0.5f * i));
                    y.persistent = true;
                    rumorYokai.Add(y);
                }
            }
            else if (rumorProp == null)
            {
                bool star = S.rumorKind == 2;
                P.ClearAround(S.rumorPos, 1f);
                var sr = P.Game.CreateSprite(star ? "Étoile tombée" : "Sacoche perdue", star ? Story.StoryWorld.Crystal() : PlusArt.Satchel(), S.rumorPos, transform);
                rumorProp = sr.gameObject;
                P.Prop(rumorProp, p => star ? "Ramasser l'étoile tombée" : "Ramasser la sacoche", p =>
                {
                    Destroy(rumorProp);
                    if (star) P.Give(ItemId.Cristal, 2);
                    EndRumor(star ? "L'étoile se brise en deux cristaux d'esprit, encore tièdes." : "Tu rends la sacoche à son propriétaire, fou de joie.", star ? 10 : 45);
                    return true;
                }, 0.7f);
            }
        }

        void OnYokaiGone(Yokai y, bool defeated)
        {
            if (!rumorYokai.Remove(y) || !defeated) return;
            if (--S.rumorLeft <= 0) EndRumor("Les yokai sont partis. Le village respire mieux grâce à toi.", 60);
        }

        static void EndRumor(string text, int coins)
        {
            S.rumorLeft = 0;
            S.rumorKind = -1;
            P.Inv.AddCoins(coins);
            Skills.AddXp(10);
            VillageManager.Instance?.BefriendAll(3);
            AudioManager.Play(Sfx.Coin);
            P.Say("Rumeur résolue !", $"{text} (+{coins} pièces, amitié avec tout le village)", 6f);
        }

        // ------------------------------------------------------------------ Le courrier

        static readonly string[] Letters =
        {
            "« Merci d'avoir réparé ma maison. Le toit ne fuit plus, et je dors comme une pierre ! »", "« J'ai fait trop de biscuits. Viens en prendre avant que Kurama les trouve. »",
            "« Hier, j'ai regardé le coucher de soleil depuis la place. J'ai pensé à tout ce qu'on a traversé. »", "« Petit mot sans raison : je suis content que tu sois là. »",
            "« Mes graines ont germé ! Je t'en mets quelques-unes dans l'enveloppe. »", "« On raconte que tu as vaincu un yokai d'un seul coup. Apprends-moi ! »",
        };

        public static bool HasMail => LifeManager.Day >= S.letterDay + 2 && VillageManager.Instance != null && VillageManager.Instance.Residents.Count > 0;

        public static void ReadMail()
        {
            if (!HasMail) { P.Toast("La boîte est vide. Reviens dans un jour ou deux !"); return; }
            S.letterDay = LifeManager.Day;
            var list = new List<Villager>(VillageManager.Instance.Residents);
            var v = list[UnityEngine.Random.Range(0, list.Count)];
            int coins = 5 + v.Hearts * 2;
            P.Inv.AddCoins(coins);
            if (v.Hearts >= 4) P.Give(ItemId.GraineLune, 1);
            v.AddFriendship(2);
            AudioManager.Play(Sfx.Pickup);
            P.Say($"Lettre de {v.villagerName}", $"{Letters[UnityEngine.Random.Range(0, Letters.Length)]}\n(+{coins} pièces{(v.Hearts >= 4 ? ", +1 graine de fleur de lune" : "")})", 8f);
        }
    }

    /// <summary>La boîte aux lettres : le courrier des villageois, et des petits mots aux amis en coop.</summary>
    public class Mailbox : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => Fame.HasFarMail ? "Boîte aux lettres : une lettre de loin !" : VillageLife.HasMail ? "Boîte aux lettres : du courrier !" : "Boîte aux lettres";
        public bool Interact(PlayerInteractor p)
        {
            if (Fame.HasFarMail) { Fame.ReadFarMail(); return true; } // d'abord les lettres des habitants lointains
            if (!Network.NetSession.Active) { VillageLife.ReadMail(); return true; }
            PlusNet.OpenSocial();
            return true;
        }
    }
}
