using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Decor;
using Village.Farming;
using Village.Life;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les grands événements, plus rares que ceux de WorldEvents (toutes les quatre à sept minutes, dehors) :
    /// - l'invasion (41) : les soldats de fer marchent sur un hameau ou une cité, il faut arriver à temps et tenir trois vagues ;
    /// - l'éclipse (42) : le soleil s'éteint en plein jour et des yokai chatoyants apparaissent (on en croise aussi, rarement, la nuit) ;
    /// - le voleur (44) : un tanuki masqué qu'on poursuit à travers la carte ;
    /// - la chasse au trésor (45) : une vieille carte, quatre indices d'un bout à l'autre du monde, puis le coffre (gardée dans la sauvegarde) ;
    /// - l'étoile tombée (47) : un cratère à miner, à plusieurs si on veut ;
    /// - le marché de nuit (48) : secret, entre 22 h et 3 h, des marchands masqués ;
    /// - la créature dorée (49) : un animal en or, très rare, qui s'enfuit trois fois avant de se laisser approcher ;
    /// - les chroniques (50) : parfois, les événements s'enchaînent en petite histoire (gardée dans la sauvegarde).
    /// Toujours ajouter les nouveaux genres à la fin de Kind (les chroniques gardent leur numéro).
    /// </summary>
    public class GreatEvents : MonoBehaviour
    {
        public enum Kind { Invasion, Eclipse, Voleur, Tresor, Etoile, Marche, Doree }

        static GreatEvents instance;
        static PlusState S => P.S;
        static bool Host => !Network.NetSession.IsClientOnly && YokaiSpawner.Instance != null;

        Transform root;
        Kind kind;
        Kind before = Kind.Doree;
        bool running, asChronicle;
        Vector2 spot;
        Vector2? flagged;
        float next = -1f, until, started, tick;
        int got, goal, step;
        readonly List<Yokai> foes = new List<Yokai>();

        void Awake() => instance = this;
        void OnEnable() => Yokai.Vanishing += OnYokai;
        void OnDisable() => Yokai.Vanishing -= OnYokai;
        void OnDestroy()
        {
            if (instance == this) instance = null;
            DayNightCycle.Eclipse = 0f;
        }

        /// <summary>Pour la carte (null = rien, ou un secret).</summary>
        public static Vector2? Target => instance != null && instance.running && instance.kind != Kind.Marche ? (Vector2?)instance.spot : null;

        /// <summary>L'événement en cours, en une ligne, pour le « prochain but » (null = rien).</summary>
        public static string Now
        {
            get
            {
                var i = instance;
                if (i == null || !i.running) return null;
                int left = Mathf.Max(0, Mathf.CeilToInt(i.until - Time.time));
                string time = $"  <color=#ffd98a>{left / 60}:{left % 60:00}</color>";
                string count = i.goal > 0 ? $" ({i.got}/{i.goal})" : "";
                switch (i.kind)
                {
                    case Kind.Invasion: return (i.arrived ? $"Repousse les soldats de fer devant {i.raidName} (vague {Mathf.Min(3, i.wave + 1)}/3)" : $"{i.raidName} est attaqué : cours-y !") + time;
                    case Kind.Eclipse: return "Éclipse : apaise des yokai chatoyants" + count + time;
                    case Kind.Voleur: return "Attrape le tanuki voleur quand il souffle" + count + time;
                    case Kind.Tresor: return "Ramasse la vieille carte dans la bouteille" + time;
                    case Kind.Etoile: return "Mine l'étoile tombée" + count + time;
                    case Kind.Marche: return "Un marché secret s'est ouvert cette nuit… suis les lanternes bleues.";
                    case Kind.Doree: return "Approche l'animal doré sans l'effrayer" + time;
                }
                return null;
            }
        }

        /// <summary>La chronique en cours, en une ligne (null = aucune).</summary>
        public static string ChronicleNow
        {
            get
            {
                var c = Chronicle;
                return c == null ? null : $"Chronique « {c.title} » : étape {Mathf.Min(S.chronicleStep + 1, c.steps.Length)}/{c.steps.Length}. Le prochain événement en fait partie.";
            }
        }

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.Clear();
            instance.next = -1f;
            DayNightCycle.Eclipse = 0f;
            instance.ClearDig();
        }

        void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
            foreach (var y in foes) if (y != null) y.Fade();
            foes.Clear();
            if (MapUI.Flag.HasValue && flagged.HasValue && Vector2.Distance(MapUI.Flag.Value, flagged.Value) < 0.1f) MapUI.Flag = null;
            flagged = null;
            running = asChronicle = false;
            got = goal = step = 0;
            thief = star = beast = null;
            next = Time.time + Random.Range(240f, 420f);
        }

        void Flag(Vector2 at)
        {
            if (MapUI.Flag.HasValue && !(flagged.HasValue && Vector2.Distance(MapUI.Flag.Value, flagged.Value) < 0.1f)) return; // le joueur a posé son propre repère
            MapUI.Flag = flagged = at;
        }

        // ------------------------------------------------------------------ La boucle

        void Update()
        {
            if (!P.Started || P.Player == null || Story.StoryManager.State == null || !Story.StoryManager.State.introDone) return;
            Vector2 me = P.Player.transform.position;
            if ((!running || kind != Kind.Eclipse) && DayNightCycle.Eclipse > 0f) DayNightCycle.Eclipse = Mathf.Max(0f, DayNightCycle.Eclipse - Time.deltaTime / 6f); // le soleil revient doucement
            Shinies();
            Trail(me);
            if (next < 0f) next = Time.time + 150f;
            if (!running)
            {
                if (!P.Outside || P.Busy || VillageGame.UIBlocking) return;
                int wanted = War.WantedCity; // l'histoire attend qu'on défende cette cité
                if (wanted >= 0 && Host && Vector2.Distance(me, Cities.Centers[wanted]) < 45f) { BeginInvasion(Cities.Centers[wanted], Cities.Names[wanted], wanted, true); return; }
                if (Time.time < next) return;
                if (!Begin(me)) next = Time.time + 20f;
                return;
            }
            if (Time.time > until) { Lose(); return; }
            switch (kind)
            {
                case Kind.Invasion: Invade(me); break;
                case Kind.Eclipse: Eclipse(me); break;
                case Kind.Voleur: Chase(me); break;
                case Kind.Etoile: break; // on mine en touchant l'étoile (Mine)
                case Kind.Marche: if (!Late) Lose(); break;
                case Kind.Doree: Golden(me); break;
            }
        }

        static float Hour => LifeManager.Hour;
        static bool Late => Hour >= 22f || Hour < 3f;

        bool Can(Kind k, Vector2 me)
        {
            switch (k)
            {
                case Kind.Invasion: return Host && War.Fighting && PickRaid(me, out _, out _, out _);
                case Kind.Eclipse: return Host && Hour >= 9f && Hour < 16f;
                case Kind.Tresor: return S.trailStep < 0;
                case Kind.Marche: return Late;
                case Kind.Etoile: case Kind.Voleur: case Kind.Doree: return true;
            }
            return false;
        }

        bool Begin(Vector2 me)
        {
            // Une chronique en cours : on essaie son prochain chapitre
            var chron = Chronicle;
            if (chron != null && S.chronicleStep < chron.steps.Length && Can(chron.steps[S.chronicleStep], me) && Start(chron.steps[S.chronicleStep], me))
            {
                asChronicle = true;
                P.Say($"Chronique : {chron.title} ({S.chronicleStep + 1}/{chron.steps.Length})", chron.lines[S.chronicleStep], 7f);
                return true;
            }
            var bag = new List<Kind>();
            void Add(Kind k, int w) { if (k != before && Can(k, me)) for (int i = 0; i < w; i++) bag.Add(k); }
            Add(Kind.Invasion, 3);
            Add(Kind.Eclipse, 1);
            Add(Kind.Voleur, 3);
            Add(Kind.Tresor, 2);
            Add(Kind.Etoile, 2);
            Add(Kind.Marche, 4);
            Add(Kind.Doree, 1);
            if (bag.Count == 0) return false;
            return Start(bag[Random.Range(0, bag.Count)], me);
        }

        bool Start(Kind k, Vector2 me)
        {
            switch (k)
            {
                case Kind.Invasion:
                    if (!PickRaid(me, out var at, out var name, out int city)) return false;
                    BeginInvasion(at, name, city, false);
                    return true;
                case Kind.Eclipse: return BeginEclipse(me);
                case Kind.Voleur: return BeginThief(me);
                case Kind.Tresor: return BeginMap(me);
                case Kind.Etoile: return BeginStar(me);
                case Kind.Marche: return BeginMarket(me);
                case Kind.Doree: return BeginGolden(me);
            }
            return false;
        }

        bool Open(Kind k)
        {
            kind = before = k;
            running = true;
            started = Time.time;
            got = step = 0;
            root = new GameObject("Grand événement").transform;
            root.SetParent(transform, false);
            return true;
        }

        void Tell(string title, string text)
        {
            AudioManager.Play(Sfx.Spirit);
            P.Say(title, text, 7f);
        }

        void Lose(string text = null)
        {
            if (text == null)
                switch (kind)
                {
                    case Kind.Invasion: text = $"{raidName} a été pillé… Les soldats de fer sont repartis avec les lanternes du village."; break;
                    case Kind.Eclipse: text = "Le soleil se rallume. Les yokai chatoyants se dissipent comme de la buée."; break;
                    case Kind.Voleur: text = "Le tanuki masqué a disparu avec son butin. Il fait un petit signe de loin. L'insolent !"; break;
                    case Kind.Marche: text = got > 0 ? "Les marchands masqués replient leurs échoppes. Le marché n'a jamais existé." : "Le marché de nuit s'est replié avant l'aube. Peut-être une autre nuit…"; break;
                    case Kind.Doree: text = "L'animal doré s'est fondu dans la lumière. On n'est même plus sûr de l'avoir vu."; break;
                    default: text = "C'est fini. Il y en aura d'autres !"; break;
                }
            P.Toast(text, 4f);
            bool visited = kind == Kind.Marche && got > 0, chron = asChronicle;
            Clear();
            if (visited) Score(Kind.Marche, chron);
        }

        void Win(string title, string text, int coins, ItemId item, int n)
        {
            P.Inv.AddCoins(coins);
            P.Give(item, n);
            Skills.AddXp(30);
            AudioManager.Play(Sfx.Coin);
            Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 40, 6f, 1.1f, 4f);
            P.Say(title, $"{text} (+{coins} pièces, +{n} {ItemDatabase.Name(item)})", 7f);
            var k = kind;
            bool chron = asChronicle;
            Clear();
            Score(k, chron);
        }

        /// <summary>Un grand événement réussi : il compte dans les événements, et peut faire avancer (ou commencer) une chronique.</summary>
        void Score(Kind k, bool chronStep)
        {
            S.eventsDone++;
            if (S.eventsDone % 10 == 0) { P.Give(ItemId.Diamant, 2); P.Toast($"{S.eventsDone} événements réussis : +2 diamants !", 4f); }
            var chron = Chronicle;
            if (chron != null && chronStep && S.chronicleStep < chron.steps.Length && chron.steps[S.chronicleStep] == k)
            {
                S.chronicleStep++;
                if (S.chronicleStep >= chron.steps.Length) FinishChronicle(chron);
                else P.Toast($"Chronique : {chron.title}. La suite bientôt… ({S.chronicleStep}/{chron.steps.Length})", 5f);
            }
            else if (chron == null && Random.value < 0.4f) StartChronicle();
        }

        // ------------------------------------------------------------------ 41. L'invasion

        string raidName;
        int raidCity = -1, wave;
        bool arrived, forStory;
        float lastToast;

        /// <summary>Le hameau ou la cité (découverts) le plus proche, à moins de 170 pas. Jamais Tetsugane : c'est d'elle que viennent les soldats.</summary>
        static bool PickRaid(Vector2 me, out Vector2 at, out string name, out int city)
        {
            at = default; name = null; city = -1;
            float best = 170f;
            for (int i = 0; i < Hamlets.Centers.Length; i++)
            {
                if (!Hamlets.Found(i)) continue;
                float d = Vector2.Distance(me, Hamlets.Centers[i]);
                if (d < best && d > 20f) { best = d; at = Hamlets.Centers[i]; name = Hamlets.Names[i]; city = -1; }
            }
            for (int i = 1; i < Cities.Centers.Length; i++)
            {
                if (!Cities.Found(i)) continue;
                float d = Vector2.Distance(me, Cities.Centers[i]);
                if (d < best && d > 30f) { best = d; at = Cities.Centers[i] + new Vector2(0f, -Cities.HalfH - 6f); name = Cities.Names[i]; city = i; }
            }
            return name != null;
        }

        void BeginInvasion(Vector2 at, string name, int city, bool story)
        {
            Open(Kind.Invasion);
            raidName = name;
            raidCity = city;
            forStory = story;
            spot = story ? Cities.Centers[city] + new Vector2(0f, -Cities.HalfH - 6f) : at;
            wave = 0;
            arrived = false;
            lastToast = Time.time;
            until = Time.time + (story ? 900f : 240f);
            // Les étendards rouges plantés devant le hameau
            for (int i = 0; i < 4; i++) P.Game.CreateSprite("Étendard de Tetsugane", CityArt.Banner(0), Surprises.FreeSpot(spot + Around(i, 4) * 6f, 0.3f), root);
            Flag(spot);
            if (story) Tell($"{name} est attaquée !", "Les soldats de fer sont devant la porte du sud. Tiens bon trois vagues : la cité compte sur toi.");
            else Tell("Invasion !", $"Les soldats de fer marchent sur {name} ! Tu as quatre minutes pour arriver et les repousser. Une flèche t'y mène.");
        }

        void Invade(Vector2 me)
        {
            if (!arrived)
            {
                if (Vector2.Distance(me, spot) < 24f && P.Outside) { arrived = true; until = Time.time + 300f; Wave(); return; }
                if (!forStory && Time.time - lastToast > 30f) { lastToast = Time.time; P.Toast($"{raidName} est attaqué ! Encore {Mathf.CeilToInt(until - Time.time)} secondes pour arriver.", 3f); }
                return;
            }
            foes.RemoveAll(y => y == null || !y.Alive);
            if (foes.Count > 0) return;
            wave++;
            if (wave < 3) { Wave(); return; }
            S.invasionsWon++;
            if (raidCity >= 0) S.warWon |= 1 << raidCity;
            var b = BiomeMap.At(spot);
            if (b != Biome.Village) Fame.Gain((int)b, 10);
            Win($"{raidName} est sauvé !", forStory ? "Les soldats de fer reculent. Sur les remparts, toute la cité crie ton nom. Et celui du renard, un peu plus fort." : "Les soldats de fer battent en retraite. Les habitants sortent des maisons et rallument leurs lanternes.",
                120 + 40 * (raidCity >= 0 ? 2 : 1), ItemId.Lingot, raidCity >= 0 ? 3 : 2);
        }

        void Wave()
        {
            int n = wave == 0 ? 3 : 4;
            var from = Around(Random.Range(0, 8), 8);
            for (int i = 0; i < n; i++)
            {
                var y = Foe(YokaiKind.Samourai, spot + from * 9f + Around(i, n) * 2f);
                y.hp = 6 + wave;
                y.SetTint(new Color(0.62f, 0.62f, 0.72f));
                y.gameObject.name = "Soldat de fer";
            }
            if (wave == 2)
            {
                var ram = Foe(YokaiKind.Oni, spot + from * 10f);
                ram.hp = 18;
                ram.transform.localScale = Vector3.one * 1.3f;
                ram.SetTint(new Color(0.75f, 0.62f, 0.62f));
                ram.gameObject.name = "Bélier de fer";
            }
            AudioManager.Play(Sfx.Drum);
            P.Toast(wave == 2 ? "Dernière vague ! Un oni-bélier en armure arrive !" : $"Vague {wave + 1}/3 : les soldats de fer arrivent !", 3f);
        }

        // ------------------------------------------------------------------ 42. L'éclipse et les yokai chatoyants

        static readonly YokaiKind[] ShinyKinds = { YokaiKind.Parapluie, YokaiKind.Kappa, YokaiKind.Tengu, YokaiKind.Lanterne, YokaiKind.Onibi, YokaiKind.Oni };
        readonly HashSet<int> rolled = new HashSet<int>();
        float shinyCheck, shinyBoostUntil, spawnAt;

        bool BeginEclipse(Vector2 me)
        {
            Open(Kind.Eclipse);
            spot = me;
            goal = 3;
            until = Time.time + 130f;
            spawnAt = Time.time + 9f;
            S.eclipses++;
            Tell("Une éclipse !", "La lune passe devant le soleil. En plein jour, il fait nuit… et des yokai chatoyants, qu'on ne voit jamais, sortent de l'ombre. Apaises-en trois !");
            return true;
        }

        void Eclipse(Vector2 me)
        {
            float t = Time.time;
            DayNightCycle.Eclipse = Mathf.Clamp01(Mathf.Min((t - started) / 8f, (until - t) / 8f));
            spot = me;
            foes.RemoveAll(y => y == null);
            if (t > spawnAt && until - t > 15f && foes.Count < 3 && P.Outside)
            {
                spawnAt = t + 14f;
                for (int i = 0; i < 12; i++)
                {
                    var at = me + Around(Random.Range(0, 12), 12) * Random.Range(7f, 10f);
                    if (!P.Game.InsideMap(at, 4f) || VillageZone.Contains(at, 1f) || BiomeMap.Wet(at) || Physics2D.OverlapCircle(at, 0.5f) != null) continue;
                    var y = Foe(ShinyKinds[Random.Range(0, ShinyKinds.Length)], at);
                    MakeShiny(y);
                    Sparkles.Burst(at + new Vector2(0f, 0.6f), Sparkles.Party, 20, 3f, 0.8f, 0f);
                    break;
                }
            }
        }

        /// <summary>Un yokai devient chatoyant : il change de couleur, il brille, il est plus solide, et il donne beaucoup plus.</summary>
        static void MakeShiny(Yokai y)
        {
            if (y == null || y.GetComponent<ShinyYokai>() != null) return;
            y.hp = y.hp * 2 + 2;
            y.gameObject.AddComponent<ShinyYokai>();
            NightLight.Create(y.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.85f, 1f), 2.6f, 1f);
        }

        /// <summary>La nuit, un yokai sur soixante est chatoyant (un sur douze avec l'encens du marché de nuit).</summary>
        void Shinies()
        {
            if (Time.time < shinyCheck) return;
            shinyCheck = Time.time + 1.5f;
            if (!Host) return;
            if (rolled.Count > 3000) rolled.Clear();
            foreach (var y in Yokai.All)
            {
                if (y == null || y.puppet || y.persistent || !rolled.Add(y.netId)) continue;
                if (Random.value > (Time.time < shinyBoostUntil ? 1f / 12f : 1f / 60f)) continue;
                MakeShiny(y);
                P.Toast("Un yokai chatoyant ! Il brille de toutes les couleurs…", 3.5f);
            }
        }

        void OnYokai(Yokai y, bool defeated)
        {
            if (y == null || !defeated || y.GetComponent<ShinyYokai>() == null) return;
            S.shinyCount++;
            int k = (int)y.kind;
            bool first = !S.shinies.Contains(k);
            if (first) S.shinies.Add(k);
            P.Give(ItemId.Cristal, 2);
            P.Give(ItemId.EclatPortail, 1);
            P.Inv.AddCoins(60);
            Sparkles.Burst((Vector2)y.transform.position + new Vector2(0f, 0.8f), Sparkles.Party, 36, 5f, 1f, 2f);
            P.Toast($"{Yokai.NameOf(y.kind)} chatoyant apaisé ! +2 cristaux, +1 éclat de portail, +60 pièces" + (first ? $"\nNouveau dans l'album : {S.shinies.Count}/{ShinyKinds.Length}" : ""), 4.5f);
            if (running && kind == Kind.Eclipse && foes.Contains(y) && ++got >= goal)
                Win("L'éclipse se termine", "Le soleil revient. Les yokai chatoyants que tu as apaisés laissent derrière eux une poussière de toutes les couleurs.", 150, ItemId.Diamant, 1);
        }

        // ------------------------------------------------------------------ 44. Le voleur

        SpriteRenderer thief;
        Vector2 thiefTo;
        float rest;

        bool BeginThief(Vector2 me)
        {
            if (!Place(me, 14f, 20f, out var at)) return false;
            Open(Kind.Voleur);
            spot = thiefTo = at;
            goal = 4;
            rest = -1f; // il attend, son butin sous le bras, qu'on arrive
            until = Time.time + 170f;
            thief = P.Game.CreateSprite("Tanuki voleur", GreatArt.Thief(0), at, root);
            Flag(at);
            Tell("Au voleur !", "Un tanuki masqué a vidé la caisse d'un marchand ! Attrape-le quatre fois quand il s'arrête pour souffler : il finira par tout rendre.");
            return true;
        }

        void Chase(Vector2 me)
        {
            if (thief == null) { Lose(); return; }
            Vector2 at = thief.transform.position;
            if (Vector2.Distance(at, thiefTo) > 0.1f)
            {
                at = Vector2.MoveTowards(at, thiefTo, Time.deltaTime * 8f);
                thief.transform.position = at;
                thief.flipX = thiefTo.x < at.x;
                thief.sprite = GreatArt.Thief(Mathf.FloorToInt(Time.time * 10f) % 2);
                if (Vector2.Distance(at, thiefTo) <= 0.1f) { rest = Time.time + 3.6f; thief.sprite = GreatArt.Thief(2); }
                return;
            }
            float d = Vector2.Distance(me, at);
            if (rest < 0f)
            {
                if (d < 6f) { rest = 0f; P.Toast("Il t'a vu ! Il détale !", 2f); Flee(me); }
                return;
            }
            if (Time.time < rest)
            {
                if (d < 1.4f)
                {
                    got++;
                    P.Inv.AddCoins(15);
                    AudioManager.Play(Sfx.Pickup);
                    Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { new Color(1f, 0.85f, 0.3f), Color.white }, 14, 3f, 0.6f, 3f);
                    if (got >= goal)
                    {
                        S.thievesCaught++;
                        Win("Le voleur est attrapé !", "Le tanuki retire son masque, rend la caisse au marchand et te donne sa part « pour la peine ». Il promet de ne plus recommencer. Il croise les doigts derrière son dos.", 160, PickLoot(), 1);
                        return;
                    }
                    P.Toast($"Attrapé ! … Il glisse comme une anguille et file encore. ({got}/{goal}, +15 pièces tombées de son sac)", 3f);
                    Flee(me);
                }
                return;
            }
            if (d < 4f || Time.time > rest + 2.5f) Flee(me); // reposé, ou on arrive en courant : il repart
        }

        void Flee(Vector2 me)
        {
            Vector2 at = thief.transform.position;
            for (int i = 0; i < 20; i++)
            {
                var away = (at - me).sqrMagnitude > 0.01f ? (at - me).normalized : Random.insideUnitCircle.normalized;
                var to = at + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f)) * away) * Random.Range(9f, 13f);
                if (!P.Game.InsideMap(to, 6f) || VillageZone.Contains(to, 2f) || BiomeMap.Wet(to) || BiomeMap.Blocked(to)) continue;
                thiefTo = to;
                Flag(to);
                return;
            }
            thiefTo = at + Random.insideUnitCircle * 4f;
        }

        static ItemId PickLoot()
        {
            var loot = new[] { ItemId.Diamant, ItemId.LingotOr, ItemId.Perle, ItemId.ElixirLune, ItemId.FerCeleste };
            return loot[Random.Range(0, loot.Length)];
        }

        // ------------------------------------------------------------------ 45. La chasse au trésor

        /// <summary>Les endroits des indices : les hameaux, puis les cités (devant la porte du sud).</summary>
        static int TrailPlaces => Hamlets.Centers.Length + Cities.Centers.Length;

        static int TrailPlace(int step)
        {
            int n = TrailPlaces, start = Mathf.Abs(S.trailSeed) % n, stride = 1 + Mathf.Abs(S.trailSeed / 7) % (n - 1);
            int p = start;
            for (int i = 0; i < step; i++) { p = (p + stride) % n; }
            return p;
        }

        static Vector2 TrailSpot(int step)
        {
            int p = TrailPlace(step);
            if (p < Hamlets.Centers.Length)
            {
                var c = Hamlets.Centers[p];
                var n = c.normalized;
                var t = new Vector2(-n.y, n.x);
                return c + t * -3f + n * -10.5f; // derrière l'échoppe
            }
            return Cities.Centers[p - Hamlets.Centers.Length] + new Vector2(-6f, -Cities.HalfH - 4.5f); // devant la porte du sud, à gauche
        }

        static string Compass(Vector2 d)
        {
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            string[] names = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };
            return names[Mathf.RoundToInt(Mathf.Repeat(a, 360f) / 45f) % 8];
        }

        /// <summary>L'indice en cours (null = pas de carte au trésor).</summary>
        public static string Clue
        {
            get
            {
                if (S == null || S.trailStep < 0) return null;
                if (S.trailStep >= 4) return null;
                int p = TrailPlace(S.trailStep);
                bool hamlet = p < Hamlets.Centers.Length;
                string name = hamlet ? Hamlets.Names[p] : Cities.Names[p - Hamlets.Centers.Length];
                string where = Compass(TrailSpot(S.trailStep));
                string[] verse =
                {
                    "« Là où l'on vend du pain aux voyageurs, derrière, dans l'herbe haute, la terre a été remuée. »",
                    "« Les murs gardent la porte, la porte garde la ville, et la ville ne garde pas ce qui dort à sa gauche. »",
                };
                return $"Indice {S.trailStep + 1}/4 : {(hamlet ? verse[0] : verse[1])}\nOn reconnaît le dessin de {name}, loin {where} du village.";
            }
        }

        bool BeginMap(Vector2 me)
        {
            if (!Place(me, 12f, 18f, out var at)) return false;
            Open(Kind.Tresor);
            spot = at;
            until = Time.time + 180f;
            var sr = P.Game.CreateSprite("Vieille carte", ItemDatabase.Icon(ItemId.Papier), at, root, 0);
            sr.transform.localScale = Vector3.one * 1.3f;
            NightLight.Create(sr.transform, new Vector3(0f, 0.4f, 0f), new Color(1f, 0.9f, 0.6f), 2f, 0.8f);
            P.Prop(sr.gameObject, p => "Ramasser la vieille carte", p => { TakeMap(); return true; }, 1f);
            Flag(at);
            Tell("Une bouteille dans les herbes", "Quelque chose brille par là. On dirait un vieux papier roulé dans une bouteille…");
            return true;
        }

        void TakeMap()
        {
            if (!running || kind != Kind.Tresor) return;
            S.trailSeed = Random.Range(1, 99999);
            S.trailStep = 0;
            AudioManager.Play(Sfx.Pickup);
            P.Say("Une carte au trésor !", $"Quatre croix rouges, d'un bout à l'autre du monde. Il faudra creuser à chacune, dans l'ordre.\n{Clue}\n<size=20>L'indice reste dans l'album des merveilles (Carnet, dans le journal).</size>", 9f);
            bool chron = asChronicle;
            Clear();
            Score(Kind.Tresor, chron);
        }

        SpriteRenderer dig;
        int digStep = -1;

        void ClearDig()
        {
            if (dig != null) Destroy(dig.gameObject);
            dig = null;
            digStep = -1;
        }

        /// <summary>Près de la bonne croix, elle apparaît dans l'herbe : on creuse.</summary>
        void Trail(Vector2 me)
        {
            if (S.trailStep < 0 || S.trailStep >= 4 || !P.Outside) { if (dig != null) ClearDig(); return; }
            var at = TrailSpot(S.trailStep);
            bool near = Vector2.Distance(me, at) < 16f;
            if (!near || digStep != S.trailStep) { if (dig != null) ClearDig(); }
            if (!near || dig != null) return;
            digStep = S.trailStep;
            dig = P.Game.CreateSprite("Croix du trésor", GreatArt.DigMark(), at, transform, -80);
            P.Prop(dig.gameObject, p => "Creuser ici", p => { Dig(); return true; }, 1.1f);
        }

        void Dig()
        {
            if (S.trailStep < 0) return;
            var at = dig != null ? (Vector2)dig.transform.position : (Vector2)P.Player.transform.position;
            AudioManager.Play(Sfx.Stone);
            Sparkles.Burst(at + new Vector2(0f, 0.3f), new[] { new Color(0.6f, 0.45f, 0.3f), new Color(1f, 0.85f, 0.3f) }, 18, 3f, 0.7f, 6f);
            S.trailStep++;
            ClearDig();
            if (S.trailStep >= 4)
            {
                S.trailStep = -1;
                S.trailsDone++;
                P.Game.CreateSprite("Coffre au trésor", GreatArt.TreasureChest(), at, transform);
                P.Inv.AddCoins(500);
                P.Give(ItemId.Diamant, 3);
                P.Give(ItemId.LingotOr, 2);
                Skills.AddXp(60);
                AudioManager.Play(Sfx.Coin);
                Sparkles.Burst(at + new Vector2(0f, 1f), Sparkles.Party, 50, 6f, 1.2f, 4f);
                P.Say("Le trésor !", "Un coffre plein d'or, de pierres bleues, et un mot : « Bravo, petit curieux. Moi, je n'ai jamais eu le courage d'aller jusqu'au bout. » (+500 pièces, +3 diamants, +2 lingots d'or)", 8f);
                StartCoroutine(Vanish(at));
                return;
            }
            P.Inv.AddCoins(60);
            P.Give(ItemId.Cristal, 1);
            P.Say($"Croix {S.trailStep}/4", $"Une petite boîte, avec un peu d'argent et la suite du chemin. (+60 pièces, +1 cristal)\n{Clue}", 8f);
        }

        System.Collections.IEnumerator Vanish(Vector2 at)
        {
            yield return new WaitForSeconds(20f);
            foreach (Transform t in transform) if (t.name == "Coffre au trésor" && Vector2.Distance(t.position, at) < 0.5f) Destroy(t.gameObject);
        }

        // ------------------------------------------------------------------ 47. L'étoile tombée

        SpriteRenderer star;
        bool guarded;

        bool BeginStar(Vector2 me)
        {
            if (!Place(me, 16f, 24f, out var at)) return false;
            Open(Kind.Etoile);
            spot = at;
            goal = 12;
            guarded = false;
            until = Time.time + 300f;
            StartCoroutine(Fall(at));
            Flag(at);
            Tell("Une étoile est tombée !", "Un grand fracas, une lueur dorée : une étoile s'est écrasée tout près. Va la miner avant qu'elle refroidisse. À plusieurs, ça va plus vite !");
            return true;
        }

        System.Collections.IEnumerator Fall(Vector2 at)
        {
            var streak = P.Game.CreateSprite("Étoile filante", Story.StoryWorld.Crystal(), at + new Vector2(10f, 14f), root, 460, false);
            streak.transform.localScale = Vector3.one * 2f;
            for (float t = 0f; t < 1.4f && streak != null; t += Time.deltaTime)
            {
                streak.transform.position = Vector2.Lerp(at + new Vector2(10f, 14f), at, t / 1.4f);
                if (Random.value < 0.5f) Sparkles.Burst(streak.transform.position, new[] { new Color(1f, 0.9f, 0.5f), Color.white }, 2, 1f, 0.5f, 0f);
                yield return null;
            }
            if (streak != null) Destroy(streak.gameObject);
            if (!running || kind != Kind.Etoile || root == null) yield break;
            AudioManager.Play(Sfx.Drum);
            Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { new Color(1f, 0.85f, 0.3f), Color.white, new Color(1f, 0.6f, 0.3f) }, 40, 7f, 1f, 5f);
            star = P.Game.CreateSprite("Étoile tombée", GreatArt.FallenStar(3), at, root);
            P.Solid(star.gameObject, 2.6f, 0.8f);
            NightLight.Create(star.transform, new Vector3(0f, 1f, 0f), new Color(1f, 0.85f, 0.45f), 5f, 1.2f);
            P.Prop(star.gameObject, p => "Miner l'étoile", p => { Mine(); return true; }, 2.2f);
        }

        void Mine()
        {
            if (!running || kind != Kind.Etoile || star == null) return;
            got++;
            AudioManager.Play(Sfx.Stone);
            Sparkles.Burst(spot + new Vector2(0f, 1f), new[] { new Color(1f, 0.9f, 0.4f), Color.white }, 10, 3f, 0.5f, 4f);
            if (Random.value < 0.25f) { P.Give(ItemId.Cristal, 1); P.Toast("Un éclat d'étoile : +1 cristal", 1.5f); }
            star.sprite = GreatArt.FallenStar(Mathf.Clamp(3 - got * 3 / goal, 1, 3));
            if (!guarded && Host)
            {
                guarded = true; // les petits esprits de l'étoile n'aiment pas qu'on la touche
                for (int i = 0; i < 2; i++) Foe(YokaiKind.Onibi, spot + Around(i * 3, 6) * 4f);
                P.Toast("Des feux follets sortent de l'étoile !", 2.5f);
            }
            if (got < goal) { P.Toast($"L'étoile se fend… ({got}/{goal})", 1.2f); return; }
            star.sprite = GreatArt.FallenStar(0);
            S.starsMined++;
            P.Give(ItemId.FerCeleste, 3);
            P.Give(ItemId.EclatPortail, 2);
            Win("Le cœur de l'étoile", "L'étoile s'ouvre en deux. Dedans, du fer céleste encore tiède et des éclats qui chantent tout bas. (+3 fer céleste, +2 éclats de portail)", 120, ItemId.Diamant, 1);
        }

        // ------------------------------------------------------------------ 48. Le marché de nuit

        bool BeginMarket(Vector2 me)
        {
            if (!Place(me, 18f, 26f, out var at)) return false;
            Open(Kind.Marche);
            spot = at;
            until = Time.time + 360f;
            for (int k = 0; k < 3; k++)
            {
                int kk = k;
                var sr = P.Game.CreateSprite("Échoppe masquée", GreatArt.NightStall(k), Surprises.FreeSpot(at + new Vector2((k - 1) * 3.6f, k == 1 ? 1.2f : 0f), 0.5f), root);
                P.Solid(sr.gameObject, 2.6f, 0.6f);
                NightLight.Create(sr.transform, new Vector3(1f, 1.6f, 0f), new Color(0.45f, 0.65f, 1f), 3.5f, 1.2f);
                P.Prop(sr.gameObject, p => kk == 0 ? "Le renard masqué" : kk == 1 ? "L'oni masqué" : "Le tengu masqué", p => { Market(kk); return true; });
            }
            // Des lanternes bleues qui se voient de loin
            for (int i = 0; i < 6; i++)
            {
                var lamp = P.Game.CreateSprite("Lanterne bleue", VillageArt.StoneLantern(), Surprises.FreeSpot(at + Around(i, 6) * 6.5f, 0.4f), root);
                lamp.color = new Color(0.7f, 0.8f, 1f);
                NightLight.Create(lamp.transform, new Vector3(0f, 0.9f, 0f), new Color(0.4f, 0.6f, 1f), 4.5f, 1.2f);
            }
            Tell("Un murmure dans la nuit…", $"On raconte qu'un marché secret s'ouvre cette nuit, quelque part {Compass(at - me)} d'ici. Pas de flèche pour ça : suis les lanternes bleues. Il disparaîtra avant l'aube.");
            return true;
        }

        void Market(int k)
        {
            if (!running || kind != Kind.Marche) return;
            if (got == 0) { got = 1; S.marketVisits++; }
            var e = new List<ShopUI.Entry>();
            int seed = Mathf.Abs(P.Hash("marche" + LifeManager.Day + k));
            switch (k)
            {
                case 0: // le renard : des raretés à bon prix
                    var rare = new (ItemId item, int n, int price)[] { (ItemId.Diamant, 1, 95), (ItemId.ElixirLune, 1, 45), (ItemId.FleurDeLune, 2, 50), (ItemId.LingotOr, 1, 150), (ItemId.Perle, 2, 60), (ItemId.FerCeleste, 1, 55) };
                    for (int i = 0; i < 4; i++) { var r = rare[(seed + i * 2) % rare.Length]; e.Add(Offer(r.item, r.n, r.price, 1 << i)); }
                    break;
                case 1: // l'oni : il échange des âmes de yokai
                    e.Add(Trade(ItemId.AmeYokai, 8, ItemId.Cristal, 2));
                    e.Add(Trade(ItemId.AmeYokai, 15, ItemId.EclatPortail, 3));
                    e.Add(Trade(ItemId.AmeYokai, 30, ItemId.Diamant, 2));
                    break;
                default: // le tengu : la boîte mystère et l'encens chatoyant
                    e.Add(new ShopUI.Entry
                    {
                        icon = ItemDatabase.Icon(ItemId.Talisman),
                        label = () => "<b>Une boîte mystère : 90 pièces</b>\n<size=19>« Même moi, je ne sais pas ce qu'il y a dedans. C'est ça, le plaisir. »</size>",
                        onClick = () =>
                        {
                            if (!P.Inv.SpendCoins(90)) { P.Toast("Il faut 90 pièces.", 2.5f); return; }
                            var box = new[] { ItemId.Diamant, ItemId.LingotOr, ItemId.Cristal, ItemId.Dango, ItemId.ElixirLune, ItemId.PierreFeu, ItemId.Corail };
                            var it = box[Random.Range(0, box.Length)];
                            int n = it == ItemId.Dango || it == ItemId.Cristal ? 3 : 1;
                            P.Give(it, n);
                            AudioManager.Play(Sfx.Coin);
                            P.Toast($"Dans la boîte : {n} {ItemDatabase.Name(it)} !", 3f);
                        },
                    });
                    e.Add(new ShopUI.Entry
                    {
                        icon = GreatArt.EclipseIcon(),
                        label = () => Time.time < shinyBoostUntil ? "<b>L'encens brûle encore</b>\n<size=19>Les yokai chatoyants viennent plus souvent, pour quelques minutes.</size>" : "<b>Encens chatoyant : 150 pièces</b>\n<size=19>Pendant cinq minutes, bien plus de yokai chatoyants la nuit</size>",
                        onClick = () =>
                        {
                            if (Time.time < shinyBoostUntil) return;
                            if (!P.Inv.SpendCoins(150)) { P.Toast("Il faut 150 pièces.", 2.5f); return; }
                            shinyBoostUntil = Time.time + 300f;
                            AudioManager.Play(Sfx.Spirit);
                            P.Toast("L'encens sent la pluie et les arcs-en-ciel. Ouvre l'œil…", 3.5f);
                        },
                    });
                    break;
            }
            string[] names = { "Le renard masqué", "L'oni masqué", "Le tengu masqué" };
            ShopUI.Instance?.Open($"Marché de nuit : {names[k]}", e);
        }

        /// <summary>Le renard ne vend chaque chose qu'une fois par marché.</summary>
        ShopUI.Entry Offer(ItemId item, int n, int price, int bit) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => (step & bit) != 0 ? $"{n} {ItemDatabase.Name(item)} : vendu !" : $"<b>{n} {ItemDatabase.Name(item)}</b> : {price} pièces\n<size=19>Tu as {P.Inv.Coins} pièces</size>",
            onClick = () =>
            {
                if (!running || kind != Kind.Marche || (step & bit) != 0) return;
                if (!P.Inv.SpendCoins(price)) { P.Toast($"Il faut {price} pièces.", 2.5f); return; }
                step |= bit;
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
            },
        };

        static ShopUI.Entry Trade(ItemId give, int n, ItemId get, int m) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(get),
            label = () => $"<b>{n} {ItemDatabase.Name(give)} → {m} {ItemDatabase.Name(get)}</b>\n<size=19>Tu as {P.Inv.Count(give)} {ItemDatabase.Name(give)}</size>",
            onClick = () =>
            {
                if (P.Inv.Count(give) < n) { P.Toast($"Il te faut {n} {ItemDatabase.Name(give)}.", 2.5f); return; }
                P.Inv.Remove(give, n);
                P.Give(get, m);
                AudioManager.Play(Sfx.Coin);
                P.Toast($"« Marché conclu. » +{m} {ItemDatabase.Name(get)}", 2.5f);
            },
        };

        // ------------------------------------------------------------------ 49. La créature dorée

        SpriteRenderer beast;
        int beastKind, flees;
        Vector2 beastTo;
        bool tame;

        bool BeginGolden(Vector2 me)
        {
            if (!Place(me, 13f, 18f, out var at)) return false;
            var who = Wildlife.Who(BiomeMap.PaysageAt(at));
            if (who == null || who.Length == 0) return false;
            Open(Kind.Doree);
            spot = beastTo = at;
            beastKind = who[Random.Range(0, who.Length)];
            flees = 0;
            tame = false;
            until = Time.time + 160f;
            beast = P.Game.CreateSprite("Animal doré", WildlifeArt.Frame(beastKind, 0), at, root);
            beast.color = new Color(1f, 0.85f, 0.32f);
            NightLight.Create(beast.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 3f, 1.1f);
            P.Prop(beast.gameObject, p => tame ? $"Apprivoiser : {WildlifeArt.Names[beastKind].ToLower()} doré" : null, p => { if (tame) Tame(); return tame; }, 1.2f);
            Flag(at);
            Tell("Une lueur dorée…", $"Un {WildlifeArt.Names[beastKind].ToLower()} tout en or ! On n'en voit presque jamais. Il est craintif : il fuira trois fois avant de se laisser approcher.");
            return true;
        }

        void Golden(Vector2 me)
        {
            if (beast == null) { Lose(); return; }
            Vector2 at = beast.transform.position;
            if (Random.value < Time.deltaTime * 4f) Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { new Color(1f, 0.9f, 0.4f), Color.white }, 2, 1f, 0.6f, -1f);
            bool moving = Vector2.Distance(at, beastTo) > 0.1f;
            if (moving)
            {
                at = Vector2.MoveTowards(at, beastTo, Time.deltaTime * 9f);
                beast.transform.position = at;
                beast.flipX = beastTo.x < at.x;
            }
            beast.sprite = WildlifeArt.Frame(beastKind, Mathf.FloorToInt(Time.time * (moving ? 12f : 1.5f)) % 2);
            if (moving || tame) return;
            if (Vector2.Distance(me, at) > 4.5f) return;
            if (flees >= 3) { tame = true; P.Toast("Il est fatigué. Il te regarde… Approche doucement.", 3f); return; }
            flees++;
            for (int i = 0; i < 20; i++)
            {
                var away = (at - me).normalized;
                var to = at + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-60f, 60f)) * away) * Random.Range(9f, 12f);
                if (!P.Game.InsideMap(to, 6f) || VillageZone.Contains(to, 2f) || BiomeMap.Wet(to) || BiomeMap.Blocked(to)) continue;
                beastTo = to;
                Flag(to);
                break;
            }
            AudioManager.Play(Sfx.Spirit);
            P.Toast($"Il s'enfuit dans un éclair d'or ! ({flees}/3)", 2f);
        }

        void Tame()
        {
            if (!running || kind != Kind.Doree) return;
            bool first = !S.goldenSeen.Contains(beastKind);
            if (first) S.goldenSeen.Add(beastKind);
            P.Give(ItemId.LingotOr, 1);
            Win($"{WildlifeArt.Names[beastKind]} doré", "Il pose sa tête dans ta main. Une poussière d'or retombe sur tes manches, puis il repart, tout doucement." + (first ? " Il entre dans ton album des merveilles !" : "") + " (+1 lingot d'or)", 250, ItemId.Diamant, 1);
        }

        // ------------------------------------------------------------------ 50. Les chroniques

        class Chron
        {
            public string title, end;
            public Kind[] steps;
            public string[] lines;
            public bool war;
        }

        static readonly Chron[] Chronicles =
        {
            new Chron
            {
                title = "Le tanuki et l'étoile", steps = new[] { Kind.Etoile, Kind.Voleur, Kind.Marche },
                lines = new[]
                {
                    "Une étoile va tomber. Et dans les buissons, deux petits yeux masqués la guettent déjà…",
                    "Le tanuki masqué a volé un éclat de l'étoile ! Il file à travers la carte.",
                    "On dit que le tanuki veut revendre son éclat au marché de nuit. Va voir les marchands masqués.",
                },
                end = "Au marché, le tanuki rend l'éclat en reniflant : il voulait l'offrir à sa grand-mère, pour qu'elle voie une étoile de près. Tu lui en laisses un petit bout. Il te fait une révérence ratée.",
            },
            new Chron
            {
                title = "Le soleil noir", steps = new[] { Kind.Eclipse, Kind.Doree, Kind.Etoile },
                lines = new[]
                {
                    "Les astronomes d'Hoshizuna l'avaient prédit : aujourd'hui, le soleil va s'éteindre.",
                    "Après l'éclipse, un animal tout en or a été vu. On dit qu'il est né de la dernière lueur du soleil.",
                    "L'animal doré regardait le ciel. Il attendait quelque chose. Une étoile ?",
                },
                end = "L'étoile tombée portait une marque d'Hoshizuna : un vieil astronome l'avait « commandée » au ciel il y a cent ans, pour celui qui suivrait l'animal doré. Il avait de l'humour, le vieux.",
            },
            new Chron
            {
                title = "Les tambours lointains", war = true, steps = new[] { Kind.Invasion, Kind.Voleur, Kind.Invasion },
                lines = new[]
                {
                    "Les tambours de Tetsugane résonnent. Un hameau va être attaqué.",
                    "Pendant la bataille, un tanuki masqué a volé la sacoche d'un officier de fer ! Qu'y a-t-il dedans ?",
                    "Dans la sacoche : le plan de la prochaine attaque. Tu as un temps d'avance. Cours !",
                },
                end = "Le tanuki voleur n'était pas un voleur ordinaire : c'est un espion de Shirotaki. Il te tire son chapeau. Enfin, son masque.",
            },
            new Chron
            {
                title = "Le marchand sans visage", steps = new[] { Kind.Marche, Kind.Etoile, Kind.Doree },
                lines = new[]
                {
                    "Un marchand masqué cherche quelqu'un « qui a bon cœur ». Il tient boutique au marché de nuit.",
                    "Le marchand t'a demandé un éclat d'étoile fraîche. Justement, il en tombe une.",
                    "« Maintenant, trouve celui qui brille comme l'or et qui a peur de tout. »",
                },
                end = "Le marchand enlève son masque : c'est un vieux renard blanc. Il caresse l'animal doré et sourit. « Tu as bon cœur. Ça se voit même dans le noir. » Kurama, lui, boude un peu.",
            },
        };

        static Chron Chronicle => S != null && S.chronicle >= 0 && S.chronicle < Chronicles.Length ? Chronicles[S.chronicle] : null;

        void StartChronicle()
        {
            var can = new List<int>();
            for (int i = 0; i < Chronicles.Length; i++) if (!Chronicles[i].war || War.Fighting) can.Add(i);
            if (can.Count == 0) return;
            S.chronicle = can[(S.chroniclesDone + Random.Range(0, can.Count)) % can.Count];
            S.chronicleStep = 0;
            next = Mathf.Min(next, Time.time + 120f); // la suite arrive plus vite
            P.Toast($"Une chronique commence : « {Chronicles[S.chronicle].title} ». Les prochains événements vont raconter une histoire…", 6f);
        }

        void FinishChronicle(Chron c)
        {
            S.chronicle = -1;
            S.chronicleStep = 0;
            S.chroniclesDone++;
            P.Inv.AddCoins(300);
            P.Give(ItemId.Diamant, 2);
            Skills.AddXp(80);
            P.Say($"Fin de la chronique : {c.title}", $"{c.end}\n<size=20>+300 pièces, +2 diamants</size>", 10f);
        }

        // ------------------------------------------------------------------ L'album des merveilles

        public static void OpenAlbum()
        {
            var e = new List<ShopUI.Entry>();
            var shinyNames = new List<string>();
            foreach (int k in S.shinies) shinyNames.Add(Yokai.NameOf((YokaiKind)k));
            var goldNames = new List<string>();
            foreach (int k in S.goldenSeen) if (k >= 0 && k < WildlifeArt.Count) goldNames.Add(WildlifeArt.Names[k]);
            e.Add(new ShopUI.Entry { icon = GreatArt.EclipseIcon(), label = () => $"<b>Yokai chatoyants : {S.shinies.Count}/{ShinyKinds.Length}</b> ({S.shinyCount} apaisés, {S.eclipses} éclipses)\n<size=18>{(shinyNames.Count > 0 ? string.Join(", ", shinyNames) : "Aucun encore. On en croise la nuit, et pendant les éclipses.")}</size>", onClick = () => { } });
            e.Add(new ShopUI.Entry { icon = goldNames.Count > 0 ? WildlifeArt.Frame(S.goldenSeen[0], 0) : null, label = () => $"<b>Animaux dorés : {S.goldenSeen.Count}/{WildlifeArt.Count}</b>\n<size=18>{(goldNames.Count > 0 ? string.Join(", ", goldNames) : "Aucun encore. Ils sont très rares, et très peureux.")}</size>", onClick = () => { } });
            e.Add(new ShopUI.Entry { icon = GreatArt.DigMark(), label = () => $"<b>Chasse au trésor</b> ({S.trailsDone} trésor{(S.trailsDone > 1 ? "s" : "")} trouvé{(S.trailsDone > 1 ? "s" : "")})\n<size=18>{Clue ?? "Pas de carte en cours. Une vieille bouteille finira bien par traîner quelque part."}</size>", onClick = () => { } });
            var chron = Chronicle;
            e.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.Papier), label = () => $"<b>Chroniques : {S.chroniclesDone} terminée{(S.chroniclesDone > 1 ? "s" : "")}</b>\n<size=18>{(chron != null ? $"En cours : « {chron.title} », chapitre {S.chronicleStep + 1}/{chron.steps.Length}. {chron.lines[Mathf.Clamp(S.chronicleStep, 0, chron.lines.Length - 1)]}" : "Aucune en cours. Parfois, après un grand événement, une histoire commence.")}</size>", onClick = () => { } });
            e.Add(new ShopUI.Entry { icon = GreatArt.Thief(0), label = () => $"<b>Voleurs attrapés : {S.thievesCaught}</b>  ·  étoiles minées : {S.starsMined}  ·  marchés de nuit : {S.marketVisits}\n<size=18>Invasions repoussées : {S.invasionsWon}. {War.Status}</size>", onClick = () => { } });
            ShopUI.Instance?.Open("Album des merveilles", e);
        }

        // ------------------------------------------------------------------ Outils

        static Vector2 Around(int i, int n) { float a = i / (float)n * Mathf.PI * 2f + 0.5f; return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f); }

        /// <summary>Un endroit libre, hors du village, pas dans l'eau, entre min et max pas.</summary>
        static bool Place(Vector2 me, float min, float max, out Vector2 at)
        {
            for (int i = 0; i < 30; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                at = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(min, max);
                if (!P.Game.InsideMap(at, 10f) || VillageZone.Contains(at, 3f) || Cities.Inside(at, 4f)) continue;
                bool wet = false;
                for (int k = 0; k < 8 && !wet; k++) wet = BiomeMap.Wet(at + Around(k, 8) * 4f);
                if (wet || BiomeMap.Blocked(at) || Vector2.Distance(at, BigMap.Lake.center) < 13f) continue;
                if (Physics2D.OverlapCircle(at, 1.2f) != null) continue;
                return true;
            }
            at = default;
            return false;
        }

        Yokai Foe(YokaiKind k, Vector2 at)
        {
            var y = YokaiSpawner.Instance.Create(k, Surprises.FreeSpot(at, 0.5f));
            y.persistent = true;
            foes.Add(y);
            return y;
        }
    }

    /// <summary>Un yokai chatoyant : il change doucement de couleur et laisse des paillettes.</summary>
    public class ShinyYokai : MonoBehaviour
    {
        Yokai y;
        float seed, nextSparkle;

        void Start()
        {
            y = GetComponent<Yokai>();
            seed = Random.value;
        }

        void Update()
        {
            if (y == null) return;
            y.SetTint(Color.HSVToRGB(Mathf.Repeat(Time.time * 0.22f + seed, 1f), 0.38f, 1f));
            if (Time.time < nextSparkle) return;
            nextSparkle = Time.time + 0.35f;
            Sparkles.Burst((Vector2)transform.position + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 1.1f)), Sparkles.Party, 2, 0.8f, 0.5f, -1f, 0.08f);
        }
    }
}
