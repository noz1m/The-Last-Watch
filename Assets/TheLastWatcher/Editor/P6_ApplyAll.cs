using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class P6_ApplyAll
    {
        private static string BuildPath => global::TheLastWatcher.MapGen.AutonomousBuildMac.DesktopPath;
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/P6 — Apply ALL (Wiring + Audio)")]
        public static void Apply()
        {
            try
            {
                Debug.Log("[P6] Шаг 1: Привязка компонентов сцены...");
                P6_SceneWiring.Apply();
                Debug.Log("[P6] Шаг 2: Привязка CC0 ambient audio...");
                P6_AmbienceSetup.Apply();
                Debug.Log("[P6] Все шаги P6 выполнены.");
            }
            catch (Exception e)
            {
                Debug.LogError("[P6] Ошибка: " + e.Message + "\n" + e.StackTrace);
            }
        }

        [MenuItem("Tools/The Last Watch/P6 — Build macOS")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes           = new[] { ScenePath },
                locationPathName = BuildPath,
                target           = BuildTarget.StandaloneOSX,
                options          = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[P6] Сборка macOS завершена: {BuildPath}");
            else
                Debug.LogError($"[P6] Сборка не удалась: {report.summary.result}");
        }

        [MenuItem("Tools/The Last Watch/P6 — Apply ALL + Build macOS")]
        public static void ApplyAndBuild()
        {
            Apply();
            BuildMac();
        }
    }
}
