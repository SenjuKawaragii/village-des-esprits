using UnityEngine;
using Village.Character;

namespace Village.Network
{
    /// <summary>
    /// Un autre joueur de la partie, vu sur cet écran : son perso suit en douceur la position reçue par le réseau,
    /// avec sa direction, sa marche et ses coups de sabre.
    /// Une petite flèche de sa couleur flotte au-dessus de sa tête (la même couleur que son nom dans la liste des joueurs).
    /// </summary>
    public class RemotePlayer : MonoBehaviour
    {
        public ulong clientId;
        public CharacterVisual visual;
        SpriteRenderer marker;

        Vector2 target;
        bool hasTarget;

        /// <summary>Une couleur par joueur.</summary>
        public static readonly Color[] Colors =
        {
            new Color(1f, 0.85f, 0.3f),   // hôte : or
            new Color(0.4f, 0.85f, 1f),   // bleu ciel
            new Color(1f, 0.5f, 0.75f),   // rose
            new Color(0.55f, 1f, 0.5f),   // vert
            new Color(0.8f, 0.6f, 1f),    // lilas
        };

        public static Color ColorOf(ulong id) => Colors[(int)(id % (ulong)Colors.Length)];

        /// <summary>Position reçue la plus récente (le perso affiché la rattrape en douceur).</summary>
        public Vector2 Position => hasTarget ? target : (Vector2)transform.position;
        public string PlayerName => visual != null && !string.IsNullOrEmpty(visual.Current.name) ? visual.Current.name : "Ami";

        // Dernier état reçu (l'hôte le renvoie aux autres invités)
        public int Dir { get; private set; }
        public bool Moving { get; private set; }
        public bool AttackingNow { get; private set; }

        public static RemotePlayer Create(ulong id, CharacterAppearance look, Transform parent)
        {
            var go = new GameObject($"Joueur {id}");
            go.transform.SetParent(parent);
            var rp = go.AddComponent<RemotePlayer>();
            rp.clientId = id;

            var body = VillageGame.Instance.CreateSprite("Corps", null, go.transform.position, go.transform);
            rp.visual = go.AddComponent<CharacterVisual>();
            rp.visual.target = body;
            rp.visual.external = true;

            // lit: false → visible même la nuit
            rp.marker = VillageGame.Instance.CreateSprite("Repère", MarkerSprite(), go.transform.position, go.transform, 55, lit: false);
            rp.marker.color = ColorOf(id);

            rp.SetLook(look);
            return rp;
        }

        static Sprite markerSprite;
        static Sprite MarkerSprite()
        {
            if (markerSprite != null) return markerSprite;
            // Petite flèche blanche pointée vers le bas (teintée ensuite à la couleur du joueur)
            var c = new PixelCanvas(7, 5);
            var white = PixelCanvas.Hex("ffffff");
            c.Rect(3, 1, 1, 1, white).Rect(2, 2, 3, 1, white).Rect(1, 3, 5, 1, white);
            return markerSprite = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Repère joueur", new Vector2(0.5f, 0f));
        }

        public void SetLook(CharacterAppearance look) => visual.Apply(look);

        public void SetState(Vector2 pos, int dir, bool moving, bool attacking)
        {
            Dir = dir;
            Moving = moving;
            AttackingNow = attacking;
            target = pos;
            if (!hasTarget) { transform.position = pos; hasTarget = true; }
            visual.externalFacing = CharacterVisual.DirVector(dir);
            visual.externalMoving = moving;
            if (attacking && !visual.Attacking) visual.PlayAttack(0.2f);
        }

        void Update()
        {
            if (hasTarget)
            {
                Vector2 p = transform.position;
                // Trop loin (évanouissement…) : on saute directement
                transform.position = Vector2.Distance(p, target) > 3f ? target : Vector2.Lerp(p, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }
            if (marker != null)
                marker.transform.localPosition = new Vector3(0f, 1.35f + Mathf.Round(Mathf.Sin(Time.time * 3f) * 1.5f) / 16f, 0f);
        }
    }
}
