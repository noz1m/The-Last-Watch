using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P3 — SSR, Motion Blur, Weather System + macOS билд.
    /// </summary>
    public static class P3_ApplyAll
    {
        private static string BuildPath => global::TheLastWatcher.MapGen.AutonomousBuildMac.DesktopPath;

        [MenuItem("Tools/The Last Watch/P3 — Apply ALL")]
        public static void Apply()
        {
            P3_RendererUpgrade.Apply();
            P3_WeatherSetup.Apply();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[P3] Apply ALL завершён: SSR + Motion Blur + Weather System. " +
                "Теперь запусти P3 — Build macOS.");
        }

        [MenuItem("Tools/The Last Watch/P3 — Build macOS")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            });

            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[Build] ✓ macOS: {BuildPath}  ({report.summary.totalSize / 1_048_576} MB)");
            else
                Debug.LogError($"[Build] ✗ {report.summary.result}: {report.summary.totalErrors} ошибок");
        }

        [MenuItem("Tools/The Last Watch/P3 — Apply ALL + Build macOS")]
        public static void ApplyAndBuild()
        {
            Apply();
            BuildMac();
        }

        private static string[] GetEnabledScenes()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) list.Add(s.path);
            return list.ToArray();
        }
    }
}
