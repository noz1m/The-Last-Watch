using System;
using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Story 005 follow-up: bark on the conifers stretched into vertical streaks on the upper trunk because
    /// <see cref="ReserveCanopy.Spruce"/> used plain height as the V coordinate. The UV is fixed there; this entry point
    /// regenerates the nine Reserve_ReferenceSpruce meshes (and the horizon mesh) in place, so every prefab that already
    /// references them (Tree_DemoSpruce = variant 0, Tree_Pine = 1, Tree_OldGrowth = 2) picks up the change.
    /// It also repairs an earlier faulty version of this tool that swapped Tree_DemoSpruce's LOD0 mesh for a mesh built from
    /// the raw Derovo FBX, and removes the two stray mesh assets that version created or overwrote.
    /// Run: Unity -batchmode -projectPath . -executeMethod TheLastWatcher.MapGen.FixSpruceTrunkUvs.Apply -quit
    /// </summary>
    public static class FixSpruceTrunkUvs
    {
        private const string Prefabs = "Assets/TheLastWatcher/Generated/Prefabs/";
        private const string Meshes = "Assets/TheLastWatcher/Generated/Meshes/";

        [MenuItem("The Last Watch/Fix spruce trunk UVs")]
        public static void Apply()
        {
            LWAssets.Begin();
            for (var variant = 0; variant < 3; variant++)
            for (var lod = 0; lod < 3; lod++)
                ReserveCanopy.Spruce($"Reserve_ReferenceSpruce_{variant}_{lod}", variant, lod);
            ReserveCanopy.Spruce("Reserve_ReferenceSpruce_Horizon", 0, 2);
            AssetDatabase.SaveAssets();

            var fixedPrefabs = 0;
            foreach (var (name, variant) in new[] { ("Tree_DemoSpruce", 0), ("Tree_Pine", 1), ("Tree_OldGrowth", 2) })
            {
                var path = Prefabs + name + ".prefab";
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var lods = root.GetComponent<LODGroup>().GetLODs();
                    var changed = false;
                    for (var i = 0; i < lods.Length; i++)
                    {
                        var filter = lods[i].renderers[0].GetComponent<MeshFilter>();
                        var expected = AssetDatabase.LoadAssetAtPath<Mesh>($"{Meshes}Reserve_ReferenceSpruce_{variant}_{i}.asset");
                        if (!expected || filter.sharedMesh == expected) continue;
                        filter.sharedMesh = expected;
                        changed = true;
                    }
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        fixedPrefabs++;
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            // Leftovers of the faulty first version (unreferenced after the repair above).
            foreach (var stray in new[] { Meshes + "Tree_DemoSpruce_LOD0.asset" })
                if (AssetDatabase.LoadAssetAtPath<Mesh>(stray)) AssetDatabase.DeleteAsset(stray);
            AssetDatabase.SaveAssets();
            Debug.Log($"SPRUCE TRUNK UV: 10 meshes regenerated, {fixedPrefabs} prefab(s) repaired.");
        }
    }
}
