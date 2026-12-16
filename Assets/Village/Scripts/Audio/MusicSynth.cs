using System.Collections.Generic;
using UnityEngine;

namespace Village.Audio
{
    /// <summary>
    /// Musique d'ambiance générée en direct : des notes de corde pincée (façon koto)
    /// sur la gamme japonaise "yo". Plus lente, plus grave et plus clairsemée la nuit.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicSynth : MonoBehaviour
    {
        [Range(0f, 1f)] public float volume = 0.5f;
        /// <summary>0 = jour, 1 = nuit.</summary>
        [Range(0f, 1f)] public float night;

        // Gamme "yo" (pentatonique japonaise), en demi-tons au-dessus de Ré
        static readonly int[] Scale = { 0, 2, 5, 7, 9 };

        class Voice
        {
            public double freq, phase;
            public float amp, decay;
            public long age;
        }

        readonly List<Voice> voices = new List<Voice>();
        readonly System.Random rng = new System.Random();
        double time, nextNote;
        int step;
        int rate;

        void Awake() => rate = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float vol = volume * 0.18f;
            float n = night;
            int frames = data.Length / channels;
            double dt = 1.0 / rate;

            for (int i = 0; i < frames; i++)
            {
                if (time >= nextNote) Schedule(n);

                float s = 0f;
                for (int v = voices.Count - 1; v >= 0; v--)
                {
                    var voice = voices[v];
                    double t = voice.age * dt;
                    float env = voice.amp * (float)System.Math.Exp(-t * voice.decay) * (float)System.Math.Min(1.0, t * 300.0);
                    // Fondamentale + harmoniques qui s'éteignent plus vite : son de corde pincée
                    float wave = (float)(System.Math.Sin(voice.phase)
                               + 0.35 * System.Math.Sin(voice.phase * 2.0) * System.Math.Exp(-t * 3.0)
                               + 0.15 * System.Math.Sin(voice.phase * 3.0) * System.Math.Exp(-t * 6.0));
                    s += wave * env;
                    voice.phase += 2.0 * System.Math.PI * voice.freq * dt;
                    voice.age++;
                    if (env < 0.0005f && t > 0.1) voices.RemoveAt(v);
                }

                s *= vol;
                for (int c = 0; c < channels; c++) data[i * channels + c] = s;
                time += dt;
            }
        }

        void Schedule(float n)
        {
            double beat = 0.42 + n * 0.25;
            nextNote = time + beat;
            step++;

            // Une note grave tous les 8 temps
            if (step % 8 == 1) Add(Note(rng.Next(0, 2) == 0 ? 0 : 3, -1), 0.5f, 1.2f);

            // Mélodie : environ 2 temps sur 3 le jour, moins la nuit
            if (rng.NextDouble() < 0.65 - n * 0.3)
                Add(Note(rng.Next(0, Scale.Length), rng.NextDouble() < 0.3 ? 1 : 0), 0.35f, 2.2f);

            if (voices.Count > 24) voices.RemoveAt(0);
        }

        static double Note(int degree, int octave)
        {
            const double re = 293.66; // Ré
            return re * System.Math.Pow(2.0, (Scale[degree % Scale.Length] + 12 * octave) / 12.0);
        }

        void Add(double freq, float amp, float decay) => voices.Add(new Voice { freq = freq, amp = amp, decay = decay });
    }
}
