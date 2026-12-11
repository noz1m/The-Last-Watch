using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Precompiles the GPU pipeline states (shader variant + render state + target format) that real play uses,
    /// before the first frame, so the first sight of a view — a 180-degree turn, a CCTV channel, fog, night —
    /// never compiles a Metal pipeline in the middle of a frame (that compile was the 45–400 ms hitch).
    /// <para>
    /// Record: start the player with <c>-record-pso &lt;file&gt;</c>; every state the run touches is traced and
    /// written to the file when the player quits. Replay: each <c>*.graphicsstate</c> in
    /// <c>StreamingAssets/ReservePSO</c> recorded for the current graphics API is warmed up on job threads while
    /// the loading screen is visible. Use <c>-no-pso-warmup</c> for profiling cold runs.
    /// </para>
    /// </summary>
    public static class ReservePipelineWarmup
    {
        /// <summary>Folder under StreamingAssets holding recorded collections.</summary>
        public const string Folder = "ReservePSO";

        private static GraphicsStateCollection recording;
        private static string recordingPath;

        /// <summary>Graphics states prewarmed at startup.</summary>
        public static int WarmedStateCount { get; private set; }

        /// <summary>Wall-clock time spent prewarming at startup.</summary>
        public static double WarmupMilliseconds { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Application.isEditor) return;
            var args = System.Environment.GetCommandLineArgs();
            var record = System.Array.IndexOf(args, "-record-pso");
            if (record >= 0 && record + 1 < args.Length)
            {
                StartRecording(args[record + 1]);
            }
        }

        private static void StartRecording(string path)
        {
            recording = new GraphicsStateCollection();
            recordingPath = path;
            if (!recording.BeginTrace())
            {
                Debug.LogWarning("RESERVE PSO: tracing is not supported by this player");
                recording = null;
                return;
            }
            Application.quitting += SaveRecording;
            Debug.Log($"RESERVE PSO: tracing into {path}");
        }

        private static void SaveRecording()
        {
            if (recording == null) return;
            recording.EndTrace();
            var saved = recording.SaveToFile(recordingPath);
            Debug.Log($"RESERVE PSO: saved={saved}, states {recording.totalGraphicsStateCount}, " +
                $"variants {recording.variantCount}, {recording.graphicsDeviceType} → {recordingPath}");
            recording = null;
        }

        internal static IEnumerator WarmBeforeReserve()
        {
            if (Application.isEditor || recording != null ||
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-no-pso-warmup") >= 0)
                yield break;

            var folder = Path.Combine(Application.streamingAssetsPath, Folder);
            if (!Directory.Exists(folder)) yield break;
            var start = Time.realtimeSinceStartupAsDouble;
            var handle = default(JobHandle);
            var loaded = new List<GraphicsStateCollection>();
            try
            {
                foreach (var file in Directory.GetFiles(folder, "*.graphicsstate"))
                {
                    var collection = new GraphicsStateCollection();
                    if (!collection.LoadFromFile(file) || collection.graphicsDeviceType != SystemInfo.graphicsDeviceType)
                        continue;
                    loaded.Add(collection);
                    handle = JobHandle.CombineDependencies(handle, collection.WarmUp());
                    WarmedStateCount += collection.totalGraphicsStateCount;
                    yield return null;
                }
                while (!handle.IsCompleted) yield return null;
            }
            finally
            {
                handle.Complete();
                System.GC.KeepAlive(loaded);
            }
            WarmupMilliseconds = (Time.realtimeSinceStartupAsDouble - start) * 1000d;
            Debug.Log($"RESERVE PSO WARMUP {WarmedStateCount} states from {loaded.Count} collections in {WarmupMilliseconds:F0} ms");
        }
    }
}
