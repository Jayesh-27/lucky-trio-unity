using UnityEditor;
using UnityEngine;

namespace LuckyTrio.Editor
{
    // Preserve the supplied PNGs verbatim. Use point sampling for the pixel art, but
    // keep the high-resolution cabinet, highlights and panels smooth when scaled.
    internal sealed class ArtImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") && !assetPath.StartsWith("Assets/UI/FX/"))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            // The same artwork appears at reel size and on the much smaller payout strip.
            bool filtered = assetPath.StartsWith("Assets/UI/FX/") || assetPath.StartsWith("Assets/Art/Theatre/Symbols/") ||
                          assetPath == "Assets/Art/Theatre/BigWin.png";
            importer.mipmapEnabled = filtered;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = assetPath.Contains("/slot-symbol") || assetPath.Contains("/slot-machine")
                ? FilterMode.Point : FilterMode.Bilinear;
            if (filtered) importer.filterMode = FilterMode.Trilinear;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
