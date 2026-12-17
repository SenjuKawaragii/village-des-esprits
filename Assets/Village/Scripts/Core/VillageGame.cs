using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Le "chef d'orchestre" de la scène : réglages communs et petites fonctions utiles à tous les scripts.
    /// Il y en a un seul, sur l'objet "Jeu" de la scène.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class VillageGame : MonoBehaviour
    {
        public static VillageGame Instance { get; private set; }

        [Tooltip("Matériau des sprites qui réagit aux lumières 2D (jour/nuit, lanternes). Rempli par l'outil Village.")]
        public Material spriteLitMaterial;

        [Tooltip("La carte va de -mapHalfSize à +mapHalfSize sur X et Y.")]
        public float mapHalfSize = 40f;

        [Tooltip("Le joueur local.")]
        public Player.PlayerInteractor player;

        static readonly HashSet<object> blockers = new HashSet<object>();

        /// <summary>Vrai quand un menu plein écran est ouvert : le perso ne bouge plus et n'agit plus.</summary>
        public static bool UIBlocking => blockers.Count > 0;

        public static void SetBlocking(object owner, bool block)
        {
            if (block) blockers.Add(owner);
            else blockers.Remove(owner);
        }

        static int escapeFrame = -1;

        /// <summary>Un menu a utilisé la touche Échap cette image : le menu pause ne doit pas s'ouvrir en plus.</summary>
        public static void ConsumeEscape() => escapeFrame = Time.frameCount;
        public static bool EscapeConsumed => escapeFrame == Time.frameCount;

        void Awake()
        {
            Instance = this;
            blockers.Clear();
            BigMap.Grow(this); // 300 × 300 cases, avant que le reste démarre
        }

        /// <summary>Crée un objet avec un sprite, prêt pour la vue de dessus (tri par la position des pieds, lumières 2D).</summary>
        /// <param name="lit">false = toujours visible même la nuit (curseur, fantôme de construction…).</param>
        public SpriteRenderer CreateSprite(string name, Sprite sprite, Vector3 position, Transform parent = null, int sortingOrder = 0, bool lit = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            if (lit) UseLitMaterial(sr);
            return sr;
        }

        public void UseLitMaterial(SpriteRenderer sr)
        {
            if (spriteLitMaterial != null) sr.sharedMaterial = spriteLitMaterial;
        }

        public bool InsideMap(Vector2 p, float margin = 0f)
        {
            float m = mapHalfSize - margin;
            return p.x >= -m && p.x <= m && p.y >= -m && p.y <= m;
        }

        /// <summary>Case de la grille (1 case = 1 tuile) qui contient ce point.</summary>
        public static Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
    }
}
