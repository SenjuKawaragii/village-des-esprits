using UnityEngine;
using Village.Audio;
using Village.Plus;

namespace Village.Decor
{
    /// <summary>
    /// La barque de la côte (idée 5) : elle attend au ponton, dans la baie. On monte dedans, on navigue sur la mer
    /// (elle ne va que sur l'eau salée) jusqu'aux trois îles du large, et on descend en poussant vers la terre.
    /// Elle reste là où on l'a laissée (sauvegarde : boatX, boatY ; 0,0 = au ponton).
    /// </summary>
    public class Boat : MonoBehaviour
    {
        static Boat instance;

        /// <summary>Le joueur est dans la barque.</summary>
        public static bool Riding => instance != null && instance.riding;

        static readonly Vector2 Dock = BiomeMap.Pier + new Vector2(2.7f, 0f);

        SpriteRenderer boat;
        CircleCollider2D trigger;
        bool riding;
        float pushing;      // depuis combien de temps on pousse contre la terre
        float offWater;     // depuis combien de temps on n'est plus sur l'eau (voyage, chargement…)
        Collider2D ignored;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Start()
        {
            var pier = P.Game.CreateSprite("Ponton", BiomeLifeArt.Pier(), BiomeMap.Pier, transform, -60);
            pier.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        /// <summary>Nouvelle partie ou chargement : on descend, et la barque revient à sa place enregistrée.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            if (instance.riding) instance.Release();
            if (instance.boat != null) Destroy(instance.boat.gameObject);
            instance.boat = null;
        }

        static Vector2 Parked => P.S.boatX == 0f && P.S.boatY == 0f ? Dock : new Vector2(P.S.boatX, P.S.boatY);

        void Update()
        {
            if (!P.Started) return;
            var p = P.Player;
            if (p == null) return;
            if (boat == null) Build();
            Vector2 me = p.transform.position;

            if (!riding)
            {
                // Une partie enregistrée en pleine mer : on se retrouve dans la barque
                if (P.Outside && Deep(me)) Board(p, false);
                return;
            }

            boat.flipX = p.Motor.Facing.x < -0.1f;
            // Emmené ailleurs (pierre-renard, maison, donjon…) : la barque rentre au ponton
            bool onWater = P.Outside && BiomeMap.GroundAt(me) == Ground.Mer;
            offWater = onWater ? 0f : offWater + Time.deltaTime;
            if (offWater > 0.5f) { Release(); Park(Dock); return; }

            // Pousser contre la terre un petit moment : on descend
            Vector2 input = p.Motor.MoveInput;
            if (input.sqrMagnitude > 0.2f && Blocked(me, input)) pushing += Time.deltaTime;
            else pushing = 0f;
            if (pushing > 0.35f) TryLand(p, input);
        }

        void Build()
        {
            boat = P.Game.CreateSprite("Barque", BiomeLifeArt.Boat(), Parked, transform);
            trigger = boat.gameObject.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 2f;
            var prop = boat.gameObject.AddComponent<Story.StoryProp>();
            prop.hint = p => riding ? null : "Monter dans la barque";
            prop.use = p => { if (!riding) Board(p, true); return true; };
        }

        static bool Sea(Vector2 p) => BiomeMap.GroundAt(p) == Ground.Mer;

        /// <summary>En pleine eau (pas juste au bord).</summary>
        static bool Deep(Vector2 p) => Sea(p) && Sea(p + new Vector2(0.8f, 0f)) && Sea(p - new Vector2(0.8f, 0f)) && Sea(p + new Vector2(0f, 0.8f)) && Sea(p - new Vector2(0f, 0.8f));

        static bool Blocked(Vector2 me, Vector2 dir)
        {
            bool bx = Mathf.Abs(dir.x) > 0.3f && !Sea(me + new Vector2(Mathf.Sign(dir.x) * 0.7f, 0f));
            bool by = Mathf.Abs(dir.y) > 0.3f && !Sea(me + new Vector2(0f, Mathf.Sign(dir.y) * 0.7f));
            bool mx = Mathf.Abs(dir.x) > 0.3f, my = Mathf.Abs(dir.y) > 0.3f;
            return (mx || my) && (!mx || bx) && (!my || by);
        }

        void Board(Player.PlayerInteractor p, bool hop)
        {
            if (Plus.Zones.InZone || !P.Outside) return;
            var col = Biomes.WaterCollider;
            if (col == null) return;
            riding = true;
            pushing = offWater = 0f;
            ignored = col;
            foreach (var c in p.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(c, col, true);
            if (hop)
            {
                // On saute dedans : le joueur va où était la barque
                P.Teleport(boat.transform.position);
            }
            boat.transform.SetParent(p.transform, false);
            boat.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            trigger.enabled = false;
            p.Motor.steer = Steer;
            AudioManager.Play(Sfx.Water);
            if (hop) P.Toast("En barque ! Pousse contre la terre pour descendre. Les îles sont au large, vers l'est.", 4f);
        }

        /// <summary>La barque ne va que sur la mer : on garde seulement les directions où il y a de l'eau.</summary>
        Vector2 Steer(Vector2 v)
        {
            var p = P.Player;
            if (p == null) return v;
            Vector2 me = p.transform.position;
            if (v.x != 0f && !Sea(me + new Vector2(Mathf.Sign(v.x) * 0.55f, 0f))) v.x = 0f;
            if (v.y != 0f && !Sea(me + new Vector2(0f, Mathf.Sign(v.y) * 0.55f))) v.y = 0f;
            return v;
        }

        void TryLand(Player.PlayerInteractor p, Vector2 dir)
        {
            pushing = 0f;
            dir = dir.normalized;
            Vector2 me = p.transform.position;
            for (float k = 1f; k <= 3f; k += 0.5f)
            {
                Vector2 to = me + dir * k;
                var g = BiomeMap.GroundAt(to);
                if (BiomeMap.Solid(g) || g == Ground.Mouvant || BiomeMap.Blocked(to)) continue;
                bool solid = false;
                foreach (var c in Physics2D.OverlapCircleAll(to, 0.4f))
                    if (c != null && !c.isTrigger && c.attachedRigidbody == null) { solid = true; break; }
                if (solid) continue;
                Release();
                Park(me);
                P.Teleport(to);
                AudioManager.Play(Sfx.Water);
                return;
            }
        }

        /// <summary>Le joueur descend : il ne passe plus sur l'eau.</summary>
        void Release()
        {
            riding = false;
            var p = P.Player;
            if (p != null)
            {
                if (p.Motor != null && p.Motor.steer == (System.Func<Vector2, Vector2>)Steer) p.Motor.steer = null;
                if (ignored != null) foreach (var c in p.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(c, ignored, false);
            }
            ignored = null;
            if (boat != null)
            {
                boat.transform.SetParent(transform, true);
                trigger.enabled = true;
            }
        }

        void Park(Vector2 at)
        {
            if (boat == null) return;
            boat.transform.position = at;
            boat.flipX = false;
            P.S.boatX = at.x;
            P.S.boatY = at.y;
        }
    }
}
