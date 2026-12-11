using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Convenience wrapper: runs all three P0 quality upgrades in sequence.
    /// Order matters — pipeline settings must be applied before the occlusion
    /// bake so the bake uses the final shadow distance.
    ///
    /// Total time: ~2-5 min (AO: instant; pipeline: instant; occlusion bake: 1-4 min).
    /// </summary>
    public static class P0_ApplyAll
    {
        [MenuItem("Tools/The Last Watch/P0 — Apply ALL (AO + Occlusion + Pipeline)")]
        public static void Apply()
        {
            Debug.Log("=== P0 QUALITY PASS — START ===");

            Debug.Log("Step 1/3: AO quality...");
            P0_AOQualityUpgrade.Apply();

            Debug.Log("Step 2/3: Pipeline settings...");
            P0_PipelineUpgrade.Apply();

            Debug.Log("Step 3/3: Occlusion culling flags + bake (this takes 1-4 min)...");
            P0_OcclusionSetup.Apply();

            Debug.Log("=== P0 QUALITY PASS — DONE. Build the app to test. ===");
        }
    }
}
