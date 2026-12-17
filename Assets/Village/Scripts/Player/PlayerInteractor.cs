using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Village.Building;
using Village.UI;

namespace Village.Player
{
    /// <summary>
    /// Ce que le joueur fait avec le bouton d'action (E, clic gauche, bouton Y/Triangle de la manette, bouton "Action" sur mobile) :
    /// couper un arbre, casser un rocher, planter, arroser, récolter, poser un bâtiment…
    /// Il vise la case indiquée par le petit cadre : sous la souris, sous le doigt, ou juste devant le perso
    /// (au clavier et à la manette). Le cadre reste toujours à portée de main.
    /// Gère aussi le choix de l'objet en main (touches 1 à 0, molette, gâchettes LB/RB).
    /// </summary>
    [RequireComponent(typeof(PlayerMotor), typeof(Inventory))]
    public class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Distance de la case visée devant le perso.")]
        public float reach = 0.75f;

        public Inventory Inventory { get; private set; }
        public PlayerMotor Motor { get; private set; }

        /// <summary>L'objet visé en ce moment (peut être null).</summary>
        public IInteractable Current { get; private set; }

        InputAction interactAction, attackAction;
        SpriteRenderer cursor;
        readonly Collider2D[] hits = new Collider2D[32];

        // ------------------------------------------------------------------ Viser à la souris ou au doigt

        /// <summary>Jusqu'où on peut viser, depuis les pieds du perso.</summary>
        const float AimReach = 1.45f;

        bool mouseAim, touchAim;
        Vector2 aim;                        // le point montré par la souris ou le doigt
        float mouseMoved, touchedAt = -9f;
        int finger;                         // le doigt posé sur le monde (0 = aucun)
        bool tapped;                        // un doigt vient de toucher le monde

        bool Pointing => mouseAim || touchAim;
        Vector2 Me => (Vector2)transform.position + new Vector2(0f, 0.25f);

        /// <summary>Un doigt est posé sur le monde (pour creuser sans s'arrêter).</summary>
        public bool FingerDown => finger != 0;

        static readonly List<RaycastResult> over = new List<RaycastResult>();

        /// <summary>Ce point de l'écran est-il sur un bouton, une fenêtre ou le joystick ?</summary>
        public static bool OverUI(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            over.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, over);
            return over.Count > 0;
        }

        static Vector2 World(Vector2 screen)
        {
            var cam = Camera.main;
            return cam != null ? (Vector2)cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)) : Vector2.zero;
        }

        void ReadPointer(bool off)
        {
            tapped = false;
            if (off) { mouseAim = touchAim = false; finger = 0; return; }
            float now = Time.unscaledTime;

            var screen = Touchscreen.current;
            if (screen != null)
            {
                bool held = false;
                foreach (var t in screen.touches)
                {
                    if (t.press.wasPressedThisFrame)
                    {
                        Vector2 at = t.position.ReadValue();
                        if (OverUI(at)) continue;
                        finger = t.touchId.ReadValue();
                        tapped = touchAim = held = true;
                        mouseAim = false;
                        aim = World(at);
                    }
                    else if (finger != 0 && t.touchId.ReadValue() == finger && t.press.isPressed)
                    {
                        held = true;
                        aim = World(t.position.ReadValue()); // le doigt glisse : le cadre suit
                    }
                }
                if (held) touchedAt = now; else finger = 0;
            }
            // Dès qu'on marche, le cadre revient devant le perso
            if (touchAim && finger == 0 && Motor.IsMoving && now - touchedAt > 0.35f) touchAim = false;

            var mouse = Mouse.current;
            if (mouse == null || now - touchedAt < 0.6f) return; // certains écrans tactiles imitent aussi une souris
            if (mouse.delta.ReadValue().sqrMagnitude > 0.5f || mouse.leftButton.isPressed) { mouseAim = true; touchAim = false; mouseMoved = now; }
            else if (mouseAim && Motor.IsMoving && now - mouseMoved > 0.6f) mouseAim = false;
            if (mouseAim) aim = World(mouse.position.ReadValue());
        }

        /// <summary>Se tourne vers ce qu'on montre, avant d'agir.</summary>
        public void FaceAim()
        {
            if (Pointing && Vector2.Distance(aim, Me) > 0.3f) Motor.Face(aim - Me);
        }

        /// <summary>Le point visé : sous la souris ou le doigt (à portée de main), sinon devant les pieds du perso.</summary>
        public Vector2 TargetPoint
        {
            get
            {
                if (Pointing) return Me + Vector2.ClampMagnitude(aim - Me, AimReach);
                Vector2 f = Motor.Facing;
                // On vise la case voisine : on arrondit la direction aux 4 directions principales.
                Vector2 dir = Mathf.Abs(f.x) > Mathf.Abs(f.y) ? new Vector2(Mathf.Sign(f.x), 0f) : new Vector2(0f, Mathf.Sign(f.y));
                return (Vector2)transform.position + new Vector2(0f, 0.25f) + dir * reach;
            }
        }

        public Vector2Int TargetCell => VillageGame.Cell(TargetPoint);

        Combat.PlayerCombat combat;
        Combat.PlayerHealth health;
        Character.CharacterVisual visual;

        void Awake()
        {
            Inventory = GetComponent<Inventory>();
            Motor = GetComponent<PlayerMotor>();
            combat = GetComponent<Combat.PlayerCombat>();
            health = GetComponent<Combat.PlayerHealth>();
            visual = GetComponent<Character.CharacterVisual>();
        }

        void Start()
        {
            var actions = InputSystem.actions;
            if (actions != null)
            {
                interactAction = actions.FindAction("Player/Interact");
                attackAction = actions.FindAction("Player/Attack");
                interactAction?.Enable();
                attackAction?.Enable();
            }

            cursor = VillageGame.Instance.CreateSprite("Case visée", GameArt.Cursor(), Vector3.zero, null, 50, lit: false);
        }

        void Update()
        {
            bool blocked = VillageGame.UIBlocking;
            bool building = BuildMode.Instance != null && BuildMode.Instance.HasSelection;

            UpdateHotbarKeys(blocked);
            ReadPointer(blocked || building);
            picked = null;
            Current = blocked || building ? null : FindTarget();

            // Cadre sur la case visée, doré quand il y a quelque chose à faire
            var cell = picked.HasValue ? VillageGame.Cell(picked.Value) : TargetCell;
            cursor.color = Current != null ? new Color(1f, 0.85f, 0.4f) : Color.white;
            cursor.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
            cursor.enabled = !blocked && !building;

            Guest = blocked || building ? null : FindGuest();
            if (Guest != null) HUD.Instance?.SetHint(Guest.WelcomeHint, "H");
            else HUD.Instance?.SetHint(Current?.Hint(this));
            if (Guest != null && (Plus.P.Pressed("h") || (Gamepad.current != null && Gamepad.current.leftStickButton.wasPressedThisFrame))) { Welcome(); return; }
            if (!blocked && ActionPressed())
                Use();
        }

        /// <summary>La personne à accueillir, juste à côté (null = personne).</summary>
        public Villagers.IWelcome Guest { get; private set; }

        /// <summary>Touche H, ou bouton « Accueillir » de l'écran tactile.</summary>
        public void Welcome()
        {
            if (Guest == null || VillageGame.UIBlocking) return;
            var g = Guest;
            Guest = null;
            g.Welcome(this);
        }

        Villagers.IWelcome FindGuest()
        {
            Vector2 me = (Vector2)transform.position + new Vector2(0f, 0.25f);
            int n = Physics2D.OverlapCircle(me, 1.5f, ContactFilter2D.noFilter, hits);
            Villagers.IWelcome best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var g = hits[i].GetComponentInParent<Villagers.IWelcome>();
                if (g == null || g.WelcomeHint == null) continue;
                float d = Vector2.Distance(me, hits[i].bounds.center);
                if (d < bestDist) { bestDist = d; best = g; }
            }
            return best;
        }

        bool ActionPressed()
        {
            if (tapped) return true; // un doigt sur le monde
            if (interactAction != null && interactAction.WasPressedThisFrame()) return true;

            // Clic gauche : seulement si on ne clique pas sur un bouton de l'interface.
            if (attackAction != null && attackAction.WasPressedThisFrame())
            {
                if (attackAction.activeControl?.device is Touchscreen touch) // le doigt est déjà lu dans ReadPointer, sauf quand on construit
                    return BuildMode.Instance != null && BuildMode.Instance.HasSelection && !OverUI(touch.primaryTouch.position.ReadValue());
                if (Time.unscaledTime - touchedAt < 0.6f && attackAction.activeControl?.device is Mouse) return false;
                return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
            }

            return false;
        }

        /// <summary>Le bouton d'action. Appelé aussi par le bouton "Action" de l'écran tactile.</summary>
        public void Use()
        {
            if (VillageGame.UIBlocking) return;

            if (BuildMode.Instance != null && BuildMode.Instance.HasSelection)
            {
                BuildMode.Instance.TryPlace();
                return;
            }

            FaceAim();

            // 0. Un talisman en main dans le monde sauvage : on le lance
            if (Realms.RealmManager.TryThrowTalisman(this)) return;

            // Une arme, un feu d'artifice ou une boule de neige en main
            if (Plus.Weapons.TryUse(this)) return;

            // Sur téléphone : le coup part tout seul vers l'ennemi le plus proche
            if (TouchPlay && combat != null && combat.SwingAtNearest(1.9f)) return;

            // 1. Un yokai à portée : coup de sabre
            if (combat != null && combat.EnemyInReach())
            {
                combat.Swing();
                return;
            }

            // 2. Quelque chose à faire devant soi (couper, planter, parler…)
            if (Current != null)
            {
                if (Current is Harvestable) visual?.PlayAttack(0.18f);
                Current.Interact(this);
                return;
            }

            // 3. Blessé avec un radis en main : on le mange
            if (health != null && health.TryEat(Inventory)) return;

            // 4. Sinon : coup de sabre dans le vide
            combat?.Swing();
        }

        Vector2? picked; // la place de ce qu'on montre, quand on a cliqué sur le haut de son image

        /// <summary>On montre le haut d'un arbre, la tête de quelqu'un, un toit… : c'est bien lui qu'on vise, s'il est à côté.</summary>
        IInteractable PickByImage()
        {
            int n = Physics2D.OverlapCircle(Me, 1.2f, ContactFilter2D.noFilter, hits);
            IInteractable best = null;
            float front = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var it = hits[i].GetComponentInParent<IInteractable>();
                if (it == null || it.Hint(this) == null) continue;
                var sr = ((Component)it).GetComponentInChildren<SpriteRenderer>();
                if (sr == null || sr.sprite == null) continue;
                var b = sr.bounds;
                if (aim.x < b.min.x || aim.x > b.max.x || aim.y < b.min.y || aim.y > b.max.y) continue;
                float y = sr.transform.position.y;
                if (y >= front) continue;
                front = y;
                best = it;
                picked = hits[i].ClosestPoint(Me + Vector2.ClampMagnitude(aim - Me, AimReach));
            }
            return best;
        }

        IInteractable FindTarget()
        {
            bool far = Pointing && Vector2.Distance(aim, Me) > AimReach;
            if (far)
            {
                var shown = PickByImage();
                if (shown != null) return shown;
            }
            Vector2 p = TargetPoint;
            int n = Physics2D.OverlapCircle(p, 0.45f, ContactFilter2D.noFilter, hits);

            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var it = hits[i].GetComponentInParent<IInteractable>();
                if (it == null || it.Hint(this) == null) continue;
                float d = Vector2.Distance(p, hits[i].bounds.center);
                if (d < bestDist) { bestDist = d; best = it; }
            }
            // Sur téléphone, viser est plus dur : on prend aussi ce qui est juste à côté
            if (best == null && Pointing && !far) best = PickByImage();
            if (best == null && TouchPlay && (!touchAim || far))
            {
                Vector2 me = (Vector2)transform.position + new Vector2(0f, 0.25f);
                n = Physics2D.OverlapCircle(me, 1.15f, ContactFilter2D.noFilter, hits);
                for (int i = 0; i < n; i++)
                {
                    var it = hits[i].GetComponentInParent<IInteractable>();
                    if (it == null || it.Hint(this) == null) continue;
                    float d = Vector2.Distance(me, hits[i].bounds.center);
                    if (d < bestDist) { bestDist = d; best = it; }
                }
            }
            return best;
        }

        static bool TouchPlay => HUD.Instance != null && HUD.Instance.Touch;

        /// <summary>Ce que fera le bouton Action (écrit dessus, sur téléphone).</summary>
        public string ActionLabel
        {
            get
            {
                if (BuildMode.Instance != null && BuildMode.Instance.HasSelection) return "Poser";
                if (Plus.Weapons.Nearest(transform.position, 1.9f) != null) return "Frapper";
                string hint = Current?.Hint(this);
                if (!string.IsNullOrEmpty(hint))
                {
                    string word = hint.Split(' ', ':', '(')[0];
                    return word.Length <= 11 && (word.EndsWith("er") || word.EndsWith("ir") || word.EndsWith("re")) ? word : "Utiliser";
                }
                var item = Inventory.SelectedItem;
                if (item == ItemId.FeuArtifice) return "Allumer";
                if (Plus.Weapons.IsWeapon(item)) return "Attaquer";
                if (Plus.Gadgets.Is(item)) return "Utiliser";
                if (health != null && !health.IsFull && (item == ItemId.Radis || item == ItemId.Soupe || item == ItemId.Ragout || item == ItemId.Sushi || item == ItemId.Poisson || item == ItemId.FleurDeLune || item == ItemId.Onigiri || item == ItemId.Dango)) return "Manger";
                return "Action";
            }
        }

        void UpdateHotbarKeys(bool blocked)
        {
            if (blocked) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                for (int i = 0; i < Inventory.SlotCount; i++)
                {
                    var key = i == 9 ? kb.digit0Key : kb[Key.Digit1 + i];
                    if (key.wasPressedThisFrame) Inventory.Select(i);
                }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.1f && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) { }
                else if (scroll > 0.1f) Inventory.Select(Inventory.Selected - 1);
                else if (scroll < -0.1f) Inventory.Select(Inventory.Selected + 1);
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame) Inventory.Select(Inventory.Selected - 1);
                if (pad.rightShoulder.wasPressedThisFrame) Inventory.Select(Inventory.Selected + 1);
            }
        }
    }
}
