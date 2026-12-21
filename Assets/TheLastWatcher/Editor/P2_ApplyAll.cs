using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P2 — все улучшения второго уровня + сборка macOS одной кнопкой.
    /// </summary>
    public static class P2_ApplyAll
    {
        private static string BuildPath => global::TheLastWatcher.MapGen.AutonomousBuildMac.DesktopPath;

        [MenuItem("Tools/The Last Watch/P2 — Apply ALL")]
        public static void Apply()
        {
            // 1. Ночная цветокоррекция (создаёт профиль если ещё не было P1).
            P1_NightColorGrading.Apply();

            // 2. ACES-тонмаппинг + DoF для дня, аберрация + дисторсия для ночи.
            P2_PostProcessingUpgrade.Apply();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[P2] Apply ALL завершён. " +
                "Шейдер воды: Gerstner-волны + каустики + береговая пена. " +
                "Постобработка: ACES день / охранная камера ночь. " +
                "Шейдер ReserveFoliage.shader: ветер доступен для материалов подлеска. " +
                "ReserveWindDriver.cs: добавь на объект WindZone в сцене.");
        }

        [MenuItem("Tools/The Last Watch/P2 — Build macOS")]
        public static void BuildMac()
        {
            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[Build] ✓ macOS сборка: {BuildPath}  ({report.summary.totalSize / 1_048_576} MB)");
            else
                Debug.LogError($"[Build] ✗ Ошибка сборки: {report.summary.result}  ({report.summary.totalErrors} ошибок)");
        }

        [MenuItem("Tools/The Last Watch/P2 — Apply ALL + Build macOS")]
        public static void ApplyAndBuild()
        {
            Apply();
            BuildMac();
        }

        private static string[] GetEnabledScenes()
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) scenes.Add(scene.path);
            return scenes.ToArray();
        }
    }
}
