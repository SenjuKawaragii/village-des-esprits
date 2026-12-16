using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Village.Audio;
using Village.Building;
using Village.Network;
using Village.Player;
using Village.UI;

namespace Village.Combat
{
    /// <summary>
    /// Ce qui donne du poids aux coups : le temps qui se fige un instant, l'écran qui tremble,
    /// les chiffres de dégâts, la trace du sabre, les silhouettes de l'esquive et le voile rouge quand on est touché.
    /// Rien ici ne change les règles du combat.
    /// </summary>
    public class CombatFx : MonoBehaviour
    {
        static CombatFx instance;
        static CombatFx Get()
        {
            if (instance == null) instance = new GameObject("Effets de combat").AddComponent<CombatFx>();
            return instance;
        }

        float slow = 1f, slowUntil, red;
        Image veil;

        /// <summary>Ralentit tout un court instant. (Jamais en coop : le monde est partagé.)</summary>
        public static void Stop(float seconds, float speed = 0.06f)
        {
            if (NetSession.Active || Time.timeScale <= 0f) return; // menu ouvert : le jeu est déjà arrêté
            var fx = Get();
            float until = Time.unscaledTime + seconds;
            if (fx.slowUntil > 0f && until < fx.slowUntil) return;
            fx.slowUntil = until;
            fx.slow = speed;
            Time.timeScale = speed;
        }

        public static void Shake(float amount) => CameraFollow2D.Shake(amount);

        /// <summary>L'écran rougit quand on prend un coup.</summary>
        public static void RedFlash()
        {
            var fx = Get();
            if (fx.veil == null)
            {
                var canvas = UIFactory.CreateCanvas("Voile rouge", 3);
                canvas.transform.SetParent(fx.transform, false);
                fx.veil = UIFactory.Panel(canvas.transform, "Rouge", Color.clear);
                fx.veil.raycastTarget = false;
                fx.veil.rectTransform.Stretch();
            }
            fx.red = 0.3f;
        }

        void Update()
        {
            if (slowUntil > 0f && Time.unscaledTime >= slowUntil) Release();
            if (veil == null) return;
            red = Mathf.MoveTowards(red, 0f, Time.unscaledDeltaTime * 0.8f);
            veil.color = new Color(0.85f, 0.1f, 0.15f, red);
            veil.enabled = red > 0f;
        }

        void Release()
        {
            slowUntil = 0f;
            if (Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f; // sinon c'est un menu qui a pris la main
        }

        void OnDestroy() { if (slowUntil > 0f) Release(); }

        // ------------------------------------------------------------------ Chiffres de dégâts

        static readonly string[] Digits =
        {
            "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
            "111100111001111", "111100111101111", "111001010010010", "111101111101111", "111101111001111",
        };
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite NumberSprite(int n, bool big)
        {
            string key = n + (big ? "!" : "");
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            string text = n.ToString();
            var c = new PixelCanvas(text.Length * 4 + 1, 7);
            Color32 ink = PixelCanvas.Hex(big ? "ffd24a" : "ffffff");
            for (int i = 0; i < text.Length; i++)
                for (int k = 0; k < 15; k++)
                    if (Digits[text[i] - '0'][k] == '1') c.Set(1 + i * 4 + k % 3, 5 - k / 3, ink);
            return cache[key] = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Dégâts " + key, new Vector2(0.5f, 0.5f));
        }

        /// <summary>Un coup porte : le chiffre s'envole et des éclats jaillissent.</summary>
        public static void Hit(Vector2 pos, int damage, bool big)
        {
            if (damage <= 0 || VillageGame.Instance == null) return;
            Get().StartCoroutine(Fly(pos + new Vector2(Random.Range(-0.25f, 0.25f), 1.1f), damage, big));
            Sparkles.Burst(pos + new Vector2(0f, 0.5f), big ? Gold : White, big ? 10 : 5, big ? 5f : 3.5f, 0.35f, 4f, 0.09f);
        }

        static readonly Color[] White = { Color.white, new Color(1f, 0.93f, 0.7f) };
        static readonly Color[] Gold = { new Color(1f, 0.82f, 0.3f), new Color(1f, 0.55f, 0.25f), Color.white };
        public static readonly Color[] Souls = { new Color(0.72f, 0.45f, 1f), new Color(0.5f, 0.3f, 0.85f), Color.white };

        static IEnumerator Fly(Vector2 from, int damage, bool big)
        {
            var sr = VillageGame.Instance.CreateSprite("Dégâts", NumberSprite(damage, big), from, null, 470, lit: false);
            float side = Random.Range(-0.5f, 0.5f), size = big ? 1.5f : 1f;
            for (float t = 0f; t < 0.7f && sr != null; t += Time.deltaTime)
            {
                float k = t / 0.7f;
                sr.transform.position = from + new Vector2(side * k, 1.5f * k - 1.1f * k * k);
                sr.transform.localScale = Vector3.one * size * (1f + 0.7f * Mathf.Clamp01(1f - t / 0.12f));
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) * 2.5f));
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        // ------------------------------------------------------------------ Trace du sabre

        static Sprite crescent;
        public static Sprite Crescent()
        {
            if (crescent != null) return crescent;
            const int N = 44;
            var c = new PixelCanvas(N, N);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy), inner = Mathf.Sqrt((dx + 5f) * (dx + 5f) + dy * dy);
                    if (r > 21f || inner < 20f || dx < -2f) continue;
                    c.Set(x, y, r > 19.5f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 150));
                }
            return crescent = c.ToSprite("Trace", new Vector2(0.5f, 0.5f));
        }

        /// <summary>Un croissant de lumière qui balaie devant le perso. side = +1 ou -1 : le sens du coup.</summary>
        public static void Slash(Transform who, Vector2 dir, float size, Color color, int side)
        {
            if (who != null) Get().StartCoroutine(Sweep(who, dir, size, color, side));
        }

        static IEnumerator Sweep(Transform who, Vector2 dir, float size, Color color, int side)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var sr = VillageGame.Instance.CreateSprite("Trace", Crescent(), who.position, null, 335, lit: false);
            for (float t = 0f; t < 0.16f && sr != null && who != null; t += Time.deltaTime)
            {
                float k = t / 0.16f;
                sr.transform.position = (Vector2)who.position + new Vector2(0f, 0.45f) + dir * 0.15f;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, angle + side * Mathf.Lerp(-55f, 45f, k));
                sr.transform.localScale = new Vector3(size, size * side, 1f);
                sr.color = new Color(color.r, color.g, color.b, 1f - k * k);
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        // ------------------------------------------------------------------ Esquive

        /// <summary>Des silhouettes bleues restent derrière celui qui esquive.</summary>
        public static void Ghosts(SpriteRenderer body)
        {
            if (body != null) Get().StartCoroutine(Trail(body));
        }

        static IEnumerator Trail(SpriteRenderer body)
        {
            for (int i = 0; i < 4 && body != null; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Silhouette", body.sprite, body.transform.position, null, 0, lit: false);
                sr.flipX = body.flipX;
                Get().StartCoroutine(Fade(sr));
                yield return new WaitForSeconds(0.04f);
            }
        }

        static IEnumerator Fade(SpriteRenderer sr)
        {
            for (float t = 0f; t < 0.3f && sr != null; t += Time.deltaTime)
            {
                sr.color = new Color(0.5f, 0.85f, 1f, 0.6f * (1f - t / 0.3f));
                yield return null;
            }
            if (sr != null) Destroy(sr.gameObject);
        }

        // ------------------------------------------------------------------ Dessins des attaques ennemies

        static Sprite cone, lane, mark;

        /// <summary>L'éventail rouge au sol : la zone que le samouraï va frapper (1,9 case, ±60°).</summary>
        public static Sprite Cone()
        {
            if (cone != null) return cone;
            const int R = 30;
            var c = new PixelCanvas(R * 2 + 2, R * 2 + 2);
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float dx = x - R - 0.5f, dy = y - R - 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > R || r < 3f || Mathf.Abs(Mathf.Atan2(dy, dx)) > Mathf.PI / 3f) continue;
                    c.Set(x, y, r > R - 2f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 130));
                }
            return cone = c.ToSprite("Zone", new Vector2(0.5f, 0.5f));
        }

        /// <summary>La bande rouge au sol : le chemin d'une charge (1 case de long, à étirer).</summary>
        public static Sprite Lane()
        {
            if (lane != null) return lane;
            var c = new PixelCanvas(16, 12);
            c.Rect(0, 0, 16, 12, new Color32(255, 255, 255, 130)).Rect(0, 0, 16, 1, new Color32(255, 255, 255, 255)).Rect(0, 11, 16, 1, new Color32(255, 255, 255, 255));
            return lane = c.ToSprite("Couloir", new Vector2(0f, 0.5f));
        }

        /// <summary>Le « ! » au-dessus d'un yokai qui va attaquer.</summary>
        public static Sprite Mark()
        {
            if (mark != null) return mark;
            var c = new PixelCanvas(6, 11);
            c.Rect(2, 4, 2, 6, PixelCanvas.Hex("ff4a4a")).Rect(2, 7, 1, 3, PixelCanvas.Hex("ffb0a0")).Rect(2, 1, 2, 2, PixelCanvas.Hex("ff4a4a"));
            return mark = c.Outline(PixelCanvas.Hex("fff4e0")).ToSprite("Alerte", new Vector2(0.5f, 0f));
        }

        static readonly Sprite[] wisp = new Sprite[4];

        /// <summary>L'onibi : une flamme violette avec deux yeux (4 images).</summary>
        public static Sprite Wisp(int frame)
        {
            frame &= 3;
            if (wisp[frame] != null) return wisp[frame];
            var c = new PixelCanvas(18, 24);
            int lean = frame == 1 ? 1 : frame == 3 ? -1 : 0, tall = frame == 2 ? 1 : 0;
            Color32 dark = PixelCanvas.Hex("5a35b8"), mid = PixelCanvas.Hex("8f63f0"), light = PixelCanvas.Hex("cdb4ff");
            c.Ellipse(9f, 8f, 6.5f, 6f, dark).Ellipse(9f + lean, 13f + tall, 4.2f, 5.5f, dark).Rect(9 + lean * 2, 17 + tall, 2, 4, dark).Rect(5 - lean, 13, 2, 4, dark);
            c.Ellipse(9f, 7.5f, 5f, 4.6f, mid).Ellipse(9f + lean, 12f + tall, 2.7f, 3.8f, mid);
            c.Ellipse(9f, 6f, 3f, 2.6f, light);
            foreach (int x in new[] { 6, 11 }) c.Rect(x, 7, 2, 3, PixelCanvas.Hex("2b1d2a")).Rect(x, 9, 1, 1, PixelCanvas.Hex("ffffff"));
            return wisp[frame] = c.Outline(PixelCanvas.Hex("2b1650")).ToSprite("Onibi", new Vector2(0.5f, 0.05f));
        }

        static Sprite flame;
        public static Sprite Flame()
        {
            if (flame != null) return flame;
            var c = new PixelCanvas(12, 12);
            c.Ellipse(6f, 6f, 5f, 5f, PixelCanvas.Hex("ffffff"));
            c.Ellipse(6f, 6f, 5f, 5f, new Color32(190, 190, 200, 255)).Ellipse(6f, 6f, 3.2f, 3.2f, new Color32(255, 255, 255, 255));
            return flame = c.Outline(PixelCanvas.Hex("2b1650")).ToSprite("Flamme", new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>
    /// La flamme lancée par un onibi. Elle vole lentement : on l'évite, ou on la renvoie d'un coup de sabre.
    /// visualOnly = chez un invité en coop, c'est l'hôte qui compte les dégâts.
    /// </summary>
    public class SpiritFlame : MonoBehaviour
    {
        public static readonly List<SpiritFlame> All = new List<SpiritFlame>();
        static readonly Color Purple = new Color(0.8f, 0.5f, 1f), Friend = new Color(0.45f, 0.95f, 1f);

        Vector2 dir;
        float speed = 4.2f, left = 9f;
        int damage;
        bool visualOnly, returned;
        SpriteRenderer sr;

        public static SpiritFlame Shoot(Vector2 from, Vector2 dir, int damage, bool visualOnly, Color? color = null)
        {
            var sr = VillageGame.Instance.CreateSprite("Flamme d'onibi", CombatFx.Flame(), from, null, 340, lit: false);
            sr.color = color ?? Purple;
            var f = sr.gameObject.AddComponent<SpiritFlame>();
            f.sr = sr;
            f.dir = dir.normalized;
            f.damage = damage;
            f.visualOnly = visualOnly;
            return f;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Un coup de sabre la renvoie vers l'ennemi le plus proche.</summary>
        public bool Return(Vector2 aim)
        {
            if (returned) return false;
            returned = true;
            var t = Plus.Weapons.Nearest(transform.position, 8f);
            dir = (t != null ? (Vector2)t.position + new Vector2(0f, 0.4f) - (Vector2)transform.position : aim).normalized;
            speed = 11f;
            left = 9f;
            sr.color = Friend;
            Sparkles.Burst(transform.position, new[] { Friend, Color.white }, 8, 4f, 0.4f);
            return true;
        }

        void Update()
        {
            float step = speed * Time.deltaTime;
            left -= step;
            Vector2 p = (Vector2)transform.position + dir * step;
            transform.position = p;
            transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.time * 18f));
            if (left <= 0f) { Destroy(gameObject); return; }

            if (returned)
            {
                foreach (var c in Physics2D.OverlapCircleAll(p, 0.4f))
                {
                    var d = c.GetComponentInParent<IDamageable>();
                    if (d == null || !d.Alive) continue;
                    d.TakeHit(3, p - dir);
                    AudioManager.Play(Sfx.Hit);
                    Destroy(gameObject);
                    return;
                }
                return;
            }

            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            if (player != null && Vector2.Distance((Vector2)player.transform.position + new Vector2(0f, 0.4f), p) < 0.5f)
            {
                if (!visualOnly) player.GetComponent<PlayerHealth>()?.Hurt(damage, p - dir);
                Burst();
                return;
            }
            if (visualOnly || NetSync.Instance == null) return;
            foreach (var r in NetSync.Instance.Remotes)
                if (r != null && Vector2.Distance(r.Position + new Vector2(0f, 0.4f), p) < 0.5f) { NetSync.Instance.SendHurt(r.clientId, damage, p - dir); Burst(); return; }
        }

        void Burst()
        {
            Sparkles.Burst(transform.position, new[] { sr.color, Color.white }, 8, 3.5f, 0.4f);
            Destroy(gameObject);
        }
    }
}
