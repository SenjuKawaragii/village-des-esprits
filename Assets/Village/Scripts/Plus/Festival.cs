using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Life;
using Village.Player;
using Village.UI;
using Random = UnityEngine.Random;

namespace Village.Plus
{
    // ====================================================================== Les stands de fête

    /// <summary>
    /// Les jours de fête, quatre stands s'installent près de la place : poissons rouges, tir à l'arc, anneaux, bateaux en papier.
    /// Le premier essai de chaque jeu rapporte un vrai lot ; ensuite on rejoue pour le plaisir.
    /// </summary>
    public class FestivalStands : MonoBehaviour
    {
        static readonly string[] Names = { "Pêche aux poissons rouges", "Tir à l'arc", "Lancer d'anneaux", "Course de bateaux en papier" };
        static readonly Vector2[] Spots =
        {
            new Vector2(-8f, -0.5f), new Vector2(-5.8f, -0.5f), new Vector2(5.6f, -0.5f), new Vector2(7.8f, -0.5f),
            new Vector2(-7f, -5f), new Vector2(-4.5f, -5f), new Vector2(-7f, -10f), new Vector2(-4f, -10f), new Vector2(4f, -10f), new Vector2(7f, -10f),
        };

        Transform root;
        int shownDay = -1;

        void Update()
        {
            if (!P.Started || shownDay == LifeManager.Day) return;
            shownDay = LifeManager.Day;
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("Stands de fête").transform;
            root.SetParent(transform, false);
            if (!LifeManager.FestivalToday) return;
            int kind = 0;
            foreach (var spot in Spots)
            {
                if (kind >= Names.Length) break;
                bool free = true;
                foreach (var c in Physics2D.OverlapBoxAll(spot + new Vector2(0f, 0.5f), new Vector2(2f, 0.9f), 0f))
                    if (!c.isTrigger && c.attachedRigidbody == null) free = false;
                if (!free) continue;
                int k = kind++;
                var sr = P.Game.CreateSprite(Names[k], PlusArt.Stall(k), spot, root);
                P.Solid(sr.gameObject, 1.9f, 0.6f);
                P.Prop(sr.gameObject, p => "Jouer : " + Names[k], p => { MiniGames.Play(k); return true; });
            }
        }

        /// <summary>Donne le lot (points de 0 à 3).</summary>
        public static void Reward(int kind, int points, string text)
        {
            var s = P.S;
            if (s.gamesDay != LifeManager.Day) { s.gamesDay = LifeManager.Day; s.gamesMask = 0; }
            bool first = (s.gamesMask & (1 << kind)) == 0;
            s.gamesMask |= 1 << kind;
            int coins = first ? 5 + points * 10 : points;
            P.Inv.AddCoins(coins);
            string extra = "";
            if (first)
            {
                Skills.AddXp(2 + points * 2);
                RimuruNpc.AddFriendship(RimuruNpc.Following ? 2 : 0);
                if (points >= 3)
                {
                    var prize = new[] { ItemId.Koi, ItemId.FeuArtifice, ItemId.Cristal, ItemId.Sushi }[kind];
                    P.Give(prize, 1);
                    extra = $" et le gros lot : 1 {ItemDatabase.Name(prize)} !";
                }
            }
            AudioManager.Play(points > 0 ? Sfx.Coin : Sfx.Hurt);
            P.Say(Names[kind], $"{text} (+{coins} pièces{extra})" + (first ? "" : "\nTu as déjà gagné ton lot ici aujourd'hui : c'était pour le plaisir !"), 6f);
        }
    }

    // ====================================================================== Les mini-jeux

    /// <summary>Les quatre mini-jeux, dans une petite fenêtre. Tout se joue au clic, au doigt, ou avec Espace / Action.</summary>
    public class MiniGames : MonoBehaviour
    {
        static MiniGames instance;
        GameObject ui;
        RectTransform area;
        Text title, info;
        bool running, quit;

        public static void Play(int kind)
        {
            if (instance == null) instance = new GameObject("Mini-jeux").AddComponent<MiniGames>();
            if (!instance.running) instance.StartCoroutine(instance.Run(kind));
        }

        void Awake()
        {
            var canvas = UIFactory.CreateCanvas("Mini-jeu", 58);
            canvas.transform.SetParent(transform, false);
            ui = canvas.gameObject;
            var panel = UIFactory.Panel(canvas.transform, "Panneau", UIFactory.PanelColor);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 820f));
            title = UIFactory.Label(panel.transform, "", 40);
            title.color = UIFactory.AccentColor;
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(1000f, 60f));
            info = UIFactory.Label(panel.transform, "", 28);
            info.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1180f, 90f));
            var close = UIFactory.MakeButton(panel.transform, "X", () => quit = true, 32);
            close.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(64f, 64f));
            var a = UIFactory.Panel(panel.transform, "Jeu", new Color(0.2f, 0.16f, 0.26f, 1f));
            area = a.rectTransform;
            area.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(1160f, 600f));
            area.gameObject.AddComponent<RectMask2D>();
            ui.SetActive(false);
        }

        void OnDestroy() => VillageGame.SetBlocking(this, false);

        bool Escape()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); quit = true; }
            return quit;
        }

        static bool Pressed()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var ptr = Pointer.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame) || (ptr != null && ptr.press.wasPressedThisFrame);
        }

        Image Box(string name, Color c, Vector2 pos, Vector2 size)
        {
            var i = UIFactory.Panel(area, name, c);
            i.raycastTarget = false;
            i.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return i;
        }

        Image Pic(Sprite s, Vector2 pos, float size)
        {
            var i = UIFactory.Icon(area, "Image", s);
            i.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            return i;
        }

        IEnumerator Run(int kind)
        {
            running = true;
            quit = false;
            foreach (Transform c in area) Destroy(c.gameObject);
            ui.SetActive(true);
            VillageGame.SetBlocking(this, true);
            yield return null;
            points = -1;
            switch (kind)
            {
                case 0: yield return Goldfish(); break;
                case 1: yield return Archery(); break;
                case 2: yield return Rings(); break;
                default: yield return Boats(); break;
            }
            ui.SetActive(false);
            VillageGame.SetBlocking(this, false);
            running = false;
            if (points >= 0 && !quit) FestivalStands.Reward(kind, points, result);
        }

        int points;
        string result;

        // ------------------------------------------------------------------ Poissons rouges : attraper avec l'épuisette en papier

        IEnumerator Goldfish()
        {
            title.text = "Pêche aux poissons rouges";
            Box("Eau", new Color(0.22f, 0.55f, 0.68f), Vector2.zero, new Vector2(1100f, 540f));
            const int N = 7;
            var fish = new Image[N];
            var pos = new Vector2[N];
            var vel = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                pos[i] = new Vector2(Random.Range(-450f, 450f), Random.Range(-200f, 200f));
                vel[i] = Random.insideUnitCircle.normalized * Random.Range(120f, 240f);
                fish[i] = Pic(ItemDatabase.Icon(ItemId.Koi), pos[i], 80f);
                if (i > 0) fish[i].color = new Color(1f, 0.5f, 0.45f); // rouges, et un seul doré
            }
            var net = Pic(PlusArt.Ring(), Vector2.zero, 130f);
            Vector2 np = Vector2.zero, lastPtr = Vector2.zero;
            var move = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
            int caught = 0, paper = 4;
            float t = 22f;
            while (t > 0f && paper > 0 && caught < N && !Escape())
            {
                t -= Time.deltaTime;
                info.text = $"Vise un poisson et clique (ou flèches + Espace). Le papier se déchire quand tu rates !\nAttrapés : {caught}   ·   Papier : {paper}   ·   {Mathf.CeilToInt(t)} s";
                var ptr = Pointer.current;
                if (ptr != null && (ptr.position.ReadValue() != lastPtr || ptr.press.wasPressedThisFrame))
                {
                    lastPtr = ptr.position.ReadValue();
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(area, lastPtr, null, out np);
                }
                if (move != null) np += move.ReadValue<Vector2>() * 520f * Time.deltaTime;
                np = new Vector2(Mathf.Clamp(np.x, -560f, 560f), Mathf.Clamp(np.y, -280f, 280f));
                net.rectTransform.anchoredPosition = np;

                for (int i = 0; i < N; i++)
                {
                    if (fish[i] == null) continue;
                    if (Random.value < Time.deltaTime * 0.7f) vel[i] = Random.insideUnitCircle.normalized * Random.Range(140f, 280f);
                    pos[i] += vel[i] * Time.deltaTime;
                    if (Mathf.Abs(pos[i].x) > 500f) { vel[i].x = -Mathf.Sign(pos[i].x) * Mathf.Abs(vel[i].x); pos[i].x = Mathf.Clamp(pos[i].x, -500f, 500f); }
                    if (Mathf.Abs(pos[i].y) > 225f) { vel[i].y = -Mathf.Sign(pos[i].y) * Mathf.Abs(vel[i].y); pos[i].y = Mathf.Clamp(pos[i].y, -225f, 225f); }
                    fish[i].rectTransform.anchoredPosition = pos[i];
                }

                if (Pressed())
                {
                    int best = -1;
                    float d = 75f;
                    for (int i = 0; i < N; i++) if (fish[i] != null && Vector2.Distance(pos[i], np) < d) { d = Vector2.Distance(pos[i], np); best = i; }
                    if (best >= 0) { caught++; Destroy(fish[best].gameObject); fish[best] = null; AudioManager.Play(Sfx.Pickup); }
                    else { paper--; AudioManager.Play(Sfx.Water); }
                }
                yield return null;
            }
            points = caught >= 5 ? 3 : caught >= 3 ? 2 : caught >= 1 ? 1 : 0;
            result = $"Tu as attrapé {caught} poisson(s) ! On les remet à l'eau, ils sont contents.";
        }

        // ------------------------------------------------------------------ Un curseur qui va et vient : tir à l'arc et anneaux

        IEnumerator WaitPress(Image cursor, float width, float speed, Action<float> done)
        {
            float t = Random.value * 10f;
            yield return null;
            while (!Escape())
            {
                t += Time.deltaTime * speed;
                float x = Mathf.PingPong(t, 2f) - 1f;
                cursor.rectTransform.anchoredPosition = new Vector2(x * width / 2f, cursor.rectTransform.anchoredPosition.y);
                if (Pressed()) { done(x); yield break; }
                yield return null;
            }
        }

        IEnumerator Archery()
        {
            title.text = "Tir à l'arc";
            float[] rings = { 300f, 220f, 140f, 60f };
            Color[] colors = { new Color(0.95f, 0.92f, 0.84f), new Color(0.3f, 0.5f, 0.75f), new Color(0.8f, 0.3f, 0.28f), new Color(1f, 0.85f, 0.35f) };
            for (int i = 0; i < rings.Length; i++)
            {
                var r = Pic(PlusArt.Ball("ffffff", 48), new Vector2(0f, 70f), rings[i]);
                r.color = colors[i];
            }
            Box("Barre", new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -200f), new Vector2(900f, 36f));
            Box("Centre", new Color(1f, 0.85f, 0.35f), new Vector2(0f, -200f), new Vector2(70f, 36f));
            var cursor = Box("Curseur", Color.white, new Vector2(0f, -200f), new Vector2(12f, 64f));
            int score = 0;
            for (int shot = 0; shot < 4 && !quit; shot++)
            {
                info.text = $"Tire (Espace ou clic) quand le curseur est au centre.\nFlèche {shot + 1}/4   ·   Points : {score}";
                float at = 2f;
                yield return WaitPress(cursor, 900f, 1.3f + shot * 0.35f, x => at = x);
                if (quit) yield break;
                float off = Mathf.Abs(at);
                int pts = off < 0.08f ? 10 : off < 0.2f ? 6 : off < 0.4f ? 3 : off < 0.6f ? 1 : 0;
                score += pts;
                AudioManager.Play(pts > 0 ? Sfx.Hit : Sfx.Swing);
                var arrow = Pic(PlusArt.Arrow(), new Vector2(at * 330f, 70f + Random.Range(-25f, 25f)), 70f);
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                info.text = pts >= 10 ? "EN PLEIN CENTRE !" : pts > 0 ? $"+{pts} points" : "À côté…";
                yield return new WaitForSeconds(0.7f);
            }
            points = score >= 30 ? 3 : score >= 18 ? 2 : score >= 6 ? 1 : 0;
            result = $"{score} points sur 40 !";
        }

        IEnumerator Rings()
        {
            title.text = "Lancer d'anneaux";
            Box("Sol", new Color(0.45f, 0.33f, 0.24f), new Vector2(0f, -60f), new Vector2(1060f, 60f));
            Box("Barre", new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -220f), new Vector2(1000f, 36f));
            var zone = Box("Zone", new Color(0.4f, 0.8f, 0.45f), new Vector2(0f, -220f), new Vector2(140f, 36f));
            var peg = Box("Piquet", new Color(0.95f, 0.8f, 0.35f), new Vector2(0f, 40f), new Vector2(26f, 160f));
            var cursor = Box("Curseur", Color.white, new Vector2(0f, -220f), new Vector2(12f, 64f));
            int got = 0;
            for (int i = 0; i < 5 && !quit; i++)
            {
                float target = Random.Range(-0.75f, 0.75f), size = 150f - i * 18f;
                zone.rectTransform.anchoredPosition = new Vector2(target * 500f, -220f);
                zone.rectTransform.sizeDelta = new Vector2(size, 36f);
                peg.rectTransform.anchoredPosition = new Vector2(target * 500f, 40f);
                info.text = $"Lance l'anneau quand le curseur est dans la zone verte.\nAnneau {i + 1}/5   ·   Réussis : {got}";
                float at = 5f;
                yield return WaitPress(cursor, 1000f, 1.1f + i * 0.25f, x => at = x);
                if (quit) yield break;
                bool ok = Mathf.Abs(at - target) * 500f <= size / 2f + 6f;
                var ring = Pic(PlusArt.Ring(), Vector2.zero, 110f);
                ring.color = new Color(1f, 0.5f, 0.5f);
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    float k = t / 0.45f;
                    ring.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(0f, at * 500f, k), Mathf.Lerp(-250f, ok ? 0f : -40f, k) + Mathf.Sin(k * Mathf.PI) * 260f);
                    yield return null;
                }
                if (ok) got++;
                AudioManager.Play(ok ? Sfx.Coin : Sfx.Swing);
                yield return new WaitForSeconds(0.5f);
                Destroy(ring.gameObject);
            }
            points = got >= 4 ? 3 : got >= 3 ? 2 : got >= 1 ? 1 : 0;
            result = $"{got} anneau(x) sur 5 !";
        }

        // ------------------------------------------------------------------ Bateaux en papier : souffler au bon moment

        IEnumerator Boats()
        {
            title.text = "Course de bateaux en papier";
            string[] names = { "Toi", "Kurama", "Le village" };
            Color[] colors = { Color.white, new Color(0.6f, 0.9f, 1f), new Color(1f, 0.75f, 0.85f) };
            var boats = new Text[3];
            var x = new float[3];
            for (int i = 0; i < 3; i++)
            {
                Box("Ligne d'eau", new Color(0.22f, 0.5f - i * 0.04f, 0.68f), new Vector2(0f, 190f - i * 120f), new Vector2(1100f, 100f));
                boats[i] = UIFactory.Label(area, "▲\n" + names[i], 30);
                boats[i].color = colors[i];
            }
            Box("Arrivée", new Color(1f, 0.85f, 0.35f), new Vector2(490f, 70f), new Vector2(10f, 340f));
            Box("Souffle (fond)", new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -220f), new Vector2(600f, 40f));
            var breath = Box("Souffle", new Color(0.4f, 0.8f, 0.45f), new Vector2(0f, -220f), new Vector2(0f, 40f));
            float power = 0f, speed = 60f;
            while (x[0] < 980f && x[1] < 980f && x[2] < 980f && !Escape())
            {
                power = Mathf.Min(1f, power + Time.deltaTime / 0.75f);
                breath.rectTransform.sizeDelta = new Vector2(600f * power, 40f);
                breath.color = power >= 1f ? new Color(1f, 0.85f, 0.35f) : new Color(0.4f, 0.8f, 0.45f);
                info.text = "Souffle (Espace ou clic) quand la jauge est pleine ! Trop tôt, ton bateau perd de l'élan.";
                if (Pressed())
                {
                    speed = power >= 1f ? speed + 75f : speed * 0.6f;
                    power = 0f;
                    AudioManager.Play(Sfx.Swing);
                }
                speed = Mathf.Lerp(speed, 35f, Time.deltaTime * 0.55f);
                x[0] += speed * Time.deltaTime;
                x[1] += (88f + 30f * Mathf.Sin(Time.time * 1.7f)) * Time.deltaTime;
                x[2] += (76f + 34f * Mathf.Sin(Time.time * 1.1f + 2f)) * Time.deltaTime;
                for (int i = 0; i < 3; i++)
                    boats[i].rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x[i] - 490f, 190f - i * 120f + Mathf.Sin(Time.time * 4f + i) * 5f), new Vector2(170f, 90f));
                yield return null;
            }
            int place = 1 + (x[1] > x[0] ? 1 : 0) + (x[2] > x[0] ? 1 : 0);
            points = place == 1 ? 3 : place == 2 ? 2 : 1;
            result = place == 1 ? "PREMIER ! Ton petit bateau a filé comme le vent !" : $"Tu finis {place}e. Belle course !";
        }
    }

    // ====================================================================== Mode photo

    /// <summary>
    /// Le mode photo (F) : l'interface disparaît, on déplace la caméra (flèches ou souris/doigt), on zoome (molette, + et −),
    /// et Espace (ou le bouton) prend la photo. Les images vont dans le dossier « Photos » de la sauvegarde.
    /// </summary>
    public class PhotoMode : MonoBehaviour
    {
        static PhotoMode instance;
        public static bool Active => instance != null && instance.active;
        public static string Folder => Path.Combine(Application.persistentDataPath, "Photos");

        bool active, shooting;
        GameObject ui;
        Text message;
        Camera cam;
        CameraFollow2D follow;
        Behaviour pixel;
        float size;
        Vector3 center;
        readonly List<Canvas> hidden = new List<Canvas>();

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; VillageGame.SetBlocking(this, false); }

        public static void Toggle()
        {
            if (instance == null) return;
            if (instance.active) instance.Close();
            else if (!VillageGame.UIBlocking) instance.Open();
        }

        void Open()
        {
            cam = Camera.main;
            if (cam == null) return;
            active = true;
            VillageGame.SetBlocking(this, true);
            follow = cam.GetComponent<CameraFollow2D>();
            if (follow != null) follow.enabled = false;
            pixel = cam.GetComponent("PixelPerfectCamera") as Behaviour;
            size = cam.orthographicSize;
            if (pixel != null) pixel.enabled = false;
            cam.orthographicSize = size;
            center = cam.transform.position;

            foreach (var c in FindObjectsByType<Canvas>())
                if (c.enabled && c.isRootCanvas) { c.enabled = false; hidden.Add(c); }

            if (ui == null) BuildUI();
            ui.SetActive(true);
            message.text = "Déplace : flèches ou glisser  ·  Zoom : molette ou + −  ·  Photo : Espace  ·  Échap pour quitter";
        }

        void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("Mode photo", 70);
            canvas.transform.SetParent(transform, false);
            ui = canvas.gameObject;
            message = UIFactory.Label(canvas.transform, "", 26);
            message.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1700f, 50f));
            void Btn(string text, float x, float w, Action act) =>
                UIFactory.MakeButton(canvas.transform, text, act, 28).GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 24f), new Vector2(w, 80f));
            Btn("−", -330f, 90f, () => Zoom(1.2f));
            Btn("+", -230f, 90f, () => Zoom(1f / 1.2f));
            Btn("Prendre la photo", 0f, 340f, Shoot);
            Btn("Quitter", 290f, 200f, Close);
        }

        void Zoom(float f) => size = Mathf.Clamp(size * f, 2.5f, 12f);

        void Close()
        {
            if (!active || shooting) return;
            active = false;
            ui.SetActive(false);
            foreach (var c in hidden) if (c != null) c.enabled = true;
            hidden.Clear();
            if (pixel != null) pixel.enabled = true;
            if (follow != null) { follow.enabled = true; follow.Snap(); }
            VillageGame.SetBlocking(this, false);
        }

        void Update()
        {
            if (!active || shooting || cam == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var ptr = Pointer.current;
            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) { VillageGame.ConsumeEscape(); Close(); return; }
            if ((kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) { Shoot(); return; }

            var move = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
            Vector2 d = move != null ? move.ReadValue<Vector2>() * size * 1.2f * Time.unscaledDeltaTime : Vector2.zero;
            bool onButton = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (ptr != null && ptr.press.isPressed && !onButton) d -= ptr.delta.ReadValue() * (size * 2f / Screen.height);
            if (mouse != null)
            {
                float s = mouse.scroll.ReadValue().y;
                if (s > 0.1f) Zoom(0.9f); else if (s < -0.1f) Zoom(1.1f);
            }
            if (kb != null)
            {
                if (kb.numpadPlusKey.wasPressedThisFrame) Zoom(0.85f);
                if (kb.numpadMinusKey.wasPressedThisFrame) Zoom(1.18f);
            }
            // On reste près du perso : pas question d'explorer la carte avec l'appareil photo !
            Vector2 me = P.Player != null ? (Vector2)P.Player.transform.position : (Vector2)center;
            Vector2 c = (Vector2)center + d;
            c = me + Vector2.ClampMagnitude(c - me, 12f);
            center = new Vector3(c.x, c.y, center.z);
            cam.transform.position = center;
            cam.orthographicSize = size;
        }

        void Shoot() { if (!shooting) StartCoroutine(Take()); }

        IEnumerator Take()
        {
            shooting = true;
            ui.SetActive(false);
            yield return new WaitForEndOfFrame();
            string file = null;
            try
            {
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(Folder);
                file = Path.Combine(Folder, $"village_jour{LifeManager.Day}_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Destroy(tex);
            }
            catch (Exception e) { Debug.LogWarning("Photo impossible : " + e.Message); file = null; }
            AudioManager.Play(Sfx.Save);
            ui.SetActive(true);
            message.text = file != null ? "Photo enregistrée : " + file : "La photo n'a pas pu être enregistrée…";
            shooting = false;
        }
    }
}
