using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class TowerWoodland
    {
        public static void Apply()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var original = data.treeInstances;
            if (original.Count(tree => tree.prototypeIndex != 3) != 136120)
                throw new InvalidOperationException("Expected the existing thick woodland.");
            var oldPrototypes = data.treePrototypes;
            LWAssets.Begin();
            var prefabs = LWAssets.TreePrefabs();
            if (!oldPrototypes.Select(prototype => prototype.prefab).SequenceEqual(prefabs))
                throw new InvalidOperationException("Tree prototype references changed while refreshing meshes.");
            terrain.terrainData.RefreshPrototypes();

            var layout = DenseWoodland.PreparePlantingLayout(1f);
            var result = new List<TreeInstance>(original);
            var random = new System.Random(21813);
            var offset = terrain.GetPosition();
            var shack = UnityEngine.Object.FindObjectsByType<Collider>()
                .Where(part => part.name.StartsWith("Ranger shack", StringComparison.OrdinalIgnoreCase))
                .Select(part => part.bounds).ToArray();

            foreach (var name in new[] { "Tower approach", "South tower stairs" })
            {
                var center = GameObject.Find(name).transform.position;
                var site = new Vector2(center.x, center.z);
                var initial = result.Count;
                var planted = new List<Vector2>();
                var sectorCounts = new int[4];
                const float spacing = 3.35f;
                for (float z = -38f; z <= 38f; z += spacing)
                for (float x = -38f; x <= 38f; x += spacing)
                {
                    var point = site + new Vector2(x + (float)random.NextDouble() * 2.25f, z + (float)random.NextDouble() * 2.25f);
                    var radius = Vector2.Distance(point, site);
                    if (radius < 13.8f || radius > 37.5f) continue;
                    if (shack.Any(bounds => point.x >= bounds.min.x - 4f && point.x <= bounds.max.x + 4f &&
                                            point.y >= bounds.min.z - 4f && point.y <= bounds.max.z + 4f)) continue;
                    var uv = new Vector2((point.x - offset.x) / data.size.x, (point.y - offset.z) / data.size.z);
                    if (layout.IsPlantingPath(uv) || data.GetSteepness(uv.x, uv.y) > 38f ||
                        planted.Any(other => (other - point).sqrMagnitude < 6.25f)) continue;
                    var scale = Mathf.Lerp(.96f, 1.34f, (float)random.NextDouble());
                    var species = random.NextDouble() < .87 ? 1 : 0;
                    result.Add(new TreeInstance {
                        position = new Vector3(uv.x, 0f, uv.y),
                        prototypeIndex = species, heightScale = scale, widthScale = scale * .83f,
                        rotation = (float)random.NextDouble() * Mathf.PI * 2f,
                        color = Color.white, lightmapColor = Color.white
                    });
                    planted.Add(point);
                    sectorCounts[(point.x >= site.x ? 1 : 0) + (point.y >= site.y ? 2 : 0)]++;
                }
                if (sectorCounts.Min() < 12) throw new InvalidOperationException($"Incomplete forest belt at {name}.");
                Debug.Log($"TOWER WOODLAND {name}: {result.Count - initial} new trees ({string.Join(", ", sectorCounts)} per quadrant).");
            }

            data.SetTreeInstances(result.ToArray(), true);
            terrain.Flush();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            Debug.Log($"TOWER WOODLAND total trees: {result.Count(tree => tree.prototypeIndex != 3):N0}.");
        }
    }
}
