#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ProjectAether.EditorTools
{
    /// <summary>
    /// Enforces Project Aether's cross-platform texture budgets automatically on import:
    /// Mobile -> ASTC 6x6 (ASTC 4x4 for UI), PC/Windows -> BC7, max resolution 2048px.
    /// </summary>
    public class TextureBudgetPostprocessor : AssetPostprocessor
    {
        private const string PROJECT_ART_ROOT = "Assets/_Project/Art/";
        private const string UI_PATH_SEGMENT = "/UI/";
        private const int MAX_WORLD_RES = 2048;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PROJECT_ART_ROOT)) return;

            var importer = (TextureImporter)assetImporter;
            bool isUi = assetPath.Contains(UI_PATH_SEGMENT);

            if (importer.maxTextureSize > MAX_WORLD_RES)
            {
                importer.maxTextureSize = MAX_WORLD_RES;
                Debug.LogWarning($"[TextureBudget] Clamped '{assetPath}' to {MAX_WORLD_RES}px.");
            }

            if (isUi)
            {
                importer.mipmapEnabled = false;
            }

            ApplyPlatformOverride(importer, "Android", isUi ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6);
            ApplyPlatformOverride(importer, "iPhone", isUi ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6);
            ApplyPlatformOverride(importer, "Standalone", TextureImporterFormat.BC7);
        }

        private static void ApplyPlatformOverride(TextureImporter importer, string platform, TextureImporterFormat format)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            if (settings.overridden && settings.format == format) return;

            settings.overridden = true;
            settings.format = format;
            importer.SetPlatformTextureSettings(settings);
        }
    }
}
#endif
