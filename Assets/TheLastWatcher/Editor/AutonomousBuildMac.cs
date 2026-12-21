using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TheLastWatcher.MapGen
{
    public static class AutonomousBuildMac
    {
        private const string StartupPath = "Assets/Scenes/ReserveStartup.unity";
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string StagingPath = "Builds/macOS/The Last Watch.app";
        internal static readonly string DesktopPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "The Last Watch.app");
        private static readonly string BackupPath = DesktopPath + ".bak";

        [MenuItem("Tools/The Last Watch/Build macOS (Staging + Safe Desktop Deploy)")]
        public static void BuildAndDeploy() => Build(true);

        public static void BuildStaging() => Build(false);

        private static void Build(bool deploy)
        {
            Debug.Log("[BuildMac] Starting macOS staging build -> " + StagingPath);
            Directory.CreateDirectory("Builds/macOS");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { StartupPath, ScenePath },
                locationPathName = StagingPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
            {
                Debug.LogError($"[BuildMac] Build FAILED: {report.summary.result}, errors={report.summary.totalErrors}");
                EditorApplication.Exit(1);
                return;
            }

            var stagingBinary = Path.Combine(StagingPath, "Contents/MacOS/The Last Watch");
            var stagingPlist = Path.Combine(StagingPath, "Contents/Info.plist");
            if (!File.Exists(stagingBinary) || !File.Exists(stagingPlist))
            {
                Debug.LogError("[BuildMac] Staging verification FAILED: missing binary or Info.plist.");
                EditorApplication.Exit(1);
                return;
            }

            var sizeMb = report.summary.totalSize / (1024f * 1024f);
            Debug.Log($"[BuildMac] Staging build VERIFIED: {StagingPath} ({sizeMb:F1} MB, 0 errors).");

            if (!deploy) return;

            // Safe swap onto Desktop: keep previous working build in BackupPath until copy is verified.
            try
            {
                if (Directory.Exists(BackupPath)) Directory.Delete(BackupPath, true);
                if (Directory.Exists(DesktopPath)) Directory.Move(DesktopPath, BackupPath);

                RunProcess("/usr/bin/ditto", $"\"{Path.GetFullPath(StagingPath)}\" \"{DesktopPath}\"");

                var desktopBinary = Path.Combine(DesktopPath, "Contents/MacOS/The Last Watch");
                var desktopPlist = Path.Combine(DesktopPath, "Contents/Info.plist");
                if (!File.Exists(desktopBinary) || !File.Exists(desktopPlist))
                    throw new IOException("Deployed Desktop .app missing binary or Info.plist.");

                if (Directory.Exists(BackupPath)) Directory.Delete(BackupPath, true);
                Debug.Log($"[BuildMac] Desktop copy SAFELY UPDATED and VERIFIED: {DesktopPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError("[BuildMac] Desktop deploy failed, restoring backup: " + ex.Message);
                if (Directory.Exists(DesktopPath)) Directory.Delete(DesktopPath, true);
                if (Directory.Exists(BackupPath)) Directory.Move(BackupPath, DesktopPath);
                EditorApplication.Exit(1);
            }
        }

        private static void RunProcess(string fileName, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };
            using var proc = Process.Start(psi);
            proc.WaitForExit();
            if (proc.ExitCode != 0)
            {
                var err = proc.StandardError.ReadToEnd();
                throw new InvalidOperationException($"{fileName} exited with {proc.ExitCode}: {err}");
            }
        }
    }
}
