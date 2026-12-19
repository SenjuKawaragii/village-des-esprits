using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;

namespace Village.Plus
{
    /// <summary>
    /// Le pourcentage d'exploration de chaque biome (idée 14), d'après le brouillard de la carte (Fog) :
    /// on compte les cases de terre du biome déjà découvertes (la mer, les mares et les sommets ne comptent pas).
    /// À 25, 50, 75 et 100 %, une récompense (pièces, ce que donne le grand lieu du biome, cristaux, diamant, renommée).
    /// 100 % = 95 % des cases, pour les coins impossibles à voir. La sauvegarde garde les paliers déjà payés (explored).
    /// </summary>
    public class Explore : MonoBehaviour
    {
        public static readonly int[] Steps = { 25, 50, 75, 100 };
        static readonly int[] Coins = { 50, 100, 200, 400 };

        static int[] cellBiome;           // le biome de chaque case du brouillard (-1 = village, mer ou mare)
        static readonly int[] total = new int[8];
        float next;

        static PlusState S => P.S;

        static void Prepare()
        {
            if (cellBiome != null) return;
            var cells = new int[Fog.Size * Fog.Size];
            for (int y = 0; y < Fog.Size; y++)
                for (int x = 0; x < Fog.Size; x++)
                {
                    var c = new Vector2((x + 0.5f) * Fog.Step - BigMap.Half, (y + 0.5f) * Fog.Step - BigMap.Half);
                    var b = BiomeMap.At(c);
                    int i = y * Fog.Size + x;
                    cells[i] = b == Biome.Village || BiomeMap.Solid(BiomeMap.GroundAt(c)) ? -1 : (int)b;
                    if (cells[i] >= 0) total[cells[i]]++;
                }
            cellBiome = cells;
        }

        /// <summary>La part du biome découverte, de 0 à 100.</summary>
        public static int Percent(int b)
        {
            if (b < 0 || b >= 8 || S == null) return 0;
            Prepare();
            if (total[b] == 0) return 0;
            int seen = 0;
            for (int y = 0; y < Fog.Size; y++)
                for (int x = 0; x < Fog.Size; x++)
                    if (cellBiome[y * Fog.Size + x] == b && Fog.Get(x, y)) seen++;
            return Mathf.Min(100, Mathf.FloorToInt(seen * 100f / (total[b] * 0.95f)));
        }

        /// <summary>Combien de biomes sont explorés à 100 %.</summary>
        public static int FullCount
        {
            get { int n = 0; for (int b = 0; b < 8; b++) if (S != null && S.explored[b] >= Steps.Length) n++; return n; }
        }

        void Update()
        {
            if (!P.Started || Time.time < next || P.Player == null || !P.Outside) return;
            next = Time.time + 2f;
            var here = Biomes.Here;
            if (here != Biome.Village) Check((int)here);
        }

        /// <summary>Paie les paliers atteints dans ce biome.</summary>
        public static void Check(int b)
        {
            if (b < 0 || b >= 8 || S == null || S.explored == null || S.explored.Length != 8) return;
            if (S.explored[b] >= Steps.Length) return;
            int pct = Percent(b);
            while (S.explored[b] < Steps.Length && pct >= Steps[S.explored[b]])
            {
                Reward(b, S.explored[b]);
                S.explored[b]++;
            }
        }

        static void Reward(int b, int step)
        {
            var inv = P.Inv;
            if (inv == null) return;
            int coins = Coins[step];
            inv.AddCoins(coins);
            string more = "";
            if (step == 1)
            {
                var land = BigMap.Lands[BigMap.FirstFar + b];
                P.Give(land.gift, land.count);
                more = $", +{land.count} {ItemDatabase.Name(land.gift)}";
            }
            else if (step == 2) { P.Give(ItemId.Cristal, 2); more = ", +2 cristaux d'esprit"; }
            else if (step == 3) { P.Give(ItemId.Diamant, 1); more = ", +1 diamant"; }
            Fame.Gain(b, 10 * (step + 1));
            Skills.AddXp(10 * (step + 1));
            AudioManager.Play(step == 3 ? Sfx.Spirit : Sfx.Coin);
            if (P.Player != null) Sparkles.Burst(P.Player.transform.position + new Vector3(0f, 1.2f, 0f), new[] { new Color(1f, 0.9f, 0.55f), Color.white }, 18, 4f, 0.8f);
            string done = step == 3 ? " Tu connais ce biome par cœur !" : "";
            P.Toast($"Exploration — {BiomeMap.Names[b]} : {Steps[step]} % ! +{coins} pièces{more}.{done}", 5f);
        }
    }
}
