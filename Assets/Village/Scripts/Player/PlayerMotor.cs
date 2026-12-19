using UnityEngine;

namespace Village.Player
{
    /// <summary>
    /// Déplace le personnage en vue de dessus, dans 8 directions, avec la physique 2D
    /// (il est bloqué par les arbres, les rochers et les bords de la carte).
    /// Il ne lit pas les touches lui-même : il reçoit une direction via SetMoveInput.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Déplacement")]
        [Tooltip("Vitesse en unités par seconde (1 unité = 1 tuile de 16 pixels).")]
        public float moveSpeed = 5f;

        [Tooltip("Temps pour atteindre la vitesse max / s'arrêter. 0 = instantané.")]
        [Range(0f, 0.3f)] public float smoothTime = 0.05f;

        [Header("Visuel (optionnel)")]
        [Tooltip("Le sprite du perso, retourné quand il va vers la gauche.")]
        public SpriteRenderer body;

        /// <summary>Direction demandée (longueur entre 0 et 1).</summary>
        public Vector2 MoveInput { get; private set; }

        /// <summary>Dernière direction regardée : utile pour les animations et pour savoir quoi récolter devant soi.</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;

        /// <summary>Vrai si le perso est en train de marcher.</summary>
        public bool IsMoving => MoveInput.sqrMagnitude > 0.01f;

        Rigidbody2D rb;
        Vector2 velocitySmoothing;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public void SetMoveInput(Vector2 input)
        {
            // Une diagonale au clavier vaut (1,1) : on la ramène à 1 pour ne pas aller plus vite en biais.
            MoveInput = Vector2.ClampMagnitude(input, 1f);

            if (IsMoving)
                Facing = MoveInput.normalized;
        }

        /// <summary>Se tourne sur place, sans avancer.</summary>
        public void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.01f) Facing = direction.normalized;
        }

        Vector2 knockVelocity;
        float knockUntil;

        /// <summary>Repousse le perso (coup reçu) pendant un court instant.</summary>
        public void Knockback(Vector2 velocity, float duration = 0.15f)
        {
            knockVelocity = velocity;
            knockUntil = Time.time + duration;
        }

        float slowUntil;

        /// <summary>Secondes de glisse en plus (sur la glace) : le perso met du temps à partir et à s'arrêter.</summary>
        public float slide;

        /// <summary>Change la vitesse voulue avant de bouger (la barque ne va que sur l'eau). Null = rien.</summary>
        public System.Func<Vector2, Vector2> steer;

        /// <summary>Englué ou gelé : deux fois moins vite, pendant un moment.</summary>
        public void Slow(float seconds) => slowUntil = Mathf.Max(slowUntil, Time.time + seconds);

        void FixedUpdate()
        {
            if (Time.time < knockUntil)
            {
                rb.linearVelocity = knockVelocity;
                velocitySmoothing = Vector2.zero;
                return;
            }

            Vector2 target = MoveInput * (Time.time < slowUntil ? moveSpeed * 0.5f : moveSpeed);
            if (steer != null) target = steer(target);
            float smooth = smoothTime + slide;
            rb.linearVelocity = smooth > 0f
                ? Vector2.SmoothDamp(rb.linearVelocity, target, ref velocitySmoothing, smooth, Mathf.Infinity, Time.fixedDeltaTime)
                : target;
            if (steer != null) rb.linearVelocity = steer(rb.linearVelocity); // même en glissant, pas de barque sur la terre
        }

        void LateUpdate()
        {
            if (body != null && Mathf.Abs(Facing.x) > 0.1f)
                body.flipX = Facing.x < 0f;
        }
    }
}
