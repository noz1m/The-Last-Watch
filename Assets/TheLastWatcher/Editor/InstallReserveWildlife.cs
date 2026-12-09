using System;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    public static class InstallReserveWildlife
    {
        private const string Folder = "Assets/TheLastWatcher/Generated/Wildlife/";

        [MenuItem("The Last Watch/Install reserve wildlife")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var shader = Shader.Find("The Last Watch/Wildlife Coat");
            if (!shader) throw new InvalidOperationException("Wildlife shader failed to import.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Wildlife.mat");
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, Folder + "Wildlife.mat");
            }
            var old = GameObject.Find("Reserve wildlife");
            if (old) UnityEngine.Object.DestroyImmediate(old);
            var reserve = new GameObject("Reserve wildlife").transform;
            var random = new System.Random(2016);
            var species = new[] { "Red fox", "Red squirrel", "Gray wolf", "Brown bear", "Crow", "Tawny owl", "Great tit",
                "Crow in flight", "Tawny owl in flight", "Great tit in flight" };
            var models = new GameObject[species.Length, 3];
            for (var animal = 0; animal < species.Length; animal++)
            for (var level = 0; level < 3; level++)
            {
                var path = $"{Folder}Wildlife_{animal:00}_LOD{level}.fbx";
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset) throw new InvalidOperationException($"Missing source mesh {path}");
                var mesh = asset.GetComponentInChildren<MeshFilter>().sharedMesh;
                if (!mesh.HasVertexAttribute(VertexAttribute.Color))
                    throw new InvalidOperationException($"No coat colors in {path}");
                models[animal, level] = asset;
            }

            var anchors = new[] { "Prototype-Tower-Room", "South watchtower", "Lake_ForestLake", "Camp_RiverValleyCamp", "Camp_LakesideCamp" };
            for (var zone = 0; zone < anchors.Length; zone++)
            {
                var landmark = GameObject.Find(anchors[zone]);
                if (!landmark) continue;
                for (var animal = 0; animal < species.Length; animal++)
                {
                    var candidate = FindGround(landmark.transform.position, animal, zone);
                    if (!candidate.HasValue) continue;
                    var obj = new GameObject($"{species[animal]} · {zone + 1}");
                    obj.transform.SetParent(reserve, false);
                    obj.transform.position = candidate.Value;
                    obj.transform.rotation = Quaternion.Euler(0, animal >= 7 || animal is 0 or 2 or 3 ? -90 :
                        (float)random.NextDouble() * 360, 0);
                    var lods = new LOD[3];
                    for (var level = 0; level < 3; level++)
                    {
                        var detail = (GameObject)PrefabUtility.InstantiatePrefab(models[animal, level], obj.transform);
                        detail.name = $"LOD{level}";
                        detail.transform.localPosition = Vector3.zero;
                        var renderer = detail.GetComponentInChildren<MeshRenderer>();
                        renderer.sharedMaterial = material;
                        renderer.shadowCastingMode = level == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                        lods[level] = new LOD(new[] { .09f, .034f, .010f }[level], new Renderer[] { renderer });
                    }
                    var group = obj.AddComponent<LODGroup>();
                    group.SetLODs(lods);
                    group.RecalculateBounds();
                }
            }
            if (species.Any(name => !reserve.CastChildrenHave(name)))
                throw new InvalidOperationException("The reserve is missing one of the wildlife models.");
            Debug.Log($"Reserve wildlife installed: {reserve.childCount} animals and flight instances.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save wildlife placement.");
            AssetDatabase.SaveAssets();
            ReserveWildlifePopulation.Apply();

            Vector3? FindGround(Vector3 anchor, int animal, int zone)
            {
                var origin = terrain.GetPosition();
                var size = terrain.terrainData.size;
                for (var attempt = 0; attempt < 28; attempt++)
                {
                    var bearing = animal * 137.5f + zone * 39f + attempt * 19f;
                    var radius = (zone < 2 ? 48f : 37f) + animal * 4f + attempt;
                    var point = anchor + Quaternion.Euler(0, bearing, 0) * Vector3.forward * radius;
                    var uv = new Vector2((point.x - origin.x) / size.x, (point.z - origin.z) / size.z);
                    if (uv.x < .02f || uv.y < .02f || uv.x > .98f || uv.y > .98f) continue;
                    point.y = terrain.SampleHeight(point) + origin.y;
                    if (point.y < origin.y + 12f || terrain.terrainData.GetSteepness(uv.x, uv.y) > 18f) continue;
                    if (animal >= 7) point.y += 12f;
                    return point;
                }
                return null;
            }
        }

        public static void Validate()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var group = GameObject.Find("Reserve wildlife");
            if (!group) throw new InvalidOperationException("Missing wildlife group.");
            var animals = group.GetComponentsInChildren<LODGroup>();
            if (animals.Length != 52 || group.GetComponentsInChildren<ReserveWildlife>().Length != animals.Length ||
                !group.GetComponent<ReserveWildlifeHabitat>())
                throw new InvalidOperationException($"Expected 50 animals and two watchers with habitat and roaming components: {animals.Length}");
            foreach (var animal in animals)
            {
                var lods = animal.GetLODs();
                if (lods.Length != 3) throw new InvalidOperationException($"{animal.name} has an incomplete LOD chain.");
                var meshes = lods.Select(lod => lod.renderers.Single().GetComponent<MeshFilter>().sharedMesh).ToArray();
                if (meshes[0].GetIndexCount(0) > 9_000 || meshes[1].GetIndexCount(0) > 2_700 ||
                    meshes[2].GetIndexCount(0) > 1_500 || lods[0].renderers[0].bounds.size.y < .24f)
                    throw new InvalidOperationException($"{animal.name}: unexpected mesh scale or LOD budget ({lods[0].renderers[0].bounds}; floor {animal.transform.position.y:F3}; indices {string.Join("/", meshes.Select(mesh => mesh.GetIndexCount(0)))}).");
            }
            Debug.Log($"Verified {animals.Length} wildlife placements and 3 LOD levels for each.");
        }

        private static bool CastChildrenHave(this Transform parent, string name) =>
            parent.Cast<Transform>().Any(child => child.name.StartsWith(name + " · ", StringComparison.Ordinal));
    }
}
