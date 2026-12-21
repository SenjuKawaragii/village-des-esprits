using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;
using Village.Farming;
using Village.Life;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les fêtes des biomes (idée 46) : un jour sur deux, de 8 h à 23 h, un biome fait sa fête, chacun la sienne et avec son jeu.
    /// Côte : les lanternes de mer. Érables : les feuilles rouges. Neiges : le bonhomme de neige. Champignons : les champignons lumineux.
    /// Marais : les grenouilles sauteuses. Jungle : les tambours. Désert : les lanternes de sable. Cendres : le grand bûcher.
    /// La fête a lieu sur un terrain dégagé près du grand lieu du biome (voir BiomeMap.Cleared) : une tour de fête, des lanternes,
    /// des danseurs, un stand. Réussir le jeu rapporte un cadeau chaque jour ; la première fois, un gros cadeau (PlusState.festSeen).
    /// </summary>
    public class BiomeFestivals : MonoBehaviour
    {
        static BiomeFestivals instance;
        static PlusState S => P.S;

        public static readonly Vector2[] Grounds =
        {
            new Vector2(90f, -12f), new Vector2(84f, 84f), new Vector2(6f, 87f), new Vector2(-89f, 81f),
            new Vector2(-75f, 13f), new Vector2(-94f, -79f), new Vector2(-2f, -91f), new Vector2(116f, -116f),
        };
        public static readonly string[] Names =
        {
            "la fête des lanternes de mer", "la fête des feuilles rouges", "la fête des bonshommes de neige", "la nuit des champignons lumineux",
            "la fête des grenouilles sauteuses", "la fête des tambours", "la fête des lanternes de sable", "la fête du grand bûcher",
        };
        static readonly string[] Games =
        {
            "Allume les cinq lanternes de papier avant qu'elles partent sur l'eau (40 secondes).",
            "Attrape dix feuilles rouges avant qu'elles touchent le sol (40 secondes).",
            "Construis le plus beau bonhomme de neige du biome : tape la neige jusqu'à ce qu'il soit fini.",
            "Allume les six champignons, un par un, avant que la nuit les endorme (40 secondes).",
            "Attrape six grenouilles sauteuses. Elles n'aiment pas ça, mais elles adorent la fête (45 secondes).",
            "Frappe le grand taiko en rythme : huit bons coups de suite, au moment où il gonfle.",
            "Allume les cinq lanternes de sable dans l'ordre, du plus petit au plus grand (30 secondes).",
            "Apporte six charbons pour allumer le grand bûcher. Ensuite, regarde le ciel !",
        };
        static readonly Color[] Glow =
        {
            new Color(0.5f, 0.8f, 1f), new Color(1f, 0.55f, 0.3f), new Color(0.75f, 0.9f, 1f), new Color(0.7f, 0.5f, 1f),
            new Color(0.5f, 1f, 0.6f), new Color(1f, 0.7f, 0.3f), new Color(1f, 0.85f, 0.5f), new Color(1f, 0.45f, 0.25f),
        };
        static readonly ItemId[] Firsts = { ItemId.Perle, ItemId.Papier, ItemId.GlaceEternelle, ItemId.FleurDeLune, ItemId.Corail, ItemId.FleurDeLune, ItemId.MineraiOr, ItemId.PierreFeu };

        /// <summary>Le biome en fête aujourd'hui (-1 = aucun).</summary>
        public static int Today
        {
            get
            {
                int day = LifeManager.Day;
                if (day % 2 != 0) return -1;
                return (day / 2) % Grounds.Length;
            }
        }

        static bool Open => LifeManager.Hour >= 8f && LifeManager.Hour < 23f;

        /// <summary>Pour la carte : où est la fête d'aujourd'hui.</summary>
        public static bool Where(out Vector2 at, out string name)
        {
            int b = Today;
            at = b >= 0 ? Grounds[b] : default;
            name = b >= 0 ? "Fête : " + BiomeMap.Names[b].ToLower() : null;
            return b >= 0 && Open;
        }

        /// <summary>Le jeu de la fête d'aujourd'hui est-il déjà gagné ?</summary>
        public static bool WonToday => Today >= 0 && S != null && S.festDay == LifeManager.Day && (S.festMask & (1 << Today)) != 0;

        /// <summary>Le nom de la fête d'aujourd'hui (null = aucune).</summary>
        public static string TodayName => Today >= 0 ? Names[Today] : null;

        /// <summary>Un terrain de fête (rien n'y pousse).</summary>
        public static bool Near(Vector2 p, float r)
        {
            foreach (var g in Grounds) if (Vector2.Distance(p, g) < r) return true;
            return false;
        }

        Transform root;
        int built = -1, builtDay = -1, told = -1;
        float next;
        readonly List<RealmNpc> dancers = new List<RealmNpc>();

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        void Update()
        {
            if (!P.Started || P.Player == null) return;
            Play(P.Player.transform.position);
            if (Time.time < next) return;
            next = Time.time + 1f;
            Vector2 me = P.Player.transform.position;
            int b = Today;
            bool on = b >= 0 && Open && P.Outside && Vector2.Distance(me, Grounds[b]) < 60f;
            if (on && (built != b || builtDay != LifeManager.Day)) Build(b);
            else if (!on && root != null && (b < 0 || !Open || Vector2.Distance(me, Grounds[built]) > 75f)) Tear();

            // Le matin, on annonce la fête du jour
            if (b >= 0 && Open && told != LifeManager.Day && P.Outside && !VillageGame.UIBlocking && Story.StoryManager.State != null && Story.StoryManager.State.introDone)
            {
                told = LifeManager.Day;
                P.Toast($"Aujourd'hui, c'est {Names[b]} ! Elle a lieu {Compass(Grounds[b])}, dans {BiomeMap.Names[b].ToLower()}. (sur la carte)", 6f);
            }
        }

        static string Compass(Vector2 d)
        {
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            string[] names = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };
            return names[Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 45f) % 8];
        }

        void Tear()
        {
            StopGame(false);
            if (root != null) Destroy(root.gameObject);
            root = null;
            foreach (var d in dancers) if (d != null) Destroy(d.gameObject);
            dancers.Clear();
            built = -1;
        }

        // ------------------------------------------------------------------ Le terrain de fête

        SpriteRenderer feature; // le bonhomme, le taiko ou le bûcher
        int featureStep;

        void Build(int b)
        {
            Tear();
            built = b;
            builtDay = LifeManager.Day;
            featureStep = 0;
            root = new GameObject("Fête : " + Names[b]).transform;
            root.SetParent(transform, false);
            var c = Grounds[b];

            var tower = P.Game.CreateSprite("Tour de fête", FestArt.Yagura(b), c + new Vector2(0f, 1.5f), root);
            P.Solid(tower.gameObject, 2.6f, 1f);
            NightLight.Create(tower.transform, new Vector3(0f, 2.2f, 0f), Glow[b], 6f, 1.1f);
            P.Prop(tower.gameObject, p => playing ? null : $"Participer : {Names[b]}", p => { Ask(b); return true; }, 2.4f);

            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var at = c + new Vector2(Mathf.Cos(a) * 8.5f, Mathf.Sin(a) * 6.5f);
                var lamp = P.Game.CreateSprite("Lanterne de fête", FestArt.PaperLantern(b, true), at, root);
                NightLight.Create(lamp.transform, new Vector3(0f, 1.3f, 0f), Glow[b], 3f, 0.9f);
            }
            for (int k = 0; k < 2; k++) P.Game.CreateSprite("Guirlande de fête", VillageArt.Garland(5), c + new Vector2(k == 0 ? -6.5f : 2.5f, 5.2f), root);

            var stall = P.Game.CreateSprite("Stand de la fête", PlusArt.Stall(b % 4), c + new Vector2(6f, -4f), root);
            P.Solid(stall.gameObject, 1.9f, 0.6f);
            P.Prop(stall.gameObject, p => "Le stand de la fête", p => { Stand(b); return true; });

            // Le jeu de certaines fêtes a sa grande pièce : le bonhomme, le taiko, le bûcher
            if (b == 2 || b == 5 || b == 7)
            {
                feature = P.Game.CreateSprite(b == 2 ? "Bonhomme de neige" : b == 5 ? "Grand taiko" : "Grand bûcher", b == 2 ? FestArt.Snowman(0) : b == 5 ? FestArt.Taiko() : FestArt.Bonfire(false), c + new Vector2(-5f, -3.5f), root);
                P.Solid(feature.gameObject, 1.6f, 0.6f);
                P.Prop(feature.gameObject, p => b == 2 ? (featureStep >= 9 ? null : "Ajouter de la neige") : b == 5 ? "Frapper le taiko" : (featureStep > 0 ? null : "Allumer le grand bûcher (6 charbons)"), p => { Feature(b); return true; }, 1.6f);
            }

            // Les danseurs tournent autour de la tour
            if (PackArt.Has)
                for (int k = 0; k < 6; k++)
                {
                    float a = k / 6f * Mathf.PI * 2f;
                    var from = c + new Vector2(Mathf.Cos(a) * 4.5f, Mathf.Sin(a) * 3.2f);
                    var to = c + new Vector2(Mathf.Cos(a + 1.6f) * 4.5f, Mathf.Sin(a + 1.6f) * 3.2f);
                    string name = new[] { "Hana", "Kōta", "Yui", "Daisuke", "Nami", "Ren" }[k];
                    var n = RealmNpc.Create(name, SideQuests.Sheet(name), Color.white, from, root, 0f);
                    n.from = from;
                    n.to = to;
                    n.hint = () => $"Parler à {name}";
                    n.talk = () => P.Say($"{name}, en dansant", Chatter[Mathf.Abs(P.Hash(name + LifeManager.Day)) % Chatter.Length], 4.5f);
                    dancers.Add(n);
                }
        }

        static readonly string[] Chatter =
        {
            "« Un pas à gauche, un pas à droite, on tape dans les mains ! Tu vois, tu sais déjà danser ! »",
            "« Chaque biome a sa fête. Moi je les fais toutes. J'ai des ampoules partout. »",
            "« Cette année, la fête est encore plus belle que l'an dernier. Je dis ça tous les ans. »",
            "« Tu as essayé le jeu de la tour ? Le maître de fête donne des cadeaux. Il est très généreux. Et un peu sourd. »",
            "« Pendant la fête, même les yokai restent sages. Enfin, la plupart. »",
        };

        void Stand(int b)
        {
            var e = new List<ShopUI.Entry>
            {
                Buy(ItemId.Dango, 2, 18), Buy(ItemId.Onigiri, 2, 18),
                b == 0 || b == 4 ? Buy(ItemId.Sushi, 1, 30) : b == 2 ? Buy(ItemId.Soupe, 1, 15) : b == 7 ? Buy(ItemId.FeuArtifice, 2, 50) : Buy(ItemId.Ragout, 1, 26),
                new ShopUI.Entry
                {
                    icon = MapArt.Icon("lieu"),
                    label = () => $"<b>Les fêtes des biomes : {S.festSeen.Count}/{Grounds.Length}</b>\n<size=18>Une fête un jour sur deux, chaque fois dans un autre biome.</size>",
                    onClick = () => { },
                },
            };
            ShopUI.Instance?.Open($"Stand de {Names[b]}", e);
        }

        static ShopUI.Entry Buy(ItemId item, int n, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"<b>{n} {ItemDatabase.Name(item)}</b> : {price} pièces\n<size=19>Tu en as {P.Inv.Count(item)}</size>",
            onClick = () =>
            {
                if (!P.Inv.SpendCoins(price)) { P.Toast($"Il faut {price} pièces.", 2.5f); return; }
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
            },
        };

        // ------------------------------------------------------------------ Le jeu

        class Tok { public SpriteRenderer sr; public Vector2 at, v; public int rank; public bool done; public float hop; }

        readonly List<Tok> toks = new List<Tok>();
        bool playing;
        int got, goal;
        float until, lastHit;

        void Ask(int b)
        {
            if (playing) return;
            if (b == 2 || b == 5 || b == 7) { P.Say("Le maître de fête", $"« Bienvenue à {Names[b]} ! {Games[b]} »", 6f); return; }
            P.Say("Le maître de fête", $"« Bienvenue à {Names[b]} ! {Games[b]} Prêt ? C'est parti ! »", 5f);
            StartGame(b);
        }

        void StartGame(int b)
        {
            StopGame(false);
            playing = true;
            got = 0;
            var c = Grounds[b];
            switch (b)
            {
                case 0: case 3: // des choses à allumer, dans n'importe quel ordre
                    goal = b == 0 ? 5 : 6; until = Time.time + 40f;
                    for (int i = 0; i < goal; i++) Add(b == 0 ? FestArt.PaperLantern(b, false) : FestArt.Mushroom(false), Surprises.FreeSpot(c + Ring(i, goal) * Random.Range(4f, 8f), 0.4f), i);
                    break;
                case 6: // dans l'ordre
                    goal = 5; until = Time.time + 30f;
                    for (int i = 0; i < goal; i++) Add(FestArt.SandLantern(i, false), Surprises.FreeSpot(c + Ring(i * 2, goal * 2) * 7.5f, 0.4f), i);
                    break;
                case 1: // les feuilles qui tombent
                    goal = 10; until = Time.time + 40f;
                    break;
                case 4: // les grenouilles
                    goal = 6; until = Time.time + 45f;
                    for (int i = 0; i < 8; i++) Add(FestArt.Frog(0), c + Ring(i, 8) * Random.Range(3f, 7f), i);
                    break;
            }
            AudioManager.Play(Sfx.Drum);
        }

        static Vector2 Ring(int i, int n) { float a = i / (float)n * Mathf.PI * 2f + 0.3f; return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f); }

        Tok Add(Sprite s, Vector2 at, int rank)
        {
            var t = new Tok { sr = P.Game.CreateSprite("Jeu de la fête", s, at, root), at = at, rank = rank };
            toks.Add(t);
            return t;
        }

        void StopGame(bool keep)
        {
            playing = false;
            if (!keep) foreach (var t in toks) if (t.sr != null) Destroy(t.sr.gameObject);
            toks.Clear();
        }

        void Play(Vector2 me)
        {
            if (!playing || built < 0 || root == null) return;
            int b = built;
            if (Time.time > until)
            {
                StopGame(false);
                AudioManager.Play(Sfx.Hurt);
                P.Toast($"Le temps est écoulé ! ({got}/{goal}) Parle au maître de fête pour réessayer.", 4f);
                return;
            }
            var c = Grounds[b];
            if (b == 1 && toks.Count < 5 && Random.value < Time.deltaTime * 2.2f)
            {
                var t = Add(FestArt.Leaf(Random.Range(0, 3)), me + new Vector2(Random.Range(-5f, 5f), Random.Range(3f, 5f)), 0);
                t.v = new Vector2(Random.Range(-0.4f, 0.4f), -1.1f);
                t.hop = Time.time;
            }
            for (int i = toks.Count - 1; i >= 0; i--)
            {
                var t = toks[i];
                if (t.done || t.sr == null) continue;
                if (b == 1)
                {
                    t.at += new Vector2(t.v.x + Mathf.Sin(Time.time * 3f + i) * 0.8f, t.v.y) * Time.deltaTime;
                    t.sr.transform.position = t.at;
                    if (Time.time - t.hop > 5f) { Destroy(t.sr.gameObject); toks.RemoveAt(i); continue; } // elle a touché le sol
                }
                else if (b == 4)
                {
                    // Les grenouilles sautent, et s'éloignent un peu quand on arrive
                    if (Time.time > t.hop)
                    {
                        t.hop = Time.time + Random.Range(0.8f, 1.8f);
                        Vector2 away = t.at - me;
                        Vector2 to = t.at + Random.insideUnitCircle * 2f + (away.magnitude < 3f ? away.normalized * 2f : Vector2.zero);
                        if (Vector2.Distance(to, c) > 9f) to = c + (to - c).normalized * 8f;
                        t.v = to;
                    }
                    t.at = Vector2.MoveTowards(t.at, t.v, Time.deltaTime * 3.5f);
                    bool air = Vector2.Distance(t.at, t.v) > 0.05f;
                    t.sr.sprite = FestArt.Frog(air ? 1 : 0);
                    t.sr.transform.position = t.at + new Vector2(0f, air ? 0.25f : 0f);
                }
                if (b == 6) t.sr.color = t.rank == got ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                if (Vector2.Distance(me, t.at) > 1f) continue;
                if (b == 6 && t.rank != got) continue;
                got++;
                AudioManager.Play(Sfx.Pickup);
                Sparkles.Burst(t.at + new Vector2(0f, 0.5f), new[] { Glow[b], Color.white }, 10, 2.5f, 0.6f, -1f);
                if (b == 0 || b == 3 || b == 6)
                {
                    t.done = true; // elle reste allumée
                    t.sr.sprite = b == 0 ? FestArt.PaperLantern(b, true) : b == 3 ? FestArt.Mushroom(true) : FestArt.SandLantern(t.rank, true);
                    t.sr.color = Color.white;
                    NightLight.Create(t.sr.transform, new Vector3(0f, 0.6f, 0f), Glow[b], 2.5f, 1f);
                }
                else { Destroy(t.sr.gameObject); toks.RemoveAt(i); }
                if (got >= goal) { StopGame(b == 0 || b == 3 || b == 6); Won(b); return; }
                P.Toast($"{got}/{goal}  ·  {Mathf.CeilToInt(until - Time.time)} s", 1.2f);
            }
        }

        void Feature(int b)
        {
            if (feature == null) return;
            switch (b)
            {
                case 2:
                    if (featureStep >= 9 || Time.time - lastHit < 0.35f) return;
                    lastHit = Time.time;
                    featureStep++;
                    AudioManager.Play(Sfx.Plant);
                    Sparkles.Burst((Vector2)feature.transform.position + new Vector2(0f, 0.6f), new[] { Color.white, new Color(0.8f, 0.9f, 1f) }, 8, 2f, 0.5f, 3f);
                    feature.sprite = FestArt.Snowman(featureStep / 3);
                    if (featureStep >= 9) Won(b);
                    else P.Toast($"Le bonhomme grandit… ({featureStep}/9)", 1.2f);
                    break;
                case 5:
                    // Le taiko gonfle toutes les 0,8 secondes : il faut frapper à ce moment-là
                    float phase = Mathf.Repeat(Time.time, 0.8f) / 0.8f;
                    bool good = phase < 0.18f || phase > 0.9f;
                    AudioManager.Play(Sfx.Drum);
                    if (good)
                    {
                        featureStep++;
                        Sparkles.Burst((Vector2)feature.transform.position + new Vector2(0f, 1f), new[] { Glow[b], Color.white }, 8, 2.5f, 0.5f, 0f);
                        if (featureStep >= 8) { featureStep = 0; Won(b); }
                        else P.Toast($"DON ! ({featureStep}/8)", 0.8f);
                    }
                    else { if (featureStep > 0) P.Toast("Raté… On reprend depuis le début !", 1.5f); featureStep = 0; }
                    break;
                case 7:
                    if (featureStep > 0) return;
                    if (P.Inv.Count(ItemId.Charbon) < 6) { P.Toast($"Il faut 6 charbons (tu en as {P.Inv.Count(ItemId.Charbon)}).", 3f); return; }
                    P.Inv.Remove(ItemId.Charbon, 6);
                    featureStep = 1;
                    feature.sprite = FestArt.Bonfire(true);
                    NightLight.Create(feature.transform, new Vector3(0f, 1f, 0f), new Color(1f, 0.55f, 0.25f), 7f, 1.4f);
                    feature.gameObject.AddComponent<ChimneySmoke>().from = new Vector2(0f, 2.2f);
                    StartCoroutine(Fireworks(Grounds[b]));
                    Won(b);
                    break;
            }
        }

        System.Collections.IEnumerator Fireworks(Vector2 at)
        {
            for (int i = 0; i < 14 && root != null; i++)
            {
                AudioManager.Play(Sfx.Drum);
                Sparkles.Burst(at + new Vector2(Random.Range(-6f, 6f), Random.Range(5f, 9f)), Sparkles.Party, 30, 5f, 1.2f, 1.5f, 0.14f);
                yield return new WaitForSeconds(Random.Range(0.4f, 0.9f));
            }
        }

        /// <summary>Le jeu est réussi : un cadeau par jour, et un gros cadeau la première fois.</summary>
        static void Won(int b)
        {
            if (S.festDay != LifeManager.Day) { S.festDay = LifeManager.Day; S.festMask = 0; }
            bool today = (S.festMask & (1 << b)) != 0;
            S.festMask |= 1 << b;
            bool first = !S.festSeen.Contains(b);
            AudioManager.Play(Sfx.Coin);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 36, 5f, 1f, 3f);
            if (today) { P.Say("Le maître de fête", "« Encore bravo ! Tu as déjà eu ton cadeau aujourd'hui : là, c'était pour la gloire. »", 4.5f); return; }
            int coins = 60;
            P.Inv.AddCoins(coins);
            P.Give(ItemId.Dango, 2);
            string more = "";
            if (first)
            {
                S.festSeen.Add(b);
                P.Inv.AddCoins(100);
                P.Give(Firsts[b], 2);
                Skills.AddXp(40);
                more = $"\nPremière fois à cette fête : +100 pièces, +2 {ItemDatabase.Name(Firsts[b])}. Fêtes des biomes : {S.festSeen.Count}/{Grounds.Length}.";
                if (S.festSeen.Count == Grounds.Length) { P.Give(ItemId.Diamant, 3); more += "\nTu as fait toutes les fêtes du monde ! +3 diamants"; }
            }
            P.Say("Le maître de fête", $"« Magnifique ! Voilà pour toi ! » (+{coins} pièces, +2 dango){more}", 7f);
        }
    }

    /// <summary>Les dessins des fêtes des biomes.</summary>
    public static class FestArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = H("1e1620");
        static readonly string[] Cloth = { "3a8ad0", "d0482a", "eef2f6", "8a5ad0", "4aa84a", "e8a02a", "e0c08a", "c8302a" };

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>La tour de fête (yagura) aux couleurs du biome.</summary>
        public static Sprite Yagura(int b) => Cached("yagura_" + b, () =>
        {
            var c = new PixelCanvas(48, 62);
            Color32 wood = H("6a4428"), woodL = H("8a5a34"), cloth = H(Cloth[b]), white = H("f4ece0");
            foreach (int x in new[] { 4, 42 }) c.Rect(x, 0, 3, 34, wood).Rect(x, 0, 1, 34, woodL);
            for (int i = 0; i < 4; i++) c.Rect(7 + i * 9, 6 + i * 6, 8, 2, wood); // les barres croisées
            c.Rect(2, 26, 44, 4, wood).Rect(2, 29, 44, 1, woodL);
            for (int x = 3; x < 45; x += 6) c.Rect(x, 30, 3, 8, x / 6 % 2 == 0 ? cloth : white); // la tenture rayée
            c.Rect(2, 38, 44, 2, wood);
            foreach (int x in new[] { 8, 38 }) c.Rect(x, 40, 2, 10, wood);
            for (int r = 0; r < 8; r++) c.Rect(r, 50 + r, 48 - r * 2, 1, r % 2 == 0 ? cloth : white);
            for (int x = 6; x < 44; x += 8) c.Rect(x, 34, 4, 5, H("ffd77a")).Rect(x + 1, 33, 2, 1, wood); // les lanternes
            c.Rect(20, 40, 8, 8, H("c8402e")).Ellipse(24f, 44f, 3.5f, 3.5f, H("e8c08a")); // le tambour
            return c.Outline(Ink).ToSprite("Tour de fête", Bottom);
        });

        /// <summary>Une lanterne de papier sur son piquet.</summary>
        public static Sprite PaperLantern(int b, bool lit) => Cached($"lanterne_papier_{b}_{lit}", () =>
        {
            var c = new PixelCanvas(10, 24);
            c.Rect(4, 0, 2, 14, H("5a3a22"));
            Color32 paper = lit ? H(Cloth[b] == "eef2f6" ? "ffe9a0" : Cloth[b]) : H("8a8070");
            c.Ellipse(5f, 18f, 4.5f, 5f, paper).Rect(2, 13, 6, 1, H("3a2a22")).Rect(2, 22, 6, 1, H("3a2a22"));
            if (lit) c.Rect(4, 16, 2, 4, H("fff4c0"));
            return c.Outline(Ink).ToSprite("Lanterne de papier", Bottom);
        });

        public static Sprite Mushroom(bool lit) => Cached("champi_fete_" + lit, () =>
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(6, 0, 4, 7, lit ? H("f0f8ff") : H("b8b0a8"));
            c.Ellipse(8f, 9f, 7f, 4.5f, lit ? H("9a6aff") : H("5a4a6a")).Ellipse(7f, 10f, 4f, 2.5f, lit ? H("d8c0ff") : H("6a5a7a"));
            if (lit) { c.Rect(4, 10, 1, 1, H("ffffff")); c.Rect(10, 11, 1, 1, H("ffffff")); }
            return c.Outline(Ink).ToSprite("Champignon de fête", Bottom);
        });

        public static Sprite SandLantern(int size, bool lit) => Cached($"lanterne_sable_{size}_{lit}", () =>
        {
            int h = 8 + size * 2;
            var c = new PixelCanvas(14, h + 4);
            c.Rect(2, 0, 10, h, H("c49a62")).Rect(2, 0, 2, h, H("e0c08a")).Rect(10, 0, 2, h, H("9a7448"));
            c.Rect(5, h / 2 - 1, 4, 3, lit ? H("ffe9a0") : H("4a3a2a"));
            c.Rect(1, h, 12, 2, H("9a7448")).Rect(5, h + 2, 4, 2, H("9a7448"));
            return c.Outline(Ink).ToSprite("Lanterne de sable", Bottom);
        });

        public static Sprite Leaf(int v) => Cached("feuille_rouge_" + v, () =>
        {
            var c = new PixelCanvas(9, 9);
            Color32 m = H(v == 0 ? "e04a2a" : v == 1 ? "f08a2a" : "c8302a"), l = H("ffb060");
            c.Rect(3, 1, 3, 7, m).Rect(1, 3, 7, 3, m).Rect(2, 2, 5, 5, m).Rect(4, 2, 1, 5, l).Rect(4, 0, 1, 2, H("6a3a22"));
            return c.Outline(Ink).ToSprite("Feuille rouge", new Vector2(0.5f, 0.5f));
        });

        public static Sprite Frog(int f) => Cached("grenouille_fete_" + f, () =>
        {
            var c = new PixelCanvas(12, 10);
            Color32 g = H("5ab04a"), d = H("3a8030"), l = H("9ad86a");
            if (f == 0) c.Ellipse(6f, 3f, 5f, 3f, g).Rect(1, 0, 3, 2, d).Rect(8, 0, 3, 2, d);
            else c.Ellipse(6f, 4f, 4f, 3.5f, g).Rect(0, 1, 3, 2, d).Rect(9, 1, 3, 2, d);
            c.Rect(3, 5, 2, 2, l).Rect(7, 5, 2, 2, l).Rect(3, 6, 1, 1, H("1e1620")).Rect(8, 6, 1, 1, H("1e1620")).Rect(4, 2, 4, 1, H("e8f0c0"));
            return c.Outline(Ink).ToSprite("Grenouille", Bottom);
        });

        /// <summary>Le bonhomme de neige (stage 0 : un tas, 3 : fini, avec son chapeau).</summary>
        public static Sprite Snowman(int stage) => Cached("bonhomme_" + stage, () =>
        {
            var c = new PixelCanvas(24, 30);
            Color32 snow = H("f4f8fc"), shade = H("c8d8ec");
            c.Ellipse(12f, 4f, 9f, 4f + stage, snow).Ellipse(14f, 3f, 6f, 2f, shade);
            if (stage >= 1) c.Ellipse(12f, 12f, 6.5f, 5.5f, snow).Ellipse(13f, 11f, 4f, 3f, shade);
            if (stage >= 2) c.Ellipse(12f, 20f, 5f, 4.5f, snow).Rect(10, 21, 1, 1, H("1e1620")).Rect(14, 21, 1, 1, H("1e1620")).Rect(12, 19, 3, 1, H("f08a2a"));
            if (stage >= 3) { c.Rect(8, 24, 8, 1, H("3a2a2a")).Rect(9, 25, 6, 4, H("3a2a2a")).Rect(7, 15, 10, 2, H("c8302a")); c.Rect(4, 12, 4, 1, H("6a4428")).Rect(16, 13, 4, 1, H("6a4428")); }
            return c.Outline(Ink).ToSprite("Bonhomme de neige", Bottom);
        });

        public static Sprite Taiko() => Cached("taiko", () =>
        {
            var c = new PixelCanvas(28, 30);
            c.Rect(3, 0, 3, 12, H("4a2e22")).Rect(22, 0, 3, 12, H("4a2e22")).Rect(3, 8, 22, 2, H("4a2e22"));
            c.Ellipse(14f, 18f, 11f, 10f, H("8a2e22")).Ellipse(14f, 18f, 8f, 8f, H("e8d0a8")).Ellipse(13f, 19f, 3f, 3f, H("c8402e"));
            for (int a = 0; a < 12; a++) { float r = a / 12f * Mathf.PI * 2f; c.Rect(14 + (int)(Mathf.Cos(r) * 9.5f), 18 + (int)(Mathf.Sin(r) * 9f), 1, 1, H("ffcf5a")); }
            return c.Outline(Ink).ToSprite("Grand taiko", Bottom);
        });

        public static Sprite Bonfire(bool lit) => Cached("bucher_" + lit, () =>
        {
            var c = new PixelCanvas(30, 34);
            for (int i = 0; i < 6; i++) c.Rect(3 + i * 4, 0, 3, 12 - Mathf.Abs(i - 2) * 2, H("5a3a22")).Rect(3 + i * 4, 0, 1, 12 - Mathf.Abs(i - 2) * 2, H("7a5232"));
            c.Rect(2, 0, 26, 3, H("3a2a22"));
            if (lit)
            {
                c.Ellipse(15f, 16f, 10f, 12f, H("e04a1a")).Ellipse(15f, 14f, 7f, 9f, H("ff8a2a")).Ellipse(15f, 12f, 4f, 6f, H("ffe060"));
                c.Rect(9, 26, 2, 4, H("ff8a2a")).Rect(20, 24, 2, 5, H("ff8a2a")).Rect(15, 28, 1, 5, H("ffe060"));
            }
            return c.Outline(Ink).ToSprite("Grand bûcher", Bottom);
        });
    }
}
