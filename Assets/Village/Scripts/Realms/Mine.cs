using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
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
    /// La mine : cinq étages creusés au hasard, qui changent chaque jour. Presque tout se casse.
    /// Chaque étage donne de quoi fabriquer la pioche qui ouvre le suivant :
    /// charbon et pierre, puis fer, puis or, puis diamants, et tout en bas Ōmukade, le mille-pattes géant.
    /// </summary>
    public partial class RealmManager
    {
        public const int MineFloors = 5;
        public static readonly string[] FloorNames = { "La galerie de Dosan", "Les veines rousses", "La salle dorée", "Le puits de cristal", "Le nid d'Ōmukade" };
        static readonly string[] FloorTexts = { "Pierre et charbon. Il faut bien commencer quelque part.", "Le fer affleure partout. Les murs ont un goût de clou.", "L'or brille dans le noir, même sans lampe.", "Il fait froid, et les murs chantent un peu.", "Quelque chose a creusé ici avant toi. Avec beaucoup de pattes." };
        static readonly Color[] FloorLight = { new Color(0.75f, 0.66f, 0.6f), new Color(0.78f, 0.6f, 0.54f), new Color(0.76f, 0.7f, 0.5f), new Color(0.5f, 0.64f, 0.9f), new Color(0.62f, 0.48f, 0.82f) };

        int mineFloor;
        static readonly Vector2 MineStart = new Vector2(19f, 3.4f);

        /// <summary>Combien de filons de chaque sorte par étage : charbon, fer, or, diamant, cristal.</summary>
        static readonly int[,] Veins = { { 17, 4, 0, 0, 0 }, { 10, 15, 0, 0, 2 }, { 9, 9, 11, 0, 2 }, { 7, 6, 9, 6, 3 }, { 5, 5, 8, 8, 3 } };

        /// <summary>Le portail de la mine : on choisit un étage déjà atteint.</summary>
        void OpenMine()
        {
            int deepest = Mathf.Clamp(P.S.mineDepth, 0, MineFloors - 1);
            if (deepest == 0) { GoToMine(0); return; }
            var entries = new List<ShopUI.Entry>();
            for (int i = 0; i < MineFloors; i++)
            {
                int f = i;
                entries.Add(new ShopUI.Entry
                {
                    icon = MineArt.Block(Mathf.Min(f + 1, 4), f, 15, 0),
                    label = () => f <= deepest ? $"<b>Étage {f + 1} : {FloorNames[f]}</b>\n<size=19>{FloorTexts[f]}</size>" : $"<color=#a098b0>Étage {f + 1} : ???\n<size=19>Trouve le puits de l'étage du dessus</size></color>",
                    onClick = () => { if (f <= deepest) GoToMine(f); },
                });
            }
            ShopUI.Instance?.Open("La mine", entries);
        }

        void GoToMine(int floor)
        {
            if (!Depart()) return;
            const int W = MineArt.W, H = MineArt.Height;
            mineFloor = floor;
            P.S.mineDepth = Mathf.Max(P.S.mineDepth, floor);
            area = new RealmArea("La mine", Origin, MineArt.Ground(floor), W, H, MineArt.Side);
            area.Wall(new Rect(0f, MineArt.Top, W, 1f));
            Vector2 o = area.origin, start = o + MineStart;

            // Le puits est loin, tantôt à gauche, tantôt à droite
            bool last = floor == MineFloors - 1;
            var rnd = new System.Random(P.Hash("mine" + LifeManager.Day + "_" + floor));
            var shaft = last ? new Vector2(W / 2f, 21f) : new Vector2(rnd.Next(2) == 0 ? rnd.Next(5, 12) : rnd.Next(26, 33), 21f);
            var crew = area.root.gameObject.AddComponent<MineCrew>();
            var events = area.root.gameObject.AddComponent<MineEvents>();
            events.Prepare(floor, area, MineStart, shaft, last);
            crew.Dig(floor, o, rnd, (x, y) =>
            {
                if (events.Clear(x, y)) return true;
                Vector2 c = new Vector2(x + 0.5f, y + 0.5f), a = c - MineStart - new Vector2(0f, 0.6f), b = c - shaft;
                if (a.x * a.x / (floor == 0 ? 42f : 18f) + a.y * a.y / 8f < 1f) return true;
                if (!last) return b.x * b.x / 10f + b.y * b.y / 7f < 1f;
                b = c - new Vector2(W / 2f, 17f); // la grande salle du dernier étage
                return b.x * b.x / 110f + b.y * b.y / 40f < 1f;
            }, events.Fill, Veins);

            BackPortal(start + new Vector2(-3f, -0.2f));
            if (floor == 0)
            {
                var oven = area.Place(MineArt.Furnace(), o + new Vector2(23.6f, 4.9f), 2f);
                P.Prop(oven.gameObject, _ => "Fondre des lingots", p => { Tiers.OpenFurnace(); return true; }, 1.2f);
                area.Glow(o + new Vector2(23.6f, 5.4f), new Color(1f, 0.55f, 0.25f), 4f);
            }
            var cart = area.Place(MineArt.Cart(floor < 2 ? 0 : 1), o + new Vector2(floor == 0 ? 14f : 21.6f, 4.3f), 1.7f);
            events.Dress(cart);
            foreach (var at in new[] { MineStart + new Vector2(-1.6f, 1.6f), shaft + new Vector2(last ? -6f : 1.9f, -0.6f) })
            {
                area.Place(MineArt.Lantern(), o + at, 0.4f);
                area.Glow(o + at + new Vector2(0.5f, 1.2f), new Color(1f, 0.78f, 0.42f), 4.6f);
            }
            if (last) AddAltar(3, o + shaft + new Vector2(0f, 1.2f), 7, o + new Vector2(W / 2f, 17f));
            else
            {
                int need = floor + 1;
                var sr = area.Place(MineArt.Shaft(), o + shaft, 2.4f);
                P.Prop(sr.gameObject, _ => $"Descendre à l'étage {floor + 2}", p =>
                {
                    if (Tiers.Pick < need) { P.Toast($"En bas, la roche est plus dure. Il te faut : {Tiers.PickName(need)}, ou mieux.", 4f); return false; }
                    GoToMine(floor + 1);
                    return true;
                });
            }
            if (floor == 0) SideQuests.Populate("mine", area.root, o);

            wildWorld = "mine"; maxWild = 4; maxHostile = 2 + floor; hostileZone = null;
            hostileHp = 1.2f + 0.4f * floor;
            hostileDmg = 1f + 0.2f * floor;
            Arrive(Place.Mine, start, FloorLight[floor], 0.42f);
            for (int i = 0; i < 3; i++) SpawnWild(arrival: true);
            if (Discover(6)) P.Say("La mine", "Il fait noir, ça sent la pierre mouillée, et quelqu'un sifflote. Avance contre la roche et garde le bouton d'action appuyé pour creuser. Le vieux mineur, à côté du four, a sûrement une pioche pour toi.\n(G : retour au carrefour)", 10f);
            else P.Toast($"Étage {floor + 1} : {FloorNames[floor]}", 3f);
        }
    }

    /// <summary>L'étage où l'on est : les blocs, la lampe du joueur, et les éclats qui brillent dans le noir.</summary>
    public class MineCrew : MonoBehaviour
    {
        // Ce qu'on a déjà creusé aujourd'hui (les filons reviennent le lendemain)
        static readonly HashSet<int> dug = new HashSet<int>();
        static int dugDay = -1;
        public static void Reset() => dug.Clear();

        const int W = MineArt.W, H = MineArt.Height;
        readonly MineBlock[,] blocks = new MineBlock[W, H];
        int floor;
        Vector2 origin;
        Light2D lamp;
        InputAction use, attack;
        float nextGlint;

        static bool Inside(int x, int y) => x >= MineArt.Side && x < W - MineArt.Side && y >= MineArt.Side && y < MineArt.Top;
        int Key(int x, int y) => floor * 10000 + y * 100 + x;

        /// <param name="clear">Les cases toujours vides (arrivée, puits, grande salle).</param>
        /// <param name="fill">Les cases toujours pleines (les murs d'une salle au trésor).</param>
        public void Dig(int floor, Vector2 origin, System.Random rnd, System.Func<int, int, bool> clear, System.Func<int, int, bool> fill, int[,] veins)
        {
            this.floor = floor;
            this.origin = origin;
            if (dugDay != LifeManager.Day) { dug.Clear(); dugDay = LifeManager.Day; }

            // Des grottes : du hasard, puis chaque case imite ses voisines
            var solid = new bool[W, H];
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) solid[x, y] = !Inside(x, y) || rnd.NextDouble() < 0.5;
            for (int pass = 0; pass < 4; pass++)
            {
                var next = new bool[W, H];
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                    {
                        if (!Inside(x, y)) { next[x, y] = true; continue; }
                        int n = 0;
                        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (solid[x + i, y + j]) n++;
                        next[x, y] = n >= 5;
                    }
                solid = next;
            }

            var kind = new int[W, H]; // -1 = vide
            var rock = new List<Vector2Int>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    kind[x, y] = Inside(x, y) && !clear(x, y) && (solid[x, y] || fill(x, y)) ? 0 : -1;
                    if (kind[x, y] == 0) rock.Add(new Vector2Int(x, y));
                }

            // Les filons : des petits paquets de deux à quatre blocs
            for (int k = 0; k < 5; k++)
                for (int v = 0; v < veins[floor, k] && rock.Count > 0; v++)
                {
                    var at = rock[rnd.Next(rock.Count)];
                    int size = k >= 3 ? 1 + rnd.Next(2) : 2 + rnd.Next(3);
                    for (int i = 0; i < size; i++)
                    {
                        if (Inside(at.x, at.y) && kind[at.x, at.y] == 0) kind[at.x, at.y] = k + 1;
                        int d = rnd.Next(4);
                        at += d == 0 ? Vector2Int.left : d == 1 ? Vector2Int.right : d == 2 ? Vector2Int.up : Vector2Int.down;
                    }
                }

            var folder = new GameObject("Roche").transform;
            folder.SetParent(transform, false);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (kind[x, y] < 0 || dug.Contains(Key(x, y))) continue;
                    var sr = P.Game.CreateSprite("Bloc", null, origin + new Vector2(x + 0.5f, y), folder);
                    var col = sr.gameObject.AddComponent<BoxCollider2D>();
                    col.size = Vector2.one;
                    col.offset = new Vector2(0f, 0.5f);
                    var b = sr.gameObject.AddComponent<MineBlock>();
                    b.crew = this; b.x = x; b.y = y; b.kind = kind[x, y]; b.sr = sr;
                    blocks[x, y] = b;
                }
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) Look(x, y);
        }

        bool Open(int x, int y) => Inside(x, y) && blocks[x, y] == null;

        /// <summary>L'image d'un bloc dépend de ses voisins : bord clair là où c'est ouvert.</summary>
        void Look(int x, int y)
        {
            if (!Inside(x, y) || blocks[x, y] == null) return;
            var b = blocks[x, y];
            int open = (Open(x - 1, y) ? 1 : 0) | (Open(x + 1, y) ? 2 : 0) | (Open(x, y + 1) ? 4 : 0) | (Open(x, y - 1) ? 8 : 0);
            b.sr.sprite = MineArt.Block(b.kind, floor, open, Mathf.Min(5, (int)(RealmArt.Rnd(x + floor * 50, y) * 6f)));
        }

        public void Broken(MineBlock b)
        {
            dug.Add(Key(b.x, b.y));
            blocks[b.x, b.y] = null;
            Look(b.x - 1, b.y); Look(b.x + 1, b.y); Look(b.x, b.y - 1); Look(b.x, b.y + 1);
        }

        /// <summary>Maître mineur : un bloc de simple roche, juste à côté, tombe aussi.</summary>
        public void Crumble(int x, int y)
        {
            foreach (var d in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.left, Vector2Int.down })
            {
                int i = x + d.x, j = y + d.y;
                if (!Inside(i, j) || blocks[i, j] == null || blocks[i, j].kind != 0) continue;
                var b = blocks[i, j];
                Sparkles.Burst((Vector2)b.transform.position + new Vector2(0f, 0.6f), new[] { MineBlock.Colors[0], Color.white }, 8, 4f, 0.5f, 6f);
                Broken(b);
                foreach (var c in b.GetComponents<Collider2D>()) c.enabled = false;
                Destroy(b.gameObject);
                return;
            }
        }

        void Start()
        {
            if (P.Player != null)
            {
                var go = new GameObject("Lampe de mineur");
                go.transform.SetParent(P.Player.transform, false);
                go.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                lamp = go.AddComponent<Light2D>();
                lamp.lightType = Light2D.LightType.Point;
                lamp.color = new Color(1f, 0.87f, 0.64f);
                lamp.pointLightInnerRadius = 1.4f;
                lamp.pointLightOuterRadius = 6.8f;
                lamp.intensity = 0.95f;
            }
            use = InputSystem.actions?.FindAction("Player/Interact");
            attack = InputSystem.actions?.FindAction("Player/Attack");
        }

        void OnDestroy() { if (lamp != null) Destroy(lamp.gameObject); }

        void Update()
        {
            var p = P.Player;
            if (p == null) return;
            if (lamp != null) lamp.intensity = 0.95f + 0.05f * Mathf.Sin(Time.time * 7f) * Mathf.Sin(Time.time * 3.1f);

            // Garder le bouton appuyé continue de creuser
            if (!VillageGame.UIBlocking && p.Current is MineBlock b && Time.time > MineBlock.next && Weapons.Nearest(p.transform.position, 2.2f) == null)
            {
                bool mouse = p.FingerDown || attack != null && attack.IsPressed() && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());
                if (mouse || (use != null && use.IsPressed()) || (HUD.Instance != null && HUD.Instance.ActionHeld)) { p.FaceAim(); b.Interact(p); }
            }

            if (Time.time < nextGlint) return;
            nextGlint = Time.time + 0.35f;
            for (int i = 0; i < 10; i++) // un filon précieux, pas loin, lance un éclat
            {
                int x = Mathf.FloorToInt(p.transform.position.x - origin.x) + Random.Range(-9, 10), y = Mathf.FloorToInt(p.transform.position.y - origin.y) + Random.Range(-6, 7);
                if (!Inside(x, y) || blocks[x, y] == null || blocks[x, y].kind < 3) continue;
                Sparkles.Burst(origin + new Vector2(x + Random.Range(0.2f, 0.8f), y + Random.Range(0.5f, 1.2f)), new[] { MineBlock.Colors[blocks[x, y].kind], Color.white }, 2, 0.5f, 0.7f);
                break;
            }
        }
    }

    /// <summary>Un bloc de roche ou de minerai. Il faut la bonne pioche, et quelques coups.</summary>
    public class MineBlock : MonoBehaviour, IInteractable
    {
        public MineCrew crew;
        public int x, y, kind;
        public SpriteRenderer sr;
        int hits;
        /// <summary>Le prochain coup de pioche possible.</summary>
        public static float next;

        // roche, charbon, fer, or, diamant, cristal
        static readonly string[] Names = { "la roche", "le charbon", "le fer", "l'or", "le diamant", "le cristal" };
        static readonly int[] Need = { 0, 1, 2, 3, 4, 1 };
        static readonly float[] Hard = { 3f, 3f, 4f, 5f, 6f, 4f };
        static readonly float[] Power = { 0.6f, 1f, 1.3f, 1.8f, 2.4f, 3.2f, 4.6f };
        static readonly ItemId[] Drops = { ItemId.Pierre, ItemId.Charbon, ItemId.Minerai, ItemId.MineraiOr, ItemId.Diamant, ItemId.Cristal };
        public static readonly Color[] Colors = { new Color(0.7f, 0.62f, 0.56f), new Color(0.35f, 0.33f, 0.42f), new Color(0.95f, 0.6f, 0.38f), new Color(1f, 0.82f, 0.3f), new Color(0.45f, 0.95f, 1f), new Color(0.75f, 0.6f, 1f) };

        public string Hint(PlayerInteractor p) => Tiers.Pick >= Need[kind] ? $"Creuser {Names[kind]}" : $"Trop dur : {Tiers.PickName(Need[kind])} nécessaire";

        public bool Interact(PlayerInteractor p)
        {
            if (Time.time < next) return false;
            int pick = Mathf.Clamp(Tiers.Pick, 0, 6);
            next = Time.time + (pick == 4 ? 0.2f : 0.28f); // la pioche d'or est la plus vive
            p.GetComponent<CharacterVisual>()?.PlayAttack(0.18f);
            if (pick > 0) p.GetComponent<PlayerCombat>()?.ShowHeld(ArsenalArt.PickHeld(pick - 1), p.Motor.Facing, false);
            Vector2 at = (Vector2)transform.position + new Vector2(0f, 0.6f);
            AudioManager.Play(Sfx.Stone);
            if (pick < Need[kind])
            {
                next = Time.time + 0.6f;
                Sparkles.Burst(at, new[] { Color.white }, 3, 3f, 0.25f);
                P.Toast($"Clong ! Il te faut : {Tiers.PickName(Need[kind])}, ou mieux.", 2.5f);
                return true;
            }
            hits++;
            Sparkles.Burst(at, new[] { Colors[kind], Colors[0] }, 5, 3.4f, 0.4f, 6f);
            float left = 1f - hits * Power[pick] * Jobs.PickPower / Hard[kind];
            if (left > 0.01f) { sr.color = Color.Lerp(new Color(0.62f, 0.58f, 0.62f), Color.white, left); return true; }

            Sparkles.Burst(at, new[] { Colors[kind], Color.white }, kind == 0 ? 8 : 16, 5f, 0.6f, 6f);
            int n = kind == 0 ? (Random.value < 0.4f ? 1 : 0) : kind <= 3 ? Random.Range(1, 3) : 1;
            if (kind > 0)
            {
                if (pick >= 5 && Random.value < 0.4f) n++;
                if (Random.value < 0.15f * Skills.Rank(Skill.Recolte)) n++;
                Skills.AddXp(kind >= 4 ? 4 : kind == 3 ? 2 : 1);
            }
            n = Jobs.Mined(kind, n);
            if (n > 0)
            {
                P.Give(Drops[kind], n);
                if (kind > 0) { AudioManager.Play(Sfx.Pickup); P.Toast($"+{n} {ItemDatabase.Name(Drops[kind])}", 1.6f); }
            }
            crew.Broken(this);
            MineEvents.Instance?.Dug();
            if (Jobs.Crumbles) crew.Crumble(x, y);
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            Destroy(gameObject);
            return true;
        }
    }
}
