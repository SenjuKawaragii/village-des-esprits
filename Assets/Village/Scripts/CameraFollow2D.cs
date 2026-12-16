using UnityEngine;

namespace Village
{
    /// <summary>
    /// Caméra qui suit le joueur en douceur.
    /// Le rendu reste net en pixel art grâce au composant Pixel Perfect Camera posé sur la même caméra.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Tooltip("Ce que la caméra suit. En multijoueur, le joueur local s'assignera ici.")]
        public Transform target;

        [Tooltip("Temps de rattrapage. Plus c'est petit, plus la caméra colle au joueur.")]
        [Range(0f, 1f)] public float smoothTime = 0.15f;

        [Tooltip("Décalage par rapport à la cible (ex : regarder un peu au-dessus du perso).")]
        public Vector2 offset = new Vector2(0f, 0.5f);

        [Header("Limites de la carte (optionnel)")]
        public bool useBounds = true;
        public Rect bounds = new Rect(-20f, -20f, 40f, 40f);

        Vector3 velocity;
        Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void Start()
        {
            if (target != null)
                transform.position = ComputeTargetPosition();
        }

        /// <summary>Place la caméra tout de suite sur la cible (après un voyage d'un monde à l'autre).</summary>
        public void Snap()
        {
            velocity = shown = Vector3.zero;
            if (target != null) transform.position = ComputeTargetPosition();
        }

        static float shake;
        Vector3 shown; // le décalage du tremblement, déjà ajouté à la caméra

        /// <summary>Un petit tremblement (coup porté, coup reçu), en cases.</summary>
        public static void Shake(float amount) => shake = Mathf.Max(shake, amount);

        void LateUpdate()
        {
            if (target == null)
                return;

            transform.position -= shown;
            transform.position = Vector3.SmoothDamp(transform.position, ComputeTargetPosition(), ref velocity, smoothTime);
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.7f);
            shown = shake > 0.01f && Time.timeScale > 0f ? (Vector3)(Random.insideUnitCircle * shake) : Vector3.zero;
            transform.position += shown;
        }

        Vector3 ComputeTargetPosition()
        {
            Vector3 p = (Vector2)target.position + offset;

            if (useBounds && cam != null && cam.orthographic)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                p.x = bounds.width > halfW * 2f ? Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW) : bounds.center.x;
                p.y = bounds.height > halfH * 2f ? Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH) : bounds.center.y;
            }

            p.z = transform.position.z;
            return p;
        }
    }
}
