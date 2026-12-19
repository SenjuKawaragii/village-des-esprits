using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;
using Village.Farming;
using Village.Player;

namespace Village.Plus
{
    /// <summary>
    /// Le campement (idée 10) : une tente fabriquée à l'établi, qu'on pose dehors où l'on veut, et qu'on déplace
    /// autant de fois qu'on veut (il n'y en a qu'un). On y dort comme dans un lit, son feu réchauffe dans les neiges
    /// (voir BiomeLife), et la pierre-renard peut y emmener. La place est gardée dans la sauvegarde (campSet, campX, campY).
    /// </summary>
    public class Camp : MonoBehaviour
    {
        static Camp instance;
        GameObject tent;

        public static bool Has => P.S != null && P.S.campSet;
        public static Vector2 Spot => new Vector2(P.S.campX, P.S.campY);
        /// <summary>Devant la tente : là où l'on arrive en voyage.</summary>
        public static Vector2 Front => Spot + new Vector2(0f, -1.3f);

        /// <summary>Le joueur est-il près du campement ?</summary>
        public static bool Near(Vector2 p, float radius) => Has && P.Outside && Vector2.Distance(p, Spot) < radius;

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            // Posé dès que la partie a commencé (et refait après un chargement)
            if (tent == null && P.Started && Has) Build();
        }

        /// <summary>Nouvelle partie ou chargement.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            if (instance.tent != null) Destroy(instance.tent);
            instance.tent = null;
        }

        /// <summary>Pose (ou déplace) le campement devant le joueur.</summary>
        public static void Pitch(PlayerInteractor p)
        {
            if (instance == null || p == null) return;
            if (!P.Outside) { P.Toast("Le campement se pose dehors, en plein air."); return; }
            if (Boat.Riding) { P.Toast("Pas de tente sur une barque !"); return; }
            Vector2 at = (Vector2)p.transform.position + p.Motor.Facing * 1.6f;
            if (!Free(at)) { P.Toast("Pas assez de place ici pour la tente (il faut un sol plat et dégagé)."); return; }
            bool moved = Has;
            P.S.campSet = true;
            P.S.campX = at.x;
            P.S.campY = at.y;
            Refresh();
            instance.Build();
            AudioManager.Play(Sfx.Build);
            Sparkles.Burst(at + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.8f, 0.5f), Color.white }, 16, 3f, 0.6f);
            P.Toast(moved ? "Le campement est déplacé ici." : "Campement posé ! On y dort n'importe où, et la pierre-renard peut t'y emmener.", 4f);
        }

        static bool Free(Vector2 at)
        {
            if (Mathf.Abs(at.x) > BigMap.Half - 3f || Mathf.Abs(at.y) > BigMap.Half - 3f) return false;
            foreach (var d in new[] { Vector2.zero, new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1.3f) })
            {
                var g = BiomeMap.GroundAt(at + d);
                if (BiomeMap.Liquid(g) || g == Ground.Mouvant) return false;
            }
            foreach (var c in Physics2D.OverlapBoxAll(at + new Vector2(0f, 0.6f), new Vector2(2.4f, 1.6f), 0f))
                if (c != null && !c.isTrigger && c.attachedRigidbody == null) return false;
            return true;
        }

        void Build()
        {
            Vector2 at = Spot;
            tent = new GameObject("Campement");
            tent.transform.SetParent(transform, false);
            tent.transform.position = at;
            var sr = P.Game.CreateSprite("Tente", BiomeLifeArt.Tent(), at, tent.transform);
            P.Solid(sr.gameObject, 1.6f, 0.6f);
            var bed = sr.gameObject.AddComponent<Interiors.Bed>();
            bed.comfort = 12; // moins bien qu'une bonne chambre, mieux que rien
            var fire = P.Game.CreateSprite("Feu de camp", BiomeLifeArt.Campfire(), at + new Vector2(1.7f, -0.6f), tent.transform);
            P.Solid(fire.gameObject, 0.6f, 0.3f);
            NightLight.Create(fire.transform, new Vector3(0f, 0.4f, 0f), new Color(1f, 0.65f, 0.35f), 4f, 1f);
        }
    }
}
