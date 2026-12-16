using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Village.Audio;
using Village.Combat;
using Village.Farming;
using Village.UI;

namespace Village.Realms
{
    public enum CreatureRole { Repos, Compagnon, Village, Equipe } // Compagnon = dans l'équipe, et dehors avec toi

    [Serializable]
    public class CapturedSave
    {
        public string id;
        public int count;
        public CreatureRole role;
        public int xp, hurt;   // expérience gagnée, et vie perdue
        public bool tired;     // épuisée au combat
        public string nick;    // son surnom
        public bool evolved;   // elle a changé de forme (voir Evolution)
    }

    /// <summary>Ce que la sauvegarde garde du monde des esprits.</summary>
    [Serializable]
    public class RealmSave
    {
        public List<CapturedSave> creatures = new List<CapturedSave>();
        public List<string> seen = new List<string>();
        /// <summary>Meilleure difficulté réussie par monde (-1 = jamais réussi).</summary>
        public List<int> best = new List<int>();
        public bool talismanGift;
        /// <summary>Les créatures de l'équipe, dans l'ordre (voir Team).</summary>
        public List<string> team = new List<string>();
        public bool teamReady;
    }

    /// <summary>
    /// Le carnet des créatures (touche C ou bouton "Carnet") :
    /// - les espèces vues et capturées ;
    /// - pour chaque espèce capturée, son rôle : au repos, dans l'équipe (voir Team),
    ///   ou au village (elle s'y promène et t'apporte un cadeau chaque matin, 6 au maximum).
    /// </summary>
    public class CreatureCollection : MonoBehaviour
    {
        public static CreatureCollection Instance { get; private set; }
        public const int MaxHelpers = 6;

        static RealmSave data = new RealmSave();
        public static RealmSave Data => data;

        RealmCreature companion;
        readonly Dictionary<string, RealmCreature> helpers = new Dictionary<string, RealmCreature>();

        void Awake() => Instance = this;

        void Start()
        {
            BuildUI();
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay;
            RealmCreature.Defeated += OnFoe;
            Yokai.Vanishing += OnYokai;
            Refresh();
        }

        void OnDestroy()
        {
            if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay;
            RealmCreature.Defeated -= OnFoe;
            Yokai.Vanishing -= OnYokai;
        }

        static void OnFoe(RealmCreature c) => Team.Learn(c.mode == CreatureMode.Boss ? 60 : 4 + 3 * (int)c.info.rarity + c.maxHp / 5);
        static void OnYokai(Yokai y, bool defeated) { if (defeated) Team.Learn(5); }

        /// <summary>Elle a grandi : ses chiffres changent tout de suite.</summary>
        public void LevelUp(CapturedSave c)
        {
            if (companion == null || companion.info.id != c.id) return;
            companion.damage = Team.Attack(c);
            Building.Sparkles.Burst((Vector2)companion.transform.position + new Vector2(0f, 0.8f), new[] { companion.info.color, Color.white, UIFactory.Gold }, 24, 4f, 0.9f, -1f);
        }

        /// <summary>Elle vient d'évoluer : elle change de forme là où elle est.</summary>
        public void Evolved(CapturedSave c)
        {
            RealmCreature there = companion != null && companion.info.id == c.id ? companion : helpers.TryGetValue(c.id, out var h) ? h : null;
            RefreshCards();
            if (there == null) return;
            there.Evolve();
            if (there == companion) companion.damage = Team.Attack(c);
            Vector2 at = (Vector2)there.transform.position + new Vector2(0f, 0.8f);
            Plus.Weapons.Wave(at, 3f, there.info.color, 0.8f);
            Building.Sparkles.Burst(at, new[] { there.info.color, Color.white, UIFactory.Gold }, 50, 6f, 1.3f, -1f);
        }

        /// <summary>Elle n'a plus de force : elle rentre, et la suivante prend sa place.</summary>
        public void Faint(CapturedSave c)
        {
            c.tired = true;
            c.role = CreatureRole.Equipe;
            AudioManager.Play(Sfx.YokaiDie);
            var next = Team.Members.Find(o => o != c && !Team.Tired(o));
            if (next != null) next.role = CreatureRole.Compagnon;
            HUD.Instance?.Toast(Team.NameOf(c) + " est épuisé et rentre se reposer." + (next != null ? " " + Team.NameOf(next) + " arrive !" : ""), 4f);
            Refresh();
        }

        // ------------------------------------------------------------------ Données

        public static void ResetAll()
        {
            data = new RealmSave { teamReady = true };
            Instance?.Refresh();
        }

        public static RealmSave Snapshot() => JsonUtility.FromJson<RealmSave>(JsonUtility.ToJson(data));

        public static void Restore(RealmSave saved)
        {
            data = saved ?? new RealmSave();
            if (data.creatures == null) data.creatures = new List<CapturedSave>();
            if (data.seen == null) data.seen = new List<string>();
            if (data.best == null) data.best = new List<int>();
            Team.Fix();
            Instance?.Refresh();
        }

        public static void MarkSeen(string id)
        {
            if (!data.seen.Contains(id)) data.seen.Add(id);
        }

        public static CapturedSave Find(string id) => data.creatures.Find(c => c.id == id);

        public static void AddCapture(string id)
        {
            MarkSeen(id);
            var c = Find(id);
            if (c == null)
            {
                c = new CapturedSave { id = id, count = 0, role = CreatureRole.Repos };
                data.creatures.Add(c);
                // Elle rejoint l'équipe s'il reste une place ; la toute première se bat tout de suite
                if (!Team.Full) Team.Join(c);
                if (Team.In(c) && Team.Out == null) c.role = CreatureRole.Compagnon;
            }
            else Team.Gain(c, 20); // la même espèce encore une fois : celle qu'on a apprend d'elle
            c.count++;
            Instance?.Refresh();
        }

        public static int Best(int world) => world < data.best.Count ? data.best[world] : -1;

        public static void SetBest(int world, int difficulty)
        {
            while (data.best.Count <= world) data.best.Add(-1);
            if (difficulty > data.best[world]) data.best[world] = difficulty;
        }

        public static int CapturedSpecies => data.creatures.Count;

        /// <summary>Envoie une créature vivre au village. Faux = il n'y a plus de place.</summary>
        public bool ToVillage(CapturedSave c)
        {
            int n = 0;
            foreach (var o in data.creatures) if (o.role == CreatureRole.Village) n++;
            if (n >= MaxHelpers) { HUD.Instance?.Toast($"Le village accueille déjà {MaxHelpers} créatures."); return false; }
            Team.Leave(c, CreatureRole.Village);
            Refresh();
            return true;
        }

        /// <summary>Change le rôle d'une espèce : Repos → Équipe → Village → Repos.</summary>
        public void CycleRole(string id)
        {
            var c = Find(id);
            if (c == null) return;
            AudioManager.Play(Sfx.Click);
            if (c.role == CreatureRole.Repos && !Team.Full) Team.Join(c);
            else if (c.role == CreatureRole.Village || !ToVillage(c)) Team.Leave(c, CreatureRole.Repos);
            Refresh();
        }

        // ------------------------------------------------------------------ Dans le monde

        /// <summary>Fait apparaître le compagnon et les aides du village selon les rôles choisis.</summary>
        public void Refresh()
        {
            RefreshCards();
            if (VillageGame.Instance == null || VillageGame.Instance.player == null) return;

            string wanted = null;
            foreach (var c in data.creatures) if (c.role == CreatureRole.Compagnon) wanted = c.id;
            if (companion != null && (wanted == null || companion.info.id != wanted)) { companion.Remove(); companion = null; }
            if (companion == null && wanted != null)
            {
                var info = CreatureDatabase.Get(wanted);
                if (info != null)
                {
                    Vector2 p = (Vector2)VillageGame.Instance.player.transform.position + new Vector2(0.9f, 0f);
                    companion = RealmCreature.Spawn(info, CreatureMode.Companion, p, transform, 1f, 1f);
                    companion.self = Find(wanted);
                    companion.damage = Team.Attack(companion.self);
                    if (companion.self.evolved) companion.Evolve();
                }
            }

            var keep = new HashSet<string>();
            foreach (var c in data.creatures) if (c.role == CreatureRole.Village) keep.Add(c.id);
            foreach (var id in new List<string>(helpers.Keys))
                if (!keep.Contains(id) || helpers[id] == null) { if (helpers[id] != null) helpers[id].Remove(); helpers.Remove(id); }
            foreach (var id in keep)
            {
                if (helpers.ContainsKey(id)) continue;
                var info = CreatureDatabase.Get(id);
                if (info == null) continue;
                Vector2 home = VillageHome() + UnityEngine.Random.insideUnitCircle * 3f;
                helpers[id] = RealmCreature.Spawn(info, CreatureMode.Helper, home, transform);
                if (Find(id).evolved) helpers[id].Evolve();
            }
        }

        static Vector2 VillageHome()
        {
            var h = VillageGame.Instance.player.GetComponent<PlayerHealth>();
            return (h != null ? h.respawnPoint : Vector2.zero) + new Vector2(3f, -3f);
        }

        void OnNewDay(int day)
        {
            var player = VillageGame.Instance != null ? VillageGame.Instance.player : null;
            Team.HealAll(); // une nuit de repos
            if (player == null || Network.NetSession.IsClientOnly) return;
            var parts = new List<string>();
            foreach (var c in data.creatures)
            {
                if (c.role != CreatureRole.Village) continue;
                var info = CreatureDatabase.Get(c.id);
                if (info == null) continue;
                if (info.giftCoins > 0) { player.Inventory.AddCoins(info.giftCoins); parts.Add($"{info.giftCoins} pièces"); }
                if (info.gift != ItemId.None && info.giftAmount > 0) { player.Inventory.Add(info.gift, info.giftAmount); parts.Add($"{info.giftAmount} {ItemDatabase.Name(info.gift)}"); }
            }
            if (parts.Count > 0) HUD.Instance?.Toast("Tes créatures t'ont apporté : " + string.Join(", ", parts), 5f);
        }

        // ------------------------------------------------------------------ Carnet (interface)

        GameObject panel;
        Text summary;
        readonly List<(CreatureInfo info, Image portrait, Text name, Text detail, Button role, Text roleText)> cards =
            new List<(CreatureInfo, Image, Text, Text, Button, Text)>();

        public bool IsOpen => panel != null && panel.activeSelf;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (IsOpen && kb.escapeKey.wasPressedThisFrame) { VillageGame.ConsumeEscape(); Close(); return; }
            if (RealmManager.Enabled && Plus.P.Started && Plus.P.Pressed("c") && (IsOpen || !VillageGame.UIBlocking) && (Building.BuildMode.Instance == null || !Building.BuildMode.Instance.HasSelection)) Toggle();
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (!VillageGame.UIBlocking) Open();
        }

        public void Open()
        {
            AudioManager.Play(Sfx.Click);
            RefreshCards();
            panel.SetActive(true);
            VillageGame.SetBlocking(this, true);
        }

        public void Close()
        {
            panel.SetActive(false);
            VillageGame.SetBlocking(this, false);
        }

        void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("Carnet des créatures", 60);
            canvas.transform.SetParent(transform, false);
            var bg = UIFactory.Panel(canvas.transform, "Carnet", UIFactory.PanelColor);
            bg.rectTransform.Stretch();
            panel = bg.gameObject;
            var t = bg.transform;

            var head = UIFactory.Label(t, "Carnet des créatures", 54);
            head.color = UIFactory.AccentColor;
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1200f, 76f));

            summary = UIFactory.Label(t, "", 22);
            summary.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(1760f, 60f));

            int i = 0, speciesCount = new List<CreatureInfo>(CreatureDatabase.Capturable()).Count;
            foreach (var info in CreatureDatabase.Capturable())
            {
                int col = i % 11, row = i / 11; // trois rangées de onze
                int inRow = Mathf.Min(11, speciesCount - row * 11);
                var card = UIFactory.Card(t, "Fiche " + info.id, new Color(1f, 1f, 1f, 0.09f));
                card.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - (inRow - 1) / 2f) * 171f, -166f - row * 300f), new Vector2(166f, 290f));

                var portrait = UIFactory.Icon(card.transform, "Portrait", CreatureDatabase.Portrait(info.id));
                portrait.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(100f, 100f));

                var name = UIFactory.Label(card.transform, "", 24);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 14;
                name.resizeTextMaxSize = 24;
                name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(162f, 32f));
                var detail = UIFactory.Label(card.transform, "", 17);
                detail.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(154f, 92f));
                detail.resizeTextForBestFit = true;
                detail.resizeTextMinSize = 11;
                detail.resizeTextMaxSize = 17;
                detail.verticalOverflow = VerticalWrapMode.Truncate;

                string id = info.id;
                var role = UIFactory.MakeButton(card.transform, "", () => CycleRole(id), 20);
                role.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(150f, 46f));
                var roleText = role.GetComponentInChildren<Text>();
                if (roleText == null) { roleText = UIFactory.Label(role.transform, "", 20); roleText.rectTransform.Stretch(6f); }

                cards.Add((info, portrait, name, detail, role, roleText));
                i++;
            }

            var close = UIFactory.MakeButton(t, "Fermer (C)", Close, 30);
            close.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(220f, 64f));
            panel.SetActive(false);
        }

        void RefreshCards()
        {
            if (summary == null) return;
            int seen = 0, total = 0;
            foreach (var c in cards)
            {
                total++;
                bool wasSeen = data.seen.Contains(c.info.id);
                var cap = Find(c.info.id);
                if (wasSeen || cap != null) seen++;
                c.portrait.color = cap != null ? Color.white : wasSeen ? new Color(0.25f, 0.25f, 0.3f) : new Color(0f, 0f, 0f, 0.85f);
                c.name.text = cap != null && cap.evolved ? Evolution.NameOf(c.info) : wasSeen || cap != null ? c.info.name : "???";
                if (cap != null) c.portrait.sprite = Evolution.PortraitOf(cap);
                else c.portrait.sprite = CreatureDatabase.Portrait(c.info.id);
                string rar = $"<color=#{CreatureDatabase.RarityHex(c.info.rarity)}>{CreatureDatabase.RarityName(c.info.rarity)}</color>";
                c.detail.text = cap != null
                    ? $"{rar} · Nv. {Team.Level(cap)} · ×{cap.count}\n{c.info.description}\n<color=#a8e89a>{GiftText(c.info)}</color>"
                    : wasSeen ? $"{rar}\nVue, pas encore capturée" : $"Vit {WorldName(c.info.world)}";
                c.role.gameObject.SetActive(cap != null);
                if (cap != null)
                {
                    c.roleText.text = cap.role == CreatureRole.Compagnon ? "★ Avec toi" : cap.role == CreatureRole.Equipe ? "Dans l'équipe" : cap.role == CreatureRole.Village ? "Au village" : "Au repos";
                    c.role.GetComponent<Image>().color = cap.role == CreatureRole.Compagnon ? new Color(0.75f, 0.45f, 0.2f) : cap.role == CreatureRole.Equipe ? new Color(0.25f, 0.45f, 0.6f) : cap.role == CreatureRole.Village ? new Color(0.25f, 0.5f, 0.35f) : UIFactory.ButtonColor;
                }
            }
            summary.text = $"{CapturedSpecies} espèce(s) capturée(s) sur {total} · {seen} rencontrée(s).  " +
                           "Clique sur le bouton d'une créature pour changer son rôle : au repos → dans l'équipe (touche K) → au village (cadeau chaque matin).";
        }

        public static string WorldName(string w) => w == "montagne" ? "à la montagne" : w == "ville" ? "à Néo-Kaze" : w == "mer" ? "au fond de la mer" : w == "mine" ? "dans la mine" : w == "volcan" ? "au volcan" : "dans le monde sauvage";

        public static string GiftText(CreatureInfo i)
        {
            if (i.giftCoins > 0) return $"Au village : {i.giftCoins} pièces/jour";
            if (i.gift != ItemId.None) return $"Au village : {i.giftAmount} {ItemDatabase.Name(i.gift)}/jour";
            return "";
        }
    }
}
