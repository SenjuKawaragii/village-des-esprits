using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Player;
using Village.Plus;
using Village.UI;

namespace Village.Realms
{
    /// <summary>
    /// Kazan, le volcan : des rivières de lave, des geysers, la pierre de feu, la forge ancienne (la seule qui fond l'acier de lave),
    /// et Wanyūdō, la roue de feu, dans le cratère.
    /// </summary>
    public partial class RealmManager
    {
        void GoToVolcano()
        {
            if (!Depart()) return;
            area = new RealmArea("Le volcan", Origin, VolcanoArt.Ground(), VolcanoArt.W, VolcanoArt.Height);
            area.avoid = at => VolcanoArt.Lava(at - Origin);
            Vector2 o = area.origin, start = o + VolcanoArt.Trail[0] + new Vector2(0f, 1.2f);

            // Rien ne pousse sur le chemin, dans le cratère, au camp, à la forge, ni dans la lave
            void Road(Vector2 a, Vector2 b) { for (float t = 0f; t <= 1f; t += 0.1f) area.Reserve(o + Vector2.Lerp(a, b, t)); }
            for (int i = 0; i < VolcanoArt.Trail.Length - 1; i++) Road(VolcanoArt.Trail[i], VolcanoArt.Trail[i + 1]);
            Road(VolcanoArt.Trail[1], VolcanoArt.Forge);
            Road(VolcanoArt.Trail[2], VolcanoArt.Camp);
            for (float x = -12f; x <= 12f; x += 2f) for (float y = -6f; y <= 6f; y += 2f) area.Reserve(o + VolcanoArt.Crater + new Vector2(x, y));
            for (float x = -4f; x <= 4f; x += 2f) for (float y = -2f; y <= 2f; y += 2f) { area.Reserve(o + VolcanoArt.Camp + new Vector2(x, y)); area.Reserve(o + VolcanoArt.Forge + new Vector2(x, y)); }
            for (int x = 1; x < VolcanoArt.W; x++) for (int y = 1; y < VolcanoArt.Height; y++) if (VolcanoArt.Lava(new Vector2(x + 0.5f, y + 0.5f))) area.Reserve(o + new Vector2(x + 0.5f, y + 0.5f));
            foreach (var g in SideQuests.Givers) if (g.world == "volcan") area.Reserve(o + g.spot);

            BackPortal(start + new Vector2(-3f, 0f));
            area.PlaceSolid(VolcanoArt.Tent(), o + VolcanoArt.Camp + new Vector2(-1f, 1.2f), 3.8f, 1.6f);
            area.Glow(o + VolcanoArt.Camp + new Vector2(1.6f, -0.4f), new Color(1f, 0.7f, 0.4f), 3.4f);
            var forge = area.Place(VolcanoArt.AncientForge(), o + VolcanoArt.Forge, 4.6f);
            P.Prop(forge.gameObject, _ => "La forge ancienne : fondre et forger", p => { Tiers.OpenAncientForge(); return true; }, 2.6f);
            area.Glow(o + VolcanoArt.Forge + new Vector2(0f, 0.6f), new Color(1f, 0.5f, 0.2f), 5f);

            for (int i = 0; i < 10; i++) area.AddNode(6, ItemId.PierreFeu, "volcan" + i, null);
            area.Scatter(VolcanoArt.Rock(0), 16, true, 0.7f);
            area.Scatter(VolcanoArt.Rock(1), 18, true, 0.8f);
            area.Scatter(VolcanoArt.DeadTree(), 18, true, 0.4f);

            // La lave éclaire tout autour d'elle
            int lights = 0;
            for (int i = 0; i < 90 && lights < 16; i++)
            {
                var c = new Vector2(Random.Range(3f, VolcanoArt.W - 3f), Random.Range(3f, VolcanoArt.Height - 3f));
                if (!VolcanoArt.Lava(c)) continue;
                area.Glow(o + c, new Color(1f, 0.45f, 0.18f), 4.6f);
                lights++;
            }
            for (int i = 0; i < 9; i++) // les geysers
            {
                if (!area.RandomSpot(start, 8f, out var at) || VolcanoArt.Lava(at - o)) continue;
                if (Vector2.Distance(at, o + VolcanoArt.Camp) < 5f || Vector2.Distance(at, o + VolcanoArt.Forge) < 5f || Vector2.Distance(at, o + VolcanoArt.Crater) < 13f) continue;
                var go = new GameObject("Geyser");
                go.transform.SetParent(area.root, false);
                go.transform.position = at;
                go.AddComponent<Geyser>();
            }
            area.root.gameObject.AddComponent<LavaFloor>().origin = o;
            AddAltar(4, o + VolcanoArt.Crater + new Vector2(0f, 4.6f), 8, o + VolcanoArt.Crater);
            SideQuests.Populate("volcan", area.root, o);
            area.root.gameObject.AddComponent<RealmWeather>().ash = true;

            wildWorld = "volcan"; maxWild = 7; maxHostile = 5;
            hostileZone = new Rect(o.x + 3f, o.y + 18f, VolcanoArt.W - 6f, 12f);
            hostileHp = 2.2f;
            hostileDmg = 1.5f;
            Arrive(Place.Volcano, start, new Color(1f, 0.74f, 0.62f), 0.78f);
            for (int i = 0; i < 5; i++) SpawnWild(arrival: true);
            if (Discover(7)) P.Say("Kazan, le volcan", "L'air tremble, la cendre tombe comme de la neige. Ne marche pas dans la lave ! Une forge énorme gronde à l'est, quelqu'un campe à l'ouest. Tout en haut, dans le cratère, on entend une roue qui tourne.\n(G : retour au carrefour)", 10f);
            else GiftTalismans();
        }
    }

    /// <summary>Marcher dans la lave : ça brûle, et on avance au ralenti.</summary>
    public class LavaFloor : MonoBehaviour
    {
        public Vector2 origin;
        float next, nextBubble;

        void Update()
        {
            var p = P.Player;
            if (p == null || VillageGame.UIBlocking) return;
            Vector2 at = p.transform.position;
            if (Time.time > nextBubble) // la lave fait des bulles, près de toi
            {
                nextBubble = Time.time + 0.16f;
                Vector2 b = at + new Vector2(Random.Range(-9f, 9f), Random.Range(-6f, 6f));
                if (VolcanoArt.Lava(b - origin)) Sparkles.Burst(b, new[] { new Color(1f, 0.85f, 0.4f), new Color(1f, 0.5f, 0.2f) }, 2, 1.2f, 0.7f, -0.6f);
            }
            if (Time.time < next || !VolcanoArt.Lava(at - origin) || Arsenal.LavaProof) return;
            next = Time.time + 0.7f;
            p.Motor.Slow(0.8f);
            Sparkles.Burst(at, new[] { new Color(1f, 0.8f, 0.3f), new Color(1f, 0.4f, 0.15f) }, 8, 3f, 0.5f, 2f);
            p.GetComponent<PlayerHealth>()?.Hurt(2, at + new Vector2(0f, -0.3f));
            P.Toast("Aïe, ça brûle ! Sors de la lave.", 1.5f);
        }
    }

    /// <summary>Un geyser : il fume, puis il jaillit. Le cercle rouge prévient.</summary>
    public class Geyser : MonoBehaviour
    {
        float next;
        void Start() => next = Time.time + Random.Range(1f, 5f);

        void Update()
        {
            if (Time.time < next || P.Player == null) return;
            Vector2 at = transform.position;
            float d = Vector2.Distance(at, P.Player.transform.position);
            next = Time.time + Random.Range(3.5f, 6f);
            if (d > 11f || VillageGame.UIBlocking) return;
            Danger.Circle(at, 1.3f, 1.1f, 2, new Color(1f, 0.55f, 0.2f));
            Sparkles.Burst(at, new[] { new Color(0.8f, 0.75f, 0.75f) }, 8, 1f, 1.2f, -2f);
        }
    }
}
