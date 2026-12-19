using System;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// L'apparence du perso, stockée sous forme de quelques numéros.
    /// C'est léger à sauvegarder et, plus tard, à envoyer aux autres joueurs en multi.
    /// </summary>
    [Serializable]
    public struct CharacterAppearance
    {
        public string name;

        // Couleurs (numéros dans CharacterPalettes)
        public int skin;
        public int hair;
        public int outfit;
        public int accent;

        // Formes (numéros dans CharacterArt)
        public int hairStyle;
        public int headwear;
        public int outfitType;
        public int accessory;

        /// <summary>
        /// Style du perso : 0 = Ninja bleu, 1 = Samouraï bleu (vrais graphismes du pack Ninja Adventure),
        /// 2 = Sur mesure (dessiné par le jeu avec les formes et couleurs ci-dessus).
        /// </summary>
        public int style;

        public const int StyleCustom = 2;
        public static readonly string[] Styles = { "Ninja bleu", "Samouraï bleu", "Sur mesure" };

        /// <summary>
        /// Styles à partir de 10 : un villageois du pack complet (10 = le premier, 11 = le deuxième…).
        /// Réservés aux villageois : l'écran de création ne propose que les 3 styles ci-dessus.
        /// Si le pack complet manque, le perso est dessiné "sur mesure" avec ses formes et couleurs.
        /// </summary>
        public const int StyleVillagerBase = 10;
        public bool IsPackVillager => style >= StyleVillagerBase;

        public bool UsesPack => style != StyleCustom && PackArt.Has && (!IsPackVillager || PackArt.VillagerCount > 0);

        public static CharacterAppearance Default
        {
            get
            {
                var a = CharacterArt.Presets[0].look;
                a.style = 0;
                return a;
            }
        }

        public static CharacterAppearance Random()
        {
            return new CharacterAppearance
            {
                style = StyleCustom,
                skin = UnityEngine.Random.Range(0, CharacterPalettes.Skin.Length),
                hair = UnityEngine.Random.Range(0, CharacterPalettes.Hair.Length),
                outfit = UnityEngine.Random.Range(0, CharacterPalettes.Outfit.Length),
                accent = UnityEngine.Random.Range(0, CharacterPalettes.Accent.Length),
                hairStyle = UnityEngine.Random.Range(0, CharacterArt.HairStyles.Length),
                headwear = UnityEngine.Random.Range(0, CharacterArt.Headwears.Length),
                outfitType = UnityEngine.Random.Range(0, CharacterArt.Outfits.Length),
                accessory = UnityEngine.Random.Range(0, CharacterArt.Accessories.Length),
            };
        }
    }

    /// <summary>Les couleurs proposées dans l'écran de création. Ajoute des couleurs ici pour en avoir plus.</summary>
    public static class CharacterPalettes
    {
        public static readonly string[] Categories = { "Peau", "Cheveux", "Couleur tenue", "Accent" };

        public static readonly Color32[] Skin = Hexes("f9d9b8", "f2c79a", "e0a878", "c68a5b", "a06a45", "6e4630");

        public static readonly Color32[] Hair = Hexes(
            "3b2f5c", "1e1e24", "6b3e26", "c9a04a", "e8e1d8",
            "d94a3d", "f08cb0", "4a90d9", "3fa66b", "9b59d0");

        public static readonly Color32[] Outfit = Hexes(
            "c0392b", "2e5aa8", "2f8f5b", "8e44ad", "e67e22",
            "d4a017", "2c2c34", "ecf0f1", "e88fb0", "1abc9c");

        public static readonly Color32[] Accent = Hexes("2c3e50", "d4a017", "c0392b", "f4ecd8", "6b4226", "8e44ad", "1abc9c", "e88fb0");

        public static Color32[] ForCategory(int category)
        {
            switch (category)
            {
                case 0: return Skin;
                case 1: return Hair;
                case 2: return Outfit;
                default: return Accent;
            }
        }

        public static int Get(CharacterAppearance a, int category)
        {
            switch (category)
            {
                case 0: return a.skin;
                case 1: return a.hair;
                case 2: return a.outfit;
                default: return a.accent;
            }
        }

        public static CharacterAppearance With(CharacterAppearance a, int category, int value)
        {
            int n = ForCategory(category).Length;
            value = ((value % n) + n) % n; // boucle : après la dernière couleur, on revient à la première
            switch (category)
            {
                case 0: a.skin = value; break;
                case 1: a.hair = value; break;
                case 2: a.outfit = value; break;
                default: a.accent = value; break;
            }
            return a;
        }

        static Color32[] Hexes(params string[] hex)
        {
            var result = new Color32[hex.Length];
            for (int i = 0; i < hex.Length; i++) result[i] = PixelCanvas.Hex(hex[i]);
            return result;
        }
    }

    /// <summary>Sauvegarde de l'apparence sur la machine (PlayerPrefs).</summary>
    public static class AppearanceStore
    {
        // Une apparence par emplacement de partie (le premier garde l'ancienne clé)
        static string KeyOf(int slot) => slot <= 0 ? "village.apparence" : $"village.apparence.{slot + 1}";
        static string Key => KeyOf(Village.Save.SaveSystem.Slot);

        public static void Forget(int slot) { PlayerPrefs.DeleteKey(KeyOf(slot)); PlayerPrefs.Save(); }

        public static bool HasSaved => PlayerPrefs.HasKey(Key);

        public static CharacterAppearance Load()
        {
            if (!HasSaved) return CharacterAppearance.Default;
            try { return JsonUtility.FromJson<CharacterAppearance>(PlayerPrefs.GetString(Key)); }
            catch { return CharacterAppearance.Default; }
        }

        public static void Save(CharacterAppearance a)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(a));
            PlayerPrefs.Save();
        }
    }
}
