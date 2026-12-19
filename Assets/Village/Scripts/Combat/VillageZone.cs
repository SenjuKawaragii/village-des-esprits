using System.Collections.Generic;
using UnityEngine;
using Village.Building;

namespace Village.Combat
{
    /// <summary>
    /// La protection du village : aucun yokai n'y apparaît et aucun n'y entre, de jour comme de nuit.
    /// Elle couvre le vieux village, et le tour de chaque maison construite par le joueur, même loin.
    /// </summary>
    public static class VillageZone
    {
        /// <summary>Le vieux village : la place, les rues, l'étang, la porte du sud et l'ancien temple.</summary>
        public static readonly Rect Core = new Rect(-20f, -18f, 40.5f, 36f);
        /// <summary>La distance protégée autour d'une maison.</summary>
        const float HouseRadius = 6f;

        static readonly List<Vector2> houses = new List<Vector2>();
        static readonly List<float> radius = new List<float>();   // la distance protégée de chaque point

        /// <summary>Les grands bâtiments de la ville protègent plus loin (voir Plus/Town).</summary>
        static float RadiusOf(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.TourGuet: return 11f;
                case BuildingId.Chateau: return 14f;
                case BuildingId.MaisonConseil: case BuildingId.GrandMarche: return 9f;
                default: return HouseRadius;
            }
        }
        static float nextLook;

        static void Look()
        {
            if (Time.unscaledTime < nextLook && nextLook - Time.unscaledTime < 3f) return;
            nextLook = Time.unscaledTime + 2f;
            houses.Clear();
            radius.Clear();
            if (BuildMode.Instance == null) return;
            foreach (var b in BuildMode.Instance.Buildings)
            {
                if (b == null) continue;
                var info = BuildingDatabase.Get(b.id);
                float r = RadiusOf(b.id);
                if (info.Furniture || !(info.house || info.Enterable || r > HouseRadius)) continue;
                var at = new Vector2(b.origin.x + info.size.x / 2f, b.origin.y + info.size.y / 2f);
                if (!Core.Contains(at)) { houses.Add(at); radius.Add(r); }
            }
        }

        /// <summary>Ce point est-il protégé ? (margin : un peu plus large)</summary>
        public static bool Contains(Vector2 p, float margin = 0f)
        {
            if (p.x > Core.xMin - margin && p.x < Core.xMax + margin && p.y > Core.yMin - margin && p.y < Core.yMax + margin) return true;
            Look();
            for (int i = 0; i < houses.Count; i++) if (Vector2.Distance(p, houses[i]) < radius[i] + margin) return true;
            return false;
        }

        /// <summary>Par où sortir, au plus court.</summary>
        public static Vector2 WayOut(Vector2 p)
        {
            if (Core.Contains(p))
            {
                float left = p.x - Core.xMin, right = Core.xMax - p.x, down = p.y - Core.yMin, up = Core.yMax - p.y;
                float best = Mathf.Min(Mathf.Min(left, right), Mathf.Min(down, up));
                return best == left ? Vector2.left : best == right ? Vector2.right : best == down ? Vector2.down : Vector2.up;
            }
            Vector2 push = Vector2.zero;
            float near = float.MaxValue;
            foreach (var h in houses)
            {
                float d = Vector2.Distance(p, h);
                if (d < near) { near = d; push = p - h; }
            }
            return push.sqrMagnitude > 0.01f ? push.normalized : Vector2.down;
        }
    }
}
