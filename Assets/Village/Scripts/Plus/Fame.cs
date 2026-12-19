using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// La renommée :
    /// - idée 67 : une réputation dans chaque biome (quêtes de l'habitant, yokai vaincus, trésors, donjon) ;
    /// - idée 68 : les lettres des habitants lointains (arrivent dans la boîte aux lettres du village) ;
    /// - idée 69 : des titres à gagner, et à afficher au-dessus de sa tête.
    /// Sauvegarde : biomeRep, farMail, farMailDay, titlesWon, titleOn.
    /// </summary>
    public class Fame : MonoBehaviour
    {
        static Fame instance;
        static PlusState S => P.S;

        // ------------------------------------------------------------------ 67. La réputation

        /// <summary>L'habitant de chaque biome (même ordre que les biomes).</summary>
        public static readonly string[] BiomeGivers = { "minato", "kaede", "yukio", "kinoko", "numa", "rei", "sunao", "enji" };
        public static readonly int[] Steps = { 0, 15, 40, 80, 150 };
        public static readonly string[] Ranks = { "Inconnu", "Voyageur", "Ami", "Héros", "Légende" };
        /// <summary>Un petit cadeau du biome, dans les lettres.</summary>
        static readonly ItemId[] Gifts = { ItemId.Perle, ItemId.Planche, ItemId.GlaceEternelle, ItemId.GraineLune, ItemId.FleurDeLune, ItemId.Cristal, ItemId.MineraiOr, ItemId.PierreFeu };

        public static int Rep(int b) => b >= 0 && b < 8 && S.biomeRep != null ? S.biomeRep[b] : 0;
        public static int Rank(int b) { int r = 0; for (int i = 0; i < Steps.Length; i++) if (Rep(b) >= Steps[i]) r = i; return r; }
        public static string Who(int b) => Realms.SideQuests.NameOf(BiomeGivers[b]) ?? "Quelqu'un";

        /// <summary>Gagne de la renommée dans un biome.</summary>
        public static void Gain(int b, int amount)
        {
            if (b < 0 || b >= 8 || amount <= 0 || S.biomeRep == null) return;
            int before = Rank(b);
            S.biomeRep[b] = Mathf.Min(9999, S.biomeRep[b] + amount);
            int after = Rank(b);
            if (after <= before) return;
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"{Decor.BiomeMap.Names[b]} : tu es maintenant « {Ranks[after]} » ! {Who(b)} t'écrira bientôt.", 5f);
            Post(b * 100 + after); // une lettre avec un cadeau
        }

        /// <summary>Le biome où se trouve le joueur (-1 au village ou ailleurs).</summary>
        static int HereBiome => P.Outside ? (int)Decor.Biomes.Here : -1;

        public static void QuestDone(string giver)
        {
            int b = Array.IndexOf(BiomeGivers, giver);
            if (b >= 0) Gain(b, 25);
        }

        void OnEnable() => Yokai.Vanishing += OnYokai;
        void OnDisable() => Yokai.Vanishing -= OnYokai;
        static void OnYokai(Yokai y, bool defeated) { if (defeated && P.Started) Gain(HereBiome, 1); }

        // ------------------------------------------------------------------ 68. Les lettres des habitants lointains

        static readonly string[][] Letters =
        {
            new[] { "« Les mouettes ont volé une chaussette. Une seule. Elles préparent quelque chose. Je te tiens au courant. »", "« J'ai trouvé une perle dans une huître. Je l'ai gardée deux jours, puis j'ai pensé à toi. »", "« La mer était plate comme une assiette ce matin. Viens la voir avant qu'elle change d'avis. »" },
            new[] { "« Une feuille est entrée dans ma maison par la cheminée. Elle avait l'air pressée. Je t'en envoie une autre, plus calme. »", "« J'ai balayé jusqu'au ruisseau, puis le vent a tout remis. On recommence demain, le vent et moi. »", "« Les érables ont rougi plus tôt cette année. Ils doivent savoir que tu viens. »" },
            new[] { "« Mon bonhomme de neige te salue. Il ne peut pas écrire, il n'a pas de bras. Enfin, il a deux branches. »", "« Il a neigé toute la nuit. J'ai creusé jusqu'à ma porte. Elle était derrière moi. »", "« Si tu passes, mets une écharpe. Et une deuxième par-dessus. Je te ferai du thé brûlant. »" },
            new[] { "« Un champignon a poussé sur mon chapeau. Je ne sais pas si je dois l'enlever, il a l'air bien. »", "« Les champignons ont chanté cette nuit. Doucement. Je crois qu'ils parlaient de toi. »", "« J'ai rebondi si haut que j'ai vu ton village ! Enfin, je crois. C'était peut-être un nuage. »" },
            new[] { "« Les grenouilles ont élu une reine. Elle ne fait rien de la journée. C'est une très bonne reine. »", "« La vase m'a pris une botte. Je la lui ai laissée, elle avait l'air d'y tenir. »", "« Il a plu trois jours. Le marais est content. Moi aussi, un peu moins. »" },
            new[] { "« J'ai trouvé une porte dans le temple ! Elle menait à un mur. Mais c'était un très joli mur. »", "« Un singe m'a volé ma carte. Je crois qu'il cherche le temple, lui aussi. On fait équipe maintenant. »", "« Les fleurs de la jungle m'ont regardée toute la nuit. Je leur ai lu une histoire. »" },
            new[] { "« J'ai vendu un tapis à un chameau. Il ne m'a pas payée, mais il est revenu avec un ami. »", "« Le sable a avalé ma tente. Je l'ai retrouvée trois dunes plus loin, avec un scarabée dedans. »", "« Il fait si chaud que mon thé bout tout seul. Je fais des économies de bois. »" },
            new[] { "« Grand-mère a ronflé toute la nuit. La forge, je veux dire. Elle te dit bonjour. »", "« J'ai forgé une cuillère. Elle est un peu lourde : dix kilos. Mais elle ne pliera jamais. »", "« La cendre est tombée comme de la neige grise. C'est joli, mais ça ne fond pas. »" },
        };

        static readonly string[] RankLetters =
        {
            "", "« Les gens d'ici commencent à parler de toi. En bien ! Voilà un petit quelque chose. »",
            "« Ici, on te considère comme un ami. C'est rare. Garde ce cadeau, et reviens nous voir. »",
            "« On raconte tes exploits le soir, autour du feu. Les enfants jouent à être toi. Prends ceci, tu le mérites. »",
            "« Ton nom est devenu une légende, ici. On le gravera sur une pierre. Voici notre plus beau trésor. »",
        };

        static void Post(int code)
        {
            if (S.farMail.Count >= 8) S.farMail.RemoveAt(0);
            S.farMail.Add(code);
        }

        /// <summary>Du courrier des habitants lointains attend dans la boîte.</summary>
        public static bool HasFarMail => P.Started && S.farMail != null && S.farMail.Count > 0;

        static List<int> MetGivers()
        {
            var list = new List<int>();
            for (int b = 0; b < 8; b++) if (Realms.SideQuests.Met(BiomeGivers[b])) list.Add(b);
            return list;
        }

        /// <summary>Lit la plus vieille lettre lointaine.</summary>
        public static void ReadFarMail()
        {
            if (!HasFarMail) return;
            int code = S.farMail[0];
            S.farMail.RemoveAt(0);
            int b = Mathf.Clamp(code / 100, 0, 7), k = code % 100;
            var gift = Gifts[b];
            string text, got;
            if (k >= 1 && k <= 4)
            {
                int coins = 40 * k, n = 2 * k;
                P.Inv.AddCoins(coins);
                P.Give(gift, n);
                if (k == 4) P.Give(ItemId.Diamant, 1);
                text = RankLetters[k];
                got = $"+{coins} pièces, +{n} {ItemDatabase.Name(gift)}{(k == 4 ? ", +1 diamant" : "")}";
            }
            else
            {
                P.Give(gift, 1);
                text = Letters[b][Mathf.Clamp(k - 10, 0, 2)];
                got = $"+1 {ItemDatabase.Name(gift)}";
                Gain(b, 2);
            }
            AudioManager.Play(Sfx.Pickup);
            P.Say($"Lettre de {Who(b)} ({Decor.BiomeMap.Names[b].ToLower()})", $"{text}\n({got}){(HasFarMail ? "\nIl reste du courrier dans la boîte." : "")}", 9f);
        }

        /// <summary>Tous les deux jours, un habitant lointain qu'on connaît écrit une lettre.</summary>
        void OnNewDay(int day)
        {
            if (!P.Started || LifeManager.Day < S.farMailDay + 2) return;
            var met = MetGivers();
            if (met.Count == 0) return;
            S.farMailDay = LifeManager.Day;
            int b = met[UnityEngine.Random.Range(0, met.Count)];
            Post(b * 100 + 10 + UnityEngine.Random.Range(0, 3));
        }

        // ------------------------------------------------------------------ 69. Les titres

        public class Title
        {
            public string name, how;
            public Func<bool> won;
        }

        static int LandsFound { get { int n = 0; for (int i = 0; i < BigMap.Lands.Length; i++) if ((S.landsSeen & (1 << i)) != 0) n++; return n; } }
        static int RanksAtLeast(int r) { int n = 0; for (int b = 0; b < 8; b++) if (Rank(b) >= r) n++; return n; }
        static bool StoryDone { get { var (done, total) = StoryManager.QuestCount; return total > 0 && done >= total; } }
        static int Bits(int v) { int n = 0; for (int i = 0; i < 31; i++) if ((v & (1 << i)) != 0) n++; return n; }

        /// <summary>Toujours ajouter à la fin : la sauvegarde garde le numéro de chaque titre.</summary>
        public static readonly Title[] Titles =
        {
            new Title { name = "Nouveau venu", how = "arriver au village", won = () => true },
            new Title { name = "Explorateur", how = "découvrir les 16 lieux", won = () => LandsFound >= 16 },
            new Title { name = "Cartographe", how = "découvrir les trois quarts de la carte", won = () => Fog.Percent >= 75 },
            new Title { name = "Voyageur des huit terres", how = "être « Voyageur » dans les huit biomes", won = () => RanksAtLeast(1) >= 8 },
            new Title { name = "Ami des huit terres", how = "être « Ami » dans les huit biomes", won = () => RanksAtLeast(2) >= 8 },
            new Title { name = "Héros local", how = "être « Héros » dans un biome", won = () => RanksAtLeast(3) >= 1 },
            new Title { name = "Légende vivante", how = "être « Légende » dans les huit biomes", won = () => RanksAtLeast(4) >= 8 },
            new Title { name = "Chasseur de grands yokai", how = "réussir les huit donjons des biomes", won = () => Zones.BiomeDoneCount >= 8 },
            new Title { name = "Veilleur", how = "finir une quête de la nuit", won = () => S.nightQuestsDone >= 1 },
            new Title { name = "Gardien de la nuit", how = "finir dix quêtes de la nuit", won = () => S.nightQuestsDone >= 10 },
            new Title { name = "Rêveur", how = "revivre un souvenir du village", won = () => S.memoriesSeen != 0 },
            new Title { name = "Mémoire du village", how = "revivre tous les souvenirs", won = () => Bits(S.memoriesSeen) >= Memories.Count },
            new Title { name = "Héros du village", how = "finir la grande histoire", won = () => StoryDone },
            new Title { name = "Renard de retour", how = "commencer une Nouvelle partie +", won = () => S.ngPlus >= 1 },
            new Title { name = "Esprit éternel", how = "commencer trois Nouvelles parties +", won = () => S.ngPlus >= 3 },
            new Title { name = "Ami de tous", how = "finir 20 quêtes des voyageurs", won = () => Realms.SideQuests.DoneCount >= 20 },
            new Title { name = "Campeur", how = "poser son campement", won = () => S.campSet },
            new Title { name = "Marin", how = "naviguer avec la barque", won = () => S.boatX != 0f || S.boatY != 0f },
            new Title { name = "Plein aux as", how = "avoir 5000 pièces sur soi", won = () => P.Inv != null && P.Inv.Coins >= 5000 },
            new Title { name = "Arpenteur", how = "explorer un biome à 100 %", won = () => Explore.FullCount >= 1 },
            new Title { name = "Arpenteur des huit terres", how = "explorer les huit biomes à 100 %", won = () => Explore.FullCount >= 8 },
            new Title { name = "Chasseur de trésors", how = "déterrer cinq trésors des bouteilles", won = () => S.hideoutsDug >= 5 },
            new Title { name = "Œil de lynx", how = "trouver les quatre passages des cascades", won = () => Bits(S.fallsFound) >= 4 },
            new Title { name = "Lecteur de pierres", how = "lire les douze stèles de l'ancien monde", won = () => Landmarks.ReadCount >= Landmarks.SteleCount },
            new Title { name = "Maître des blocs", how = "réussir les quatre temples à énigmes", won = () => Zones.TemplesDoneCount >= 4 },
        };

        public static bool Won(int i) => i >= 0 && i < 31 && (S.titlesWon & (1 << i)) != 0;
        public static int WonCount { get { int n = 0; for (int i = 0; i < Titles.Length; i++) if (Won(i)) n++; return n; } }
        public static string Worn => S.titleOn > 0 && S.titleOn <= Titles.Length && Won(S.titleOn - 1) ? Titles[S.titleOn - 1].name : null;

        /// <summary>Porter ce titre (ou l'enlever s'il est déjà porté).</summary>
        public static void Wear(int i)
        {
            if (!Won(i)) return;
            S.titleOn = S.titleOn == i + 1 ? 0 : i + 1;
            AudioManager.Play(Sfx.Click);
            P.Toast(S.titleOn == 0 ? "Plus de titre au-dessus de ta tête." : $"Tu portes le titre « {Titles[i].name} ».");
        }

        float nextCheck;
        bool hooked;
        TextMesh tag;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            if (!hooked && Farming.DayNightCycle.Instance != null) { Farming.DayNightCycle.Instance.NewDay += OnNewDay; hooked = true; }
            if (!P.Started || P.Player == null) { if (tag != null) tag.gameObject.SetActive(false); return; }
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 3f;
                CheckTitles();
            }
            ShowTag();
        }

        static void CheckTitles()
        {
            var fresh = new List<string>();
            for (int i = 0; i < Titles.Length && i < 31; i++)
            {
                if (Won(i) || !Titles[i].won()) continue;
                S.titlesWon |= 1 << i;
                if (i > 0) fresh.Add(Titles[i].name);
            }
            if (fresh.Count == 0) return;
            AudioManager.Play(Sfx.Spirit);
            P.Toast(fresh.Count == 1 ? $"Nouveau titre : « {fresh[0]} » ! (Journal → Renommée)" : $"{fresh.Count} nouveaux titres ! (Journal → Renommée)", 5f);
        }

        /// <summary>Le titre porté, en petites lettres dorées au-dessus de la tête.</summary>
        void ShowTag()
        {
            string worn = Worn;
            if (tag == null)
            {
                var go = new GameObject("Titre");
                go.transform.SetParent(P.Player.transform, false);
                go.transform.localPosition = new Vector3(0f, 1.75f, 0f);
                tag = go.AddComponent<TextMesh>();
                tag.font = UIFactory.Font;
                tag.fontSize = 48;
                tag.characterSize = 0.045f;
                tag.anchor = TextAnchor.MiddleCenter;
                tag.alignment = TextAlignment.Center;
                tag.color = new Color(1f, 0.85f, 0.45f);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = UIFactory.Font.material;
                mr.sortingOrder = 460;
            }
            bool show = worn != null && !VillageGame.UIBlocking;
            if (tag.gameObject.activeSelf != show) tag.gameObject.SetActive(show);
            if (show && tag.text != worn) tag.text = worn;
        }
    }
}
