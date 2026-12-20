using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Plus;
using Village.Realms;

namespace Village.Decor
{
    /// <summary>
    /// Les huit biomes autour du village (le plan est dans BiomeMap, les dessins dans BiomeArt).
    /// La carte est découpée en carrés de 20 cases. Un carré se construit quand on s'en approche (sol, eau, arbres, rochers),
    /// et ce qui pousse dessus s'endort quand on s'éloigne : même sur téléphone, seul le voisinage travaille.
    /// Ici aussi : les coffres anciens et leurs gardiens, les bornes du renard, la neige et les feuilles dans l'air.
    /// </summary>
    public class Biomes : MonoBehaviour
    {
        const int Cell = 20, Count = (int)(BigMap.Half * 2f) / Cell;
        const float Near = 22f, Far = 30f, Drop = 70f; // construit, endormi, puis oublié (sol compris) : la grande carte ne pèse pas sur la mémoire

        static Biomes instance;
        static PlusState S => P.S;

        readonly Tilemap[] layers = new Tilemap[4];
        Tilemap water, lava, rock;
        Tile block;
        Tile[,] tiles;
        readonly GameObject[,] chunks = new GameObject[Count, Count];
        readonly List<Vector2Int> built = new List<Vector2Int>();
        Paysage look = Paysage.Village;
        readonly GameObject[] stones = new GameObject[8];
        readonly SpriteRenderer[] chests = new SpriteRenderer[8];
        readonly List<Yokai> guards = new List<Yokai>();
        int guarded = -1;
        bool beaten;
        float nextLook;
        Biome here = Biome.Village;
        float hereSince;
        bool airChanged;

        /// <summary>Le biome où se trouve le joueur (Village aussi quand il est dans une maison ou un autre monde).</summary>
        public static Biome Here => instance != null ? instance.here : Biome.Village;

        /// <summary>Le mur d'eau des biomes (la barque passe au travers).</summary>
        public static Collider2D WaterCollider => instance != null && instance.water != null ? instance.water.GetComponent<TilemapCollider2D>() : null;

        void Awake() => instance = this;

        /// <summary>Après un chargement ou une nouvelle partie : tout repousse, sauf là où il y a des bâtiments.</summary>
        public static void Refresh()
        {
            if (instance == null) return;
            instance.ClearGuards();
            for (int x = 0; x < Count; x++)
                for (int y = 0; y < Count; y++)
                {
                    if (instance.chunks[x, y] != null) Destroy(instance.chunks[x, y]);
                    instance.chunks[x, y] = null;
                }
            instance.built.Clear();
        }

        static bool Built(Vector2 p)
        {
            var build = BuildMode.Instance;
            if (build == null) return false;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) if (build.At(VillageGame.Cell(p + new Vector2(x, y))) != null) return true;
            return false;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        void Start()
        {
            MapArt.Prepare();
            BuildTiles();
            var grid = new GameObject("Sol des biomes").AddComponent<Grid>();
            grid.transform.SetParent(transform, false);
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i] = Map(grid.transform, "Sol " + i);
                var r = layers[i].gameObject.AddComponent<TilemapRenderer>();
                r.sortingOrder = -98 + i;
                if (P.Game.spriteLitMaterial != null) r.sharedMaterial = P.Game.spriteLitMaterial;
            }
            // L'eau et la lave arrêtent le joueur ; dans l'eau, on peut pêcher
            water = Map(grid.transform, "Eau");
            water.gameObject.AddComponent<TilemapCollider2D>();
            water.gameObject.AddComponent<FishingSpot>();
            lava = Map(grid.transform, "Lave");
            lava.gameObject.AddComponent<TilemapCollider2D>();
            rock = Map(grid.transform, "Roche");
            rock.gameObject.AddComponent<TilemapCollider2D>(); // les sommets des montagnes et les murs du canyon

            for (int i = 0; i < 8; i++)
            {
                int k = i;
                chests[i] = P.Game.CreateSprite("Coffre ancien", JournalArt.SwordChest(i % 5, false), BiomeMap.Chests[i], transform);
                P.Solid(chests[i].gameObject, 1.4f, 0.6f);
                VillageDecor.AddShadow(chests[i].transform, 2);
                P.Prop(chests[i].gameObject, p => Opened(k) ? null : beaten && guarded == k ? "Ouvrir le coffre ancien" : "Toucher le coffre ancien", p => Touch(k));
            }
        }

        static Tilemap Map(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<Tilemap>();
        }

        void BuildTiles()
        {
            var tex = new Texture2D(BiomeArt.AtlasW, BiomeArt.AtlasH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Sols" };
            tex.SetPixels32(BiomeArt.Atlas());
            tex.Apply(false, true);
            tiles = new Tile[BiomeArt.Kinds, BiomeArt.PerGround];
            for (int k = 1; k < BiomeArt.Kinds; k++)
                for (int t = 0; t < BiomeArt.PerGround; t++)
                {
                    var tile = ScriptableObject.CreateInstance<Tile>();
                    tile.sprite = Sprite.Create(tex, new Rect(t * BiomeArt.Size + 1, k * BiomeArt.Size + 1, 16, 16), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                    tile.colliderType = Tile.ColliderType.None;
                    tiles[k, t] = tile;
                }
            block = ScriptableObject.CreateInstance<Tile>();
            block.colliderType = Tile.ColliderType.Grid;
        }

        // ------------------------------------------------------------------ Les carrés

        static Vector2 Corner(int cx, int cy) => new Vector2(cx * Cell - BigMap.Half, cy * Cell - BigMap.Half);

        static float Distance(Vector2 p, int cx, int cy)
        {
            Vector2 o = Corner(cx, cy);
            float dx = Mathf.Max(0f, Mathf.Max(o.x - p.x, p.x - o.x - Cell)), dy = Mathf.Max(0f, Mathf.Max(o.y - p.y, p.y - o.y - Cell));
            return Mathf.Max(dx, dy);
        }

        void Update()
        {
            if (P.Player == null) return;
            Vector2 me = P.Player.transform.position;
            if (P.Game.InsideMap(me, -5f))
            {
                // Le plus proche d'abord, un par image ; mais ce qui est presque à l'écran, tout de suite.
                // On ne regarde que les carrés autour du joueur (la carte en a plus de mille).
                int px = Mathf.FloorToInt((me.x + BigMap.Half) / Cell), py = Mathf.FloorToInt((me.y + BigMap.Half) / Cell);
                int bx = -1, by = 0;
                float best = Near;
                for (int x = Mathf.Max(0, px - 2); x <= Mathf.Min(Count - 1, px + 2); x++)
                    for (int y = Mathf.Max(0, py - 2); y <= Mathf.Min(Count - 1, py + 2); y++)
                    {
                        if (chunks[x, y] != null) continue;
                        float d = Distance(me, x, y);
                        if (d < 13f) BuildChunk(x, y);
                        else if (d < best) { best = d; bx = x; by = y; }
                    }
                if (bx >= 0) BuildChunk(bx, by);

                // Ceux qui sont déjà faits : on les endort, on les réveille, ou on les oublie s'ils sont trop loin
                for (int i = built.Count - 1; i >= 0; i--)
                {
                    var k = built[i];
                    var c = chunks[k.x, k.y];
                    if (c == null) { built.RemoveAt(i); continue; }
                    float d = Distance(me, k.x, k.y);
                    if (d > Drop) { Forget(k.x, k.y); built.RemoveAt(i); }
                    else if (d > Far && c.activeSelf) c.SetActive(false);
                    else if (d < Near && !c.activeSelf) c.SetActive(true);
                }
            }

            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            Stones();
            Air(me);
            Guards(me);
        }

        void BuildChunk(int cx, int cy)
        {
            var root = new GameObject($"Carré {cx},{cy}");
            root.transform.SetParent(transform, false);
            chunks[cx, cy] = root;
            built.Add(new Vector2Int(cx, cy));
            Vector2 o = Corner(cx, cy);
            if (Mathf.Abs(o.x + Cell / 2f) < BiomeMap.Inner && Mathf.Abs(o.y + Cell / 2f) < BiomeMap.Inner) return; // les terres du village : déjà là
            Paint((int)o.x, (int)o.y);
            var keep = BiomeLife.Furnish(o, cx, cy, root.transform); // lianes, champignons rebondissants… avant les arbres
            keep.AddRange(Nature.Dress(o, cx, cy, root.transform)); // prairies fleuries, curiosités
            Sow(o, cx, cy, root.transform, keep);
        }

        /// <summary>Oublie un carré lointain : ses arbres et son sol (il sera refait pareil si l'on revient).</summary>
        void Forget(int cx, int cy)
        {
            if (chunks[cx, cy] != null) Destroy(chunks[cx, cy]);
            chunks[cx, cy] = null;
            Vector2 o = Corner(cx, cy);
            var area = new BoundsInt((int)o.x, (int)o.y, 0, Cell, Cell, 1);
            var empty = new TileBase[Cell * Cell];
            foreach (var l in layers) l.SetTilesBlock(area, empty);
            water.SetTilesBlock(area, empty);
            lava.SetTilesBlock(area, empty);
            rock.SetTilesBlock(area, empty);
        }

        void Paint(int ox, int oy)
        {
            var g = new Ground[Cell + 1, Cell + 1];
            for (int x = 0; x <= Cell; x++) for (int y = 0; y <= Cell; y++) g[x, y] = BiomeMap.GroundAt(new Vector2(ox + x, oy + y));
            var c = new int[4];
            for (int x = 0; x < Cell; x++)
                for (int y = 0; y < Cell; y++)
                {
                    c[0] = (int)g[x, y]; c[1] = (int)g[x + 1, y]; c[2] = (int)g[x, y + 1]; c[3] = (int)g[x + 1, y + 1];
                    var at = new Vector3Int(ox + x, oy + y, 0);
                    // Du sol le plus bas au plus haut : chacun déborde un peu sur le précédent
                    int last = 0, layer = 0, wet = 0, hot = 0, rocky = 0;
                    while (layer < layers.Length)
                    {
                        int k = 99;
                        for (int i = 0; i < 4; i++) if (c[i] > last && c[i] < k) k = c[i];
                        if (k == 99) break;
                        int mask = 0;
                        for (int i = 0; i < 4; i++) if (c[i] >= k) mask |= 1 << i;
                        layers[layer++].SetTile(at, tiles[k, mask == 15 ? (Mathf.Abs(at.x) * 7 + Mathf.Abs(at.y) * 13) % 4 : mask + 3]);
                        last = k;
                    }
                    for (int i = 0; i < 4; i++) { if (c[i] == (int)Ground.Mer || c[i] == (int)Ground.Vase) wet++; else if (c[i] == (int)Ground.Lave) hot++; else if (c[i] == (int)Ground.Roche) rocky++; }
                    if (wet >= 3) water.SetTile(at, block);
                    else if (hot >= 3) lava.SetTile(at, block);
                    else if (rocky >= 2) rock.SetTile(at, block); // même un mur fin arrête le joueur
                }
        }

        // ------------------------------------------------------------------ Ce qui pousse

        /// <summary>Toujours la même chose au même endroit (le hasard part du numéro du carré).</summary>
        void Sow(Vector2 o, int cx, int cy, Transform root, List<(Vector2 c, float r)> keep)
        {
            var rnd = new System.Random(cx * 7919 + cy * 104729 + 17);
            var used = new List<Vector2>();
            for (int i = 0; i < 64; i++)
            {
                var p = new Vector2(o.x + (float)rnd.NextDouble() * Cell, o.y + (float)rnd.NextDouble() * Cell);
                double k = rnd.NextDouble();
                int v = rnd.Next(1000);
                if (Mathf.Abs(p.x) > BigMap.Half - 1.5f || Mathf.Abs(p.y) > BigMap.Half - 2f) continue;
                if (Mathf.Abs(p.x) < BiomeMap.Inner + 1f && Mathf.Abs(p.y) < BiomeMap.Inner + 1f) continue;
                if (BiomeMap.OnRoad(p, 2.6f) || BiomeMap.Cleared(p) || BiomeMap.Blocked(p) || Built(p)) continue;
                bool kept = false;
                foreach (var (c, r) in keep) if (Vector2.Distance(p, c) < r) { kept = true; break; }
                if (kept || BiomeMap.GroundAt(p) == Ground.Mouvant) continue;
                var look = BiomeMap.PaysageAt(p);
                if (Sparse(look, v)) continue; // la savane, la prairie, le glacier… sont plus dégagés
                bool flat = i >= 34; // d'abord ce qui est solide, puis les petites choses au sol
                if (!flat && i >= 18) continue; // moins d'arbres et de rochers qu'avant : le monde respire
                bool free = true;
                foreach (var u in used) if (Vector2.Distance(u, p) < (flat ? 1.1f : 2.5f)) { free = false; break; }
                if (!free) continue;
                used.Add(p);
                if (flat) Small(look, p, v, root); else Big(look, p, k, v, root);
            }
        }

        /// <summary>Certains paysages sont plus dégagés : on saute une partie de ce qui pousserait.</summary>
        static bool Sparse(Paysage look, int v)
        {
            int keep = look == Paysage.Savane ? 35 : look == Paysage.Prairie ? 30 : look == Paysage.Glacier ? 25 : look == Paysage.Canyon ? 45 : look == Paysage.Montagnes ? 55 : 100;
            return v % 100 >= keep;
        }

        static void Big(Paysage b, Vector2 p, double k, int v, Transform root)
        {
            switch (b)
            {
                case Paysage.Cote:
                    if (k < 0.5) Wood("Palmier", BiomeArt.Palm(v % 2), p, root);
                    else if (k < 0.72) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.82) Ore("Corail échoué", RealmArt.Node(5, true), ItemId.Corail, 2, 1, 2, p, root);
                    else if (k < 0.86) Ore("Grosse huître", RealmArt.Node(4, true), ItemId.Perle, 3, 1, 1, p, root);
                    break;
                case Paysage.Erables:
                    if (k < 0.82) Wood("Érable", BiomeArt.Maple(v % 3), p, root);
                    else if (k < 0.96) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else Ore("Vieux cristal", BiomeArt.Rock(5), ItemId.Cristal, 4, 1, 1, p, root);
                    break;
                case Paysage.Neiges:
                    if (k < 0.6) Wood("Sapin enneigé", RealmArt.SnowPine(v % 2), p, root);
                    else if (k < 0.84) Ore("Rocher gelé", RealmArt.SnowRock(v % 2), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.91) Ore("Glace éternelle", RealmArt.Node(0, true), ItemId.GlaceEternelle, 3, 1, 2, p, root);
                    else if (k < 0.94) Ore("Météorite", RealmArt.Node(1, true), ItemId.FerCeleste, 4, 1, 1, p, root);
                    break;
                case Paysage.Champignons:
                    if (k < 0.78)
                    {
                        var go = Wood("Champignon géant", BiomeArt.Mushroom(v % 3), p, root);
                        if (v % 4 == 0) NightLight.Create(go.transform, new Vector3(0f, 1.6f, 0f), v % 3 == 0 ? new Color(1f, 0.55f, 0.5f) : v % 3 == 1 ? new Color(0.5f, 0.85f, 1f) : new Color(0.8f, 0.55f, 1f), 3.2f, 0.9f);
                    }
                    else if (k < 0.92) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else Ore("Vieux cristal", BiomeArt.Rock(5), ItemId.Cristal, 4, 1, 1, p, root);
                    break;
                case Paysage.Marais:
                    if (k < 0.62) Wood("Saule des marais", BiomeArt.Willow(v % 2), p, root);
                    else if (k < 0.8) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.9) Ore("Minerai de fer", BiomeArt.Rock(4), ItemId.Minerai, 4, 1, 3, p, root);
                    break;
                case Paysage.Jungle:
                    if (k < 0.66) Wood("Arbre géant", BiomeArt.JungleTree(v % 2), p, root, 5, 4, 7);
                    else if (k < 0.9) Wood("Bambou", VillageArt.Bamboo(v % 4), p, root, 2, 1, 3);
                    else if (k < 0.96) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    break;
                case Paysage.Desert:
                    if (k < 0.42) Solid("Cactus", BiomeArt.Cactus(v % 3), p, 0.8f, root);
                    else if (k < 0.74) Ore("Rocher de grès", BiomeArt.Rock(0), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.79) Ore("Pépites d'or", BiomeArt.Rock(3), ItemId.MineraiOr, 5, 1, 2, p, root);
                    break;
                case Paysage.Cendres:
                    if (k < 0.34) Wood("Arbre brûlé", VolcanoArt.DeadTree(), p, root);
                    else if (k < 0.62) Ore("Basalte", VolcanoArt.Rock(v % 2), ItemId.Pierre, 4, 2, 5, p, root);
                    else if (k < 0.74) Ore("Charbon", BiomeArt.Rock(2), ItemId.Charbon, 3, 1, 3, p, root);
                    else if (k < 0.78) Ore("Pierre de feu", VolcanoArt.Node(true), ItemId.PierreFeu, 4, 1, 1, p, root);
                    break;
                case Paysage.Taiga:
                    if (k < 0.7) Wood("Pin", WildArt.Pine(v % 3), p, root);
                    else if (k < 0.88) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.94) Ore("Minerai de fer", BiomeArt.Rock(4), ItemId.Minerai, 4, 1, 3, p, root);
                    break;
                case Paysage.Glacier:
                    if (k < 0.45) Ore("Rocher gelé", RealmArt.SnowRock(v % 2), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.65) Ore("Glace éternelle", RealmArt.Node(0, true), ItemId.GlaceEternelle, 3, 1, 2, p, root);
                    else if (k < 0.72) Ore("Météorite", RealmArt.Node(1, true), ItemId.FerCeleste, 4, 1, 1, p, root);
                    else if (k < 0.85) Wood("Sapin enneigé", RealmArt.SnowPine(1), p, root);
                    break;
                case Paysage.Savane:
                    if (k < 0.45) Wood("Acacia", WildArt.Acacia(v % 2), p, root);
                    else if (k < 0.75) Ore("Rocher de grès", BiomeArt.Rock(0), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.8) Ore("Pépites d'or", BiomeArt.Rock(3), ItemId.MineraiOr, 5, 1, 2, p, root);
                    break;
                case Paysage.Mangrove:
                    if (k < 0.75) Wood("Palétuvier", WildArt.Mangrove(v % 2), p, root);
                    else if (k < 0.85) Ore("Grosse huître", RealmArt.Node(4, true), ItemId.Perle, 3, 1, 1, p, root);
                    break;
                case Paysage.Montagnes:
                    if (k < 0.4) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.58) Ore("Minerai de fer", BiomeArt.Rock(4), ItemId.Minerai, 4, 1, 3, p, root);
                    else if (k < 0.7) Ore("Charbon", BiomeArt.Rock(2), ItemId.Charbon, 3, 1, 3, p, root);
                    else if (k < 0.76) Ore("Vieux cristal", BiomeArt.Rock(5), ItemId.Cristal, 4, 1, 1, p, root);
                    else if (k < 0.79) Ore("Pépites d'or", BiomeArt.Rock(3), ItemId.MineraiOr, 5, 1, 2, p, root);
                    else if (k < 0.9) Wood("Pin", WildArt.Pine(BiomeMap.Temperature(p) < 0.3f ? 2 : 1), p, root);
                    break;
                case Paysage.Prairie:
                    if (k < 0.5) Wood("Arbre", WildArt.MeadowTree(v % 2), p, root);
                    else if (k < 0.75) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    break;
                case Paysage.Bambous:
                    if (k < 0.85) Wood("Bambou", VillageArt.Bamboo(v % 4), p, root, 2, 1, 3);
                    else Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    break;
                case Paysage.Cerisiers:
                    if (k < 0.78) Wood("Cerisier", WildArt.Cherry(v % 2), p, root);
                    else if (k < 0.94) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    else Ore("Vieux cristal", BiomeArt.Rock(5), ItemId.Cristal, 4, 1, 1, p, root);
                    break;
                case Paysage.Canyon:
                    if (k < 0.5) Ore("Rocher de grès", BiomeArt.Rock(0), ItemId.Pierre, 3, 2, 4, p, root);
                    else if (k < 0.68) Solid("Cactus", BiomeArt.Cactus(v % 3), p, 0.8f, root);
                    else if (k < 0.78) Ore("Pépites d'or", BiomeArt.Rock(3), ItemId.MineraiOr, 5, 1, 2, p, root);
                    else if (k < 0.82) Ore("Pierre de feu", VolcanoArt.Node(true), ItemId.PierreFeu, 4, 1, 1, p, root);
                    break;
                default:
                    if (k < 0.6) Wood("Arbre", PackArt.Load("Decor/ArbreRond"), p, root);
                    else if (k < 0.8) Ore("Rocher", BiomeArt.Rock(1), ItemId.Pierre, 3, 2, 4, p, root);
                    break;
            }
        }

        static void Small(Paysage b, Vector2 p, int v, Transform root)
        {
            Sprite s = null;
            switch (b)
            {
                case Paysage.Cote: s = v % 5 < 3 ? BiomeArt.Shell(v % 3) : v % 5 == 3 ? BiomeArt.Fern(1) : null; break;
                case Paysage.Erables: s = v % 3 == 0 ? BiomeArt.SmallMushrooms(v % 2 * 2) : v % 3 == 1 ? BiomeArt.Fern(1) : VillageArt.Wildflowers(v % 6); break;
                case Paysage.Champignons: s = v % 4 == 0 ? BiomeArt.Fern(0) : BiomeArt.SmallMushrooms(v % 3); break;
                case Paysage.Marais: s = v % 3 == 0 ? VillageArt.Reeds(v % 6) : BiomeArt.Fern(2); break;
                case Paysage.Jungle: s = v % 4 == 0 ? VillageArt.Wildflowers(v % 6) : BiomeArt.Fern(0); break;
                case Paysage.Desert: s = v % 6 == 0 ? BiomeArt.Bones() : v % 6 < 3 ? BiomeArt.Fern(1) : null; break;
                case Paysage.Village: s = VillageArt.Wildflowers(v % 6); break;
                case Paysage.Taiga: s = v % 3 == 0 ? BiomeArt.Fern(1) : v % 3 == 1 ? BiomeArt.SmallMushrooms(v % 2 * 2) : null; break;
                case Paysage.Savane: s = v % 4 < 3 ? WildArt.DryGrass(v % 2) : BiomeArt.Bones(); break;
                case Paysage.Mangrove: s = v % 2 == 0 ? VillageArt.Reeds(v % 6) : BiomeArt.Fern(2); break;
                case Paysage.Montagnes: s = v % 2 == 0 ? WildArt.Pebbles(v % 3) : null; break;
                case Paysage.Prairie: s = v % 4 == 0 ? BiomeArt.Fern(1) : VillageArt.Wildflowers(v % 6); break;
                case Paysage.Bambous: s = BiomeArt.Fern(v % 3); break;
                case Paysage.Cerisiers: s = v % 3 == 0 ? VillageArt.Wildflowers(v % 6) : BiomeArt.Fern(1); break;
                case Paysage.Canyon: s = v % 3 == 0 ? WildArt.DryGrass(v % 2) : v % 3 == 1 ? WildArt.Pebbles(v % 3) : null; break;
                case Paysage.Glacier: s = null; break;
            }
            if (s != null) P.Game.CreateSprite("Petite plante", s, p, root);
        }

        static GameObject Wood(string name, Sprite s, Vector2 p, Transform root, int hits = 3, int min = 2, int max = 5) => Harvest(name, "Couper", s, ItemId.Bois, hits, min, max, p, root, 0.9f);
        static GameObject Ore(string name, Sprite s, ItemId drop, int hits, int min, int max, Vector2 p, Transform root) => Harvest(name, "Casser", s, drop, hits, min, max, p, root, 1.3f);

        static GameObject Harvest(string name, string verb, Sprite s, ItemId drop, int hits, int min, int max, Vector2 p, Transform root, float width)
        {
            var go = Solid(name, s, p, width, root);
            var h = go.AddComponent<Harvestable>();
            h.displayName = name;
            h.verb = verb;
            h.drop = drop;
            h.hitsNeeded = hits;
            h.dropMin = min;
            h.dropMax = max;
            h.ownColor = true; // les saisons du village ne changent pas les biomes
            h.respawnSeconds = drop == ItemId.Bois || drop == ItemId.Pierre ? 240f : 900f; // le précieux repousse lentement
            if (drop == ItemId.Bois) h.depletedSprite = GameArt.Stump();
            return go;
        }

        static GameObject Solid(string name, Sprite s, Vector2 p, float width, Transform root)
        {
            var go = P.Game.CreateSprite(name, s, p, root).gameObject;
            P.Solid(go, width, 0.45f);
            VillageDecor.AddShadow(go.transform, Mathf.Clamp(s != null ? Mathf.RoundToInt(s.bounds.size.x * 0.7f) : 1, 1, 3));
            return go;
        }

        // ------------------------------------------------------------------ L'air du pays

        void Air(Vector2 me)
        {
            Biome now = Biome.Village;
            Paysage view = Paysage.Village;
            if (P.Outside && P.Started) BiomeMap.Classify(me, out now, out view, out _);
            here = now;
            if (view != look)
            {
                look = view;
                hereSince = Time.time;
            }
            else if (look != Paysage.Village && hereSince > 0f && Time.time - hereSince > 1.5f) // on y est vraiment : son nom
            {
                hereSince = 0f;
                P.Toast(BiomeMap.PaysageNames[(int)look], 2.5f);
            }
            var life = LifeManager.Instance;
            if (life == null) return;
            switch (look)
            {
                // Blizzard, tempête de sable, pluie de cendres : voir BiomeLife
                case Paysage.Neiges: case Paysage.Glacier:
                    if (BiomeLife.Storm(here)) life.Air(WeatherFX.Kind.Blizzard, 1f); else life.Air(WeatherFX.Kind.Neige, look == Paysage.Glacier ? 0.8f : 0.55f); airChanged = true; break;
                case Paysage.Taiga: if (BiomeLife.Storm(here)) life.Air(WeatherFX.Kind.Blizzard, 0.7f); else life.Air(WeatherFX.Kind.Neige, 0.2f); airChanged = true; break;
                case Paysage.Erables: life.Air(WeatherFX.Kind.Feuilles, 0.25f); airChanged = true; break;
                case Paysage.Champignons: case Paysage.Cerisiers: life.Air(WeatherFX.Kind.Petales, look == Paysage.Cerisiers ? 0.4f : 0.18f); airChanged = true; break;
                case Paysage.Desert: case Paysage.Canyon: case Paysage.Savane:
                    life.Air(WeatherFX.Kind.Sable, BiomeLife.Storm(here) ? 1f : look == Paysage.Canyon ? 0.1f : 0f); airChanged = true; break; // il n'y pleut jamais
                case Paysage.Cendres: life.Air(WeatherFX.Kind.Cendre, BiomeLife.Storm(here) ? 0.85f : 0.12f); airChanged = true; break;
                case Paysage.Montagnes:
                    if (here == Biome.Neiges) { if (BiomeLife.Storm(here)) life.Air(WeatherFX.Kind.Blizzard, 1f); else life.Air(WeatherFX.Kind.Neige, 0.3f); airChanged = true; }
                    else if (here == Biome.Cendres) { life.Air(WeatherFX.Kind.Cendre, BiomeLife.Storm(here) ? 0.85f : 0.12f); airChanged = true; }
                    else if (airChanged) { airChanged = false; life.ApplyWeather(); }
                    break;
                default: if (airChanged) { airChanged = false; life.ApplyWeather(); } break;
            }
        }

        // ------------------------------------------------------------------ Les bornes du renard

        /// <summary>Un grand lieu découvert garde une borne : on y revient d'un coup avec Kurama.</summary>
        void Stones()
        {
            for (int i = 0; i < 8; i++)
            {
                bool want = P.Started && (S.landsSeen & (1 << (BigMap.FirstFar + i))) != 0;
                if (want == (stones[i] != null)) continue;
                if (!want) { Destroy(stones[i]); stones[i] = null; continue; }
                var go = P.Game.CreateSprite("Borne du renard", GameArt.Building(BuildingId.BorneRenard), BiomeMap.Centers[i] + new Vector2(3.4f, -2.6f), transform).gameObject;
                P.Solid(go, 0.8f, 0.5f);
                go.AddComponent<FoxStone>();
                stones[i] = go;
            }
        }

        // ------------------------------------------------------------------ Les coffres anciens

        static readonly ItemId[] Runes = { ItemId.RuneChance, ItemId.RuneVent, ItemId.RuneGlace, ItemId.RuneVie, ItemId.RuneGarde, ItemId.RuneForce, ItemId.RuneFoudre, ItemId.RuneFeu };

        public static bool Opened(int i) => (S.biomeChests & (1 << i)) != 0;

        bool Touch(int i)
        {
            if (Opened(i)) return false;
            if (guarded == i && beaten || Network.NetSession.IsClientOnly || YokaiSpawner.Instance == null) { Open(i); return true; }
            if (guarded == i) { P.Toast("Les gardiens du coffre te regardent. Bats-les d'abord !"); return true; }
            ClearGuards();
            guarded = i;
            var kinds = new[] { YokaiKind.Samourai, i % 2 == 0 ? YokaiKind.Tengu : YokaiKind.Kappa, YokaiKind.Parapluie };
            for (int k = 0; k < kinds.Length; k++)
            {
                float a = (k * 120f + 30f) * Mathf.Deg2Rad;
                var y = YokaiSpawner.Instance.Create(kinds[k], Surprises.FreeSpot(BiomeMap.Chests[i] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4f, 0.5f));
                y.persistent = true;
                guards.Add(y);
            }
            AudioManager.Play(Sfx.Drum);
            P.Say("Le coffre ancien", "Le couvercle tremble. Trois gardiens se réveillent !", 4f);
            return true;
        }

        void Guards(Vector2 me)
        {
            for (int i = 0; i < 8; i++)
            {
                var want = JournalArt.SwordChest(i % 5, Opened(i));
                if (chests[i].sprite != want) chests[i].sprite = want;
            }
            if (guarded < 0 || beaten) return;
            if (!P.Outside || Vector2.Distance(me, BiomeMap.Chests[guarded]) > 30f) { ClearGuards(); return; } // il est parti : ils se rendorment
            guards.RemoveAll(y => y == null || !y.Alive);
            if (guards.Count > 0) return;
            beaten = true;
            AudioManager.Play(Sfx.Spirit);
            P.Toast("Les gardiens s'inclinent. Le coffre est à toi !", 4f);
        }

        void ClearGuards()
        {
            foreach (var y in guards) if (y != null) y.Fade();
            guards.Clear();
            guarded = -1;
            beaten = false;
        }

        void Open(int i)
        {
            S.biomeChests |= 1 << i;
            Fame.Gain(i, 20);
            ClearGuards();
            P.Inv.AddCoins(150);
            P.Give(Runes[i], 1);
            P.Give(ItemId.Cristal, 2);
            Skills.AddXp(30);
            AudioManager.Play(Sfx.Build);
            Sparkles.Burst(BiomeMap.Chests[i] + new Vector2(0f, 1f), Sparkles.Party, 40, 6f, 1.2f, 4f);
            int n = 0;
            for (int k = 0; k < 8; k++) if (Opened(k)) n++;
            string all = n == 8 ? "\nLes huit coffres sont ouverts ! +5 diamants" : "";
            if (n == 8) P.Give(ItemId.Diamant, 5);
            P.Say("Un coffre ancien", $"+150 pièces, +1 {ItemDatabase.Name(Runes[i])}, +2 cristaux d'esprit. ({n}/8 coffres des biomes){all}", 8f);
        }
    }
}
