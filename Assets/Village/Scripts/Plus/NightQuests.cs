using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;

namespace Village.Plus
{
    /// <summary>
    /// Les quêtes de la nuit (idée 65) : de 20 h à 5 h, Hotaru, un petit esprit-lanterne, flotte près de la place.
    /// Il donne une quête par nuit, qui s'éteint à l'aube : lucioles perdues, yokai de la nuit, lanternes des ancêtres,
    /// ou un enfant esprit perdu dans un lieu lointain (marqué sur la carte).
    /// Sauvegarde : nightQuest, nightKey, nightProgress, nightQuestsDone, nightX, nightY.
    /// </summary>
    public class NightQuests : MonoBehaviour
    {
        static NightQuests instance;
        static PlusState S => P.S;

        const string Name = "Hotaru";
        static readonly Vector2 Spot = LifeManager.StoryPlaza + new Vector2(-3.2f, 0.8f);
        static readonly string[] Titles = { "Les lucioles perdues", "Les yokai de la nuit", "Les lanternes des ancêtres", "L'enfant esprit" };
        static readonly int[] Goals = { 6, 5, 4, 1 };
        static readonly string[] Asks =
        {
            "« Mes lucioles se sont dispersées dans le village ! Six petites lumières… Tu peux me les ramener avant l'aube ? »",
            "« Des yokai rôdent cette nuit. Chasses-en cinq, et le village dormira tranquille. »",
            "« Quatre lanternes de pierre se sont éteintes. Ce sont celles des ancêtres. Rallume-les, s'il te plaît. »",
            "« Un petit esprit s'est perdu loin d'ici. Il pleure tout seul. Je l'ai marqué sur ta carte. Va le chercher ! »",
        };

        public static bool Night { get { float h = LifeManager.Hour; return h >= 20f || h < 5f; } }
        static int NightKey => LifeManager.Hour >= 20f ? LifeManager.Day : LifeManager.Day - 1;
        static bool Active => S.nightQuest >= 0 && S.nightKey == NightKey;
        static bool Ready => Active && S.nightProgress >= Goals[Mathf.Clamp(S.nightQuest, 0, 3)];

        /// <summary>Le petit esprit perdu (pour la carte), ou null.</summary>
        public static Vector2? Target => P.Started && Night && Active && S.nightQuest == 3 && !Ready ? new Vector2(S.nightX, S.nightY) : (Vector2?)null;

        SpriteRenderer spirit;
        readonly List<GameObject> things = new List<GameObject>();
        int builtFor = -2;  // pour quelle quête les objets sont posés

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }
        void OnEnable() => Yokai.Vanishing += OnYokai;
        void OnDisable() => Yokai.Vanishing -= OnYokai;

        void Update()
        {
            if (!P.Started) { Hide(); return; }
            bool night = Night;
            if (spirit == null) Build();
            spirit.gameObject.SetActive(night);
            if (night) spirit.transform.position = Spot + new Vector2(0f, 0.15f * Mathf.Sin(Time.time * 2f));

            // L'aube : la quête non finie s'éteint
            if (S.nightQuest >= 0 && !night)
            {
                if (S.nightProgress < Goals[Mathf.Clamp(S.nightQuest, 0, 3)] && P.Outside) P.Toast("Le jour se lève : Hotaru s'est endormi, et sa quête avec lui.", 4f);
                S.nightQuest = -1;
            }
            int want = night && Active && !Ready ? S.nightQuest : -1;
            if (want != builtFor) Spawn(want);
        }

        void Hide()
        {
            if (spirit != null) spirit.gameObject.SetActive(false);
            if (builtFor != -1) Spawn(-1);
        }

        void Build()
        {
            spirit = P.Game.CreateSprite(Name, HotaruArt.Hotaru(), Spot, transform, 0, false);
            NightLight.Create(spirit.transform, new Vector3(0f, 0.6f, 0f), new Color(0.6f, 1f, 0.7f), 3.5f, 1.1f);
            P.Prop(spirit.gameObject, p => Night ? $"Parler à {Name}, l'esprit-lanterne" + (Ready ? " (quête finie !)" : Active ? "" : " (!)") : null, p => { Talk(); return true; }, 1.1f);
        }

        // ------------------------------------------------------------------ Parler

        static void Talk()
        {
            if (!Night) return;
            AudioManager.Play(Sfx.Spirit);
            if (Ready) { Reward(); return; }
            if (Active)
            {
                int k = S.nightQuest;
                P.Say(Name, $"{Asks[k]}\n({Titles[k]} : {S.nightProgress}/{Goals[k]})", 6f);
                return;
            }
            if (S.nightKey == NightKey) { P.Say(Name, "« Merci pour cette nuit ! Reviens demain soir, j'aurai autre chose à te demander. »", 5f); return; }

            // Une nouvelle quête pour cette nuit
            var rnd = new System.Random(NightKey * 7 + 3);
            int kind = rnd.Next(4);
            if (kind == 3 && !PickLostSpot(rnd)) kind = 0;
            S.nightQuest = kind;
            S.nightKey = NightKey;
            S.nightProgress = 0;
            P.Say($"{Name}, l'esprit-lanterne", $"« Bonsoir ! Je ne sors que la nuit. »\n{Asks[kind]}", 8f);
            P.Toast($"Quête de la nuit : {Titles[kind]}. Avant l'aube !", 4f);
        }

        /// <summary>Un lieu déjà découvert, loin du village, pour l'enfant esprit.</summary>
        static bool PickLostSpot(System.Random rnd)
        {
            var lands = new List<int>();
            for (int i = 1; i < BigMap.Lands.Length; i++) if ((S.landsSeen & (1 << i)) != 0) lands.Add(i);
            if (lands.Count == 0) return false;
            var l = BigMap.Lands[lands[rnd.Next(lands.Count)]];
            Vector2 at = l.center + l.arrive + new Vector2(2.5f, 1.5f);
            S.nightX = at.x;
            S.nightY = at.y;
            return true;
        }

        static void Reward()
        {
            int k = S.nightQuest;
            S.nightQuest = -1; // la clé de la nuit reste : une seule quête par nuit
            S.nightQuestsDone++;
            int coins = 50 + 15 * k;
            P.Inv.AddCoins(coins);
            P.Give(ItemId.Cristal, 1);
            if (k == 3) P.Give(ItemId.FleurDeLune, 2);
            Skills.AddXp(15);
            AudioManager.Play(Sfx.Coin);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1.2f), new[] { new Color(0.6f, 1f, 0.7f), Color.white }, 30, 4f, 1f);
            P.Say(Name, $"« Merci ! Tu es une vraie lumière dans la nuit. »\n(+{coins} pièces, +1 cristal d'esprit{(k == 3 ? ", +2 fleurs de lune" : "")} · {S.nightQuestsDone} quête(s) de la nuit)", 7f);
        }

        void OnYokai(Yokai y, bool defeated)
        {
            if (!defeated || !P.Started || !Night || !Active || S.nightQuest != 1 || Ready) return;
            S.nightProgress++;
            P.Toast(Ready ? "Cinq yokai de la nuit ! Retourne voir Hotaru." : $"Yokai de la nuit : {S.nightProgress}/{Goals[1]}");
        }

        // ------------------------------------------------------------------ Les objets de la quête

        void Spawn(int kind)
        {
            foreach (var t in things) if (t != null) Destroy(t);
            things.Clear();
            builtFor = kind;
            if (kind < 0 || kind == 1) return;
            if (kind == 3) { Lost(new Vector2(S.nightX, S.nightY)); return; }

            var rnd = new System.Random(S.nightKey * 13 + kind);
            var spots = new List<Vector2>();
            for (int t = 0; t < 300 && spots.Count < Goals[kind]; t++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 8f + (float)rnd.NextDouble() * 30f;
                var p = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (!Free(p)) continue;
                bool far = true;
                foreach (var q in spots) if (Vector2.Distance(p, q) < 6f) far = false;
                if (far) spots.Add(p);
            }
            for (int i = S.nightProgress; i < spots.Count; i++)
            {
                if (kind == 0) Firefly(spots[i]);
                else Lantern(spots[i]);
            }
        }

        static bool Free(Vector2 p)
        {
            if (Decor.BiomeMap.Liquid(Decor.BiomeMap.GroundAt(p)) || Decor.BiomeMap.Wet(p)) return false;
            foreach (var c in Physics2D.OverlapCircleAll(p, 0.8f))
                if (c != null && !c.isTrigger) return false;
            return true;
        }

        void Firefly(Vector2 at)
        {
            var sr = P.Game.CreateSprite("Luciole", HotaruArt.Firefly(), at, transform, 0, false);
            NightLight.Create(sr.transform, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 1f, 0.5f), 2f, 1f);
            sr.gameObject.AddComponent<Bob>();
            things.Add(sr.gameObject);
            P.Prop(sr.gameObject, p => "Attraper la luciole", p =>
            {
                Destroy(sr.gameObject);
                Progress("Luciole attrapée");
                return true;
            }, 0.9f);
        }

        void Lantern(Vector2 at)
        {
            var sr = P.Game.CreateSprite("Lanterne des ancêtres", GameArt.Building(BuildingId.LanternePierre), at, transform);
            sr.color = new Color(0.6f, 0.6f, 0.7f);
            P.Solid(sr.gameObject, 0.8f, 0.4f);
            things.Add(sr.gameObject);
            bool lit = false;
            P.Prop(sr.gameObject, p => lit ? null : "Rallumer la lanterne", p =>
            {
                if (lit) return false;
                lit = true;
                sr.color = Color.white;
                NightLight.Create(sr.transform, new Vector3(0f, 0.9f, 0f), new Color(1f, 0.8f, 0.45f), 3f, 1f);
                Progress("Lanterne rallumée");
                return true;
            });
        }

        void Lost(Vector2 at)
        {
            var sr = P.Game.CreateSprite("Enfant esprit", HotaruArt.LittleGhost(), at, transform, 0, false);
            NightLight.Create(sr.transform, new Vector3(0f, 0.4f, 0f), new Color(0.75f, 0.85f, 1f), 2.5f, 1f);
            sr.gameObject.AddComponent<Bob>();
            things.Add(sr.gameObject);
            P.Prop(sr.gameObject, p => "Consoler le petit esprit", p =>
            {
                Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { new Color(0.75f, 0.85f, 1f), Color.white }, 20, 3f, 0.8f);
                Destroy(sr.gameObject);
                P.Say("Le petit esprit", "« Snif… Tu connais Hotaru ? Je rentre tout de suite ! » Il s'envole vers le village.", 5f);
                Progress(null);
                return true;
            }, 1f);
        }

        static void Progress(string what)
        {
            if (!Active) return;
            S.nightProgress++;
            AudioManager.Play(Sfx.Pickup);
            int goal = Goals[S.nightQuest];
            if (S.nightProgress >= goal) P.Toast("C'est fait ! Retourne voir Hotaru près de la place.", 4f);
            else if (what != null) P.Toast($"{what} : {S.nightProgress}/{goal}");
        }

        /// <summary>Flotte doucement.</summary>
        class Bob : MonoBehaviour
        {
            Vector3 start;
            float phase;
            void Start() { start = transform.position; phase = Random.value * 6f; }
            void Update() => transform.position = start + new Vector3(0.15f * Mathf.Sin(Time.time * 1.3f + phase), 0.2f * Mathf.Sin(Time.time * 2f + phase), 0f);
        }
    }

    /// <summary>Les dessins des quêtes de la nuit.</summary>
    public static class HotaruArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Hotaru : une petite lanterne de papier avec deux yeux, qui flotte.</summary>
        public static Sprite Hotaru() => Cached("hotaru", () =>
        {
            var c = new PixelCanvas(16, 22);
            c.Rect(6, 19, 4, 2, H("3a2a2a"));
            c.Ellipse(8f, 11f, 6f, 7f, H("9ae0a0"));
            c.Ellipse(8f, 11f, 4.5f, 5.5f, H("d8ffd0"));
            c.Rect(2, 8, 12, 1, H("6ab878"));
            c.Rect(2, 14, 12, 1, H("6ab878"));
            c.Rect(5, 11, 2, 2, Ink);
            c.Rect(9, 11, 2, 2, Ink);
            c.Rect(7, 9, 2, 1, H("e86a7a"));
            c.Rect(6, 3, 4, 2, H("3a2a2a"));
            for (int y = 0; y < 3; y++) c.Set(8, y, H("c8ffb0"));
            c.Outline(Ink);
            return c.ToSprite("Hotaru", new Vector2(0.5f, 0f));
        });

        public static Sprite Firefly() => Cached("luciole", () =>
        {
            var c = new PixelCanvas(7, 7);
            c.Ellipse(3f, 3f, 2.5f, 2.5f, H("e8ff90"));
            c.Ellipse(3f, 3f, 1.2f, 1.2f, H("ffffff"));
            return c.ToSprite("Luciole", new Vector2(0.5f, 0.5f));
        });

        public static Sprite LittleGhost() => Cached("petit_esprit", () =>
        {
            var c = new PixelCanvas(12, 14);
            c.Ellipse(6f, 8f, 5f, 5f, H("e8f0ff"));
            c.Rect(1, 2, 10, 6, H("e8f0ff"));
            for (int x = 1; x < 11; x += 3) c.Rect(x, 1, 2, 1, H("e8f0ff"));
            c.Rect(3, 8, 2, 2, Ink);
            c.Rect(7, 8, 2, 2, Ink);
            c.Rect(4, 5, 4, 1, H("8aa0d0"));
            c.Set(3, 7, H("8ad0ff"));
            c.Outline(Ink);
            return c.ToSprite("Petit esprit", new Vector2(0.5f, 0f));
        });
    }
}
