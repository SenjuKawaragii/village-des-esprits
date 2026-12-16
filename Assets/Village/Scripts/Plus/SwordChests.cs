using System.Collections;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les cinq épées. Elles ne dorment plus au village : chacune est gardée par un grand yokai, dans son coffre scellé (Vault).
    /// </summary>
    public static class SwordChests
    {
        /// <summary>Le grand yokai qui garde chaque épée (numéros de CreatureDatabase.Bosses).</summary>
        static readonly int[] Keeper = { 3, 6, 4, 1, 2 };

        public static bool Opened(int i) => (P.S.swordChests & (1 << i)) != 0;
        /// <summary>Comment gagner cette épée.</summary>
        public static string Place(int i) => Vault.How(Keeper[i]);
        public static int Count { get { int n = 0; for (int i = 0; i < Keeper.Length; i++) if (Opened(i)) n++; return n; } }
        public static int Total => Keeper.Length;
        /// <summary>L'épée gardée par ce grand yokai (-1 = aucune).</summary>
        public static int KeptBy(int boss) => System.Array.IndexOf(Keeper, boss);
    }

    /// <summary>
    /// Les coffres scellés des neuf grands yokai. Ils ne s'ouvrent pas à la première victoire :
    /// il faut battre le gardien d'un donjon en Difficile, ou un grand yokai en fureur (Orochi l'est toujours). Un seul coffre par grand yokai.
    /// </summary>
    public static class Vault
    {
        public const int Total = 9;
        public static bool Won(int boss) => (P.S.vaults & (1 << boss)) != 0;
        public static int Count { get { int n = 0; for (int i = 0; i < Total; i++) if (Won(i)) n++; return n; } }

        public static string How(int boss) => CreatureDatabase.Bosses[boss].name.Split(',')[0] + (boss < 3 ? ", donjon en Difficile" : boss == 5 ? ", dans la faille" : ", en fureur");

        static readonly int[] Gems = { 2, 2, 3, 3, 3, 6, 3, 5, 6 };

        /// <summary>Pose le coffre scellé d'un grand yokai (une seule fois par partie).</summary>
        public static void Drop(int boss, Vector2 at, Transform parent)
        {
            if (Won(boss)) return;
            int sword = SwordChests.KeptBy(boss);
            var sr = P.Game.CreateSprite("Coffre scellé", JournalArt.SwordChest(sword >= 0 ? sword : boss == 0 ? 4 : boss == 5 ? 3 : 2, false), at, parent);
            P.Solid(sr.gameObject, 1.6f, 0.6f);
            var chest = sr.gameObject.AddComponent<VaultChest>();
            chest.boss = boss;
            chest.sword = sword;
            P.Prop(sr.gameObject, _ => chest.Opened ? null : "Ouvrir le coffre scellé", p => chest.Open(), 1f);
            Sparkles.Burst(at + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.86f, 0.45f), Color.white }, 30, 5f, 1.2f, 2f);
        }

        /// <summary>Donne le contenu, et le note tout de suite : quitter pendant l'animation ne fait rien perdre.</summary>
        internal static string Give(int boss, int sword, out bool gotSword)
        {
            P.S.vaults |= 1 << boss;
            gotSword = false;
            int coins = 150 + 50 * (boss == 5 ? 10 : boss);
            P.Inv.AddCoins(coins);
            P.Give(ItemId.Diamant, Gems[boss]);
            P.Give(ItemId.LingotOr, 4);
            Skills.AddXp(40);
            string text = $"+{coins} pièces, +{Gems[boss]} diamants, +4 lingots d'or";
            if (sword >= 0)
            {
                var blade = Blades.All[sword];
                P.S.swordChests |= 1 << sword;
                if (Blades.Owned(blade)) { P.Give(ItemId.Cristal, 3); text += $", +3 cristaux d'esprit (tu as déjà {ItemDatabase.Name(blade.item)})"; }
                else { P.Give(blade.item, 1); gotSword = true; }
            }
            int relic = Collection.RandomRelic();
            if (relic >= 0) { Collection.Find(relic, false); text += $", et {Collection.Name(relic)}"; }
            return text;
        }
    }

    /// <summary>Le coffre scellé, et l'épée qui monte dans la lumière quand on l'ouvre.</summary>
    public class VaultChest : MonoBehaviour
    {
        public int boss, sword;
        public bool Opened { get; private set; }

        public bool Open()
        {
            if (Opened) return false;
            Opened = true;
            string text = Vault.Give(boss, sword, out bool got);
            StartCoroutine(Reveal(text, got));
            return true;
        }

        IEnumerator Reveal(string text, bool got)
        {
            Vector2 at = transform.position;
            var sr = GetComponent<SpriteRenderer>();
            var blade = got ? Blades.All[sword] : null;
            Color color = got ? blade.color : new Color(0.6f, 0.95f, 1f);
            AudioManager.Play(Sfx.Build);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) // le coffre tremble
            {
                transform.position = at + new Vector2(Mathf.Sin(Time.time * 60f) * 0.05f, 0f);
                yield return null;
            }
            transform.position = at;
            sr.sprite = JournalArt.SwordChest(sword >= 0 ? sword : boss == 0 ? 4 : boss == 5 ? 3 : 2, true);
            AudioManager.Play(Sfx.Spirit);
            CombatFx.Shake(0.1f);
            Weapons.Wave(at + new Vector2(0f, 0.8f), 2.6f, color, 0.6f);
            Sparkles.Burst(at + new Vector2(0f, 1f), new[] { color, Color.white, new Color(1f, 0.88f, 0.5f) }, 36, 6f, 1.1f, 2f);

            var item = P.Game.CreateSprite("Trouvaille", got ? NightArt.BladeIcon(blade.index) : ItemDatabase.Icon(ItemId.Diamant), at, transform, 470, lit: false);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.7f);
                k = 1f - (1f - k) * (1f - k);
                item.transform.position = at + new Vector2(0f, 0.7f + 1.5f * k + 0.06f * Mathf.Sin(t * 6f));
                item.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.5f, k);
                yield return null;
            }
            string tail = $"\n{text}. ({Vault.Count}/{Vault.Total} coffres scellés)";
            if (got) P.Say(ItemDatabase.Name(blade.item), $"Une épée légendaire ! En combat : {blade.effect}. Coup spécial (R) : {blade.special}.{tail}", 9f);
            else P.Say("Le coffre scellé", $"Le sceau cède enfin.{tail}", 8f);
            Destroy(item.gameObject);
            if (!P.S.mapFound && Vault.Count >= 2) { yield return new WaitForSeconds(6f); Treasure.FindMap("Au fond du coffre, un vieux parchemin…"); }
        }
    }
}
