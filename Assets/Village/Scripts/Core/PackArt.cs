using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Les vrais graphismes et musiques du pack gratuit "Ninja Adventure" (Pixel-boy et AAA, licence CC0).
    /// Les planches des personnages sont découpées ici en images de 16x16.
    /// Les éléments du décor (arbres, rochers, maisons…) sont découpés par le menu "Village > Créer la scène Village".
    /// Si un élément manque, le jeu garde les dessins temporaires faits en code.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class PackArt : MonoBehaviour
    {
        public static PackArt Instance { get; private set; }

        public enum Sheet { NinjaBleu, SamouraiBleu, SamouraiVert }

        [Header("Personnages (planches 64x112 : 4 directions x 7 lignes)")]
        public Texture2D ninjaBleu;
        public Texture2D samouraiBleu;
        public Texture2D samouraiVert;
        [Tooltip("Sanglier : 2 images de 16x16.")]
        public Texture2D sanglier;
        public Sprite ombre;

        [Header("Décor (découpé depuis le tileset du village abandonné)")]
        public Sprite arbre;
        public Sprite arbre2;
        public Sprite rocher;
        public Sprite souche;
        public Sprite maison;

        [Header("Interface et armes")]
        [Tooltip("5 cœurs de 16x16 : vide, 1/4, 1/2, 3/4, plein.")]
        public Texture2D coeurs;
        public Sprite sabre;

        [Header("Musiques")]
        public AudioClip musiqueJour;
        public AudioClip musiqueNuit;

        readonly Dictionary<Texture2D, Sprite[]> sheets = new Dictionary<Texture2D, Sprite[]>();
        Sprite[] hearts;

        void Awake() => Instance = this;

        public static bool Has => Instance != null;

        public Texture2D SheetTexture(Sheet s) => s == Sheet.NinjaBleu ? ninjaBleu : s == Sheet.SamouraiBleu ? samouraiBleu : samouraiVert;

        // ------------------------------------------------------------------ Pack complet (Resources/NinjaPack)

        const string Res = "NinjaPack/";

        /// <summary>Les villageois du pack complet (planches 64x112, même format que le ninja bleu).</summary>
        static readonly string[] VillagerNames =
        {
            "Villager", "Villager2", "Villager3", "Villager4", "Villager5", "Villager6", "Village6", "Woman",
            "OldMan", "OldMan2", "OldMan3", "Boy", "Monk", "Monk2", "Master", "Princess", "Hunter", "Samurai", "Rimuru", // Rimuru : notre création (Outils/PixelArt/Villageois_Rimuru.ps1), toujours en dernier
        };

        static readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();
        static Texture2D[] villagers;

        /// <summary>
        /// Une image du pack complet, par ex. "Decor/Lanterne" ou "Objets/Bois".
        /// Renvoie null si elle n'est pas là : le jeu garde alors son dessin fait en code.
        /// </summary>
        public static Sprite Load(string path)
        {
            if (loaded.TryGetValue(path, out var s) && s != null) return s;
            s = Resources.Load<Sprite>(Res + path);
            loaded[path] = s;
            return s;
        }

        static Texture2D[] Villagers()
        {
            if (villagers != null) return villagers;
            var list = new List<Texture2D>();
            foreach (var n in VillagerNames)
            {
                var t = Resources.Load<Texture2D>(Res + "Villageois/" + n);
                if (t != null && t.width == 64 && t.height >= 80) list.Add(t);
            }
            return villagers = list.ToArray();
        }

        /// <summary>Nombre de villageois du pack disponibles (0 si le pack complet n'est pas installé).</summary>
        public static int VillagerCount => Villagers().Length;

        /// <summary>Numéro d'un villageois du pack par son nom (ex. "Master"), ou -1 s'il n'est pas installé.</summary>
        public static int VillagerIndexOf(string name)
        {
            var v = Villagers();
            for (int i = 0; i < v.Length; i++) if (v[i] != null && v[i].name == name) return i;
            return -1;
        }

        public static Texture2D VillagerTexture(int i)
        {
            var v = Villagers();
            return v.Length == 0 ? null : v[((i % v.Length) + v.Length) % v.Length];
        }

        public Sprite[] CharacterSheet(Sheet s) => CharacterSheet(SheetTexture(s));
        public Sprite[] DiagonalSheet(Sheet s) => DiagonalSheet(SheetTexture(s));

        /// <summary>
        /// Les 28 images d'une planche de personnage. Index = ligne * 4 + direction.
        /// Directions : 0 bas, 1 haut, 2 gauche, 3 droite. Lignes 0 à 3 : marche ; ligne 4 : attaque.
        /// </summary>
        public Sprite[] CharacterSheet(Texture2D tex)
        {
            if (tex == null) return null;
            if (sheets.TryGetValue(tex, out var cached) && Alive(cached)) return cached;

            int rows = tex.height / 16;
            var list = new Sprite[rows * 4];
            for (int r = 0; r < rows; r++)
                for (int d = 0; d < 4; d++)
                    list[r * 4 + d] = Slice(tex, d * 16, tex.height - (r + 1) * 16, 16, 16, new Vector2(0.5f, 0.06f), $"{tex.name}_{r}_{d}");
            sheets[tex] = list;
            return list;
        }

        readonly Dictionary<Texture2D, Sprite[]> diagonals = new Dictionary<Texture2D, Sprite[]>();

        /// <summary>
        /// Les diagonales (le pack n'a que 4 directions) : vue de trois quarts fabriquée à partir des images de face
        /// et de dos, la tête tournée d'un pixel vers le côté où l'on va.
        /// Index = ligne * 4 + diagonale (0 bas-gauche, 1 bas-droite, 2 haut-gauche, 3 haut-droite).
        /// Renvoie null si l'image n'est pas lisible (relancer "Village > Créer la scène Village").
        /// </summary>
        public Sprite[] DiagonalSheet(Texture2D tex)
        {
            if (tex == null || !tex.isReadable) return null;
            if (diagonals.TryGetValue(tex, out var cached) && Alive(cached)) return cached;

            int rows = tex.height / 16;
            var outTex = new Texture2D(64, tex.height, TextureFormat.RGBA32, false)
            {
                name = tex.name + "_diagonales",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            outTex.SetPixels32(new Color32[64 * tex.height]);

            const int headFrom = 7; // les 9 lignes du haut de l'image (comptées depuis le bas) = la tête
            var outPx = new Color[256];
            for (int r = 0; r < rows; r++)
                for (int d = 0; d < 4; d++)
                {
                    int srcCol = d < 2 ? 0 : 1;          // face pour le bas, dos pour le haut
                    int shift = d % 2 == 0 ? -1 : 1;    // gauche ou droite
                    int y0 = tex.height - (r + 1) * 16;
                    var px = tex.GetPixels(srcCol * 16, y0, 16, 16);
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            int sx = y >= headFrom ? x - shift : x;
                            outPx[y * 16 + x] = sx >= 0 && sx < 16 ? px[y * 16 + sx] : Color.clear;
                        }
                    outTex.SetPixels(d * 16, y0, 16, 16, outPx);
                }
            outTex.Apply();

            var list = new Sprite[rows * 4];
            for (int r = 0; r < rows; r++)
                for (int d = 0; d < 4; d++)
                    list[r * 4 + d] = Slice(outTex, d * 16, outTex.height - (r + 1) * 16, 16, 16, new Vector2(0.5f, 0.06f), $"{outTex.name}_{r}_{d}");
            diagonals[tex] = list;
            return list;
        }

        /// <summary>
        /// Les images fabriquées pendant le jeu sont détruites en quittant le mode Play. Si Unity ne recharge pas
        /// les scripts au lancement (option "Enter Play Mode" sans Reload Domain), le cache en garde des restes vides :
        /// on les refait dans ce cas.
        /// </summary>
        static bool Alive(Sprite[] list) => list != null && list.Length > 0 && list[0] != null;

        /// <summary>Les 2 images du sanglier (tourné vers la gauche).</summary>
        public Sprite[] BoarFrames()
        {
            if (sanglier == null) return null;
            if (sheets.TryGetValue(sanglier, out var cached) && Alive(cached)) return cached;
            var list = new[]
            {
                Slice(sanglier, 0, 0, 16, 16, new Vector2(0.5f, 0.1f), "Sanglier_0"),
                Slice(sanglier, 16, 0, 16, 16, new Vector2(0.5f, 0.1f), "Sanglier_1"),
            };
            sheets[sanglier] = list;
            return list;
        }

        /// <summary>Cœur de vie : 0 = vide … 4 = plein.</summary>
        public Sprite Heart(int quarters)
        {
            if (coeurs == null) return null;
            if (!Alive(hearts))
            {
                hearts = new Sprite[5];
                for (int i = 0; i < 5; i++) hearts[i] = Slice(coeurs, i * 16, 0, 16, 16, new Vector2(0.5f, 0.5f), "Coeur_" + i);
            }
            return hearts[Mathf.Clamp(quarters, 0, 4)];
        }

        static Sprite Slice(Texture2D tex, int x, int y, int w, int h, Vector2 pivot, string name)
        {
            var s = Sprite.Create(tex, new Rect(x, y, w, h), pivot, 16f, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }
    }
}
