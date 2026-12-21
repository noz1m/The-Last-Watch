using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Benchmark-only probe: records per-frame time of script callbacks and key engine markers, plus GC
    /// allocation, and names the costliest markers of every frame over the frame budget. Marker timings are
    /// only recorded in development players; in a release player the probe reports that it has no data.
    /// </summary>
    internal sealed class FrameHotspotProbe : System.IDisposable
    {
        private static readonly HashSet<string> EngineMarkers = new()
        {
            "PlayerLoop", "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate", "CoroutinesDelayedCalls",
            "PostLateUpdate.PlayerUpdateCanvases", "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch",
            "Canvas.RenderOverlays", "UGUI.Rendering.UpdateBatches", "Layout", "Font.CacheFontForText",
            "TextGenerator.Populate", "GC.Collect", "Physics.Simulate", "FixedUpdate.PhysicsFixedUpdate",
            "Inl_RenderCameraStack", "UniversalRenderPipeline.RenderSingleCameraInternal", "RenderPipelineManager.DoRenderLoop_Internal()",
            "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForGfxCommandsFromMainThread", "WaitForTargetFPS",
            "CreateGPUProgram", "Shader.CreateGPUProgram", "Loading.ReadObject", "Loading.AwakeFromLoad",
            "Instantiate", "Destroy", "Texture2D.Apply", "AudioClip.SetData", "Animators.Update",
            "ParticleSystem.Update", "AudioManager.Update", "CullScriptable", "Shadows.RenderShadowMap",
            "UpdateRendererBoundingVolumes", "PostLateUpdate.UpdateAllRenderers", "Camera.Render",
            "GUI.Repaint", "UGUI.Layout.PerformLayoutCalculation", "UIEvents.WillRenderCanvases",
            "Canvas.SendWillRenderCanvases", "EventSystem.Update", "Initialization.UpdateCameraMotionVectors"
        };

        private readonly List<(string Name, bool Script, ProfilerRecorder Recorder)> markers = new();
        private readonly Dictionary<string, (double Sum, double Max)> totals = new();
        private readonly List<string> spikes = new();
        private readonly List<(string Name, double Ms)> frameMarkers = new();
        private ProfilerRecorder gcBytes, gcCount;
        private readonly ProfilerRecorder draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        private readonly ProfilerRecorder passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        private readonly ProfilerRecorder triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        private long drawTotal, passTotal, triangleTotal;
        private long gcBytesSum, gcBytesMax, gcCountSum;
        private int frames, gcCollections;

        internal FrameHotspotProbe()
        {
            var everything = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-probe-all-markers") >= 0;
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var handle in handles)
            {
                var description = ProfilerRecorderHandle.GetDescription(handle);
                var name = description.Name;
                if (description.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                var script = name.Contains("[Invoke]") || name.Contains("[Coroutine") ||
                    (description.Category == ProfilerCategory.Scripts && name.Contains('.') && !name.StartsWith("GC"));
                if (!script && !everything && !EngineMarkers.Contains(name)) continue;
                markers.Add((name, script, new ProfilerRecorder(handle, 1)));
            }
            gcBytes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
            gcCollections = System.GC.CollectionCount(0);
            foreach (var marker in markers) marker.Recorder.Start();
        }

        internal bool HasMarkers => markers.Count > 0;

        /// <summary>Call once per frame, after <c>yield return null</c>, with the last frame's duration.</summary>
        internal void Sample(float frameMs, float spikeMs)
        {
            frames++;
            if (draws.Valid) drawTotal += draws.LastValue;
            if (passes.Valid) passTotal += passes.LastValue;
            if (triangles.Valid) triangleTotal += triangles.LastValue;
            if (gcBytes.Valid)
            {
                gcBytesSum += gcBytes.LastValue;
                gcBytesMax = System.Math.Max(gcBytesMax, gcBytes.LastValue);
            }
            if (gcCount.Valid) gcCountSum += gcCount.LastValue;
            frameMarkers.Clear();
            foreach (var (name, script, recorder) in markers)
            {
                if (!recorder.Valid) continue;
                var ms = recorder.LastValue * 1e-6;
                if (ms <= 0d) continue;
                totals.TryGetValue(name, out var total);
                totals[name] = (total.Sum + ms, System.Math.Max(total.Max, ms));
                if (frameMs >= spikeMs) frameMarkers.Add((name, ms));
            }
            if (frameMs < spikeMs || spikes.Count >= 24) return;
            frameMarkers.Sort((a, b) => b.Ms.CompareTo(a.Ms));
            var line = new StringBuilder($"    spike t={UnityEngine.Time.realtimeSinceStartup:F1}s {frameMs:F1} ms (gc {(gcBytes.Valid ? gcBytes.LastValue / 1024 : 0)} KB):");
            var shown = 0;
            foreach (var (name, ms) in frameMarkers)
            {
                if (name is "PlayerLoop" or "Main Thread" or "Render Thread" || ms < .5d) continue;
                line.Append($" {name} {ms:F1};");
                if (++shown == 16) break;
            }
            spikes.Add(line.ToString());
        }

        internal string Report(string scenario)
        {
            var text = new StringBuilder();
            if (frames > 0 && drawTotal > 0)
                text.AppendLine($"  [{scenario}] mean draws {drawTotal / frames}, SetPass {passTotal / frames}, triangles {triangleTotal / frames}");
            var collections = System.GC.CollectionCount(0) - gcCollections;
            text.AppendLine($"  [{scenario}] GC: {gcBytesSum / 1024f / System.Math.Max(1, frames):F1} KB/frame mean, " +
                $"max {gcBytesMax / 1024} KB, {gcCountSum / (float)System.Math.Max(1, frames):F1} allocations/frame, collections {collections}");
            if (!HasMarkers)
            {
                text.AppendLine("  (marker timings need a development player)");
                return text.ToString();
            }
            var rows = new List<(string Name, double Mean, double Max)>();
            foreach (var pair in totals) rows.Add((pair.Key, pair.Value.Sum / frames, pair.Value.Max));
            rows.Sort((a, b) => b.Mean.CompareTo(a.Mean));
            text.Append("  top markers (mean/max ms):");
            for (var i = 0; i < rows.Count && i < 28; i++) text.Append($" {rows[i].Name} {rows[i].Mean:F2}/{rows[i].Max:F1};");
            text.AppendLine();
            foreach (var spike in spikes) text.AppendLine(spike);
            return text.ToString();
        }

        public void Dispose()
        {
            foreach (var marker in markers) marker.Recorder.Dispose();
            markers.Clear();
            gcBytes.Dispose();
            gcCount.Dispose();
            draws.Dispose();
            passes.Dispose();
            triangles.Dispose();
        }
    }
}
