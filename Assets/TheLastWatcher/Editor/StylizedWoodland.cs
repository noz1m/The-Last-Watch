using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class StylizedWoodland
    {
        internal static int Species(float u, float v, float height, float roll)
        {
            if (roll < .025f) return 2;
            var grove = Mathf.PerlinNoise(u * 12f + 5f, v * 12f + 19f);
            var oakChance = Mathf.Lerp(.04f, .24f, grove) * (1f - Mathf.SmoothStep(0f, .88f, height));
            if (roll < .025f + oakChance) return 4;
            return grove + height * .5f > .60f ? 1 : 0;
        }

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var instances = data.treeInstances;
            var previous = data.treePrototypes;
            var random = new System.Random(13742);
            LWAssets.Begin();
            var prefabs = LWAssets.TreePrefabs();
            if (previous.Length < 4 || previous[3].prefab != prefabs[3])
                throw new InvalidOperationException("Unexpected woodland prototype layout.");
            data.treePrototypes = prefabs.Select(prefab => new TreePrototype { prefab = prefab }).ToArray();
            for (var i = 0; i < instances.Length; i++)
            {
                ref var tree = ref instances[i];
                if (tree.prototypeIndex == 3) continue;
                var location = tree.position;
                var altitude = data.GetInterpolatedHeight(location.x, location.z) / data.size.y;
                tree.prototypeIndex = Species(location.x, location.z, altitude, (float)random.NextDouble());
            }
            data.SetTreeInstances(instances, true);
            terrain.Flush();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save woodland.");
            ExpandPlayableReserve.Validate();
            var counts = instances.GroupBy(tree => tree.prototypeIndex).OrderBy(group => group.Key);
            foreach (var group in counts)
                Debug.Log($"WOODLAND {prefabs[group.Key].name}: {group.Count():N0} instances");
        }
    }
}
