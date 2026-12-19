using UnityEngine;
using UnityEngine.InputSystem;

namespace Village.UI
{
    /// <summary>
    /// Affiche les contrôles tactiles (joystick, bouton Action) seulement quand on joue au doigt.
    /// - Téléphone / tablette : toujours affichés.
    /// - PC avec écran tactile : affichés dès qu'on touche l'écran, cachés dès qu'on tape au clavier.
    ///   (Avant, ils restaient affichés sur PC dès que Windows signalait un écran tactile.)
    /// Coche "forceShow" pour les voir dans l'éditeur et les tester à la souris.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        [Tooltip("Afficher le joystick même sur PC (pratique pour tester dans l'éditeur).")]
        public bool forceShow = false;

        [Tooltip("L'objet qui contient le joystick et les boutons tactiles.")]
        public GameObject controlsRoot;

        bool AlwaysShow => forceShow || Application.isMobilePlatform;

        void Awake() => FloatingStick.Install(controlsRoot);

        void Start() => Show(AlwaysShow);

        void Update()
        {
            if (AlwaysShow || controlsRoot == null) return;

            var touch = Touchscreen.current;
            if (!controlsRoot.activeSelf && touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                Show(true);
            else if (controlsRoot.activeSelf && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                Show(false);
            // (On ne regarde pas la manette : le joystick tactile se fait lui-même passer pour une manette.)
        }

        void Show(bool on)
        {
            if (controlsRoot != null && controlsRoot.activeSelf != on)
                controlsRoot.SetActive(on);
        }
    }
}
