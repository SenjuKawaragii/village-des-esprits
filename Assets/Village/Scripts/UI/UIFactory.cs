using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Village.UI
{
    /// <summary>
    /// Fabrique d'éléments d'interface (panneaux, textes, boutons) créés en code.
    /// Tout le style du jeu se règle ici et dans UIArt (les dessins des cadres).
    /// </summary>
    public static class UIFactory
    {
        /// <summary>La couleur des fenêtres : un panneau de cette couleur reçoit le grand cadre de bois.</summary>
        public static readonly Color PanelColor = new Color(0.10f, 0.08f, 0.14f, 0.88f);
        public static readonly Color ButtonColor = new Color(0.60f, 0.39f, 0.27f, 1f);
        public static readonly Color AccentColor = new Color(0.97f, 0.60f, 0.70f, 1f);
        public static readonly Color TextColor = new Color(0.99f, 0.96f, 0.89f, 1f);
        public static readonly Color Gold = new Color(1f, 0.85f, 0.45f, 1f);

        static Font font, titleFont;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        /// <summary>La police pixel des titres (pack Ninja Adventure, CC0) ; la police normale si elle manque.</summary>
        public static Font TitleFont => titleFont != null ? titleFont : (titleFont = Resources.Load<Font>("NinjaPack/Police/Titre") ?? Font);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Place un élément : ancre (0..1 de l'écran ou du parent), pivot, position et taille en pixels de référence.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (color == PanelColor) img.Skin(UIArt.Window(), Color.white);
            return img;
        }

        /// <summary>Habille un panneau avec un des cadres d'UIArt.</summary>
        public static Image Skin(this Image img, Sprite sprite, Color color)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        /// <summary>Petite plaque de bois (horloge, aide, messages).</summary>
        public static Image Plate(Transform parent, string name)
        {
            var img = Panel(parent, name, Color.white).Skin(UIArt.Plate(), new Color(1f, 1f, 1f, 0.94f));
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Fiche ou ligne aux coins arrondis, de la couleur voulue.</summary>
        public static Image Card(Transform parent, string name, Color color) => Panel(parent, name, Color.white).Skin(UIArt.Soft(), color);

        /// <summary>Assombrit le jeu derrière une fenêtre (et bloque les clics).</summary>
        public static void Veil(Canvas canvas) => Panel(canvas.transform, "Voile", new Color(0.04f, 0.02f, 0.07f, 0.55f)).rectTransform.Stretch();

        public static Image Icon(Transform parent, string name, Sprite sprite)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, TextAnchor anchor = TextAnchor.MiddleCenter, string name = "Texte")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.07f, 0.04f, 0.09f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>Un titre, avec la police pixel.</summary>
        public static Text AsTitle(this Text t)
        {
            t.font = TitleFont;
            t.gameObject.AddComponent<TitleSpaces>();
            return t;
        }

        public static Button MakeButton(Transform parent, string label, Action onClick, int fontSize = 30, string name = null)
        {
            var img = Panel(parent, name ?? "Bouton " + label, Color.white).Skin(UIArt.Button(), ButtonColor);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.68f, 0.68f, 0.68f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.75f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            if (!string.IsNullOrEmpty(label))
                Label(img.transform, label, fontSize).rectTransform.Stretch(6f);
            img.gameObject.AddComponent<ButtonFeel>();
            return btn;
        }

        public static InputField MakeInputField(Transform parent, string placeholder, int fontSize = 34)
        {
            var bg = Panel(parent, "Champ " + placeholder, Color.white).Skin(UIArt.Slot(), Color.white);
            var field = bg.gameObject.AddComponent<InputField>();

            var text = Label(bg.transform, "", fontSize, TextAnchor.MiddleLeft, "Texte");
            text.rectTransform.Stretch(16f);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            var ph = Label(bg.transform, placeholder, fontSize, TextAnchor.MiddleLeft, "Indice");
            ph.rectTransform.Stretch(16f);
            ph.color = new Color(1f, 1f, 1f, 0.4f);
            ph.fontStyle = FontStyle.Italic;

            field.textComponent = text;
            field.placeholder = ph;
            field.characterLimit = 16;
            return field;
        }
    }

    /// <summary>Dans la police pixel, l'espace est presque invisible : on le remplace par un espace large.</summary>
    public class TitleSpaces : MonoBehaviour
    {
        Text text;
        void Awake() { text = GetComponent<Text>(); LateUpdate(); }
        void LateUpdate() { if (text.text.IndexOf(' ') >= 0) text.text = text.text.Replace(' ', '\u2002'); }
    }

    /// <summary>Le bouton gonfle un tout petit peu sous la souris, et s'enfonce quand on clique.</summary>
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        bool over, down, selected;
        public bool Down => down;
        Button button;
        void Awake() => button = GetComponent<Button>();
        public void OnPointerEnter(PointerEventData e) => over = true;
        public void OnPointerExit(PointerEventData e) => over = false;
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
        void OnDisable() { over = down = selected = false; transform.localScale = Vector3.one; }

        void Update()
        {
            float target = !button.interactable ? 1f : down ? 0.96f : over || selected ? 1.025f : 1f;
            float now = transform.localScale.x;
            if (!Mathf.Approximately(now, target)) transform.localScale = Vector3.one * Mathf.MoveTowards(now, target, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
