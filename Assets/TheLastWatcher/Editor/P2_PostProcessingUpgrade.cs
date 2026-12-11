using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P2 — поднимает постобработку до кинематографического уровня.
    /// День: ACES-тонмаппинг, глубина резкости (Гаусс), чуть теплее.
    /// Ночь: хроматическая аберрация + дисторсия объектива (эффект охранной камеры).
    /// </summary>
    public static class P2_PostProcessingUpgrade
    {
        private const string DayProfile   = "Assets/Settings/LastWatch/Reserve-NaturalColor.asset";
        private const string NightProfile = "Assets/Settings/LastWatch/Reserve-NightColor.asset";

        [MenuItem("Tools/The Last Watch/P2 — Post-Processing Upgrade")]
        public static void Apply()
        {
            UpgradeDay();
            UpgradeNight();
            AssetDatabase.SaveAssets();
            Debug.Log("[P2] Post-processing upgrade applied to day and night profiles.");
        }

        private static void UpgradeDay()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DayProfile);
            if (profile == null) { Debug.LogWarning("[P2] Day profile not found: " + DayProfile); return; }

            // Switch to ACES for more punch and natural roll-off vs flat Neutral.
            var tm = profile.TryGet<Tonemapping>(out var t) ? t : profile.Add<Tonemapping>();
            tm.active = true;
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.ACES;

            // Warmer, more saturated day: golden-hour feel.
            var ca = profile.TryGet<ColorAdjustments>(out var c) ? c : profile.Add<ColorAdjustments>();
            ca.active = true;
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.08f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 14f;
            ca.colorFilter.overrideState = true;
            ca.colorFilter.value = new Color(1.0f, 0.97f, 0.90f); // warm afternoon tint
            ca.saturation.overrideState = true;
            ca.saturation.value = 8f;

            // Subtle depth of field: background softens beyond the watchtower.
            var dof = profile.TryGet<DepthOfField>(out var d) ? d : profile.Add<DepthOfField>();
            dof.active = true;
            dof.mode.overrideState = true;
            dof.mode.value = DepthOfFieldMode.Gaussian;
            dof.gaussianStart.overrideState = true;
            dof.gaussianStart.value = 55f;      // sharp up to 55 m
            dof.gaussianEnd.overrideState = true;
            dof.gaussianEnd.value = 220f;        // fully blurred at 220 m
            dof.gaussianMaxRadius.overrideState = true;
            dof.gaussianMaxRadius.value = 1.0f;  // conservative — legible at distance

            EditorUtility.SetDirty(profile);
            Debug.Log("[P2] Day profile: ACES, DoF(55-220m), warm tint.");
        }

        private static void UpgradeNight()
        {
            // Night profile may not exist yet — create it if needed using P1 logic.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfile);
            if (profile == null)
            {
                profile = P1_NightColorGrading.CreateOrUpdateProfile();
            }

            // Chromatic aberration: colour fringing of a cheap surveillance lens.
            var chr = profile.TryGet<ChromaticAberration>(out var ch) ? ch : profile.Add<ChromaticAberration>();
            chr.active = true;
            chr.intensity.overrideState = true;
            chr.intensity.value = 0.22f;

            // Barrel lens distortion: surveillance fisheye feel.
            var ld = profile.TryGet<LensDistortion>(out var l) ? l : profile.Add<LensDistortion>();
            ld.active = true;
            ld.intensity.overrideState = true;
            ld.intensity.value = -0.12f;   // negative = barrel (outward bow)
            ld.xMultiplier.overrideState = true;
            ld.xMultiplier.value = 0.9f;
            ld.yMultiplier.overrideState = true;
            ld.yMultiplier.value = 0.9f;

            EditorUtility.SetDirty(profile);
            Debug.Log("[P2] Night profile: chromatic aberration + barrel distortion.");
        }
    }
}
