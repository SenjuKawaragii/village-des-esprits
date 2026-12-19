using System.Collections.Generic;
using UnityEngine;
using Village.Building;

namespace Village.Decor
{
    /// <summary>
    /// La grande lanterne d'un village de l'histoire (Kazeno, Takemura, Sakurazaka : voir BigMap.Houses).
    /// Éteinte et grise tant que le village a oublié son nom ; elle s'allume quand l'histoire la rallume (« litFrom »).
    /// </summary>
    public class GreatLantern : MonoBehaviour
    {
        public int from;
        bool lit, ready;
        SpriteRenderer sr;
        GameObject glow;
        float next;

        static readonly Dictionary<bool, Sprite> cache = new Dictionary<bool, Sprite>();
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        public static bool IsLit(int from) => from > 0 && Story.StoryManager.State != null && Story.StoryManager.State.quest >= from;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            Refresh();
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            Refresh();
        }

        void Refresh()
        {
            bool want = IsLit(from);
            if (ready && want == lit) return;
            bool wasReady = ready;
            ready = true;
            lit = want;
            if (sr != null) sr.sprite = Art(lit);
            if (lit && glow == null) glow = Farming.NightLight.Create(transform, new Vector3(0f, 2.1f, 0f), new Color(1f, 0.72f, 0.38f), 7f, 1.5f).gameObject;
            if (!lit && glow != null) { Destroy(glow); glow = null; }
            if (lit && wasReady) Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 2.2f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 40, 6f, 1.2f, -1f);
        }

        /// <summary>Une grande lanterne de pierre, deux fois plus haute que celles du village.</summary>
        public static Sprite Art(bool lit)
        {
            if (cache.TryGetValue(lit, out var s) && s != null) return s;
            var c = new PixelCanvas(28, 54);
            Color32 a = H("9a94a2"), l = H("c4bec8"), d = H("67606f"), moss = H("7a9a4a");
            Color32 fire = lit ? H("ffcf6a") : H("3a3444"), core = lit ? H("fff2c0") : H("4a4256");
            // Le socle, le pied
            c.Rect(3, 0, 22, 4, d).Rect(5, 3, 18, 3, a).Rect(5, 5, 18, 1, l);
            c.Rect(10, 6, 8, 16, a).Rect(10, 6, 2, 16, l).Rect(16, 6, 2, 16, d);
            c.Rect(5, 22, 18, 3, a).Rect(5, 24, 18, 1, l);
            // La chambre du feu
            c.Rect(6, 25, 16, 12, a).Rect(6, 25, 2, 12, l).Rect(20, 25, 2, 12, d);
            c.Rect(9, 27, 10, 8, fire).Rect(12, 27, 4, 8, core);
            c.Rect(13, 25, 2, 12, a); // le croisillon
            c.Rect(9, 30, 10, 1, a);
            // Le toit
            c.Rect(1, 37, 26, 3, d).Rect(2, 39, 24, 3, a).Rect(4, 42, 20, 3, a).Rect(6, 44, 16, 1, l);
            c.Rect(9, 45, 10, 3, a).Rect(11, 48, 6, 4, a).Rect(12, 51, 4, 2, l);
            // Mousse, ou papiers de prière quand elle brille
            c.Rect(3, 3, 5, 1, moss).Rect(18, 22, 4, 1, moss).Rect(4, 39, 4, 1, moss).Rect(19, 42, 3, 1, moss);
            if (lit)
            {
                c.Rect(2, 33, 2, 5, H("f4ecd8")).Rect(24, 33, 2, 5, H("f4ecd8"));
                c.Rect(2, 36, 2, 1, H("c8402e")).Rect(24, 36, 2, 1, H("c8402e"));
            }
            c.Outline(PixelCanvas.Hex("1b1626"));
            return cache[lit] = c.ToSprite(lit ? "Grande lanterne allumée" : "Grande lanterne éteinte", new Vector2(0.5f, 0f));
        }
    }
}
