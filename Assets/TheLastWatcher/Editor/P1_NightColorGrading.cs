using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P1 — создаёт Volume Profile ночной цветокоррекции и добавляет Volume-объект в сцену.
    /// После запуска добавь компонент ReserveNightVolume на объект с ReserveDayNight.
    /// </summary>
    public static class P1_NightColorGrading
    {
        private const string ProfilePath = "Assets/Settings/LastWatch/Reserve-NightColor.asset";
        private const string VolumeObjectName = "Night Color Volume";

        [MenuItem("Tools/The Last Watch/P1 — Night Color Grading")]
        public static void Apply()
        {
            var profile = CreateOrUpdateProfile();
            SetupSceneVolume(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[P1] Night color grading: profile saved to " + ProfilePath + ", scene volume ready.");
        }

        internal static VolumeProfile CreateOrUpdateProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            // Cold cinematic look: desaturated, slightly underexposed, blue-tinted, vignetted.
            var color = profile.TryGet<ColorAdjustments>(out var ca) ? ca : profile.Add<ColorAdjustments>();
            color.active = true;
            color.postExposure.overrideState = true;
            color.postExposure.value = -0.35f;
            color.contrast.overrideState = true;
            color.contrast.value = 18f;
            color.colorFilter.overrideState = true;
            color.colorFilter.value = new Color(0.84f, 0.90f, 1.0f); // cool moonlight tint
            color.saturation.overrideState = true;
            color.saturation.value = -28f;

            var vig = profile.TryGet<Vignette>(out var v) ? v : profile.Add<Vignette>();
            vig.active = true;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.28f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.4f;

            var grain = profile.TryGet<FilmGrain>(out var fg) ? fg : profile.Add<FilmGrain>();
            grain.active = true;
            grain.type.overrideState = true;
            grain.type.value = FilmGrainLookup.Thin1;
            grain.intensity.overrideState = true;
            grain.intensity.value = 0.14f;
            grain.response.overrideState = true;
            grain.response.value = 0.8f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void SetupSceneVolume(VolumeProfile profile)
        {
            var existing = GameObject.Find(VolumeObjectName);
            if (existing == null)
            {
                existing = new GameObject(VolumeObjectName);
                GameObjectUtility.EnsureUniqueNameForSibling(existing);
                Undo.RegisterCreatedObjectUndo(existing, "Create Night Color Volume");
            }

            var vol = existing.GetComponent<Volume>() ?? existing.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            vol.weight = 0f; // ReserveNightVolume will animate this at runtime
            vol.sharedProfile = profile;

            EditorUtility.SetDirty(existing);
            Debug.Log("[P1] Scene volume '" + VolumeObjectName + "' weight=0 (runtime component will drive it).");
        }
    }
}
