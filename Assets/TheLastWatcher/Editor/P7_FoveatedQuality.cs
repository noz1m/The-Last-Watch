using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P7 — Gaze-directed dynamic quality system.
    ///
    /// What this does:
    ///   1. Adds ReserveFoveatedRenderer to the scene (or Weather System if present).
    ///   2. Enables URP Mipmap Streaming and tuned Quality presets.
    ///   3. Sets aggressive Frustum + Occlusion Culling parameters on the main camera.
    ///   4. Writes a _FocusWorldPoint / _FocusRadius / _GazeLodBias global that any
    ///      shader can sample to boost local detail near the gaze point.
    ///
    /// Run once; subsequent runs update the existing component safely.
    /// </summary>
    public static class P7_FoveatedQuality
    {
        private static string BuildPath => global::TheLastWatcher.MapGen.AutonomousBuildMac.DesktopPath;
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/P7 — Foveated Quality Setup")]
        public static void Apply()
        {
            try
            {
                AttachFoveatedRenderer();
                TuneQualitySettings();
                TuneCameraClipping();
                AssetDatabase.SaveAssets();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Debug.Log("[P7] Foveated quality system installed. " +
                    "Runtime: ReserveFoveatedRenderer adjusts LOD Bias + Shadow Distance every frame.");
            }
            catch (Exception e)
            {
                Debug.LogError("[P7] Error: " + e.Message + "\n" + e.StackTrace);
            }
        }

        [MenuItem("Tools/The Last Watch/P7 — Build macOS")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes           = new[] { ScenePath },
                locationPathName = BuildPath,
                target           = BuildTarget.StandaloneOSX,
                options          = BuildOptions.None,
            });
            Debug.Log(report.summary.result == BuildResult.Succeeded
                ? $"[P7] macOS build succeeded: {BuildPath}"
                : $"[P7] Build failed: {report.summary.result}");
        }

        [MenuItem("Tools/The Last Watch/P7 — Apply ALL + Build macOS")]
        public static void ApplyAndBuild() { Apply(); BuildMac(); }

        // ── Step 1: attach the runtime component ──────────────────────────────────

        private static void AttachFoveatedRenderer()
        {
            // Prefer the Weather System root so it co-locates with other managers.
            // Fall back to any existing host, or create a dedicated object.
            GameObject host = GameObject.Find("Weather System")
                           ?? GameObject.Find("GameCompositionRoot")
                           ?? GameObject.Find("GameManager");

            if (host == null)
            {
                host = new GameObject("Reserve Quality Manager");
                Undo.RegisterCreatedObjectUndo(host, "Create Quality Manager");
                Debug.Log("[P7] Created 'Reserve Quality Manager' GameObject.");
            }

            if (!host.TryGetComponent<TheLastWatch.Networking.Bootstrap.ReserveFoveatedRenderer>(out _))
            {
                Undo.AddComponent<TheLastWatch.Networking.Bootstrap.ReserveFoveatedRenderer>(host);
                Debug.Log($"[P7] ✓ ReserveFoveatedRenderer added to '{host.name}'.");
            }
            else
            {
                Debug.Log("[P7] ReserveFoveatedRenderer already present — values kept.");
            }
        }

        // ── Step 2: tune global quality settings ──────────────────────────────────

        private static void TuneQualitySettings()
        {
            // LOD Bias is controlled at runtime by the component; set a good
            // baseline here so scenes opened in the Editor also look good.
            QualitySettings.lodBias          = 2.0f;
            QualitySettings.maximumLODLevel  = 0;         // never force a lower LOD cap

            // Anisotropic filtering: Forced On ensures the forest floor and terrain
            // look sharp even at oblique angles without per-object setup.
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

            // Soft particles need a depth buffer; URP uses it already.
            QualitySettings.softParticles = true;

            // Realtime reflection: 2048 resolution for the water SSR fallback cube.
            QualitySettings.realtimeReflectionProbes = true;

            // Mipmap streaming defaults (component also sets these at Awake,
            // but setting them here ensures they persist in Editor mode too).
            QualitySettings.streamingMipmapsActive            = true;
            QualitySettings.streamingMipmapsAddAllCameras     = true;
            QualitySettings.streamingMipmapsRenderersPerFrame = 512;
            QualitySettings.streamingMipmapsMaxLevelReduction = 1;

            // Shadows: 4 cascades already set by P0; reinforce max resolution here.
            QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.shadowProjection = ShadowProjection.CloseFit;

            Debug.Log("[P7] ✓ Quality Settings tuned: LOD Bias 2.0, AF Forced, Mip Streaming active.");
        }

        // ── Step 3: camera near/far clip + occlusion ──────────────────────────────

        private static void TuneCameraClipping()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                // Find any camera in the scene
                cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
                if (cam == null) { Debug.LogWarning("[P7] No camera found — skipping clip plane tuning."); return; }
            }

            // Near clip: 0.15 m balances z-fighting avoidance with desk-level close-ups.
            // Far clip:  2500 m — terrain is 1–2 km; sky box renders at infinity.
            const float nearClip = 0.15f;
            const float farClip  = 2500f;

            if (Math.Abs(cam.nearClipPlane - nearClip) > 0.01f ||
                Math.Abs(cam.farClipPlane  - farClip)  > 1f)
            {
                Undo.RecordObject(cam, "Tune Camera Clip Planes");
                cam.nearClipPlane = nearClip;
                cam.farClipPlane  = farClip;
                EditorUtility.SetDirty(cam);
                Debug.Log($"[P7] ✓ Camera clip planes: near={nearClip} far={farClip}");
            }

            // Ensure occlusion culling is on for the camera (Occlusion data was baked in P0).
            if (!cam.useOcclusionCulling)
            {
                Undo.RecordObject(cam, "Enable Occlusion Culling");
                cam.useOcclusionCulling = true;
                EditorUtility.SetDirty(cam);
                Debug.Log("[P7] ✓ Camera occlusion culling enabled.");
            }

            // Additional URP camera data: set render type to Base if not already set.
            if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var urpData))
            {
                Undo.RecordObject(urpData, "Tune URP Camera Data");

                // Depth Priming: improves occlusion accuracy in Deferred.
                urpData.renderShadows    = true;
                urpData.requiresDepthTexture  = true;
                urpData.requiresColorTexture  = false; // avoid an extra blit unless needed
                EditorUtility.SetDirty(urpData);
                Debug.Log("[P7] ✓ URP camera: depth texture on, color texture off (saves one blit).");
            }
        }
    }
}
