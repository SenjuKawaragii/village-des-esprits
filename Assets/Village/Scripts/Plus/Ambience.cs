using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Village.Audio;
using Village.Farming;
using Village.Life;

namespace Village.Plus
{
    /// <summary>
    /// L'ambiance sonore :
    /// - un thème par saison, joué le matin (6 h – 9 h) et le soir (17 h – 20 h), à la place de la musique habituelle ;
    /// - les bruits du dehors : oiseaux, cigales l'été, grillons la nuit, vent d'hiver, pluie.
    /// Tout est calculé par le jeu (dans un fil à part, pour ne pas ralentir), puis gardé en mémoire.
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        const int Rate = 22050;
        enum Sound { Oiseaux, Cigales, Grillons, Vent, Pluie }

        class Loop
        {
            public AudioSource source;
            public Task<float[]> task;
            public Func<float[]> make;
        }

        readonly Loop[] themes = new Loop[4];
        readonly Loop[] sounds = new Loop[5];
        float themeMix;

        void Start()
        {
            for (int i = 0; i < 4; i++) { int s = i; themes[i] = New("Thème " + (Season)i, () => Theme(s)); }
            for (int i = 0; i < 5; i++) { var k = (Sound)i; sounds[i] = New("Ambiance " + k, () => Noise(k)); }
        }

        void OnDestroy() => AudioManager.Duck = 0f;

        Loop New(string name, Func<float[]> make)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            return new Loop { source = src, make = make };
        }

        /// <summary>Monte ou baisse un son en douceur ; il est fabriqué la première fois qu'on en a besoin.</summary>
        static bool Play(Loop l, float volume, float speed = 0.25f)
        {
            if (l.source.clip == null)
            {
                if (volume <= 0f) return false;
                if (l.task == null) l.task = Task.Run(l.make);
                if (!l.task.IsCompleted || l.task.IsFaulted) return false;
                var data = l.task.Result;
                l.source.clip = AudioClip.Create(l.source.name, data.Length, 1, Rate, false);
                l.source.clip.SetData(data, 0);
                l.task = null;
            }
            l.source.volume = Mathf.MoveTowards(l.source.volume, volume, Time.unscaledDeltaTime * speed);
            if (l.source.volume > 0.001f) { if (!l.source.isPlaying) l.source.Play(); }
            else if (l.source.isPlaying) l.source.Stop();
            return l.source.isPlaying;
        }

        void Update()
        {
            var audio = AudioManager.Instance;
            if (audio == null) return;
            float hour = LifeManager.Hour;
            var season = LifeManager.CurrentSeason;
            bool outside = P.Started && P.Outside;

            bool themeTime = outside && ((hour >= 6f && hour < 9f) || (hour >= 17f && hour < 20f));
            bool playing = false;
            for (int i = 0; i < 4; i++)
                if (Play(themes[i], themeTime && (int)season == i ? audio.MusicVolume * 0.55f : 0f) && themeTime && (int)season == i) playing = true;
            themeMix = Mathf.MoveTowards(themeMix, playing ? 1f : 0f, Time.unscaledDeltaTime * 0.35f);
            AudioManager.Duck = themeMix;

            float v = outside ? audio.SfxVolume : 0f;
            bool rain = LifeManager.Raining;
            bool night = DayNightCycle.Instance != null && DayNightCycle.Instance.IsNight;
            Play(sounds[(int)Sound.Pluie], rain ? v * 0.35f : 0f);
            Play(sounds[(int)Sound.Vent], season == Season.Hiver || LifeManager.Today == Weather.Orage ? v * 0.22f : 0f);
            Play(sounds[(int)Sound.Grillons], night && !rain && season != Season.Hiver ? v * 0.12f : 0f);
            Play(sounds[(int)Sound.Cigales], !night && !rain && season == Season.Ete && hour > 9f && hour < 18f ? v * 0.1f : 0f);
            Play(sounds[(int)Sound.Oiseaux], !night && !rain && (season == Season.Printemps || season == Season.Automne) ? v * 0.12f : 0f);
        }

        // ------------------------------------------------------------------ Fabrication (hors du fil principal : pas d'appel à Unity ici)

        /// <summary>Un thème de koto de 32 temps, composé d'avance par une graine : toujours le même pour une saison.</summary>
        static float[] Theme(int season)
        {
            int[][] scales = { new[] { 0, 2, 5, 7, 9 }, new[] { 0, 2, 4, 7, 9 }, new[] { 0, 3, 5, 7, 10 }, new[] { 0, 1, 5, 7, 8 } };
            double[] roots = { 293.66, 329.63, 261.63, 246.94 };
            double[] beats = { 0.48, 0.40, 0.56, 0.66 };
            var r = new System.Random(100 + season);
            var scale = scales[season];
            double beat = beats[season];
            const int Beats = 64;
            var data = new float[(int)(Beats * beat * Rate)];

            void Note(double time, int degree, int octave, double amp, double decay)
            {
                double f = roots[season] * Math.Pow(2.0, (scale[((degree % 5) + 5) % 5] + 12 * (octave + (int)Math.Floor(degree / 5.0))) / 12.0);
                int start = (int)(time * Rate), len = (int)(2.6 * Rate);
                for (int i = 0; i < len; i++)
                {
                    double t = i / (double)Rate, a = amp * Math.Exp(-t * decay) * Math.Min(1.0, t * 250.0), w = 2.0 * Math.PI * f * t;
                    // Ce qui dépasse la fin revient au début : la boucle est sans coupure
                    data[(start + i) % data.Length] += (float)(a * (Math.Sin(w) + 0.35 * Math.Sin(2 * w) * Math.Exp(-t * 3) + 0.14 * Math.Sin(3 * w) * Math.Exp(-t * 6)));
                }
            }

            // Une phrase de 8 temps, reprise avec de petites variations : c'est ce qui fait une mélodie
            var phrase = new int[8];
            int d = 2;
            for (int i = 0; i < 8; i++) { d = Math.Max(-1, Math.Min(7, d + r.Next(-2, 3))); phrase[i] = r.NextDouble() < 0.22 ? int.MinValue : d; }
            for (int b = 0; b < Beats; b++)
            {
                if (b % 8 == 0) Note(b * beat, b % 16 == 0 ? 0 : 3, -1, 0.2, 1.1);
                if (b % 8 == 4) Note(b * beat, 2, -1, 0.13, 1.3);
                int n = phrase[b % 8];
                if (n == int.MinValue) continue;
                if (b / 8 % 4 == 3) n += b % 8 >= 4 ? -1 : 1;
                Note(b * beat, n, 0, 0.17, 2.0);
                if (r.NextDouble() < 0.18) Note((b + 0.5) * beat, n + 1, 0, 0.1, 2.6);
            }
            return data;
        }

        static float[] Noise(Sound kind)
        {
            var r = new System.Random(7 + (int)kind);
            int n = Rate * (kind == Sound.Oiseaux ? 14 : 8);
            var data = new float[n];
            double low = 0, low2 = 0;
            double Tau(double x) => 2.0 * Math.PI * x;
            switch (kind)
            {
                case Sound.Pluie:
                    for (int i = 0; i < n; i++) { double w = r.NextDouble() * 2 - 1; low += (w - low) * 0.35; data[i] = (float)(low * 0.5 + (r.NextDouble() < 0.0016 ? w * 0.6 : 0)); }
                    break;
                case Sound.Vent:
                    for (int i = 0; i < n; i++)
                    {
                        double t = i / (double)n, w = r.NextDouble() * 2 - 1;
                        low += (w - low) * 0.03;
                        low2 += (low - low2) * 0.08;
                        data[i] = (float)(low2 * 7.0 * (0.6 + 0.4 * Math.Sin(Tau(t)) * Math.Sin(Tau(t * 3))));
                    }
                    break;
                case Sound.Cigales:
                    for (int i = 0; i < n; i++)
                    {
                        double t = i / (double)Rate, buzz = 0.5 + 0.5 * Math.Sin(Tau(38 * t)), swell = 0.35 + 0.65 * Math.Pow(Math.Sin(Math.PI * t / 4.0), 2);
                        data[i] = (float)((Math.Sin(Tau(4200 * t)) * 0.4 + (r.NextDouble() * 2 - 1) * 0.2) * buzz * swell);
                    }
                    break;
                case Sound.Grillons:
                    for (int i = 0; i < n; i++)
                    {
                        double t = i / (double)Rate, cycle = t % 1.0, a = cycle < 0.45 ? Math.Pow(Math.Sin(Tau(cycle * 11)), 2) : 0, b = t % 1.6;
                        double far = b > 0.7 && b < 1.1 ? Math.Pow(Math.Sin(Tau(b * 14)), 2) : 0;
                        data[i] = (float)(Math.Sin(Tau(3800 * t)) * a * 0.4 + Math.Sin(Tau(4400 * t)) * far * 0.18);
                    }
                    break;
                default: // des petits chants d'oiseaux, espacés
                    for (int s = 0; s < 11; s++)
                    {
                        int start = (int)(r.NextDouble() * (n - Rate));
                        double f = 2300 + r.Next(1400), bend = r.Next(-700, 900);
                        int chirps = 2 + r.Next(4);
                        double amp = 0.15 + r.NextDouble() * 0.3;
                        for (int c = 0; c < chirps; c++)
                        {
                            int at = start + (int)(c * 0.13 * Rate), len = (int)(0.09 * Rate);
                            double phase = 0;
                            for (int i = 0; i < len && at + i < n; i++)
                            {
                                double k = i / (double)len;
                                phase += Tau((f + bend * k) / Rate);
                                data[at + i] += (float)(Math.Sin(phase) * Math.Sin(Math.PI * k) * amp);
                            }
                        }
                    }
                    break;
            }
            // Les bruits continus : un fondu entre la fin et le début, pour une boucle sans clic
            if (kind == Sound.Pluie || kind == Sound.Vent)
            {
                int fade = Rate / 2;
                var looped = new float[n - fade];
                Array.Copy(data, looped, looped.Length);
                for (int i = 0; i < fade; i++) { float k = i / (float)fade; looped[i] = data[i] * k + data[n - fade + i] * (1f - k); }
                return looped;
            }
            return data;
        }
    }
}
