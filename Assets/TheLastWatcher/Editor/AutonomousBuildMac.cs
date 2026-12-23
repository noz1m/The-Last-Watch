using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TheLastWatcher.MapGen
{
    public static class DesktopBuild
    {
        [MenuItem("Tools/The Last Watch/Build Windows x64")]
        public static void Windows()
        {
            var folder = Path.Combine("Builds", "Windows");
            var output = Path.Combine(folder, "The Last Watch.exe");
            Build(BuildTarget.StandaloneWindows64, output);
            RequireFile(output);
            RequireFile(Path.Combine(folder, "UnityPlayer.dll"));
            RequireFile(Path.Combine(folder, "The Last Watch_Data", "globalgamemanagers"));
            RequireFile(Path.Combine(folder, "The Last Watch_Data", "Managed", "TheLastWatch.Bootstrap.dll"));
            RequireFile(Path.Combine(folder, "MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll"));
            Debug.Log("Windows x64 build verified: " + output);
        }

        internal static void Build(BuildTarget target, string output)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"Install Unity Build Support for {target}.");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ReserveStartup.unity", "Assets/Scenes/LastWatchPrototype.unity" },
                locationPathName = output,
                target = target,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
                throw new InvalidOperationException($"{target}: {report.summary.result}, errors={report.summary.totalErrors}");
        }

        internal static void RequireFile(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
                throw new IOException("Missing or empty build file: " + path);
        }
    }

    public static class AutonomousBuildMac
    {
        private const string StagingPath = "Builds/macOS/The Last Watch.app";
        internal static readonly string DesktopPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "The Last Watch.app");
        private static readonly string BackupPath = DesktopPath + ".bak";

        [MenuItem("Tools/The Last Watch/Build macOS (Staging + Safe Desktop Deploy)")]
        public static void BuildAndDeploy() => Build(true);

        public static void BuildStaging() => Build(false);

        private static void Build(bool deploy)
        {
            if (deploy && Application.platform != RuntimePlatform.OSXEditor)
                throw new PlatformNotSupportedException("Desktop .app deployment requires macOS.");
            DesktopBuild.Build(BuildTarget.StandaloneOSX, StagingPath);
            DesktopBuild.RequireFile(Path.Combine(StagingPath, "Contents", "MacOS", "The Last Watch"));
            DesktopBuild.RequireFile(Path.Combine(StagingPath, "Contents", "Info.plist"));
            Debug.Log("[BuildMac] Staging build verified: " + StagingPath);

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
