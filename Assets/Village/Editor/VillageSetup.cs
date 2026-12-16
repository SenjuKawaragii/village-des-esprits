using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Village.Building;
using Village.Character;
using Village.Farming;
using Village.Player;
using Village.UI;

namespace Village.EditorTools
{
    /// <summary>
    /// Menu "Village > Créer la scène Village" : prépare le projet pour le pixel art 2D et monte une scène jouable.
    /// - crée un renderer URP 2D et l'ajoute aux réglages PC et Mobile (les réglages 3D existants ne changent pas) ;
    /// - génère des sprites temporaires en pixel art (perso, herbe, cerisiers, rochers), à remplacer par un vrai pack ;
    /// - crée la scène Assets/Scenes/Village.unity : caméra pixel-perfect qui suit le joueur, carte avec obstacles,
    ///   joystick tactile pour mobile.
    /// </summary>
    public static class VillageSetup
    {
        const int PPU = 16;                      // pixels par unité : 1 tuile = 16x16 pixels
        const int RefWidth = 320, RefHeight = 180; // résolution "virtuelle" du jeu (16:9), agrandie à l'écran
        const float MapHalfSize = 40f;           // carte de 80x80 tuiles

        const string Root = "Assets/Village";
        const string ArtFolder = Root + "/Art/Placeholders";
        const string SettingsFolder = Root + "/Settings";
        const string RendererPath = SettingsFolder + "/Village2DRenderer.asset";
        const string ScenePath = "Assets/Scenes/Village.unity";

        const string SpriteLitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        [MenuItem("Village/Créer la scène Village", priority = 0)]
        public static void CreateVillageSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Village", "Arrête d'abord le jeu (bouton Play en haut), puis relance « Créer la scène Village ».", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Village",
                    "La scène Village existe déjà. La recréer ? (les modifications faites dedans seront perdues)", "Recréer", "Annuler"))
                return;

            CreateVillageScene();
        }

        /// <summary>Point d'entrée sans boîte de dialogue (utilisable en ligne de commande avec -executeMethod).</summary>
        public static void CreateVillageScene()
        {
            EnsureFolders();
            int rendererIndex = Ensure2DRenderer();
            var art = CreatePlaceholderArt();
            var pack = PreparePack();
            if (pack == null)
                Debug.LogWarning("[Village] Pack Ninja Adventure introuvable dans " + PackFolder + " : le jeu garde les dessins temporaires.");
            BuildScene(rendererIndex, art, pack);
            Debug.Log("[Village] Scène Village créée : " + ScenePath + ". Appuie sur Play : ZQSD/WASD pour bouger, E pour agir, B pour construire, P pour le perso, Échap pour le menu.");
        }

        // ------------------------------------------------------------------ Dossiers

        static void EnsureFolders()
        {
            Directory.CreateDirectory(ArtFolder);
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ Renderer 2D

        static int Ensure2DRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (data == null)
            {
                // Même procédure que le menu Unity "Create > Rendering > URP 2D Renderer".
                data = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                ResourceReloader.ReloadAllNullIn(data, "Packages/com.unity.render-pipelines.universal");

                var so = new SerializedObject(data);
                // Vue de dessus : ce qui est plus bas à l'écran est dessiné devant (le perso passe derrière les arbres).
                SetEnum(so, "m_TransparencySortMode", (int)TransparencySortMode.CustomAxis);
                var axis = so.FindProperty("m_TransparencySortAxis");
                if (axis != null) axis.vector3Value = Vector3.up;

                // Effets de post-traitement (bloom, etc.) : on reprend ceux du renderer PC existant.
                var pp = so.FindProperty("m_PostProcessData");
                var pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
                if (pp != null && pp.objectReferenceValue == null && pcRenderer != null)
                    pp.objectReferenceValue = pcRenderer.postProcessData;

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }

            // Ajoute le renderer 2D à chaque URP Asset du projet (PC et Mobile), sans changer leur renderer par défaut.
            int index = -1;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) continue;

                var so = new SerializedObject(asset);
                var list = so.FindProperty("m_RendererDataList");
                if (list == null) continue;

                int found = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) found = i;

                if (found < 0)
                {
                    found = list.arraySize;
                    list.InsertArrayElementAtIndex(found);
                    list.GetArrayElementAtIndex(found).objectReferenceValue = data;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(asset);
                }

                if (index < 0) index = found;
                else if (index != found)
                    Debug.LogWarning($"[Village] Le renderer 2D n'a pas le même numéro dans {path} ({found}) que dans les autres réglages ({index}). Vérifie le renderer de la caméra.");
            }

            AssetDatabase.SaveAssets();
            if (index < 0)
                Debug.LogWarning("[Village] Aucun URP Asset trouvé : la caméra utilisera le renderer par défaut.");
            return index;
        }

        static void SetEnum(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        // ------------------------------------------------------------------ Sprites temporaires

        class PlaceholderArt
        {
            public Sprite player, grass, tree, rock, circle;
        }

        static PlaceholderArt CreatePlaceholderArt()
        {
            return new PlaceholderArt
            {
                player = SaveSprite("Joueur", DrawPlayer(), new Vector2(0.5f, 0f), false, true, readable: true),
                grass = SaveSprite("Herbe", DrawGrass(), new Vector2(0.5f, 0.5f), true, true),
                tree = SaveSprite("Cerisier", DrawTree(), new Vector2(0.5f, 0.03f), false, true),
                rock = SaveSprite("Rocher", DrawRock(), new Vector2(0.5f, 0.1f), false, true),
                circle = SaveSprite("Cercle_UI", DrawCircle(128), new Vector2(0.5f, 0.5f), false, false),
            };
        }

        /// <param name="readable">true = le jeu peut lire les pixels (nécessaire pour recolorer le perso).</param>
        static Sprite SaveSprite(string name, Texture2D tex, Vector2 pivot, bool tiled, bool pixelArt, bool readable = false, string folder = null)
        {
            string path = $"{folder ?? ArtFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelArt ? PPU : 100;
            importer.filterMode = pixelArt ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.isReadable = readable;
            importer.alphaIsTransparency = true;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect; // nécessaire pour le mode "Tiled" de l'herbe
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color32[w * h];
            t.SetPixels32(clear);
            return t;
        }

        static Color32 C(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        // Petit perso en kimono rouge, dessiné ligne par ligne (du haut vers le bas).
        static Texture2D DrawPlayer()
        {
            string[] rows =
            {
                "................",
                ".....kkkkkk.....",
                "....khhhhhhk....",
                "...khhhhhhhhk...",
                "...khhsssshhk...",
                "...khsesseshk...",
                "....kssssssk....",
                "....krrwwrrk....",
                "...krrrwwrrrk...",
                "..ksrrrwwrrrsk..",
                "..ksbbbbbbbbsk..",
                "...krrrrrrrrk...",
                "...krrrrrrrrk...",
                "....krrkkrrk....",
                "....kddkkddk....",
                "................",
            };
            var pal = new Dictionary<char, Color32>
            {
                { 'k', C("2b1d2a") }, { 'h', C("3b2f5c") }, { 's', C("f2c79a") }, { 'e', C("1a1a1a") },
                { 'r', C("c0392b") }, { 'w', C("f4ecd8") }, { 'b', C("2c3e50") }, { 'd', C("5b3a29") },
            };
            return FromRows(rows, pal);
        }

        static Texture2D FromRows(string[] rows, Dictionary<char, Color32> pal)
        {
            int h = rows.Length, w = rows[0].Length;
            var t = NewTex(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w && x < rows[y].Length; x++)
                    if (pal.TryGetValue(rows[y][x], out var col))
                        t.SetPixel(x, h - 1 - y, col);
            t.Apply();
            return t;
        }

        static Texture2D DrawGrass()
        {
            var t = NewTex(16, 16);
            var rnd = new System.Random(7);
            Color32 baseC = C("5a9e4b"), dark = C("4a8a3f"), light = C("72b860"), flower = C("f7d9e3");
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int r = rnd.Next(100);
                    t.SetPixel(x, y, r < 10 ? dark : r < 16 ? light : baseC);
                }
            t.SetPixel(3, 11, flower);
            t.SetPixel(12, 4, flower);
            t.Apply();
            return t;
        }

        // Cerisier en fleurs (32x32 pixels = 2x2 tuiles).
        static Texture2D DrawTree()
        {
            const int S = 32;
            var t = NewTex(S, S);
            Color32 outline = C("7a3b52"), shade = C("d97a9e"), petal = C("f4a7c0"), hi = C("ffd1e0");
            Color32 trunk = C("6b4226"), trunkDark = C("4a2c19");

            // Tronc
            for (int y = 0; y < 12; y++)
                for (int x = 14; x < 18; x++)
                    t.SetPixel(x, y, x == 17 ? trunkDark : trunk);

            // Feuillage : un gros rond avec ombre en bas à droite et reflets en haut à gauche.
            Vector2 c = new Vector2(15.5f, 19.5f);
            float rad = 11.5f;
            var rnd = new System.Random(3);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > rad) continue;
                    Color32 col;
                    if (d > rad - 1f) col = outline;
                    else if ((x - c.x) * 0.6f - (y - c.y) > 5f) col = shade;
                    else if ((x - c.x) + (y - c.y) * -1f < -9f && rnd.Next(3) > 0) col = hi;
                    else col = rnd.Next(12) == 0 ? hi : petal;
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D DrawRock()
        {
            var t = NewTex(16, 16);
            Color32 outline = C("3d3d46"), dark = C("6b6b78"), mid = C("8e8e9c"), hi = C("b8b8c6");
            Vector2 c = new Vector2(7.5f, 5.5f);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - c.x) / 6.5f, dy = (y - c.y) / 4.8f;
                    float d = dx * dx + dy * dy;
                    if (d > 1f) continue;
                    Color32 col = d > 0.78f ? outline : (dx + dy < -0.5f ? hi : (dx - dy > 0.6f ? dark : mid));
                    t.SetPixel(x, y, col);
                }
            t.Apply();
            return t;
        }

        static Texture2D DrawCircle(int size)
        {
            var t = NewTex(size, size);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d); // bord adouci
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ Pack Ninja Adventure

        const string PackFolder = Root + "/Art/NinjaAdventure";
        const string CutFolder = PackFolder + "/Decoupes";

        class PackSprites
        {
            public Texture2D ninja, samuraiBlue, samuraiGreen, boar, hearts;
            public Sprite tree, tree2, bigTree, bigTree2, rock, stump, house, temple, sword, ground, bush1, bush2;
            public Sprite[] ruins;
            public AudioClip day, night;
        }

        /// <summary>Règle l'import des images du pack (pixel art net) et découpe le décor en sprites.</summary>
        static PackSprites PreparePack()
        {
            if (!File.Exists(PackFolder + "/Decor/VillageAbandonne.png")) return null;
            Directory.CreateDirectory(CutFolder);
            AssetDatabase.Refresh();

            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PackFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith(CutFolder)) ConfigurePixelTexture(path);
            }

            var village = LoadReadable(PackFolder + "/Decor/VillageAbandonne.png");
            var floor = LoadReadable(PackFolder + "/Decor/Sol.png");
            var p = new PackSprites
            {
                // Rectangles mesurés depuis le coin haut-gauche du tileset (en pixels)
                tree = Cut(village, "Arbre", 64, 96, 32, 32, new Vector2(0.5f, 0.1f)),
                tree2 = Cut(village, "Arbre2", 64, 144, 32, 32, new Vector2(0.5f, 0.1f)),
                bigTree = Cut(village, "GrandArbre", 0, 96, 64, 48, new Vector2(0.5f, 0.08f)),
                bigTree2 = Cut(village, "GrandArbre2", 0, 144, 64, 48, new Vector2(0.5f, 0.08f)),
                rock = Cut(village, "Rocher", 112, 80, 32, 32, new Vector2(0.5f, 0.12f)),
                stump = Cut(village, "Souche", 112, 112, 16, 16, new Vector2(0.5f, 0.1f)),
                house = Cut(village, "Maison", 176, 48, 48, 48, new Vector2(0.5f, 0f)),
                temple = Cut(village, "Temple", 192, 96, 64, 80, new Vector2(0.5f, 0.02f)),
                bush1 = Cut(village, "Buisson1", 64, 80, 16, 16, new Vector2(0.5f, 0.1f)),
                bush2 = Cut(village, "Buisson2", 80, 80, 16, 16, new Vector2(0.5f, 0.1f)),
                ruins = new[]
                {
                    Cut(village, "Ruine1", 0, 0, 64, 48, new Vector2(0.5f, 0.02f)),
                    Cut(village, "Ruine2", 64, 0, 64, 48, new Vector2(0.5f, 0.02f)),
                    Cut(village, "Ruine3", 128, 0, 48, 48, new Vector2(0.5f, 0.02f)),
                    Cut(village, "Ruine4", 176, 0, 48, 48, new Vector2(0.5f, 0.02f)),
                },
                ground = SaveSprite("SolHerbe", BuildGround(floor, (int)(MapHalfSize * 2f)), new Vector2(0.5f, 0.5f), false, true, folder: CutFolder),
                sword = SaveSprite("Sabre", LoadReadable(PackFolder + "/Armes/SabreEnMain.png"), new Vector2(0.5f, 1f), false, true, folder: CutFolder),
                ninja = AssetDatabase.LoadAssetAtPath<Texture2D>(PackFolder + "/Personnages/NinjaBleu.png"),
                samuraiBlue = AssetDatabase.LoadAssetAtPath<Texture2D>(PackFolder + "/Personnages/SamouraiBleu.png"),
                samuraiGreen = AssetDatabase.LoadAssetAtPath<Texture2D>(PackFolder + "/Personnages/SamouraiVert.png"),
                boar = AssetDatabase.LoadAssetAtPath<Texture2D>(PackFolder + "/Personnages/Sanglier.png"),
                hearts = AssetDatabase.LoadAssetAtPath<Texture2D>(PackFolder + "/Interface/Coeurs.png"),
                day = AssetDatabase.LoadAssetAtPath<AudioClip>(PackFolder + "/Musique/VillagePerdu.ogg"),
                night = AssetDatabase.LoadAssetAtPath<AudioClip>(PackFolder + "/Musique/Reve.ogg"),
            };
            Object.DestroyImmediate(village);
            Object.DestroyImmediate(floor);
            return p;
        }

        static void ConfigurePixelTexture(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            // Les persos doivent être lisibles par le jeu pour fabriquer les diagonales
            imp.isReadable = path.Contains("/Personnages/");
            imp.SaveAndReimport();
        }

        static Texture2D LoadReadable(string path)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            return t;
        }

        /// <param name="yTop">position depuis le HAUT de l'image (comme dans un logiciel de dessin)</param>
        static Sprite Cut(Texture2D src, string name, int x, int yTop, int w, int h, Vector2 pivot)
        {
            var t = NewTex(w, h);
            t.SetPixels(src.GetPixels(x, src.height - yTop - h, w, h));
            t.Apply();
            return SaveSprite(name, t, pivot, false, true, folder: CutFolder);
        }

        /// <summary>Sol d'herbe de toute la carte : tuiles d'herbe du pack mélangées au hasard (toujours pareil).</summary>
        static Texture2D BuildGround(Texture2D floor, int tiles)
        {
            var t = NewTex(tiles * 16, tiles * 16);
            var rnd = new System.Random(11);
            int[] xs = { 176, 192, 208, 224, 240 }; // herbe unie, puis herbe avec touffes
            int y = floor.height - 192 - 16;
            for (int ty = 0; ty < tiles; ty++)
                for (int tx = 0; tx < tiles; tx++)
                {
                    int pick = rnd.Next(100) < 72 ? 0 : 1 + rnd.Next(4);
                    t.SetPixels(tx * 16, ty * 16, 16, 16, floor.GetPixels(xs[pick], y, 16, 16));
                }
            t.Apply();
            return t;
        }

        /// <summary>Décor fixe : ruines du vieux village, temple, grands arbres et buissons.</summary>
        static void PlaceDecor(Transform parent, PackSprites pack, Material material, List<Vector2> used)
        {
            void Put(string name, Sprite s, Vector2 pos, Vector2 colliderSize, float clearance)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = s;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                sr.sharedMaterial = material;
                if (colliderSize != Vector2.zero)
                {
                    var box = go.AddComponent<BoxCollider2D>();
                    box.size = colliderSize;
                    box.offset = new Vector2(0f, colliderSize.y * 0.5f);
                }
                // Réserve la place pour que les arbres et rochers ne poussent pas dedans
                for (float dx = -clearance; dx <= clearance; dx += 1f)
                    for (float dy = -0.5f; dy <= clearance * 1.4f; dy += 1f)
                        used.Add(pos + new Vector2(dx, dy));
            }

            // Le cœur du vieux village, près du point de départ
            Put("Ruine (maison effondrée)", pack.ruins[0], new Vector2(-10f, 7f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Ruine (four et puits)", pack.ruins[1], new Vector2(-12f, -6f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Ruine (tombe du gardien)", pack.ruins[2], new Vector2(11f, -9f), new Vector2(2.4f, 1.0f), 2f);
            Put("Ruine (maison au toit percé)", pack.ruins[3], new Vector2(10f, 8f), new Vector2(2.6f, 1.2f), 2f);
            Put("Ancien temple", pack.temple, new Vector2(-2f, 13f), new Vector2(3.4f, 1.6f), 3f);

            // Hameaux abandonnés plus loin, à découvrir
            Put("Ruine (hameau de l'est)", pack.ruins[0], new Vector2(28f, 4f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Ruine (hameau de l'est)", pack.ruins[3], new Vector2(32f, -3f), new Vector2(2.6f, 1.2f), 2f);
            Put("Ruine (hameau de l'est)", pack.ruins[1], new Vector2(25f, -6f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Ruine (cimetière de l'ouest)", pack.ruins[2], new Vector2(-30f, 20f), new Vector2(2.4f, 1.0f), 2f);
            Put("Ruine (cimetière de l'ouest)", pack.ruins[2], new Vector2(-26f, 23f), new Vector2(2.4f, 1.0f), 2f);
            Put("Ruine (ferme du sud)", pack.ruins[0], new Vector2(6f, -30f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Ruine (ferme du sud)", pack.ruins[1], new Vector2(-3f, -33f), new Vector2(3.4f, 1.2f), 2.5f);
            Put("Temple de la montagne", pack.temple, new Vector2(4f, 33f), new Vector2(3.4f, 1.6f), 3f);
            Put("Temple de la forêt", pack.temple, new Vector2(-33f, -24f), new Vector2(3.4f, 1.6f), 3f);

            // Grands arbres : aux quatre coins et dispersés
            var big = new System.Random(8);
            for (int i = 0; i < 24; i++)
            {
                var p = new Vector2(big.Next(-37, 38), big.Next(-37, 36));
                if (p.magnitude < 14f) continue;
                Put("Grand arbre", i % 2 == 0 ? pack.bigTree : pack.bigTree2, p, new Vector2(1.4f, 0.8f), 2.5f);
            }

            var rnd = new System.Random(5);
            for (int i = 0; i < 120; i++)
            {
                var p = new Vector2(rnd.Next(-38, 39) + 0.5f, rnd.Next(-38, 39) + 0.5f);
                if (p.magnitude < 4f) continue;
                Put("Buisson", i % 2 == 0 ? pack.bush1 : pack.bush2, p, Vector2.zero, 0f);
            }
        }

        static void SetupPackArt(GameObject gameGo, PackSprites pack)
        {
            if (pack == null) return;
            var pa = gameGo.AddComponent<PackArt>();
            pa.ninjaBleu = pack.ninja;
            pa.samouraiBleu = pack.samuraiBlue;
            pa.samouraiVert = pack.samuraiGreen;
            pa.sanglier = pack.boar;
            pa.arbre = pack.tree;
            pa.arbre2 = pack.tree2;
            pa.rocher = pack.rock;
            pa.souche = pack.stump;
            pa.maison = pack.house;
            pa.coeurs = pack.hearts;
            pa.sabre = pack.sword;
            pa.musiqueJour = pack.day;
            pa.musiqueNuit = pack.night;
        }

        // ------------------------------------------------------------------ Scène

        static void BuildScene(int rendererIndex, PlaceholderArt art, PackSprites pack)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Matériau des sprites qui réagit aux lumières 2D (indispensable pour le cycle jour/nuit).
            var litMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitMaterialPath);
            if (litMaterial == null)
                Debug.LogWarning("[Village] Matériau Sprite-Lit-Default introuvable : le cycle jour/nuit n'assombrira pas les sprites.");

            // Lumière globale 2D (le cycle jour/nuit change sa couleur et son intensité).
            var lightGo = new GameObject("Lumière globale");
            var light = lightGo.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;

            // Sol
            var world = new GameObject("Monde").transform;
            var ground = new GameObject("Sol (herbe)");
            ground.transform.SetParent(world);
            var groundSr = ground.AddComponent<SpriteRenderer>();
            if (pack != null)
            {
                groundSr.sprite = pack.ground; // déjà de la taille de la carte
            }
            else
            {
                groundSr.sprite = art.grass;
                groundSr.drawMode = SpriteDrawMode.Tiled;
                groundSr.size = new Vector2(MapHalfSize * 2f, MapHalfSize * 2f);
            }
            groundSr.sortingOrder = -100;
            groundSr.sharedMaterial = litMaterial;

            // Bords de la carte
            var borders = new GameObject("Bords de la carte").transform;
            borders.SetParent(world);
            AddWall(borders, "Nord", new Vector2(0, MapHalfSize + 0.5f), new Vector2(MapHalfSize * 2f + 2f, 1f));
            AddWall(borders, "Sud", new Vector2(0, -MapHalfSize - 0.5f), new Vector2(MapHalfSize * 2f + 2f, 1f));
            AddWall(borders, "Est", new Vector2(MapHalfSize + 0.5f, 0), new Vector2(1f, MapHalfSize * 2f + 2f));
            AddWall(borders, "Ouest", new Vector2(-MapHalfSize - 0.5f, 0), new Vector2(1f, MapHalfSize * 2f + 2f));

            // Arbres et rochers, placés au hasard (mais toujours pareil) en laissant une clairière au centre.
            var deco = new GameObject("Décor").transform;
            deco.SetParent(world);
            var rnd = new System.Random(42);
            var used = new List<Vector2>();
            if (pack != null) PlaceDecor(deco, pack, litMaterial, used);

            var treeSprites = pack != null ? new[] { pack.tree, pack.tree2 } : new[] { art.tree };
            var rockSprite = pack != null ? pack.rock : art.rock;
            var rockCollider = pack != null ? new Vector2(1.3f, 0.6f) : new Vector2(0.8f, 0.45f);
            PlaceProps(deco, rnd, used, treeSprites, pack != null ? "Arbre" : "Cerisier", 170, 1.6f, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.2f), litMaterial, go =>
            {
                var h = go.AddComponent<Harvestable>();
                h.displayName = pack != null ? "Arbre" : "Cerisier";
                h.verb = "Couper";
                h.hitsNeeded = 3;
                h.drop = ItemId.Bois;
                h.dropMin = 2;
                h.dropMax = 4;
                h.bonusDrop = ItemId.GraineLune; // les cerisiers magiques donnent parfois des graines de fleur de lune
                h.bonusChance = 0.15f;
                h.respawnSeconds = 180f;
                h.leaveStump = true;
            });
            PlaceProps(deco, rnd, used, new[] { rockSprite }, "Rocher", 75, pack != null ? 1.8f : 1.0f, rockCollider, new Vector2(0f, rockCollider.y * 0.5f), litMaterial, go =>
            {
                var h = go.AddComponent<Harvestable>();
                h.displayName = "Rocher";
                h.verb = "Casser";
                h.hitsNeeded = 4;
                h.drop = ItemId.Pierre;
                h.dropMin = 2;
                h.dropMax = 3;
                h.bonusDrop = ItemId.GraineRadis;
                h.bonusChance = 0.1f;
                h.respawnSeconds = 240f;
            });

            // Joueur
            var player = new GameObject("Joueur");
            player.tag = "Player";
            var body = new GameObject("Corps");
            body.transform.SetParent(player.transform, false);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = art.player;
            bodySr.spriteSortPoint = SpriteSortPoint.Pivot;
            bodySr.sharedMaterial = litMaterial;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var col = player.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.6f, 0.3f);
            col.offset = new Vector2(0f, 0.15f);
            var motor = player.AddComponent<PlayerMotor>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<Inventory>();
            var interactor = player.AddComponent<PlayerInteractor>();
            // Le perso est dessiné et animé par le jeu (marche dans 4 directions) d'après son apparence
            var visual = player.AddComponent<CharacterVisual>();
            visual.target = bodySr;
            visual.motor = motor;
            // Combat : vie en cœurs et coup de sabre
            player.AddComponent<Village.Combat.PlayerHealth>();
            player.AddComponent<Village.Combat.PlayerCombat>();

            // Caméra pixel-perfect
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = RefHeight / (float)PPU / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = C("2e4a2a");
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            var camData = cam.GetUniversalAdditionalCameraData();
            if (rendererIndex >= 0)
                camData.SetRenderer(rendererIndex);
            camGo.AddComponent<AudioListener>();

            var ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PPU;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.None;

            var follow = camGo.AddComponent<CameraFollow2D>();
            follow.target = player.transform;
            follow.useBounds = true;
            follow.bounds = new Rect(-MapHalfSize, -MapHalfSize, MapHalfSize * 2f, MapHalfSize * 2f);

            // Interface : joystick tactile pour mobile
            var mobile = BuildMobileUI(art.circle);

            // Objet "Jeu" : le temps, l'interface, la construction, la création du perso…
            var gameGo = new GameObject("Jeu");
            SetupPackArt(gameGo, pack);
            var game = gameGo.AddComponent<VillageGame>();
            game.spriteLitMaterial = litMaterial;
            game.mapHalfSize = MapHalfSize;
            game.player = interactor;

            var cycle = gameGo.AddComponent<DayNightCycle>();
            cycle.globalLight = light;

            var hud = gameGo.AddComponent<HUD>();
            hud.player = interactor;
            hud.mobileControls = mobile;

            gameGo.AddComponent<BuildMode>().player = interactor;
            var creator = gameGo.AddComponent<CharacterCreatorUI>();
            creator.character = visual;
            gameGo.AddComponent<FullscreenToggle>();

            // Sons et musique, villageois + esprit-renard, boutique, sauvegarde, menus
            gameGo.AddComponent<Village.Audio.AudioManager>();
            gameGo.AddComponent<Village.Villagers.VillageManager>().player = interactor;
            gameGo.AddComponent<ShopUI>();
            gameGo.AddComponent<Village.Save.SaveSystem>().player = interactor;
            gameGo.AddComponent<GameMenus>().creator = creator;
            gameGo.AddComponent<Village.Combat.YokaiSpawner>().player = interactor;
            // Coop en ligne : la connexion, et ce que les joueurs se disent
            gameGo.AddComponent<Village.Network.NetSession>();
            gameGo.AddComponent<Village.Network.NetSync>().player = interactor;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Selection.activeGameObject = player;
        }

        static void AddWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Mur " + name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = size;
        }

        static void PlaceProps(Transform parent, System.Random rnd, List<Vector2> used, Sprite[] sprites, string name,
            int count, float minSpacing, Vector2 colliderSize, Vector2 colliderOffset, Material material, System.Action<GameObject> configure)
        {
            int placed = 0, tries = 0;
            float limit = MapHalfSize - 1.5f;
            while (placed < count && tries++ < count * 50)
            {
                var p = new Vector2(
                    Mathf.Round(((float)rnd.NextDouble() * 2f - 1f) * limit),
                    Mathf.Round(((float)rnd.NextDouble() * 2f - 1f) * limit));
                if (p.magnitude < 5f) continue; // clairière autour du point de départ
                bool tooClose = false;
                foreach (var u in used)
                    if (Vector2.Distance(u, p) < minSpacing + 0.5f) { tooClose = true; break; }
                if (tooClose) continue;

                used.Add(p);
                var go = new GameObject($"{name} {placed + 1}");
                go.transform.SetParent(parent);
                go.transform.position = p;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprites[rnd.Next(sprites.Length)];
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                sr.sharedMaterial = material;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = colliderSize;
                box.offset = colliderOffset;
                configure?.Invoke(go);
                placed++;
            }
        }

        static MobileControls BuildMobileUI(Sprite circle)
        {
            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var root = new GameObject("Contrôles tactiles", typeof(RectTransform));
            root.transform.SetParent(canvasGo.transform, false);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = rootRt.offsetMax = Vector2.zero;

            var bg = new GameObject("Joystick (fond)", typeof(RectTransform));
            bg.transform.SetParent(root.transform, false);
            var bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = bgRt.anchorMax = Vector2.zero;
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchoredPosition = new Vector2(260, 260);
            bgRt.sizeDelta = new Vector2(300, 300);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = circle;
            bgImg.color = new Color(1f, 1f, 1f, 0.25f);
            bgImg.raycastTarget = false;

            var knob = new GameObject("Joystick", typeof(RectTransform));
            knob.transform.SetParent(bg.transform, false);
            var knobRt = (RectTransform)knob.transform;
            knobRt.anchorMin = knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.sizeDelta = new Vector2(140, 140);
            var knobImg = knob.AddComponent<Image>();
            knobImg.sprite = circle;
            knobImg.color = new Color(1f, 1f, 1f, 0.6f);
            var stick = knob.AddComponent<OnScreenStick>();
            stick.controlPath = "<Gamepad>/leftStick"; // imite le stick gauche : déjà relié à l'action Move
            stick.movementRange = 100f;
            stick.behaviour = OnScreenStick.Behaviour.RelativePositionWithStaticOrigin;

            var mobile = canvasGo.AddComponent<MobileControls>();
            mobile.controlsRoot = root;

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
            return mobile;
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
