using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;
using Village.Realms;
using Village.Story;

namespace Village.Plus
{
    /// <summary>
    /// Les grottes cachées derrière certaines cascades (idée 16, voir Landmarks) : une petite grotte bleue,
    /// une stèle de l'ancien monde (les quatre dernières, idée 17), des cristaux, et un coffre la première fois.
    /// La sauvegarde garde les passages déjà trouvés (fallsFound, un bit par passage).
    /// </summary>
    public partial class Zones
    {
        const int FallW = 18, FallH = 12;

        int fallSecret;
        Vector2 fallBack;

        static Vector2 FallReturn => Instance != null ? Instance.fallBack : Vector2.zero;

        /// <summary>Passer derrière une cascade qui cache un passage (secret = 0 à 3).</summary>
        public static void EnterFall(int secret, Vector2 back)
        {
            if (Instance == null) return;
            if (Network.NetSession.Active) { P.Toast("Les grottes des cascades se visitent en solo pour l'instant.", 4f); return; }
            if (CaveDungeon.InCave || RealmManager.InRealm || InZone) return;
            Instance.fallSecret = Mathf.Clamp(secret, 0, 3);
            Instance.fallBack = back;
            bool first = (S.fallsFound & (1 << Instance.fallSecret)) == 0;
            Instance.DoEnter(ZoneKind.Cascade);
            P.Toast(first ? "Derrière le rideau d'eau… un passage secret !" : "La grotte derrière la cascade.", 4f);
        }

        void BuildFallCave()
        {
            int k = fallSecret;
            area = new RealmArea("Grotte de la cascade", origin, FallW, FallH, "Grotte", new Color(0.22f, 0.3f, 0.38f));

            // La sortie : le rideau d'eau, en bas
            var exit = Put("Rideau d'eau", LandmarkArt.Curtain(), At(FallW / 2f, 0.1f), 0f, -40);
            P.Prop(exit.gameObject, p => "Ressortir par la cascade", p => { ExitToVillage(); return true; }, 1.1f);
            area.Reserve(At(FallW / 2f, 2f));

            // La stèle de l'ancien monde
            int stele = Landmarks.OutdoorSteles + k;
            var st = Put("Stèle", StoryWorld.Stele(), At(FallW / 2f, FallH - 3f), 0.8f);
            P.Prop(st.gameObject, p => Landmarks.Read(stele) ? "Relire la stèle" : "Lire la stèle (elle est très ancienne)", p => { Landmarks.ReadStele(stele); return true; });
            Glow(st.transform, new Vector3(0f, 1f, 0f), new Color(0.6f, 0.85f, 1f), 3f, 0.8f);

            // Des cristaux qui brillent, et de l'eau qui goutte
            var spots = new[] { new Vector2(2.5f, 9f), new Vector2(15.5f, 9.5f), new Vector2(3f, 3.5f), new Vector2(15f, 4f), new Vector2(6f, 7f), new Vector2(12.5f, 6.5f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var cr = Put("Cristal", StoryWorld.Crystal(), At(spots[i].x, spots[i].y), 0.6f);
                if (i < 3) Glow(cr.transform, new Vector3(0f, 0.6f, 0f), new Color(0.55f, 0.8f, 1f), 3.5f, 0.7f);
            }
            Glow(Root, At(FallW / 2f, FallH / 2f), new Color(0.5f, 0.75f, 1f), 9f, 0.5f);

            // Le coffre, seulement la première fois
            bool first = (S.fallsFound & (1 << k)) == 0;
            if (first)
            {
                var chest = area.AddChest(At(FallW / 2f + 3f, FallH - 3.5f), p => OpenFallChest(p, k));
                Glow(chest.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 2.5f, 1f);
            }

            for (int x = 2; x < FallW - 1; x++) for (int y = 1; y < 3; y++) area.Reserve(At(x, y));
            area.Scatter(StoryWorld.OreRock(), 4, true, 0.8f, 2200 + k);
        }

        void OpenFallChest(Player.PlayerInteractor p, int k)
        {
            if ((S.fallsFound & (1 << k)) != 0) return;
            S.fallsFound |= 1 << k;
            AudioManager.Play(Sfx.Coin);
            p.Inventory.AddCoins(150);
            P.Give(ItemId.Cristal, 3);
            P.Give(ItemId.Diamant, 1);
            Skills.AddXp(25);
            int fall = System.Array.IndexOf(BiomeMap.FallSecret, k);
            if (fall >= 0) Fame.Gain((int)BiomeMap.At(BiomeMap.Falls[fall]), 15);
            Sparkles.Burst(At(FallW / 2f + 3f, FallH - 2.5f), new[] { new Color(0.6f, 0.85f, 1f), Color.white }, 24, 5f, 0.9f);
            int found = 0;
            for (int i = 0; i < 4; i++) if ((S.fallsFound & (1 << i)) != 0) found++;
            P.Toast($"Le trésor de la cascade : +150 pièces, +3 cristaux d'esprit, +1 diamant ! (passages secrets : {found}/4)", 5f);
        }
    }
}
