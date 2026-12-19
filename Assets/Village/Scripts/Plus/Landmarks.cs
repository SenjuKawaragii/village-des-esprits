using UnityEngine;
using Village.Audio;
using Village.Decor;

namespace Village.Plus
{
    /// <summary>
    /// Les lieux fixes des biomes (positions dans Decor/BiomeMap) :
    /// - les stèles de l'ancien monde (idée 17) : huit dehors, une par biome, et quatre dans les grottes des cascades ;
    ///   elles racontent, dans l'ordre, le Pays des Mille Lanternes et sa chute ; on les relit dans le journal (Renommée) ;
    /// - les cascades (idée 16) : huit, mais seules quatre cachent un passage (on devine lesquelles : l'eau y est plus sombre) ;
    /// - les entrées des temples à énigmes (idée 18, voir Zones/ZonesPuzzle).
    /// La sauvegarde garde les stèles lues (stelesRead, un bit chacune).
    /// </summary>
    public class Landmarks : MonoBehaviour
    {
        public const int OutdoorSteles = 8, SteleCount = 12;

        static PlusState S => P.S;

        /// <summary>Toujours dans l'ordre : c'est l'histoire racontée d'une stèle à l'autre.</summary>
        public static readonly string[] SteleTexts =
        {
            // Dehors, une par biome (dans l'ordre des biomes)
            "« Avant les villages, il n'y avait qu'un seul pays : le Pays des Mille Lanternes. Les esprits et les gens y vivaient côte à côte, et la mer portait leurs nouvelles d'une rive à l'autre. »",
            "« Huit gardiens veillaient sur les huit terres. Celle des érables gardait le temps : chez elle, l'automne ne finissait jamais, pour que personne n'oublie de dire au revoir. »",
            "« Le gardien des neiges dormait sous la glace. On disait qu'il rêvait pour tout le pays, et que ses rêves tombaient du ciel en flocons. »",
            "« Chaque nuit de pleine lune, les gardiens tenaient conseil dans la forêt aux champignons. Les champignons s'allumaient pour éclairer leurs visages. »",
            "« Un jour, un voyageur sans visage traversa le marais. Il demanda aux grenouilles le chemin du cœur du monde. Elles se turent. C'était la première fois. »",
            "« Le cœur du monde battait sous le grand temple de la jungle. Le serpent qui dévore les mondes l'entendit de très loin, et il eut faim. »",
            "« Le désert n'a pas toujours été un désert. C'était un jardin. Le serpent l'a traversé une seule fois : le sable, c'est ce qu'il a laissé. »",
            "« Les huit gardiens unirent leurs forces au pied du volcan. Le serpent fut enchaîné sous la terre, mais le pays se brisa, et les lanternes s'éteignirent une à une. »",
            // Dans les grottes des cascades
            "« Derrière l'eau, les gardiens cachèrent ce qui restait : une seule lanterne, encore tiède, confiée au plus petit des esprits. Un renard. »",
            "« Les gardiens partirent un à un. Le dernier resta pour surveiller les chaînes. On dit qu'il veille encore, quelque part, sans plus très bien savoir pourquoi. »",
            "« Les portes entre les mondes furent scellées, au nombre de neuf. Neuf, parce que le serpent a neuf faims, et qu'il fallait une porte pour chacune. »",
            "« Un jour, quelqu'un rallumera la lanterne. Alors les huit terres se souviendront les unes des autres, et un village renaîtra au milieu. Ce jour-là, le renard sourira. »",
        };

        public static bool Read(int i) => S != null && i >= 0 && i < SteleCount && (S.stelesRead & (1 << i)) != 0;

        public static int ReadCount { get { int n = 0; for (int i = 0; i < SteleCount; i++) if (Read(i)) n++; return n; } }

        /// <summary>Lire une stèle : la première fois, un peu d'expérience et de renommée.</summary>
        public static void ReadStele(int i)
        {
            if (S == null || i < 0 || i >= SteleCount) return;
            bool first = !Read(i);
            if (first)
            {
                S.stelesRead |= 1 << i;
                Skills.AddXp(10);
                if (i < OutdoorSteles) Fame.Gain(i, 5);
                AudioManager.Play(Sfx.Spirit);
            }
            P.Say($"Stèle de l'ancien monde ({i + 1}/{SteleCount})", SteleTexts[i] + (first ? $"\n<size=18>Stèles lues : {ReadCount}/{SteleCount}. Tu peux les relire dans le journal (Renommée).</size>" : ""), 12f);
        }

        void Start()
        {
            // Les stèles
            for (int i = 0; i < OutdoorSteles; i++)
            {
                int k = i;
                var sr = P.Game.CreateSprite("Stèle de l'ancien monde", Story.StoryWorld.Stele(), BiomeMap.Steles[i], transform);
                P.Solid(sr.gameObject, 0.8f, 0.5f);
                VillageDecor.AddShadow(sr.transform, 1);
                P.Prop(sr.gameObject, p => Read(k) ? "Relire la stèle" : "Lire la stèle (elle est très ancienne)", p => { ReadStele(k); return true; });
            }

            // Les cascades
            for (int i = 0; i < BiomeMap.Falls.Length; i++)
            {
                int k = i;
                bool secret = BiomeMap.FallSecret[i] >= 0;
                Biome b = BiomeMap.At(BiomeMap.Falls[i]);
                var sr = P.Game.CreateSprite("Cascade", LandmarkArt.Fall((int)b, secret, 0), BiomeMap.Falls[i], transform);
                P.Solid(sr.gameObject, 4.4f, 2.2f);
                var flow = sr.gameObject.AddComponent<FallFlow>();
                flow.biome = (int)b;
                flow.secret = secret;
                P.Prop(sr.gameObject, p => FallHint(k), p => { UseFall(k); return true; }, 2.6f);
            }

            // Les temples à énigmes
            for (int i = 0; i < BiomeMap.Temples.Length; i++)
            {
                int k = i;
                var sr = P.Game.CreateSprite(Zones.PuzzleNames[i], LandmarkArt.TempleGate((int)BiomeMap.TempleBiomes[i]), BiomeMap.Temples[i], transform);
                P.Solid(sr.gameObject, 4f, 1.4f);
                VillageDecor.AddShadow(sr.transform, 4);
                P.Prop(sr.gameObject, p => $"Entrer : {Zones.PuzzleNames[k]}" + ((S.templesDone & (1 << k)) != 0 ? " (réussi)" : ""),
                    p => { Zones.EnterPuzzle(k, BiomeMap.Temples[k] + new Vector2(0f, -1.6f)); return true; }, 2f);
            }
        }

        static string FallHint(int i)
        {
            int s = BiomeMap.FallSecret[i];
            if (s >= 0 && (S.fallsFound & (1 << s)) != 0) return "Passer derrière la cascade (passage secret)";
            return "Regarder derrière la cascade";
        }

        static void UseFall(int i)
        {
            int s = BiomeMap.FallSecret[i];
            if (s < 0)
            {
                AudioManager.Play(Sfx.Water);
                P.Toast("Tu passes la main derrière l'eau… Rien que de la roche froide et mouillée.", 3f);
                return;
            }
            Zones.EnterFall(s, BiomeMap.Falls[i] + new Vector2(0f, -2.8f));
        }
    }

    /// <summary>L'eau de la cascade qui coule (trois images, seulement quand on la voit).</summary>
    public class FallFlow : MonoBehaviour
    {
        public int biome;
        public bool secret;
        SpriteRenderer sr;
        int frame;
        float next;

        void Awake() => sr = GetComponent<SpriteRenderer>();

        void Update()
        {
            if (sr == null || !sr.isVisible || Time.time < next) return;
            next = Time.time + 0.14f;
            frame = (frame + 1) % 3;
            sr.sprite = LandmarkArt.Fall(biome, secret, frame);
        }
    }
}
