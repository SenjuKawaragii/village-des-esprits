using System.Collections.Generic;
using UnityEngine;
using Village.Farming;

namespace Village.Audio
{
    public enum Sfx { Chop, Stone, Pickup, Plant, Water, Build, Coin, Spirit, Click, Save, Swing, Hit, Hurt, YokaiDie, Drum }

    /// <summary>
    /// Sons et musique, générés par le jeu lui-même (aucun fichier nécessaire) :
    /// - petits bruitages (hache, pierre, ramassage, pièces…) ;
    /// - une musique douce façon koto, sur une gamme japonaise, plus calme la nuit.
    /// Les volumes sont gardés dans les préférences du joueur.
    /// Plus tard, on pourra remplacer chaque son par un vrai fichier audio.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        const int Rate = 44100;
        const string MusicKey = "village.volume.musique";
        const string SfxKey = "village.volume.sons";

        AudioSource sfxSource;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();

        MusicSynth music;
        float musicVolume = 0.5f, sfxVolume = 0.8f;

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, musicVolume);
                if (music != null) music.volume = musicVolume;
            }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfxVolume); }
        }

        // Vraies musiques (pack Ninja Adventure) : une pour le jour, une pour la nuit, en fondu enchaîné
        AudioSource daySource, nightSource;
        float nightMix;

        /// <summary>1 = la musique s'efface (les thèmes du matin et du soir prennent la place, voir Plus/Ambience).</summary>
        public static float Duck;

        void Awake()
        {
            Instance = this;
            musicVolume = PlayerPrefs.GetFloat(MusicKey, 0.5f);
            sfxVolume = PlayerPrefs.GetFloat(SfxKey, 0.8f);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            BuildClips();
        }

        void Start()
        {
            var pack = PackArt.Instance;
            if (pack != null && pack.musiqueJour != null)
            {
                daySource = MusicSource("Musique (jour)", pack.musiqueJour);
                nightSource = MusicSource("Musique (nuit)", pack.musiqueNuit != null ? pack.musiqueNuit : pack.musiqueJour);
                return;
            }

            // Pas de musique du pack : musique générée façon koto.
            // Elle a son propre objet (le traitement audio se fait par source).
            var musicGo = new GameObject("Musique");
            musicGo.transform.SetParent(transform, false);
            var src = musicGo.AddComponent<AudioSource>();
            music = musicGo.AddComponent<MusicSynth>();
            music.volume = musicVolume;
            src.clip = AudioClip.Create("Silence", Rate, 1, Rate, false);
            src.loop = true;
            src.Play();
        }

        AudioSource MusicSource(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = 0f;
            src.ignoreListenerPause = true;
            src.Play();
            return src;
        }

        void Update()
        {
            float dark = DayNightCycle.Instance != null ? DayNightCycle.Instance.Darkness : 0f;

            if (music != null)
            {
                music.night = Mathf.MoveTowards(music.night, dark, Time.deltaTime * 0.2f);
                music.volume = musicVolume * (1f - Duck);
            }

            if (daySource != null)
            {
                nightMix = Mathf.MoveTowards(nightMix, dark > 0.5f ? 1f : 0f, Time.unscaledDeltaTime * 0.25f);
                float vol = musicVolume * 0.6f * (1f - Duck);
                daySource.volume = vol * (1f - nightMix);
                nightSource.volume = vol * nightMix;
            }
        }

        /// <summary>Joue un bruitage (ne fait rien si le gestionnaire audio n'est pas dans la scène).</summary>
        public static void Play(Sfx sfx)
        {
            var a = Instance;
            if (a == null || !a.clips.TryGetValue(sfx, out var clip)) return;
            a.sfxSource.pitch = Random.Range(0.94f, 1.06f);
            a.sfxSource.PlayOneShot(clip, a.sfxVolume);
        }

        // ------------------------------------------------------------------ Bruitages

        void BuildClips()
        {
            clips[Sfx.Chop] = Make("Hache", 0.12f, (t, r) => Noise(r) * Env(t, 0.12f, 40f) * 0.7f + Tone(t, 180f) * Env(t, 0.12f, 30f) * 0.4f);
            clips[Sfx.Stone] = Make("Pierre", 0.1f, (t, r) => Noise(r) * Env(t, 0.1f, 60f) * 0.5f + Tone(t, 900f) * Env(t, 0.1f, 50f) * 0.3f);
            clips[Sfx.Pickup] = Make("Ramasser", 0.18f, (t, r) => Tone(t, t < 0.07f ? 660f : 990f) * Env(t, 0.18f, 14f) * 0.4f);
            clips[Sfx.Plant] = Make("Planter", 0.15f, (t, r) => Noise(r) * Env(t, 0.15f, 25f) * 0.3f + Tone(t, 220f - t * 600f) * Env(t, 0.15f, 20f) * 0.3f);
            clips[Sfx.Water] = Make("Arroser", 0.35f, (t, r) => Noise(r) * Env(t, 0.35f, 6f) * (0.15f + 0.1f * Mathf.Sin(t * 120f)));
            clips[Sfx.Build] = Make("Construire", 0.4f, (t, r) =>
            {
                float knock = (t % 0.13f) < 0.03f ? 1f : 0f;
                return (Noise(r) * 0.4f + Tone(t, 140f) * 0.6f) * knock * Env(t, 0.4f, 4f) * 0.7f;
            });
            clips[Sfx.Coin] = Make("Pièce", 0.3f, (t, r) => (Tone(t, t < 0.08f ? 1320f : 1760f)) * Env(t, 0.3f, 10f) * 0.3f);
            clips[Sfx.Spirit] = Make("Esprit", 0.8f, (t, r) =>
            {
                float f = 880f * Mathf.Pow(2f, Mathf.Floor(t * 10f) % 5 / 12f * 2f);
                return Tone(t, f) * Env(t, 0.8f, 3f) * 0.25f;
            });
            clips[Sfx.Swing] = Make("Coup de sabre", 0.16f, (t, r) => Noise(r) * Env(t, 0.16f, 18f) * (0.2f + 0.3f * Mathf.Sin(t * 60f)));
            clips[Sfx.Hit] = Make("Touché", 0.15f, (t, r) => (Noise(r) * 0.5f + Tone(t, 160f - t * 500f) * 0.6f) * Env(t, 0.15f, 22f) * 0.6f);
            clips[Sfx.Hurt] = Make("Aïe", 0.25f, (t, r) => Tone(t, 420f - t * 900f) * Env(t, 0.25f, 9f) * 0.35f);
            clips[Sfx.YokaiDie] = Make("Yokai vaincu", 0.6f, (t, r) => (Tone(t, 300f + t * 900f) * 0.3f + Noise(r) * 0.1f) * Env(t, 0.6f, 5f));
            clips[Sfx.Drum] = Make("Tambour", 0.5f, (t, r) => (Tone(t, 95f - t * 60f) * 0.9f + Noise(r) * 0.25f * Mathf.Exp(-t * 60f)) * Env(t, 0.5f, 9f));
            clips[Sfx.Click] = Make("Clic", 0.05f, (t, r) => Tone(t, 1200f) * Env(t, 0.05f, 80f) * 0.3f);
            clips[Sfx.Save] = Make("Sauvegarde", 0.5f, (t, r) => (Tone(t, 587f) + (t > 0.12f ? Tone(t, 880f) : 0f)) * Env(t, 0.5f, 5f) * 0.2f);
        }

        static float Tone(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);
        static float Env(float t, float length, float decay) => Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * decay) * (t < length ? 1f : 0f);

        static AudioClip Make(string name, float seconds, System.Func<float, System.Random, float> gen)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var r = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen(i / (float)Rate, r), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
