using UnityEngine;
using UnityEngine.UI;
using Village.UI;

namespace Village.Plus
{
    /// <summary>L'onglet « Métiers » du journal : huit fiches, avec la barre, les pouvoirs et la commande du jour.</summary>
    public partial class JournalUI
    {
        void JobsTab()
        {
            const float h = 262f, gap = 12f;
            float half = (W - 28f - 14f) / 2f;
            var page = Scroll(112f + 4 * (h + gap));
            Section(page, "Tes métiers", 0f);
            Write(page, "On apprend un métier en le faisant. Choisis ton <b>métier principal</b> : il monte une fois et demie plus vite, et tu peux en changer quand tu veux.", 20, 10f, 54f, W - 60f, 46f, TextAnchor.MiddleLeft);
            for (int i = 0; i < Jobs.Count; i++)
            {
                var job = (Job)i;
                var a = Jobs.All[i];
                int level = Jobs.Level(job);
                bool main = Jobs.Main == job;
                var card = UIFactory.Card(page, a.name, Color.Lerp(Paper, a.color, main ? 0.28f : 0.1f));
                card.rectTransform.Place(TopLeft, TopLeft, new Vector2(i % 2 * (half + 12f), -(112f + i / 2 * (h + gap))), new Vector2(half, h));
                var edge = UIFactory.Card(card.transform, "Liseré", a.color);
                edge.rectTransform.Place(TopLeft, TopLeft, Vector2.zero, new Vector2(10f, h));
                var slot = UIFactory.Panel(card.transform, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
                slot.rectTransform.Place(TopLeft, TopLeft, new Vector2(20f, -12f), new Vector2(78f, 78f));
                UIFactory.Icon(slot.transform, "Image", ItemDatabase.Icon(a.icon)).rectTransform.Stretch(9f);

                string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(a.color, Color.white, 0.45f));
                Write(card.transform, $"<b><color=#{hex}>{a.name}</color></b>  <size=19>niveau {level}, {Jobs.Title(job).ToLower()}</size>", 25, 110f, 8f, half - 290f, 34f, TextAnchor.MiddleLeft);
                Write(card.transform, $"<color=#b8b0c8>Pour progresser : {a.how}.</color>", 17, 110f, 42f, half - 290f, 24f, TextAnchor.MiddleLeft);
                Bar(card.transform, 110f, 68f, half - 230f, 20f, Jobs.Progress(job), a.color);
                Write(card.transform, Jobs.XpText(job), 16, half - 112f, 66f, 100f, 24f, TextAnchor.MiddleLeft);

                string text = $"À chaque niveau : {a.each}.";
                for (int k = 0; k < 4; k++)
                {
                    bool got = level >= 5 * (k + 1);
                    text += $"\n<color=#{(got ? "8fe08f" : "a098b0")}>{(got ? "✔" : "•")} Niveau {5 * (k + 1)} : {a.perks[k]}</color>";
                }
                Write(card.transform, text, 18, 24f, 98f, half - 40f, 122f);
                Write(card.transform, Jobs.OrderText(job), 18, 24f, 226f, half - 40f, 28f, TextAnchor.MiddleLeft);

                var b = UIFactory.MakeButton(card.transform, main ? "Principal ✔" : "Choisir", () => { Jobs.Choose(job); Refresh(); }, 19);
                b.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(158f, 50f));
                if (main) b.GetComponent<Image>().color = UIFactory.AccentColor * 0.8f;
            }
        }
    }
}
