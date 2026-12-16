using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Village.Farming
{
    /// <summary>Lumière qui s'allume toute seule à la tombée de la nuit (lanternes, fenêtres…).</summary>
    [RequireComponent(typeof(Light2D))]
    public class NightLight : MonoBehaviour
    {
        public float nightIntensity = 1f;
        Light2D light2D;

        void Awake() => light2D = GetComponent<Light2D>();

        void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;
            light2D.intensity = nightIntensity * dark;
            light2D.enabled = light2D.intensity > 0.01f;
        }

        public static NightLight Create(Transform parent, Vector3 localPosition, Color color, float radius, float intensity)
        {
            var go = new GameObject("Lumière");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.15f;
            l.falloffIntensity = 0.6f;
            l.intensity = 0f;
            var nl = go.AddComponent<NightLight>();
            nl.nightIntensity = intensity;
            return nl;
        }
    }
}
