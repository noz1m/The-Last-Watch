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
    public static class ReserveEnvironment
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private static readonly string[] Towers = { "Prototype-Tower-Room", "South watchtower" };

        public static void Inspect()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var root in scene.GetRootGameObjects())
                Debug.Log($"AUDIT ROOT {root.name} {root.transform.position} ({root.transform.childCount})");
            foreach (var name in new[] { "CentralHub", "Campsites", "American roadside corridor", "Reserve security cameras" })
                foreach (Transform item in GameObject.Find(name).transform)
                    Debug.Log($"AUDIT SITE {name}/{item.name} {item.position} scripts={string.Join(",", item.GetComponentsInChildren<MonoBehaviour>().Select(script => script.GetType().Name).Distinct())}");
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                Debug.Log($"AUDIT CAMERA {camera.name} enabled={camera.enabled} active={camera.gameObject.activeInHierarchy}");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            foreach (var name in Towers.Concat(new[] { "Tower approach", "South tower stairs", "Ranger shack" }))
            {
                var item = GameObject.Find(name).transform;
                var p = item.position;
                Debug.Log($"AUDIT HILL {name} {p:F1} parent={item.parent?.name} terrain {Ground(terrain,p):F2}; N {Ground(terrain,p+Vector3.forward*65):F2} S {Ground(terrain,p+Vector3.back*65):F2} E {Ground(terrain,p+Vector3.right*65):F2} W {Ground(terrain,p+Vector3.left*65):F2}");
            }
        }

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var originalTerrain = terrain.terrainData;
            var towers = Towers.Select(name => GameObject.Find(name).transform).ToArray();
            var hub = GameObject.Find("CentralHub").transform;
            var roadside = GameObject.Find("American roadside corridor").transform;
            var camps = GameObject.Find("Campsites").transform;
            var cameras = new SerializedObject(Object.FindAnyObjectByType<SurveillanceMonitor>());
            var paths = SampleRoads(terrain);
            Cleanup(hub, roadside, cameras);
            InstallOptics(towers, hub.position);
            GradeHills(terrain, towers, paths, camps);
            ArrangeTents(terrain, camps);
            ReserveGroundCover.Apply(terrain, towers, camps, roadside);
            ImproveForest(terrain);
            ReserveSurfaceTextures.ImproveBuildings();
            RenderSettings.fogDensity = .0011f;
            RenderSettings.fogColor = new Color(.115f, .151f, .190f);
            RenderSettings.ambientLight = new Color(.26f, .31f, .38f);
            var moon = GameObject.Find("Prototype-Key-Light").GetComponent<Light>();
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = .70f;
            EditorUtility.SetDirty(originalTerrain);
            ExpandPlayableReserve.Validate();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save reserve.");
            AssetDatabase.SaveAssets();
        }

        private static void Cleanup(Transform hub, Transform roadside, SerializedObject monitor)
        {
            var components = Object.FindObjectsByType<Component>(FindObjectsInactive.Include);
            var allowed = new Dictionary<string, int> { ["FireStation"] = 0, ["GasStation"] = 1, ["Motel"] = 2 };
            foreach (var oldName in new[] { "FireStation", "RescueStation", "Helipad", "RangerBase", "Clinic", "HunterLodge",
                "Motel", "MotelParking", "Store", "StoreParking", "GasStation" })
            {
                var old = hub.Find(oldName);
                if (allowed.TryGetValue(oldName, out var index))
                {
                    var mapPin = old.GetComponent<MapPOI>();
                    if (mapPin)
                        EditorUtility.CopySerialized(mapPin, roadside.GetChild(index).gameObject.AddComponent<MapPOI>());
                }
                RemoveScenery(old, components);
            }
            foreach (var name in new[] { "Ranger shack", "Ranger shack roof", "Ranger window" })
                RemoveScenery(GameObject.Find(name).transform, components);
            foreach (var item in hub.Cast<Transform>().Where(child => child.name == "CCTV_Camera").ToArray())
                RemoveScenery(item, components);

            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (camera.name != "View" || camera.enabled || Referenced(new Object[] { camera }, components)) continue;
                foreach (var listener in camera.GetComponents<AudioListener>())
                    if (!listener.enabled) Object.DestroyImmediate(listener);
                Object.DestroyImmediate(camera);
            }

            var terrain = Object.FindAnyObjectByType<Terrain>();
            var channels = monitor.FindProperty("channels");
            foreach (var entry in new[] {
                (index: 5, lot: 0, offset: new Vector3(40, 0, -27), target: new Vector3(22, 2, -29), text: "RANGER VEHICLE PARKING"),
                (index: 6, lot: 0, offset: new Vector3(-33, 0, -15), target: new Vector3(0, 3, -29), text: "FIRE STATION GARAGES"),
                (index: 7, lot: 2, offset: new Vector3(-29, 0, -12), target: new Vector3(0, 3, -34), text: "MOTEL COURTYARD")
            })
            {
                var channel = channels.GetArrayElementAtIndex(entry.index);
                var mount = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
                var post = mount.parent;
                var point = roadside.GetChild(entry.lot).position + entry.offset;
                point.y = Ground(terrain, point);
                post.position = point;
                var target = roadside.GetChild(entry.lot).position + entry.target;
                mount.rotation = Quaternion.LookRotation(target - mount.position);
                channel.FindPropertyRelative("label").stringValue = entry.text;
                channel.FindPropertyRelative("fieldOfView").floatValue = 48f;
            }
            monitor.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"RESERVE CLEANUP: {Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length} rendering cameras; {channels.arraySize} linked CCTV feeds.");
        }

        private static void RemoveScenery(Transform root, Component[] components)
        {
            var branch = root.GetComponentsInChildren<Component>(true);
            var owned = new HashSet<Object>(branch);
            foreach (var part in branch) owned.Add(part.gameObject);
            if (Referenced(owned, components))
                throw new InvalidOperationException("Scene object has an external serialized dependency: " + root.name);
            Object.DestroyImmediate(root.gameObject);
        }

        private static bool Referenced(IEnumerable<Object> targets, Component[] components)
        {
            var objects = new HashSet<Object>(targets);
            foreach (var component in components)
            {
                if (!component || objects.Contains(component) || component is Transform ||
                    component is Renderer || component is Collider || component is MeshFilter) continue;
                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        objects.Contains(property.objectReferenceValue)) return true;
            }
            return false;
        }

        private static void InstallOptics(Transform[] towers, Vector3 center)
        {
            for (var i = 0; i < towers.Length; i++)
            {
                var mounts = towers[i].GetComponentsInChildren<TowerBinocularMount>();
                var main = mounts.Single(mount => mount.name == (i == 0 ? "South binoculars" : "North binoculars"));
                foreach (var mount in mounts)
                    if (mount != main) Object.DestroyImmediate(mount.gameObject);
                var aim = center - main.View.position;
                aim.y = 0;
                main.transform.rotation = Quaternion.LookRotation(aim);
                main.View.localRotation = Quaternion.Euler(3.5f, 0, 0);
            }
        }

        private static Vector3[][] SampleRoads(Terrain terrain)
        {
            var data = terrain.terrainData;
            var sampler = new LWTerrain(new LWSettings { size = (int)data.size.x, height = data.size.y,
                heightmapResolution = data.heightmapResolution, compactReserve = true });
            return LWLayout.BuildRoads(sampler.S).Select(road =>
            {
                var path = new SampledPath();
                sampler.SamplePath(road, path, 3f);
                return path.p.Select(uv => terrain.GetPosition() + new Vector3(uv.x * data.size.x, 0, uv.y * data.size.z)).ToArray();
            }).ToArray();
        }

        private static void GradeHills(Terrain terrain, Transform[] towers, Vector3[][] roads, Transform camps)
        {
            var data = terrain.terrainData;
            var n = data.heightmapResolution;
            var original = data.GetHeights(0, 0, n, n);
            var heights = (float[,])original.Clone();
            var size = data.size;
            var step = size.x / (n - 1);
            var origin = terrain.GetPosition();
            foreach (var tower in towers)
            {
                var p = tower.position;
                var baseHeight = Ground(terrain, p);
                var outer = Enumerable.Range(0, 16).Select(i => Ground(terrain, p + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 110f)).ToArray();
                var nearbyCamp = camps.Cast<Transform>().Where(camp => Flat(camp.position, p) < 150f).ToArray();
                var nearbyRoad = roads.SelectMany(road => road).Where(point => Flat(point, p) < 135f).ToArray();
                var x0 = Mathf.RoundToInt((p.x - origin.x) / step);
                var z0 = Mathf.RoundToInt((p.z - origin.z) / step);
                var radius = Mathf.CeilToInt(117f / step);
                for (var z = Mathf.Max(0, z0 - radius); z <= Mathf.Min(n - 1, z0 + radius); z++)
                for (var x = Mathf.Max(0, x0 - radius); x <= Mathf.Min(n - 1, x0 + radius); x++)
                {
                    var point = origin + new Vector3(x * step, 0, z * step);
                    var d = Flat(point, p);
                    if (d <= 28f || d >= 117f) continue;
                    var angle = Mathf.Repeat(Mathf.Atan2(point.x - p.x, point.z - p.z) * Mathf.Rad2Deg / 22.5f, 16);
                    var side = Mathf.FloorToInt(angle);
                    var surrounding = Mathf.Lerp(outer[side], outer[(side + 1) % 16], angle - side);
                    var blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28, 46, d)) *
                        (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(86, 117, d)));
                    foreach (var road in nearbyRoad)
                        blend = Mathf.Min(blend, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(7, 17, Flat(road, point))));
                    foreach (var camp in nearbyCamp)
                        blend = Mathf.Min(blend, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(25, 37, Flat(camp.position, point))));
                    var slope = Mathf.SmoothStep(baseHeight, surrounding, Mathf.InverseLerp(27, 112, d));
                    slope += (Mathf.PerlinNoise(point.x * .033f, point.z * .033f) - .5f) * 1.7f;
                    heights[z,x] = Mathf.Lerp(original[z,x], (slope - origin.y) / size.y, blend * .76f);
                }
            }
            data.SetHeights(0, 0, heights);
            foreach (Transform post in GameObject.Find("Reserve security cameras").transform)
            {
                var point = post.position;
                if (towers.Any(tower => Flat(tower.position, point) < 117f))
                    post.position = new Vector3(point.x, Ground(terrain, point), point.z);
            }
            foreach (var mark in Object.FindObjectsByType<ReserveControlZone>().SelectMany(zone => zone.transform.Cast<Transform>()))
            {
                var p = mark.position;
                if (towers.Any(tower => Flat(tower.position, p) < 117f))
                    mark.position = new Vector3(p.x, Ground(terrain, p), p.z);
            }
        }

        private static void ArrangeTents(Terrain terrain, Transform camps)
        {
            var data = terrain.terrainData;
            var trees = data.treeInstances;
            var origin = terrain.GetPosition();
            var size = data.size;
            var tents = camps.GetComponentsInChildren<Transform>().Where(item => item.name == "Tent").ToArray();
            var east = camps.Cast<Transform>().Where(item => item.position.x > 0f).OrderByDescending(item => item.position.z).ToArray();
            var placed = new List<Vector3>();
            var random = new System.Random(781);
            var physics = new Collider[40];
            foreach (var group in east.Select((camp, index) => (camp, index)))
            {
                var camp = group.camp;
                var selected = tents.Where((tent, i) => i % east.Length == group.index).ToArray();
                var near = trees.Select(tree => origin + Vector3.Scale(tree.position, size)).Where(point => Flat(point, camp.position) < 36f).ToArray();
                foreach (var tent in selected)
                {
                    tent.gameObject.SetActive(false);
                    Physics.SyncTransforms();
                    Vector3 position = default;
                    var normal = Vector3.up;
                    var placedTent = false;
                    for (var trial = 0; trial < 1800 && !placedTent; trial++)
                    {
                        var angle = (float)random.NextDouble() * 360f;
                        var radius = Mathf.Lerp(8.4f, 22f, (float)random.NextDouble());
                        position = camp.position + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                        position.y = Ground(terrain, position);
                        var uv = position - origin;
                        normal = data.GetInterpolatedNormal(uv.x / size.x, uv.z / size.z);
                        if (Vector3.Angle(normal, Vector3.up) > 11 || near.Any(p => Flat(p, position) < 3.6f) ||
                            placed.Any(p => Flat(p, position) < 5.1f)) continue;
                        var hitCount = Physics.OverlapBoxNonAlloc(position + Vector3.up * .5f,
                            new Vector3(2.15f, 1.2f, 2.15f), physics, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        placedTent = !physics.Take(hitCount).Any(hit => !(hit is TerrainCollider) && !hit.transform.IsChildOf(tent) &&
                            !tents.Any(other => hit.transform.IsChildOf(other) && !placed.Any(p => Flat(p, other.position) < .1f)));
                    }
                    if (!placedTent) throw new InvalidOperationException($"Could not ground tent at {camp.name}.");
                    var heading = Vector3.ProjectOnPlane(camp.position - position, normal);
                    tent.SetParent(camp, true);
                    tent.SetPositionAndRotation(position, Quaternion.LookRotation(heading, normal));
                    var body = tent.Find("Body");
                    var bottom = body.GetComponent<MeshFilter>().sharedMesh.vertices.Min(vertex =>
                    {
                        var world = body.TransformPoint(vertex);
                        return world.y - Ground(terrain, world);
                    });
                    tent.position -= Vector3.up * (bottom + .045f);
                    tent.gameObject.SetActive(true);
                    placed.Add(tent.position);
                }
            }
            Debug.Log($"RESERVE CAMPS: {placed.Count} tents grounded across {east.Length} eastern campgrounds.");
        }

        private static void ImproveForest(Terrain terrain)
        {
            LWAssets.Begin();
            var data = terrain.terrainData;
            var prototypes = data.treePrototypes;
            var atlas = ReserveSurfaceTextures.Canopy();
            var barkGrain = ReserveSurfaceTextures.Bark();
            for (var i = 0; i < prototypes.Length; i++)
            {
                var prefab = prototypes[i].prefab;
                if (prefab.name == "Rock_Boulder") continue;
                var species = prefab.name.Contains("Pine") ? 1 : prefab.name.Contains("Birch") ? 2 : prefab.name.Contains("Oak") ? 3 : 0;
                var aged = prefab.name.Contains("Old");
                var bark = LWAssets.Mat(species == 2 ? "Reserve_BirchBark" : "Reserve_Bark",
                    species == 2 ? new Color(.55f,.50f,.44f) : new Color(.25f,.175f,.115f), .08f);
                var greens = new[] { new Color(.20f,.35f,.22f), new Color(.26f,.40f,.225f),
                    new Color(.34f,.47f,.22f), new Color(.28f,.40f,.17f) };
                var leaf = LWAssets.Mat("Reserve_Foliage_" + i, greens[species] * (aged ? .86f : 1f), .09f);
                var proxy = LWAssets.Mat("Reserve_FoliageProxy_" + i, greens[species], .04f);
                bark.mainTexture = barkGrain;
                bark.enableInstancing = true;
                EditorUtility.SetDirty(bark);
                ReserveSurfaceTextures.ConfigureFoliage(leaf, atlas);
                ReserveSurfaceTextures.ConfigureFoliage(proxy, atlas);
                var path = AssetDatabase.GetAssetPath(prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                var lods = root.GetComponentsInChildren<MeshFilter>();
                var first = lods[0];
                // Reset the previous imported mesh's baked transform. Instance dimensions remain unchanged.
                first.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                first.transform.localScale = aged ? new Vector3(1.16f, 1f, 1.16f) : Vector3.one;
                first.sharedMesh = ReserveCanopy.Build("Reserve_Canopy_" + i, species, false);
                first.GetComponent<MeshRenderer>().sharedMaterials = new[] { bark, leaf };
                var lower = lods.Length > 1 ? lods[1] : new GameObject("LOD1", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshFilter>();
                if (!lower.transform.parent) lower.transform.SetParent(root.transform, false);
                lower.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                lower.transform.localScale = first.transform.localScale;
                lower.sharedMesh = ReserveCanopy.Build("Reserve_CanopyLOD_" + i, species, true);
                var lowerMesh = lower.GetComponent<MeshRenderer>();
                lowerMesh.sharedMaterials = new[] { proxy };
                lowerMesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var group = root.GetComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.13f, new Renderer[] { first.GetComponent<MeshRenderer>() }),
                    new LOD(.005f, new Renderer[] { lowerMesh }) });
                group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            var renderer = new SerializedObject(terrain.GetComponent<ReserveForestRenderer>());
            renderer.FindProperty("distantTree").objectReferenceValue = ReserveCanopy.Build("Reserve_DistantConifer", 0, true);
            renderer.FindProperty("distantBroadleaf").objectReferenceValue = ReserveCanopy.Build("Reserve_DistantBroadleaf", 3, true);
            var remoteMaterial = LWAssets.Mat("Reserve_DistantFoliage", new Color(.21f, .34f, .22f), .02f);
            ReserveSurfaceTextures.ConfigureFoliage(remoteMaterial, atlas);
            renderer.FindProperty("distantMaterial").objectReferenceValue = remoteMaterial;
            renderer.ApplyModifiedPropertiesWithoutUndo();
            var trees = data.treeInstances;
            for (var i = 0; i < trees.Length; i++)
            {
                if (prototypes[trees[i].prototypeIndex].prefab.name == "Rock_Boulder") continue;
                var p = trees[i].position;
                var growth = Mathf.PerlinNoise(p.x * 73f, p.z * 73f);
                trees[i].heightScale *= Mathf.Lerp(.82f, 1.12f, growth);
                trees[i].widthScale *= Mathf.Lerp(.87f, 1.12f, growth);
            }
            data.SetTreeInstances(trees, true);
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        private static float Ground(Terrain terrain, Vector3 position) => terrain.GetPosition().y + terrain.SampleHeight(position);
    }
}
