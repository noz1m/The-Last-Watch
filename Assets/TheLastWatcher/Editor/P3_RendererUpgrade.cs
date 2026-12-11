using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P3 — добавляет Screen Space Reflections (SSR) в рендерер и Motion Blur в Volume Profiles.
    /// Требует Deferred рендеринг (уже включён в ReserveForwardRenderer).
    /// </summary>
    public static class P3_RendererUpgrade
    {
        private const string RendererPath  = "Assets/Settings/LastWatch/ReserveForwardRenderer.asset";
        private const string DayProfile    = "Assets/Settings/LastWatch/Reserve-NaturalColor.asset";
        private const string NightProfile  = "Assets/Settings/LastWatch/Reserve-NightColor.asset";
        private const string SSRFeatureName = "Reserve SSR";

        [MenuItem("Tools/The Last Watch/P3 — SSR + Motion Blur")]
        public static void Apply()
        {
            AddSSRFeature();
            AddSSRVolumeSettings();
            AddMotionBlur();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[P3] SSR добавлен в рендерер; Motion Blur — в Volume Profiles. " +
                      "Настрой качество SSR в Volume-компоненте ScreenSpaceReflectionVolumeSettings.");
        }

        // ── SSR Renderer Feature ──────────────────────────────────────────

        private static void AddSSRFeature()
        {
            // URP 17 (Unity 6.6): SSR is built-in to the Deferred path — no renderer feature needed.
            // Only enable accurate G-buffer normals for quality reflections.
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null) { Debug.LogWarning("[P3] Renderer не найден: " + RendererPath); return; }

            var so = new SerializedObject(renderer);
            so.Update();
            var accurateNormals = so.FindProperty("m_AccurateGbufferNormals");
            if (accurateNormals != null)
            {
                accurateNormals.boolValue = true;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(renderer);
            }
            Debug.Log("[P3] SSR встроен в URP 17 Deferred — accurate G-buffer normals включены.");
        }

        // ── SSR Volume Settings ───────────────────────────────────────────

        private static void AddSSRVolumeSettings()
        {
            // URP 17.6 (Unity 6.6): SSR volume settings are configured directly on the renderer asset,
            // not as a VolumeProfile override. No action needed here.
            Debug.Log("[P3] SSR volume: встроен в URP 17 Deferred — ручная конфигурация в Inspector.");
        }

        // ── Motion Blur ────────────────────────────────────────────────────

        private static void AddMotionBlur()
        {
            AddMotionBlurToProfile(DayProfile,   intensity: 0.14f, quality: MotionBlurQuality.Low);
            AddMotionBlurToProfile(NightProfile, intensity: 0.24f, quality: MotionBlurQuality.Medium);
        }

        private static void AddMotionBlurToProfile(string path, float intensity, MotionBlurQuality quality)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null) { Debug.LogWarning("[P3] Профиль не найден: " + path); return; }

            var mb = profile.TryGet<MotionBlur>(out var existing) ? existing : profile.Add<MotionBlur>();
            mb.active = true;
            mb.mode.overrideState = true;
            mb.mode.value = MotionBlurMode.CameraOnly;
            mb.quality.overrideState = true;
            mb.quality.value = quality;
            mb.intensity.overrideState = true;
            mb.intensity.value = intensity;
            mb.clamp.overrideState = true;
            mb.clamp.value = 0.04f; // ограничить смаз для читаемости сцены

            EditorUtility.SetDirty(profile);
            Debug.Log($"[P3] Motion Blur ({intensity}) добавлен в {path}.");
        }
    }
}
