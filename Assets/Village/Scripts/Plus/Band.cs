using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Decor;
using Village.Farming;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>Un membre de la bande (sauvegardé). Un habitant recruté garde son nom ; un coéquipier créé a « made ».</summary>
    [Serializable]
    public class BandMember
    {
        public string name;
        public bool made;                 // créé avec l'écran de création (sinon : un habitant du village)
        public CharacterAppearance look;
        public int talent;                // 0 archer, 1 garde, 2 soigneur, 3 ninja
        public int level = 1, xp;
        public bool active;               // il marche avec toi (2 au plus)
        public int weapon, armor, charm;  // l'équipement : de 0 à 3 chacun
        public int quest, questCount;     // sa quête : étape (0 à 3, 3 = finie) et compteur de l'étape
        public int mission = -1, missionBack; // en mission : le biome visé, et le jour du retour
    }

    /// <summary>
    /// La bande : jusqu'à deux coéquipiers marchent et se battent avec toi.
    /// - On recrute un habitant devenu ami (3 cœurs), ou on crée son propre coéquipier (écran de création).
    /// - Chacun a un talent : archer, garde, soigneur ou ninja (voir BandMate).
    /// - Leurs coups remplissent une jauge : pleine, ton troisième coup de sabre lance une attaque combinée.
    /// - Chacun a sa quête personnelle (trois étapes), et de l'équipement à améliorer (arme, armure, porte-bonheur).
    /// - Ils discutent entre eux pendant la marche.
    /// - La cabane de bande donne de la place, entraîne ceux qui restent, et permet de les envoyer en mission.
    /// - Kaguro, le rival, revient régulièrement te défier, un peu plus fort chaque fois (voir BandRival).
    /// La fenêtre de la bande s'ouvre avec L, le journal, ou à la cabane.
    /// </summary>
    public class Band : MonoBehaviour
    {
        public static Band Instance { get; private set; }
        static PlusState S => P.S;

        public static readonly string[] Talents = { "Archer", "Garde", "Soigneur", "Ninja" };
        static readonly string[] TalentText =
        {
            "Tire des flèches de loin.",
            "Frappe fort et te protège : tu prends moins de dégâts.",
            "Te soigne pendant les combats, et soigne la bande.",
            "Rapide : bondit sur les ennemis et lance des shurikens.",
        };
        static readonly string[] ComboNames = { "Pluie de flèches", "Onde du gardien", "Lumière d'aube", "Mille ombres" };
        public const int MaxActive = 2, MaxLevel = 10;

        static readonly List<BandMember> none = new List<BandMember>();
        public static List<BandMember> Members => S != null && S.band != null ? S.band : none;
        static readonly List<BandMate> mates = new List<BandMate>();
        public static IReadOnlyList<BandMate> Mates => mates;

        public static bool HasHut => Town.Count(BuildingId.CabaneBande) > 0;
        public static int Room => HasHut ? 4 + 2 * S.bandHut : 2;
        public static int MissionSlots => HasHut ? 1 + S.bandHut : 0;
        static int OnMission { get { int n = 0; foreach (var m in Members) if (m.mission >= 0) n++; return n; } }
        static int ActiveCount { get { int n = 0; foreach (var m in Members) if (m.active) n++; return n; } }
        static bool Client => Network.NetSession.IsClientOnly;

        void Awake() => Instance = this;

        void Start()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            Yokai.Vanishing += OnYokai;
            Realms.RealmCreature.Defeated += OnCreature;
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            Yokai.Vanishing -= OnYokai;
            Realms.RealmCreature.Defeated -= OnCreature;
        }

        /// <summary>Nouvelle partie ou chargement : on range les coéquipiers, ils reviennent tout seuls.</summary>
        public static void Refresh()
        {
            foreach (var m in mates) if (m != null) Destroy(m.gameObject);
            mates.Clear();
            Charge = 0f;
            told = false;
            nextChat = Time.time + 40f;
            BandRival.Clear();
        }

        void Update()
        {
            if (!P.Started || S == null || Client) { if (mates.Count > 0) Refresh(); return; }
            Sync();
            if (P.Pressed("l") && !VillageGame.UIBlocking) Open();
            ChatTick();
            PlaceTick();
            BandRival.Tick();
        }

        /// <summary>Fait apparaître (ou range) les coéquipiers selon ceux qui marchent avec toi.</summary>
        void Sync()
        {
            for (int i = mates.Count - 1; i >= 0; i--)
            {
                var mate = mates[i];
                if (mate == null) { mates.RemoveAt(i); continue; }
                if (!mate.member.active || mate.member.mission >= 0 || !Members.Contains(mate.member)) { Destroy(mate.gameObject); mates.RemoveAt(i); }
            }
            int shown = 0;
            foreach (var m in Members)
            {
                if (!m.active) continue;
                if (m.mission >= 0 || shown >= MaxActive) { m.active = false; continue; } // jamais plus de deux
                shown++;
                if (mates.Exists(x => x.member == m) || P.Player == null) continue;
                mates.Add(BandMate.Spawn(m, (Vector2)P.Player.transform.position + new Vector2(mates.Count == 0 ? -1.2f : 1.2f, 0.4f)));
            }
            for (int i = 0; i < mates.Count; i++) mates[i].slot = i;
        }

        // ------------------------------------------------------------------ Le reste du jeu demande…

        /// <summary>Cet habitant est-il parti avec toi (ou en mission) ? Il n'est alors plus au village.</summary>
        public static bool Away(string villager)
        {
            if (S == null || Client || string.IsNullOrEmpty(villager)) return false;
            foreach (var m in Members) if (!m.made && m.name == villager && (m.active || m.mission >= 0)) return true;
            return false;
        }

        /// <summary>Ce que le garde enlève aux coups que tu prends (en quarts de cœur).</summary>
        public static int Guard
        {
            get
            {
                int g = 0;
                foreach (var m in mates) if (m != null && m.Up && m.member.talent == 1) g = Mathf.Max(g, 1 + m.member.armor / 2 + (m.member.quest >= 3 ? 1 : 0));
                return g;
            }
        }

        public static int MaxHp(BandMember m) => 10 + 2 * m.level + 6 * m.armor;
        public static int Power(BandMember m) => 1 + m.level / 3 + m.weapon + (m.talent == 1 ? 1 : 0);

        /// <summary>Les ennemis proches (yokai, monstres, et le rival), du plus près au plus loin.</summary>
        public static List<IDamageable> FoesNear(Vector2 p, float range)
        {
            var list = Foes.Near(p, range);
            list.RemoveAll(d => d is Yokai y && y.puppet);
            var rival = BandRival.Current;
            if (rival != null && rival.Alive && Vector2.Distance(p, rival.transform.position) < range)
            {
                list.Add(rival);
                list.Sort((a, b) => Vector2.Distance(p, Foes.At(a)).CompareTo(Vector2.Distance(p, Foes.At(b))));
            }
            return list;
        }

        // ------------------------------------------------------------------ L'attaque combinée

        /// <summary>La jauge de l'attaque combinée (0 à 100).</summary>
        public static float Charge;
        static bool told;

        static int BestCharm { get { int c = 0; foreach (var m in mates) if (m != null) c = Mathf.Max(c, m.member.charm); return c; } }

        public static void AddCharge(float amount)
        {
            if (mates.Count == 0) return;
            Charge = Mathf.Min(100f, Charge + amount * (1f + 0.25f * BestCharm));
            if (Charge >= 100f && !told)
            {
                told = true;
                AudioManager.Play(Sfx.Spirit);
                P.Toast("Attaque combinée prête ! Ton prochain troisième coup de sabre la lance.", 3.5f);
            }
        }

        /// <summary>Appelé par le sabre quand un coup touche.</summary>
        public static void OnPlayerHit(bool last, Vector2 at)
        {
            if (mates.Count == 0) return;
            AddCharge(last ? 6f : 3f);
            if (last && Charge >= 100f) Combo(at);
        }

        static void Combo(Vector2 at)
        {
            var names = new List<string>();
            foreach (var m in mates) if (m != null && m.Up) names.Add(ComboNames[m.member.talent]);
            if (names.Count == 0) return;
            Charge = 0f;
            told = false;
            foreach (var m in mates) if (m != null && m.Up) m.Combo(at);
            P.Toast(names.Count > 1 ? $"Attaque à trois : {names[0]} + {names[1]} !" : $"{names[0]} !", 2.5f);
            CombatFx.Shake(0.25f);
            CombatFx.Stop(0.12f);
            AudioManager.Play(Sfx.Drum);
            Sparkles.Burst(at + new Vector2(0f, 0.8f), Sparkles.Party, 30, 7f, 0.8f, 2f);
        }

        // ------------------------------------------------------------------ L'expérience

        static int Need(int level) => 20 * level;

        public static void GainXp(BandMember m, int xp)
        {
            if (m.level >= MaxLevel) return;
            m.xp += xp;
            while (m.level < MaxLevel && m.xp >= Need(m.level))
            {
                m.xp -= Need(m.level);
                m.level++;
                P.Toast($"{m.name} passe au niveau {m.level} !", 3f);
            }
        }

        void OnYokai(Yokai y, bool defeated)
        {
            if (defeated && y != null && P.Player != null && Vector2.Distance(y.transform.position, P.Player.transform.position) < 14f) Credit();
        }

        void OnCreature(Realms.RealmCreature c)
        {
            if (c != null && P.Player != null && Vector2.Distance(c.transform.position, P.Player.transform.position) < 14f) Credit();
        }

        /// <summary>Un ennemi vaincu près de toi : ceux qui sont avec toi apprennent.</summary>
        public static void Credit(int xp = 2)
        {
            foreach (var mate in mates)
            {
                if (mate == null) continue;
                var m = mate.member;
                GainXp(m, xp + m.charm);
                if (m.quest == 0 && ++m.questCount >= QuestKills) QuestStep(m);
            }
        }

        void OnNewDay(int day)
        {
            if (S == null || Client) return;
            var news = new List<string>();
            foreach (var m in Members)
            {
                if (m.mission >= 0 && day >= m.missionBack) news.Add(Return(m));
                else if (HasHut && !m.active && m.mission < 0) GainXp(m, 3 + 3 * S.bandHut); // l'entraînement à la cabane
            }
            foreach (var mate in mates) if (mate != null) mate.Rest();
            if (news.Count > 0) StartCoroutine(Morning(news));
        }

        IEnumerator Morning(List<string> news)
        {
            yield return new WaitForSeconds(2.5f);
            foreach (var n in news)
            {
                P.Say("La bande", n, 7f);
                yield return new WaitForSeconds(7.2f);
            }
        }

        // ------------------------------------------------------------------ Les quêtes personnelles (trois étapes)

        const int QuestKills = 20;

        /// <summary>Le lieu de son passé : un biome, toujours le même pour un même nom.</summary>
        public static int PlaceOf(BandMember m) => P.Hash(m.name) % 8;
        static string PlaceName(BandMember m) => BiomeMap.Names[PlaceOf(m)].ToLower();

        static readonly Cost[][] QuestGift =
        {
            new[] { new Cost(ItemId.Bois, 15), new Cost(ItemId.Lingot, 3) },
            new[] { new Cost(ItemId.Pierre, 20), new Cost(ItemId.Lingot, 6) },
            new[] { new Cost(ItemId.FleurDeLune, 6), new Cost(ItemId.Cristal, 2) },
            new[] { new Cost(ItemId.Papier, 6), new Cost(ItemId.Charbon, 4) },
        };
        static readonly string[] GiftWhat = { "un arc à ma taille", "un vrai bouclier", "de quoi préparer mes remèdes", "des bombes de fumée" };

        static readonly string[] Awaken =
        {
            "Ici, j'ai raté la flèche la plus importante de ma vie. Un yokai a emporté le panier de ma petite sœur… Aujourd'hui, je ne rate plus. Merci d'être venu avec moi. (Talent éveillé : deux flèches à la fois.)",
            "C'est ici que je me suis enfui, la première fois qu'un oni a chargé. Depuis, je porte un bouclier pour ne plus jamais reculer. Avec toi, je n'ai plus peur. (Talent éveillé : tu prends encore moins de dégâts.)",
            "Ma grand-mère cueillait ses herbes ici. Elle disait : « Soigner, c'est aussi se battre. » Je crois que je comprends enfin. (Talent éveillé : les soins sont deux fois plus forts.)",
            "Mon maître m'a laissé ici avec une seule phrase : « Trouve quelqu'un à protéger. » Je l'ai trouvé. (Talent éveillé : les attaques combinées sont plus fortes.)",
        };

        public static string QuestText(BandMember m)
        {
            switch (m.quest)
            {
                case 0: return $"combattre ensemble ({m.questCount}/{QuestKills})";
                case 1: return $"lui apporter {GiftWhat[m.talent]} ({CostText(QuestGift[m.talent])})";
                case 2: return $"l'emmener dans {PlaceName(m)}";
                default: return "finie, talent éveillé";
            }
        }

        static void QuestStep(BandMember m)
        {
            m.quest++;
            m.questCount = 0;
            AudioManager.Play(Sfx.Spirit);
            switch (m.quest)
            {
                case 1:
                    P.Say(m.name, $"« On se bat bien, tous les deux. Dis… j'aurais besoin de {GiftWhat[m.talent]}. Il me faudrait {CostText(QuestGift[m.talent])}. » (Fenêtre de la bande, touche L)", 8f);
                    break;
                case 2:
                    P.Say(m.name, $"« Merci… Personne ne m'avait jamais fait un cadeau pareil. Un jour, tu m'emmèneras dans {PlaceName(m)} ? Il y a quelque chose que je dois y revoir. »", 8f);
                    break;
                case 3:
                    m.level = Mathf.Min(MaxLevel, m.level + 2);
                    m.xp = 0;
                    Skills.AddXp(150);
                    if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 50, 7f, 1.2f, 3f);
                    P.Say(m.name, "« " + Awaken[m.talent] + " »", 11f);
                    break;
            }
        }

        static float nextPlace;
        /// <summary>L'étape 3 : arrivé dans le bon biome avec lui.</summary>
        static void PlaceTick()
        {
            if (Time.time < nextPlace || P.Player == null) return;
            nextPlace = Time.time + 2f;
            if (!P.Outside || P.Busy) return;
            var here = BiomeMap.At(P.Player.transform.position);
            foreach (var mate in mates)
                if (mate != null && mate.member.quest == 2 && (int)here == PlaceOf(mate.member)) { QuestStep(mate.member); return; }
        }

        // ------------------------------------------------------------------ L'équipement

        static readonly string[] GearNames = { "Arme", "Armure", "Porte-bonheur" };
        static readonly Cost[][][] GearCost =
        {
            new[] { new[] { new Cost(ItemId.Bois, 10), new Cost(ItemId.Pierre, 10) }, new[] { new Cost(ItemId.Lingot, 4), new Cost(ItemId.Planche, 6) }, new[] { new Cost(ItemId.LingotOr, 3), new Cost(ItemId.Cristal, 3) } },
            new[] { new[] { new Cost(ItemId.Pierre, 15), new Cost(ItemId.Bois, 10) }, new[] { new Cost(ItemId.Lingot, 5), new Cost(ItemId.Brique, 6) }, new[] { new Cost(ItemId.LingotOr, 3), new Cost(ItemId.Diamant, 1) } },
            new[] { new[] { new Cost(ItemId.Papier, 4), new Cost(ItemId.FleurDeLune, 2) }, new[] { new Cost(ItemId.Cristal, 2), new Cost(ItemId.Perle, 2) }, new[] { new Cost(ItemId.Cristal, 5), new Cost(ItemId.AmeYokai, 10) } },
        };
        static readonly string[] GearGives = { "+1 de dégâts", "plus de vie, moins de dégâts reçus", "jauge combinée plus rapide, plus d'expérience" };

        static int GearLevel(BandMember m, int slot) => slot == 0 ? m.weapon : slot == 1 ? m.armor : m.charm;

        static void Upgrade(BandMember m, int slot)
        {
            int lv = GearLevel(m, slot);
            if (lv >= 3) { P.Toast("C'est déjà le meilleur.", 2f); return; }
            var cost = GearCost[slot][lv];
            if (P.Inv == null || !P.Inv.Pay(cost)) { P.Toast("Il manque : " + P.Inv?.MissingText(cost), 3f); return; }
            if (slot == 0) m.weapon++; else if (slot == 1) m.armor++; else m.charm++;
            AudioManager.Play(Sfx.Build);
            P.Toast($"{m.name} : {GearNames[slot].ToLower()} niveau {lv + 1} !", 2.5f);
            OpenMember(m);
        }

        // ------------------------------------------------------------------ Les missions

        static readonly (ItemId id, int n)[][] MissionLoot =
        {
            new[] { (ItemId.Poisson, 4), (ItemId.Perle, 1), (ItemId.Corail, 2) },
            new[] { (ItemId.Bois, 15), (ItemId.Planche, 4) },
            new[] { (ItemId.Fourrure, 2), (ItemId.GlaceEternelle, 1) },
            new[] { (ItemId.FleurDeLune, 3), (ItemId.GraineLune, 2) },
            new[] { (ItemId.AmeYokai, 5), (ItemId.Talisman, 2) },
            new[] { (ItemId.Bois, 10), (ItemId.Cristal, 2) },
            new[] { (ItemId.MineraiOr, 3), (ItemId.Pierre, 15) },
            new[] { (ItemId.PierreFeu, 2), (ItemId.Charbon, 4) },
        };

        static int MissionDays(int biome) => 1 + biome / 3;
        static float MissionChance(BandMember m, int biome) => Mathf.Clamp(0.55f + 0.06f * m.level + 0.05f * m.weapon + 0.04f * m.armor - 0.07f * biome, 0.2f, 0.95f);

        static void Send(BandMember m, int biome)
        {
            if (OnMission >= MissionSlots) { P.Toast("Toutes les places de mission sont prises. Améliore la cabane.", 3f); return; }
            m.active = false;
            m.mission = biome;
            m.missionBack = LifeManager.Day + MissionDays(biome);
            AudioManager.Play(Sfx.Click);
            P.Say(m.name, $"« {BiomeMap.Names[biome]} ? J'y vais. Je reviens dans {MissionDays(biome)} jour(s), les poches pleines ! »", 5f);
            Open();
        }

        static string Return(BandMember m)
        {
            int b = Mathf.Clamp(m.mission, 0, 7), days = MissionDays(b);
            bool ok = UnityEngine.Random.value < MissionChance(m, b);
            m.mission = -1;
            var got = new List<string>();
            int coins = ok ? 40 * (b + 1) * days : 15 * days;
            P.Inv?.AddCoins(coins);
            if (ok)
                foreach (var (id, n) in MissionLoot[b])
                {
                    int k = n * days;
                    P.Give(id, k);
                    got.Add($"{k} {ItemDatabase.Name(id)}");
                }
            GainXp(m, ok ? 12 * days : 5 * days);
            return ok ? $"{m.name} rentre de mission ({BiomeMap.Names[b].ToLower()}) : {string.Join(", ", got)} et {coins} pièces !"
                      : $"{m.name} rentre de mission ({BiomeMap.Names[b].ToLower()}), épuisé : ça s'est mal passé. Juste {coins} pièces, mais de l'expérience.";
        }

        // ------------------------------------------------------------------ Les discussions pendant la marche

        static float nextChat;
        // (talent du premier, talent du second) → deux échanges possibles
        static readonly (int a, int b, string q, string r)[] Pairs =
        {
            (0, 0, "Je parie que je touche ce corbeau, là-bas.", "Tu as dit ça hier. Le corbeau va très bien."),
            (0, 0, "Combien de flèches il te reste ?", "Assez pour te battre au concours de ce soir."),
            (0, 1, "Reste devant, je vise par-dessus ton épaule.", "Vise bien. J'y tiens, à mon épaule."),
            (0, 1, "Ton bouclier fait un bruit de casserole.", "Ce bruit de casserole t'a sauvé trois fois."),
            (0, 2, "Tu as encore de la pommade ? La corde m'a brûlé les doigts.", "Montre… Tiens. Et arrête de tirer si fort."),
            (0, 2, "Je tire, tu soignes. On fait une bonne équipe.", "Tant que tu ne te tires pas dans le pied."),
            (0, 3, "Je ne t'entends jamais arriver. C'est agaçant.", "C'est un peu le principe."),
            (0, 3, "Une flèche va plus loin qu'un shuriken.", "Un shuriken, on ne le voit pas venir."),
            (1, 1, "Deux gardes dans la même bande. Qui garde qui ?", "On se garde l'un l'autre. C'est plus sûr."),
            (1, 1, "Tu as entendu ? … Non, c'était mon ventre.", "Le mien répond. Pause onigiri ?"),
            (1, 2, "Si je prends un coup, tu es là ?", "Toujours. Mais évite quand même."),
            (1, 2, "Mon armure est trop lourde.", "Ton armure, c'est pour ça que je dors bien la nuit."),
            (1, 3, "Tu pourrais marcher devant, pour une fois.", "Je marche devant. Tu ne me vois pas, c'est tout."),
            (1, 3, "Pourquoi tu restes toujours derrière moi ?", "Tu es très large. C'est pratique."),
            (2, 2, "J'ai trouvé une herbe que je ne connais pas.", "Ne la goûte pas ! … Bon. Un tout petit peu."),
            (2, 2, "On devrait écrire un livre de remèdes.", "Chapitre un : ne jamais chatouiller un oni."),
            (2, 3, "Tu as une coupure à la main.", "Ce n'est rien. … Bon, d'accord, soigne-la."),
            (2, 3, "Tu manges assez ? Les ninjas oublient toujours.", "Je mange. Dans l'ombre."),
            (3, 3, "Je t'ai vu.", "Non."),
            (3, 3, "Course jusqu'au prochain arbre ?", "J'y suis déjà."),
        };
        static readonly (string q, string r)[] Anyone =
        {
            ("{b}… Ma mère me racontait des histoires sur cet endroit.", "Des histoires qui finissent bien, j'espère."),
            ("Tu crois que Kurama nous aime bien ?", "Il m'a laissé lui gratter l'oreille. C'est un oui."),
            ("Quand on rentrera au village, je dors deux jours.", "Et moi, je mange trois jours."),
            ("On n'a jamais été aussi loin de chez nous.", "C'est pour ça qu'on est ensemble."),
            ("Tu as vu {p} se battre, tout à l'heure ?", "J'ai vu. Il faudra qu'on s'entraîne plus."),
        };
        static readonly string[] Solo =
        {
            "Dis, {p}… merci de m'avoir emmené.",
            "{b}. Je n'étais jamais venu jusqu'ici.",
            "Tu crois qu'on verra la mer, un jour ?",
            "Si tu as faim, j'ai gardé un onigiri. Enfin… la moitié.",
            "Kurama me regarde bizarrement. Je crois qu'il est jaloux.",
            "Un jour, on racontera nos aventures au village. Ils ne vont pas nous croire.",
        };

        void ChatTick()
        {
            if (Time.time < nextChat || P.Player == null) return;
            if (mates.Count == 0 || VillageGame.UIBlocking || P.Busy || !P.Player.Motor.IsMoving || FoesNear(P.Player.transform.position, 9f).Count > 0)
            {
                if (Time.time > nextChat) nextChat = Time.time + 5f;
                return;
            }
            nextChat = Time.time + UnityEngine.Random.Range(75f, 130f);
            StartCoroutine(Chat());
        }

        static string Fill(string s)
        {
            string biome = P.Player != null ? (BiomeMap.At(P.Player.transform.position) is var b && b == Biome.Village ? "Le village" : BiomeMap.Names[(int)b]) : "Ici";
            string player = AppearanceStore.Load().name;
            return s.Replace("{b}", biome).Replace("{p}", string.IsNullOrEmpty(player) ? "toi" : player);
        }

        IEnumerator Chat()
        {
            if (mates.Count >= 2 && mates[0] != null && mates[1] != null)
            {
                BandMember a = mates[0].member, b = mates[1].member;
                if (a.talent > b.talent) { var t = a; a = b; b = t; }
                var options = new List<(string q, string r, bool free)>();
                foreach (var p in Pairs) if (p.a == a.talent && p.b == b.talent) options.Add((p.q, p.r, a.talent == b.talent));
                foreach (var p in Anyone) options.Add((p.q, p.r, true));
                var pick = options[UnityEngine.Random.Range(0, options.Count)];
                if (pick.free && UnityEngine.Random.value < 0.5f) { var t = a; a = b; b = t; } // n'importe qui peut commencer
                P.Say(a.name, Fill(pick.q), 4f);
                yield return new WaitForSeconds(4.3f);
                if (mates.Count >= 2) P.Say(b.name, Fill(pick.r), 4f);
            }
            else if (mates.Count == 1 && mates[0] != null)
                P.Say(mates[0].member.name, Fill(Solo[UnityEngine.Random.Range(0, Solo.Length)]), 4.5f);
        }

        // ------------------------------------------------------------------ Recruter, créer

        static readonly string[] Join =
        {
            "« Mon arc et moi, on est à toi. Je vise toujours juste… presque toujours. »",
            "« Reste derrière moi. Personne ne te touchera tant que je suis debout. »",
            "« Je viens. Quelqu'un doit bien s'occuper de tes égratignures. »",
            "« … » (Il hoche la tête. Le temps de cligner des yeux, il est déjà à côté de toi.)",
        };

        static bool Known(string name)
        {
            foreach (var m in Members) if (m.name == name) return true;
            return false;
        }

        static void Add(string name, CharacterAppearance look, bool made, int talent)
        {
            if (Members.Count >= Room) { P.Toast("La bande est complète. Une cabane de bande (ou une plus grande) donne de la place.", 4f); return; }
            look.name = name;
            var m = new BandMember { name = name, made = made, look = look, talent = talent, active = ActiveCount < MaxActive };
            S.band.Add(m);
            AudioManager.Play(Sfx.Spirit);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 30, 5f, 1f, 2f);
            ShopUI.Instance?.Close();
            P.Say(name, Join[talent] + (m.active ? "" : " (Il attend à la cabane : deux coéquipiers au plus marchent avec toi.)"), 7f);
        }

        static void ChooseTalent(string name, CharacterAppearance look, bool made)
        {
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry { label = () => $"<b>Quel talent pour {name} ?</b>\n<size=19>On ne pourra plus le changer.</size>" });
            for (int t = 0; t < Talents.Length; t++)
            {
                int talent = t;
                e.Add(new ShopUI.Entry { icon = BandArt.Talent(t), label = () => $"<b>{Talents[talent]}</b>\n<size=19>{TalentText[talent]}  Attaque combinée : {ComboNames[talent]}.</size>", onClick = () => Add(name, look, made, talent) });
            }
            ShopUI.Instance?.Open("La bande — talent", e);
        }

        static void OpenRecruit()
        {
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry { label = () => "<b>Recruter un habitant</b>\n<size=19>Il faut au moins 3 cœurs d'amitié. Pendant qu'il voyage avec toi (ou part en mission), il n'est plus au village.</size>" });
            int n = 0;
            if (Villagers.VillageManager.Instance != null)
                foreach (var v in Villagers.VillageManager.Instance.Residents)
                {
                    if (v == null || Known(v.villagerName)) continue;
                    var who = v;
                    bool ok = who.Hearts >= 3;
                    n++;
                    e.Add(new ShopUI.Entry
                    {
                        label = () => $"<b>{who.villagerName}</b> ({Villagers.Villager.JobName(who.job)})\n<size=19>Amitié {who.Hearts}/10" + (ok ? " — <color=#8fe08a>d'accord pour venir !</color>" : " — <color=#ff9a8a>pas encore assez ami</color>") + "</size>",
                        onClick = () => { if (ok) ChooseTalent(who.villagerName, who.Look, false); else P.Toast($"{who.villagerName} ne te connaît pas encore assez (3 cœurs).", 3f); },
                    });
                }
            if (n == 0) e.Add(new ShopUI.Entry { label = () => "<size=19>Aucun habitant à recruter pour l'instant.</size>" });
            e.Add(new ShopUI.Entry { label = () => "◀ Retour", onClick = Open });
            ShopUI.Instance?.Open("La bande — recruter", e);
        }

        static void Create()
        {
            if (Members.Count >= Room) { P.Toast("La bande est complète. Une cabane de bande (ou une plus grande) donne de la place.", 4f); return; }
            if (CharacterCreatorUI.Instance == null) return;
            ShopUI.Instance?.Close();
            var start = CharacterAppearance.Random();
            start.name = "";
            CharacterCreatorUI.Instance.OpenFor(start, "Crée ton coéquipier", look =>
            {
                string name = string.IsNullOrWhiteSpace(look.name) ? "Compagnon" : look.name.Trim();
                string baseName = name;
                bool taken(string s)
                {
                    if (Known(s)) return true;
                    if (Villagers.VillageManager.Instance != null) foreach (var v in Villagers.VillageManager.Instance.Residents) if (v != null && v.villagerName == s) return true;
                    return false;
                }
                for (int i = 2; taken(name); i++) name = $"{baseName} {i}";
                ChooseTalent(name, look, true);
            });
        }

        // ------------------------------------------------------------------ La cabane

        static readonly Cost[][] HutCost =
        {
            new[] { new Cost(ItemId.Planche, 20), new Cost(ItemId.Brique, 10) },
            new[] { new Cost(ItemId.Lingot, 8), new Cost(ItemId.Brique, 20) },
        };
        static readonly int[] HutCoins = { 400, 1200 };

        static void UpgradeHut()
        {
            int lv = S.bandHut;
            if (lv >= 2) return;
            if (P.Inv == null || !P.Inv.CanAfford(HutCost[lv]) || P.Inv.Coins < HutCoins[lv]) { P.Toast($"Il faut {CostText(HutCost[lv])} et {HutCoins[lv]} pièces.", 3.5f); return; }
            P.Inv.Pay(HutCost[lv]);
            P.Inv.SpendCoins(HutCoins[lv]);
            S.bandHut++;
            AudioManager.Play(Sfx.Build);
            P.Toast($"La cabane de bande passe au niveau {S.bandHut + 1} : {Room} places, {MissionSlots} missions à la fois.", 4f);
            Open();
        }

        // ------------------------------------------------------------------ Les fenêtres

        static string CostText(Cost[] cost) => string.Join(" + ", Array.ConvertAll(cost, c => $"{c.amount} {ItemDatabase.Name(c.item)}"));

        static string State(BandMember m) => m.mission >= 0 ? $"en mission ({BiomeMap.Names[Mathf.Clamp(m.mission, 0, 7)].ToLower()}), retour le jour {m.missionBack}"
            : m.active ? "avec toi" : HasHut ? "à la cabane" : "au repos";

        /// <summary>La fenêtre de la bande.</summary>
        public static void Open()
        {
            if (S == null || ShopUI.Instance == null) return;
            if (Client) { P.Toast("En coop, la bande reste chez celui qui a ouvert la partie.", 3f); return; }
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry
            {
                icon = BandArt.Hut(),
                label = () => $"<b>La bande : {Members.Count}/{Room}</b>  ·  avec toi : {ActiveCount}/{MaxActive}  ·  attaque combinée : {Mathf.RoundToInt(Charge)} %\n<size=19>"
                    + (HasHut ? $"Cabane niveau {S.bandHut + 1} : ceux qui y restent s'entraînent chaque nuit. Missions : {OnMission}/{MissionSlots}."
                              : "Construis une Cabane de bande (catégorie Village) : plus de place, l'entraînement et les missions.") + "</size>",
            });
            foreach (var member in Members)
            {
                var m = member;
                e.Add(new ShopUI.Entry
                {
                    icon = BandArt.Talent(m.talent),
                    label = () => $"<b>{m.name}</b> — {Talents[m.talent]}, niveau {m.level}  ·  {State(m)}\n<size=19>Arme {m.weapon}/3 · Armure {m.armor}/3 · Porte-bonheur {m.charm}/3 · Quête : {QuestText(m)}</size>",
                    onClick = () => OpenMember(m),
                });
            }
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("habitant"), label = () => "<b>＋ Recruter un habitant</b>\n<size=19>Un villageois devenu ton ami (3 cœurs).</size>", onClick = OpenRecruit });
            e.Add(new ShopUI.Entry { icon = UIArt.Icon("perso"), label = () => "<b>＋ Créer un coéquipier</b>\n<size=19>Son visage, sa tenue, son prénom, puis son talent.</size>", onClick = Create });
            if (HasHut && S.bandHut < 2)
            {
                int lv = S.bandHut;
                e.Add(new ShopUI.Entry { icon = BandArt.Pennant(lv), label = () => $"<b>Agrandir la cabane (niveau {lv + 2})</b>\n<size=19>{CostText(HutCost[lv])} + {HutCoins[lv]} pièces : {4 + 2 * (lv + 1)} places, {lv + 2} missions à la fois.</size>", onClick = UpgradeHut });
            }
            e.Add(new ShopUI.Entry { icon = BandArt.Talent(3), label = () => BandRival.Status });
            ShopUI.Instance.Open("La bande", e);
        }

        static string confirm;

        static void OpenMember(BandMember m)
        {
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry
            {
                icon = BandArt.Talent(m.talent),
                label = () => $"<b>{m.name}</b> — {Talents[m.talent]}, niveau {m.level} ({m.xp}/{Need(m.level)} exp.)\n<size=19>{TalentText[m.talent]} Vie {MaxHp(m)} · force {Power(m)} · {State(m)}{(m.made ? "" : " · habitant du village")}</size>",
            });
            if (m.mission < 0)
                e.Add(new ShopUI.Entry
                {
                    label = () => m.active ? "<b>Laisser se reposer</b>" : "<b>Emmener avec moi</b>",
                    onClick = () =>
                    {
                        if (!m.active && ActiveCount >= MaxActive) { P.Toast("Deux coéquipiers au plus marchent avec toi. Laisse d'abord quelqu'un se reposer.", 3.5f); return; }
                        m.active = !m.active;
                        AudioManager.Play(Sfx.Click);
                        OpenMember(m);
                    },
                });
            if (m.quest == 1)
                e.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("quete"),
                    label = () => $"<b>Donner {GiftWhat[m.talent]}</b>\n<size=19>{CostText(QuestGift[m.talent])}</size>",
                    onClick = () =>
                    {
                        var cost = QuestGift[m.talent];
                        if (P.Inv == null || !P.Inv.Pay(cost)) { P.Toast("Il manque : " + P.Inv?.MissingText(cost), 3f); return; }
                        ShopUI.Instance?.Close();
                        QuestStep(m);
                    },
                });
            else e.Add(new ShopUI.Entry { icon = MapArt.Icon("quete"), label = () => $"<b>Sa quête</b>\n<size=19>{QuestText(m)}</size>" });
            for (int s = 0; s < 3; s++)
            {
                int slot = s;
                e.Add(new ShopUI.Entry
                {
                    label = () =>
                    {
                        int lv = GearLevel(m, slot);
                        return lv >= 3 ? $"<b>{GearNames[slot]} 3/3</b>\n<size=19>Au maximum ({GearGives[slot]}).</size>"
                            : $"<b>Améliorer : {GearNames[slot].ToLower()} {lv} → {lv + 1}</b>\n<size=19>{CostText(GearCost[slot][lv])} — {GearGives[slot]}</size>";
                    },
                    onClick = () => Upgrade(m, slot),
                });
            }
            if (m.mission < 0)
                e.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("zone"),
                    label = () => HasHut ? $"<b>Envoyer en mission</b>\n<size=19>Places : {OnMission}/{MissionSlots}. Il rapporte des objets et des pièces.</size>" : "<b>Missions</b>\n<size=19>Il faut une cabane de bande.</size>",
                    onClick = () => { if (HasHut) OpenMissions(m); else P.Toast("Il faut d'abord construire une cabane de bande.", 3f); },
                });
            e.Add(new ShopUI.Entry
            {
                label = () => confirm == m.name ? $"<color=#ff9a8a><b>Vraiment renvoyer {m.name} ?</b> (cliquer encore)</color>" : "Quitter la bande",
                onClick = () =>
                {
                    if (confirm != m.name) { confirm = m.name; OpenMember(m); return; }
                    confirm = null;
                    S.band.Remove(m);
                    P.Say(m.name, m.made ? "« Je reprends la route. Si tu as besoin de moi, tu sais où me trouver. »" : "« Je rentre au village. C'était une belle aventure ! »", 5f);
                    Open();
                },
            });
            e.Add(new ShopUI.Entry { label = () => "◀ Retour", onClick = () => { confirm = null; Open(); } });
            ShopUI.Instance?.Open("La bande — " + m.name, e);
        }

        static void OpenMissions(BandMember m)
        {
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry { label = () => $"<b>Où envoyer {m.name} ?</b>\n<size=19>Plus c'est loin, plus c'est long et dangereux, mais plus ça rapporte. Il n'est pas avec toi pendant ce temps.</size>" });
            for (int b = 0; b < 8; b++)
            {
                int biome = b;
                e.Add(new ShopUI.Entry
                {
                    label = () => $"<b>{BiomeMap.Names[biome]}</b> — {MissionDays(biome)} jour(s), réussite {Mathf.RoundToInt(MissionChance(m, biome) * 100f)} %\n<size=19>"
                        + string.Join(", ", Array.ConvertAll(MissionLoot[biome], l => $"{l.n * MissionDays(biome)} {ItemDatabase.Name(l.id)}")) + $" et {40 * (biome + 1) * MissionDays(biome)} pièces</size>",
                    onClick = () => Send(m, biome),
                });
            }
            e.Add(new ShopUI.Entry { label = () => "◀ Retour", onClick = () => OpenMember(m) });
            ShopUI.Instance?.Open("La bande — mission", e);
        }
    }

    /// <summary>La cabane de bande : on y ouvre la fenêtre de la bande. Un fanion par amélioration.</summary>
    public class BandHut : MonoBehaviour, IInteractable
    {
        int shown = -1;
        readonly List<GameObject> flags = new List<GameObject>();

        void Update()
        {
            int lv = P.S != null ? P.S.bandHut : 0;
            if (lv == shown) return;
            shown = lv;
            foreach (var f in flags) if (f != null) Destroy(f);
            flags.Clear();
            var pb = GetComponent<PlacedBuilding>();
            Vector2 at = pb != null ? new Vector2(pb.origin.x, pb.origin.y) : (Vector2)transform.position;
            for (int i = 0; i < lv; i++)
                flags.Add(P.Game.CreateSprite("Fanion", BandArt.Pennant(i), at + new Vector2(0.3f + i * 0.5f, -0.2f), transform).gameObject);
        }

        public string Hint(PlayerInteractor p) => $"Cabane de bande (niveau {(P.S != null ? P.S.bandHut + 1 : 1)}) : la bande";
        public bool Interact(PlayerInteractor p) { Band.Open(); return true; }
    }
}
