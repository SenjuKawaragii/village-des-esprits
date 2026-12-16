using UnityEngine;
using UnityEngine.InputSystem;

namespace Village.UI
{
    /// <summary>
    /// F11 ou Alt+Entrée : passe le jeu en plein écran ou en fenêtre.
    /// Attention : ça ne marche que dans le jeu compilé (Build), pas dans l'éditeur Unity.
    /// Dans l'éditeur, utilise "Play Maximized" ou Shift+Espace sur la fenêtre Game.
    /// </summary>
    public class FullscreenToggle : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            bool altEnter = (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed) && kb.enterKey.wasPressedThisFrame;
            if (!kb.f11Key.wasPressedThisFrame && !altEnter) return;

#if UNITY_EDITOR
            HUD.Instance?.Toast("Plein écran : marche dans le jeu compilé. Dans Unity : Shift+Espace sur la fenêtre Game.");
#else
            if (Screen.fullScreen)
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.SetResolution(Screen.currentResolution.width * 2 / 3, Screen.currentResolution.height * 2 / 3, FullScreenMode.Windowed);
            }
            else
            {
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            }
#endif
        }
    }
}
