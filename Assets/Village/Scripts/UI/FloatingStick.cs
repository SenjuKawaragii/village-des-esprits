using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;
using Village.Building;

namespace Village.UI
{
    /// <summary>
    /// Le joystick flottant : on pose le doigt n'importe où dans le coin en bas à gauche, et le joystick vient dessous.
    /// Si le doigt va plus loin que le bord, le joystick le suit. Quand on lâche, il retourne à sa place.
    /// Il imite le stick gauche d'une manette, comme l'ancien joystick fixe.
    /// </summary>
    public class FloatingStick : OnScreenControl, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler, ICanvasRaycastFilter
    {
        [InputControl(layout = "Vector2")]
        [SerializeField] string path = "<Gamepad>/leftStick";
        protected override string controlPathInternal { get => path; set => path = value; }

        /// <summary>La zone où le doigt fait apparaître le joystick (depuis le coin en bas à gauche).</summary>
        static readonly Vector2 Zone = new Vector2(780f, 720f);
        const float Range = 100f, DeadZone = 0.12f;

        RectTransform root, pad, knob;
        Image padImage;
        Vector2 home, center;
        int finger = NoFinger;
        const int NoFinger = int.MinValue;

        /// <summary>Remplace le joystick fixe de la scène par celui-ci (même dessin).</summary>
        public static void Install(GameObject controlsRoot)
        {
            if (controlsRoot == null || controlsRoot.GetComponentInChildren<FloatingStick>(true) != null) return;
            var old = controlsRoot.GetComponentInChildren<OnScreenStick>(true);
            if (old == null) return;
            var knob = (RectTransform)old.transform;
            var pad = (RectTransform)knob.parent;
            if (knob.TryGetComponent<Image>(out var knobImage)) knobImage.raycastTarget = false; // c'est la zone qui reçoit le doigt
            old.enabled = false;
            Destroy(old);

            var zone = UIFactory.Rect("Zone du joystick", controlsRoot.transform).Place(Vector2.zero, Vector2.zero, Vector2.zero, Zone);
            zone.SetAsFirstSibling(); // derrière le dessin et les boutons ronds
            var image = zone.gameObject.AddComponent<Image>();
            image.color = Color.clear;
            var stick = zone.gameObject.AddComponent<FloatingStick>();
            stick.root = (RectTransform)controlsRoot.transform;
            stick.pad = pad;
            stick.knob = knob;
            stick.padImage = pad.GetComponent<Image>();
            stick.home = pad.anchoredPosition;
        }

        /// <summary>Pendant qu'on construit, la zone est plus petite : on peut toucher le sol tout autour.</summary>
        public bool IsRaycastLocationValid(Vector2 screen, Camera cam)
        {
            if (root == null) return false;
            return BuildMode.Instance == null || !BuildMode.Instance.HasSelection || Vector2.Distance(Local(screen), home) < 230f;
        }

        /// <summary>Un point de l'écran, compté depuis le coin en bas à gauche (comme la place du joystick).</summary>
        Vector2 Local(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var p);
            return p - root.rect.min;
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false; // réagit au moindre mouvement

        public void OnPointerDown(PointerEventData e)
        {
            if (finger != NoFinger) return;
            finger = e.pointerId;
            center = Local(e.position);
            pad.anchoredPosition = center;
            knob.anchoredPosition = Vector2.zero;
            SendValueToControl(Vector2.zero);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != finger) return;
            Vector2 at = Local(e.position), d = at - center;
            if (d.magnitude > Range)
            {
                center = at - d.normalized * Range; // le joystick suit le doigt
                d = at - center;
                pad.anchoredPosition = center;
            }
            knob.anchoredPosition = d;
            Vector2 value = d / Range;
            SendValueToControl(value.magnitude < DeadZone ? Vector2.zero : value);
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) Release(); }

        void Release()
        {
            if (finger == NoFinger) return;
            finger = NoFinger;
            SendValueToControl(Vector2.zero);
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }

        protected override void OnDisable()
        {
            Release();
            if (pad != null) pad.anchoredPosition = home;
            base.OnDisable();
        }

        void OnApplicationFocus(bool on) { if (!on) Release(); }

        void Update()
        {
            if (pad == null) return;
            bool held = finger != NoFinger;
            if (!held) pad.anchoredPosition = Vector2.Lerp(pad.anchoredPosition, home, Time.unscaledDeltaTime * 12f);
            if (padImage != null)
            {
                var c = padImage.color;
                c.a = Mathf.MoveTowards(c.a, held ? 0.42f : 0.25f, Time.unscaledDeltaTime * 1.5f);
                padImage.color = c;
            }
        }
    }
}
