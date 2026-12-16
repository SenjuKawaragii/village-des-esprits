using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Village.Audio;
using Village.Character;
using Village.Life;
using Village.Network;
using Village.UI;

namespace Village.Plus
{
    public enum TeamGoal { Yokai, Ressources, Cultures, Poissons }

    /// <summary>
    /// Ce qui se partage en coop, en plus du monde (NetSync) : le compte de la nuit rouge, le défi d'équipe du jour,
    /// les cadeaux et les petits mots. L'hôte compte et fait suivre ; chacun reçoit sa récompense chez lui.
    /// </summary>
    public class PlusNet : MonoBehaviour
    {
        // ------------------------------------------------------------------ Le défi d'équipe

        static readonly (string text, int target)[] Goals =
        {
            ("apaiser 8 yokai", 8), ("récolter 20 arbres ou rochers", 20), ("récolter 10 cultures", 10), ("pêcher 8 poissons", 8),
        };

        static int teamDay, teamCount;

        static TeamGoal Today => (TeamGoal)(LifeManager.Day * 7 % 4);
        static int Target => Goals[(int)Today].target;

        public static string TeamText => P.S.teamDoneDay == LifeManager.Day ? "✔ Défi réussi ensemble ! Un nouveau vous attend demain."
            : $"Ensemble, {Goals[(int)Today].text} : {(teamDay == LifeManager.Day ? teamCount : 0)}/{Target}  →  60 pièces et 1 cristal d'esprit pour chacun";

        /// <summary>Le joueur d'ici a fait quelque chose d'utile à l'équipe.</summary>
        public static void Contribute(TeamGoal goal)
        {
            if (!NetSession.Active || goal != Today) return;
            if (NetSession.IsHost) AddTeam();
#if VILLAGE_NETCODE
            else NetSession.Instance.SendToHost("plus.add", w => w.WriteValueSafe((int)goal));
#endif
        }

        static void AddTeam()
        {
            if (teamDay != LifeManager.Day) { teamDay = LifeManager.Day; teamCount = 0; }
            ShowTeam(LifeManager.Day, teamCount + 1);
#if VILLAGE_NETCODE
            int day = teamDay, n = teamCount;
            NetSession.Instance.SendToGuests("plus.team", w => { w.WriteValueSafe(day); w.WriteValueSafe(n); });
#endif
        }

        static void ShowTeam(int day, int count)
        {
            teamDay = day;
            teamCount = count;
            if (P.S.teamDoneDay == day) return;
            if (count < Target) { if (count % 4 == 0) P.Toast($"Défi d'équipe : {count}/{Target}", 2f); return; }
            P.S.teamDoneDay = day;
            P.Inv?.AddCoins(60);
            P.Give(ItemId.Cristal, 1);
            Skills.AddXp(15);
            AudioManager.Play(Sfx.Spirit);
            P.Say("Défi d'équipe réussi !", $"Ensemble, vous avez réussi à {Goals[(int)Today].text}. (+60 pièces, +1 cristal pour chacun)", 6f);
        }

        // ------------------------------------------------------------------ La nuit rouge

        /// <summary>Hôte (ou solo) : un yokai de plus vaincu pendant la nuit rouge.</summary>
        public static void RedKill()
        {
            int total = RedMoon.Killed + 1;
            RedMoon.Count(total);
#if VILLAGE_NETCODE
            if (NetSession.IsHost) NetSession.Instance.SendToGuests("plus.red", w => w.WriteValueSafe(total));
#endif
        }

        // ------------------------------------------------------------------ Cadeaux et petits mots

        static string MyName
        {
            get
            {
                var v = P.Player != null ? P.Player.GetComponent<CharacterVisual>() : null;
                return v != null && !string.IsNullOrEmpty(v.Current.name) ? v.Current.name : "Un ami";
            }
        }

        public static void OpenSocial()
        {
            var entries = new List<ShopUI.Entry> { new ShopUI.Entry { label = () => VillageLife.HasMail ? "Lire le courrier des villageois" : "Courrier des villageois (vide)", onClick = () => { ShopUI.Instance.Close(); VillageLife.ReadMail(); } } };
            if (NetSync.Instance != null)
                foreach (var rp in NetSync.Instance.Remotes)
                {
                    if (rp == null) continue;
                    ulong id = rp.clientId;
                    string name = rp.PlayerName;
                    entries.Add(new ShopUI.Entry { label = () => $"Offrir ou écrire à {name}…", onClick = () => OpenFriend(id, name) });
                }
            ShopUI.Instance?.Open("Courrier et cadeaux", entries);
        }

        static readonly string[] Notes = { "Merci pour ton aide !", "Rejoins-moi sur la place !", "Attention, des yokai !", "On va pêcher ?" };

        static void OpenFriend(ulong id, string name)
        {
            var inv = P.Inv;
            var entries = new List<ShopUI.Entry>();
            void Item(string how, System.Func<int> count) => entries.Add(new ShopUI.Entry
            {
                label = () => inv.SelectedItem == ItemId.None ? $"Offrir {how} (prends un objet en main)" : $"Offrir {count()} {ItemDatabase.Name(inv.SelectedItem)}",
                onClick = () =>
                {
                    var item = inv.SelectedItem;
                    int n = count();
                    if (item == ItemId.None || n <= 0 || !inv.RemoveFromSelected(n)) { P.Toast("Prends d'abord un objet en main (touches 1 à 0)."); return; }
                    SendGift(id, item, n, 0);
                    P.Toast($"Tu offres {n} {ItemDatabase.Name(item)} à {name}.");
                },
            });
            Item("un objet", () => inv.SelectedItem == ItemId.None ? 0 : 1);
            Item("toute la pile", () => inv.SelectedItem == ItemId.None ? 0 : inv.SelectedStack.count);
            foreach (int c in new[] { 10, 50 })
                entries.Add(new ShopUI.Entry
                {
                    label = () => $"Offrir {c} pièces (tu en as {inv.Coins})",
                    onClick = () =>
                    {
                        if (!inv.SpendCoins(c)) { P.Toast("Pas assez de pièces."); return; }
                        SendGift(id, ItemId.None, 0, c);
                        P.Toast($"Tu offres {c} pièces à {name}.");
                    },
                });
            entries.Add(new ShopUI.Entry { label = () => "Écrire un mot…", onClick = () => { ShopUI.Instance.Close(); NoteWindow.Write(id, name); } });
            foreach (var note in Notes)
                entries.Add(new ShopUI.Entry { label = () => $"Mot rapide : « {note} »", onClick = () => { ShopUI.Instance.Close(); SendNote(id, note); P.Toast($"Mot envoyé à {name}."); } });
            ShopUI.Instance?.Open("Pour " + name, entries);
        }

        static string Clean(string s, int max)
        {
            s = (s ?? "").Replace("<", "").Replace(">", "").Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        static void ReceiveGift(string from, ItemId item, int count, int coins)
        {
            if (P.Inv == null) return;
            if (!System.Enum.IsDefined(typeof(ItemId), item)) return;
            count = Mathf.Clamp(count, 0, ItemDatabase.MaxStack);
            coins = Mathf.Clamp(coins, 0, 9999);
            if (item != ItemId.None && count > 0) P.Give(item, count);
            if (coins > 0) P.Inv.AddCoins(coins);
            AudioManager.Play(Sfx.Coin);
            P.Say($"Un cadeau de {Clean(from, 20)} !", coins > 0 ? $"+{coins} pièces" : $"+{count} {ItemDatabase.Name(item)}", 5f);
        }

        static void ReceiveNote(string from, string text)
        {
            AudioManager.Play(Sfx.Spirit);
            P.Say($"Un mot de {Clean(from, 20)}", $"« {Clean(text, 90)} »", 8f);
        }

#if VILLAGE_NETCODE
        static void SendGift(ulong to, ItemId item, int count, int coins) => PassGift(to, MyName, (int)item, count, coins);
        public static void SendNote(ulong to, string text) => PassNote(to, MyName, Clean(text, 90));

        /// <summary>L'hôte envoie directement ; un invité passe toujours par l'hôte.</summary>
        static void PassGift(ulong to, string from, int item, int count, int coins)
        {
            if (to == NetSession.LocalId) { ReceiveGift(from, (ItemId)item, count, coins); return; }
            ulong via = NetSession.IsHost ? to : NetSession.HostId;
            NetSession.Instance.SendTo(via, "plus.gift", w => { w.WriteValueSafe(to); w.WriteValueSafe(from); w.WriteValueSafe(item); w.WriteValueSafe(count); w.WriteValueSafe(coins); });
        }

        static void PassNote(ulong to, string from, string text)
        {
            if (to == NetSession.LocalId) { ReceiveNote(from, text); return; }
            ulong via = NetSession.IsHost ? to : NetSession.HostId;
            NetSession.Instance.SendTo(via, "plus.note", w => { w.WriteValueSafe(to); w.WriteValueSafe(from); w.WriteValueSafe(text); });
        }

        void Start()
        {
            teamDay = teamCount = 0;
            var s = NetSession.Instance;
            if (s == null) return;
            s.On("plus.add", (sender, r) =>
            {
                r.ReadValueSafe(out int goal);
                if (NetSession.IsHost && goal == (int)Today) AddTeam();
            });
            s.On("plus.team", (sender, r) =>
            {
                r.ReadValueSafe(out int day);
                r.ReadValueSafe(out int count);
                if (NetSession.IsClientOnly && day == LifeManager.Day) ShowTeam(day, count);
            });
            s.On("plus.red", (sender, r) =>
            {
                r.ReadValueSafe(out int total);
                if (NetSession.IsClientOnly) RedMoon.Count(total);
            });
            s.On("plus.gift", (sender, r) =>
            {
                r.ReadValueSafe(out ulong to);
                r.ReadValueSafe(out string from);
                r.ReadValueSafe(out int item);
                r.ReadValueSafe(out int count);
                r.ReadValueSafe(out int coins);
                if (to == NetSession.LocalId || NetSession.IsHost) PassGift(to, from, item, count, coins);
            });
            s.On("plus.note", (sender, r) =>
            {
                r.ReadValueSafe(out ulong to);
                r.ReadValueSafe(out string from);
                r.ReadValueSafe(out string text);
                if (to == NetSession.LocalId || NetSession.IsHost) PassNote(to, from, text);
            });
        }
#else
        static void SendGift(ulong to, ItemId item, int count, int coins) { }
        public static void SendNote(ulong to, string text) { }
#endif
    }

    /// <summary>Écrire un petit mot à un ami.</summary>
    public class NoteWindow : PlusWindow
    {
        static NoteWindow instance;
        void Awake() => instance = this;

        protected override Vector2 Size => new Vector2(1000f, 330f);
        protected override string Letter => null; // on tape du texte ici

        InputField field;
        ulong to;
        string friend;

        public static void Write(ulong id, string name)
        {
            if (instance == null) return;
            instance.to = id;
            instance.friend = name;
            instance.Open();
        }

        protected override void Build()
        {
            field = UIFactory.MakeInputField(panel, "Ton mot…", 30);
            field.characterLimit = 90;
            field.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(920f, 80f));
            var send = UIFactory.MakeButton(panel, "Envoyer", Send, 30);
            send.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(320f, 76f));
        }

        protected override void Refresh()
        {
            title.text = "Un mot pour " + friend;
            field.text = "";
            field.ActivateInputField();
        }

        void Send()
        {
            if (string.IsNullOrWhiteSpace(field.text)) return;
            PlusNet.SendNote(to, field.text);
            Close();
            P.Toast($"Mot envoyé à {friend}.");
        }
    }
}
