using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class DenseWoodland
    {
        private const int OriginalTreeCount = 68060;
        private const int DensityMultiplier = 2;
        private const float CellSize = 1.8f;
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var instances = data.treeInstances;
            const int boulder = 3;
            var oldTrees = instances.Count(tree => tree.prototypeIndex != boulder);
            if (data.size != new Vector3(2048f, 260f, 2048f) || oldTrees != OriginalTreeCount ||
                data.treePrototypes.Length != 5 || data.treePrototypes[4].prefab.name != "Tree_Oak")
                throw new InvalidOperationException("Expected the existing stylized woodland on the compact reserve.");

            // Recreate the planting exclusions without regenerating any scene or terrain geometry.
            var layout = PreparePlantingLayout(11.5f);

            var candidates = layout.ScatterTrees(_ => { }, plantAroundHub: true).Where(tree => tree.prototypeIndex != boulder).ToArray();
            var random = new System.Random(70519);
            for (var i = candidates.Length - 1; i > 0; i--)
            {
                var other = random.Next(i + 1);
                (candidates[i], candidates[other]) = (candidates[other], candidates[i]);
            }

            var cells = new Dictionary<Vector2Int, List<Vector2>>();
            var treeCount = oldTrees;
            var target = oldTrees * DensityMultiplier;
            var result = new List<TreeInstance>(target + instances.Length - oldTrees);
            Vector2 WorldPoint(TreeInstance tree) => new Vector2(tree.position.x * data.size.x, tree.position.z * data.size.z);
            Vector2Int Cell(Vector2 point) => new Vector2Int(Mathf.FloorToInt(point.x / CellSize),
                Mathf.FloorToInt(point.y / CellSize));
            void Mark(Vector2 point)
            {
                var key = Cell(point);
                if (!cells.TryGetValue(key, out var points)) cells[key] = points = new List<Vector2>();
                points.Add(point);
            }

            result.AddRange(instances);
            foreach (var instance in instances) Mark(WorldPoint(instance));
            bool NearHub(TreeInstance tree) =>
                Vector2.Distance(new Vector2(tree.position.x, tree.position.z), LWLayout.Hub) *
                    data.size.x <= LWLayout.HubFlatRadiusM;
            foreach (var candidate in candidates.OrderByDescending(NearHub))
            {
                if (treeCount == target) break;
                var point = WorldPoint(candidate);
                var key = Cell(point);
                var occupied = false;
                for (var z = -1; z <= 1 && !occupied; z++)
                for (var x = -1; x <= 1 && !occupied; x++)
                    if (cells.TryGetValue(key + new Vector2Int(x, z), out var neighbors))
                        occupied = neighbors.Exists(neighbor => (neighbor - point).sqrMagnitude < CellSize * CellSize);
                if (occupied) continue;
                var tree = candidate;
                tree.heightScale *= NearHub(candidate) ? .92f : .86f;
                tree.widthScale *= .84f;
                result.Add(tree);
                Mark(point);
                treeCount++;
            }

            if (treeCount != target)
                throw new InvalidOperationException($"Planting masks allowed {treeCount:N0} trees of {target:N0}.");
            data.SetTreeInstances(result.ToArray(), true);
            terrain.treeDistance = 190f;
            terrain.treeBillboardDistance = 47f;
            terrain.treeMaximumFullLODCount = 38;
            terrain.Flush();
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dense woodland.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            foreach (var site in LWHub.Sites.Where(site => site.id == "RangerBase" || site.id == "Motel" || site.id == "FireStation"))
            {
                var center = LWHub.ToN(site.posM, data.size.x) * data.size.x;
                var ring = result.Count(tree =>
                {
                    var distance = Vector2.Distance(center, WorldPoint(tree));
                    return tree.prototypeIndex != boulder && distance >= site.clearR && distance <= site.clearR + 45f;
                });
                if (ring < 125) throw new InvalidOperationException($"Not enough woodland surrounding {site.id}.");
                Debug.Log($"HUB WOODLAND: {site.id} has {ring:N0} trees in its surrounding belt.");
            }
            Debug.Log($"DENSE WOODLAND: {oldTrees:N0} → {treeCount:N0} trees, {result.Count - treeCount:N0} boulders retained.");
        }
        internal static LWTerrain PreparePlantingLayout(float density)
        {
            var layout = new LWTerrain(new LWSettings {
                size = 2048, height = 260, heightmapResolution = 1025, treeDensity = density, compactReserve = true
            });
            layout.BuildBase(_ => { });
            layout.CarveLakes();
            layout.BuildPeaksAndFlats();
            var northHeight = layout.SampleN(layout.northTower);
            var southHeight = layout.SampleN(layout.southTower);
            layout.BuildRoads();
            layout.BuildRivers();
            layout.BuildTrails();
            layout.Flatten(layout.northTower, 36f, 48f, northHeight);
            layout.Flatten(layout.southTower, 36f, 48f, southHeight);

            return layout;
        }
    }
}
