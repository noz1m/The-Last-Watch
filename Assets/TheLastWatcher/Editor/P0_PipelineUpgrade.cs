using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P0 upgrade 3/3: Upgrades URP pipeline settings for Unity 6.6.
    ///
    /// Changes applied to Assets/Settings/UniversalRP.asset via SerializedObject
    /// (safe to apply while the editor is running — does not hand-edit YAML):
    ///
    ///   Shadow Cascades       2  → 4    (smoother shadow transitions in the forest)
    ///   Shadow Distance       66 → 110  (covers entire reserve visible from the tower)
    ///   Cascade splits        [0.35] → [0.07, 0.20, 0.47]  (tight near, wide far)
    ///   Additional light shadows OFF → ON  (campfire/workstation cast shadows)
    ///   Reflection probe blending  OFF → ON  (interior/exterior transition at tower door)
    ///   GPU Resident Drawer   OFF → InstancedDrawing  (Unity 6.4+ — reduces CPU draw calls)
    ///   GPU Occlusion culling OFF → ON  (pairs with GPU Resident Drawer)
    ///   Soft shadow quality   Medium → High
    /// </summary>
    public static class P0_PipelineUpgrade
    {
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";

        [MenuItem("Tools/The Last Watch/P0 — 3: Upgrade pipeline settings")]
        public static void Apply()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline) { Debug.LogError("P0 Pipeline: asset not found at " + PipelinePath); return; }

            var so = new SerializedObject(pipeline);

            // ── Shadow quality ──────────────────────────────────────────────
            var beforeCascades = so.FindProperty("m_ShadowCascadeCount").intValue;
            var beforeDist     = pipeline.shadowDistance;

            so.FindProperty("m_ShadowCascadeCount").intValue   = 4;
            so.FindProperty("m_ShadowDistance").floatValue     = 110f;

            // 4-cascade split: 7 % / 20 % / 47 % / rest.
            // Tight near cascade keeps crisp shadows on the desk and player hands;
            // wide far cascade covers the full visible forest from the tower window.
            so.FindProperty("m_Cascade4Split").vector4Value    = new Vector4(0.07f, 0.20f, 0.47f, 0f);
            so.FindProperty("m_CascadeBorder").floatValue      = 0.08f;

            // Shadow bias — tighten to reduce Peter-Panning on the forest floor.
            so.FindProperty("m_ShadowDepthBias").floatValue    = 0.6f;
            so.FindProperty("m_ShadowNormalBias").floatValue   = 0.6f;

            // Soft shadow quality: 0=Disabled, 1=Low, 2=Medium, 3=High
            so.FindProperty("m_SoftShadowQuality").intValue    = 3;   // High

            // ── Additional lights ───────────────────────────────────────────
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue    = true;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 1024;
            // Per-object limit: 4 is the URP default; keep it to avoid overdraw.
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue      = 4;

            // ── Reflection probes ────────────────────────────────────────────
            so.FindProperty("m_ReflectionProbeBlending").boolValue = true;

            // ── GPU Resident Drawer (Unity 6.4+) ─────────────────────────────
            // 0=Disabled, 1=InstancedDrawing, 2=InstancedCulling
            // InstancedDrawing merges non-forest draw calls on the GPU without
            // changing culling, so it is safe to enable even with custom shaders
            // that don't declare DOTS_INSTANCING_ON.
            so.FindProperty("m_GPUResidentDrawerMode").intValue               = 1;
            so.FindProperty("m_GPUResidentDrawerEnableOcclusionCullingInCameras").boolValue = true;
            // Skip meshes that cover < 0.4 % screen: they're not worth the overhead.
            so.FindProperty("m_SmallMeshScreenPercentage").floatValue         = 0.4f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);
            AssetDatabase.SaveAssetIfDirty(pipeline);

            Debug.Log(
                $"P0 PIPELINE UPGRADE DONE —\n" +
                $"  Shadow cascades: {beforeCascades} → 4\n" +
                $"  Shadow distance: {beforeDist:F0} → 110 m\n" +
                $"  Cascade splits:  7 % / 20 % / 47 %\n" +
                $"  Soft shadows:    High\n" +
                $"  Additional light shadows: ON (1024)\n" +
                $"  Reflection probe blending: ON\n" +
                $"  GPU Resident Drawer: InstancedDrawing + GPU occlusion culling\n" +
                $"Run 'Tools → The Last Watch → P0 — 2' again to rebake occlusion with the new settings.");
        }
    }
}
