using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Player;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Spirits
{
    /// <summary>
    /// La monture : à partir de cinq queues, Kurama grandit et te porte sur son dos (touche Y, son menu, ou le bouton du téléphone).
    /// On va beaucoup plus vite. On descend tout seul quand on attaque, quand on est touché, ou quand on entre quelque part.
    /// </summary>
    public class Mount : MonoBehaviour
    {
        public const int TailsNeeded = 5;
        const float Seat = 0.82f, Size = 1.75f;

        static Mount instance;
        public static bool On { get; private set; }
        public static float Speed => On ? 1.6f : 1f;
        public static float Scale => Size;

        Transform body;
        Vector3 bodyHome;
        CharacterVisual visual;
        PlayerHealth health;
        int quarters;
        float nextDust;

        void Awake() { instance = this; On = false; }
        void OnDestroy() { if (instance == this) { instance = null; On = false; } }

        public static bool Unlocked => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended && KitsuPowers.Tails >= TailsNeeded;

        /// <summary>Un endroit où l'on peut monter : dehors, au village ou dans un grand monde.</summary>
        static bool Room
        {
            get
            {
                if (P.Outside) return true;
                if (!RealmManager.InRealm) return false;
                switch (RealmManager.Instance.Where)
                {
                    case RealmManager.Place.Wild: case RealmManager.Place.Mountain: case RealmManager.Place.City: case RealmManager.Place.Sea: case RealmManager.Place.Volcano: case RealmManager.Place.Hub: return true;
                    default: return false;
                }
            }
        }

        public static void Toggle()
        {
            if (instance == null || P.Player == null || VillageGame.UIBlocking) return;
            if (On) { instance.Down(); return; }
            if (SpiritCompanion.Instance == null || !SpiritCompanion.Instance.Befriended) { P.Toast("Il te faut d'abord un ami à quatre pattes…"); return; }
            if (KitsuPowers.Tails < TailsNeeded) { P.Toast($"Kurama est encore trop petit pour te porter. Il lui faut {TailsNeeded} queues (il en a {KitsuPowers.Tails}).", 4f); return; }
            if (!Room) { P.Toast("Pas assez de place ici pour monter sur Kurama."); return; }
            instance.Up();
        }

        void Up()
        {
            visual = P.Player.GetComponent<CharacterVisual>();
            if (visual == null || visual.target == null || visual.target.transform == P.Player.transform) return;
            health = P.Player.GetComponent<PlayerHealth>();
            quarters = health != null ? health.Quarters : 0;
            body = visual.target.transform;
            bodyHome = body.localPosition;
            body.localPosition = bodyHome + new Vector3(0f, Seat, 0f);
            On = true;
            KitsuPowers.Apply();
            AudioManager.Play(Sfx.Spirit);
            Puff();
        }

        public static void Dismount() { if (On && instance != null) instance.Down(); }

        void Down()
        {
            On = false;
            if (body != null) body.localPosition = bodyHome;
            body = null;
            KitsuPowers.Apply();
            if (P.Player != null) Puff();
        }

        static void Puff() => Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 0.5f), new[] { new Color(1f, 0.7f, 0.35f), new Color(1f, 0.9f, 0.6f), Color.white }, 20, 4f, 0.6f, -1f);

        void Update()
        {
            if (!P.Started || P.Player == null) return;
            bool free = !VillageGame.UIBlocking && (BuildMode.Instance == null || !BuildMode.Instance.HasSelection);
            if (free && P.Pressed("y")) Toggle();
            HUD.Instance?.ShowMount(Unlocked && (On || Room));
            if (!On) return;
            bool hurt = health != null && health.Quarters < quarters;
            if (health != null) quarters = health.Quarters;
            if (!Unlocked || !Room || hurt || (visual != null && visual.Attacking) || SceneUI.Playing) { Down(); return; }
            if (P.Player.Motor.IsMoving && Time.time > nextDust)
            {
                nextDust = Time.time + 0.16f;
                Sparkles.Burst((Vector2)P.Player.transform.position - P.Player.Motor.Facing * 0.6f, new[] { new Color(1f, 0.62f, 0.25f), new Color(1f, 0.85f, 0.45f) }, 2, 1.2f, 0.45f, -1.5f);
            }
        }
    }
}
