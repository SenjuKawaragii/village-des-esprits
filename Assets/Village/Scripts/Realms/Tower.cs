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
    /// <summary>
    /// La tour sans fin : cinquante étages, une seule salle par étage. On bat tout le monde, une porte s'ouvre, on monte.
    /// Un grand yokai garde chaque dixième étage, et l'escalier se souvient du dernier gardien battu.
    /// Tout en haut : la Lame de l'aurore, qu'on ne trouve nulle part ailleurs.
    /// </summary>
    public partial class RealmManager
    {
        public const int TowerFloors = 50;
        const int RoomW = 24, RoomH = 18;
        public static readonly string[] TowerParts = { "Les jardins suspendus", "Les salles de givre", "Les étages de fer", "Les salles englouties", "Le ciel en feu" };
        static readonly Color[] TowerLight = { new Color(0.85f, 0.95f, 0.8f), new Color(0.72f, 0.85f, 1f), new Color(0.72f, 0.68f, 1f), new Color(0.6f, 0.85f, 0.98f), new Color(1f, 0.72f, 0.6f) };
        static readonly string[][] TowerCrowd =
        {
            new[] { "Champidou", "Gobeflaque", "Noctille", "Kogumo" },
            new[] { "Givrelune", "Cornecristal", "Hitodama", "Cailloupin" },
            new[] { "Boulon", "Neochat", "Meduvolt", "Rongecable" },
            new[] { "Bullotin", "Voilombre", "Perlune", "Taupignon" },
            new[] { "Braselin", "Cendreluve", "Hitodama", "Scorilave" },
        };
        static readonly string[] TowerElites = { "Pinceroc", "Glaciaire", "Kabutron", "Lanterneau", "Umbrave" };
        static readonly int[] TowerBosses = { 0, 1, 6, 4, 3 };
        static readonly float[] TowerBossHp = { 1.3f, 1.5f, 1.2f, 1.6f, 2.4f };

        int towerFloor, towerWave;
        bool towerDone;
        float towerRain;

        void OpenTower()
        {
            int best = Mathf.Clamp(P.S.towerBest, 0, TowerFloors);
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < 5; i++)
            {
                int from = i * 10 + 1, part = i;
                bool open = best >= from - 1;
                entries.Add(new ShopUI.Entry
                {
                    icon = CreatureDatabase.Portrait(CreatureDatabase.Bosses[TowerBosses[i]].id),
                    label = () => open ? $"<b>Étage {from} : {TowerParts[part]}</b>\n<size=19>{(best >= from + 9 ? "<color=#a8e89a>Gardien vaincu</color>" : $"Gardien à l'étage {from + 9} : {CreatureDatabase.Bosses[TowerBosses[part]].name}")}</size>"
                        : $"<color=#a098b0>Étage {from} : ???\n<size=19>Bats d'abord le gardien de l'étage {from - 1}</size></color>",
                    onClick = () => { if (open) GoToTower(from); },
                });
            }
            entries.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.LameAurore), label = () => $"Ton record : étage {best}/{TowerFloors}\n<size=19>Un trésor tous les 5 étages, et une arme unique tout en haut</size>", onClick = () => { } });
            ShopUI.Instance?.Open("La tour sans fin", entries);
        }

        void GoToTower(int floor)
        {
            if (!Depart()) return;
            towerFloor = floor;
            towerWave = 0;
            towerDone = false;
            towerRain = Time.time + 4f;
            nextWave = Time.time + 1.6f;
            int part = Mathf.Clamp((floor - 1) / 10, 0, 4);
            area = new RealmArea("La tour sans fin", Origin, TowerArt.Room(part), RoomW, RoomH, 2f);
            Vector2 o = area.origin, start = o + new Vector2(RoomW / 2f, 2.8f);
            foreach (float x in new[] { 4f, RoomW - 4f })
                foreach (float y in new[] { 4.6f, 9f, 13.4f })
                {
                    area.Place(TowerArt.Column(part), o + new Vector2(x, y), 1.1f);
                    if (y != 9f) area.Glow(o + new Vector2(x, y + 1.6f), TowerArt.Glow(part), 3.8f);
                }
            BackPortal(o + new Vector2(4f, 2.2f));
            Discover(8);
            bool night = floor % 10 == 4 || floor % 10 == 8;
            Arrive(Place.Tower, start, TowerLight[part], night ? 0.3f : 0.8f);
            string twist = floor % 10 == 0 ? "" : night ? "\nQuelqu'un a soufflé les lanternes…" : Storm ? "\nAttention, le plafond s'émiette !" : Rest ? "\nUne salle calme. Profites-en." : "";
            if (floor % 10 == 1) P.Say($"La tour · étage {floor}", $"{TowerParts[part]}. Bats tout le monde, puis prends la porte.{(floor == 1 ? " Tous les dix étages, un gardien ; ensuite, tu pourras repartir de là. (G : abandonner)" : "")}", 6f);
            else P.Toast($"Étage {floor}/{TowerFloors}{twist}", 2.8f);
        }

        bool Storm => towerFloor % 10 == 6;
        bool Rest => towerFloor % 10 == 9;

        void TickTower()
        {
            if (area == null || towerDone || Player == null || VillageGame.UIBlocking) return;
            Vector2 me = Player.transform.position;
            if (Storm && Time.time > towerRain)
            {
                towerRain = Time.time + 1.7f;
                Danger.Circle(me, 1.1f, 0.9f, 1 + towerFloor / 20, TowerArt.Glow(towerFloor / 10), true);
                for (int i = 0; i < 2; i++) Danger.Circle(me + Random.insideUnitCircle * 5f, 1.1f, 1f + i * 0.2f, 1 + towerFloor / 20, TowerArt.Glow(towerFloor / 10), true);
            }
            if (Time.time < nextWave) return;
            if (Rest) { TowerCleared(); return; }
            if (Enemies() > 0) { nextWave = Time.time + 0.8f; return; }

            int part = Mathf.Clamp((towerFloor - 1) / 10, 0, 4), step = (towerFloor - 1) % 10;
            if (towerFloor % 10 == 0)
            {
                if (towerWave > 0) return; // le gardien vaincu appelle lui-même TowerCleared
                towerWave = 1;
                boss = SpawnBoss(TowerBosses[part], area.origin + new Vector2(RoomW / 2f, 12f), TowerBossHp[part], 1f + 0.12f * part);
                P.Say(boss.info.name, part == 4 ? "Le dernier escalier. Le dernier gardien. « Personne n'est jamais monté jusqu'ici. Personne n'en redescendra. »" : "« Tu veux monter ? Il faudra me passer dessus. »", 4.5f);
                return;
            }
            int waves = step < 3 ? 1 : 2;
            if (towerWave >= waves) { TowerCleared(); return; }
            towerWave++;
            float hp = 0.7f + towerFloor * 0.055f, dmg = 1f + towerFloor * 0.028f;
            if (step == 4 && towerWave == waves) // au milieu de chaque partie : un costaud
            {
                TowerSpawn(TowerElites[part], (0.9f + part * 0.12f) * 1.1f, dmg * 0.8f);
                P.Toast($"{CreatureDatabase.Get(TowerElites[part]).name} t'attendait !", 2.5f);
            }
            int n = Mathf.Min(6, 2 + step / 3 + (waves == 1 ? 1 : 0) + part / 2);
            for (int i = 0; i < n; i++) TowerSpawn(TowerCrowd[part][Random.Range(0, 4)], hp, dmg);
            nextWave = Time.time + 1f;
        }

        void TowerSpawn(string id, float hp, float dmg)
        {
            var info = CreatureDatabase.Get(id);
            if (info == null || !area.RandomSpot(Player.transform.position, 4.5f, out var at)) return;
            Sparkles.Burst(at + new Vector2(0f, 0.5f), new[] { info.color, Color.white }, 14, 4f, 0.6f);
            // les petites ont un peu plus de vie, sinon elles tombent d'un seul coup en haut de la tour
            RealmCreature.Spawn(info, CreatureMode.Hostile, at, area.root, hp * (info.hp < 8 ? 1.5f : 1f), dmg).sight = 30f;
        }

        void TowerCleared()
        {
            if (towerDone) return;
            towerDone = true;
            int f = towerFloor;
            bool first = P.S.towerBest < f;
            if (first) P.S.towerBest = f;
            AudioManager.Play(Sfx.Spirit);
            Vector2 top = area.origin + new Vector2(RoomW / 2f, 13.6f);
            Player.Inventory.AddCoins((3 + f / 2) * Arsenal.CoinFactor);
            Player.GetComponent<PlayerHealth>()?.Heal(Rest ? 99 : 2);
            if (first) Skills.AddXp(4 + f / 2);
            if (Rest) { Team.HealAll(); P.Say("Une salle calme", "Une fontaine, un banc, un silence. Tous tes cœurs reviennent, et ton équipe aussi. Au-dessus, quelque chose de lourd marche de long en large.", 5f); }
            else P.Toast($"Étage {f} terminé ! La porte s'ouvre.", 2.5f);

            if (f % 5 == 0) area.AddChest(top + new Vector2(-3.4f, 0f), p => TowerChest(f, first));
            if (f < TowerFloors) area.AddPortal(top, $"Monter à l'étage {f + 1}", new Color(1f, 0.82f, 0.4f), p => { GoToTower(f + 1); return true; });
            else
            {
                area.AddPortal(top, "Redescendre au carrefour", new Color(0.5f, 0.75f, 1f), p => { GoToHub(); return true; });
                P.Say("Tout en haut", "Il n'y a plus d'escalier. Juste le ciel, et les cinq mondes tout petits, en bas. Quelqu'un a laissé un coffre ici, il y a très longtemps. Il y a ton nom dessus.", 8f);
            }
            Sparkles.Burst(top + new Vector2(0f, 1f), new[] { new Color(1f, 0.85f, 0.45f), Color.white }, 30, 5f, 1f);
        }

        static void TowerChest(int f, bool first)
        {
            AudioManager.Play(Sfx.Pickup);
            int coins = f * 4 + 20;
            if (!first) // déjà ouvert une fois : un petit quelque chose quand même
            {
                P.Inv.AddCoins(coins / 2);
                P.Give(ItemId.AmeYokai, 1 + f / 10);
                string extra = Random.value < 0.35f ? ", et " + Upgrades.Drop() : "";
                P.Say($"Le coffre de l'étage {f}", $"+{coins / 2} pièces, +{1 + f / 10} âme(s) de yokai{extra}.", 5f);
                return;
            }
            P.Inv.AddCoins(coins);
            string text = $"+{coins} pièces, {Upgrades.Drop(f % 10 == 0 ? 2 : 1)}";
            if (f % 10 == 0)
            {
                int gems = 1 + f / 10;
                P.Give(ItemId.Diamant, gems);
                P.Give(ItemId.LingotOr, 3);
                text += $", +{gems} diamants, +3 lingots d'or";
            }
            else { P.Give(ItemId.Cristal, 2); text += ", +2 cristaux d'esprit"; }
            if (f == TowerFloors)
            {
                Arsenal.GiveWeapon(Arsenal.Unique[0], "Une lame couleur de petit matin. Elle est tiède, comme si quelqu'un venait de la poser.");
                P.Toast(text, 7f);
                return;
            }
            P.Say($"Le trésor de l'étage {f}", text + " !", 6f);
        }
    }

    /// <summary>Les salles de la tour, et l'arène.</summary>
    public static class TowerArt
    {
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // mur sombre, mur, mur clair, dalle, dalle claire, joint, motif, lueur
        static readonly string[][] Parts =
        {
            new[] { "2e4630", "4a6a44", "7a9c62", "a8a88a", "c0c09e", "84866c", "6f9a5a", "c8f08a" },
            new[] { "2a3c62", "46628e", "86a8d0", "a4bcd8", "c6dcee", "7c96b8", "e8f8ff", "8adcff" },
            new[] { "201f34", "363654", "585a84", "52547a", "686a94", "3c3e5e", "4ae8f0", "ff6ad0" },
            new[] { "123a48", "1f5a68", "3a8a90", "5c949c", "78b0b2", "427680", "b8f0e0", "5ae8e0" },
            new[] { "3a1820", "5e2a2c", "94483a", "7a5650", "946e62", "58393a", "ff8a3a", "ffb04a" },
        };
        public static Color Glow(int part) => H(Parts[Mathf.Clamp(part, 0, 4)][7]);

        public static Sprite Room(int part)
        {
            var k = Parts[part];
            Color32 wallD = H(k[0]), wall = H(k[1]), wallL = H(k[2]), tile = H(k[3]), tileL = H(k[4]), joint = H(k[5]), deco = H(k[6]), ink = H("17121c");
            const int W = 24, Height = 18;
            return RealmArt.Paint("tour" + part, W, Height, (x, y) =>
            {
                int w = W * 16, h = Height * 16, top = h - 38, side = 30, low = 24;
                if (x < side || x >= w - side || y < low || y >= top + 26) // l'épaisseur des murs
                {
                    bool edge = x == side - 1 || x == w - side || y == low - 1 || y == top + 26;
                    if (edge) return wallL;
                    return RealmArt.Rnd(x / 7, y / 5) > 0.75f ? wall : wallD;
                }
                if (y >= top) // la façade du fond : des briques, et des fenêtres qui luisent
                {
                    if (y == top) return ink;
                    int wx = (x - side) % 54 - 27, wy = y - top - 6;
                    if (Mathf.Abs(wx) < 6 && wy > 0 && wy < 15 - Mathf.Abs(wx) / 2) return Mathf.Abs(wx) < 4 && wy < 13 - Mathf.Abs(wx) / 2 && wy > 1 ? deco : ink;
                    int row = (y - top) / 5;
                    return (y - top) % 5 == 0 || (x + row % 2 * 6) % 12 == 0 ? wallD : RealmArt.Rnd(x / 12 + row * 9, row) > 0.7f ? wallL : wall;
                }
                // le grand cercle du milieu
                float dx = x - w / 2f, dy = (y - h * 0.46f) * 1.15f, d = Mathf.Sqrt(dx * dx + dy * dy);
                if (Mathf.Abs(d - 74f) < 1.6f || Mathf.Abs(d - 66f) < 0.8f) return deco;
                float turn = Mathf.Atan2(dy, dx);
                if (d < 60f && Mathf.Abs(d - 36f - 20f * Mathf.Cos(turn * (3 + part))) < 1.3f) return deco;
                int tx = x / 16, ty = y / 16;
                if (x % 16 == 0 || y % 16 == 0) return joint;
                float r = RealmArt.Rnd(tx + part * 31, ty);
                if (r > 0.93f && Mathf.Abs(x % 16 - 8 + (y % 16 - 8) / 2) < 1) return joint; // une dalle fendue
                if (part == 0 && RealmArt.Noise(x, y, 22f) > 0.66f) return RealmArt.Rnd(x, y) > 0.4f ? deco : tile; // la mousse
                return x % 16 == 1 || y % 16 == 15 ? tileL : r > 0.6f ? Color32.Lerp(tile, tileL, 0.35f) : tile;
            });
        }

        public static Sprite Column(int part) => Cached("colonne" + part, () =>
        {
            var k = Parts[part];
            var s = new SoftCanvas(24, 46, "17101a");
            string[] c = { k[0], k[1], k[2] };
            s.Shape(SoftCanvas.Box(12f, 4f, 9f, 3f, 1f), c).Shape(SoftCanvas.Box(12f, 20f, 6f, 15f, 1.6f), c, true, (x, y) => Mathf.Repeat(x, 4f) < 1f ? new[] { k[0], k[0], k[1] } : null).Shape(SoftCanvas.Box(12f, 35f, 8.4f, 2.6f, 1f), c);
            s.Shape(SoftCanvas.Ball(12f, 40f, 4f, 4f), new[] { k[6], k[7], "ffffff" });
            return s.c.ToSprite("Colonne", new Vector2(0.5f, 0.04f));
        });

        // ------------------------------------------------------------------ L'arène

        public const int ArenaW = 30, ArenaH = 24;

        /// <summary>Un grand rond de sable, une barrière, et des gradins tout autour.</summary>
        public static Sprite Arena()
        {
            Color32 sand = H("e2c48c"), sand2 = H("d4b47a"), line = H("fff4d8"), wood = H("8a5230"), woodL = H("b87a48"), woodD = H("5c3420"), red = H("c8483c"), redL = H("e87058"), cream = H("f0e0c0"), seat = H("6e4a5c"), seat2 = H("5a3a4c"), ink = H("2a1820");
            return RealmArt.Paint("arene", ArenaW, ArenaH, (x, y) =>
            {
                float dx = (x / 16f - ArenaW / 2f) / 12.2f, dy = (y / 16f - 11f) / 8.6f, d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                if (d < 0.97f)
                {
                    float ex = (x / 16f - ArenaW / 2f), ey = (y / 16f - 11f), r = Mathf.Sqrt(ex * ex + ey * ey);
                    if (Mathf.Abs(r - 2.4f) < 0.09f || (Mathf.Abs(ey) < 0.08f && r > 2.4f && d < 0.86f) || Mathf.Abs(d - 0.86f) < 0.008f) return line;
                    return RealmArt.Noise(x, y, 12f) > 0.6f ? sand2 : RealmArt.Rnd(x, y) > 0.985f ? line : sand;
                }
                if (d < 1.0f) return ink;
                if (d < 1.05f) return Mathf.Repeat(a * 24f, 2f) < 1f ? woodL : wood;
                if (d < 1.07f) return woodD;
                // une frise de tissu rouge et crème, puis les gradins
                if (d < 1.14f) return Mathf.Repeat(a * 13f, 2f) < 1f ? (d < 1.09f ? redL : red) : cream;
                return Mathf.Repeat(d * 14f, 1f) < 0.16f ? ink : Mathf.Repeat(d * 14f, 2f) < 1f ? seat : seat2;
            });
        }

        /// <summary>Une bannière de l'arène.</summary>
        public static Sprite Banner(int kind) => Cached("banniere" + kind, () =>
        {
            string[][] cols = { new[] { "8a2430", "d8483c", "ff8a68" }, new[] { "2a4a8a", "4a7ad0", "90b8f4" }, new[] { "8a6414", "e8b030", "ffe48a" }, new[] { "3a6a34", "5aa04c", "a0d880" } };
            var k = cols[kind % 4];
            var s = new SoftCanvas(22, 52, "24141c");
            s.Shape(SoftCanvas.Box(4f, 26f, 1.4f, 24f, 0.6f), new[] { "5a3a24", "8a5c38", "bc8850" }).Shape(SoftCanvas.Ball(4f, 50f, 2.2f, 2.2f), new[] { "a87818", "f0c040", "fff0a0" });
            s.Shape(SoftCanvas.Box(13f, 34f, 7.4f, 12f, 0.6f), k).Shape(SoftCanvas.Tri(6f, 23f, 13f, 15f, 20f, 23f), k);
            s.Shape(SoftCanvas.Ball(13f, 34f, 4f, 4f), new[] { "d8c8a0", "fff8e0", "ffffff" }).Shape(SoftCanvas.Ball(13f, 34f, 1.8f, 1.8f), k);
            return s.c.ToSprite("Bannière", new Vector2(0.2f, 0.02f));
        });
    }
}
