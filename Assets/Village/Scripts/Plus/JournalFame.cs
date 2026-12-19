using UnityEngine;
using UnityEngine.UI;
using Village.UI;

namespace Village.Plus
{
    /// <summary>L'onglet « Renommée » du journal : la réputation et l'exploration des huit biomes, les titres (clic = porter), les souvenirs, les nuits, et les stèles de l'ancien monde.</summary>
    public partial class JournalUI
    {
        static int CountBits(int v) { int n = 0; for (int i = 0; i < 31; i++) if ((v & (1 << i)) != 0) n++; return n; }

        void FameTab()
        {
            const float h = 104f, gap = 10f, th = 78f;
            float half = (W - 28f - 14f) / 2f, third = (W - 28f - 2 * gap) / 3f;
            int titleRows = (Fame.Titles.Length + 2) / 3;
            float yTitles = 58f + 4 * (h + gap) + 20f;
            float yMore = yTitles + 58f + titleRows * (th + gap) + 20f;
            float yStele = yMore + 58f + 280f;
            var page = Scroll(yStele + 58f + 12 * 64f + 30f);

            // La réputation
            Section(page, "Ta renommée dans les huit biomes", 0f);
            for (int b = 0; b < 8; b++)
            {
                int rank = Fame.Rank(b), rep = Fame.Rep(b);
                bool max = rank >= Fame.Steps.Length - 1;
                int from = Fame.Steps[rank], to = max ? from : Fame.Steps[rank + 1];
                float k = max ? 1f : (rep - from) / (float)Mathf.Max(1, to - from);
                float x = b % 2 * (half + 14f), y = 58f + b / 2 * (h + gap);
                var color = Arsenal.SetColors[Mathf.Min(b + 1, Arsenal.SetColors.Length - 1)];
                var card = Sheet(page, x, y, half, h, color, Zones.GateSprite(b), $"{Decor.BiomeMap.Names[b]} : {Fame.Ranks[rank]}",
                    (max ? $"{Fame.Who(b)} et les siens racontent tes exploits." : $"{rep}/{to} · prochain rang : {Fame.Ranks[rank + 1]}") + $" · exploré {Explore.Percent(b)} %", 19, 72f, rep > 0);
                Bar(card.transform, 112f, h - 26f, half - 130f, 16f, k, color);
            }

            // Les titres
            Section(page, $"Les titres ({Fame.WonCount}/{Fame.Titles.Length}) — clique pour porter ou enlever", yTitles);
            for (int i = 0; i < Fame.Titles.Length; i++)
            {
                int k = i;
                var t = Fame.Titles[i];
                bool won = Fame.Won(i), on = won && P.S.titleOn == i + 1;
                var gold = new Color(1f, 0.8f, 0.4f);
                var card = Sheet(page, i % 3 * (third + gap), yTitles + 58f + i / 3 * (th + gap), third, th, on ? gold : won ? new Color(0.6f, 0.85f, 1f) : new Color(0.4f, 0.38f, 0.5f),
                    MapArt.Icon("nom"), t.name + (on ? "  ✔" : ""), won ? (on ? "porté au-dessus de ta tête" : "gagné : " + t.how) : $"<color=#a098b0>pour l'avoir : {t.how}</color>", 16, 52f, won);
                if (!won) continue;
                var click = card.gameObject.AddComponent<Button>();
                click.targetGraphic = card;
                click.onClick.AddListener(() => { Fame.Wear(k); Refresh(); });
            }

            // Le reste
            Section(page, "Souvenirs, nuits et nouvelles parties", yMore);
            int seen = 0;
            for (int i = 0; i < Memories.Count; i++) if (Memories.Seen(i)) seen++;
            Write(page,
                $"Souvenirs revécus : <b>{seen}/{Memories.Count}</b> (la pierre des souvenirs est à côté du sanctuaire de Kurama).\n"
                + $"Quêtes de la nuit finies : <b>{P.S.nightQuestsDone}</b> (Hotaru flotte près de la place, de 20 h à 5 h).\n"
                + $"Carte découverte : <b>{Fog.Percent} %</b> (chaque biome paie une récompense à 25, 50, 75 et 100 %).\n"
                + $"Stèles de l'ancien monde lues : <b>{Landmarks.ReadCount}/{Landmarks.SteleCount}</b> · passages des cascades : <b>{CountBits(P.S.fallsFound)}/4</b> · temples à énigmes : <b>{Zones.TemplesDoneCount}/4</b>.\n"
                + $"Bouteilles ramassées : <b>{P.S.bottlesRead}</b> · trésors déterrés : <b>{P.S.hideoutsDug}</b> (les bouteilles s'échouent sur la plage de la côte).\n"
                + (P.S.ngPlus > 0 ? $"Nouvelle partie + n° <b>{P.S.ngPlus}</b> : les yokai sont plus forts." : "Nouvelle partie + : à la pierre des souvenirs, une fois la grande histoire finie."),
                21, 10f, yMore + 58f, W - 60f, 270f);

            // Les stèles de l'ancien monde, dans l'ordre de l'histoire
            Section(page, $"Les stèles de l'ancien monde ({Landmarks.ReadCount}/{Landmarks.SteleCount})", yStele);
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < Landmarks.SteleCount; i++)
                text.Append($"<b>{i + 1}.</b> ").Append(Landmarks.Read(i) ? Landmarks.SteleTexts[i] : (i < Landmarks.OutdoorSteles ? $"<color=#a098b0>une stèle attend quelque part dans {Decor.BiomeMap.Names[i].ToLower()}…</color>" : "<color=#a098b0>une stèle cachée, derrière l'eau…</color>")).Append('\n');
            Write(page, text.ToString(), 18, 10f, yStele + 58f, W - 60f, 12 * 64f);
        }
    }
}
