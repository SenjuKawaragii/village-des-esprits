using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Village.Audio;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Player;
using Village.Plus;
using Village.Spirits;
using Village.UI;
using Village.Villagers;

namespace Village.Building
{
    // Les constructions qui bougent ou avec lesquelles on joue : balançoire, tambour, fontaine, moulin, bornes…

    /// <summary>Une petite gerbe de morceaux colorés (confettis, poussière, étincelles).</summary>
    public class Sparkles : MonoBehaviour
    {
        struct Bit { public SpriteRenderer sr; public Vector2 v; public float spin; }
        readonly List<Bit> bits = new List<Bit>();
        float life, age, gravity;

        public static readonly Color[] Party =
        {
            new Color(0.95f, 0.36f, 0.4f), new Color(1f, 0.8f, 0.3f), new Color(0.4f, 0.68f, 1f), new Color(0.5f, 0.85f, 0.5f), new Color(1f, 0.6f, 0.78f), Color.white,
        };
        public static readonly Color[] Dust = { new Color(0.86f, 0.76f, 0.6f), new Color(0.74f, 0.62f, 0.46f), new Color(0.95f, 0.9f, 0.78f) };

        public static void Burst(Vector2 pos, Color[] colors, int count, float speed, float life = 0.7f, float gravity = 6f, float size = 0.12f, bool up = false)
        {
            if (VillageGame.Instance == null) return;
            var s = new GameObject("Étincelles").AddComponent<Sparkles>();
            s.life = life;
            s.gravity = gravity;
            for (int i = 0; i < count; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Éclat", GameArt.White(), pos + Random.insideUnitCircle * 0.25f, s.transform, 340, lit: false);
                sr.color = colors[Random.Range(0, colors.Length)];
                float k = size * Random.Range(0.7f, 1.4f) / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
                sr.transform.localScale = new Vector3(k, k, 1f);
                float a = up ? Random.Range(60f, 120f) : Random.Range(0f, 360f);
                float v = speed * Random.Range(0.45f, 1f);
                s.bits.Add(new Bit { sr = sr, v = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * v, spin = Random.Range(-400f, 400f) });
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            for (int i = 0; i < bits.Count; i++)
            {
                var b = bits[i];
                b.v += Vector2.down * gravity * Time.deltaTime;
                b.v *= 1f - 1.5f * Time.deltaTime;
                bits[i] = b;
                b.sr.transform.position += (Vector3)(b.v * Time.deltaTime);
                b.sr.transform.Rotate(0f, 0f, b.spin * Time.deltaTime);
                var c = b.sr.color; c.a = Mathf.Clamp01((life - age) / (life * 0.4f)); b.sr.color = c;
            }
        }
    }

    /// <summary>Fait défiler quelques images (carpes au vent, feu, fontaine).</summary>
    public class FrameLoop : MonoBehaviour
    {
        public System.Func<int, Sprite> frame;
        public int count = 3;
        public float fps = 5f;
        SpriteRenderer sr;
        float offset;

        void Awake() { sr = GetComponent<SpriteRenderer>(); offset = Random.value * 3f; }
        void Update() { if (frame != null) sr.sprite = frame(Mathf.FloorToInt((Time.time + offset) * fps) % count); }
    }

    /// <summary>Le grand arbre suit les saisons.</summary>
    public class SeasonTree : MonoBehaviour
    {
        int shown = -1;
        void Update()
        {
            int s = (int)LifeManager.CurrentSeason;
            if (s == shown) return;
            shown = s;
            var sprite = PackArt.Load("Decor/GrandArbre" + s);
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
        }
    }

    /// <summary>Moulin : les ailes tournent, et chaque matin il donne 2 planches.</summary>
    public class Mill : MonoBehaviour, IInteractable
    {
        Transform blades;

        void Start()
        {
            blades = VillageGame.Instance.CreateSprite("Ailes", BuildArt.MillBlades(), transform.position + new Vector3(0f, 1.9f, 0f), transform, 1).transform;
            blades.position = transform.position + new Vector3(0f, 1.9f, 0f);
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
        }

        void OnDestroy() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay; }
        void Update() { if (blades != null) blades.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Floor(Time.time * 7f) * 5f); }

        void OnNewDay(int day)
        {
            P.Give(ItemId.Planche, 2);
            P.Toast("Le moulin a scié 2 planches pendant la nuit.", 3f);
        }

        public string Hint(PlayerInteractor p) => "Moulin : +2 planches chaque matin";
        public bool Interact(PlayerInteractor p) { P.Say("Moulin", "Les ailes grincent doucement. Chaque matin, 2 planches t'attendent (dans ton sac, ou dans le coffre s'il est plein).", 5f); return true; }
    }

    /// <summary>La balançoire : on s'assoit et on se balance quelques secondes.</summary>
    public class SwingRide : MonoBehaviour, IInteractable
    {
        Transform seat;
        bool riding;
        float started, push;
        /// <summary>Le villageois qui se balance (null = personne).</summary>
        public Villager guest;
        public bool Busy => riding || guest != null;

        void Start()
        {
            seat = VillageGame.Instance.CreateSprite("Siège", BuildArt.SwingSeat(), transform.position + new Vector3(0f, 0.3f, 0f), transform, 0).transform;
            seat.position = transform.position + new Vector3(0f, 0.3f, -0.001f);
        }

        void OnDestroy() { VillageGame.SetBlocking(this, false); if (guest != null) guest.LeaveSeat(); }

        public string Hint(PlayerInteractor p) => guest != null ? $"Demander la balançoire à {guest.villagerName}" : "Se balancer";

        public bool Interact(PlayerInteractor p)
        {
            if (riding || p != P.Player) return false;
            if (guest != null)
            {
                P.Say(guest.villagerName, "« À ton tour ! Accroche-toi bien. »", 3f);
                guest.LeaveSeat();
                return true;
            }
            riding = true;
            started = Time.time;
            VillageGame.SetBlocking(this, true);
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            P.Toast("Houuu ! (une touche pour descendre)", 2.5f);
            return true;
        }

        void LateUpdate()
        {
            if (seat == null) return;
            push = Mathf.MoveTowards(push, Busy ? 1f : 0.08f, Time.deltaTime * 0.7f);
            float a = Mathf.Sin(Time.time * 2.6f) * push;
            // On voit la balançoire de face : elle monte et rapetisse un peu, puis revient vers nous
            seat.position = transform.position + new Vector3(0f, 0.3f + a * 0.3f, 0f);
            seat.localScale = new Vector3(1f - a * 0.07f, 1f - a * 0.12f, 1f);
            if (guest != null) guest.SitAt((Vector2)transform.position + new Vector2(0f, 0.32f + a * 0.3f));
            if (!riding) return;

            var p = P.Player;
            if (p == null) { riding = false; VillageGame.SetBlocking(this, false); return; }
            Vector2 at = (Vector2)transform.position + new Vector2(0f, -0.02f + 0.34f + a * 0.3f);
            SetPlayer(p, at);
            float t = Time.time - started;
            bool key = t > 0.6f && ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame));
            if (t < 9f && !key) return;

            riding = false;
            VillageGame.SetBlocking(this, false);
            SetPlayer(p, (Vector2)transform.position + new Vector2(0f, -0.35f));
            foreach (var c in GetComponents<Collider2D>()) c.enabled = true;
            var health = p.GetComponent<PlayerHealth>();
            if (P.S.swingDay != LifeManager.Day && health != null && !health.IsFull)
            {
                P.S.swingDay = LifeManager.Day;
                health.Heal(4);
                P.Toast("Ça fait du bien ! Un cœur est revenu.");
            }
        }

        static void SetPlayer(PlayerInteractor p, Vector2 at)
        {
            p.transform.position = at;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = at; rb.linearVelocity = Vector2.zero; }
        }
    }

    /// <summary>Le tambour : chaque Action est un coup. Huit coups en rythme, et les villageois dansent.</summary>
    public class TaikoDrum : MonoBehaviour, IInteractable
    {
        int combo;
        float last = -9f, squash;

        public string Hint(PlayerInteractor p) => combo > 1 ? $"Taper en rythme ({combo}/8)" : "Jouer du tambour";

        public bool Interact(PlayerInteractor p)
        {
            float gap = Time.time - last;
            combo = gap > 0.18f && gap < 1f ? combo + 1 : 1;
            last = Time.time;
            squash = 1f;
            AudioManager.Play(Sfx.Drum);
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 1.2f), Sparkles.Party, 5, 3f, 0.5f, 2f);
            if (combo < 8) return true;
            combo = 0;
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 1.4f), Sparkles.Party, 40, 7f, 1.4f, 5f);
            int n = 0;
            if (VillageManager.Instance != null)
                foreach (var v in VillageManager.Instance.Residents)
                {
                    if (v == null || Vector2.Distance(v.transform.position, transform.position) > 12f) continue;
                    var body = v.GetComponentInChildren<SpriteRenderer>();
                    if (body != null && body.GetComponent<Hop>() == null) { body.gameObject.AddComponent<Hop>(); n++; }
                }
            if (P.S.taikoDay != LifeManager.Day)
            {
                P.S.taikoDay = LifeManager.Day;
                VillageManager.Instance?.BefriendAll(1);
                P.Toast(n > 0 ? "Quel rythme ! Les villageois dansent (amitié +1 avec tous)." : "Quel rythme ! On t'entend dans tout le village (amitié +1 avec tous).", 4f);
            }
            else P.Toast("Quel rythme !");
            return true;
        }

        void Update()
        {
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);
            transform.localScale = new Vector3(1f + squash * 0.07f, 1f - squash * 0.06f, 1f);
        }
    }

    /// <summary>Un personnage sautille sur place quelques secondes.</summary>
    public class Hop : MonoBehaviour
    {
        float t, rest;
        void Awake() => rest = transform.localPosition.y;
        void LateUpdate()
        {
            t += Time.deltaTime;
            var p = transform.localPosition;
            p.y = t > 6f ? rest : rest + Mathf.Abs(Mathf.Sin(t * 8f)) * 0.3f;
            transform.localPosition = p;
            if (t > 6f) Destroy(this);
        }
    }

    /// <summary>Feu de camp : les cœurs reviennent doucement quand on reste à côté.</summary>
    public class CampfireRest : MonoBehaviour
    {
        float near;
        void Update()
        {
            var p = P.Player;
            if (p == null || Vector2.Distance(p.transform.position, transform.position + new Vector3(0f, 0.2f, 0f)) > 1.7f) { near = 0f; return; }
            near += Time.deltaTime;
            if (near < 3f) return;
            near = 0f;
            var health = p.GetComponent<PlayerHealth>();
            if (health == null || health.IsFull) return;
            health.Heal(1);
            Sparkles.Burst((Vector2)p.transform.position + new Vector2(0f, 1f), new[] { new Color(1f, 0.5f, 0.6f), new Color(1f, 0.75f, 0.5f) }, 4, 1.2f, 0.7f, -1f);
        }
    }

    /// <summary>La fontaine : une pièce, un vœu. Le premier de la journée peut se réaliser.</summary>
    public class WishFountain : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => "Lancer une pièce et faire un vœu";

        public bool Interact(PlayerInteractor p)
        {
            if (!p.Inventory.SpendCoins(1)) { P.Toast("Il te faut une pièce."); return false; }
            AudioManager.Play(Sfx.Water);
            Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 0.7f), new[] { new Color(0.66f, 0.88f, 1f), Color.white }, 14, 3.5f, 0.6f, 9f, up: true);
            if (P.S.fountainDay == LifeManager.Day) { P.Toast("Plouf ! (un seul vœu par jour peut se réaliser)"); return true; }
            P.S.fountainDay = LifeManager.Day;
            float r = Random.value;
            if (r < 0.3f) { p.Inventory.AddCoins(20); P.Say("Fontaine", "L'eau brille… et te rend 20 pièces !", 4f); }
            else if (r < 0.55f) { P.Give(ItemId.GraineLune, 2); P.Say("Fontaine", "Deux graines de lune flottent à la surface. C'est pour toi !", 4f); }
            else if (r < 0.75f) { KitsuPowers.AddXp(5, "Un vœu pour Kurama"); P.Say("Fontaine", "Ton reflet a des oreilles de renard, l'espace d'un instant…", 4f); }
            else P.Say("Fontaine", "Ton vœu descend tout au fond. Demain, peut-être ?", 4f);
            return true;
        }
    }

    /// <summary>L'arbre à vœux : on accroche un papier, un cadeau arrive le lendemain matin.</summary>
    public class WishTree : MonoBehaviour, IInteractable
    {
        static bool Ready => P.S.wishDay > 0 && P.S.wishDay < LifeManager.Day;

        public string Hint(PlayerInteractor p) => Ready ? "Regarder si ton vœu s'est réalisé" : P.S.wishDay == LifeManager.Day ? "Ton vœu se balance au vent (reviens demain)" : "Accrocher un vœu (1 papier washi)";

        public bool Interact(PlayerInteractor p)
        {
            if (Ready)
            {
                P.S.wishDay = 0;
                var gifts = new[] { (ItemId.Cristal, 1, "un cristal d'esprit"), (ItemId.Lingot, 1, "un lingot de fer"), (ItemId.Planche, 5, "5 planches"), (ItemId.Brique, 5, "5 briques"), (ItemId.FleurDeLune, 2, "2 fleurs de lune"), (ItemId.Sushi, 1, "un sushi encore frais") };
                var g = gifts[Random.Range(0, gifts.Length)];
                P.Give(g.Item1, g.Item2);
                AudioManager.Play(Sfx.Spirit);
                Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 2f), Sparkles.Party, 24, 4f, 1.1f, 4f);
                P.Say("Arbre à vœux", $"Au pied de l'arbre, quelqu'un a laissé {g.Item3}. Tu peux accrocher un nouveau vœu.", 5f);
                return true;
            }
            if (P.S.wishDay == LifeManager.Day) { P.Toast("Ton vœu est accroché. Reviens demain !"); return true; }
            if (!p.Inventory.Remove(ItemId.Papier, 1)) { P.Toast("Il te faut 1 papier washi (établi)."); return false; }
            P.S.wishDay = LifeManager.Day;
            AudioManager.Play(Sfx.Plant);
            P.Say("Arbre à vœux", "Tu noues ton vœu à une branche. Le vent le lit à voix basse… Reviens demain.", 5f);
            return true;
        }
    }

    /// <summary>BOUM ! Des confettis.</summary>
    public class ConfettiCannon : MonoBehaviour, IInteractable
    {
        float ready;
        public string Hint(PlayerInteractor p) => "Allumer le canon à confettis";
        public bool Interact(PlayerInteractor p)
        {
            if (Time.time < ready) return false;
            ready = Time.time + 1f;
            AudioManager.Play(Sfx.Drum);
            AudioManager.Play(Sfx.Pickup);
            for (int i = 0; i < 2; i++) Sparkles.Burst((Vector2)transform.position + new Vector2(0f, 1.5f), Sparkles.Party, 45, 11f, 2.2f, 5f, 0.13f, up: true);
            return true;
        }
    }

    /// <summary>La borne du renard : Kurama t'emmène d'une borne à l'autre.</summary>
    public class FoxStone : MonoBehaviour, IInteractable
    {
        public static readonly List<FoxStone> All = new List<FoxStone>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        Vector2 Front => (Vector2)transform.position + new Vector2(0f, -0.6f);

        public string Hint(PlayerInteractor p) => "Voyager avec Kurama";

        public bool Interact(PlayerInteractor p)
        {
            var fox = SpiritCompanion.Instance;
            if (fox == null || !fox.Befriended) { P.Say("Borne du renard", "Un renard est gravé dans la pierre. Il a l'air d'attendre son ami…", 4f); return true; }
            var entries = new List<ShopUI.Entry> { Line("Le sanctuaire de Kurama", fox.homePosition + new Vector2(0f, -0.6f)) };
            if (Camp.Has) entries.Add(Line("Ton campement", Camp.Front));
            foreach (var s in All)
                if (s != this && s != null && entries.Count < 18) entries.Add(Line(Where(s), s.Front));
            ShopUI.Instance?.Open(entries.Count > 1 ? "Où veux-tu aller ?" : "Pose d'autres bornes !", entries);
            return true;
        }

        string Where(FoxStone s)
        {
            string near = null;
            float best = 7f;
            foreach (var l in BigMap.Lands) if (Vector2.Distance(l.center, s.transform.position) < l.radius) near = l.name;
            if (VillageManager.Instance != null)
                foreach (var v in VillageManager.Instance.Residents)
                    if (v != null && Vector2.Distance(v.door, s.transform.position) < best) { best = Vector2.Distance(v.door, s.transform.position); near = "Près de chez " + v.villagerName; }
            Vector2 d = s.transform.position - transform.position;
            return $"{near ?? "Borne"} ({Mathf.RoundToInt(d.magnitude)} pas, {MapUI.Direction(d)})";
        }

        static ShopUI.Entry Line(string name, Vector2 to) => new ShopUI.Entry { label = () => name, onClick = () => { ShopUI.Instance?.Close(); Travel(to); } };

        static void Travel(Vector2 to)
        {
            var p = P.Player;
            if (p == null) return;
            var glow = new[] { new Color(0.5f, 0.95f, 1f), Color.white, new Color(1f, 0.7f, 0.35f) };
            Sparkles.Burst((Vector2)p.transform.position + new Vector2(0f, 0.6f), glow, 22, 4f, 0.8f, -2f);
            P.Teleport(to);
            var fox = SpiritCompanion.Instance;
            if (fox != null) fox.transform.position = to + new Vector2(-1.2f, 0f);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst(to + new Vector2(0f, 0.6f), glow, 22, 4f, 0.8f, -2f);
        }
    }

    // ====================================================================== Défis de bâtisseur

    /// <summary>De petits buts de construction, avec une récompense chacun (bouton Défis du menu Construire).</summary>
    public static class BuilderGoals
    {
        class Goal
        {
            public string name, what, reward;
            public int target;
            public System.Func<int> count;
            public System.Action give;
        }

        static IReadOnlyList<PlacedBuilding> Placed => BuildMode.Instance != null ? BuildMode.Instance.Buildings : new List<PlacedBuilding>();

        static int Count(params BuildingId[] ids)
        {
            int n = 0;
            foreach (var b in Placed) if (b != null && System.Array.IndexOf(ids, b.id) >= 0) n++;
            return n;
        }

        static int Kinds(params BuildingId[] ids)
        {
            int n = 0;
            foreach (var id in ids) if (Count(id) > 0) n++;
            return n;
        }

        static int InTab(BuildCategory cat, bool tiles)
        {
            int n = 0;
            foreach (var b in Placed) if (b != null && BuildingDatabase.Get(b.id).category == cat && (tiles || BuildArt.Group(b.id) == 0)) n++;
            return n;
        }

        static int HydrangeaColours()
        {
            int mask = 0, n = 0;
            foreach (var b in Placed) if (b != null && b.id == BuildingId.Hortensia) mask |= 1 << b.Colour;
            for (int i = 0; i < 5; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        // (les nouveaux toujours à la fin : la sauvegarde garde les numéros)
        static readonly Goal[] all =
        {
            new Goal { name = "Cantonnier", what = "poser 20 chemins ou dalles", reward = "15 pierres", target = 20, count = () => Count(BuildingId.Chemin, BuildingId.Dalles), give = () => P.Give(ItemId.Pierre, 15) },
            new Goal { name = "Au fil de l'eau", what = "10 ruisseaux et 1 passerelle", reward = "40 pièces", target = 11, count = () => Mathf.Min(10, Count(BuildingId.Ruisseau)) + Mathf.Min(1, Count(BuildingId.Passerelle)), give = () => P.Inv?.AddCoins(40) },
            new Goal { name = "Jardinier", what = "10 plantes ou arbres de l'onglet Nature", reward = "3 graines de lune", target = 10, count = () => InTab(BuildCategory.Nature, false), give = () => P.Give(ItemId.GraineLune, 3) },
            new Goal { name = "Arc-en-ciel", what = "des hortensias de 5 couleurs", reward = "60 pièces", target = 5, count = HydrangeaColours, give = () => P.Inv?.AddCoins(60) },
            new Goal { name = "Ville lumière", what = "8 lanternes, toutes sortes confondues", reward = "2 cristaux d'esprit", target = 8, count = () => Count(BuildingId.Lanterne, BuildingId.LanternePapier, BuildingId.LanternePierre, BuildingId.ArcheLampions), give = () => P.Give(ItemId.Cristal, 2) },
            new Goal { name = "Jour de fête", what = "un tambour, une balançoire, un feu de camp et un canon", reward = "4 feux d'artifice", target = 4, count = () => Kinds(BuildingId.Taiko, BuildingId.Balancoire, BuildingId.FeuDeCamp, BuildingId.Confettis), give = () => P.Give(ItemId.FeuArtifice, 4) },
            new Goal { name = "Grand voyageur", what = "3 bornes du renard", reward = "3 âmes de yokai", target = 3, count = () => Count(BuildingId.BorneRenard), give = () => P.Give(ItemId.AmeYokai, 3) },
            new Goal { name = "Village fleuri", what = "beauté du village : 60", reward = "100 pièces, et une surprise pour Kurama", target = 60, count = () => BuildingDatabase.Beauty(Placed), give = () => P.Inv?.AddCoins(100) },
            new Goal { name = "Cité des esprits", what = "beauté du village : 150", reward = "3 lingots, 3 cristaux, 200 pièces", target = 150, count = () => BuildingDatabase.Beauty(Placed), give = () => { P.Give(ItemId.Lingot, 3); P.Give(ItemId.Cristal, 3); P.Inv?.AddCoins(200); } },
        };

        public static string Summary => $"{P.S.buildGoals.Count}/{all.Length}";

        /// <summary>À chaque construction posée : un défi vient-il d'être réussi ?</summary>
        public static void Check()
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (P.S.buildGoals.Contains(i) || all[i].count() < all[i].target) continue;
                P.S.buildGoals.Add(i);
                all[i].give();
                Skills.AddXp(15);
                AudioManager.Play(Sfx.Spirit);
                if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1.2f), Sparkles.Party, 40, 7f, 1.4f, 5f);
                P.Say($"Défi réussi : {all[i].name} !", $"Récompense : {all[i].reward}.", 6f);
                return; // un seul à la fois, pour avoir le temps de le lire
            }
        }

        public static void Show()
        {
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < all.Length; i++)
            {
                var g = all[i];
                bool done = P.S.buildGoals.Contains(i);
                entries.Add(new ShopUI.Entry
                {
                    label = () => done ? $"<color=#a8e890>✔ {g.name} : {g.what}</color>" : $"{g.name} : {g.what}  ({Mathf.Min(g.count(), g.target)}/{g.target})\n<color=#ffd98a>→ {g.reward}</color>",
                    onClick = () => { },
                });
            }
            ShopUI.Instance?.Open($"Défis de bâtisseur {Summary}", entries);
        }
    }
}
