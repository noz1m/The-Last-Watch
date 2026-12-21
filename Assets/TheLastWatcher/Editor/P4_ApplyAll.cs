using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P4 — Финальный проход: лес + рабочие места + качество + сборка macOS.
    /// Вызывает существующие idempotent-скрипты в правильном порядке:
    ///   1. ForestUnderstoryPass    — рельеф, подлесок, лесная подстилка (ТЗ: холмы, кусты, папоротники, стволы)
    ///   2. ReserveValleyUpgrade   — густая долина и река
    ///   3. WorkstationDressing    — рабочие столы башен по референсам (рация, карта, лампа, термос, бинокль)
    ///   4. ReserveHardwareDetail  — оборудование башен и придорожные здания
    ///   5. ReserveQualityUpgrade  — PBR-материалы поверхностей
    ///   6. ReserveCinematicArt    — кинематографическое освещение и арт
    ///   7. Build macOS            — ~/Desktop/The Last Watch.app
    /// Run from: Tools → The Last Watch → P4 — Apply ALL (Forest + Desks + Quality) + Build macOS
    /// </summary>
    public static class P4_ApplyAll
    {
        private static string BuildPath => global::TheLastWatcher.MapGen.AutonomousBuildMac.DesktopPath;
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/P4 — Apply ALL (Forest + Desks + Quality)")]
        public static void Apply()
        {
            try
            {
                Debug.Log("[P4] Шаг 1: Рельеф + подлесок + лесная подстилка...");
                ForestUnderstoryPass.Apply();

                Debug.Log("[P4] Шаг 2: Густая долина и река...");
                ReserveValleyUpgrade.Apply();

                Debug.Log("[P4] Шаг 3: Рабочие места (столы, рация, карта, лампа)...");
                WorkstationDressing.Apply();

                Debug.Log("[P4] Шаг 4: Оборудование башен и здания...");
                ReserveHardwareDetail.Apply();

                Debug.Log("[P4] Шаг 5: PBR-материалы поверхностей...");
                ReserveQualityUpgrade.Apply();

                Debug.Log("[P4] Шаг 6: Кинематографический арт...");
                ReserveCinematicArt.Apply();

                Debug.Log("[P4] Шаг 7: Животные заповедника (треки на карте)...");
                ReserveWildlifePopulation.Apply();

                Debug.Log("[P4] Все проходы выполнены — сцена сохранена.");
            }
            catch (Exception e)
            {
                Debug.LogError("[P4] Ошибка: " + e.Message + "\n" + e.StackTrace);
            }
        }

        [MenuItem("Tools/The Last Watch/P4 — Build macOS")]
        public static void BuildMac()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[P4] Сборка macOS завершена: {BuildPath} ({report.summary.totalSize / 1024 / 1024} МБ)");
            else
                Debug.LogError($"[P4] Сборка не удалась: {report.summary.result}");
        }

        [MenuItem("Tools/The Last Watch/P4 — Apply ALL + Build macOS")]
        public static void ApplyAndBuild()
        {
            Apply();
            BuildMac();
        }
    }
}
