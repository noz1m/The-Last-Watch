using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class RefineTowerTerrainAndForest
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const float HillLift = 22f; // The compact reserve raised each tower pad by this amount.
        private const float Drop = .60f * HillLift;

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var south = GameObject.Find("South watchtower").transform;
            var approaches = new[] { GameObject.Find("Tower approach").transform, GameObject.Find("South tower stairs").transform };
            var centers = approaches.Select(approach => approach.position).ToArray();
            var formerPadHeight = centers.Select(center => Height(terrain, center)).ToArray();
            var prototypes = data.treePrototypes;
            if (prototypes.Length != 2 || prototypes[0].prefab.name != "Tree_DemoSpruce")
                throw new InvalidOperationException("Expected the original tower hills and single-species reserve.");

            LWAssets.Begin();
            var variants = LWAssets.TreePrefabs();
            var oldGrowth = BuildOldGrowth(prototypes[0].prefab);
            data.treePrototypes = new[] { prototypes[0], prototypes[1],
                new TreePrototype { prefab = variants[0] }, new TreePrototype { prefab = variants[4] },
                new TreePrototype { prefab = variants[2] }, new TreePrototype { prefab = oldGrowth } };
            var trees = data.treeInstances;
            var random = new System.Random(5170);
            for (var i = 0; i < trees.Length; i++)
            {
                if (trees[i].prototypeIndex == 1) continue;
                var roll = random.NextDouble();
                trees[i].prototypeIndex = roll < .54 ? 0 : roll < .74 ? 2 : roll < .87 ? 3 : roll < .91 ? 4 : 5;
                trees[i].heightScale *= Mathf.Lerp(.88f, 1.18f, (float)random.NextDouble());
                trees[i].widthScale *= Mathf.Lerp(.81f, 1.27f, (float)random.NextDouble());
            }

            Vector3 origin = terrain.GetPosition();
            var size = data.size;
            var resolution = data.heightmapResolution;
            var heights = data.GetHeights(0, 0, resolution, resolution);
            for (var z = 0; z < resolution; z++)
            for (var x = 0; x < resolution; x++)
            {
                var point = origin + new Vector3(x * size.x / (resolution - 1), 0, z * size.z / (resolution - 1));
                heights[z, x] = Mathf.Max(0, heights[z, x] - Lowering(point, centers) / size.y);
            }
            data.SetHeights(0, 0, heights);
            for (var i = 0; i < approaches.Length; i++)
            {
                var step = Height(terrain, centers[i]) - formerPadHeight[i];
                if (Mathf.Abs(step + Drop) > .08f) throw new InvalidOperationException("Tower hill reduction is incorrect.");
                approaches[i].position += Vector3.up * step;
                (i == 0 ? north : south).position += Vector3.up * step;
                Debug.Log($"TOWER HILL {i + 1}: {formerPadHeight[i]:F2} m to {Height(terrain, centers[i]):F2} m, 60% of the hill's 22 m rise removed.");
            }

            MoveStationFixtures(terrain, centers, north, south);
            var views = new[] { View(north, south), View(south, north) };
            for (var i = 0; i < views.Length; i++)
            {
                var view = views[i];
                var low = float.MaxValue;
                for (var step = 1; step < 450; step++)
                {
                    var point = Vector3.Lerp(view.from, view.to, step / 450f);
                    low = Mathf.Min(low, point.y - Height(terrain, point));
                }
                Debug.Log($"TOWER SIGHTLINE {i + 1}: {low:F2} m minimum terrain clearance.");
                if (low < 1f) throw new InvalidOperationException($"Terrain blocks tower sightline {i + 1}: {low:F2} m.");
            }

            var movedTrees = ClearCanopies(trees, terrain, views);
            data.SetTreeInstances(trees, true);
            EditorUtility.SetDirty(data);
            var renderer = terrain.GetComponent<ReserveForestRenderer>();
            var binding = new SerializedObject(renderer);
            binding.FindProperty("distantBroadleaf").objectReferenceValue = CreateBroadleaf();
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save forest and tower hills.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            foreach (var group in trees.GroupBy(tree => tree.prototypeIndex))
                Debug.Log($"FOREST VARIETY {data.treePrototypes[group.Key].prefab.name}: {group.Count():N0}");
            Debug.Log($"FOREST VARIETY: {movedTrees} canopies moved to keep both lookout sightlines free.");
        }

        public static void AddNightMarkers()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LWAssets.Begin();
            var lens = LWAssets.Emissive("Lookout_EaveMarker", new Color(.85f, .55f, .28f), 2.2f);
            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower" })
            {
                var tower = GameObject.Find(name).transform;
                if (tower.Find("Night lookout markers")) continue;
                var group = new GameObject("Night lookout markers").transform;
                group.SetParent(tower, false);
                for (var face = 0; face < 4; face++)
                {
                    var turn = Quaternion.Euler(0, face * 90f, 0);
                    var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    marker.name = "Eave marker lens";
                    marker.transform.SetParent(group, false);
                    marker.transform.SetLocalPositionAndRotation(turn * new Vector3(0, 3.72f, 5.27f), turn);
                    marker.transform.localScale = new Vector3(1.8f, .25f, .12f);
                    var renderer = marker.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = lens;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Object.DestroyImmediate(marker.GetComponent<Collider>());
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save lookout markers.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
        }

        private static float Height(Terrain terrain, Vector3 point) => terrain.GetPosition().y + terrain.SampleHeight(point);

        private static float Lowering(Vector3 point, Vector3[] centers)
        {
            var delta = 0f;
            foreach (var center in centers)
            {
                var range = Vector2.Distance(new Vector2(point.x, point.z), new Vector2(center.x, center.z));
                if (range < 84f)
                    delta += Drop * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(36f, 84f, range)));
            }
            return delta;
        }

        private static void MoveStationFixtures(Terrain terrain, Vector3[] centers, Transform north, Transform south)
        {
            var player = Object.FindAnyObjectByType<TowerPlayerController>();
            player.transform.position -= Vector3.up * Lowering(player.transform.position, centers);
            var camera = GameObject.Find("Prototype-Camera").transform;
            camera.position -= Vector3.up * Lowering(camera.position, centers);

            foreach (var zone in Object.FindObjectsByType<ReserveControlZone>())
            {
                var markers = zone.transform.Cast<Transform>().Select(child => (child, child.position)).ToArray();
                zone.transform.position -= Vector3.up * Lowering(zone.transform.position, centers);
                foreach (var (marker, previous) in markers)
                    marker.position = previous - Vector3.up * Lowering(previous, centers);
            }
            foreach (Transform signal in GameObject.Find("Reserve-Signals").transform)
                signal.position -= Vector3.up * Lowering(signal.position, centers);
            foreach (var item in Object.FindObjectsByType<Transform>())
            {
                if (!item.name.StartsWith("Ranger shack", StringComparison.Ordinal) && item.name != "Ranger window") continue;
                if (item.parent && item.parent.name.StartsWith("Ranger shack", StringComparison.Ordinal)) continue;
                item.position -= Vector3.up * Lowering(item.position, centers);
            }
            foreach (Transform post in GameObject.Find("Reserve security cameras").transform)
            {
                var drop = Lowering(post.position, centers);
                if (drop <= .001f) continue;
                post.position -= Vector3.up * drop;
                var tower = (north.position - post.position).sqrMagnitude < (south.position - post.position).sqrMagnitude
                    ? north : south;
                var head = post.Find("Camera head");
                var focus = tower.position - Vector3.up * ((14.4f - 5.52f) * .5f);
                head.rotation = Quaternion.LookRotation(focus - head.position);
                if (Mathf.Abs(Height(terrain, post.position) - post.position.y) > .2f)
                    throw new InvalidOperationException("A surveillance pole is no longer on the ground.");
            }
        }

        private static (Vector3 from, Vector3 to) View(Transform from, Transform to)
        {
            var heading = to.position - from.position;
            heading.y = 0;
            heading.Normalize();
            var offset = heading * (6.35f / Mathf.Max(Mathf.Abs(heading.x), Mathf.Abs(heading.z)));
            return (from.position + offset + Vector3.up * 1.72f, to.position + Vector3.up * 5.3f);
        }

        private static int ClearCanopies(TreeInstance[] trees, Terrain terrain, (Vector3 from, Vector3 to)[] views)
        {
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            var changed = 0;
            for (var i = 0; i < trees.Length; i++)
            {
                ref var tree = ref trees[i];
                if (tree.prototypeIndex == 1) continue;
                var p = origin + Vector3.Scale(tree.position, size);
                foreach (var (from, to) in views)
                {
                    var axis = new Vector2(to.x - from.x, to.z - from.z);
                    var offset = new Vector2(p.x - from.x, p.z - from.z);
                    var along = Vector2.Dot(offset, axis) / axis.sqrMagnitude;
                    if (along <= 0f || along >= 1f) continue;
                    var right = new Vector2(-axis.y, axis.x).normalized;
                    var lateral = Vector2.Dot(offset, right);
                    var clearance = tree.widthScale * 4.5f + 1.5f;
                    if (Mathf.Abs(lateral) >= clearance) continue;
                    if (Height(terrain, p) + tree.heightScale * 12.5f + 1f < Mathf.Lerp(from.y, to.y, along)) continue;
                    var shift = right * (Mathf.Sign(lateral) * (clearance + .3f) - lateral);
                    p += new Vector3(shift.x, 0, shift.y);
                    tree.position = new Vector3((p.x - origin.x) / size.x, tree.position.y, (p.z - origin.z) / size.z);
                    changed++;
                }
            }
            return changed;
        }

        private static GameObject BuildOldGrowth(GameObject spruce)
        {
            var copy = (GameObject)PrefabUtility.InstantiatePrefab(spruce);
            try
            {
                PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                copy.name = "Tree_OldGrowth";
                var filter = copy.GetComponentInChildren<MeshFilter>();
                var source = filter.sharedMesh;
                var mesh = LWAssets.MeshAsset("Tree_OldGrowth_LOD0");
                EditorUtility.CopySerialized(source, mesh);
                mesh.name = "Tree_OldGrowth_LOD0";
                var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                var trunk = Array.FindIndex(materials, material => material.name.Contains("Trunk", StringComparison.Ordinal));
                if (trunk < 0) throw new InvalidOperationException("The old-growth spruce needs a trunk submesh.");
                var positions = mesh.vertices;
                foreach (var index in mesh.GetIndices(trunk).Distinct())
                {
                    positions[index].x *= 2.05f;
                    positions[index].z *= 2.05f;
                }
                mesh.vertices = positions;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                filter.sharedMesh = mesh;
                copy.GetComponent<LODGroup>().RecalculateBounds();
                var result = PrefabUtility.SaveAsPrefabAsset(copy, "Assets/TheLastWatcher/Generated/Prefabs/Tree_OldGrowth.prefab");
                if (!result) throw new InvalidOperationException("Could not save the old-growth spruce.");
                return result;
            }
            finally { Object.DestroyImmediate(copy); }
        }

        private static Mesh CreateBroadleaf()
        {
            var geometry = new MeshBuilder(1);
            LWAssets.AddCylinder(geometry, 0, 4, .34f, -.2f, 7f, .38f);
            LWAssets.AddLowSphere(geometry, 0, new Vector3(0, 8.5f, 0), new Vector3(3.65f, 3.65f, 3.55f), 6, 3, .17f, 47);
            var mesh = geometry.Fill(LWAssets.MeshAsset("DistantWoodland_Broadleaf"));
            mesh.colors = mesh.vertices.Select(vertex => vertex.y <= 6.75f ? new Color(.48f, .48f, .27f) :
                Color.Lerp(new Color(.68f, .80f, .51f), new Color(1.04f, 1.14f, .76f), vertex.y / 12f)).ToArray();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
