using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Village.Farming
{
    /// <summary>
    /// Le temps qui passe : heure, jour, et la lumière du monde (aube orangée, jour, crépuscule, nuit bleutée).
    /// Les cultures poussent à chaque nouveau jour (à minuit).
    /// Touche N (dans l'éditeur seulement) : passer directement au matin suivant, pour tester.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Tooltip("La lumière globale 2D de la scène.")]
        public Light2D globalLight;

        [Tooltip("Durée d'une journée complète, en minutes réelles.")]
        [Min(0.5f)] public float dayLengthMinutes = 10f;

        [Range(0f, 24f)] public float startHour = 7f;

        public int Day { get; private set; } = 1;
        public float Hour { get; private set; }

        /// <summary>0 = plein jour, 1 = nuit noire. Sert aux lanternes et fleurs qui brillent.</summary>
        public float Darkness { get; private set; }
        public bool IsNight => Darkness > 0.5f;

        /// <summary>Appelé à chaque nouveau jour, avec son numéro.</summary>
        public event Action<int> NewDay;

        // (heure, couleur, intensité) : la lumière passe en douceur d'un point au suivant
        static readonly (float hour, Color color, float intensity)[] keys =
        {
            (0f,    new Color(0.32f, 0.36f, 0.62f), 0.35f),
            (5f,    new Color(0.32f, 0.36f, 0.62f), 0.35f),
            (6.5f,  new Color(1f, 0.72f, 0.55f),    0.75f),
            (8f,    Color.white,                    1f),
            (17f,   Color.white,                    1f),
            (19f,   new Color(1f, 0.62f, 0.45f),    0.8f),
            (20.5f, new Color(0.32f, 0.36f, 0.62f), 0.35f),
            (24f,   new Color(0.32f, 0.36f, 0.62f), 0.35f),
        };

        void Awake()
        {
            Instance = this;
            Hour = startHour;
            Frozen = false;
        }

        /// <summary>
        /// Vrai dans le monde des esprits : le temps du village s'arrête et la lumière est réglée par ce monde-là.
        /// </summary>
        public static bool Frozen;

        /// <summary>Vrai dans un intérieur : le temps passe, mais la lumière est celle de la maison.</summary>
        public static bool Indoors;

        /// <summary>Éclair d'orage : un bref surplus de lumière (remis à 0 par la météo).</summary>
        public static float FlashBoost;

        /// <summary>Teinte de la nuit (rouge pendant la nuit rouge).</summary>
        public static Color NightTint = Color.white;

        /// <summary>Éclipse (de 0 à 1, voir Plus/GreatEvents) : le soleil s'éteint en plein jour, le ciel devient violet.</summary>
        public static float Eclipse;

        /// <summary>Lumière imposée pendant que le temps est arrêté.</summary>
        public void SetFrozenLight(Color color, float intensity)
        {
            if (globalLight == null) return;
            globalLight.color = color;
            globalLight.intensity = intensity;
        }

        /// <summary>Remet la lumière qui correspond à l'heure (en revenant au village).</summary>
        public void RefreshLight() => ApplyLight();

        void Update()
        {
            if (Frozen) return;
            Hour += 24f * Time.deltaTime / (dayLengthMinutes * 60f);
            bool guest = Network.NetSession.IsClientOnly;
            if (Hour >= 24f)
            {
                if (guest) Hour = 23.999f; // en coop, l'hôte annonce le nouveau jour
                else
                {
                    Hour -= 24f;
                    StartNewDay();
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!guest && !VillageGame.UIBlocking && Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
                SkipToMorning();
#endif
            ApplyLight();
        }

        /// <summary>Passe au matin suivant (servira aussi pour dormir dans sa maison).</summary>
        public void SkipToMorning()
        {
            if (Hour >= 6f) StartNewDay();
            Hour = 6f;
            UI.HUD.Instance?.Toast($"Un nouveau jour se lève… (jour {Day})");
        }

        /// <summary>Dort jusqu'à cette heure. Si elle est déjà passée, c'est celle du lendemain (un nouveau jour se lève).</summary>
        /// <returns>Vrai si on a changé de jour.</returns>
        public bool SleepUntil(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            bool next = hour <= Hour + 0.01f;
            if (next) StartNewDay();
            Hour = hour;
            ApplyLight();
            if (next) UI.HUD.Instance?.Toast($"Un nouveau jour se lève… (jour {Day})");
            return next;
        }

        /// <summary>Remet le jour et l'heure (chargement d'une sauvegarde), sans déclencher de nouveau jour.</summary>
        public void SetTime(int day, float hour)
        {
            Day = Mathf.Max(1, day);
            Hour = Mathf.Repeat(hour, 24f);
            ApplyLight();
        }

        /// <summary>Coop : l'heure envoyée par l'hôte (un nouveau jour se lève si besoin).</summary>
        public void ApplyNetTime(int day, float hour)
        {
            Hour = Mathf.Repeat(hour, 24f);
            if (day > Day)
            {
                Day = day - 1;
                StartNewDay();
                UI.HUD.Instance?.Toast($"Un nouveau jour se lève… (jour {Day})");
            }
            else if (day < Day)
            {
                Day = Mathf.Max(1, day);
            }
            ApplyLight();
        }

        void StartNewDay()
        {
            Day++;
            NewDay?.Invoke(Day);
        }

        void ApplyLight()
        {
            for (int i = 0; i < keys.Length - 1; i++)
            {
                var a = keys[i];
                var b = keys[i + 1];
                if (Hour < a.hour || Hour > b.hour) continue;

                float t = Mathf.InverseLerp(a.hour, b.hour, Hour);
                float intensity = Mathf.Lerp(a.intensity, b.intensity, t);
                Color sky = Color.Lerp(a.color, b.color, t);
                if (Eclipse > 0f && !Indoors)
                {
                    intensity = Mathf.Lerp(intensity, Mathf.Min(intensity, 0.3f), Eclipse);
                    sky = Color.Lerp(sky, new Color(0.62f, 0.5f, 0.92f), Eclipse * 0.85f);
                }
                if (globalLight != null)
                {
                    globalLight.color = sky;
                    globalLight.intensity = intensity;
                }
                Darkness = 1f - Mathf.InverseLerp(0.35f, 1f, intensity);
                if (globalLight != null && NightTint != Color.white)
                    globalLight.color = Color.Lerp(globalLight.color, globalLight.color * NightTint + new Color(0.25f, 0f, 0f, 0f), Darkness);
                if (FlashBoost > 0f && !Indoors && globalLight != null)
                {
                    globalLight.color = Color.Lerp(globalLight.color, new Color(0.9f, 0.95f, 1f), 0.8f);
                    globalLight.intensity += FlashBoost;
                }
                if (Indoors && globalLight != null)
                {
                    // À l'intérieur : lumière douce et chaude (un peu plus tamisée le soir)
                    globalLight.color = Color.Lerp(new Color(1f, 0.97f, 0.9f), new Color(1f, 0.8f, 0.6f), Darkness);
                    globalLight.intensity = Mathf.Lerp(1f, 0.72f, Darkness);
                }
                return;
            }
        }

        public string ClockText
        {
            get
            {
                int h = Mathf.FloorToInt(Hour);
                int m = Mathf.FloorToInt((Hour - h) * 60f) / 10 * 10; // par tranches de 10 minutes
                string period = Hour < 5f ? "Nuit" : Hour < 11f ? "Matin" : Hour < 17f ? "Après-midi" : Hour < 21f ? "Soir" : "Nuit";
                return $"Jour {Day}  ·  {h:00}:{m:00}  ·  {period}" + Life.LifeManager.ClockSuffix;
            }
        }
    }
}
