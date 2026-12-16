using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Le carnet de collection : 8 poissons (notés quand on les pêche) et 12 objets anciens
    /// (en creusant, dans les coffres et les donjons). On les expose au musée pour des récompenses.
    /// </summary>
    public static class Collection
    {
        public const int FishCount = 8;

        static readonly (string name, string note)[] Items =
        {
            ("Ablette d'argent", "Commune, vive comme l'éclair."),
            ("Carpe brune", "Elle aime le fond vaseux."),
            ("Truite du torrent", "On la pêche surtout le matin."),
            ("Poisson-feuille", "Il flotte comme une feuille d'automne."),
            ("Anguille de nuit", "Elle ne sort que dans le noir."),
            ("Poisson de givre", "Ses écailles sont froides, même en été."),
            ("Poisson-pluie", "Il ne mord que sous la pluie."),
            ("Koï doré", "On dit qu'il porte chance pour sept ans."),

            ("Vieille pièce trouée", "Monnaie du village, avant la tempête."),
            ("Peigne de nacre", "Il a appartenu à la fille du premier chef."),
            ("Clochette fêlée", "Elle éloignait les yokai."),
            ("Bol recollé à l'or", "Cassé puis réparé : plus beau qu'avant."),
            ("Dé en os", "Quelqu'un trichait : il tombe toujours sur six."),
            ("Petite statue de renard", "Elle ressemble beaucoup à Kurama…"),
            ("Pinceau du scribe", "L'encre est encore noire."),
            ("Masque fendu", "Porté à la dernière grande fête."),
            ("Lampe du mineur", "Trouvée dans la mine abandonnée."),
            ("Perle du temple", "Trouvée dans le temple englouti."),
            ("Cœur de l'armure", "Trouvé dans la tour des yokai."),
            ("Trésor du fondateur", "Au bout de la carte au trésor."),
        };

        public static int Count => Items.Length;
        public static string Name(int i) => Items[i].name;
        public static string Note(int i) => Items[i].note;
        public static int DungeonRelic(int dungeon) => 16 + dungeon;
        public const int TreasureRelic = 19;

        public static bool Known(int i) => P.S.found.Contains(i) || P.S.museum.Contains(i);

        /// <summary>Note une découverte. Renvoie vrai si elle est nouvelle.</summary>
        public static bool Find(int i, bool announce = true)
        {
            if (Known(i)) return false;
            P.S.found.Add(i);
            Skills.AddXp(5);
            if (announce) P.Toast($"Nouvelle découverte : {Name(i)} ! (à exposer au musée)", 4f);
            return true;
        }

        /// <summary>Un poisson pêché : lequel est-ce ?</summary>
        public static string NoteFish(ItemId caught)
        {
            int i;
            if (caught == ItemId.Koi) i = 7;
            else
            {
                var options = new List<int> { 0, 1 };
                float h = LifeManager.Hour;
                if (h < 11f) options.Add(2);
                if (LifeManager.CurrentSeason == Season.Automne) options.Add(3);
                if (h >= 20f || h < 6f) options.Add(4);
                if (LifeManager.CurrentSeason == Season.Hiver) options.Add(5);
                if (LifeManager.Raining) options.Add(6);
                i = options[Random.Range(0, options.Count)];
            }
            return Find(i, false) ? Name(i) + " — une nouvelle espèce !" : Name(i);
        }

        /// <summary>Un objet ancien au hasard, pas encore trouvé (-1 = tous trouvés).</summary>
        public static int RandomRelic()
        {
            var left = new List<int>();
            for (int i = FishCount; i < DungeonRelic(0); i++) if (!Known(i)) left.Add(i);
            return left.Count > 0 ? left[Random.Range(0, left.Count)] : -1;
        }

        static readonly (int need, string text)[] Rewards =
        {
            (4, "50 pièces et 2 cristaux d'esprit"), (8, "120 pièces et 5 lingots"), (14, "250 pièces et 5 cristaux d'esprit"), (20, "600 pièces, et tout le village est fier de toi"),
        };

        public static string NextReward => P.S.museumRewards < Rewards.Length
            ? $"Prochaine récompense à {Rewards[P.S.museumRewards].need} objets exposés : {Rewards[P.S.museumRewards].text}" : "Le musée est complet. Bravo !";

        /// <summary>Au musée : on expose tout ce qu'on a trouvé.</summary>
        public static bool Expose()
        {
            var s = P.S;
            if (s.found.Count == 0)
            {
                P.Say("Musée", $"{s.museum.Count}/{Count} objets exposés. {NextReward}.\nPêche et creuse la terre retournée pour trouver de nouvelles pièces.", 7f);
                return true;
            }
            int n = s.found.Count;
            var names = new List<string>();
            foreach (int i in s.found) { names.Add(Name(i)); if (!s.museum.Contains(i)) s.museum.Add(i); }
            s.found.Clear();
            P.Inv.AddCoins(10 * n);
            AudioManager.Play(Sfx.Coin);
            string text = $"Tu exposes : {string.Join(", ", names)}. (+{10 * n} pièces)\n";
            while (s.museumRewards < Rewards.Length && s.museum.Count >= Rewards[s.museumRewards].need)
            {
                int r = s.museumRewards++;
                P.Inv.AddCoins(new[] { 50, 120, 250, 600 }[r]);
                if (r == 0) P.Give(ItemId.Cristal, 2);
                if (r == 1) P.Give(ItemId.Lingot, 5);
                if (r == 2) P.Give(ItemId.Cristal, 5);
                if (r == 3) { Villagers.VillageManager.Instance?.BefriendAll(20); RimuruNpc.AddFriendship(20); }
                text += $"Récompense : {Rewards[r].text} !\n";
            }
            P.Say("Musée", text + $"{s.museum.Count}/{Count} exposés.", 8f);
            return true;
        }
    }

    /// <summary>
    /// Ce qui se cache sur la carte du village :
    /// - chaque matin, 4 tas de terre retournée à creuser ;
    /// - la carte au trésor : on la trouve dans un livre ou dans un coffre scellé (Vault), et chaque indice mène au suivant.
    /// </summary>
    public class Treasure : MonoBehaviour
    {
        static readonly (Vector2 pos, string clue)[] Steps =
        {
            (new Vector2(-31f, -20.5f), "« Là où dort un vieux temple, au milieu des bois du sud-ouest, compte quelques pas au nord-est de son toit et creuse. »"),
            (new Vector2(21f, -4.5f), "« Va vers l'eau où sautent les poissons dorés. Passe l'étang, continue à l'est, sans quitter sa rive du regard. »"),
            (new Vector2(-28f, 18f), "« Deux tombes veillent au nord-ouest. Entre elles et le soleil de midi, la terre est meuble. »"),
            (new Vector2(0.5f, 31f), "« Monte au temple de la montagne, tout au nord. Au pied de ses marches, un peu à l'ouest, le fondateur a laissé son trésor. »"),
        };

        public static string Clue => !P.S.mapFound ? null : P.S.treasureStep >= Steps.Length ? null : Steps[P.S.treasureStep].clue;
        /// <summary>Où creuser (gardé secret : la carte du monde ne montre qu'une grande zone).</summary>
        public static Vector2? StepArea => Clue != null ? (Vector2?)(Steps[P.S.treasureStep].pos + new Vector2(2f, -1.5f)) : null;

        Transform root;
        int shownDay = -1, shownStep = -2;

        static Treasure instance;
        void Awake() => instance = this;

        /// <summary>Après un chargement ou une nouvelle partie : tout est reposé.</summary>
        public static void Refresh() { if (instance != null) { instance.shownDay = -1; instance.shownStep = -2; } }

        void Update()
        {
            if (!P.Started || Network.NetSession.IsClientOnly) return;
            int step = P.S.mapFound ? P.S.treasureStep : -1;
            if (shownDay == LifeManager.Day && shownStep == step) return;
            shownDay = LifeManager.Day;
            shownStep = step;
            Rebuild();
        }

        void Rebuild()
        {
            if (root != null) { root.gameObject.SetActive(false); Destroy(root.gameObject); } // coupé tout de suite : ses zones ne doivent pas gêner les nouvelles
            root = new GameObject("Trésors").transform;
            root.SetParent(transform, false);

            // La terre retournée du jour : les mêmes endroits toute la journée
            var rnd = new System.Random(LifeManager.Day * 7919 + 13);
            for (int i = 0, made = 0; i < 60 && made < 4; i++)
            {
                var pos = new Vector2(rnd.Next(-35, 36) + 0.5f, rnd.Next(-35, 36) + 0.5f);
                if (pos.magnitude < 9f) continue;
                made++;
                int bit = 1 << made;
                if (P.S.digDay == LifeManager.Day && (P.S.digMask & bit) != 0) continue;
                if (Physics2D.OverlapCircle(pos + new Vector2(0f, 0.3f), 0.5f) != null) continue;
                Dig(pos, "Creuser la terre retournée", () =>
                {
                    if (P.S.digDay != LifeManager.Day) { P.S.digDay = LifeManager.Day; P.S.digMask = 0; }
                    P.S.digMask |= bit;
                    Loot();
                });
            }

            if (Clue != null) Dig(Steps[P.S.treasureStep].pos, "Creuser ici (l'indice parle de cet endroit !)", NextStep);
        }

        void Dig(Vector2 pos, string hint, System.Action found)
        {
            var sr = P.Game.CreateSprite("Terre retournée", PlusArt.Dirt(), pos, root, -55);
            P.Prop(sr.gameObject, p => hint, p =>
            {
                AudioManager.Play(Sfx.Plant);
                Destroy(sr.gameObject);
                found();
                return true;
            }, 0.6f);
        }

        static void Loot()
        {
            Skills.AddXp(3);
            int relic = Random.value < 0.45f ? Collection.RandomRelic() : -1;
            if (relic >= 0) { Collection.Find(relic, false); P.Say("Trouvé !", $"{Collection.Name(relic)} : {Collection.Note(relic)}\nExpose-le au musée (Construire → Village).", 6f); return; }
            float r = Random.value;
            if (r < 0.4f) { int c = Random.Range(8, 21); P.Inv.AddCoins(c); P.Toast($"Une bourse oubliée : +{c} pièces"); }
            else if (r < 0.65f) { P.Give(ItemId.GraineLune, 2); P.Toast("+2 Graines de fleur de lune"); }
            else if (r < 0.9f) { P.Give(ItemId.Minerai, 1); P.Toast("+1 Minerai de fer"); }
            else { P.Give(ItemId.Cristal, 1); P.Toast("+1 Cristal d'esprit !"); }
        }

        /// <summary>La carte au trésor (dans un livre, ou au fond d'un coffre).</summary>
        public static void FindMap(string how)
        {
            if (P.S.mapFound) return;
            P.S.mapFound = true;
            AudioManager.Play(Sfx.Spirit);
            P.Say("Une carte au trésor !", $"{how} C'est la carte du fondateur du village !\nPremier indice : {Steps[0].clue} (à relire dans le Journal)", 11f);
        }

        static void NextStep()
        {
            int s = ++P.S.treasureStep;
            AudioManager.Play(Sfx.Spirit);
            Skills.AddXp(10);
            if (s < Steps.Length)
            {
                P.Inv.AddCoins(20);
                P.Say("Une boîte en fer !", $"Dedans, 20 pièces et un nouvel indice :\n{Steps[s].clue}", 10f);
                return;
            }
            P.Inv.AddCoins(300);
            P.Give(ItemId.Cristal, 5);
            P.Give(ItemId.Lingot, 5);
            Collection.Find(Collection.TreasureRelic, false);
            P.Say("LE TRÉSOR DU FONDATEUR !", "300 pièces, 5 cristaux, 5 lingots… et une lettre : « Si tu lis ceci, c'est que le village a encore quelqu'un qui l'aime. Prends soin de lui. »", 12f);
        }
    }

    /// <summary>Le musée : exposer ses découvertes.</summary>
    public class Museum : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => P.S.found.Count > 0 ? $"Musée : exposer tes {P.S.found.Count} découverte(s)" : $"Musée ({P.S.museum.Count}/{Collection.Count})";
        public bool Interact(PlayerInteractor p) => Collection.Expose();
    }
}
