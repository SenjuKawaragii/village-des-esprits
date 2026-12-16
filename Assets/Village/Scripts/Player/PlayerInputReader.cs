using UnityEngine;
using UnityEngine.InputSystem;

namespace Village.Player
{
    /// <summary>
    /// Lit les contrôles du joueur (clavier, manette, joystick tactile) et les transmet au PlayerMotor.
    /// Séparé du déplacement pour le multijoueur : plus tard, seul le joueur local lira ses contrôles,
    /// les autres joueurs seront déplacés par le réseau.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public class PlayerInputReader : MonoBehaviour
    {
        [Tooltip("Décocher pour un joueur qui n'est pas contrôlé sur cette machine (multijoueur).")]
        public bool isLocalPlayer = true;

        PlayerMotor motor;
        InputAction moveAction;

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
        }

        void OnEnable()
        {
            // Actions du projet : Assets/InputSystem_Actions.inputactions (carte "Player", action "Move").
            // Move est déjà relié à ZQSD/WASD, aux flèches, au stick gauche de la manette
            // et donc aussi au joystick tactile (qui imite un stick de manette).
            var actions = InputSystem.actions;
            moveAction = actions != null ? actions.FindAction("Player/Move") : null;
            if (moveAction == null)
            {
                Debug.LogError("[Village] Action 'Player/Move' introuvable. Vérifie Project Settings > Input System Package > Project-wide Actions.");
                return;
            }
            moveAction.Enable();
        }

        void Update()
        {
            if (!isLocalPlayer || moveAction == null)
                return;

            // Menu ouvert (création du perso…) : le perso ne bouge pas, même si on tape ZQSD dans un champ texte.
            Vector2 input = VillageGame.UIBlocking ? Vector2.zero : moveAction.ReadValue<Vector2>();
            if (input.sqrMagnitude < 0.01f)
            {
                walking = false;
                held = 0f;
                motor.SetMoveInput(Vector2.zero);
                return;
            }
            if (!walking)
            {
                // À l'arrêt, une petite pression tourne le perso sur place ; il ne marche que si on insiste
                if (held == 0f) turning = Vector2.Dot(input.normalized, motor.Facing) < 0.9f;
                held += Time.deltaTime;
                motor.Face(input);
                bool nudge = input.magnitude < 0.35f; // joystick à peine poussé
                if (nudge || (turning && held < TurnTime)) { motor.SetMoveInput(Vector2.zero); return; }
                walking = true;
            }
            motor.SetMoveInput(input);
        }

        /// <summary>Le temps (en secondes) pendant lequel on peut se tourner sans avancer.</summary>
        const float TurnTime = 0.13f;
        bool walking, turning;
        float held;
    }
}
