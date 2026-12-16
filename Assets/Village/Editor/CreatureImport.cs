using UnityEditor;
using UnityEngine;

namespace Village.EditorTools
{
    /// <summary>
    /// Les images posées dans Art/Creatures sont importées en pixel art, comme le reste du jeu :
    /// sprite net (pas de flou), 16 pixels = 1 case, pied de la créature en bas au centre.
    /// </summary>
    class CreatureImport : AssetPostprocessor
    {
        const string Folder = "Assets/Village/Art/Creatures/";
        const string GameFolder = "Assets/Village/Resources/Creatures/"; // planches chargées par le jeu (Kagetsuki…)
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) && !assetPath.StartsWith(GameFolder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
        }
    }
}
