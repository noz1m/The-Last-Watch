using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveWildlifePopulation
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Wildlife = LWAssets.Root + "/Wildlife/";
        private const float CellSize = 2f;

        [MenuItem("The Last Watch/Upgrade reserve wildlife")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LWAssets.Begin();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var area = Object.FindAnyObjectByType<ReserveMapArea>();
            var player = Object.FindAnyObjectByType<TowerPlayerController>();
            var root = GameObject.Find("Reserve wildlife").transform;
            var material = AssetDatabase.LoadAssetAtPath<Material>(Wildlife + "Wildlife.mat");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            var map = BakeHabitat(terrain, out var columns, out var land);
            if (!root.TryGetComponent<ReserveWildlifeHabitat>(out var habitat))
                habitat = root.gameObject.AddComponent<ReserveWildlifeHabitat>();
            habitat.Configure(terrain, area, map, columns, CellSize, player.transform,
                GameObject.Find("Prototype-Camera").GetComponent<Camera>(),
                GameObject.Find("Reserve-CCTV-Camera").GetComponent<Camera>());

            var animals = root.Cast<Transform>().Where(item => item.GetComponent<LODGroup>() && !item.name.StartsWith("Watcher")).ToArray();
            var meshes = new Mesh[10, 3];
            var types = new[] { "Red fox", "Red squirrel", "Gray wolf", "Brown bear", "Crow", "Tawny owl", "Great tit",
                "Crow in flight", "Tawny owl in flight", "Great tit in flight" };
            int index = 0;
            foreach (var animal in animals)
            {
                var type = Array.FindIndex(types, name => animal.name.StartsWith(name + " ·", StringComparison.Ordinal));
                if (type < 0) throw new InvalidOperationException($"Unknown species {animal.name}.");
                var position = FindNearbyLand(animal.position, terrain, columns, land, type >= 7, index);
                animal.SetPositionAndRotation(position, Quaternion.Euler(0, index * 137.5f, 0));
                var group = animal.GetComponent<LODGroup>();
                var lods = group.GetLODs();
                for (int lod = 0; lod < lods.Length; lod++)
                {
                    var filter = lods[lod].renderers[0].GetComponent<MeshFilter>();
                    // Recreate from the immutable FBX if the scene already has the normalized mesh.
                    if (!meshes[type, lod])
                        meshes[type, lod] = NormalizeModel(type, lod);
                    filter.sharedMesh = meshes[type, lod];
                    SetIdentityWithinAnimal(filter.transform, animal);
                    lods[lod].renderers[0].sharedMaterial = material;
                    lods[lod].renderers[0].shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                ApplyLods(group, lods, .065f, .025f, .008f);
                ConfigureAnimal(animal, habitat, (ReserveWildlife.Species)type, 923 + index * 1771, lods);
                index++;
            }
            foreach (var prior in root.Cast<Transform>().Where(item => item.name.StartsWith("Watcher ", StringComparison.Ordinal)).ToArray())
                Object.DestroyImmediate(prior.gameObject);

            var watcherModels = new[] { WatcherMesh(0), WatcherMesh(1), WatcherMesh(2) };
            var mistRoot = root.Find("Lookout mist");
            if (mistRoot) Object.DestroyImmediate(mistRoot.gameObject);
            mistRoot = new GameObject("Lookout mist").transform;
            mistRoot.SetParent(root, false);
            var mistMesh = AssetDatabase.LoadAssetAtPath<Mesh>(LWAssets.Root + "/Meshes/Forest_LowMist.asset");
            var mistMaterial = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.Root + "/Materials/Forest_LowMist.mat");
            var lookout = new[] { GameObject.Find("Prototype-Tower-Room"), GameObject.Find("South watchtower") };
            for (int i = 0; i < lookout.Length; i++)
            {
                var view = lookout[i].GetComponentInChildren<TowerBinocularMount>().View;
                var location = FindWatcherSite(view, terrain, columns, land);
                var shadow = new GameObject($"Watcher {i + 1}").transform;
                shadow.SetParent(root, false);
                var facing = Vector3.ProjectOnPlane(view.position - location, Vector3.up);
                shadow.SetPositionAndRotation(location, Quaternion.LookRotation(facing));
                var group = shadow.gameObject.AddComponent<LODGroup>();
                var levels = new LOD[3];
                for (int lod = 0; lod < levels.Length; lod++)
                {
                    var part = new GameObject($"LOD{lod}", typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(shadow, false);
                    part.GetComponent<MeshFilter>().sharedMesh = watcherModels[lod];
                    var renderer = part.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    levels[lod] = new LOD(0, new Renderer[] { renderer });
                }
                ApplyLods(group, levels, .055f, .022f, .006f);
                ConfigureAnimal(shadow, habitat, ReserveWildlife.Species.Watcher, 9071 + i * 371, levels);
                var banks = new GameObject($"Hollow near lookout {i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                banks.transform.SetParent(mistRoot, false);
                banks.GetComponent<MeshFilter>().sharedMesh = mistMesh;
                var mist = banks.GetComponent<MeshRenderer>();
                mist.sharedMaterial = mistMaterial;
                mist.shadowCastingMode = ShadowCastingMode.Off;
                mist.receiveShadows = false;
                var mistCenter = location - facing.normalized * 14f;
                mistCenter.y = terrain.SampleHeight(mistCenter) + terrain.GetPosition().y - 1.05f;
                banks.transform.SetPositionAndRotation(mistCenter, Quaternion.Euler(0, 11f + i * 33f, 0));
                Debug.Log($"Binocular sightline {i + 1} · {Vector3.Distance(view.position, location):F0} m · {location:F1}");
            }

            Debug.Log($"Wildlife habitat · {index} animals, {lookout.Length} watchers · {land.Count(cell => cell == ReserveWildlifeHabitat.GroundCell)} walkable cells");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save wildlife habitat.");
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureAnimal(Transform animal, ReserveWildlifeHabitat habitat, ReserveWildlife.Species type,
            int seed, LOD[] levels)
        {
            if (!animal.TryGetComponent<ReserveWildlife>(out var movement)) movement = animal.gameObject.AddComponent<ReserveWildlife>();
            movement.Configure(habitat, type, seed, levels.SelectMany(level => level.renderers).ToArray());
        }

        private static void ApplyLods(LODGroup group, LOD[] levels, float near, float medium, float far)
        {
            levels[0].screenRelativeTransitionHeight = near;
            levels[1].screenRelativeTransitionHeight = medium;
            levels[2].screenRelativeTransitionHeight = far;
            group.SetLODs(levels);
            group.RecalculateBounds();
            group.size *= 1.16f;
        }

        private static void SetIdentityWithinAnimal(Transform model, Transform animal)
        {
            while (model != animal)
            {
                model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                model.localScale = Vector3.one;
                model = model.parent;
            }
        }

        private static Mesh NormalizeModel(int type, int lod)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Wildlife}Wildlife_{type:00}_LOD{lod}.fbx");
            var filter = asset.GetComponentInChildren<MeshFilter>();
            var source = filter.sharedMesh;
            var mesh = LWAssets.MeshAsset($"ReserveWildlife_{type:00}_LOD{lod}");
            var points = source.vertices;
            var normals = source.normals;
            // All source models face along the same axis in Blender. Normalize them to Unity forward.
            var matrix = Matrix4x4.Rotate(Quaternion.Euler(0, -90f, 0)) * filter.transform.localToWorldMatrix;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = matrix.MultiplyPoint3x4(points[i]);
                normals[i] = matrix.MultiplyVector(normals[i]).normalized;
            }
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.colors32 = source.colors32;
            mesh.triangles = source.triangles;
            mesh.RecalculateBounds();
            // The curve of outstretched wings and the head are animated on the GPU.
            var bounds = mesh.bounds;
            bounds.Expand(bounds.size * .35f + Vector3.one * .08f);
            mesh.bounds = bounds;
            EditorUtility.SetDirty(mesh);
            if (lod == 0) Debug.Log($"Wildlife source {type} · {mesh.vertexCount} vertices · {bounds}");
            return mesh;
        }

        private static TextAsset BakeHabitat(Terrain terrain, out int columns, out byte[] land)
        {
            var origin = terrain.GetPosition();
            var data = terrain.terrainData;
            var size = data.size;
            columns = Mathf.CeilToInt(size.x / CellSize);
            int rows = Mathf.CeilToInt(size.z / CellSize);
            var surface = new float[columns * rows];
            land = new byte[surface.Length];
            for (int z = 1; z < rows - 1; z++)
            for (int x = 1; x < columns - 1; x++)
            {
                float u = (x + .5f) * CellSize / size.x;
                float v = (z + .5f) * CellSize / size.z;
                int offset = z * columns + x;
                surface[offset] = data.GetInterpolatedHeight(u, v) + origin.y;
                if (surface[offset] >= origin.y + 10f)
                    land[offset] = data.GetSteepness(u, v) < 26f ? ReserveWildlifeHabitat.GroundCell : ReserveWildlifeHabitat.AirCell;
            }

            // Rasterize the actual rendered water surfaces rather than using rectangular lake bounds.
            var water = GameObject.Find("Water").GetComponentsInChildren<MeshFilter>();
            foreach (var renderer in water)
            {
                var mesh = renderer.sharedMesh;
                var vertices = mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    ClearWater(land, surface, columns, rows, origin,
                        vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]], renderer.name == "Ocean");
            }

            var open = (byte[])land.Clone();
            for (int z = 1; z < rows - 1; z++)
            for (int x = 1; x < columns - 1; x++)
            {
                int cell = z * columns + x;
                if (land[cell] == ReserveWildlifeHabitat.GroundCell &&
                    (open[cell - 1] != ReserveWildlifeHabitat.GroundCell || open[cell + 1] != ReserveWildlifeHabitat.GroundCell ||
                     open[cell - columns] != ReserveWildlifeHabitat.GroundCell || open[cell + columns] != ReserveWildlifeHabitat.GroundCell))
                    land[cell] = ReserveWildlifeHabitat.AirCell;
            }

            const string path = Wildlife + "Habitat.bytes";
            File.WriteAllBytes(path, land);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        }

        private static void ClearWater(byte[] land, float[] ground, int width, int depth, Vector3 origin,
            Vector3 a, Vector3 b, Vector3 c, bool offshore)
        {
            var u = b - a;
            var v = c - a;
            float area = u.x * v.z - u.z * v.x;
            if (Mathf.Abs(area) < .005f) return;
            int minX = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, b.x, c.x) - origin.x) / CellSize), 0, width - 1);
            int maxX = Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.x, b.x, c.x) - origin.x) / CellSize), 0, width - 1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.z, b.z, c.z) - origin.z) / CellSize), 0, depth - 1);
            int maxZ = Mathf.Clamp(Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) - origin.z) / CellSize), 0, depth - 1);
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                int index = z * width + x;
                if (land[index] == 0) continue;
                var p = origin + new Vector3((x + .5f) * CellSize, 0, (z + .5f) * CellSize) - a;
                float s = (p.x * v.z - p.z * v.x) / area;
                float t = (u.x * p.z - u.z * p.x) / area;
                if (s >= 0 && t >= 0 && s + t <= 1 && a.y + s * u.y + t * v.y > ground[index] - .25f)
                    land[index] = offshore ? (byte)0 : ReserveWildlifeHabitat.AirCell;
            }
        }

        private static bool ValidLand(Vector3 point, Terrain terrain, int columns, byte[] land)
        {
            var offset = point - terrain.GetPosition();
            int x = Mathf.FloorToInt(offset.x / CellSize);
            int z = Mathf.FloorToInt(offset.z / CellSize);
            return x >= 0 && x < columns && z >= 0 && z < land.Length / columns &&
                land[z * columns + x] == ReserveWildlifeHabitat.GroundCell;
        }

        private static Vector3 FindNearbyLand(Vector3 origin, Terrain terrain, int columns, byte[] land, bool flies, int seed)
        {
            for (int i = 0; i < 320; i++)
            {
                var radius = i < 80 ? i * .43f : 34.4f + (i - 80) * .64f;
                var candidate = origin + Quaternion.Euler(0, seed * 37f + i * 137.5f, 0) * Vector3.forward * radius;
                if (!ValidLand(candidate, terrain, columns, land)) continue;
                candidate.y = terrain.SampleHeight(candidate) + terrain.GetPosition().y;
                if (Physics.CheckSphere(candidate + Vector3.up * .70f, .42f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) continue;
                if (flies) candidate.y += 20f;
                return candidate;
            }
            throw new InvalidOperationException($"No usable wildlife spawn near {origin:F2}.");
        }

        private static Vector3 FindWatcherSite(Transform view, Terrain terrain, int columns, byte[] land)
        {
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            var trees = terrain.terrainData.treeInstances.Where(tree => tree.heightScale >= .40f)
                .Select(tree => (Position: origin + Vector3.Scale(tree.position, size), tree.heightScale)).ToArray();
            var best = float.NegativeInfinity;
            var selected = Vector3.zero;
            for (float distance = 85f; distance <= 240f; distance += 8f)
            for (int angle = -32; angle <= 32; angle += 4)
            {
                var point = view.position + Quaternion.Euler(0, angle, 0) * forward * distance;
                if (!ValidLand(point, terrain, columns, land)) continue;
                point.y = terrain.SampleHeight(point) + origin.y;
                if (Physics.CheckSphere(point + Vector3.up, .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var subject = point + Vector3.up * 2.12f;
                if (Physics.Linecast(view.position, subject, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var ray = subject - view.position;
                var planar = Vector3.ProjectOnPlane(ray, Vector3.up);
                var score = 34f - Mathf.Abs(angle) * .48f - Mathf.Abs(distance - 137f) * .14f;
                foreach (var tree in trees)
                {
                    var relative = tree.Position - view.position;
                    var dot = Vector3.Dot(Vector3.ProjectOnPlane(relative, Vector3.up), planar) / planar.sqrMagnitude;
                    if (dot <= .07f || dot >= 1f) continue;
                    var closest = view.position + ray * dot;
                    if (closest.y > tree.Position.y + tree.heightScale * 11f || closest.y < tree.Position.y + .45f) continue;
                    if (Vector2.Distance(new Vector2(tree.Position.x, tree.Position.z), new Vector2(closest.x, closest.z)) <
                        tree.heightScale * (closest.y - tree.Position.y < 2.3f ? .44f : 2.2f)) score -= 8f;
                }
                if (score <= best) continue;
                best = score;
                selected = point;
            }
            if (float.IsNegativeInfinity(best)) throw new InvalidOperationException("No clear sightline for a forest watcher.");
            return selected;
        }

        private static Mesh WatcherMesh(int lod)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var colors = new List<Color>();
            int segments = lod == 0 ? 12 : lod == 1 ? 8 : 5;
            Color hide = new Color(.037f, .042f, .037f);
            Color ribs = new Color(.067f, .070f, .054f);
            Color bone = new Color(.18f, .18f, .136f);
            Tube(hide, (new Vector3(0, 1.20f, 0), .21f, .13f), (new Vector3(0, 1.52f, -.045f), .172f, .114f),
                (new Vector3(0, 1.8f, -.08f), .274f, .17f), (new Vector3(0, 2.04f, -.115f), .360f, .17f),
                (new Vector3(0, 2.18f, -.063f), .204f, .105f), (new Vector3(0, 2.24f, .033f), .077f, .081f));
            Tube(ribs, (new Vector3(0, 2.10f, .015f), .102f, .11f), (new Vector3(0, 2.22f, .11f), .080f, .08f),
                (new Vector3(0, 2.32f, .165f), .121f, .127f), (new Vector3(0, 2.51f, .128f), .108f, .101f),
                (new Vector3(0, 2.58f, .061f), .025f, .045f));
            foreach (var side in new[] { -1f, 1f })
            {
                Tube(hide, (new Vector3(side * .16f, .045f, .137f), .09f, .19f),
                    (new Vector3(side * .16f, .15f, -.011f), .063f, .080f),
                    (new Vector3(side * .24f, .67f, .109f), .066f, .072f),
                    (new Vector3(side * .16f, 1.04f, -.004f), .10f, .103f),
                    (new Vector3(side * .13f, 1.33f, -.008f), .12f, .128f));
                Tube(hide, (new Vector3(side * .54f, .68f, .108f), .052f, .054f),
                    (new Vector3(side * .57f, .97f, .011f), .051f, .057f),
                    (new Vector3(side * .51f, 1.36f, -.028f), .077f, .082f),
                    (new Vector3(side * .44f, 1.59f, -.235f), .085f, .082f),
                    (new Vector3(side * .29f, 2.035f, -.145f), .129f, .108f));
                Tube(ribs, (new Vector3(side * .51f, .58f, .134f), .014f, .018f),
                    (new Vector3(side * .54f, .74f, .124f), .053f, .078f));
                if (lod < 2)
                {
                    Tube(bone, (new Vector3(side * .047f, 2.384f, .284f), .014f, .011f),
                        (new Vector3(side * .046f, 2.418f, .27f), .014f, .011f));
                    for (int finger = 0; finger < 3; finger++)
                        Tube(ribs, (new Vector3(side * (.521f + finger * .026f), .50f - finger * .045f, .158f), .008f, .011f),
                            (new Vector3(side * (.521f + finger * .026f), .64f, .135f), .015f, .016f));
                }
            }
            var mesh = LWAssets.MeshAsset($"ReserveWildlife_Watcher_LOD{lod}");
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(new Vector3(.7f, .65f, .8f));
            mesh.bounds = bounds;
            EditorUtility.SetDirty(mesh);
            return mesh;

            void Tube(Color color, params (Vector3 Center, float Width, float Depth)[] rings)
            {
                int start = vertices.Count;
                foreach (var ring in rings)
                {
                    for (int i = 0; i < segments; i++)
                    {
                        var angle = i * Mathf.PI * 2 / segments;
                        var offset = new Vector3(Mathf.Cos(angle) * ring.Width, 0, Mathf.Sin(angle) * ring.Depth);
                        vertices.Add(ring.Center + offset);
                        colors.Add(color * (1f + .13f * Mathf.Sin(i * 7.13f + ring.Center.y * 16f)));
                    }
                }
                for (int j = 1; j < rings.Length; j++)
                for (int i = 0; i < segments; i++)
                {
                    int previous = start + (j - 1) * segments;
                    int current = previous + segments;
                    int next = (i + 1) % segments;
                    indices.Add(previous + i); indices.Add(current + i); indices.Add(current + next);
                    indices.Add(previous + i); indices.Add(current + next); indices.Add(previous + next);
                }
            }
        }
    }
}
