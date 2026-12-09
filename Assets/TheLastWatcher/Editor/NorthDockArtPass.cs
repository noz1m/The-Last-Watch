using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class NorthDockArtPass
    {
        internal const string ModelFolder = LWAssets.Root + "/NorthDock";
        private const int StudyWidth = 161;
        private const int StudyLength = 161;
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [Serializable]
        private sealed class Study
        {
            public Vector3 camera;
            public Vector3 forward;
            public Vector3 up;
            public Vector3 boat;
            public float boatYaw;
            public float field;
            public float water;
            public int width;
            public int length;
            public float[] height;
            public Vector3[] rocks;
            public Vector3[] trees;
            public Vector3[] ferns;
        }

        // Dock-local metres for the Blender lighting study. The existing Unity terrain remains authoritative.
        public static void ExportStudy()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var dock = GameObject.Find("North Dock").transform;
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var monitor = UnityEngine.Object.FindAnyObjectByType<SurveillanceMonitor>();
            var channel = new SerializedObject(monitor).FindProperty("channels").GetArrayElementAtIndex(0);
            var camera = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
            var lake = GameObject.Find("Lake_NorthLake").transform;
            var boat = dock.Find("Dock details/Moored wooden rowboat");
            var shoreline = dock.parent.Find("North Dock shoreline");
            var foreground = dock.Find("Shoreline approach");
            var rockTransforms = shoreline.Cast<Transform>().Where(item => item.name == "Mossy shore rock");
            if (foreground) rockTransforms = rockTransforms.Concat(foreground.Cast<Transform>().Where(item => item.name == "Waterline stone"));
            var study = new Study
            {
                camera = dock.InverseTransformPoint(camera.position),
                forward = dock.InverseTransformDirection(camera.forward),
                up = dock.InverseTransformDirection(camera.up),
                boat = boat.localPosition,
                boatYaw = boat.localEulerAngles.y,
                field = channel.FindPropertyRelative("fieldOfView").floatValue,
                water = lake.position.y - dock.position.y,
                width = StudyWidth,
                length = StudyLength,
                rocks = rockTransforms.Select(item => dock.InverseTransformPoint(item.position)).ToArray(),
                ferns = foreground ? foreground.Cast<Transform>()
                    .Where(item => item.name != "Waterline stone").Select(item => item.localPosition).ToArray() : Array.Empty<Vector3>(),
                trees = shoreline.Cast<Transform>().Where(item => item.name.Contains("Spruce", StringComparison.OrdinalIgnoreCase))
                    .Select(item => dock.InverseTransformPoint(item.position))
                    .Concat(DistantTrees(terrain, dock, camera)).ToArray()
            };
            study.height = new float[study.width * study.length];
            for (var z = 0; z < study.length; z++)
            for (var x = 0; x < study.width; x++)
            {
                var world = dock.TransformPoint(new Vector3(x * 2f - (StudyWidth - 1), 0f, z * 2f - 65f));
                study.height[z * study.width + x] = terrain.SampleHeight(world) + terrain.GetPosition().y - dock.position.y;
            }
            var output = Environment.GetEnvironmentVariable("NORTH_DOCK_STUDY_INPUT") ??
                throw new InvalidOperationException("Set NORTH_DOCK_STUDY_INPUT to the Blender study input path.");
            File.WriteAllText(output, JsonUtility.ToJson(study));
            Debug.Log($"Exported the CAM 01 framing, terrain and shoreline placements to {output}.");
        }

        private static IEnumerable<Vector3> DistantTrees(Terrain terrain, Transform dock, Transform camera)
        {
            var data = terrain.terrainData;
            var land = terrain.GetPosition();
            var conifers = data.treePrototypes.Select(prototype =>
                IsConifer(prototype.prefab.name)).ToArray();
            foreach (var tree in data.treeInstances)
            {
                if (tree.heightScale < .65f || !conifers[tree.prototypeIndex]) continue;
                var world = land + Vector3.Scale(tree.position, data.size);
                var view = camera.InverseTransformPoint(world);
                if (view.z < 51f || view.z > 245f || Mathf.Abs(view.x) > view.z) continue;
                var point = dock.InverseTransformPoint(world);
                if (Mathf.Abs(point.x) <= StudyWidth - 1 && point.z >= -65f && point.z <= (StudyLength - 1) * 2f - 65f)
                    yield return point;
            }
        }

        private static bool IsConifer(string name) =>
            name.Contains("spruce", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("pine", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("fir", StringComparison.OrdinalIgnoreCase);

        public static void FinishLandscape()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var monitor = UnityEngine.Object.FindAnyObjectByType<SurveillanceMonitor>();
            var channel = new SerializedObject(monitor).FindProperty("channels").GetArrayElementAtIndex(0);
            var camera = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
            var lake = GameObject.Find("Lake_NorthLake").transform;
            var data = terrain.terrainData;
            var land = terrain.GetPosition();
            var prototype = Array.FindIndex(data.treePrototypes, tree => IsConifer(tree.prefab.name));
            if (!camera || prototype < 0)
                throw new InvalidOperationException("North dock needs a camera mount and a terrain conifer. Found " +
                    string.Join(", ", data.treePrototypes.Select(tree => tree.prefab.name)));

            const float cellSize = 3.7f;
            Vector2Int Cell(Vector3 at) => new(Mathf.FloorToInt(at.x / cellSize), Mathf.FloorToInt(at.z / cellSize));
            var occupied = new Dictionary<Vector2Int, List<Vector3>>();
            void Reserve(Vector3 at)
            {
                var cell = Cell(at);
                if (!occupied.TryGetValue(cell, out var bin)) occupied[cell] = bin = new List<Vector3>();
                bin.Add(at);
            }

            var instances = data.treeInstances.ToList();
            foreach (var tree in instances)
            {
                if (tree.heightScale < .54f) continue;
                var world = land + Vector3.Scale(tree.position, data.size);
                if ((world - lake.position).sqrMagnitude < 270f * 270f) Reserve(world);
            }
            foreach (Transform item in GameObject.Find("North Dock shoreline").transform)
                if (item.name.Contains("Spruce", StringComparison.OrdinalIgnoreCase)) Reserve(item.position);

            var start = instances.Count;
            var random = new System.Random(881);
            float Vary(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (var row = 0; row < 4; row++)
            for (var step = 0; step < 220; step++)
            {
                var angle = (step + row * .4f) * Mathf.PI * 2f / 220 + Vary(-.01f, .01f);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var radius = LWLayout.LakeR(0, angle) * data.size.x;
                var point = lake.position + direction * (radius + 3.8f + 5.9f * row + Vary(-1.3f, 1.5f));
                var height = Vary(.82f, 1.40f);
                var width = Vary(.76f, 1.17f);
                var yaw = Vary(0f, Mathf.PI * 2f);
                point.y = land.y + terrain.SampleHeight(point);
                var view = camera.InverseTransformPoint(point);
                if (point.y < lake.position.y + .85f || view.z < 52f || view.z > 228f ||
                    Mathf.Abs(view.x) > .89f * view.z) continue;

                var normalized = point - land;
                normalized = new Vector3(normalized.x / data.size.x, normalized.y / data.size.y, normalized.z / data.size.z);
                if (data.GetSteepness(normalized.x, normalized.z) > 34f) continue;
                var cell = Cell(point);
                var crowded = false;
                for (var x = -1; x <= 1 && !crowded; x++)
                for (var z = -1; z <= 1 && !crowded; z++)
                    if (occupied.TryGetValue(cell + new Vector2Int(x, z), out var bin))
                        crowded = bin.Any(other => (new Vector2(other.x - point.x, other.z - point.z)).sqrMagnitude < cellSize * cellSize);
                if (crowded) continue;
                Reserve(point);
                instances.Add(new TreeInstance
                {
                    position = normalized,
                    prototypeIndex = prototype,
                    heightScale = height,
                    widthScale = width,
                    rotation = yaw,
                    color = Color.white,
                    lightmapColor = Color.white
                });
            }
            if (instances.Count != start)
            {
                data.SetTreeInstances(instances.ToArray(), false);
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"North Dock distant shoreline: {instances.Count - start} conifers added to the instanced forest.");
            ExportStudy();
        }

        public static void ApplyAndExportStudy()
        {
            Apply();
            ExportStudy();
        }

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var dock = GameObject.Find("North Dock").transform;
            var detail = dock.Find("Dock details");
            ReplaceGeometry(detail, dock, detail.Find("Moored wooden rowboat"));

            var lake = GameObject.Find("Lake_NorthLake").GetComponent<Renderer>();
            DressApproach(dock, UnityEngine.Object.FindAnyObjectByType<Terrain>(), lake.transform.position.y);
            var day = lake.sharedMaterial;
            var night = AssetDatabase.LoadAssetAtPath<Material>(ModelFolder + "/North Dock Night Water.mat");
            if (night == null)
            {
                night = new Material(day);
                AssetDatabase.CreateAsset(night, ModelFolder + "/North Dock Night Water.mat");
            }
            night.SetColor("_BaseColor", new Color(.115f, .21f, .24f));
            night.SetFloat("_GlintStrength", .016f);
            night.SetFloat("_ReflectionRoughness", .46f);
            night.SetFloat("_ReflectionStrength", .47f);
            night.SetFloat("_RippleContrast", .12f);
            night.SetFloat("_RippleIrregularity", .9f);
            EditorUtility.SetDirty(night);

            var lighting = UnityEngine.Object.FindAnyObjectByType<ReserveDayNight>();
            var binding = new SerializedObject(lighting);
            binding.FindProperty("northDockLake").objectReferenceValue = lake;
            binding.FindProperty("northDockNightWater").objectReferenceValue = night;
            binding.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save CAM 01 art pass.");
            AssetDatabase.SaveAssets();
        }

        private static void DressApproach(Transform dock, Terrain terrain, float lakeLevel)
        {
            var previous = dock.Find("Shoreline approach");
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var approach = new GameObject("Shoreline approach").transform;
            approach.SetParent(dock, false);
            var stone = AssetDatabase.LoadAssetAtPath<Mesh>(LWAssets.MeshDir + "/Reserve_ScannedMossRock_LOD0.asset");
            var stoneMaterial = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Reserve_ScannedMossRock.mat");
            var fern = AssetDatabase.LoadAssetAtPath<GameObject>(LWAssets.PrefabDir + "/Understory_fern_02.prefab");
            var reeds = AssetDatabase.LoadAssetAtPath<GameObject>(LWAssets.PrefabDir + "/Forest_Shore_Reeds.prefab");
            var shrub = AssetDatabase.LoadAssetAtPath<GameObject>(LWAssets.PrefabDir + "/Understory_shrub_02.prefab");
            var random = new System.Random(401);
            float Jitter() => (float)random.NextDouble();

            for (var row = 0; row < 8; row++)
            for (var column = 0; column < 11; column++)
            {
                var x = -8f + (column + Jitter()) * 2.3f;
                var z = -22f + (row + Jitter()) * 1.6f;
                var world = dock.TransformPoint(new Vector3(x, 0f, z));
                world.y = terrain.GetPosition().y + terrain.SampleHeight(world);
                var elevation = world.y - lakeLevel;
                var pathCenter = Mathf.Sin(Mathf.Max(0f, -z - 12f) * .17f) * 2.1f;
                if (elevation < .03f || (z < -11f && Mathf.Abs(x - pathCenter) < 1.75f) ||
                    (z >= -12f && Mathf.Abs(x) < 1.65f) ||
                    (z < -19f && x > 12f)) continue;

                var rotation = Quaternion.Euler(0f, Jitter() * 360f, 0f);
                if ((column + 2 * row) % 4 == 0)
                {
                    var width = Mathf.Lerp(.31f, 1.35f, Jitter());
                    var node = new GameObject("Waterline stone", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    node.SetParent(approach, false);
                    node.GetComponent<MeshFilter>().sharedMesh = stone;
                    node.GetComponent<MeshRenderer>().sharedMaterial = stoneMaterial;
                    var size = stone.bounds.size;
                    node.localScale = new Vector3(width / size.x, width * .62f / size.y, width * .85f / size.z);
                    node.SetPositionAndRotation(world + Vector3.up * width * .13f -
                        rotation * Vector3.Scale(stone.bounds.center, node.localScale), rotation);
                }
                else
                {
                    var prefab = elevation < .43f ? reeds : ((row + column) % 5 == 0 ? shrub : fern);
                    var plant = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, approach)).transform;
                    plant.SetPositionAndRotation(world, rotation);
                    plant.localScale *= Mathf.Lerp(.72f, 1.12f, Jitter());
                }
            }
        }

        internal static void ReplaceGeometry(Transform detail, Transform dock, Transform boat)
        {
            var deckModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/NorthDockDeck.fbx");
            var boatModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/NorthDockRowboat.fbx");
            if (!deckModel || !boatModel) return;

            var timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Dock-Timber.mat");
            var paint = LWAssets.Mat("NorthDock_BoatGreen", new Color(.19f, .28f, .19f), .29f);
            var oiled = LWAssets.Mat("NorthDock_OiledWood", new Color(.34f, .24f, .13f), .28f);
            var metal = LWAssets.Mat("NorthDock_Galvanized", new Color(.33f, .36f, .34f), .4f, .68f);
            var deck = Install(detail, deckModel, "Blender deck", timber, paint, oiled, metal);
            var hull = Install(boat, boatModel, "Blender rowboat", timber, paint, oiled, metal);
            var deckBounds = BoundsInParent(deck, dock);
            var boatBounds = BoundsInParent(hull, boat);
            if (deckBounds.size.z < 26f || deckBounds.size.x < 6f || Mathf.Abs(deckBounds.max.y) > .4f ||
                boatBounds.size.z < 4f || boatBounds.size.x < 1.5f || boatBounds.size.y > 1.2f ||
                boatBounds.max.y < .5f || Mathf.Abs(boatBounds.max.z - 2.12f) > .22f ||
                VerticesInParent(deck, dock).Any(point => Mathf.Abs(point.x) > 2f && point.z < 11f) ||
                !VerticesInParent(deck, dock).Any(point => Mathf.Abs(point.x) > 3f && point.z > 14f))
                throw new InvalidOperationException($"Unexpected Blender import axis or scale: deck {deckBounds}, boat {boatBounds}.");

            foreach (var part in detail.Cast<Transform>().Where(part =>
                         part.name is "Walkway plank" or "Landing plank" or "Walkway beam").ToArray())
                UnityEngine.Object.DestroyImmediate(part.gameObject);
            foreach (var part in boat.Cast<Transform>().Where(part => part != hull).ToArray())
                UnityEngine.Object.DestroyImmediate(part.gameObject);
            Debug.Log($"CAM 01 Blender meshes verified in metres. Deck {deckBounds.size:F2}, rowboat {boatBounds.size:F2}.");
        }

        private static Transform Install(Transform parent, GameObject asset, string name, Material timber,
            Material paint, Material oiled, Material metal)
        {
            var previous = parent.Find(name);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var model = ((GameObject)PrefabUtility.InstantiatePrefab(asset, parent)).transform;
            model.name = name;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(material => material.name switch
                {
                    "WeatheredTimber" => timber,
                    "HullPaint" => paint,
                    "OiledWood" => oiled,
                    "Galvanized" => metal,
                    _ => throw new InvalidOperationException($"Unknown Blender material slot {material.name}.")
                }).ToArray();
            return model;
        }

        private static System.Collections.Generic.IEnumerable<Vector3> VerticesInParent(Transform model, Transform parent)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            foreach (var vertex in filter.sharedMesh.vertices)
                yield return parent.InverseTransformPoint(filter.transform.TransformPoint(vertex));
        }

        private static Bounds BoundsInParent(Transform model, Transform parent)
        {
            var found = false;
            var bounds = new Bounds();
            foreach (var point in VerticesInParent(model, parent))
            {
                if (!found)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else bounds.Encapsulate(point);
            }
            return bounds;
        }
    }
}
