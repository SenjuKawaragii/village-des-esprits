using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Village.UI
{
    /// <summary>L'écran titre animé : le village au crépuscule, des pétales qui tombent, des lanternes qui montent. Marche même quand le temps du jeu est arrêté.</summary>
    public class TitleScreen : MonoBehaviour
    {
        const int Petals = 34, Lanterns = 7;
        readonly List<Image> petals = new List<Image>(), lanterns = new List<Image>();
        RectTransform area;

        public static void Build(Transform parent)
        {
            var scene = UIFactory.Panel(parent, "Paysage", Color.white);
            scene.sprite = UIArt.TitleScene();
            scene.raycastTarget = false;
            var fit = scene.gameObject.AddComponent<AspectRatioFitter>(); // remplit tout l'écran, quelle que soit sa forme
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = UIArt.TitleW / (float)UIArt.TitleH;
            scene.gameObject.AddComponent<TitleScreen>();
        }

        void Start()
        {
            area = (RectTransform)transform;
            for (int i = 0; i < Lanterns; i++) lanterns.Add(Particle("Lanterne", Life.LifeArt.FloatingLantern(), 24f + 6f * (i % 3)));
            for (int i = 0; i < Petals; i++) petals.Add(Particle("Pétale", Life.LifeArt.Particle(Life.WeatherFX.Kind.Petales), 12f + 4f * (i % 3)));
        }

        Image Particle(string name, Sprite sprite, float size)
        {
            var img = UIFactory.Icon(transform, name, sprite);
            img.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            return img;
        }

        void Update()
        {
            float t = Time.unscaledTime, w = area.rect.width, h = area.rect.height;
            for (int i = 0; i < petals.Count; i++)
            {
                float speed = 0.035f + 0.012f * (i % 5), k = Mathf.Repeat(t * speed + i * 0.6180f, 1f);
                var rt = petals[i].rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Repeat(i * 0.377f - k * 0.35f, 1f) * w + Mathf.Sin(t * 1.4f + i) * 22f, (1.05f - k * 1.1f) * h);
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.8f + i * 2f) * 60f);
            }
            for (int i = 0; i < lanterns.Count; i++)
            {
                float k = Mathf.Repeat(t * (0.012f + 0.003f * (i % 3)) + i * 0.29f, 1f);
                lanterns[i].rectTransform.anchoredPosition = new Vector2((0.3f + Mathf.Repeat(i * 0.31f, 0.5f)) * w + Mathf.Sin(t * 0.5f + i) * 16f, (0.28f + k * 0.75f) * h);
                lanterns[i].color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.95f);
            }
        }
    }
}
