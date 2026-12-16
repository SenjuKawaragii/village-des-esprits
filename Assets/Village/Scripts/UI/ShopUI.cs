using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Village.UI
{
    /// <summary>
    /// Petite fenêtre de boutique (acheter des graines, vendre ses récoltes…).
    /// Chaque ligne a un texte qui se met à jour et une action quand on clique.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        public static ShopUI Instance { get; private set; }

        public class Entry
        {
            public Func<string> label;
            public Action onClick;
            public Sprite icon; // facultatif : une case avec l'objet, à gauche du texte
        }

        GameObject root;
        Text title;
        RectTransform list;
        RectTransform panelRect;
        readonly List<(Entry entry, Text text)> lines = new List<(Entry, Text)>();

        public bool IsOpen => root != null && root.activeSelf;

        void Awake() => Instance = this;

        void Start()
        {
            var canvas = UIFactory.CreateCanvas("Boutique", 40);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;

            UIFactory.Veil(canvas);
            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            panelRect = panel.rectTransform;
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 620f));

            title = UIFactory.Label(panel.transform, "", 44).AsTitle();
            title.color = UIFactory.AccentColor;
            title.resizeTextForBestFit = true; // un long titre rapetisse au lieu de déborder
            title.resizeTextMinSize = 20;
            title.resizeTextMaxSize = 44;
            title.verticalOverflow = VerticalWrapMode.Truncate;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(900f, 60f));

            list = UIFactory.Rect("Lignes", panel.transform);
            list.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(900f, 400f));

            var close = UIFactory.MakeButton(panel.transform, "Fermer", Close, 32);
            close.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(300f, 76f));

            root.SetActive(false);
        }

        public void Open(string shopTitle, List<Entry> entries)
        {
            foreach (Transform child in list) Destroy(child.gameObject);
            lines.Clear();
            title.text = shopTitle;

            // Beaucoup de lignes : la fenêtre grandit, puis les lignes rapetissent
            int n = Mathf.Max(1, entries.Count);
            int cols = n > 8 ? 2 : 1; // un grand choix : deux colonnes
            int rows = (n + cols - 1) / cols;
            float wide = cols == 2 ? 1500f : 1000f;
            float step = rows <= 4 ? 96f : Mathf.Max(58f, Mathf.Min(96f, 700f / rows));
            int font = step >= 90f ? 30 : step >= 70f ? 26 : 22;
            float listH = rows * step, cell = (wide - 100f) / cols;
            panelRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, Mathf.Max(400f, listH + 250f)));
            list.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(wide - 100f, listH));

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                var btn = UIFactory.MakeButton(list, null, () => { e.onClick(); if (IsOpen) RefreshLabels(); }, font);
                btn.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i % cols * cell + (cols == 2 ? 4f : 0f), -(i / cols) * step), new Vector2(cols == 2 ? cell - 8f : cell, step - 8f));
                var text = UIFactory.Label(btn.transform, "", font);
                text.rectTransform.Stretch(10f);
                if (e.icon != null)
                {
                    var slot = UIFactory.Panel(btn.transform, "Case", Color.white).Skin(UIArt.Slot(), Color.white);
                    slot.raycastTarget = false;
                    slot.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(step - 18f, step - 18f));
                    UIFactory.Icon(slot.transform, "Objet", e.icon).rectTransform.Stretch(8f);
                    text.alignment = TextAnchor.MiddleLeft;
                    text.rectTransform.offsetMin = new Vector2(step + 4f, 2f);
                    text.rectTransform.offsetMax = new Vector2(-8f, -2f);
                }
                lines.Add((e, text));
            }
            RefreshLabels();

            root.SetActive(true);
            VillageGame.SetBlocking(this, true);
            if (EventSystem.current != null && list.childCount > 0)
                EventSystem.current.SetSelectedGameObject(list.GetChild(0).gameObject);
        }

        void RefreshLabels()
        {
            foreach (var (entry, text) in lines) text.text = entry.label();
        }

        public void Close()
        {
            root.SetActive(false);
            VillageGame.SetBlocking(this, false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                VillageGame.ConsumeEscape();
                Close();
            }
        }
    }
}
