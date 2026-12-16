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
using Village.UI;

namespace Village.Realms
{
    /// <summary>Un dresseur de l'arène, et les créatures qu'il envoie, une par une.</summary>
    public class Trainer
    {
        public string name, title, sheet, before, after;
        public Color tint = Color.white;
        public string[] team;
        public int evolved; // combien de ses dernières créatures ont évolué
    }

    /// <summary>
    /// L'arène : dix dresseurs, du débutant à la championne. Ils envoient leurs créatures une par une ;
    /// de ton côté, ta créature se bat avec toi (et tape deux fois plus fort ici). Si toute ton équipe est épuisée, c'est perdu.
    /// Chaque dresseur battu peut être redéfié une fois par jour.
    /// </summary>
    public partial class RealmManager
    {
        public static readonly Trainer[] Trainers =
        {
            new Trainer { name = "Pico", title = "débutant", sheet = "Boy", team = new[] { "Boulotte", "Champidou" }, before = "« C'est mon premier combat ! Enfin, le tien aussi, peut-être ? »", after = "« Boulotte a roulé dans le mauvais sens. Encore. »" },
            new Trainer { name = "Suzu", title = "cueilleuse", sheet = "Villager3", team = new[] { "Gobeflaque", "Noctille" }, before = "« Attention où tu marches, Gobeflaque a renversé sa flaque. »", after = "« Bon. On va sécher tout ça. »" },
            new Trainer { name = "Bunzo", title = "tailleur de pierre", sheet = "Villager5", tint = new Color(1f, 0.9f, 0.8f), team = new[] { "Cailloupin", "Corallin", "Pinceroc" }, before = "« Mon équipe est solide. Très solide. Pas très rapide. »", after = "« Même la pierre finit en sable. C'est beau, quand on y pense. »" },
            new Trainer { name = "Riku", title = "bricoleur de Néo-Kaze", sheet = "Villager6", tint = new Color(0.8f, 1f, 1f), team = new[] { "Rongecable", "Boulon", "Meduvolt" }, before = "« J'ai branché l'arène sur mon équipe. Ou l'inverse. »", after = "« Plus de batterie… »" },
            new Trainer { name = "Aoi", title = "fille du vent", sheet = "Princess", tint = new Color(0.85f, 1f, 0.95f), team = new[] { "Plumeau", "Voilombre", "Cornecristal" }, before = "« Tu sens ce courant d'air ? C'est nous. »", after = "« Le vent tourne. C'est toi qu'il suit, maintenant. »" },
            new Trainer { name = "Maître Dō", title = "vieux sage", sheet = "Monk", team = new[] { "Ondulys", "Perlune", "Gemmadon" }, evolved = 1, before = "« J'ai mille ans de patience. Et un Gemmadon qui en a deux mille. »", after = "« Hm. Je vais méditer là-dessus. Cent ans, au moins. »" },
            new Trainer { name = "Kaen", title = "enfant du volcan", sheet = "Hunter", tint = new Color(1f, 0.8f, 0.7f), team = new[] { "Braselin", "Cendreluve", "Scorilave" }, evolved = 1, before = "« Chez moi, on apprend à marcher sur la lave. Après, à marcher tout court. »", after = "« Pfff. Tu brûles plus fort que nous. »" },
            new Trainer { name = "Yozora", title = "voix de la nuit", sheet = "Monk2", tint = new Color(0.8f, 0.75f, 1f), team = new[] { "Noctille", "Lanterneau", "Umbrave" }, evolved = 1, before = "« Ferme les yeux. Non ? Comme tu veux. Ça ne changera rien. »", after = "« Même la nuit a une fin. C'est vexant. »" },
            new Trainer { name = "Général Gai", title = "maître d'acier", sheet = "Samurai", tint = new Color(1f, 0.92f, 0.75f), team = new[] { "Boulon", "Kabutron", "Glaciaire" }, evolved = 2, before = "« Garde à vous ! … Pas toi. Eux. Toi, prépare-toi à perdre. »", after = "« Repos. Tout le monde. Toi aussi, champion. »" },
            new Trainer { name = "Hinata", title = "championne de l'arène", sheet = "Woman", tint = new Color(1f, 0.9f, 0.95f), team = new[] { "Aurorelle", "Kagetsuki", "Tatsunami", "Solyphee" }, evolved = 4, before = "« Neuf combats pour arriver ici. J'ai regardé les neuf. Montre-moi le dixième. »", after = "« … Enfin. Tu ne sais pas depuis combien de temps j'attendais ça. La couronne est à toi. Elle gratte un peu. »" },
        };

        Trainer rival;
        int rivalIndex, rivalNext;
        RealmNpc rivalNpc;
        RealmCreature rivalOut;
        float rivalAt;

        /// <summary>Un combat de dresseurs est en cours.</summary>
        public static bool Duel => Instance != null && Instance.Where == Place.Arena && Instance.rival != null;

        public void GoToArena()
        {
            if (!Depart()) return;
            rival = null;
            area = new RealmArea("L'arène", Origin, TowerArt.Arena(), TowerArt.ArenaW, TowerArt.ArenaH);
            Vector2 o = area.origin, mid = o + new Vector2(TowerArt.ArenaW / 2f, 11f);
            // La barrière : un mur invisible en ellipse, ouvert nulle part
            for (int i = 0; i < 44; i++)
            {
                float a = i / 44f * Mathf.PI * 2f;
                area.Wall(new Rect(TowerArt.ArenaW / 2f + Mathf.Cos(a) * 12.7f - 1f, 11f + Mathf.Sin(a) * 9f - 0.75f, 2f, 1.5f));
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * (0.06f + i * 0.125f);
                VillageGame.Instance.CreateSprite("Bannière", TowerArt.Banner(i), mid + new Vector2(Mathf.Cos(a) * 13.2f, Mathf.Sin(a) * 9.6f), area.root, -20);
            }
            if (PackArt.Has) // le public
                for (int i = 0; i < 20; i++)
                {
                    float a = Mathf.PI * (0.02f + i * 0.0505f);
                    string[] crowd = { "Villager", "Villager2", "Villager3", "Villager4", "Villager5", "Villager6", "Woman", "Boy", "OldMan", "Monk" };
                    var s = PackArt.Instance.CharacterSheet(SideQuests.Sheet(crowd[(i * 7) % crowd.Length]))[0];
                    var sr = VillageGame.Instance.CreateSprite("Public", s, mid + new Vector2(Mathf.Cos(a) * 14f, Mathf.Sin(a) * 10.4f + 0.2f), area.root, -30);
                    sr.gameObject.AddComponent<ArenaFan>().beat = i * 0.7f;
                }
            BackPortal(mid + new Vector2(-9f, -3f));
            var desk = area.Place(TowerArt.Banner(2), mid + new Vector2(6.8f, -4.6f), 0.6f);
            P.Prop(desk.gameObject, _ => rival == null ? "Voir les combats" : null, p => { if (rival != null) return false; OpenArena(); return true; }, 1.2f);
            area.Glow(mid, new Color(1f, 0.9f, 0.7f), 12f);
            Arrive(Place.Arena, mid + new Vector2(0f, -6f), new Color(1f, 0.95f, 0.86f), 0.95f);
            Discover(9);
            P.Say("L'arène", P.S.arenaRank >= Trainers.Length ? "Le public se lève quand tu entres. Tu es le champion de l'arène !" : "Les gradins sont pleins, et tout le monde te regarde. Va voir la bannière dorée pour choisir un combat. (G : retour au carrefour)", 6f);
        }

        void ArenaToday()
        {
            if (P.S.arenaDay == LifeManager.Day) return;
            P.S.arenaDay = LifeManager.Day;
            P.S.arenaMask = 0;
        }

        void OpenArena()
        {
            ArenaToday();
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < Trainers.Length; i++)
            {
                int n = i;
                var t = Trainers[i];
                entries.Add(new ShopUI.Entry
                {
                    icon = P.S.arenaRank >= n ? SideQuests.Portrait(new Giver { sheet = t.sheet }) : null,
                    label = () => P.S.arenaRank < n ? $"<color=#a098b0>Rang {n + 1} : ???</color>"
                        : $"<b>Rang {n + 1} : {t.name}</b>, {t.title}\n<size=18>{(P.S.arenaRank == n ? "<color=#ffd98a>À battre !</color>" : (P.S.arenaMask & (1 << n)) != 0 ? "<color=#a8e89a>Battu. Revanche demain</color>" : "<color=#a8e89a>Battu</color> · revanche possible")} · {t.team.Length} créatures</size>",
                    onClick = () =>
                    {
                        if (P.S.arenaRank < n) { P.Toast($"Bats d'abord {Trainers[P.S.arenaRank].name}."); return; }
                        if (P.S.arenaRank > n && (P.S.arenaMask & (1 << n)) != 0) { P.Toast($"{t.name} se repose. Reviens demain !"); return; }
                        if (Team.Out == null) { P.Toast("Il te faut une créature à tes côtés ! Choisis-la avec Tab, ou dans ton équipe (K).", 4f); return; }
                        ShopUI.Instance.Close();
                        StartCoroutine(StartDuel(n));
                    },
                });
            }
            ShopUI.Instance?.Open($"L'arène : ton rang {Mathf.Min(P.S.arenaRank, Trainers.Length)}/{Trainers.Length}", entries);
        }

        IEnumerator StartDuel(int n)
        {
            rival = Trainers[n];
            rivalIndex = n;
            rivalNext = 0;
            rivalOut = null;
            rivalAt = float.MaxValue;
            Vector2 mid = area.origin + new Vector2(TowerArt.ArenaW / 2f, 11f);
            if (rivalNpc != null) Destroy(rivalNpc.gameObject);
            if (PackArt.Has)
            {
                rivalNpc = RealmNpc.Create(rival.name, SideQuests.Sheet(rival.sheet), rival.tint, mid + new Vector2(0f, 7.2f), area.root, 0f);
                Sparkles.Burst(mid + new Vector2(0f, 8f), new[] { Color.white, new Color(1f, 0.85f, 0.4f) }, 20, 4f, 0.7f);
            }
            AudioManager.Play(Sfx.Drum);
            P.Say($"{rival.name}, {rival.title}", rival.before, 4f);
            yield return new WaitForSeconds(3f);
            rivalAt = Time.time;
        }

        void TickArena()
        {
            if (rival == null || area == null || Player == null) return;
            if (Team.Out == null) // toute l'équipe est épuisée
            {
                P.Say("Perdu…", $"Ton équipe n'en peut plus. {rival.name} te serre la main : « Reviens quand tu veux. » (Elle se repose avec le temps, ou en dormant.)", 6f);
                AudioManager.Play(Sfx.Hurt);
                EndDuel();
                return;
            }
            if (rivalOut != null || Time.time < rivalAt) return;
            if (rivalNext >= rival.team.Length) { WinDuel(); return; }

            var info = CreatureDatabase.Get(rival.team[rivalNext]);
            bool grown = rivalNext >= rival.team.Length - rival.evolved;
            rivalNext++;
            float life = 14f + rivalIndex * 11f + rivalNext * 5f, hurt = 1f + rivalIndex * 0.34f;
            Vector2 at = area.origin + new Vector2(TowerArt.ArenaW / 2f, 15.4f);
            rivalOut = RealmCreature.Spawn(info, CreatureMode.Hostile, at, area.root, life / info.hp, hurt / info.damage);
            rivalOut.sight = 40f;
            rivalOut.rival = true;
            if (grown) rivalOut.Evolve();
            Weapons.Wave(at, 2f, info.color, 0.4f);
            Sparkles.Burst(at + new Vector2(0f, 0.6f), new[] { info.color, Color.white }, 24, 5f, 0.7f);
            AudioManager.Play(Sfx.Spirit);
            var mine = Team.Out;
            var f = Team.Factor(Team.KindOf(mine.id), Team.KindOf(info.id));
            P.Toast($"{rival.name} envoie {(grown ? Evolution.NameOf(info) : info.name)} ! ({rivalNext}/{rival.team.Length})" + (f > 1f ? $"\n{Team.NameOf(mine)} est fort contre lui." : f < 1f ? $"\nMauvais pour {Team.NameOf(mine)} : change avec Tab !" : ""), 3.5f);
        }

        /// <summary>Une créature du dresseur est vaincue.</summary>
        void ArenaDown()
        {
            rivalOut = null;
            rivalAt = Time.time + 2f;
            Player.GetComponent<PlayerHealth>()?.Heal(1);
            foreach (var fan in FindObjectsByType<ArenaFan>()) fan.Cheer(2.5f);
        }

        void WinDuel()
        {
            ArenaToday();
            int n = rivalIndex;
            var t = rival;
            bool first = P.S.arenaRank <= n;
            P.S.arenaMask |= 1 << n;
            int coins = first ? 60 + 50 * n : 20 + 18 * n;
            P.Inv.AddCoins(coins);
            string prize = $"+{coins} pièces";
            if (first)
            {
                P.S.arenaRank = n + 1;
                prize += ", " + Upgrades.Drop(n == Trainers.Length - 1 ? 4 : n % 3 == 2 ? 2 : 1);
                if (n % 3 == 2) { P.Give(ItemId.Diamant, 1 + n / 3); prize += $", +{1 + n / 3} diamant(s)"; }
                P.Give(ItemId.Talisman, 3);
                prize += ", +3 talismans";
                Skills.AddXp(20 + 10 * n);
            }
            Jobs.Gain(Job.Dressage, first ? 40 + 12 * n : 15 + 5 * n);
            Team.Learn(first ? 30 + 12 * n : 15 + 6 * n);
            foreach (var fan in FindObjectsByType<ArenaFan>()) fan.Cheer(8f);
            AudioManager.Play(Sfx.Spirit);
            for (int i = 0; i < 5; i++) Sparkles.Burst(area.origin + new Vector2(6f + i * 4.5f, 17f), new[] { new Color(1f, 0.85f, 0.4f), new Color(1f, 0.5f, 0.6f), new Color(0.5f, 0.85f, 1f) }, 20, 5f, 1.4f, 3f);
            P.Say(first && n == Trainers.Length - 1 ? "Champion de l'arène !" : $"Victoire contre {t.name} !", $"{t.after}\n({prize})", 8f);
            EndDuel();
        }

        void EndDuel()
        {
            rival = null;
            if (rivalOut != null) rivalOut.Remove();
            rivalOut = null;
        }
    }

    /// <summary>Quelqu'un dans les gradins : il se balance, et saute quand il est content.</summary>
    public class ArenaFan : MonoBehaviour
    {
        public float beat;
        float until;
        Vector3 home;
        void Start() => home = transform.position;
        public void Cheer(float seconds) => until = Time.time + seconds;
        void Update()
        {
            bool happy = Time.time < until;
            transform.position = home + new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * (happy ? 9f : 1.6f) + beat)) * (happy ? 0.35f : 0.05f), 0f);
        }
    }
}
