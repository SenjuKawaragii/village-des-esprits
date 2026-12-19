using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;
using Village.Life;

namespace Village.Plus
{
    /// <summary>
    /// Les messages en bouteille (idée 15) : chaque jour, une bouteille s'échoue au bord de l'eau, sur la plage de la côte
    /// (seulement si aucun trésor n'attend déjà). Le message indique une cachette dans un biome (BiomeMap.Hideouts) :
    /// la direction et la distance depuis le grand lieu du biome, et une zone sur la carte (M). On y creuse à la main.
    /// La sauvegarde garde le jour de la dernière bouteille (bottleDay) et la cachette en cours (hideout, -1 = aucune).
    /// </summary>
    public class Bottles : MonoBehaviour
    {
        static Bottles instance;
        static PlusState S => P.S;

        SpriteRenderer bottle, mark;
        int bottleShown = -1, markShown = -1;
        Vector2 bottleAt;
        int toastDay = -1;
        float next;

        static int spotDay = int.MinValue;
        static Vector2? spot;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>Nouvelle partie ou chargement : la bouteille et la marque se refont.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.Drop(ref instance.bottle);
            instance.Drop(ref instance.mark);
            instance.bottleShown = instance.markShown = -1;
            instance.toastDay = -1;
        }

        void Drop(ref SpriteRenderer sr)
        {
            if (sr != null) Destroy(sr.gameObject);
            sr = null;
        }

        /// <summary>Où l'on doit chercher (une grande zone, pas l'endroit exact), pour la carte.</summary>
        public static Vector2? Area
        {
            get
            {
                if (S == null || S.hideout < 0 || S.hideout >= BiomeMap.Hideouts.Length) return null;
                float a = S.hideout * 2.4f;
                return BiomeMap.Hideouts[S.hideout] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3f;
            }
        }

        /// <summary>La bouteille du jour : au bord de l'eau, sur la plage de la côte (toujours au même endroit pour un même jour).</summary>
        static Vector2? Spot(int day)
        {
            if (spotDay == day) return spot;
            var rnd = new System.Random(day * 7919 + 17);
            Vector2? found = null;
            for (int t = 0; t < 40 && found == null; t++)
            {
                float y = -40f + (float)rnd.NextDouble() * 85f;
                if (Mathf.Abs(y - BiomeMap.Pier.y) < 8f) continue;
                // On part du large (entre la côte et les îles) et on revient vers l'ouest jusqu'au sable
                for (float x = 133f; x > 100f; x -= 0.5f)
                {
                    var p = new Vector2(x, y);
                    if (BiomeMap.GroundAt(p) != Ground.Plage) continue;
                    if (BiomeMap.GroundAt(p + new Vector2(1.5f, 0f)) != Ground.Mer) break;
                    var q = p - new Vector2(1.2f, 0f);
                    if (BiomeMap.At(q) == Biome.Cote && BiomeMap.GroundAt(q) == Ground.Plage && !BiomeMap.Wet(q) && !BiomeMap.Cleared(q)) found = q;
                    break;
                }
            }
            spotDay = day;
            spot = found;
            return found;
        }

        bool BottleToday => S.hideout < 0 && S.bottleDay != LifeManager.Day && Spot(LifeManager.Day).HasValue;

        void Update()
        {
            if (!P.Started || P.Player == null) return;

            // La bouteille se balance doucement
            if (bottle != null) bottle.transform.position = bottleAt + new Vector2(0f, Mathf.Sin(Time.time * 2.2f) * 0.06f);

            if (Time.time < next) return;
            next = Time.time + 1f;
            int day = LifeManager.Day;

            int wantBottle = BottleToday ? day : -1;
            if (wantBottle != bottleShown)
            {
                Drop(ref bottle);
                bottleShown = wantBottle;
                if (wantBottle >= 0) MakeBottle(Spot(day).Value);
            }
            if (bottle != null && P.Outside && Biomes.Here == Biome.Cote && toastDay != day)
            {
                toastDay = day;
                P.Toast("Quelque chose brille au bord de l'eau, sur la plage…", 4f);
            }

            int wantMark = S.hideout >= 0 && S.hideout < BiomeMap.Hideouts.Length ? S.hideout : -1;
            if (wantMark != markShown)
            {
                Drop(ref mark);
                markShown = wantMark;
                if (wantMark >= 0) MakeMark(BiomeMap.Hideouts[wantMark]);
            }
        }

        void MakeBottle(Vector2 at)
        {
            bottleAt = at;
            bottle = P.Game.CreateSprite("Bouteille", LandmarkArt.Bottle(), at, transform);
            P.Prop(bottle.gameObject, p => "Ramasser la bouteille", p => { Read(); return true; }, 0.8f);
            Glow(bottle.transform);
        }

        static void Glow(Transform t) => Farming.NightLight.Create(t, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.95f, 1f), 2f, 0.6f);

        void MakeMark(Vector2 at)
        {
            mark = P.Game.CreateSprite("Cachette", PlusArt.Dirt(), at, transform, -55);
            P.Prop(mark.gameObject, p => "Creuser ici (le message parle de cet endroit !)", p => { Dig(); return true; }, 0.8f);
        }

        // ------------------------------------------------------------------ Le message

        static readonly string[] Writers =
        {
            "Ohé ! Ici le capitaine Saba, naufragé sur un rocher, avec une seule chaussure.",
            "À qui trouvera ce message : je suis un vieux pêcheur, et ma mémoire s'en va comme la marée.",
            "Coucou ! C'est Mio, j'ai huit ans, et j'ai un secret trop gros pour moi toute seule.",
            "Ce message vient d'un marchand qui a fui les bandits. Ils ne trouveront rien !",
            "Je suis un esprit du vent. Je n'ai pas de mains, alors une mouette a écrit pour moi.",
            "Message d'un explorateur perdu. Encore. Ce n'est pas la première fois.",
            "Si tu lis ceci, la mer t'a choisi. Ne la déçois pas.",
            "Pour mon petit-fils, s'il revient un jour au pays : tout est pour toi.",
        };

        static readonly string[] Things = { "mon coffre", "ma boîte à trésors", "ma bourse pleine", "ce que j'avais de plus précieux", "le butin de toute une vie", "ma petite fortune" };

        static readonly string[] Dirs = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };

        static string Steps(float d) => d < 35f ? "une trentaine de pas" : d < 45f ? "une quarantaine de pas" : d < 55f ? "une cinquantaine de pas" : d < 65f ? "une soixantaine de pas" : "plus de soixante pas";

        /// <summary>La phrase qui mène à la cachette : biome, grand lieu, direction, distance.</summary>
        public static string Clue(int i)
        {
            int b = i / 2;
            var land = BigMap.Lands[BigMap.FirstFar + b];
            Vector2 d = BiomeMap.Hideouts[i] - land.center;
            int dir = (Mathf.RoundToInt(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg / 45f) + 8) % 8;
            return $"{Dirs[dir]} du grand lieu « {land.name} » ({BiomeMap.Names[b].ToLower()}), à {Steps(d.magnitude)}";
        }

        void Read()
        {
            int day = LifeManager.Day;
            if (S.hideout >= 0 || S.bottleDay == day) return;
            var rnd = new System.Random(day * 31 + S.bottlesRead * 977 + 5);
            S.bottleDay = day;
            S.bottlesRead++;
            S.hideout = rnd.Next(BiomeMap.Hideouts.Length);
            Drop(ref bottle);
            bottleShown = -1;
            AudioManager.Play(Sfx.Pickup);
            string text = $"« {Writers[rnd.Next(Writers.Length)]} J'ai caché {Things[rnd.Next(Things.Length)]} {Clue(S.hideout)}. Creuse là où la terre est retournée. »\n<size=18>(La carte (M) montre la zone où chercher.)</size>";
            P.Say("Message dans une bouteille", text, 14f);
        }

        // ------------------------------------------------------------------ Le trésor

        static readonly ItemId[] Loot = { ItemId.Perle, ItemId.Cristal, ItemId.MineraiOr, ItemId.LingotOr, ItemId.Corail, ItemId.PierreFeu, ItemId.FleurDeLune };

        void Dig()
        {
            int i = S.hideout;
            if (i < 0) return;
            var inv = P.Inv;
            if (inv == null) return;
            S.hideout = -1;
            S.hideoutsDug++;
            Vector2 at = mark != null ? (Vector2)mark.transform.position : BiomeMap.Hideouts[i];
            Drop(ref mark);
            markShown = -1;

            AudioManager.Play(Sfx.Coin);
            int coins = Random.Range(120, 201);
            inv.AddCoins(coins);
            var a = Loot[Random.Range(0, Loot.Length)];
            var b = Loot[Random.Range(0, Loot.Length)];
            P.Give(a, 2);
            P.Give(b, 1);
            bool diamond = Random.value < 0.2f;
            if (diamond) P.Give(ItemId.Diamant, 1);
            Fame.Gain(i / 2, 8);
            Skills.AddXp(15);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 24, 5f, 0.9f);
            string relic = "";
            if (Random.value < 0.35f)
            {
                int r = Collection.RandomRelic();
                if (r >= 0) { Collection.Find(r, false); relic = $"\nEt un objet ancien : {Collection.Name(r)} ! (Expose-le au musée.)"; }
            }
            P.Say("Le trésor de la bouteille", $"+{coins} pièces, +2 {ItemDatabase.Name(a)}, +1 {ItemDatabase.Name(b)}{(diamond ? ", +1 diamant" : "")}.{relic}\n<size=18>Une autre bouteille s'échouera bientôt sur la plage de la côte.</size>", 8f);
        }
    }
}
