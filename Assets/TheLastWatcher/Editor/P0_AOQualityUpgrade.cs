using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P0 upgrade 1/3: Bumps ambient occlusion quality for large-scale nature scenes.
    /// Current settings were tuned for tight indoor geometry; a forest with 10+ metre
    /// tree roots and boulder groupings needs a larger radius and higher sample count.
    ///
    /// Changes:
    ///   Radius       0.55 → 1.1   (AO reaches base of trees / boulders)
    ///   Samples      1    → 2     (Low → Medium quality)
    ///   NormalSamples 0   → 1     (Low → Medium, reduces halos on foliage silhouettes)
    /// </summary>
    public static class P0_AOQualityUpgrade
    {
        private const string RendererPath = "Assets/Settings/LastWatch/ReserveForwardRenderer.asset";

        [MenuItem("Tools/The Last Watch/P0 — 1: Upgrade AO quality")]
        public static void Apply()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!renderer) { Debug.LogError("P0 AO: renderer asset not found at " + RendererPath); return; }

            var feature = renderer.rendererFeatures.FirstOrDefault(f => f.name == "Reserve ambient occlusion");
            if (!feature) { Debug.LogError("P0 AO: 'Reserve ambient occlusion' feature not found in renderer."); return; }

            var ao = new SerializedObject(feature);
            var settings = ao.FindProperty("m_Settings");

            var before = new
            {
                Radius  = settings.FindPropertyRelative("Radius").floatValue,
                Samples = settings.FindPropertyRelative("Samples").intValue,
                NormalS = settings.FindPropertyRelative("NormalSamples").intValue,
            };

            // Radius 1.1 covers tree root spread (~2 m) and boulder faces (~1.5 m) at half-AO distance.
            settings.FindPropertyRelative("Radius").floatValue      = 1.1f;
            // Samples enum: 0=Low, 1=Medium, 2=High (URP ScreenSpaceAmbientOcclusionSettings.AOSampleOption)
            settings.FindPropertyRelative("Samples").intValue        = 1;   // Medium
            // NormalSamples enum: 0=Low, 1=Medium, 2=High
            settings.FindPropertyRelative("NormalSamples").intValue  = 1;   // Medium

            ao.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssetIfDirty(renderer);

            Debug.Log($"P0 AO UPGRADE DONE — Radius {before.Radius:F2}→1.1, " +
                      $"Samples {before.Samples}→1 (Medium), NormalSamples {before.NormalS}→1 (Medium).");
        }
    }
}
