using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveForestArt
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Generated = "Assets/TheLastWatcher/Generated/";
        private const StaticEditorFlags StaticProp = StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;

        internal static readonly Vector2[] NorthTrail = {
            new(.381f,.72f), new(.393f,.747f), new(.455f,.763f), new(.396f,.791f),
            new(.481f,.815f), new(.426f,.837f), LWLayout.NorthPeak
        };
        internal static readonly Vector2[] SouthTrail = {
            new(.531f,.257f), new(.513f,.234f), new(.459f,.207f), new(.527f,.185f),
            new(.455f,.162f), new(.503f,.144f), LWLayout.SouthPeak
        };

        [MenuItem("The Last Watch/Apply Optimized Forest Art")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var map = terrain.transform.parent;
            var sites = map.Find("Campsites").Cast<Transform>().Prepend(map.Find("CentralHub")).ToArray();
            var oldArt = map.Find("Forest Art");
            if (oldArt) Object.DestroyImmediate(oldArt.gameObject);
            var art = new GameObject("Forest Art").transform;
            art.SetParent(map, false);

            var lighting = ConfigureLighting();
            ConfigureTerrain(terrain, sites);
            ConfigureFoliage(terrain);
            AddShorelineReeds(terrain);
            GameObjectUtility.SetStaticEditorFlags(terrain.gameObject,
                GameObjectUtility.GetStaticEditorFlags(terrain.gameObject) | StaticEditorFlags.OccluderStatic);
            var shaft = MaterialAsset("Forest_Sunshaft", "The Last Watch/Forest Sunshaft");
            var shaftMesh = ShaftMesh(lighting.transform.forward);
            foreach (var site in sites)
            {
                AddShafts(art, terrain, site, shaftMesh, shaft);
                AddOcclusionArea(art, site.position, site == sites[0] ? 100f : 63f);
            }
            var roadside = map.Find("American roadside corridor");
            foreach (Transform site in roadside) AddOcclusionArea(art, site.position, 80);
            ConfigureLandmarks(map);
            ConfigureReferenceDetail(terrain, map);
            ConfigureBakedLighting();
            SetAccessAndMist(terrain, map);
            BindDayNight(map);

            var weather = Object.FindAnyObjectByType<ReserveWeather>();
            var weatherData = new SerializedObject(weather);
            weatherData.FindProperty("startsRaining").boolValue = false;
            weatherData.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Report(terrain, sites);
        }

        public static void InstallDayNight()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            BindDayNight(Object.FindAnyObjectByType<Terrain>().transform.parent);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BindDayNight(Transform map)
        {
            var key = RenderSettings.sun;
            if (!key.TryGetComponent<ReserveDayNight>(out var toggle))
                toggle = key.gameObject.AddComponent<ReserveDayNight>();
            var data = new SerializedObject(toggle);
            data.FindProperty("nightSky").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Settings/LastWatch/Reserve-Overcast-Sky.mat");
            data.FindProperty("nightLake").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(
                Generated + "Materials/Water_Lake.mat");
            data.FindProperty("nightRiver").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(
                Generated + "Materials/Water_River.mat");

            void Bind(string property, Transform parent, Func<Transform, bool> matches)
            {
                var renderers = parent.Cast<Transform>().Where(matches).Select(t => t.GetComponent<Renderer>()).ToArray();
                var field = data.FindProperty(property);
                field.arraySize = renderers.Length;
                for (var i = 0; i < renderers.Length; i++)
                    field.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            }

            Bind("sunshafts", map.Find("Forest Art"), t => t.name.EndsWith(" sunlight", StringComparison.Ordinal));
            Bind("lakes", map.Find("Water"), t => t.name.StartsWith("Lake_", StringComparison.Ordinal));
            Bind("rivers", map.Find("Water"), t => t.name.StartsWith("River_", StringComparison.Ordinal));
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ApplyAndBake()
        {
            Apply();
            BakeOcclusion();
        }

        public static void RefineAccessAndAtmosphere()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            SetAccessAndMist(terrain, terrain.transform.parent);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetAccessAndMist(Terrain terrain, Transform map)
        {
            var access = new[] { GameObject.Find("Tower approach").transform, GameObject.Find("South tower stairs").transform }
                .Select(tower => Normalize(terrain, tower.position)).ToArray();
            var data = terrain.terrainData;
            var radius = 14f / data.size.x;
            var instances = data.treeInstances;
            var kept = instances.Where(instance =>
                access.All(center => (new Vector2(instance.position.x, instance.position.z) - center).sqrMagnitude >= radius * radius))
                .ToArray();
            if (kept.Length != instances.Length)
            {
                data.SetTreeInstances(kept, false);
                EditorUtility.SetDirty(data);
            }
            Debug.Log($"FOREST TOWER ACCESS {instances.Length - kept.Length} instances cleared; {kept.Length} remain.");

            var art = map.Find("Forest Art");
            var material = MaterialAsset("Forest_LowMist", "The Last Watch/Reserve Low Mist");
            var mesh = LWAssets.MeshAsset("Forest_LowMist");
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var indices = new List<int>();
            foreach (var right in new[] { Vector3.right, Vector3.forward })
            {
                var i = points.Count;
                points.AddRange(new[] { -right * 28, right * 28, right * 28 + Vector3.up * 4.5f, -right * 28 + Vector3.up * 4.5f });
                uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            foreach (var site in map.Find("Campsites").Cast<Transform>()
                .Concat(map.Find("Bridges").Cast<Transform>().Where(item => item.name.StartsWith("Footbridge", StringComparison.Ordinal))))
            {
                var offset = site.name.StartsWith("Footbridge", StringComparison.Ordinal) ? new Vector3(12,0,9) : new Vector3(9,0,33);
                var position = site.position + offset;
                position.y = terrain.GetPosition().y + terrain.SampleHeight(position);
                var renderer = MeshPart(art, site.name + " low mist", mesh, material);
                renderer.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 23, 0));
            }
        }

        public static void BakeOcclusion()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (!StaticOcclusionCulling.Compute())
                throw new InvalidOperationException("Unity did not complete the occlusion bake.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            const string asset = "Assets/Scenes/LastWatchPrototype/OcclusionCullingData.asset";
            if (!AssetDatabase.LoadMainAssetAtPath(asset))
                throw new InvalidOperationException("Occlusion bake produced no asset.");
            Debug.Log($"FOREST OCCLUSION {new System.IO.FileInfo(asset).Length} bytes");
        }

        internal static Light ConfigureLighting()
        {
            var sun = RenderSettings.sun;
            if (!sun) sun = Object.FindObjectsByType<Light>().First(light => light.type == LightType.Directional);
            sun.transform.rotation = Quaternion.Euler(31f, 126f, 0f);
            sun.color = new Color(1f,.83f,.64f);
            sun.intensity = 1.36f;
            sun.shadows = LightShadows.Soft;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            RenderSettings.sun = sun;

            var sky = MaterialAsset("Forest_Daylight", "Skybox/Procedural");
            sky.SetColor("_SkyTint", new Color(.59f,.70f,.76f));
            sky.SetColor("_GroundColor", new Color(.32f,.36f,.32f));
            sky.SetFloat("_AtmosphereThickness", 1.08f);
            sky.SetFloat("_Exposure", 1.10f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.53f,.62f,.69f);
            RenderSettings.ambientEquatorColor = new Color(.41f,.45f,.33f);
            RenderSettings.ambientGroundColor = new Color(.23f,.24f,.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = .00175f;
            RenderSettings.fogColor = new Color(.57f,.65f,.64f);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            var pipelineData = new SerializedObject(pipeline);
            pipelineData.FindProperty("m_ShadowDistance").floatValue = 60;
            pipelineData.FindProperty("m_ShadowCascadeCount").intValue = 2;
            pipelineData.FindProperty("m_Cascade2Split").floatValue = .35f;
            pipelineData.ApplyModifiedPropertiesWithoutUndo();
            return sun;
        }

        private static void ConfigureBakedLighting()
        {
            var path = Generated + "ForestLightingSettings.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!settings)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution = 4;
            settings.lightmapMaxSize = 512;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 64;
            settings.environmentSampleCount = 32;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;

            foreach (var renderer in GameObject.Find("American roadside corridor").GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.name.Contains("Wall", StringComparison.OrdinalIgnoreCase) &&
                    !renderer.name.Contains("Roof", StringComparison.OrdinalIgnoreCase)) continue;
                if (!renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                    filter.sharedMesh.uv2.Length != filter.sharedMesh.vertexCount) continue;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) | StaticEditorFlags.ContributeGI);
            }
        }

        public static void BakeLighting()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (!Lightmapping.Bake() || LightmapSettings.lightmaps.Length == 0)
                throw new InvalidOperationException("Light bake produced no lightmaps.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"FOREST LIGHTMAPS {LightmapSettings.lightmaps.Length}");
        }

        private static void ConfigureTerrain(Terrain terrain, Transform[] sites)
        {
            terrain.detailObjectDistance = 55;
            terrain.detailObjectDensity = .76f;
            terrain.drawInstanced = true;
            terrain.treeDistance = 570;
            terrain.treeBillboardDistance = 115;
            terrain.treeMaximumFullLODCount = 80;
            var data = terrain.terrainData;
            var width = data.alphamapWidth;
            var height = data.alphamapHeight;
            var alpha = data.GetAlphamaps(0, 0, width, height);
            var layers = data.terrainLayers;
            var dirt = Array.FindIndex(layers, layer => layer.name == "TL_Dirt");
            var grass = Array.FindIndex(layers, layer => layer.name == "TL_Grass");
            var gravel = Array.FindIndex(layers, layer => layer.name == "TL_Gravel");
            var center = sites.Select(site => Normalize(terrain, site.position)).ToArray();
            var scale = data.size.x;

            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                var uv = new Vector2((x + .5f) / width, (z + .5f) / height);
                if (alpha[z, x, gravel] > .12f) continue;
                var trail = TrailDistance(uv) * scale;
                if (trail < 5.5f)
                {
                    Paint(alpha, x, z, dirt, .83f * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.3f, 5.5f, trail))));
                    continue;
                }
                for (var i = 0; i < center.Length; i++)
                {
                    var radius = i == 0 ? 35 : 19;
                    var distance = (uv - center[i]).magnitude * scale;
                    if (distance >= radius) continue;
                    var edge = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(radius * .67f, radius, distance));
                    var worn = Mathf.PerlinNoise(uv.x * 560, uv.y * 560);
                    Paint(alpha, x, z, worn > .48f && distance < radius * .66f ? dirt : grass, .72f * edge);
                    break;
                }
            }
            data.SetAlphamaps(0, 0, alpha);

            // Existing Terrain instances remain the source for the runtime renderer.
            var trees = data.treeInstances.Where(instance =>
            {
                var p = new Vector2(instance.position.x, instance.position.z);
                return TrailDistance(p) * scale > 4.6f &&
                    !center.Where((c, i) => (p - c).sqrMagnitude * scale * scale < (i == 0 ? 34 * 34 : 18 * 18)).Any();
            }).ToList();
            var pine = Array.FindIndex(data.treePrototypes, t => t.prefab.name == "Tree_Spruce");
            if (pine < 0) pine = Array.FindIndex(data.treePrototypes, t => t.prefab.name.Contains("Spruce"));
            var stone = Array.FindIndex(data.treePrototypes, t => t.prefab.name == "Rock_Boulder");
            var random = new System.Random(9716);
            var roads = LWLayout.BuildRoads(scale);
            var rivers = LWLayout.BuildRivers();
            bool IsTraversable(Vector2 uv) =>
                roads.Any(road => SegmentDistance(uv, road.pts) * scale < road.width + 9f) ||
                rivers.Any(river => SegmentDistance(uv, river.pts) * scale < river.width + 6f) ||
                LWLayout.Lakes.Select((_, i) => LWLayout.LakeF(i, uv)).Any(f => f < 1.04f) ||
                TrailDistance(uv) * scale < 7;
            void Scatter(Vector2 uv, int prototype, float size, float widthScale)
            {
                if (prototype < 0 || uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return;
                if (IsTraversable(uv) ||
                    trees.Any(instance => (new Vector2(instance.position.x, instance.position.z) - uv).sqrMagnitude <
                        (2.0f / scale) * (2.0f / scale))) return;
                trees.Add(new TreeInstance {
                    position = new Vector3(uv.x, data.GetInterpolatedHeight(uv.x, uv.y) / data.size.y, uv.y),
                    prototypeIndex = prototype, widthScale = size * widthScale, heightScale = size,
                    rotation = (float)random.NextDouble() * Mathf.PI * 2,
                    color = Color.white, lightmapColor = Color.white
                });
            }

            for (var i = 0; i < center.Length; i++)
            {
                var radius = i == 0 ? 42 : 25;
                var count = i == 0 ? 36 : 26;
                for (var n = 0; n < count; n++)
                {
                    var angle = (n + .25f * (float)random.NextDouble()) * Mathf.PI * 2 / count;
                    var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    // Leave gaps at camp access points, as well as on mapped roads and waterways.
                    if (n % 11 < 2) continue;
                    Scatter(center[i] + offset * ((radius + random.Next(-2, 6)) / scale),
                        pine, Mathf.Lerp(1.02f, 1.53f, (float)random.NextDouble()), 1.12f);
                    if (n % 4 == 1) Scatter(center[i] + offset * ((radius - 4f) / scale), stone, 1.15f, 1.25f);
                }
            }
            for (var i = 0; i < LWLayout.Lakes.Length; i++)
            for (var n = 0; n < 34; n++)
            {
                var angle = n * Mathf.PI * 2 / 34f;
                var uv = LWLayout.Lakes[i].c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * LWLayout.LakeR(i, angle) * 1.07f;
                Scatter(uv, stone, Mathf.Lerp(.68f, 1.75f, (float)random.NextDouble()), 1.1f);
            }
            data.SetTreeInstances(trees.ToArray(), true);
            EditorUtility.SetDirty(data);
        }

        private static void Paint(float[,,] alpha, int x, int z, int layer, float weight)
        {
            if (layer < 0) return;
            for (var i = 0; i < alpha.GetLength(2); i++) alpha[z, x, i] *= 1 - weight;
            alpha[z, x, layer] += weight;
        }

        private static Vector2 Normalize(Terrain terrain, Vector3 world)
        {
            var local = world - terrain.GetPosition();
            return new Vector2(local.x / terrain.terrainData.size.x, local.z / terrain.terrainData.size.z);
        }

        private static float TrailDistance(Vector2 uv) =>
            Mathf.Min(SegmentDistance(uv, NorthTrail), SegmentDistance(uv, SouthTrail));

        private static float SegmentDistance(Vector2 point, IReadOnlyList<Vector2> path)
        {
            var best = float.PositiveInfinity;
            for (var i = 1; i < path.Count; i++)
            {
                var from = path[i - 1];
                var direction = path[i] - from;
                var t = Mathf.Clamp01(Vector2.Dot(point - from, direction) / direction.sqrMagnitude);
                best = Mathf.Min(best, (point - from - direction * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        private static void AddShorelineReeds(Terrain terrain)
        {
            const string name = "Forest_Shore_Reeds";
            var material = MaterialAsset(name, "Universal Render Pipeline/Simple Lit");
            material.SetColor("_BaseColor", new Color(.35f,.43f,.17f));
            material.SetFloat("_Smoothness", .10f);
            material.SetFloat("_Cull", 0);
            var mesh = LWAssets.MeshAsset(name);
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < 9; i++)
            {
                var angle = i * 2.4f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var tangent = Vector3.Cross(radial, Vector3.up);
                var root = radial * (.06f + i * .017f);
                var height = .51f + i % 4 * .19f;
                var bend = .11f + i % 3 * .08f;
                var middle = root + radial * .06f + Vector3.up * height * .61f;
                var start = points.Count;
                points.AddRange(new[] { root - tangent * .026f, root + tangent * .026f,
                    middle + tangent * .026f, middle - tangent * .026f, root + radial * bend + Vector3.up * height });
                triangles.AddRange(new[] { start, start+1, start+2, start, start+2, start+3, start+3, start+2, start+4 });
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var prefabPath = Generated + "Prefabs/" + name + ".prefab";
            var holder = new GameObject("Reed Authoring");
            var part = MeshPart(holder.transform, name, mesh, material);
            part.transform.SetParent(null);
            var prefab = PrefabUtility.SaveAsPrefabAsset(part.gameObject, prefabPath);
            Object.DestroyImmediate(part.gameObject);
            Object.DestroyImmediate(holder);

            var data = terrain.terrainData;
            var prototypes = data.detailPrototypes.ToList();
            var index = prototypes.FindIndex(p => p.prototype && p.prototype.name == name);
            if (index < 0)
            {
                index = prototypes.Count;
                prototypes.Add(new DetailPrototype { prototype = prefab, usePrototypeMesh = true, useInstancing = true,
                    renderMode = DetailRenderMode.VertexLit, minWidth = .75f, maxWidth = 1.35f,
                    minHeight = .69f, maxHeight = 1.18f, healthyColor = Color.white, dryColor = Color.white });
                data.detailPrototypes = prototypes.ToArray();
            }
            var width = data.detailWidth;
            var depth = data.detailHeight;
            var grid = new int[depth, width];
            for (var z = 0; z < depth; z++)
            for (var x = 0; x < width; x++)
            {
                var uv = new Vector2((x + .5f) / width, (z + .5f) / depth);
                if (Mathf.PerlinNoise(x * .18f + 72, z * .18f) < .48f) continue;
                if (Enumerable.Range(0, LWLayout.Lakes.Length).Any(lake =>
                {
                    var distance = LWLayout.LakeF(lake, uv);
                    return distance >= .995f && distance < 1.072f;
                })) grid[z, x] = 2;
            }
            data.SetDetailLayer(0, 0, index, grid);
            EditorUtility.SetDirty(data);
        }

        public static void ApplyReferenceDetail()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var map = terrain.transform.parent;
            ConfigureReferenceDetail(terrain, map);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Report(terrain, map.Find("Campsites").Cast<Transform>().Prepend(map.Find("CentralHub")).ToArray());
        }

        private static void ConfigureReferenceDetail(Terrain terrain, Transform map)
        {
            ConfigureFreshwater(terrain, map);
            var painted = Shader.Find("The Last Watch/Painted Needles");
            foreach (var path in AssetDatabase.FindAssets("Reserve_Foliage_ t:Material", new[] { Generated + "Materials" })
                .Select(AssetDatabase.GUIDToAssetPath))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material.name.StartsWith("Reserve_Foliage_", StringComparison.Ordinal)) continue;
                material.shader = painted;
                material.EnableKeyword("_ALPHATEST_ON");
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            var atlas = LandmarkAtlas();
            foreach (Transform bridge in map.Find("Bridges"))
            {
                if (!bridge.name.StartsWith("Footbridge", StringComparison.Ordinal)) continue;
                var original = bridge.GetComponentsInChildren<MeshRenderer>()
                    .Where(renderer => !renderer.name.StartsWith("Forest Bridge LOD", StringComparison.Ordinal)).ToArray();
                var medium = BridgeProxy(bridge, "Forest Bridge LOD1", original.Where(renderer => renderer.name != "Post"), atlas);
                var far = BridgeProxy(bridge, "Forest Bridge LOD2", original.Where(renderer => renderer.name == "Deck" || renderer.name == "Handrail"), atlas);
                if (!bridge.TryGetComponent<LODGroup>(out var group)) group = bridge.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.12f, original), new LOD(.035f, new Renderer[] { medium }),
                    new LOD(.006f, new Renderer[] { far }) });
                group.RecalculateBounds();
            }
        }

        private static MeshRenderer BridgeProxy(Transform root, string name, IEnumerable<MeshRenderer> parts, Material atlas)
        {
            var positions = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            foreach (var renderer in parts)
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var matrix = root.worldToLocalMatrix * renderer.localToWorldMatrix;
                var offset = positions.Count;
                positions.AddRange(mesh.vertices.Select(vertex => matrix.MultiplyPoint3x4(vertex)));
                uv.AddRange(mesh.uv.Select(point => new Vector2(.018f + point.x * .207f, point.y)));
                indices.AddRange(mesh.triangles.Select(index => offset + index));
            }
            var proxy = LWAssets.MeshAsset(root.name + "_" + name);
            proxy.Clear();
            proxy.SetVertices(positions);
            proxy.SetUVs(0, uv);
            proxy.SetTriangles(indices, 0);
            proxy.RecalculateNormals();
            proxy.RecalculateBounds();
            EditorUtility.SetDirty(proxy);
            var part = MeshPart(root, name, proxy, atlas);
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return part;
        }

        public static void RefineFreshwater()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            ConfigureFreshwater(terrain, terrain.transform.parent);
            foreach (var camera in Object.FindObjectsByType<Camera>())
            {
                if (!camera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData)) continue;
                cameraData.renderPostProcessing = false;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureFreshwater(Terrain terrain, Transform map)
        {
            var material = MaterialAsset("Forest_Freshwater", "The Last Watch/Daylight Freshwater");
            material.SetColor("_BaseColor", new Color(.11f,.33f,.42f));
            foreach (Transform water in map.Find("Water"))
                if (water.name.StartsWith("Lake_", StringComparison.Ordinal) ||
                    water.name.StartsWith("River_", StringComparison.Ordinal))
                    water.GetComponent<MeshRenderer>().sharedMaterial = material;

            var data = terrain.terrainData;
            var prototypes = data.detailPrototypes.ToList();
            var originalLayers = prototypes.Select((_, i) =>
                data.GetDetailLayer(0, 0, data.detailWidth, data.detailHeight, i)).ToList();
            var grass = DetailPlant("Forest_GrassTuft", new Color(.44f,.52f,.17f), false);
            var fern = DetailPlant("Forest_FernClump", new Color(.29f,.43f,.15f), true);
            int EnsurePrototype(GameObject prefab, float width, float height)
            {
                var index = prototypes.FindIndex(detail => detail.prototype == prefab);
                if (index >= 0) return index;
                prototypes.Add(new DetailPrototype { prototype = prefab, useInstancing = true, usePrototypeMesh = true,
                    renderMode = DetailRenderMode.VertexLit, minWidth = width * .67f, maxWidth = width * 1.24f,
                    minHeight = height * .68f, maxHeight = height * 1.25f, noiseSpread = .27f,
                    healthyColor = Color.white, dryColor = Color.white });
                return prototypes.Count - 1;
            }
            var grassIndex = EnsurePrototype(grass, 1.18f, 1f);
            var fernIndex = EnsurePrototype(fern, 1.28f, 1f);
            if (data.detailPrototypes.Length != prototypes.Count) data.detailPrototypes = prototypes.ToArray();
            for (var i = 0; i < originalLayers.Count; i++)
                data.SetDetailLayer(0, 0, i, originalLayers[i]);
            var width = data.detailWidth;
            var height = data.detailHeight;
            var turf = new int[height, width];
            var ferns = new int[height, width];
            var rivers = LWLayout.BuildRivers();
            var camps = map.Find("Campsites").Cast<Transform>().Prepend(map.Find("CentralHub"))
                .Select(site => Normalize(terrain, site.position)).ToArray();
            var bridges = map.Find("Bridges").Cast<Transform>().Where(bridge =>
                bridge.name.StartsWith("Footbridge", StringComparison.Ordinal))
                .Select(bridge => Normalize(terrain, bridge.position)).ToArray();
            var scale = data.size.x;
            var roads = LWLayout.BuildRoads(scale);
            var terrainAlpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            var layers = data.terrainLayers;
            var dirt = Array.FindIndex(layers, layer => layer.name == "TL_Dirt");
            var gravel = Array.FindIndex(layers, layer => layer.name == "TL_Gravel");
            var snow = Array.FindIndex(layers, layer => layer.name == "TL_Snow");
            var grassLayer = Array.FindIndex(layers, layer => layer.name == "TL_Grass");
            var litter = Array.FindIndex(layers, layer => layer.name == "TL_ForestFloor");
            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                var uv = new Vector2((x + .5f) / width, (z + .5f) / height);
                var ax = Mathf.Min((int)(uv.x * data.alphamapWidth), data.alphamapWidth - 1);
                var az = Mathf.Min((int)(uv.y * data.alphamapHeight), data.alphamapHeight - 1);
                if (terrainAlpha[az, ax, gravel] > .13f || terrainAlpha[az, ax, dirt] > .66f ||
                    (snow >= 0 && terrainAlpha[az, ax, snow] > .2f) ||
                    data.GetSteepness(uv.x, uv.y) > 44f || uv.x < LWLayout.CoastX(uv.y) + .01f) continue;
                var lakeDistance = Enumerable.Range(0, LWLayout.Lakes.Length).Min(i => LWLayout.LakeF(i, uv));
                if (lakeDistance < 1.01f) continue;
                var riverEdge = rivers.Min(river => SegmentDistance(uv, river.pts) * scale - river.width * .53f);
                if (riverEdge < 1.8f) continue;
                if (roads.Any(road => SegmentDistance(uv, road.pts) * scale < road.width * .57f)) continue;
                var campDistance = camps.Min(c => (uv - c).sqrMagnitude) * scale * scale;
                var bridgeDistance = bridges.Min(c => (uv - c).sqrMagnitude) * scale * scale;
                var bank = lakeDistance < 1.26f || riverEdge < 17f;
                var clearingEdge = campDistance >= 14f * 14f && campDistance < 43f * 43f;
                var isBridge = bridgeDistance < 34f * 34f;
                var patch = Mathf.PerlinNoise(x * .22f + 91, z * .21f);
                if (patch < .34f || (!bank && !clearingEdge && !isBridge && terrainAlpha[az, ax, grassLayer] + (litter >= 0 ? terrainAlpha[az, ax, litter] : 0) < .26f)) continue;
                turf[z, x] = bank || clearingEdge || isBridge ? Mathf.RoundToInt(10f + patch * 10f) : Mathf.RoundToInt(4f + patch * 5f);
                if (patch > (bank || clearingEdge || isBridge ? .46f : .6f)) ferns[z, x] = bank || clearingEdge || isBridge ? 3 : 1;
            }
            data.SetDetailLayer(0, 0, grassIndex, turf);
            data.SetDetailLayer(0, 0, fernIndex, ferns);
            EditorUtility.SetDirty(data);
            Debug.Log($"FOREST UNDERGROWTH grass density {turf.Cast<int>().Sum()}, fern density {ferns.Cast<int>().Sum()}, {prototypes.Count} detail layers.");
        }

        internal static GameObject DetailPlant(string name, Color color, bool fern, bool fine = false)
        {
            var material = MaterialAsset(name, "Universal Render Pipeline/Simple Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Cull", 0);
            material.SetFloat("_Smoothness", .06f);
            var mesh = LWAssets.MeshAsset(name);
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            void Leaf(Vector3 start, Vector3 tip, Vector3 side, float halfWidth)
            {
                var i = vertices.Count;
                var middle = Vector3.Lerp(start, tip, .45f);
                vertices.AddRange(new[] { start, middle + side * halfWidth, tip, middle - side * halfWidth });
                indices.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            for (var i = 0; i < (fern ? 5 : fine ? 7 : 12); i++)
            {
                var angle = i * 2.4f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var across = Vector3.Cross(Vector3.up, radial);
                var stem = radial * (fern ? .65f : .17f + .066f * (i % 4));
                stem.y = fern ? .56f + .06f * (i % 3) : .44f + .082f * (i % 4);
                if (!fern)
                {
                    Leaf(radial * .05f, stem, across, .031f);
                    if (!fine) Leaf(radial * .035f, stem * .73f + across * .065f, radial, .019f);
                    continue;
                }
                Leaf(Vector3.zero, stem, across, .020f);
                for (var node = 1; node <= 5; node++)
                {
                    var t = node / 6f;
                    var center = stem * t + Vector3.up * Mathf.Sin(t * Mathf.PI) * .17f;
                    foreach (var side in new[] { -1, 1 })
                        Leaf(center, center + across * side * (.19f - t * .14f) + radial * (.13f - t * .071f), radial, .034f * (1f - t * .65f));
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var holder = new GameObject("Plant Authoring");
            var part = MeshPart(holder.transform, name, mesh, material);
            part.transform.SetParent(null);
            var prefab = PrefabUtility.SaveAsPrefabAsset(part.gameObject, Generated + "Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(part.gameObject);
            Object.DestroyImmediate(holder);
            return prefab;
        }

        private static void ConfigureFoliage(Terrain terrain)
        {
            var stone = MaterialAsset("Rock_Boulder", "The Last Watch/Moss Stone");
            var conifer = AssetDatabase.LoadAssetAtPath<Mesh>(Generated + "Meshes/Reserve_DistantConifer.asset");
            var broadleaf = AssetDatabase.LoadAssetAtPath<Mesh>(Generated + "Meshes/Reserve_DistantBroadleaf.asset");
            var distant = AssetDatabase.LoadAssetAtPath<Material>(Generated + "Materials/Reserve_DistantFoliage.mat");
            distant.enableInstancing = true;
            EditorUtility.SetDirty(distant);
            foreach (var prototype in terrain.terrainData.treePrototypes)
            {
                var path = AssetDatabase.GetAssetPath(prototype.prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var group = root.GetComponent<LODGroup>();
                    var previous = group.GetLODs();
                    var primary = previous[0].renderers;
                    foreach (var source in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        source.shadowCastingMode = ShadowCastingMode.Off;
                        foreach (var material in source.sharedMaterials)
                        {
                            material.enableInstancing = true;
                            EditorUtility.SetDirty(material);
                        }
                    }

                    var rock = root.name == "Rock_Boulder";
                    var broad = root.name == "Tree_Birch" || root.name == "Tree_Oak";
                    Renderer[] medium;
                    if (rock)
                    {
                        var meshBounds = primary[0].GetComponent<MeshFilter>().sharedMesh.bounds;
                        primary[0].sharedMaterial = stone;
                        medium = new[] { MeshPart(root.transform, "LOD1", RockMesh("Forest_Rock_Medium", meshBounds, 8), stone) };
                        GameObjectUtility.SetStaticEditorFlags(root, StaticProp);
                        GameObjectUtility.SetStaticEditorFlags(primary[0].gameObject, StaticProp);
                    }
                    else
                    {
                        medium = previous.Length > 1 ? previous[1].renderers : primary;
                        if (TriangleCount(primary) > 2500)
                        {
                            var replacement = AssetDatabase.LoadAssetAtPath<Mesh>(Generated + "Meshes/Reserve_Canopy_0.asset");
                            var fallback = AssetDatabase.LoadAssetAtPath<GameObject>(Generated + "Prefabs/Tree_Pine.prefab")
                                .GetComponent<LODGroup>().GetLODs()[0].renderers[0];
                            if (replacement.subMeshCount == fallback.sharedMaterials.Length)
                            {
                                primary[0].GetComponent<MeshFilter>().sharedMesh = replacement;
                                primary[0].sharedMaterials = fallback.sharedMaterials;
                            }
                        }
                    }
                    var proxy = rock
                        ? RockMesh("Forest_Rock_Distant", primary[0].GetComponent<MeshFilter>().sharedMesh.bounds, 4)
                        : broad ? broadleaf : conifer;
                    var far = MeshPart(root.transform, "LOD2", proxy, rock ? stone : distant);
                    if (rock)
                    {
                        GameObjectUtility.SetStaticEditorFlags(medium[0].gameObject, StaticProp);
                        GameObjectUtility.SetStaticEditorFlags(far.gameObject, StaticProp);
                    }
                    group.SetLODs(new[] { new LOD(.17f, primary), new LOD(.058f, medium), new LOD(.009f, new Renderer[] { far }) });
                    group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            terrain.terrainData.RefreshPrototypes();
        }

        private static Mesh RockMesh(string name, Bounds bounds, int sides)
        {
            var points = new List<Vector3>();
            for (var ring = 0; ring < 3; ring++)
            for (var i = 0; i < sides; i++)
            {
                var angle = (i + .18f * ring) * Mathf.PI * 2 / sides;
                var radius = ring == 1 ? 1f : ring == 0 ? .66f : .49f;
                var extent = bounds.extents;
                points.Add(bounds.center + new Vector3(Mathf.Cos(angle) * extent.x * radius,
                    extent.y * (ring == 0 ? -1f : ring == 1 ? -.12f : .82f + .14f * Mathf.Sin(i * 1.4f)),
                    Mathf.Sin(angle) * extent.z * radius));
            }
            var triangles = new List<int>();
            for (var ring = 0; ring < 2; ring++)
            for (var i = 0; i < sides; i++)
            {
                var a = ring * sides + i;
                var b = ring * sides + (i + 1) % sides;
                var c = a + sides;
                var d = b + sides;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
            for (var i = 1; i < sides - 1; i++) triangles.AddRange(new[] { sides * 2, sides * 2 + i + 1, sides * 2 + i });
            var mesh = LWAssets.MeshAsset(name);
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material MaterialAsset(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (!shader) throw new InvalidOperationException($"Missing shader {shaderName}");
            var path = Generated + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static MeshRenderer MeshPart(Transform parent, string name, Mesh mesh, Material material)
        {
            var previous = parent.Find(name);
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Mesh ShaftMesh(Vector3 sunlight)
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var width in new[] { Vector3.Cross(sunlight, Vector3.up).normalized, Vector3.Cross(sunlight, Vector3.right).normalized })
            {
                var first = points.Count;
                points.AddRange(new[] { -width * 2.8f, width * 2.8f,
                    -sunlight * 20f + width * .55f, -sunlight * 20f - width * .55f });
                uv.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            var mesh = LWAssets.MeshAsset("Forest_Sunshaft");
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void AddShafts(Transform art, Terrain terrain, Transform site, Mesh mesh, Material material)
        {
            var offset = new Vector3(12f, 0, 12f);
            var position = site.position + offset;
            position.y = terrain.GetPosition().y + terrain.SampleHeight(position) + .42f;
            var renderer = MeshPart(art, site.name + " sunlight", mesh, material);
            renderer.transform.position = position;
        }

        private static void AddOcclusionArea(Transform art, Vector3 position, float width)
        {
            var volume = new GameObject("Occlusion view volume", typeof(OcclusionArea));
            volume.transform.SetParent(art, false);
            volume.transform.position = position;
            var area = volume.GetComponent<OcclusionArea>();
            area.center = Vector3.up * 4;
            area.size = new Vector3(width, 12, width);
        }

        private static void ConfigureLandmarks(Transform map)
        {
            var sites = new[] { map.Find("Campsites"), map.Find("Bridges"), map.Find("CentralHub"),
                map.Find("American roadside corridor"), GameObject.Find("Tower approach").transform,
                GameObject.Find("South tower stairs").transform };
            foreach (var site in sites)
            foreach (var renderer in site.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<LightFlicker>()) continue;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) | StaticProp);
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material) continue;
                    material.enableInstancing = true;
                    EditorUtility.SetDirty(material);
                }
            }

            var materialAtlas = LandmarkAtlas();
            var roadside = map.Find("American roadside corridor");
            foreach (var name in new[] { "Emergency apparatus hall with three bays", "Convenience store", "Fuel canopy and two pump islands", "Three motel wings" })
            {
                var building = roadside.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
                ConfigureBuildingLods(building, materialAtlas);
            }
        }

        private static Material LandmarkAtlas()
        {
            const string path = Generated + "Textures/Forest_LandmarkTrim.asset";
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!atlas)
            {
                const int size = 1024;
                var pigments = new[] { new Color(.43f,.29f,.16f), new Color(.28f,.26f,.22f),
                    new Color(.58f,.55f,.43f), new Color(.32f,.34f,.27f) };
                atlas = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Forest Landmark Trim", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var swatch = x / 256;
                    var stroke = Mathf.PerlinNoise(x * (swatch == 0 ? .016f : .052f), y * .103f);
                    var grain = Mathf.PerlinNoise(x * .28f, y * .39f);
                    pixels[x + y * size] = pigments[swatch] * (.80f + stroke * .33f + grain * .10f);
                    pixels[x + y * size].a = 255;
                }
                atlas.SetPixels32(pixels);
                atlas.Apply();
                EditorUtility.CompressTexture(atlas, TextureFormat.DXT1, TextureCompressionQuality.Normal);
                AssetDatabase.CreateAsset(atlas, path);
            }
            var material = MaterialAsset("Forest_LandmarkTrim", "Universal Render Pipeline/Simple Lit");
            material.SetTexture("_BaseMap", atlas);
            material.SetFloat("_Smoothness", .08f);
            return material;
        }

        private static void ConfigureBuildingLods(Transform building, Material material)
        {
            foreach (var childName in new[] { "Forest LOD1", "Forest LOD2" })
            {
                var previous = building.Find(childName);
                if (previous) Object.DestroyImmediate(previous.gameObject);
            }
            var renderers = building.GetComponentsInChildren<MeshRenderer>(true);
            var bounds = LocalBounds(building, renderers);
            var middle = BoxProxy(building, "Forest LOD1", bounds, material, true);
            var far = BoxProxy(building, "Forest LOD2", bounds, material, false);
            var group = building.GetComponent<LODGroup>();
            if (!group) group = building.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.SetLODs(new[] { new LOD(.095f, renderers), new LOD(.033f, new Renderer[] { middle }),
                new LOD(.005f, new Renderer[] { far }) });
            group.RecalculateBounds();
        }

        private static Bounds LocalBounds(Transform root, MeshRenderer[] renderers)
        {
            var bounds = new Bounds(root.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
            foreach (var renderer in renderers)
            {
                var b = renderer.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    bounds.Encapsulate(root.InverseTransformPoint(corner));
                }
            }
            return bounds;
        }

        private static MeshRenderer BoxProxy(Transform building, string name, Bounds bounds, Material material, bool roof)
        {
            var source = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube = source.GetComponent<MeshFilter>().sharedMesh;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void AddBox(Bounds shape, int swatch)
            {
                var offset = points.Count;
                points.AddRange(cube.vertices.Select(p => shape.center + Vector3.Scale(shape.size, p)));
                uv.AddRange(cube.uv.Select(p => new Vector2((swatch + .04f + .92f * p.x) * .25f, p.y)));
                triangles.AddRange(cube.triangles.Select(index => offset + index));
            }
            AddBox(bounds, 2);
            if (roof)
                AddBox(new Bounds(bounds.center + Vector3.up * bounds.extents.y * .9f,
                    new Vector3(bounds.size.x * 1.025f, bounds.size.y * .1f, bounds.size.z * 1.025f)), 1);
            Object.DestroyImmediate(source);
            var mesh = LWAssets.MeshAsset(building.name + "_" + name);
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var renderer = MeshPart(building, name, mesh, material);
            // Proxy switches are handled by LODGroup, so only full source meshes occlude.
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return renderer;
        }

        private static long TriangleCount(Renderer[] renderers) => renderers.Select(renderer => renderer.GetComponent<MeshFilter>())
            .Where(filter => filter && filter.sharedMesh).Sum(filter => Enumerable.Range(0, filter.sharedMesh.subMeshCount)
                .Sum(i => (long)filter.sharedMesh.GetIndexCount(i) / 3));

        private static void Report(Terrain terrain, Transform[] sites)
        {
            var data = terrain.terrainData;
            var prototypes = data.treePrototypes;
            foreach (var prototype in prototypes)
            {
                var group = prototype.prefab.GetComponent<LODGroup>();
                Debug.Log($"FOREST PREFAB {prototype.prefab.name}: {string.Join("/", group.GetLODs().Select(lod => TriangleCount(lod.renderers)))} triangles");
            }
            var groups = Object.FindObjectsByType<LODGroup>();
            Debug.Log($"FOREST SCENE {sites.Length} clearings, {data.treeInstanceCount} Terrain instances, " +
                $"{data.detailPrototypes.Length} detail layers, {groups.Count(group => group.enabled && group.gameObject.activeInHierarchy)} active scene LODGroups, " +
                $"{groups.Count(group => group.lodCount == 3)} scene groups with 3 mesh stages.");
        }
    }
}
