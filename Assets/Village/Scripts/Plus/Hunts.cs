using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Decor;
using Village.Life;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Les primes, au tableau du village (en plus du contrat des autres mondes, voir Contracts) :
    /// - un avis de recherche chaque jour : un yokai d'élite rôde dans un des huit pays. On l'accepte, on va dans ce pays,
    ///   il apparaît (une traînée dorée y mène) ; vaincu, il paie la prime. Plus on en finit, plus ils sont coriaces et payés ;
    /// - la prime de la semaine : vaincre un certain nombre de yokai d'une même sorte, n'importe où.
    /// </summary>
    public static class Bounty
    {
        static PlusState S => P.S;
        static readonly YokaiKind[] BiomeKind = { YokaiKind.Kappa, YokaiKind.Tengu, YokaiKind.Samourai, YokaiKind.Parapluie, YokaiKind.Lanterne, YokaiKind.Tengu, YokaiKind.Oni, YokaiKind.Onibi };
        static readonly string[] Titles = { "au masque fendu", "qui mange les lanternes", "des trois villages", "à la corne d'argent", "que personne n'a vu deux fois", "qui rit la nuit", "aux yeux de braise", "du vieux pont" };
        static readonly ItemId[] BiomeGift = { ItemId.Perle, ItemId.Planche, ItemId.GlaceEternelle, ItemId.FleurDeLune, ItemId.AmeYokai, ItemId.Cristal, ItemId.MineraiOr, ItemId.PierreFeu };

        static Yokai elite;

        static void Sync()
        {
            if (S.wantedDay == LifeManager.Day || S.wantedState == 1) return;
            S.wantedDay = LifeManager.Day;
            S.wantedState = 0;
            S.wantedSeed = Random.Range(1, 1000000);
        }

        static int Land => S.wantedSeed % 8;
        static YokaiKind Kind => BiomeKind[Land];
        static string Name => $"{Yokai.NameOf(Kind)} {Titles[S.wantedSeed / 8 % Titles.Length]}";
        static int Prime => 100 + 35 * Land + 15 * Mathf.Min(15, S.wantedDone);
        static string Where => BiomeMap.Names[Land].ToLower();

        public static string Line
        {
            get
            {
                Sync();
                return S.wantedState == 2 ? "✔ Avis de recherche rempli" : $"{(S.wantedState == 1 ? "Recherche en cours" : "• Avis de recherche")} : {Name}, dans {Where}";
            }
        }

        public static ShopUI.Entry Entry()
        {
            Sync();
            return new ShopUI.Entry
            {
                icon = MapArt.Icon("rumeur"),
                label = () => S.wantedState == 2 ? $"✔ Avis de recherche rempli\n<size=19>Un autre demain ({S.wantedDone} en tout)</size>"
                    : $"<b>{(S.wantedState == 1 ? "Recherche en cours" : "Avis de recherche")} : {Name}</b>\n<size=19>Vu dans {Where} → prime de {Prime} pièces, une rune, et des {ItemDatabase.Name(BiomeGift[Land]).ToLower()}</size>",
                onClick = () =>
                {
                    if (S.wantedState != 0) return;
                    S.wantedState = 1;
                    AudioManager.Play(Sfx.Pickup);
                    ShopUI.Instance?.Close();
                    P.Say("Avis de recherche", $"{Name} a été vu dans {Where}. Va dans ce pays : il se montrera, et une traînée dorée te mènera à lui.", 6f);
                },
            };
        }

        // La prime de la semaine
        static int Week => LifeManager.Day / 7;
        static YokaiKind TallyKind => (YokaiKind)Mathf.Clamp(S.tallyKind, 0, 7);
        static int Goal => TallyKind == YokaiKind.Oni ? 5 : TallyKind == YokaiKind.Samourai || TallyKind == YokaiKind.Lanterne ? 8 : 12;

        static void SyncTally()
        {
            if (S.tallyWeek == Week) return;
            S.tallyWeek = Week;
            S.tallyCount = 0;
            S.tallyKind = (Week * 5 + 3) % 8;
        }

        public static string TallyLine { get { SyncTally(); return $"Prime de la semaine : {Mathf.Min(S.tallyCount, Goal)}/{Goal} {Yokai.NameOf(TallyKind).ToLower()} vaincus → 180 pièces et une rune"; } }
        public static ShopUI.Entry TallyEntry() => new ShopUI.Entry { icon = MapArt.Icon("quete"), label = () => TallyLine + (S.tallyCount >= Goal ? "  ✔" : ""), onClick = () => { } };

        /// <summary>Dans le bon pays : l'élite apparaît.</summary>
        public static void Tick()
        {
            if (S == null || P.Player == null) return;
            Sync();
            Vector2 p = P.Player.transform.position;
            if (elite != null)
            {
                if (S.wantedState != 1 || Vector2.Distance(p, elite.transform.position) > 60f) { elite.Fade(); elite = null; }
                return;
            }
            if (S.wantedState != 1 || !P.Outside || P.Busy || YokaiSpawner.Instance == null) return;
            if ((int)BiomeMap.At(p) != Land || VillageZone.Contains(p, 12f)) return;
            for (int i = 0; i < 8; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector2 at = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9f;
                if (BiomeMap.Blocked(at) || BiomeMap.Wet(at) || VillageZone.Contains(at, 4f)) continue;
                elite = YokaiSpawner.Instance.Create(Kind, at);
                elite.persistent = true; // il ne disparaît pas au lever du jour
                elite.hp = 14 + 4 * Mathf.Min(12, S.wantedDone) + 2 * Land;
                elite.contactDamage += 1 + S.wantedDone / 6;
                elite.transform.localScale *= 1.5f;
                elite.name = Name;
                elite.gameObject.AddComponent<HuntMark>().title = Name;
                elite.gameObject.AddComponent<WantedMark>();
                AudioManager.Play(Sfx.Drum);
                P.Toast($"{Name} est tout près… Suis la traînée dorée !", 4f);
                return;
            }
        }

        public static void OnVanish(Yokai y, bool defeated)
        {
            if (y == null || S == null || y.puppet) return;
            if (defeated)
            {
                SyncTally();
                if (y.kind == TallyKind && S.tallyCount < Goal && ++S.tallyCount == Goal)
                {
                    P.Inv?.AddCoins(180);
                    string rune = Upgrades.Drop();
                    Skills.AddXp(30);
                    AudioManager.Play(Sfx.Coin);
                    P.Say("Prime de la semaine !", $"{Goal} {Yokai.NameOf(TallyKind).ToLower()} vaincus : +180 pièces, {rune}.", 6f);
                }
            }
            if (y.GetComponent<WantedMark>() == null) return;
            if (y == elite) elite = null;
            if (!defeated || S.wantedState != 1) return;
            int coins = Prime;
            S.wantedState = 2;
            S.wantedDay = LifeManager.Day;
            S.wantedDone++;
            P.Inv?.AddCoins(coins);
            P.Give(BiomeGift[Land], 3);
            string text = $"+{coins} pièces, {Upgrades.Drop()}, +3 {ItemDatabase.Name(BiomeGift[Land]).ToLower()}";
            if (S.wantedDone % 5 == 0) { P.Give(ItemId.Diamant, 2); text += ", +2 diamants"; }
            Skills.AddXp(30);
            Jobs.Gain(Job.Combat, 30);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst((Vector2)y.transform.position + new Vector2(0f, 0.8f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 40, 6f, 1.1f);
            P.Say("Prime gagnée !", $"{y.name}, c'est fini. {text}.\nUn nouvel avis t'attendra demain au tableau du village.", 7f);
        }

        public static void Clear() { if (elite != null) Object.Destroy(elite.gameObject); elite = null; }
    }

    /// <summary>Marque l'élite d'un avis de recherche.</summary>
    public class WantedMark : MonoBehaviour { }

    /// <summary>Marque un yokai d'embuscade.</summary>
    public class AmbushMark : MonoBehaviour { }

    /// <summary>
    /// Les embuscades : la nuit, sur les chemins, loin du village, des yokai peuvent jaillir tout autour de toi (deux fois par nuit au plus).
    /// Les vaincre tous rapporte un butin. Si tu t'enfuis assez loin, l'embuscade est finie (les yokai restent, comme les autres).
    /// </summary>
    public static class Ambush
    {
        static readonly List<Yokai> foes = new List<Yokai>();
        static float nextTry;
        static int night = -1, count, total, beaten;
        static Vector2 center;

        static bool Night => LifeManager.Hour >= 20.5f || LifeManager.Hour < 4.5f;

        public static void Tick()
        {
            if (P.Player == null || P.S == null) return;
            Vector2 p = P.Player.transform.position;
            if (total > 0) { Watch(p); return; }
            if (Time.time < nextTry) return;
            nextTry = Time.time + 25f;
            if (!Night || !P.Outside || P.Busy || RedMoon.Active || BandRival.Current != null || YokaiSpawner.Instance == null) return;
            int id = LifeManager.Hour < 6f ? LifeManager.Day - 1 : LifeManager.Day;
            if (id != night) { night = id; count = 0; }
            if (count >= 2 || !BiomeMap.OnRoad(p, 2.5f) || VillageZone.Contains(p, 12f) || Random.value > 0.2f) return;
            Spring(p);
        }

        static YokaiKind[] Pool(Vector2 p)
        {
            switch (BiomeMap.At(p))
            {
                case Biome.Cote: case Biome.Marais: return new[] { YokaiKind.Kappa, YokaiKind.Parapluie, YokaiKind.Sanglier };
                case Biome.Cendres: case Biome.Desert: return new[] { YokaiKind.Onibi, YokaiKind.Lanterne, YokaiKind.Samourai };
                case Biome.Jungle: return new[] { YokaiKind.Tengu, YokaiKind.Sanglier, YokaiKind.Kappa };
                default: return new[] { YokaiKind.Sanglier, YokaiKind.Samourai, YokaiKind.Parapluie, YokaiKind.Tengu };
            }
        }

        static void Spring(Vector2 p)
        {
            count++;
            center = p;
            beaten = 0;
            var pool = Pool(p);
            int n = 3 + Mathf.Min(3, LifeManager.Day / 15);
            for (int i = 0; i < n; i++)
            {
                float a = (360f / n * i + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 at = p + dir * 5.5f;
                if (BiomeMap.Blocked(at) || BiomeMap.Wet(at)) at = p + dir * 3.5f;
                if (BiomeMap.Blocked(at) || BiomeMap.Wet(at)) continue;
                var y = YokaiSpawner.Instance.Create(pool[Random.Range(0, pool.Length)], at);
                y.gameObject.AddComponent<AmbushMark>();
                foes.Add(y);
                Sparkles.Burst(at + new Vector2(0f, 0.4f), Sparkles.Dust, 12, 4f, 0.5f, 3f);
            }
            total = foes.Count;
            if (total == 0) return;
            AudioManager.Play(Sfx.Drum);
            CombatFx.Shake(0.2f);
            P.Toast("Une embuscade ! Des yokai jaillissent des fourrés !", 3f);
        }

        static void Watch(Vector2 p)
        {
            foes.RemoveAll(y => y == null || !y.Alive);
            if (Vector2.Distance(p, center) > 30f)
            {
                P.Toast("Tu as semé l'embuscade.", 2f);
                End();
                return;
            }
            if (foes.Count > 0) return;
            if (beaten >= total)
            {
                int coins = 20 * total;
                P.Inv?.AddCoins(coins);
                P.Give(ItemId.AmeYokai, total);
                bool talisman = Random.value < 0.5f;
                if (talisman) P.Give(ItemId.Talisman, 1);
                Skills.AddXp(8 * total);
                KuramaUltimate.Add(20f);
                P.S.ambushesWon++;
                AudioManager.Play(Sfx.Coin);
                P.Say("Embuscade repoussée !", $"Ils ont laissé leur butin : +{coins} pièces, +{total} âmes de yokai{(talisman ? ", un talisman" : "")}.", 5f);
            }
            End();
        }

        static void End() { foes.Clear(); total = 0; beaten = 0; }

        public static void OnVanish(Yokai y, bool defeated)
        {
            if (defeated && y != null && total > 0 && y.GetComponent<AmbushMark>() != null) beaten++;
        }

        public static void Clear() { End(); count = 0; night = -1; }
    }

    /// <summary>Fait tourner les nouveautés du combat : primes, embuscades, et la jauge de Kurama (ennemis vaincus).</summary>
    public class Fights : MonoBehaviour
    {
        void Start()
        {
            Yokai.Vanishing += OnYokai;
            Realms.RealmCreature.Defeated += OnCreature;
        }

        void OnDestroy()
        {
            Yokai.Vanishing -= OnYokai;
            Realms.RealmCreature.Defeated -= OnCreature;
        }

        public static void Refresh()
        {
            KuramaUltimate.Reset();
            Bounty.Clear();
            Ambush.Clear();
        }

        void Update()
        {
            if (!P.Started || Network.NetSession.IsClientOnly) return;
            Bounty.Tick();
            Ambush.Tick();
        }

        void OnYokai(Yokai y, bool defeated)
        {
            if (Network.NetSession.IsClientOnly) return;
            Bounty.OnVanish(y, defeated);
            Ambush.OnVanish(y, defeated);
            if (defeated && y != null && P.Player != null && Vector2.Distance(y.transform.position, P.Player.transform.position) < 14f) KuramaUltimate.Add(5f);
        }

        void OnCreature(Realms.RealmCreature c)
        {
            if (c != null && P.Player != null && Vector2.Distance(c.transform.position, P.Player.transform.position) < 14f) KuramaUltimate.Add(5f);
        }
    }
}
