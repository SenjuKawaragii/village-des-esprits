using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.Plus;
using Village.Realms;
using Village.Spirits;
using Village.UI;
using Place = Village.Realms.RealmManager.Place;

namespace Village.Story
{
    enum SagaKind { Parler, Apporter, Chercher, Combat, Vaincre, Compter }

    /// <summary>
    /// Une étape de la grande histoire (actes IV à VII). Les étapes d'une quête se font dans l'ordre.
    /// Les répliques s'écrivent « Qui|Ce qu'il dit ». « Toi » = le joueur.
    /// </summary>
    class SagaStep
    {
        public string text;
        public SagaKind kind;
        public string who;              // à qui parler : un personnage de SideQuests.Givers (« yoru »), « genzo », ou un nom si « temp »
        public bool temp;               // il n'est là que pour cette étape, à l'endroit « at »
        public Place? place;            // où ça se passe (null = là où vit le personnage, ou n'importe où)
        public Vector2 at;              // au village : position sur la carte ; ailleurs : en cases depuis le coin
        public bool night;              // seulement la nuit, au village
        public string[] lines, after;   // ce qu'on se dit (avant, et après un combat)
        public string[] choices, replies; // un choix à la fin, et ce qu'on te répond (« Qui|texte »)
        public Cost[] cost;             // Apporter
        public Vector2[] spots;         // Chercher : les endroits
        public Func<Sprite> icon;       // Chercher : ce qu'on voit
        public string hint = "Examiner";
        public string[] found;          // Chercher : ce qu'on lit à chaque trouvaille
        public string[] waves;          // Combat : « Kogumo Kogumo Hitodama » ; « !Kuro » = un vrai duel
        public float power = 1f;        // Combat : vie des ennemis
        public string[] allies;         // Combat : ceux qui se battent avec toi
        public string target;           // Vaincre : une espèce ou un monde (null = n'importe où)
        public Func<int> count;         // Compter
        public int amount = 1;
        public Shot[] cine;             // une cinématique avant les répliques (ou avant le combat)
        public Shot[] cineAfter;        // une cinématique à la fin de l'étape

        public int Target => kind == SagaKind.Chercher ? spots.Length : kind == SagaKind.Vaincre || kind == SagaKind.Compter ? amount : 1;
    }

    /// <summary>
    /// Le moteur de la grande histoire : il place les personnages, les objets et les combats de l'étape en cours,
    /// au village comme dans les autres mondes, et se souvient de ce qui est fait.
    /// </summary>
    public partial class StoryManager
    {
        // ------------------------------------------------------------------ Ce qui est fait (remis à zéro à chaque quête)

        static int Noted(string key) { int n = 0; foreach (var f in state.saga) if (f == key) n++; return n; }
        static int NotedLike(string start) { int n = 0; foreach (var f in state.saga) if (f.StartsWith(start, StringComparison.Ordinal)) n++; return n; }
        static void Note(string key) => state.saga.Add(key);

        int StepProgress(int i, SagaStep s)
        {
            switch (s.kind)
            {
                case SagaKind.Chercher: return NotedLike($"t{i}:");
                case SagaKind.Vaincre: return Noted("v" + i);
                case SagaKind.Compter: return s.count();
                default: return Noted("e" + i);
            }
        }

        /// <summary>Les objectifs d'une quête faite d'étapes.</summary>
        Objective[] Steps(params SagaStep[] steps)
        {
            var list = new Objective[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                int n = i;
                var s = steps[i];
                list[i] = new Objective { text = s.text, target = s.Target, progress = () => StepProgress(n, s), where = () => StepTarget(s), step = s };
            }
            return list;
        }

        static bool IsClient => Network.NetSession.IsClientOnly;

        /// <summary>L'étape en cours (-1 = aucune).</summary>
        int ActiveStep(out SagaStep step)
        {
            step = null;
            if (completing || introPlaying || !state.introDone || IsClient || quests == null || state.quest >= quests.Length) return -1;
            var q = quests[state.quest];
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (ObjectiveDone(q, i)) continue;
                step = q.objectives[i].step;
                return step != null ? i : -1;
            }
            return -1;
        }

        static Place Here => RealmManager.Instance != null ? RealmManager.Instance.Where : Place.Village;

        // ------------------------------------------------------------------ La mise en scène de l'étape

        string stage = "";
        float nextStage;
        readonly List<GameObject> props = new List<GameObject>();

        void ClearStage()
        {
            stage = "";
            foreach (var g in props) if (g != null) Destroy(g);
            props.Clear();
            EndFight();
        }

        void TickSaga()
        {
            if (fight != null) { TickFight(); if (fight != null) return; }
            if (Time.time < nextStage || SceneUI.Playing || Cinema.Playing) return;
            nextStage = Time.time + 0.25f;
            int i = ActiveStep(out var s);
            string key = "";
            if (s != null)
            {
                bool present = (s.place == null || s.place == Here) && (!s.night || IsNight);
                key = $"{state.quest}.{i}.{Here}.{(RealmManager.Root != null ? RealmManager.Root.GetHashCode() : 0)}.{present}";
                if (key != stage) { ClearStage(); stage = key; if (present) BuildStage(i, s); }
                return;
            }
            if (stage != "") ClearStage();
        }

        Vector2 StageSpot(Vector2 at, float room = 0.6f)
        {
            if (Here == Place.Village) return Surprises.FreeSpot(at, room);
            Vector2 p = RealmManager.AreaOrigin + at;
            return Physics2D.OverlapCircle(p + new Vector2(0f, 0.2f), room * 0.6f) == null || RealmManager.Instance == null || !RealmManager.Instance.Spot(p, 0.4f, out var free) ? p : free;
        }

        Transform StageRoot => Here == Place.Village ? transform : RealmManager.Root;

        void BuildStage(int i, SagaStep s)
        {
            switch (s.kind)
            {
                case SagaKind.Parler: case SagaKind.Apporter:
                    if (!s.temp || !PackArt.Has) break;
                    var sheet = SideQuests.Sheet(s.who);
                    if (sheet == null) break;
                    var npc = RealmNpc.Create(s.who, sheet, GuestTint(s.who), StageSpot(s.at), StageRoot, 0.5f);
                    npc.hint = () => $"Parler à {s.who}";
                    npc.talk = () => Speak(i, s);
                    npc.alert = () => true;
                    props.Add(npc.gameObject);
                    Sparkles.Burst((Vector2)npc.transform.position + new Vector2(0f, 0.6f), new[] { Color.white, new Color(0.7f, 0.85f, 1f) }, 14, 2.5f, 0.8f, -1f);
                    break;
                case SagaKind.Chercher:
                    for (int k = 0; k < s.spots.Length; k++)
                    {
                        if (Noted($"t{i}:{k}") > 0) continue;
                        int n = k;
                        var sr = VillageGame.Instance.CreateSprite("Indice", s.icon != null ? s.icon() : MapArt.Icon("quete"), StageSpot(s.spots[k], 0.4f), StageRoot, 2, lit: false);
                        sr.gameObject.AddComponent<SagaGlint>();
                        P.Prop(sr.gameObject, _ => s.hint, p => Pick(i, n, s, sr.gameObject), 0.8f);
                        props.Add(sr.gameObject);
                    }
                    break;
                case SagaKind.Combat:
                    var mark = VillageGame.Instance.CreateSprite("Combat de l'histoire", CombatFx.Mark(), StageSpot(s.at), StageRoot, 5, lit: false);
                    mark.transform.localScale = Vector3.one * 1.7f;
                    mark.gameObject.AddComponent<SagaGlint>().color = new Color(1f, 0.4f, 0.45f);
                    P.Prop(mark.gameObject, _ => fight != null || SceneUI.Playing ? null : s.hint, p =>
                    {
                        if (fight != null || SceneUI.Playing) return false;
                        Vector2 at = mark.transform.position;
                        Cinema.Play(s.cine, () => Play(s.lines, null, _ => StartFight(i, s, at)));
                        return true;
                    }, 1f);
                    props.Add(mark.gameObject);
                    break;
            }
        }

        bool Pick(int i, int n, SagaStep s, GameObject go)
        {
            if (Noted($"t{i}:{n}") > 0 || SceneUI.Playing) return false;
            int rank = NotedLike($"t{i}:");
            Note($"t{i}:{n}");
            AudioManager.Play(Sfx.Pickup);
            Sparkles.Burst(go.transform.position + new Vector3(0f, 0.4f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 16, 3.5f, 0.7f);
            props.Remove(go);
            Destroy(go);
            if (s.found != null && rank < s.found.Length && s.found[rank] != null)
            {
                if (s.found[rank].IndexOf('|') > 0) Play(new[] { s.found[rank] }, null, _ => Recheck());
                else P.Say("Indice", s.found[rank], 6f);
            }
            if (rank + 1 >= s.spots.Length && s.after == null && s.cineAfter != null) { Cinema.Play(s.cineAfter, Recheck); return true; }
            if (rank + 1 >= s.spots.Length && s.after == null && s.found != null && i == quests[state.quest].objectives.Length - 1)
            {
                nextCheck = Time.time + 5f; // le temps de lire le dernier indice avant la récompense
                return true;
            }
            if (rank + 1 >= s.spots.Length && s.after != null) Play(s.after, null, _ => Cinema.Play(s.cineAfter, Recheck));
            Recheck();
            return true;
        }

        // ------------------------------------------------------------------ Parler

        /// <summary>Le personnage (déjà installé dans un monde) a quelque chose à dire pour l'histoire. Vrai = il l'a dit.</summary>
        public static bool SagaTalk(string id)
        {
            if (Instance == null || SceneUI.Playing) return false;
            int i = Instance.ActiveStep(out var s);
            if (s == null || s.temp || s.who != id || (s.kind != SagaKind.Parler && s.kind != SagaKind.Apporter) || (s.night && !IsNight)) return false;
            if (id == "yoru") P.S.ferrymanMet = true;
            Instance.Speak(i, s);
            return true;
        }

        /// <summary>Faut-il afficher le « ! » au-dessus de ce personnage pour l'histoire ?</summary>
        public static bool SagaWants(string id)
        {
            if (Instance == null) return false;
            Instance.ActiveStep(out var s);
            return s != null && !s.temp && s.who == id && (s.kind == SagaKind.Parler || s.kind == SagaKind.Apporter) && (!s.night || IsNight);
        }

        void Speak(int i, SagaStep s)
        {
            int quest = state.quest;
            if (s.kind == SagaKind.Apporter)
            {
                string missing = P.Inv.MissingText(s.cost);
                if (!string.IsNullOrEmpty(missing))
                {
                    P.Say(FullName(s.who), $"Il faut apporter : {StoryWorld.CostText(s.cost)}.\nIl manque : {missing}.", 6f);
                    return;
                }
            }
            Cinema.Play(s.cine, () => Play(s.lines, s.choices, c =>
            {
                void End()
                {
                    if (state.quest != quest || Noted("e" + i) > 0) return;
                    if (s.kind == SagaKind.Apporter && !P.Inv.Pay(s.cost)) return;
                    Note("e" + i);
                    AudioManager.Play(Sfx.Spirit);
                    Cinema.Play(s.cineAfter, Recheck);
                }
                if (s.replies != null && c >= 0 && c < s.replies.Length) Play(new[] { s.replies[c] }, null, _ => End());
                else End();
            }));
        }

        static Sprite note;
        /// <summary>Une note de musique, pour la chanson d'Umi.</summary>
        static Sprite MusicNote()
        {
            if (note != null) return note;
            var c = new PixelCanvas(16, 16);
            c.Ellipse(5f, 4f, 3f, 2.4f, PixelCanvas.Hex("ffd870")).Rect(7, 4, 2, 10, PixelCanvas.Hex("ffd870")).Rect(9, 11, 4, 3, PixelCanvas.Hex("ffb04a")).Rect(4, 4, 2, 1, PixelCanvas.Hex("ffffff"));
            return note = c.Outline(PixelCanvas.Hex("2b1d2a")).ToSprite("Note", new Vector2(0.5f, 0f));
        }

        static string FullName(string who) => who == "genzo" ? "Genzo" : SideQuests.NameOf(who) ?? who;

        /// <summary>Joue des répliques « Qui|texte ».</summary>
        static void Play(string[] lines, string[] choices, Action<int> done)
        {
            if (lines == null || lines.Length == 0) { done?.Invoke(0); return; }
            string me = Player != null ? Player.GetComponent<CharacterVisual>()?.Current.name : null;
            if (string.IsNullOrWhiteSpace(me)) me = "Toi";
            var list = new List<SceneUI.Line>();
            foreach (var l in lines)
            {
                int cut = l.IndexOf('|');
                string who = cut > 0 ? l.Substring(0, cut) : "";
                list.Add(new SceneUI.Line(who == "Toi" ? me : who, l.Substring(cut + 1).Replace("{nom}", me)));
            }
            SceneUI.Play(list, choices, done);
        }

        // ------------------------------------------------------------------ Combattre

        class Fight
        {
            public int index, wave, quest;
            public SagaStep step;
            public Vector2 at;
            public float next;
            public Place place;
            public readonly List<RealmCreature> foes = new List<RealmCreature>();
        }
        Fight fight;

        void StartFight(int i, SagaStep s, Vector2 at)
        {
            if (fight != null || ActiveStep(out var now) != i || now != s) return;
            foreach (var g in props) if (g != null) Destroy(g);
            props.Clear();
            fight = new Fight { index = i, step = s, at = at, next = Time.time + 0.8f, place = Here, quest = state.quest };
            if (s.allies != null) for (int k = 0; k < s.allies.Length; k++) SagaAlly.Call(s.allies[k], StageSpotNear(at, 2.2f), k, StageRoot);
            AudioManager.Play(Sfx.Drum);
        }

        /// <summary>Un endroit libre autour d'un point du monde.</summary>
        static Vector2 StageSpotNear(Vector2 at, float far)
        {
            Vector2 p = at + UnityEngine.Random.insideUnitCircle.normalized * far;
            if (Here == Place.Village) return Surprises.FreeSpot(p, 0.5f);
            return RealmManager.Instance != null && RealmManager.Instance.Spot(p, 0.5f, out var free) ? free : at;
        }

        void EndFight()
        {
            SagaAlly.DismissAll();
            if (fight == null) return;
            foreach (var f in fight.foes) if (f != null && f.hp > 0) Destroy(f.gameObject);
            fight = null;
        }

        void TickFight()
        {
            var f = fight;
            // On a quitté le monde (ou chargé une autre partie) : le combat recommencera du début
            if (f.place != Here || f.quest != state.quest || Player == null) { ClearStage(); return; }
            if (VillageGame.UIBlocking) { f.next += Time.deltaTime; return; }
            foreach (var c in f.foes) if (c != null && c.IsEnemy) { f.next = Time.time + 1.2f; return; }
            if (Time.time < f.next) return;
            if (f.wave >= f.step.waves.Length)
            {
                int i = f.index, quest = f.quest;
                fight = null;
                SagaAlly.DismissAll();
                Skills.AddXp(15);
                var after = f.step;
                Play(after.after, null, _ =>
                {
                    if (state.quest != quest || Noted("e" + i) > 0) return;
                    Note("e" + i);
                    AudioManager.Play(Sfx.Spirit);
                    Cinema.Play(after.cineAfter, Recheck);
                });
                stage = "";
                nextStage = Time.time + 1f;
                return;
            }
            f.foes.Clear();
            foreach (var word in f.step.waves[f.wave].Split(' '))
            {
                bool duel = word[0] == '!';
                var info = CreatureDatabase.Get(duel ? word.Substring(1) : word);
                if (info == null) continue;
                Vector2 at = StageSpotNear(f.at, duel ? 2f : 5f);
                Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 16, 4f, 0.6f);
                var c = RealmCreature.Spawn(info, duel ? CreatureMode.Boss : CreatureMode.Hostile, at, StageRoot, f.step.power, Mathf.Sqrt(f.step.power));
                c.sight = 40f;
                f.foes.Add(c);
            }
            f.wave++;
            if (f.step.waves.Length > 1) P.Toast($"Vague {f.wave}/{f.step.waves.Length} !", 2.5f);
            AudioManager.Play(Sfx.Drum);
            f.next = Time.time + 1.2f;
        }

        void OnSagaKill(RealmCreature c)
        {
            int i = ActiveStep(out var s);
            if (s == null || s.kind != SagaKind.Vaincre) return;
            string world = RealmManager.WorldName;
            if (s.target != null && s.target != c.info.id && s.target != world) return;
            Note("v" + i);
            Recheck();
        }

        // ------------------------------------------------------------------ Où aller

        Vector2? StepTarget(SagaStep s)
        {
            Place? need = s.place ?? (s.who != null && !s.temp ? SideQuests.PlaceOf(s.who) : null);
            if (need == null) return null;
            if (need == Here)
            {
                Vector2? best = null;
                float bestD = float.MaxValue;
                Vector2 me = Player != null ? (Vector2)Player.transform.position : Vector2.zero;
                foreach (var g in props)
                {
                    if (g == null) continue;
                    float d = Vector2.Distance(me, g.transform.position);
                    if (d < bestD) { bestD = d; best = g.transform.position; }
                }
                if (best.HasValue) return best;
                if (fight != null) return fight.at;
                if (s.who == "genzo") return StoryWorld.GenzoSpot;
                if (s.who != null && !s.temp) return SideQuests.SpotOf(s.who);
                return s.at == Vector2.zero ? (Vector2?)null : Here == Place.Village ? s.at : RealmManager.AreaOrigin + s.at;
            }
            if (Here == Place.Village) return SiteSpot(StoryWorld.SiteTransporter);
            if (Here == Place.Hub) return RealmManager.AreaOrigin + RealmManager.GateOf(need.Value);
            return RealmManager.BackAt;
        }

        // ------------------------------------------------------------------ La faille et la fin

        /// <summary>Le portail de la faille est ouvert (dernière bataille, puis revanche).</summary>
        public static bool RiftOpen => state.quest > QRift || (state.quest == QRift && Instance != null && Instance.ObjectiveDoneSafe(0));
        bool ObjectiveDoneSafe(int i) => quests != null && state.quest < quests.Length && ObjectiveDone(quests[state.quest], i);

        /// <summary>Contre Orochi, tu n'es pas seul.</summary>
        public void RiftAllies()
        {
            if (Player == null) return;
            var names = new[] { "Akari", "Kuro", "Sora", "Botan" };
            for (int k = 0; k < names.Length; k++) SagaAlly.Call(names[k], StageSpotNear(Player.transform.position, 1.6f), k, RealmManager.Root);
        }

        IEnumerator Epilogue()
        {
            yield return new WaitForSeconds(7.6f);
            while (VillageGame.UIBlocking || Here != Place.Village) yield return null;
            introPlaying = true;
            skip = false;
            VillageGame.SetBlocking(this, true);
            var overlay = BuildOverlay();
            fade.color = Color.clear;
            string me = Player.GetComponent<CharacterVisual>()?.Current.name;
            for (float t = 0f; t < 1.5f && !skip; t += Time.deltaTime) { fade.color = new Color(0.03f, 0.02f, 0.06f, t / 1.5f * 0.82f); yield return null; }
            fade.color = new Color(0.03f, 0.02f, 0.06f, 0.82f);
            foreach (var line in EndLines) { Say(line.Replace("{nom}", string.IsNullOrWhiteSpace(me) ? "un voyageur" : me)); yield return Hold(5.2f); }
            Destroy(overlay);
            VillageGame.SetBlocking(this, false);
            introPlaying = false;
            for (int i = 0; i < 14 && Player != null; i++)
            {
                Sparkles.Burst((Vector2)Player.transform.position + new Vector2(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(2f, 5f)), Sparkles.Party, 30, 6f, 1.3f, 3f);
                AudioManager.Play(Sfx.Coin);
                yield return new WaitForSeconds(0.35f);
            }
        }
    }

    /// <summary>Un objet de l'histoire : il flotte doucement et scintille, pour qu'on le voie de loin.</summary>
    public class SagaGlint : MonoBehaviour
    {
        public Color color = new Color(1f, 0.85f, 0.4f);
        Vector3 home;
        float next;

        void Start() => home = transform.position;

        void Update()
        {
            transform.position = home + new Vector3(0f, 0.12f + 0.1f * Mathf.Sin(Time.time * 3f), 0f);
            if (Time.time < next) return;
            next = Time.time + 1.1f;
            Sparkles.Burst(home + new Vector3(0f, 0.4f), new[] { color, Color.white }, 5, 1.6f, 0.8f, -1.2f);
        }
    }

    /// <summary>Un ami qui se bat à tes côtés, le temps d'un combat de l'histoire.</summary>
    public class SagaAlly : MonoBehaviour
    {
        static readonly List<SagaAlly> all = new List<SagaAlly>();
        int index;
        float nextHit, stuck;
        Color color;
        PlayerMotor motor;
        CharacterVisual visual;

        public static void Call(string name, Vector2 at, int index, Transform parent)
        {
            if (!PackArt.Has || P.Player == null) return;
            var sheet = SideQuests.Sheet(name);
            if (sheet == null) return;
            var n = RealmNpc.Create(name, sheet, Color.white, at, parent, 0f);
            n.enabled = false;
            var a = n.gameObject.AddComponent<SagaAlly>();
            a.index = index;
            a.motor = n.GetComponent<PlayerMotor>();
            a.motor.moveSpeed = 4.6f;
            a.visual = n.GetComponent<CharacterVisual>();
            a.color = Color.HSVToRGB(index * 0.17f % 1f, 0.35f, 1f);
            all.Add(a);
            SideQuests.Hide(name, true);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { a.color, Color.white }, 18, 4f, 0.8f);
        }

        public static void DismissAll()
        {
            foreach (var a in all)
            {
                if (a == null) continue;
                SideQuests.Hide(a.name, false);
                Sparkles.Burst((Vector2)a.transform.position + new Vector2(0f, 0.6f), new[] { a.color, Color.white }, 12, 3f, 0.8f, -1f);
                Destroy(a.gameObject);
            }
            all.Clear();
        }

        void Update()
        {
            if (VillageGame.UIBlocking || P.Player == null) { motor.SetMoveInput(Vector2.zero); return; }
            Vector2 pos = transform.position, me = P.Player.transform.position;
            if (Vector2.Distance(pos, me) > 14f) { transform.position = me + UnityEngine.Random.insideUnitCircle.normalized; return; }
            var near = Foes.Near(me, 11f);
            if (near.Count == 0)
            {
                Vector2 spot = me + (Vector2)(Quaternion.Euler(0f, 0f, index * 60f) * Vector2.left) * 1.8f - pos;
                motor.SetMoveInput(spot.magnitude > 0.5f ? Vector2.ClampMagnitude(spot, 1f) : Vector2.zero);
                return;
            }
            var foe = near[index % near.Count];
            float size = foe is RealmCreature rc ? rc.info.size : 1f;
            Vector2 to = Foes.At(foe) - pos;
            if (to.magnitude > 0.8f + size * 0.3f) { motor.SetMoveInput(to.normalized); return; }
            motor.SetMoveInput(to.normalized * 0.02f); // tourné vers lui, sur place
            if (Time.time < nextHit) return;
            nextHit = Time.time + 0.95f;
            visual.PlayAttack(0.25f);
            CombatFx.Slash(transform, to.normalized, 1.1f, color, index % 2 == 0 ? 1 : -1);
            foe.TakeHit(2, pos);
        }

        void OnDestroy()
        {
            all.Remove(this);
            SideQuests.Hide(name, false); // parti avec son monde : il reprend sa vie au village
        }
    }
}
