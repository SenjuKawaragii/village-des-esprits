using UnityEditor;
using UnityEngine;

namespace Village.EditorTools
{
    /// <summary>
    /// Les images du pack complet Ninja Adventure rangées dans Resources/NinjaPack sont importées en pixel art :
    /// sprite net, 16 pixels = 1 case, lisible par le jeu (pour les diagonales et la parcelle arrosée).
    /// Icônes d'objets : centrées. Décor et villageois : pied en bas au centre.
    /// </summary>
    class NinjaPackImport : AssetPostprocessor
    {
        const string Folder = "Assets/Village/Resources/NinjaPack/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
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
            settings.spriteAlignment = (int)(assetPath.StartsWith(Folder + "Objets/") ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
