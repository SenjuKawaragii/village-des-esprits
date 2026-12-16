using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les contrats de chasse, au tableau du village : chaque jour, un ennemi hors du commun rôde dans un des mondes déjà visités.
    /// On accepte le contrat, on y va, une traînée de lumière montre le chemin. Plus on en finit, plus ils sont coriaces (et mieux payés).
    /// </summary>
    public static class Contracts
    {
        static PlusState S => P.S;

        // monde (comme dans CreatureInfo.world), endroit, bit de worldsSeen, nom
        static readonly (string world, RealmManager.Place place, int bit, string name)[] Worlds =
        {
            ("foret", RealmManager.Place.Wild, 1, "le monde sauvage"), ("montagne", RealmManager.Place.Mountain, 2, "la montagne"), ("ville", RealmManager.Place.City, 3, "Néo-Kaze"),
            ("mer", RealmManager.Place.Sea, 5, "la mer d'en bas"), ("volcan", RealmManager.Place.Volcano, 7, "le volcan"),
        };
        static readonly string[] Titles = { "sans sommeil", "aux cent cicatrices", "qui ne recule pas", "du dernier hiver", "à l'ombre trop longue", "que la nuit évite", "qui parle en dormant", "du mauvais côté" };

        /// <summary>Un nouveau jour : un nouveau contrat (un contrat accepté mais pas fini reste valable).</summary>
        static void Sync()
        {
            if (S.huntDay == LifeManager.Day || S.huntState == 1) return;
            S.huntDay = LifeManager.Day;
            S.huntState = 0;
            S.huntSeed = Random.Range(1, 1000000);
        }

        static bool Target(out CreatureInfo info, out int world, out string name)
        {
            Sync();
            info = null; world = -1; name = null;
            var seen = new List<int>();
            for (int i = 0; i < Worlds.Length; i++) if ((S.worldsSeen & (1 << Worlds[i].bit)) != 0) seen.Add(i);
            if (seen.Count == 0) return false;
            var rnd = new System.Random(S.huntSeed);
            // un contrat accepté ne change pas de monde quand on en découvre un nouveau : le monde est gardé dans la graine
            world = S.huntState == 1 && S.huntSeed >= 10000000 ? Mathf.Min(Worlds.Length - 1, S.huntSeed / 10000000 - 1) : seen[rnd.Next(seen.Count)];
            rnd = new System.Random(S.huntSeed % 10000000 + 7);
            var list = new List<CreatureInfo>();
            foreach (var c in CreatureDatabase.Capturable()) if (c.world == Worlds[world].world && c.moves.Length > 0 && c.rarity <= Rarity.TresRare) list.Add(c);
            if (list.Count == 0) return false;
            info = list[rnd.Next(list.Count)];
            name = info.name + " " + Titles[rnd.Next(Titles.Length)];
            return true;
        }

        static int Coins(CreatureInfo i) => 90 + 30 * (int)i.rarity + Mathf.Min(15, S.huntsDone) * 12;
        static string Prize(CreatureInfo i) => $"{Coins(i)} pièces, une rune{((S.huntsDone + 1) % 5 == 0 ? ", et 3 diamants (le cinquième contrat !)" : "")}";

        public static string Line
        {
            get
            {
                if (!Target(out var info, out int w, out string name)) return null;
                return S.huntState == 2 ? "✔ Contrat de chasse terminé" : $"{(S.huntState == 1 ? "Chasse en cours" : "• Contrat")} : {name}, dans {Worlds[w].name}";
            }
        }

        /// <summary>La ligne du tableau.</summary>
        public static ShopUI.Entry Entry()
        {
            if (!Target(out var info, out int w, out string name))
                return new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.Talisman), label = () => "<color=#b8a8c4>Contrats de chasse\n<size=19>Visite d'abord un autre monde (Yoru, à l'est de la place)</size></color>", onClick = () => { } };
            return new ShopUI.Entry
            {
                icon = CreatureDatabase.Portrait(info.id),
                label = () => S.huntState == 2 ? $"✔ Contrat de chasse terminé\n<size=19>Un autre t'attend demain ({S.huntsDone} en tout)</size>"
                    : $"<b>{(S.huntState == 1 ? "Chasse en cours" : "Contrat de chasse")} : {name}</b>\n<size=19>Dans {Worlds[w].name} → {Prize(info)}</size>",
                onClick = () =>
                {
                    if (S.huntState != 0) return;
                    S.huntState = 1;
                    S.huntSeed = S.huntSeed % 10000000 + (w + 1) * 10000000;
                    AudioManager.Play(Sfx.Pickup);
                    ShopUI.Instance.Close();
                    P.Say("Contrat accepté", $"{name} rôde dans {Worlds[w].name}. Quand tu y seras, suis la traînée dorée. (G : le sifflet de Yoru)", 6f);
                },
            };
        }

        /// <summary>On arrive dans un monde : la cible est là, si c'est le bon.</summary>
        public static void Arrived(RealmManager.Place place, RealmArea area)
        {
            if (S.huntState != 1 || !Target(out var info, out int w, out string name) || Worlds[w].place != place) return;
            Vector2 me = P.Player.transform.position;
            Vector2 at = default;
            bool ok = false;
            for (int i = 0; i < 6 && !ok; i++) ok = area.RandomSpot(me, 18f - i * 2f, out at);
            if (!ok) return;
            float life = 34f + 8f * (int)info.rarity + 7f * Mathf.Min(16, S.huntsDone), hurt = Mathf.Min(6f, 2f + S.huntsDone * 0.25f);
            var c = RealmCreature.Spawn(info, CreatureMode.Hostile, at, area.root, life / info.hp, hurt / info.damage);
            c.name = name;
            c.grow = 1.55f;
            c.sight = 10f;
            c.gameObject.AddComponent<HuntMark>().title = name;
            P.Toast($"Quelque chose rôde ici… Suis la traînée dorée : {name}.", 5f);
        }

        /// <summary>Une créature est vaincue : était-ce la cible ?</summary>
        public static void Defeated(RealmCreature c)
        {
            var mark = c.GetComponent<HuntMark>();
            if (mark == null || S.huntState != 1) return;
            int coins = Coins(c.info);
            S.huntState = 2;
            S.huntDay = LifeManager.Day;
            S.huntsDone++;
            P.Inv.AddCoins(coins);
            string text = $"+{coins} pièces, {Upgrades.Drop()}";
            if (S.huntsDone % 5 == 0) { P.Give(ItemId.Diamant, 3); text += ", +3 diamants"; }
            Skills.AddXp(25);
            Jobs.Gain(Job.Combat, 35);
            AudioManager.Play(Sfx.Spirit);
            CombatFx.Shake(0.2f);
            Sparkles.Burst((Vector2)c.transform.position + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 40, 6f, 1.1f);
            P.Say("Contrat rempli !", $"{mark.title}, c'est fini. {text}.\nUn nouveau contrat t'attendra demain au tableau du village.", 7f);
        }
    }

    /// <summary>La cible d'un contrat : une aura dorée, et une traînée de lumière qui part de toi vers elle.</summary>
    public class HuntMark : MonoBehaviour
    {
        public string title;
        float next;
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);

        void Update()
        {
            if (Time.time < next || P.Player == null) return;
            next = Time.time + 0.5f;
            Vector2 at = transform.position, me = P.Player.transform.position, to = at - me;
            Sparkles.Burst(at + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 1.4f)), new[] { Gold, new Color(1f, 0.5f, 0.3f) }, 2, 0.8f, 0.8f, -1.5f);
            if (to.magnitude < 5f) return;
            for (int i = 1; i <= 5; i++) // cinq points de lumière, dans la bonne direction
                Sparkles.Burst(me + new Vector2(0f, 0.4f) + to.normalized * (0.6f + i * 0.55f), new[] { Gold }, 1, 0.15f, 0.45f + i * 0.05f);
        }
    }
}
