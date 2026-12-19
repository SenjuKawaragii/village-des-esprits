using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Decor;
using Village.Farming;
using Village.Life;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les événements de la grande carte. Toutes les deux ou trois minutes, quand on se promène dehors, il se passe quelque chose
    /// pas loin : une pluie d'étoiles, un convoi attaqué, un yokai géant, une course… L'endroit est marqué sur la carte et une flèche y mène.
    /// Un seul à la fois, il finit tout seul si on ne s'en occupe pas, et rien n'est enregistré à part le nombre réussi.
    /// </summary>
    public class WorldEvents : MonoBehaviour
    {
        enum Kind { Etoiles, Lucioles, Cueillette, Pierres, Convoi, Geant, Caravane, Feu, Course, Bulles }

        static WorldEvents instance;
        static PlusState S => P.S;

        class Token { public SpriteRenderer sr; public Vector2 at; public float born, fall; public int rank; }

        Transform root;
        Kind kind, before = Kind.Bulles;
        Vector2 spot;
        float next = -1f, until;
        Vector2? flagged; // le repère posé par l'événement
        bool running, started;
        int got, goal, step;
        readonly List<Token> tokens = new List<Token>();
        readonly List<Yokai> foes = new List<Yokai>();

        void Awake() => instance = this;
        void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>Pour la carte (null = rien en ce moment).</summary>
        public static Vector2? Target => instance != null && instance.running && instance.kind != Kind.Etoiles ? (Vector2?)instance.spot : null;

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh() { if (instance != null) { instance.Clear(); instance.next = -1f; } }

        void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
            tokens.Clear();
            foreach (var y in foes) if (y != null) y.Fade();
            foes.Clear();
            if (running && MapUI.Flag.HasValue && flagged.HasValue && Vector2.Distance(MapUI.Flag.Value, flagged.Value) < 0.1f) MapUI.Flag = null;
            flagged = null;
            running = started = false;
            got = goal = step = 0;
            next = Time.time + Random.Range(100f, 170f);
        }

        void Update()
        {
            if (!P.Started || P.Player == null || !Story.StoryManager.State.introDone) return;
            if (next < 0f) next = Time.time + 70f;
            Vector2 me = P.Player.transform.position;
            if (!running)
            {
                if (Time.time < next || !P.Outside || P.Busy || VillageGame.UIBlocking) return;
                if (!Begin(me)) next = Time.time + 12f;
                return;
            }
            if (Time.time > until) { Over(); return; }
            if (!P.Outside || VillageGame.UIBlocking) return;
            switch (kind)
            {
                case Kind.Etoiles: Stars(me); break;
                case Kind.Lucioles: case Kind.Bulles: Drift(me); break;
                case Kind.Cueillette: case Kind.Course: Run(me); break;
                case Kind.Convoi: case Kind.Geant: Fight(); break;
                case Kind.Feu: Lead(me); break;
            }
        }

        // ------------------------------------------------------------------ Début et fin

        static bool Night => DayNightCycle.Instance != null && DayNightCycle.Instance.Darkness > 0.6f;

        bool Begin(Vector2 me)
        {
            bool host = !Network.NetSession.IsClientOnly && YokaiSpawner.Instance != null;
            var can = new List<Kind> { Kind.Cueillette, Kind.Pierres, Kind.Caravane, Kind.Feu, Kind.Course };
            if (Night) { can.Add(Kind.Etoiles); can.Add(Kind.Lucioles); can.Add(Kind.Etoiles); }
            else can.Add(Kind.Bulles);
            if (host) can.Add(Kind.Convoi);
            if (host && LifeManager.Day >= 4) can.Add(Kind.Geant);
            can.RemoveAll(k => k == before);
            var pick = can[Random.Range(0, can.Count)];
            if (pick == Kind.Etoiles) spot = me;
            else if (!Place(me, out spot)) return false;

            kind = before = pick;
            running = true;
            started = false;
            got = step = 0;
            root = new GameObject("Événement").transform;
            root.SetParent(transform, false);
            switch (kind)
            {
                case Kind.Etoiles:
                    goal = 8; until = Time.time + 60f;
                    Tell("Une pluie d'étoiles !", "Elles tombent tout autour de toi. Ramasses-en 8 avant qu'elles s'éteignent !");
                    break;
                case Kind.Lucioles:
                    goal = 8; until = Time.time + 150f;
                    for (int i = 0; i < 10; i++) Add(PlusArt.Ball("ffe98a", 5), spot + Random.insideUnitCircle * 4f, false);
                    Tell("Un nuage de lucioles", "Elles dansent pas loin d'ici. Attrapes-en 8, doucement !");
                    break;
                case Kind.Bulles:
                    goal = 8; until = Time.time + 150f;
                    for (int i = 0; i < 10; i++) Add(PlusArt.Ball("a8e8ff", 9), spot + Random.insideUnitCircle * 4f, false);
                    Tell("Des bulles d'esprit", "Un petit esprit s'amuse à souffler des bulles. Éclates-en 8 !");
                    break;
                case Kind.Cueillette:
                    goal = 8; until = Time.time + 150f;
                    for (int i = 0; i < goal; i++) Add(BiomeArt.SmallMushrooms(i), Surprises.FreeSpot(spot + Around(i, goal) * Random.Range(2f, 6f), 0.4f));
                    Tell("Les champignons pressés", "Ils poussent, et ils repartent ! Dès que tu touches le premier, tu as 30 secondes pour les 8.");
                    break;
                case Kind.Course:
                    goal = 6; until = Time.time + 150f;
                    for (int i = 0; i < goal; i++) Add(BiomeArt.RaceFlag(false), Surprises.FreeSpot(spot + Around(i, goal) * 7f, 0.4f)).rank = i;
                    Tell("La course des fanions", "Six fanions rouges, dans l'ordre. Le premier lance le chrono : 30 secondes !");
                    break;
                case Kind.Pierres: Stones(); break;
                case Kind.Convoi:
                    until = Time.time + 200f;
                    Cart("Convoi en détresse", "Parler au voyageur", p => { P.Say("Le voyageur", foes.Count > 0 ? "« Derrière toi ! Enfin, devant ! Enfin, partout ! »" : "« Merci ! Tu as sauvé mes casseroles ! »", 4f); return true; });
                    for (int i = 0; i < 3; i++) Foe(i == 0 ? YokaiKind.Kappa : i == 1 ? YokaiKind.Parapluie : YokaiKind.Tengu, spot + Around(i, 3) * 3f);
                    Tell("Un convoi attaqué !", "Trois yokai encerclent un voyageur. Va l'aider !");
                    break;
                case Kind.Geant:
                    until = Time.time + 240f;
                    var giant = Foe(YokaiKind.Oni, spot);
                    giant.hp = 16;
                    giant.transform.localScale = Vector3.one * 1.45f;
                    Tell("Le sol tremble…", "Un oni géant se promène par ici. Il est lent, mais ne reste pas sous son poing. Belle récompense !");
                    break;
                case Kind.Caravane:
                    until = Time.time + 220f;
                    Cart("Caravane lointaine", "Voir la caravane", p => { OpenShop(); return true; });
                    Tell("Une caravane s'arrête", "Des objets de tous les pays, à petit prix. Elle ne reste pas longtemps !");
                    break;
                case Kind.Feu:
                    goal = 5; until = Time.time + 200f;
                    var wisp = Add(Life.LifeArt.FoxFire(), spot, false);
                    NightLight.Create(wisp.sr.transform, Vector3.zero, new Color(0.5f, 0.9f, 1f), 3f, 1f);
                    Tell("Un feu follet", "Une petite flamme bleue t'attend. On dirait qu'elle veut te montrer quelque chose…");
                    break;
            }
            if (kind != Kind.Etoiles && !MapUI.Flag.HasValue) MapUI.Flag = flagged = spot; // la flèche y mène
            return true;
        }

        /// <summary>Un endroit libre, hors du village, pas dans l'eau, ni trop près ni trop loin.</summary>
        static bool Place(Vector2 me, out Vector2 at)
        {
            for (int i = 0; i < 30; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                at = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(13f, 20f);
                if (!P.Game.InsideMap(at, 10f) || VillageZone.Contains(at, 3f)) continue;
                bool wet = false;
                for (int k = 0; k < 8 && !wet; k++) wet = BiomeMap.Wet(at + Around(k, 8) * 4f);
                if (wet || Vector2.Distance(at, BigMap.Lake.center) < 13f) continue;
                if (Physics2D.OverlapCircle(at, 1f) != null) continue;
                return true;
            }
            at = default;
            return false;
        }

        static Vector2 Around(int i, int n) { float a = i / (float)n * Mathf.PI * 2f + 0.5f; return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f); }

        void Tell(string title, string text)
        {
            AudioManager.Play(Sfx.Spirit);
            P.Say(title, text, 6f);
        }

        void Over()
        {
            string text = kind == Kind.Caravane ? "La caravane reprend la route." : kind == Kind.Convoi ? "Le voyageur s'est enfui avec sa charrette." : kind == Kind.Geant ? "L'oni géant s'est lassé. Il est rentré chez lui."
                : kind == Kind.Etoiles ? $"La pluie d'étoiles est finie. ({got}/{goal})" : "L'événement est terminé. Il y en aura d'autres !";
            P.Toast(text, 3.5f);
            Clear();
        }

        void Win(string title, string text, int coins, ItemId item, int n)
        {
            P.Inv.AddCoins(coins);
            P.Give(item, n);
            Skills.AddXp(15);
            S.eventsDone++;
            AudioManager.Play(Sfx.Coin);
            Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 30, 5f, 1f, 4f);
            string more = "";
            if (S.eventsDone % 10 == 0) { P.Give(ItemId.Diamant, 2); more = $"\n{S.eventsDone} événements réussis : +2 diamants !"; }
            P.Say(title, $"{text} (+{coins} pièces, +{n} {ItemDatabase.Name(item)}){more}", 6f);
            Clear();
        }

        // ------------------------------------------------------------------ De quoi les fabriquer

        Token Add(Sprite s, Vector2 at, bool lit = true)
        {
            var t = new Token { sr = P.Game.CreateSprite("Objet d'événement", s, at, root, lit ? 0 : 440, lit), at = at, born = Time.time };
            tokens.Add(t);
            return t;
        }

        void Pop(Token t, Color color)
        {
            Sparkles.Burst(t.at + new Vector2(0f, 0.3f), new[] { color, Color.white }, 8, 2.5f, 0.6f, -1f);
            AudioManager.Play(Sfx.Pickup);
            tokens.Remove(t);
            Destroy(t.sr.gameObject);
        }

        Yokai Foe(YokaiKind k, Vector2 at)
        {
            var y = YokaiSpawner.Instance.Create(k, Surprises.FreeSpot(at, 0.5f));
            y.persistent = true;
            foes.Add(y);
            return y;
        }

        void Cart(string name, string hint, System.Func<Player.PlayerInteractor, bool> use)
        {
            var go = P.Game.CreateSprite(name, NightArt.Cart(), spot, root).gameObject;
            P.Solid(go, 2.6f, 0.7f);
            P.Prop(go, p => hint, use, 1.5f);
            var sheet = PackArt.Has ? PackArt.Instance.CharacterSheet(SideQuests.Sheet(LifeManager.Day % 2 == 0 ? "Hunter" : "OldMan2")) : null;
            if (sheet != null && sheet.Length > 0) P.Game.CreateSprite("Voyageur", sheet[0], spot + new Vector2(1.9f, -0.1f), root);
            NightLight.Create(go.transform, new Vector3(0f, 1f, 0f), new Color(1f, 0.75f, 0.4f), 3.5f, 1f);
        }

        // ------------------------------------------------------------------ Chaque événement

        void Stars(Vector2 me)
        {
            if (tokens.Count < 5 && Random.value < Time.deltaTime * 1.3f) Add(Star(), me + Random.insideUnitCircle * 6.5f, false).fall = 1f;
            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                var t = tokens[i];
                float age = Time.time - t.born;
                if (age < t.fall) { t.sr.transform.position = t.at + new Vector2(4f, 9f) * (1f - age / t.fall); continue; }
                t.sr.transform.position = t.at + new Vector2(0f, 0.1f * Mathf.Sin(Time.time * 5f));
                if (age > 11f) { tokens.RemoveAt(i); Destroy(t.sr.gameObject); continue; }
                if (Vector2.Distance(me, t.at) > 0.9f) continue;
                Pop(t, new Color(1f, 0.9f, 0.4f));
                if (++got >= goal) { Win("Les poches pleines d'étoiles", "Elles sont encore tièdes.", 50, ItemId.Cristal, 1); return; }
                P.Toast($"Étoiles : {got}/{goal}", 1.2f);
            }
        }

        static Sprite Star() => Story.StoryWorld.Crystal();

        /// <summary>Lucioles et bulles : elles flottent, et s'écartent un peu quand on court vers elles.</summary>
        void Drift(Vector2 me)
        {
            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                var t = tokens[i];
                Vector2 away = t.at - me;
                float d = away.magnitude, w = Time.time * 1.3f + i * 2.1f;
                Vector2 v = new Vector2(Mathf.Cos(w), Mathf.Sin(w * 1.3f)) * 0.9f + (spot - t.at) * 0.12f;
                if (d < 2.4f) v += away.normalized * 1.7f;
                t.at += v * Time.deltaTime;
                t.sr.transform.position = t.at + new Vector2(0f, 0.6f);
                if (kind == Kind.Lucioles) t.sr.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(Time.time * 4f + i));
                if (d > 0.8f) continue;
                Pop(t, kind == Kind.Lucioles ? new Color(1f, 0.95f, 0.5f) : new Color(0.65f, 0.9f, 1f));
                if (++got >= goal)
                {
                    if (kind == Kind.Lucioles) Win("Une lanterne vivante", "Les lucioles te font une petite lumière, puis s'envolent.", 45, ItemId.AmeYokai, 3);
                    else Win("Pop !", "Le petit esprit rit si fort qu'il en perd ses cadeaux.", 45, ItemId.Dango, 3);
                    return;
                }
                P.Toast($"{got}/{goal}", 1f);
            }
        }

        /// <summary>Champignons et fanions : le premier lance le chrono.</summary>
        void Run(Vector2 me)
        {
            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                var t = tokens[i];
                if (kind == Kind.Course && t.rank != got) { t.sr.color = new Color(1f, 1f, 1f, 0.5f); continue; }
                t.sr.color = Color.white;
                t.sr.transform.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(Time.time * 6f));
                if (Vector2.Distance(me, t.at) > 1f) continue;
                if (!started) { started = true; until = Time.time + 30f; }
                Pop(t, new Color(1f, 0.6f, 0.4f));
                if (++got >= goal)
                {
                    int left = Mathf.CeilToInt(until - Time.time);
                    if (kind == Kind.Course) Win("Arrivée !", $"Il te restait {left} secondes.", 60 + left, ItemId.Onigiri, 2);
                    else Win("Le panier est plein", $"Il te restait {left} secondes. Ils sentent la pluie.", 50 + left, ItemId.Ragout, 1);
                    return;
                }
                P.Toast($"{got}/{goal}  ·  {Mathf.CeilToInt(until - Time.time)} s", 1.5f);
                return;
            }
        }

        void Fight()
        {
            foes.RemoveAll(y => y == null || !y.Alive);
            if (foes.Count > 0) { if (kind == Kind.Geant) spot = foes[0].transform.position; return; }
            if (kind == Kind.Geant) Win("L'oni géant s'incline", "« BIEN JOUÉ, PETIT. » Il s'assoit, il applaudit, et il disparaît.", 150, ItemId.Diamant, 1);
            else Win("Le convoi est sauvé", "« Mes casseroles ! Mes chères casseroles ! Tiens, c'est pour toi. »", 80, ItemId.Lingot, 2);
        }

        /// <summary>Le feu follet : il attend qu'on s'approche, puis file plus loin. Au bout, un trésor.</summary>
        void Lead(Vector2 me)
        {
            if (tokens.Count == 0) return;
            var t = tokens[0];
            t.at = Vector2.MoveTowards(t.at, spot, Time.deltaTime * 6.5f);
            t.sr.transform.position = t.at + new Vector2(0f, 0.8f + 0.15f * Mathf.Sin(Time.time * 3f));
            if (Vector2.Distance(t.at, spot) > 0.2f || Vector2.Distance(me, t.at) > 2.2f) return;
            if (++got >= goal)
            {
                Win("Ce que gardait la flamme", "Elle se pose sur une vieille boîte, te regarde, et s'éteint doucement.", 70, ItemId.Cristal, 2);
                return;
            }
            for (int i = 0; i < 24; i++)
            {
                Vector2 to = t.at + Around(Random.Range(0, 12), 12) * 8f;
                if (!P.Game.InsideMap(to, 6f) || VillageZone.Contains(to, 2f) || BiomeMap.Wet(to) || Vector2.Distance(to, BigMap.Lake.center) < 11f) continue;
                if (Physics2D.OverlapCircle(to, 0.6f) != null) continue;
                spot = to;
                break;
            }
            until = Mathf.Max(until, Time.time + 60f);
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"Suis la flamme ! ({got}/{goal})", 2f);
        }

        // ------------------------------------------------------------------ Les pierres qui chantent

        int[] song;
        readonly SpriteRenderer[] stones = new SpriteRenderer[4];
        float lit;
        int showing = -1;

        void Stones()
        {
            until = Time.time + 180f;
            song = new int[4];
            for (int i = 0; i < 4; i++) song[i] = Random.Range(0, 4);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                stones[i] = P.Game.CreateSprite("Pierre qui chante", RealmArt.Stone(i, false), Surprises.FreeSpot(spot + new Vector2(i * 1.8f - 2.7f, i % 3 == 0 ? 0f : 0.8f), 0.4f), root);
                P.Solid(stones[i].gameObject, 0.9f, 0.45f);
                P.Prop(stones[i].gameObject, p => showing >= 0 ? null : started ? "Toucher la pierre" : "Écouter les pierres", p => { Press(k); return true; });
            }
            Tell("Les pierres qui chantent", "Quatre pierres s'allument l'une après l'autre. Écoute leur chanson, puis rejoue-la !");
        }

        void Press(int k)
        {
            if (showing >= 0) return;
            if (!started) { StartCoroutine(Sing()); return; }
            if (song[step] != k)
            {
                AudioManager.Play(Sfx.Stone);
                P.Toast("Les pierres grincent. Elles recommencent leur chanson.", 2.5f);
                StartCoroutine(Sing());
                return;
            }
            AudioManager.Play(Sfx.Pickup);
            StartCoroutine(Flash(k, 0.3f));
            if (++step >= song.Length) Win("La chanson des pierres", "Elles vibrent toutes ensemble. C'était presque juste.", 60, ItemId.Cristal, 1);
        }

        System.Collections.IEnumerator Sing()
        {
            started = true;
            step = 0;
            showing = 0;
            yield return new WaitForSeconds(0.7f);
            foreach (int k in song)
            {
                if (!running || kind != Kind.Pierres) { showing = -1; yield break; }
                AudioManager.Play(Sfx.Drum);
                yield return Flash(k, 0.55f);
                yield return new WaitForSeconds(0.18f);
            }
            showing = -1;
            P.Toast("À toi !", 1.5f);
        }

        System.Collections.IEnumerator Flash(int k, float time)
        {
            var sr = stones[k];
            if (sr == null) yield break;
            sr.sprite = RealmArt.Stone(k, true);
            yield return new WaitForSeconds(time);
            if (sr != null) sr.sprite = RealmArt.Stone(k, false);
        }

        // ------------------------------------------------------------------ La caravane

        static readonly (ItemId item, int n, int price)[] Stock =
        {
            (ItemId.Perle, 2, 40), (ItemId.Corail, 3, 45), (ItemId.GlaceEternelle, 3, 50), (ItemId.FerCeleste, 2, 60), (ItemId.Fourrure, 2, 45), (ItemId.PierreFeu, 2, 55), (ItemId.MineraiOr, 3, 60),
            (ItemId.Diamant, 1, 120), (ItemId.EclatPortail, 2, 60), (ItemId.ElixirLune, 1, 60), (ItemId.FleurDeLune, 2, 65), (ItemId.Circuit, 2, 45), (ItemId.CelluleEnergie, 1, 40),
        };

        void OpenShop()
        {
            var e = new List<ShopUI.Entry>();
            int first = Mathf.Abs(P.Hash("caravane" + LifeManager.Day + S.eventsDone));
            for (int i = 0; i < 5; i++)
            {
                int bit = 1 << i;
                var (item, n, price) = Stock[(first + i * 4) % Stock.Length];
                e.Add(new ShopUI.Entry
                {
                    icon = ItemDatabase.Icon(item),
                    label = () => (step & bit) != 0 ? $"{n} {ItemDatabase.Name(item)} : vendu !" : $"{n} {ItemDatabase.Name(item)} : {price} pièces  (tu as {P.Inv.Coins} pièces)",
                    onClick = () =>
                    {
                        if ((step & bit) != 0 || !running) return;
                        if (!P.Inv.SpendCoins(price)) { P.Toast($"Il te faut {price} pièces."); return; }
                        step |= bit;
                        P.Give(item, n);
                        AudioManager.Play(Sfx.Coin);
                    },
                });
            }
            ShopUI.Instance?.Open("La caravane lointaine", e);
        }
    }
}
