using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Decor;
using Village.Realms;
using Village.Story;

namespace Village.Plus
{
    /// <summary>
    /// Les temples à énigmes des biomes (idée 18, voir Landmarks) : une salle de blocs à pousser sur des dalles,
    /// différente dans chaque temple (neiges, jungle, désert, cendres), de plus en plus difficile.
    /// Quand toutes les dalles sont couvertes, le sceau du fond s'ouvre ; le coffre ne se donne qu'une fois (templesDone).
    /// Si l'on est coincé : le levier de l'entrée, ou pousser plusieurs fois un bloc qui ne bouge pas, remet tout en place.
    /// Chaque salle a été vérifiée avec un petit solveur (la plus longue se fait en 14 poussées).
    /// </summary>
    public partial class Zones
    {
        /// <summary>
        /// # = mur, D = le sceau (dans le mur du haut), E = l'entrée (dans le mur du bas, pas de bloc dessus),
        /// B = un bloc, o = une dalle. Il y a autant de blocs que de dalles.
        /// </summary>
        static readonly string[][] Puzzles =
        {
            new[]
            {
                "####D####",
                "# #   # #",
                "# B   o #",
                "#   ##  #",
                "# o  B  #",
                "#       #",
                "####E####",
            },
            new[]
            {
                "#####D####",
                "#  o   ###",
                "# #B## ###",
                "#   B  o #",
                "# ## B   #",
                "# o   #  #",
                "###  #####",
                "####E#####",
            },
            new[]
            {
                "#####D#####",
                "#o  #   o #",
                "#  B  B   #",
                "## # ### ##",
                "#   B    o#",
                "# o  B#   #",
                "#   #   ###",
                "#####E#####",
            },
            new[]
            {
                "#####D#####",
                "#   ooo   #",
                "# #  #  # #",
                "#  B B B  #",
                "## #   # ##",
                "#   B  o  #",
                "#   #     #",
                "#####E#####",
            },
        };

        public static readonly string[] PuzzleNames = { "Temple du givre", "Temple des lianes", "Temple des sables", "Temple des braises" };

        static readonly string[] PuzzleWords =
        {
            "« Le froid fige tout, sauf ce que l'on pousse. Couvre chaque dalle, et le sceau fondra. »",
            "« Les lianes ont tout emmêlé. Réfléchis avant de pousser : une pierre dans un coin n'en sort jamais. »",
            "« Le sable cache le chemin. Quatre pierres, quatre dalles, et un seul ordre qui marche. »",
            "« Trois dalles côte à côte attendent sous le sceau. Le feu récompense ceux qui ne se précipitent pas. »",
        };

        const int PuzzleBelow = 3, PuzzleAbove = 4; // le couloir de l'entrée, la salle du trésor

        int puzzle;
        Vector2 puzzleBack;
        bool puzzleSolved;
        int stuckPushes;
        Vector2Int puzzleEntry;
        GameObject puzzleSeal;
        readonly List<Block> pBlocks = new List<Block>();
        readonly List<(Vector2Int cell, SpriteRenderer sr)> pPlates = new List<(Vector2Int, SpriteRenderer)>();

        static Vector2 PuzzleReturn => Instance != null ? Instance.puzzleBack : Vector2.zero;
        static Color PuzzleLight => Instance == null ? Color.white : Instance.puzzle == 0 ? new Color(0.65f, 0.78f, 0.95f)
            : Instance.puzzle == 1 ? new Color(0.55f, 0.8f, 0.55f) : Instance.puzzle == 2 ? new Color(0.95f, 0.78f, 0.5f) : new Color(0.95f, 0.55f, 0.4f);
        Vector2 PuzzleArrival => At(puzzleEntry.x + 0.5f, 1.4f);

        static bool TempleDone(int i) => (S.templesDone & (1 << i)) != 0;
        public static int TemplesDoneCount { get { int n = 0; for (int i = 0; i < Puzzles.Length; i++) if (P.S != null && TempleDone(i)) n++; return n; } }

        /// <summary>Entrer dans un temple à énigmes (0 à 3).</summary>
        public static void EnterPuzzle(int i, Vector2 back)
        {
            if (Instance == null) return;
            if (Network.NetSession.Active) { P.Toast("Les temples à énigmes se visitent en solo pour l'instant.", 4f); return; }
            if (CaveDungeon.InCave || RealmManager.InRealm || InZone) return;
            Instance.puzzle = Mathf.Clamp(i, 0, Puzzles.Length - 1);
            Instance.puzzleBack = back;
            Instance.DoEnter(ZoneKind.Enigme);
            P.Toast(PuzzleNames[Instance.puzzle] + (TempleDone(Instance.puzzle) ? " (réussi)" : ""), 3f);
        }

        void ClearPuzzle()
        {
            pBlocks.Clear();
            pPlates.Clear();
            puzzleSeal = null;
        }

        int Rows => Puzzles[puzzle].Length;
        int Cols => Puzzles[puzzle][0].Length;
        char CellAt(Vector2Int c) => c.x < 0 || c.y < 0 || c.x >= Cols || c.y >= Rows ? '#' : Puzzles[puzzle][c.y][c.x];
        /// <summary>Le pied d'une case de l'énigme (la ligne 0 est en haut).</summary>
        Vector2 CellPos(Vector2Int c) => At(c.x + 0.5f, PuzzleBelow + (Rows - 1 - c.y));

        void BuildPuzzle()
        {
            int i = puzzle;
            var b = BiomeMap.TempleBiomes[i];
            int w = Cols, h = PuzzleBelow + Rows + PuzzleAbove;
            area = new RealmArea(PuzzleNames[i], origin, BiomeDungeonArt.Floor((int)b, w, h), w, h);
            puzzleSolved = TempleDone(i);
            stuckPushes = 0;

            Sprite brick = LandmarkArt.TempleBrick((int)b);
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    var c = new Vector2Int(x, y);
                    char ch = CellAt(c);
                    if (ch == '#')
                    {
                        var wall = Put("Mur du temple", brick, CellPos(c));
                        P.Solid(wall.gameObject, 1f, 0.95f);
                    }
                    else if (ch == 'D')
                    {
                        var seal = Put("Sceau du temple", StoryWorld.Seal(), CellPos(c));
                        P.Solid(seal.gameObject, 1f, 0.95f);
                        puzzleSeal = seal.gameObject;
                        if (puzzleSolved) seal.gameObject.SetActive(false);
                    }
                    else if (ch == 'E') puzzleEntry = c;
                    else if (ch == 'o') pPlates.Add((c, Put("Dalle", PlusArt.Plate(false), CellPos(c), 0f, -50)));
                    else area.Reserve(CellPos(c));
                }
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (CellAt(c) != 'B') continue;
                    var sr = Put("Bloc du temple", LandmarkArt.TempleBlock((int)b), CellPos(c));
                    P.Solid(sr.gameObject, 0.95f, 0.9f);
                    var blk = new Block { t = sr.transform, cell = c, start = c };
                    pBlocks.Add(blk);
                    P.Prop(sr.gameObject, p => puzzleSolved ? null : "Pousser le bloc", p => PushTemple(blk, p));
                }

            // Le couloir de l'entrée : l'escalier, le levier, la stèle qui donne le conseil
            float ex = puzzleEntry.x + 0.5f;
            var exit = Put("Sortie", StoryWorld.Stairs(true), At(ex, 0.25f), 0f, -40);
            P.Prop(exit.gameObject, p => "Ressortir du temple", p => { ExitToVillage(); return true; }, 1f);
            float lx = ex - 2.5f < 1.5f ? ex + 2.5f : ex - 2.5f;
            var lever = Put("Levier", BiomeDungeonArt.Lever(false, 0), At(lx, 1f), 0.6f);
            P.Prop(lever.gameObject, p => puzzleSolved ? null : "Tirer le levier (remettre les blocs)", p => { ResetPuzzle(false); return true; });
            float sx = lx > ex ? ex - 2.5f : ex + 2.5f;
            if (sx > 1f && sx < w - 1f)
            {
                var stele = Put("Stèle", StoryWorld.Stele(), At(sx, 1f), 0.8f);
                string words = PuzzleWords[i];
                P.Prop(stele.gameObject, p => "Lire la stèle", p => { P.Say(PuzzleNames[i], words, 7f); return true; });
            }
            else P.Say(PuzzleNames[i], PuzzleWords[i], 7f);

            // La salle du trésor, derrière le sceau
            float top = PuzzleBelow + Rows;
            Put("Brasero", StoryWorld.Brazier(true), At(1.5f, top + 2.5f), 0.6f);
            Put("Brasero", StoryWorld.Brazier(true), At(w - 1.5f, top + 2.5f), 0.6f);
            if (!TempleDone(i))
            {
                var chest = area.AddChest(At(w / 2f, top + 1.5f), p => OpenTempleChest(p, i));
                Glow(chest.transform, new Vector3(0f, 0.5f, 0f), new Color(1f, 0.85f, 0.4f), 2.5f, 1f);
            }
            Glow(Root, At(w / 2f, top + 2f), new Color(1f, 0.8f, 0.5f), 5f, 0.6f);
            CheckPuzzle();
        }

        bool PushTemple(Block b, Player.PlayerInteractor p)
        {
            if (puzzleSolved) return false;
            Vector2 d = (Vector2)b.t.position + new Vector2(0f, 0.45f) - ((Vector2)p.transform.position + new Vector2(0f, 0.25f));
            // Les lignes de l'énigme vont vers le bas : « vers le haut » à l'écran, c'est une ligne de moins
            var dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2Int(d.x > 0 ? 1 : -1, 0) : new Vector2Int(0, d.y > 0 ? -1 : 1);
            var to = b.cell + dir;
            char ch = CellAt(to);
            bool free = ch != '#' && ch != 'D' && ch != 'E';
            foreach (var o in pBlocks) if (o != b && o.cell == to) free = false;
            if (!free)
            {
                stuckPushes++;
                if (stuckPushes >= 4) { ResetPuzzle(true); return true; }
                P.Toast(stuckPushes >= 3 ? "Coincé ? Pousse encore une fois pour tout remettre en place." : "Il ne bouge pas par là.", 2f);
                return true;
            }
            stuckPushes = 0;
            b.cell = to;
            StartCoroutine(SlideTemple(b));
            AudioManager.Play(Sfx.Stone);
            CheckPuzzle();
            return true;
        }

        IEnumerator SlideTemple(Block b)
        {
            Vector2 target = CellPos(b.cell);
            var cell = b.cell;
            while (b.t != null && b.cell == cell && Vector2.Distance(b.t.position, target) > 0.01f)
            {
                b.t.position = Vector2.MoveTowards(b.t.position, target, 6f * Time.deltaTime);
                yield return null;
            }
        }

        void ResetPuzzle(bool moveBack)
        {
            stuckPushes = 0;
            foreach (var b in pBlocks) { b.cell = b.start; b.t.position = CellPos(b.cell); }
            AudioManager.Play(Sfx.Stone);
            if (moveBack) { P.Teleport(PuzzleArrival); P.Toast("Les blocs reprennent leur place. On recommence !", 3f); }
            CheckPuzzle();
        }

        void CheckPuzzle()
        {
            int on = 0;
            foreach (var (cell, sr) in pPlates)
            {
                bool covered = pBlocks.Exists(b => b.cell == cell);
                sr.sprite = PlusArt.Plate(covered);
                if (covered) on++;
            }
            if (puzzleSolved || on < pPlates.Count) return;
            puzzleSolved = true;
            if (puzzleSeal != null) puzzleSeal.SetActive(false);
            AudioManager.Play(Sfx.Build);
            P.Say("Le sceau s'ouvre !", "Toutes les dalles brillent. Le sceau du fond s'enfonce dans le sol.", 4f);
        }

        void OpenTempleChest(Player.PlayerInteractor p, int i)
        {
            if (TempleDone(i)) return;
            S.templesDone |= 1 << i;
            AudioManager.Play(Sfx.Coin);
            int coins = 120 + 60 * i;
            p.Inventory.AddCoins(coins);
            P.Give(ItemId.Cristal, 2 + i);
            P.Give(ItemId.LingotOr, 1 + i / 2);
            if (i >= 2) P.Give(ItemId.Diamant, 1);
            Skills.AddXp(20 + 10 * i);
            Fame.Gain((int)BiomeMap.TempleBiomes[i], 20);
            Sparkles.Burst(p.transform.position + new Vector3(0f, 1.2f, 0f), new[] { new Color(1f, 0.85f, 0.4f), Color.white }, 24, 5f, 0.9f);
            P.Toast($"{PuzzleNames[i]} réussi : +{coins} pièces, +{2 + i} cristaux, +{1 + i / 2} lingot(s) d'or{(i >= 2 ? ", +1 diamant" : "")} ! (temples : {TemplesDoneCount}/4)", 6f);
        }
    }
}
