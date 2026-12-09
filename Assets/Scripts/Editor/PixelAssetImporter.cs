using UnityEditor;
using UnityEngine;

namespace Dangal.Editor
{
    /// <summary>
    /// Enforces pixel-art import settings on all sprites in Assets/Resources/Art/:
    /// Alpha Is Transparency ON, sRGB ON, Point filter, Uncompressed, Tight mesh.
    /// </summary>
    public class PixelAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace("\\", "/").Contains("Assets/Resources/Art/"))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.Tight;
            settings.spriteMode = (int)SpriteImportMode.Single;
            importer.SetTextureSettings(settings);
        }
    }
}
