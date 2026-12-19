using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Combat;
using Village.Story;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// La Nouvelle partie + (idée 70) : une fois la grande histoire finie, la pierre des souvenirs propose de tout recommencer.
    /// On garde : les pièces, le sac, les armures, les améliorations et les runes, la pioche et le grand sac,
    /// les titres et les souvenirs. Le village, l'histoire, les quêtes et les jours repartent de zéro.
    /// Les yokai sont plus solides à chaque Nouvelle partie + (+50 % de vie, +1 dégât, au plus +2).
    /// Le passage se fait par un petit fichier gardé à part (PlayerPrefs), puis on relance la scène.
    /// </summary>
    public class NewGamePlus : MonoBehaviour
    {
        const string CarryKey = "village_ngplus_bagages", PendingKey = "village_ngplus_attente";

        [Serializable]
        class Carry
        {
            public int ngPlus, coins, bagLevel, pickTier, titlesWon, titleOn, memoriesSeen;
            public List<ItemStack> items = new List<ItemStack>();
            public List<int> armors = new List<int>();
            public int[] armorOn, armorRune, gearUp, gearRune;
        }

        static bool StoryDone { get { var (done, total) = StoryManager.QuestCount; return total > 0 && done >= total; } }

        /// <summary>On peut recommencer : l'histoire est finie, et on joue seul.</summary>
        public static bool Allowed => P.Started && StoryDone && !Network.NetSession.Active;

        public static void Ask()
        {
            if (!Allowed) return;
            int n = P.S.ngPlus + 1;
            ShopUI.Instance?.Open($"Nouvelle partie + n° {n}", new List<ShopUI.Entry>
            {
                new ShopUI.Entry { label = () => "<size=20>Tout recommence : le village en ruines, l'histoire, les quêtes, les jours.\n<color=#a8e89a>Tu gardes</color> : tes pièces, ton sac, tes armures, tes améliorations et runes, ta pioche, tes titres et tes souvenirs.\n<color=#ffb09a>Les yokai seront plus forts.</color> Ta partie actuelle sera remplacée.</size>", onClick = () => { } },
                new ShopUI.Entry { label = () => "<b>Oui, tout recommencer !</b>", onClick = Begin },
                new ShopUI.Entry { label = () => "Non, pas maintenant", onClick = () => ShopUI.Instance.Close() },
            });
        }

        static void Begin()
        {
            ShopUI.Instance?.Close();
            var s = P.S;
            var inv = P.Inv;
            if (s == null || inv == null) return;
            var c = new Carry
            {
                ngPlus = s.ngPlus + 1, coins = inv.Coins, bagLevel = s.bagLevel, pickTier = s.pickTier,
                titlesWon = s.titlesWon, titleOn = s.titleOn, memoriesSeen = s.memoriesSeen,
                armors = new List<int>(s.armors), armorOn = (int[])s.armorOn.Clone(), armorRune = (int[])s.armorRune.Clone(),
                gearUp = (int[])s.gearUp.Clone(), gearRune = (int[])s.gearRune.Clone(),
            };
            foreach (var st in inv.Snapshot()) if (!st.IsEmpty) c.items.Add(st);
            PlayerPrefs.SetString(CarryKey, JsonUtility.ToJson(c));
            PlayerPrefs.SetInt(PendingKey, 1);
            PlayerPrefs.Save();
            AudioManager.Play(Sfx.Spirit);
            // On relance tout proprement : le menu commencera la nouvelle partie tout seul (voir Pending)
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
        }

        /// <summary>Appelé par le menu au lancement : vrai s'il faut commencer tout de suite la Nouvelle partie +.</summary>
        public static bool Pending()
        {
            if (PlayerPrefs.GetInt(PendingKey, 0) != 1) return false;
            PlayerPrefs.SetInt(PendingKey, 0);
            PlayerPrefs.Save();
            return PlayerPrefs.HasKey(CarryKey);
        }

        void Update()
        {
            if (!P.Started || P.Player == null || !PlayerPrefs.HasKey(CarryKey)) return;
            if (PlayerPrefs.GetInt(PendingKey, 0) == 1) return; // pas encore relancé
            Carry c;
            try { c = JsonUtility.FromJson<Carry>(PlayerPrefs.GetString(CarryKey)); }
            catch { c = null; }
            PlayerPrefs.DeleteKey(CarryKey);
            PlayerPrefs.Save();
            if (c == null) return;
            Apply(c);
        }

        static void Apply(Carry c)
        {
            var s = P.S;
            s.ngPlus = c.ngPlus;
            s.bagLevel = Mathf.Max(s.bagLevel, c.bagLevel);
            s.pickTier = Mathf.Max(s.pickTier, c.pickTier);
            s.titlesWon |= c.titlesWon;
            s.titleOn = c.titleOn;
            s.memoriesSeen |= c.memoriesSeen;
            if (c.armors != null) foreach (int a in c.armors) if (!s.armors.Contains(a)) s.armors.Add(a);
            void Copy(int[] from, int[] to) { if (from != null && to != null) Array.Copy(from, to, Mathf.Min(from.Length, to.Length)); }
            Copy(c.armorOn, s.armorOn);
            Copy(c.armorRune, s.armorRune);
            Copy(c.gearUp, s.gearUp);
            Copy(c.gearRune, s.gearRune);
            P.Inv.AddCoins(c.coins);
            if (c.items != null) foreach (var st in c.items) P.Give(st.id, st.count);
            StoryManager.ApplyTools();
            Arsenal.Dress();
            AudioManager.Play(Sfx.Spirit);
            P.Say("Nouvelle partie +", $"Tout recommence… mais tu te souviens de tout. Ton équipement t'a suivi. (Nouvelle partie + n° {c.ngPlus} : les yokai sont plus forts.)", 8f);
            Save.SaveSystem.Instance?.Save(false); // ne rien perdre si le jeu s'arrête maintenant
        }

        /// <summary>Les yokai de la nuit, plus solides à chaque Nouvelle partie +.</summary>
        public static void Toughen(Yokai y)
        {
            if (y == null || P.S == null || P.S.ngPlus <= 0) return;
            int n = P.S.ngPlus;
            y.hp = Mathf.CeilToInt(y.hp * (1f + 0.5f * n));
            y.contactDamage += Mathf.Min(n, 2);
        }
    }
}
