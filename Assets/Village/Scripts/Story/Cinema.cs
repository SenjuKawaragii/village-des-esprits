using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Character;
using Village.Combat;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Story
{
    /// <summary>Ce qui tombe ou vole devant un plan.</summary>
    public enum CineFx { Rien, Neige, Braises, Petales, Lucioles, Pluie, Cendres }

    /// <summary>Un plan de cinématique : une image peinte qui bouge doucement, et une phrase.</summary>
    public class Shot
    {
        public string art;                 // le dessin (voir CinemaArt)
        public string text;                // « Qui|texte », ou la voix du conteur
        public CineLook look;
        public CineFx fx;
        public float zoomFrom = 1f, zoomTo = 1.12f;
        public Vector2 panFrom, panTo;     // en part de l'écran (0.05 = un peu)
        public bool flash, shake;
        public string[] faces;             // photo : les visages devant (« Toi », « Kurama », « Akari »…)
    }

    /// <summary>
    /// Les cinématiques de l'histoire :
    /// - Play : une suite de plans peints (film, passé en sépia, futur bleuté), qui bougent doucement, avec des bandes noires ;
    ///   ou une photo (le cadre blanc tombe sur la table, avec les visages et une légende écrite à la main).
    /// - FinalBlow : la fin d'un grand combat. Tout ralentit, l'écran se resserre, un éclair… puis le coup final,
    ///   comme un petit film : le héros fonce, le trait blanc, le boss coupé en deux, son nom en grand.
    /// Toucher fait avancer ; « Passer » saute tout.
    /// </summary>
    public class Cinema : MonoBehaviour
    {
        static Cinema instance;
        public static bool Playing => instance != null && instance.busy;

        static Cinema Get()
        {
            if (instance == null) instance = new GameObject("Cinématiques").AddComponent<Cinema>();
            return instance;
        }

        bool busy, clicked, skip;
        GameObject root;
        RectTransform rootRect, artRect, photoRect, facesRow, fxRoot, duelRoot, heroRect, bossTop, bossBottom, slashRect, nameRect;
        Image artImg, photoImg, top, bottom, flash, fade, edges, speed, duelBg, hero, bossA, bossB, slash;
        Text who, text, caption, bossName, bossTitle;
        GameObject skipButton;
        readonly List<Image> bits = new List<Image>();
        readonly List<Vector2> bitSpeed = new List<Vector2>();
        readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();
        readonly List<Image> faceImages = new List<Image>();

        Shot shot;
        float shotStart, shake, flashA;
        CineFx fx;

        // ------------------------------------------------------------------ Construction

        void Awake()
        {
            var canvas = UIFactory.CreateCanvas("Cinématique", 60);
            canvas.transform.SetParent(transform, false);
            root = canvas.gameObject;
            rootRect = (RectTransform)root.transform;

            var black = UIFactory.Panel(root.transform, "Noir", Color.black);
            black.rectTransform.Stretch();
            var screen = UIFactory.Rect("Écran", root.transform);
            screen.Stretch();
            screen.gameObject.AddComponent<RectMask2D>();

            artImg = UIFactory.Icon(screen, "Plan", null);
            artImg.preserveAspect = false;
            artRect = artImg.rectTransform;
            artRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));

            // La photo : un cadre blanc, l'image, les visages, et la légende
            var frame = UIFactory.Panel(screen, "Photo", new Color(0.97f, 0.95f, 0.9f));
            frame.raycastTarget = false;
            photoRect = frame.rectTransform;
            photoRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1180f, 820f));
            photoImg = UIFactory.Icon(photoRect, "Image", null);
            photoImg.preserveAspect = false;
            photoImg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1100f, 619f));
            facesRow = UIFactory.Rect("Visages", photoImg.rectTransform);
            facesRow.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(1100f, 260f));
            caption = UIFactory.Label(photoRect, "", 40);
            caption.color = new Color(0.25f, 0.17f, 0.17f);
            caption.fontStyle = FontStyle.Italic;
            caption.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1080f, 120f));

            fxRoot = UIFactory.Rect("Effets", screen);
            fxRoot.Stretch();
            for (int i = 0; i < 46; i++)
            {
                var b = UIFactory.Panel(fxRoot, "Grain", Color.white);
                b.raycastTarget = false;
                b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                b.gameObject.SetActive(false);
                bits.Add(b);
                bitSpeed.Add(Vector2.zero);
            }

            // La fin d'un combat
            duelRoot = UIFactory.Rect("Coup final", screen);
            duelRoot.Stretch();
            duelBg = UIFactory.Icon(duelRoot, "Fond", null);
            duelBg.preserveAspect = false;
            duelBg.rectTransform.Stretch(-60f);
            hero = UIFactory.Icon(duelRoot, "Héros", null);
            heroRect = hero.rectTransform;
            heroRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 520f));
            bossA = UIFactory.Icon(duelRoot, "Boss (haut)", null);
            bossB = UIFactory.Icon(duelRoot, "Boss (bas)", null);
            foreach (var b in new[] { bossA, bossB }) { b.type = Image.Type.Filled; b.fillMethod = Image.FillMethod.Vertical; b.fillAmount = 1f; }
            bossTop = bossA.rectTransform;
            bossBottom = bossB.rectTransform;
            slash = UIFactory.Panel(duelRoot, "Trait", Color.white);
            slash.raycastTarget = false;
            slashRect = slash.rectTransform;
            slashRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(380f, 0f), new Vector2(0f, 26f));
            slashRect.localEulerAngles = new Vector3(0f, 0f, 28f);
            bossName = UIFactory.Label(duelRoot, "", 110);
            bossName.font = UIFactory.TitleFont;
            bossName.gameObject.AddComponent<Outline>().effectDistance = new Vector2(5f, -5f);
            nameRect = bossName.rectTransform;
            nameRect.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1800f, 140f));
            bossTitle = UIFactory.Label(duelRoot, "", 44);
            bossTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -392f), new Vector2(1600f, 60f));

            edges = UIFactory.Icon(screen, "Bords", null);
            edges.preserveAspect = false;
            edges.rectTransform.Stretch();
            speed = UIFactory.Icon(screen, "Vitesse", null);
            speed.preserveAspect = false;
            speed.rectTransform.Stretch(-40f);

            top = UIFactory.Panel(root.transform, "Bande du haut", Color.black);
            top.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(5000f, 0f));
            bottom = UIFactory.Panel(root.transform, "Bande du bas", Color.black);
            bottom.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(5000f, 0f));
            who = UIFactory.Label(root.transform, "", 34, TextAnchor.UpperCenter);
            who.color = UIFactory.AccentColor;
            who.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 46f));
            text = UIFactory.Label(root.transform, "", 32, TextAnchor.UpperCenter);
            text.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1500f, 130f));

            flash = UIFactory.Panel(root.transform, "Éclair", Color.clear);
            flash.raycastTarget = false;
            flash.rectTransform.Stretch();
            fade = UIFactory.Panel(root.transform, "Fondu", Color.clear);
            fade.raycastTarget = false;
            fade.rectTransform.Stretch();

            // Toucher n'importe où fait avancer ; le bouton « Passer » saute tout
            var tap = UIFactory.MakeButton(root.transform, null, () => clicked = true, 20, "Suite");
            tap.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            tap.GetComponent<RectTransform>().Stretch();
            var pass = UIFactory.MakeButton(root.transform, "Passer ▶▶", () => skip = true, 24);
            pass.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(220f, 64f));
            pass.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.55f);
            skipButton = pass.gameObject;

            root.SetActive(false);
        }

        Sprite Art(string id, CineLook look, bool keep = false)
        {
            string key = id + "/" + look;
            if (made.TryGetValue(key, out var s) && s != null) return s;
            s = new PixelCanvas(CinemaArt.W, CinemaArt.H).Paste(CinemaArt.Paint(id, look)).ToSprite("Plan " + id, new Vector2(0.5f, 0.5f));
            if (keep) s.name = "garder";
            return made[key] = s;
        }

        /// <summary>On jette les grandes images une fois la cinématique finie (sauf les calques du coup final, tout petits à refaire).</summary>
        void Release()
        {
            var keep = new Dictionary<string, Sprite>();
            foreach (var kv in made)
            {
                if (kv.Value == null) continue;
                if (kv.Value.name == "garder") { keep[kv.Key] = kv.Value; continue; }
                Destroy(kv.Value.texture);
                Destroy(kv.Value);
            }
            made.Clear();
            foreach (var kv in keep) made[kv.Key] = kv.Value;
        }

        // ------------------------------------------------------------------ Jouer une suite de plans

        /// <summary>Joue une cinématique, puis appelle done (même si on l'a passée).</summary>
        public static void Play(Shot[] shots, Action done)
        {
            if (shots == null || shots.Length == 0 || Playing) { done?.Invoke(); return; }
            var c = Get();
            c.StartCoroutine(c.Run(shots, done));
        }

        bool Pressed()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool p = clicked || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { VillageGame.ConsumeEscape(); skip = true; }
            clicked = false;
            return p;
        }

        static string Me()
        {
            var p = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            string me = p != null ? p.GetComponent<CharacterVisual>()?.Current.name : null;
            return string.IsNullOrWhiteSpace(me) ? "Toi" : me;
        }

        void Begin()
        {
            busy = true;
            skip = clicked = false;
            root.SetActive(true);
            skipButton.SetActive(true);
            HUD.Instance?.HideDialogue();
            VillageGame.SetBlocking(this, true);
        }

        void End()
        {
            shot = null;
            fx = CineFx.Rien;
            foreach (var b in bits) b.gameObject.SetActive(false);
            root.SetActive(false);
            Release();
            VillageGame.SetBlocking(this, false);
            busy = false;
        }

        IEnumerator Run(Shot[] shots, Action done)
        {
            Begin();
            duelRoot.gameObject.SetActive(false);
            edges.enabled = speed.enabled = false;
            fade.color = Color.black;
            AudioManager.Play(Sfx.Spirit);
            yield return null;
            foreach (var s in shots)
            {
                if (skip) break;
                Show(s);
                yield return Fade(1f, 0f, 0.5f);
                if (s.flash) { flashA = 1f; AudioManager.Play(Sfx.Hit); }
                if (s.shake) shake = 1f;
                if (s.look == CineLook.Photo) AudioManager.Play(Sfx.Click);

                // La phrase s'écrit lettre par lettre ; un appui l'affiche en entier, un autre passe au plan suivant
                string line = s.text ?? "";
                int cut = line.IndexOf('|');
                string speaker = cut > 0 ? line.Substring(0, cut) : "";
                line = line.Substring(cut + 1).Replace("{nom}", Me());
                if (speaker == "Toi") speaker = Me();
                bool photo = s.look == CineLook.Photo;
                Text target = photo ? caption : text;
                who.text = photo ? "" : speaker;
                float t = 0f;
                for (; t * 40f < line.Length && !skip; t += Time.unscaledDeltaTime)
                {
                    target.text = line.Substring(0, Mathf.Min(line.Length, Mathf.FloorToInt(t * 40f)));
                    yield return null;
                    if (Pressed()) break;
                }
                target.text = line;
                float shown = Time.unscaledTime;
                yield return null;
                while (!skip && !(Pressed() && Time.unscaledTime - shown > 0.35f)) yield return null;
                if (!skip) yield return Fade(0f, 1f, 0.4f);
            }
            if (skip) yield return Fade(fade.color.a, 1f, 0.25f);
            End();
            done?.Invoke();
        }

        void Show(Shot s)
        {
            shot = s;
            shotStart = Time.unscaledTime;
            bool photo = s.look == CineLook.Photo;
            artImg.gameObject.SetActive(!photo);
            photoRect.gameObject.SetActive(photo);
            text.text = caption.text = who.text = "";
            Color ink = s.look == CineLook.Passe ? new Color(0.96f, 0.86f, 0.69f) : s.look == CineLook.Futur ? new Color(0.62f, 0.92f, 1f) : Color.white;
            text.color = ink;
            text.fontStyle = s.look == CineLook.Passe ? FontStyle.Italic : FontStyle.Normal;
            float bar = photo ? 0f : 1f;
            top.rectTransform.sizeDelta = new Vector2(5000f, 120f * bar);
            bottom.rectTransform.sizeDelta = new Vector2(5000f, photo ? 0f : 210f);
            foreach (var f in faceImages) if (f != null) Destroy(f.gameObject);
            faceImages.Clear();
            if (photo)
            {
                photoImg.sprite = Art(s.art, CineLook.Photo);
                var faces = s.faces ?? new string[0];
                for (int i = 0; i < faces.Length; i++)
                {
                    var sprite = Face(faces[i]);
                    if (sprite == null) continue;
                    var img = UIFactory.Icon(facesRow, faces[i], sprite);
                    float x = (i - (faces.Length - 1) / 2f) * Mathf.Min(190f, 1000f / Mathf.Max(1, faces.Length));
                    img.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 10f + (i % 2) * 14f), new Vector2(210f, 210f));
                    faceImages.Add(img);
                }
            }
            else artImg.sprite = Art(s.art, s.look);
            StartFx(s.fx);
        }

        /// <summary>Un visage pour les photos : le perso, Kurama, ou un personnage de l'histoire.</summary>
        static Sprite Face(string name)
        {
            if (name == "Toi")
            {
                var p = VillageGame.Instance != null ? VillageGame.Instance.player : null;
                var v = p != null ? p.GetComponentInChildren<CharacterVisual>() : null;
                return v != null && v.target != null ? v.target.sprite : null;
            }
            return SideQuests.Face(name);
        }

        IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, to);
        }

        // ------------------------------------------------------------------ Ce qui bouge pendant un plan

        void Update()
        {
            if (!busy) return;
            float dt = Time.unscaledDeltaTime;
            flashA = Mathf.MoveTowards(flashA, 0f, dt * 2.5f);
            flash.color = new Color(1f, 1f, 1f, flashA);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f);
            Vector2 jolt = shake > 0f ? UnityEngine.Random.insideUnitCircle * 22f * shake : Vector2.zero;

            Vector2 size = rootRect.rect.size;
            if (shot != null)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shotStart) / 8f));
                if (shot.look == CineLook.Photo)
                {
                    // La photo tombe sur la table, en tournant un peu
                    float drop = Mathf.Clamp01((Time.unscaledTime - shotStart) / 0.45f);
                    float e = 1f - (1f - drop) * (1f - drop);
                    photoRect.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, e);
                    photoRect.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-12f, -3f, e));
                    photoRect.anchoredPosition = new Vector2(0f, 30f) + jolt;
                }
                else
                {
                    float cover = Mathf.Max(size.x / 1920f, size.y / 1080f);
                    float zoom = Mathf.Lerp(shot.zoomFrom, shot.zoomTo, k) * cover;
                    artRect.sizeDelta = new Vector2(1920f, 1080f) * zoom;
                    Vector2 pan = Vector2.Lerp(shot.panFrom, shot.panTo, k);
                    artRect.anchoredPosition = new Vector2(pan.x * size.x, pan.y * size.y) + jolt;
                }
            }
            TickFx(dt, size);
        }

        void StartFx(CineFx f)
        {
            fx = f;
            Vector2 size = rootRect.rect.size;
            for (int i = 0; i < bits.Count; i++)
            {
                var b = bits[i];
                b.gameObject.SetActive(f != CineFx.Rien);
                if (f == CineFx.Rien) continue;
                b.rectTransform.anchoredPosition = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * size.x, UnityEngine.Random.Range(-0.5f, 0.5f) * size.y);
                Respawn(i, size, false);
            }
        }

        void Respawn(int i, Vector2 size, bool edge)
        {
            var b = bits[i];
            var rt = b.rectTransform;
            float r = UnityEngine.Random.value;
            Vector2 v;
            switch (fx)
            {
                case CineFx.Neige: b.color = new Color(1f, 1f, 1f, 0.85f); rt.sizeDelta = Vector2.one * (6f + r * 8f); v = new Vector2(-20f, -60f - r * 50f); break;
                case CineFx.Braises: b.color = new Color(1f, 0.55f + r * 0.3f, 0.2f, 0.9f); rt.sizeDelta = Vector2.one * (5f + r * 6f); v = new Vector2(10f, 70f + r * 80f); break;
                case CineFx.Petales: b.color = new Color(1f, 0.72f, 0.82f, 0.9f); rt.sizeDelta = new Vector2(12f, 8f); v = new Vector2(-90f - r * 60f, -50f - r * 40f); break;
                case CineFx.Lucioles: b.color = new Color(0.85f, 1f, 0.5f, 0.9f); rt.sizeDelta = Vector2.one * 7f; v = UnityEngine.Random.insideUnitCircle * 40f; break;
                case CineFx.Pluie: b.color = new Color(0.7f, 0.8f, 1f, 0.5f); rt.sizeDelta = new Vector2(3f, 30f); v = new Vector2(-120f, -900f - r * 300f); break;
                default: b.color = new Color(0.55f, 0.52f, 0.56f, 0.8f); rt.sizeDelta = Vector2.one * (5f + r * 5f); v = new Vector2(-10f, -40f - r * 30f); break;
            }
            bitSpeed[i] = v;
            if (!edge) return;
            // On repart du bord d'où l'on vient
            float x = UnityEngine.Random.Range(-0.5f, 0.5f) * size.x, y = UnityEngine.Random.Range(-0.5f, 0.5f) * size.y;
            if (Mathf.Abs(v.y) > Mathf.Abs(v.x)) y = (v.y < 0f ? 0.5f : -0.5f) * size.y; else x = (v.x < 0f ? 0.5f : -0.5f) * size.x;
            rt.anchoredPosition = new Vector2(x, y);
        }

        void TickFx(float dt, Vector2 size)
        {
            if (fx == CineFx.Rien) return;
            float time = Time.unscaledTime;
            for (int i = 0; i < bits.Count; i++)
            {
                var rt = bits[i].rectTransform;
                Vector2 v = bitSpeed[i];
                if (fx == CineFx.Neige || fx == CineFx.Petales) v.x += Mathf.Sin(time * 1.5f + i) * 30f;
                if (fx == CineFx.Lucioles) { v = new Vector2(Mathf.Sin(time * 0.7f + i * 1.3f), Mathf.Cos(time * 0.9f + i)) * 40f; bits[i].color = new Color(0.85f, 1f, 0.5f, 0.45f + 0.45f * Mathf.Sin(time * 3f + i)); }
                Vector2 p = rt.anchoredPosition + v * dt;
                rt.anchoredPosition = p;
                if (fx == CineFx.Petales) rt.localEulerAngles = new Vector3(0f, 0f, time * 90f + i * 40f);
                if (Mathf.Abs(p.x) > size.x * 0.55f || Mathf.Abs(p.y) > size.y * 0.55f) Respawn(i, size, true);
            }
        }

        // ------------------------------------------------------------------ La fin d'un grand combat

        /// <summary>Un grand ennemi vient de tomber : ralenti, éclair, et le coup final comme dans un film.</summary>
        public static void FinalBlow(RealmCreature c)
        {
            if (c == null) return;
            var where = RealmManager.Instance != null ? RealmManager.Instance.Where : RealmManager.Place.Village;
            if (Playing || where == RealmManager.Place.Tower || where == RealmManager.Place.Arena || VillageGame.Instance == null) { CombatFx.Stop(0.18f); return; }
            Sprite foe = null;
            float best = 0f;
            foreach (var sr in c.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr.sprite == null) continue;
                float area = sr.sprite.rect.width * sr.sprite.rect.height;
                if (area > best) { best = area; foe = sr.sprite; }
            }
            string full = c.info.name ?? "";
            int comma = full.IndexOf(',');
            string name = comma > 0 ? full.Substring(0, comma) : full, title = comma > 0 ? full.Substring(comma + 1).Trim() : "";
            var me = Get();
            me.StartCoroutine(me.Blow(foe, c.info.color, name, title));
        }

        IEnumerator Blow(Sprite foe, Color color, string name, string title)
        {
            const float slow = 0.08f;
            bool coop = Network.NetSession.Active;
            busy = true;
            skip = clicked = false;
            shot = null;
            fx = CineFx.Rien;
            root.SetActive(true);
            skipButton.SetActive(false);
            artImg.gameObject.SetActive(false);
            photoRect.gameObject.SetActive(false);
            duelRoot.gameObject.SetActive(false);
            who.text = text.text = "";
            fade.color = Color.clear;
            edges.sprite = Art("bords", CineLook.Film, true);
            speed.sprite = Art("vitesse", CineLook.Film, true);
            edges.enabled = speed.enabled = true;
            if (!coop) Time.timeScale = slow;
            CombatFx.Shake(0.35f);

            // 1. Le ralenti : l'écran se resserre, les traits de vitesse tournent
            for (float t = 0f; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / 0.3f);
                top.rectTransform.sizeDelta = new Vector2(5000f, 150f * k);
                bottom.rectTransform.sizeDelta = new Vector2(5000f, 150f * k);
                edges.color = new Color(1f, 1f, 1f, k);
                speed.color = new Color(1f, 1f, 1f, 0.75f * k);
                speed.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 6f);
                speed.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 30f));
                yield return null;
            }

            // 2. L'éclair, puis le coup final
            flashA = 1f;
            AudioManager.Play(Sfx.Hit);
            VillageGame.SetBlocking(this, true);
            edges.enabled = speed.enabled = false;
            duelRoot.gameObject.SetActive(true);
            duelBg.sprite = Art("duel", CineLook.Film, true);
            duelBg.color = Color.Lerp(color, Color.white, 0.15f);
            var player = VillageGame.Instance.player;
            var visual = player != null ? player.GetComponentInChildren<CharacterVisual>() : null;
            hero.sprite = visual != null && visual.target != null ? visual.target.sprite : null;
            hero.enabled = hero.sprite != null;
            bossA.sprite = bossB.sprite = foe;
            bossA.enabled = bossB.enabled = foe != null;
            bossA.fillAmount = bossB.fillAmount = 1f;
            bossA.color = bossB.color = Color.white;
            bossName.text = name.ToUpperInvariant();
            bossTitle.text = string.IsNullOrEmpty(title) ? "— vaincu —" : $"{title} — vaincu";
            bossName.color = bossTitle.color = new Color(1f, 1f, 1f, 0f);
            bool cut = false;
            for (float t = 0f; t < 2.8f && !skip; t += Time.unscaledDeltaTime)
            {
                float rush = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f);
                heroRect.anchoredPosition = new Vector2(Mathf.Lerp(-1150f, -430f, rush) + (t > 0.45f ? (t - 0.45f) * 40f : 0f), -40f);
                heroRect.localScale = new Vector3(1f, 1f, 1f) * Mathf.Lerp(1.3f, 1f, rush);
                Vector2 boss = new Vector2(400f, -20f), size = new Vector2(560f, 560f);
                if (t < 0.55f)
                {
                    Vector2 shiver = UnityEngine.Random.insideUnitCircle * 10f;
                    bossTop.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), boss + shiver, size);
                    bossBottom.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), boss + shiver, size);
                    bossB.enabled = false;
                }
                else
                {
                    if (!cut)
                    {
                        cut = true;
                        AudioManager.Play(Sfx.YokaiDie);
                        shake = 1f;
                        flashA = 0.7f;
                        bossB.enabled = bossA.sprite != null;
                        bossA.fillOrigin = (int)Image.OriginVertical.Top;
                        bossB.fillOrigin = (int)Image.OriginVertical.Bottom;
                        bossA.fillAmount = bossB.fillAmount = 0.5f;
                    }
                    float apart = Mathf.Clamp01((t - 0.55f) / 1.2f);
                    float e = 1f - (1f - apart) * (1f - apart);
                    bossTop.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), boss + new Vector2(70f, 46f) * e, size);
                    bossBottom.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), boss + new Vector2(-50f, -40f) * e, size);
                    bossTop.localEulerAngles = new Vector3(0f, 0f, -8f * e);
                    bossBottom.localEulerAngles = new Vector3(0f, 0f, 5f * e);
                    float gone = Mathf.Clamp01((t - 1.6f) / 0.8f);
                    bossA.color = bossB.color = new Color(1f, 1f, 1f, 1f - gone);
                }
                // Le trait blanc qui traverse
                float s = Mathf.Clamp01((t - 0.42f) / 0.12f), fadeSlash = Mathf.Clamp01((t - 0.75f) / 0.5f);
                slashRect.sizeDelta = new Vector2(2600f * s, 26f * (1f - fadeSlash * 0.8f));
                slash.color = new Color(1f, 1f, 1f, 1f - fadeSlash);
                // Le nom, en grand
                float n = Mathf.Clamp01((t - 0.75f) / 0.25f);
                bossName.color = bossTitle.color = new Color(1f, 1f, 1f, n);
                nameRect.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, n);
                yield return null;
                if (Pressed() && t > 0.8f) break;
            }

            // 3. On revient au jeu
            yield return Fade(0f, 1f, 0.3f);
            duelRoot.gameObject.SetActive(false);
            top.rectTransform.sizeDelta = bottom.rectTransform.sizeDelta = new Vector2(5000f, 0f);
            if (!coop && Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f;
            yield return Fade(1f, 0f, 0.3f);
            End();
        }

        void OnDestroy()
        {
            if (Mathf.Approximately(Time.timeScale, 0.08f)) Time.timeScale = 1f;
            VillageGame.SetBlocking(this, false);
        }
    }
}
