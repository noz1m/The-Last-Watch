using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace TheLastWatch.Branding.Editor
{
    /// <summary>
    /// Assigns the game logo as the application icon (default + Standalone: macOS / Windows / Linux).
    /// </summary>
    public static class AppIconSetup
    {
        private const string IconPath = "Assets/Project/Branding/AppIcon.png";

        /// <summary>Configures the icon texture import and writes it into Player Settings.</summary>
        [MenuItem("Tools/The Last Watch/Apply App Icon")]
        public static void Apply()
        {
            if (AssetImporter.GetAtPath(IconPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.isReadable = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogError("[AppIcon] Icon texture not found: " + IconPath);
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone,
                Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Any);

            AssetDatabase.SaveAssets();
            Debug.Log($"[AppIcon] Applied {IconPath} as default and Standalone icon ({sizes.Length} sizes).");
        }

        /// <summary>Batchmode entry: apply the icon, then run the safe macOS build + desktop deploy.</summary>
        public static void ApplyAndBuildMac()
        {
            Apply();
            TheLastWatcher.MapGen.AutonomousBuildMac.BuildAndDeploy();
        }
    }
}
