using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveVisualUpgrade
    {
        private const string Generated = "Assets/TheLastWatcher/Generated/";
        private const string SaplingName = "Tree_ReserveSapling";
        private const int DetailResolution = 1024;

        public static void Apply()
        {
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var camps = GameObject.Find("Campsites").transform;
            GroundCamps(terrain, camps);
            UpgradeProps(camps);
            PaintGrass(terrain, TerrainPlantingMask(terrain, true));
            var mask = TerrainPlantingMask(terrain, false);
            UpgradeForest(terrain, mask, camps);
            var sun = ReserveForestArt.ConfigureLighting();
            sun.transform.rotation = Quaternion.Euler(38f, 128f, 0);
            sun.color = new Color(1f, .92f, .81f);
            sun.intensity = 1.28f;
            sun.shadowStrength = .89f;
            RenderSettings.skybox.SetColor("_GroundColor", new Color(.42f,.43f,.41f));
            RenderSettings.skybox.SetColor("_SkyTint", new Color(.67f,.72f,.78f));
            RenderSettings.skybox.SetFloat("_Exposure", 1.02f);
            RenderSettings.ambientSkyColor = new Color(.53f,.59f,.65f);
            RenderSettings.ambientEquatorColor = new Color(.36f,.39f,.34f);
            RenderSettings.ambientGroundColor = new Color(.22f,.23f,.19f);
            RenderSettings.fogColor = new Color(.59f,.65f,.67f);
            RenderSettings.fogDensity = .00135f;
            EditorUtility.SetDirty(RenderSettings.skybox);
            EditorUtility.SetDirty(terrain.terrainData);
            if (!StaticOcclusionCulling.Compute())
                throw new InvalidOperationException("Could not refresh reserve occlusion data.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save reserve.");
            AssetDatabase.SaveAssets();
        }

        public static void QuadrupleTreePopulation()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var prototypes = data.treePrototypes;
            var sapling = Array.FindIndex(prototypes, p => p.prefab.name == "Tree_ReserveSapling");
            var stone = Array.FindIndex(prototypes, p => p.prefab.name == "Rock_Boulder");
            var renderer = new SerializedObject(terrain.GetComponent<ReserveForestRenderer>());
            var boundary = renderer.FindProperty("additionalTreesStart");
            if (boundary.intValue > 0 || renderer.FindProperty("additionalTrees").objectReferenceValue) throw new InvalidOperationException("The fourfold forest is already installed.");
            if (sapling < 0 || stone < 0) throw new InvalidOperationException("Missing reserve tree prototypes.");

            var original = data.treeInstances;
            var previousCount = original.Count(tree => tree.prototypeIndex != stone);
            var total = checked(previousCount * 4);
            var expanded = new TreeInstance[original.Length + total - previousCount];
            Array.Copy(original, expanded, original.Length);
            var allowed = TerrainPlantingMask(terrain, false);
            var size = data.size;
            var origin = terrain.GetPosition();
            var sites = GameObject.Find("Campsites").transform.Cast<Transform>()
                .Append(GameObject.Find("CentralHub").transform).Select(site => site.position - origin).ToArray();
            const float spacing = .58f;
            var columns = Mathf.CeilToInt(size.x / spacing);
            var occupancy = new System.Collections.BitArray(columns * Mathf.CeilToInt(size.z / spacing));
            int Cell(float x, float z) => (int)(z / spacing) * columns + (int)(x / spacing);
            foreach (var tree in original)
                occupancy[Cell(Mathf.Min(tree.position.x * size.x, size.x - .001f),
                    Mathf.Min(tree.position.z * size.z, size.z - .001f))] = true;

            var random = new System.Random(19579);
            float Random() => (float)random.NextDouble();
            var next = original.Length;
            for (var pass = 0; pass < 5 && next < expanded.Length; pass++)
            {
                foreach (var tree in original)
                {
                    if (next >= expanded.Length) break;
                    if (tree.prototypeIndex != sapling) continue;
                    var planted = 0;
                    for (var attempt = 0; attempt < 32 && planted < 3 && next < expanded.Length; attempt++)
                    {
                        var angle = Random() * 2f * Mathf.PI;
                        var radius = Mathf.Lerp(.72f, 5f + pass * 3f, Random());
                        var x = tree.position.x * size.x + Mathf.Cos(angle) * radius;
                        var z = tree.position.z * size.z + Mathf.Sin(angle) * radius;
                        var u = x / size.x;
                        var v = z / size.z;
                        if (u <= 0 || u >= 1 || v <= 0 || v >= 1 ||
                            !allowed[(int)(v * DetailResolution), (int)(u * DetailResolution)]) continue;
                        var cell = Cell(x, z);
                        if (occupancy[cell]) continue;
                        var inClearing = false;
                        foreach (var site in sites)
                        {
                            var dx = x - site.x;
                            var dz = z - site.z;
                            if (dx * dx + dz * dz >= 29f * 29f) continue;
                            inClearing = true;
                            break;
                        }
                        if (inClearing) continue;
                        occupancy[cell] = true;
                        expanded[next++] = new TreeInstance
                        {
                            position = new Vector3(u, data.GetInterpolatedHeight(u, v) / size.y, v),
                            widthScale = tree.widthScale,
                            heightScale = tree.heightScale,
                            rotation = angle,
                            color = tree.color,
                            lightmapColor = tree.lightmapColor,
                            prototypeIndex = sapling
                        };
                        planted++;
                    }
                }
            }
            if (next != expanded.Length)
                throw new InvalidOperationException($"Only {next - original.Length:N0} new planting locations fit.");
            StoreAdditionalTrees(renderer, expanded, original.Length);
            renderer.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the larger forest.");
            AssetDatabase.SaveAssets();
            Debug.Log($"RESERVE FOREST: {previousCount:N0} existing trees, {total - previousCount:N0} new spruce, {total:N0} total.");
        }

        public static void MigrateExpandedTrees()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var renderer = new SerializedObject(terrain.GetComponent<ReserveForestRenderer>());
            var data = terrain.terrainData;
            var original = data.treeInstances;
            var boundary = renderer.FindProperty("additionalTreesStart").intValue;
            if (boundary <= 0 || boundary >= original.Length) throw new InvalidOperationException("No expanded trees to migrate.");
            StoreAdditionalTrees(renderer, original, boundary);
            Array.Resize(ref original, boundary);
            data.SetTreeInstances(original, false);
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save packed forest.");
            AssetDatabase.SaveAssets();
        }

        private static void StoreAdditionalTrees(SerializedObject renderer, TreeInstance[] trees, int first)
        {
            const string path = Generated + "Terrain/Reserve_AdditionalSpruce.bytes";
            using (var output = new System.IO.BinaryWriter(System.IO.File.Create(path)))
            {
                for (var i = first; i < trees.Length; i++)
                {
                    var tree = trees[i];
                    output.Write((ushort)Mathf.RoundToInt(tree.position.x * 65535f));
                    output.Write((ushort)Mathf.RoundToInt(tree.position.z * 65535f));
                    output.Write((byte)Mathf.RoundToInt(tree.rotation * (255f / (2f * Mathf.PI))));
                    output.Write((byte)Mathf.RoundToInt(Mathf.InverseLerp(.078f, .212f, tree.heightScale) * 255f));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            renderer.FindProperty("additionalTrees").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            renderer.FindProperty("additionalTreesStart").intValue = 0;
            renderer.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ApplyMeadowAndTreeSpacing()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var grassMask = TerrainPlantingMask(terrain, true);
            PaintGrass(terrain, grassMask);
            PaintMeadowSurface(terrain.terrainData, grassMask);
            ClusterForestTrees(terrain, TerrainPlantingMask(terrain, false));
            var observation = new SerializedObject(Object.FindAnyObjectByType<ObservationCameraController>());
            var camera = (Camera)observation.FindProperty("sceneCamera").objectReferenceValue;
            var settings = camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            settings.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High;
            EditorUtility.SetDirty(terrain.terrainData);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save meadow and desk changes.");
            AssetDatabase.SaveAssets();
        }

        private static void PaintMeadowSurface(TerrainData data, bool[,] allowed)
        {
            var layers = data.terrainLayers;
            var grass = Array.FindIndex(layers, layer => layer.name == "TL_Grass");
            var layer = layers[grass];
            layer.diffuseTexture = LWAssets.NoiseTexture("Reserve_MeadowSurface",
                new Color(.28f,.36f,.149f), new Color(.46f,.50f,.25f), new Color(.56f,.52f,.30f), .035f, 32, 614);
            layer.tileSize = new Vector2(7f, 7f);
            foreach (var texture in new[] {layer.diffuseTexture, layer.normalMapTexture})
            {
                if (!texture) continue;
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                if (!importer) continue;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            var alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            for (var z = 0; z < data.alphamapHeight; z++)
            for (var x = 0; x < data.alphamapWidth; x++)
            {
                var gx = Mathf.Min(DetailResolution - 1, (int)((x + .5f) * DetailResolution / data.alphamapWidth));
                var gz = Mathf.Min(DetailResolution - 1, (int)((z + .5f) * DetailResolution / data.alphamapHeight));
                if (!allowed[gz, gx]) continue;
                var blend = .68f + .14f * Mathf.PerlinNoise(x * .042f, z * .041f);
                for (var i = 0; i < layers.Length; i++) alpha[z,x,i] *= 1f - blend;
                alpha[z,x,grass] += blend;
            }
            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(layer);
        }

        private static void ClusterForestTrees(Terrain terrain, bool[,] allowed)
        {
            var data = terrain.terrainData;
            var trees = data.treeInstances;
            var prototypes = data.treePrototypes;
            var size = data.size;
            var origin = terrain.GetPosition();
            var clearings = GameObject.Find("Campsites").transform.Cast<Transform>()
                .Append(GameObject.Find("CentralHub").transform)
                .Select(site => new Vector2(site.position.x - origin.x, site.position.z - origin.z)).ToArray();
            var positions = new Vector2[trees.Length];
            var buckets = new Dictionary<Vector2Int, List<int>>();
            Vector2Int Cell(Vector2 point) => new Vector2Int(Mathf.FloorToInt(point.x / 8f), Mathf.FloorToInt(point.y / 8f));
            bool IsMature(int i)
            {
                var name = prototypes[trees[i].prototypeIndex].prefab.name;
                return name != "Tree_ReserveSapling" && name != "Rock_Boulder";
            }
            for (var i = 0; i < trees.Length; i++)
            {
                if (!IsMature(i)) continue;
                positions[i] = new Vector2(trees[i].position.x * size.x, trees[i].position.z * size.z);
                var key = Cell(positions[i]);
                if (!buckets.TryGetValue(key, out var list)) buckets.Add(key, list = new List<int>());
                list.Add(i);
            }
            var moved = 0;
            for (var i = 0; i < trees.Length; i++)
            {
                if (!IsMature(i)) continue;
                var source = positions[i];
                var key = Cell(source);
                var closest = -1;
                var distance = 13f * 13f;
                for (var z = -2; z <= 2; z++)
                for (var x = -2; x <= 2; x++)
                {
                    if (!buckets.TryGetValue(key + new Vector2Int(x,z), out var nearby)) continue;
                    foreach (var j in nearby)
                    {
                        var sq = (source - positions[j]).sqrMagnitude;
                        if (j == i || sq >= distance) continue;
                        closest = j;
                        distance = sq;
                    }
                }
                if (closest < 0 || distance < 6f * 6f) continue;
                var target = Vector2.MoveTowards(source, positions[closest], Mathf.Min(1.35f, (Mathf.Sqrt(distance)-5.8f)*.38f));
                var u = target.x / size.x;
                var v = target.y / size.z;
                if (u <= 0 || u >= 1 || v <= 0 || v >= 1 ||
                    !allowed[(int)(v * DetailResolution), (int)(u * DetailResolution)] ||
                    clearings.Any(center => (center-target).sqrMagnitude < 31f * 31f)) continue;
                var safe = true;
                var targetCell = Cell(target);
                for (var z = -2; z <= 2 && safe; z++)
                for (var x = -2; x <= 2 && safe; x++)
                {
                    if (!buckets.TryGetValue(targetCell + new Vector2Int(x,z), out var nearby)) continue;
                    foreach (var j in nearby)
                    {
                        if (j == i) continue;
                        var margin = Mathf.Max(3.1f, 2.65f * (trees[i].widthScale + trees[j].widthScale));
                        if ((positions[j]-target).sqrMagnitude >= margin*margin) continue;
                        safe = false;
                        break;
                    }
                }
                if (!safe) continue;
                trees[i].position = new Vector3(u, data.GetInterpolatedHeight(u,v) / size.y, v);
                positions[i] = target;
                if (targetCell != key)
                {
                    buckets[key].Remove(i);
                    if (!buckets.TryGetValue(targetCell, out var list)) buckets.Add(targetCell, list = new List<int>());
                    list.Add(i);
                }
                moved++;
            }
            data.SetTreeInstances(trees, false);
            Debug.Log($"RESERVE FOREST SPACING: {moved:N0} crowns moved with size-based clearance.");
        }

        public static void RefreshGroundCover()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            PaintGrass(terrain, TerrainPlantingMask(terrain, true));
            EditorUtility.SetDirty(terrain.terrainData);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        internal static bool[,] TerrainPlantingMask(Terrain terrain, bool groundCover)
        {
            var towers = new[] { "Prototype-Tower-Room", "South watchtower", "Tower approach", "South tower stairs" }
                .Select(name => GameObject.Find(name).transform.position).ToArray();
            var pavement = Object.FindObjectsByType<MeshRenderer>()
                .Where(renderer => renderer.sharedMaterial && renderer.sharedMaterial.name == "Ground_Asphalt" &&
                    renderer.bounds.size.x > 2f && renderer.bounds.size.z > 2f)
                .Select(renderer => renderer.bounds).ToArray();
            return BuildPlantingMask(terrain, towers, pavement, groundCover);
        }

        private static float Ground(Terrain terrain, Vector3 position) =>
            terrain.SampleHeight(position) + terrain.GetPosition().y;

        private static void GroundCamps(Terrain terrain, Transform camps)
        {
            foreach (Transform camp in camps)
            {
                void SetGround(Transform prop, float offset)
                {
                    var p = prop.position;
                    p.y = Ground(terrain, p) + offset;
                    prop.position = p;
                }

                foreach (Transform prop in camp)
                {
                    switch (prop.name)
                    {
                        case "Campfire":
                            SetGround(prop, .025f);
                            break;
                        case "LogBench":
                            SetGround(prop, .21f);
                            break;
                        case "PicnicTable":
                            SetGround(prop, 0f);
                            break;
                        case "Sign":
                        case "CCTV_Camera":
                            SetGround(prop, 0f);
                            break;
                        case "Parking":
                            var car = prop.Find("Car");
                            if (car) SetGround(car, .025f);
                            var pole = prop.Find("PSignPole");
                            var board = prop.Find("PSign");
                            if (pole && board)
                            {
                                var old = pole.position.y;
                                SetGround(pole, pole.GetComponent<MeshRenderer>().bounds.extents.y);
                                board.position += Vector3.up * (pole.position.y - old);
                            }
                            break;
                    }
                }

                var firewood = camp.Cast<Transform>().Where(prop => prop.name == "Firewood").ToArray();
                if (firewood.Length > 0)
                {
                    var first = firewood.OrderBy(log => log.localPosition.y).First();
                    var center = firewood.Aggregate(Vector3.zero, (sum, part) => sum + part.position) / firewood.Length;
                    var shift = Ground(terrain, center) + .18f - first.position.y;
                    foreach (var log in firewood) log.position += Vector3.up * shift;
                }
            }
        }

        private static bool[,] BuildPlantingMask(Terrain terrain, Vector3[] towers, Bounds[] pavement, bool groundCover)
        {
            var data = terrain.terrainData;
            var size = data.size;
            var origin = terrain.GetPosition();
            var alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            int Layer(string name) => Array.FindIndex(data.terrainLayers, layer => layer.name == name);
            var gravel = Layer("TL_Gravel");
            var dirt = Layer("TL_Dirt");
            var snow = Layer("TL_Snow");
            var sand = Layer("TL_Sand");
            var allowed = new bool[DetailResolution, DetailResolution];
            for (var z = 0; z < DetailResolution; z++)
            for (var x = 0; x < DetailResolution; x++)
            {
                var u = (x + .5f) / DetailResolution;
                var v = (z + .5f) / DetailResolution;
                var px = origin.x + u * size.x;
                var pz = origin.z + v * size.z;
                var ax = (int)(u * data.alphamapWidth);
                var az = (int)(v * data.alphamapHeight);
                if ((!groundCover && (alpha[az,ax,gravel] > .055f || alpha[az,ax,dirt] > .72f)) ||
                    alpha[az,ax,snow] > .23f || alpha[az,ax,sand] > .20f ||
                    u < LWLayout.CoastX(v) + .009f || data.GetSteepness(u,v) > 39f) continue;
                if (pavement.Any(b => px >= b.min.x-1.6f && px <= b.max.x+1.6f &&
                    pz >= b.min.z-1.6f && pz <= b.max.z+1.6f)) continue;
                if (towers.Any(t => (t.x-px)*(t.x-px) + (t.z-pz)*(t.z-pz) < (groundCover ? 7f * 7f : 17f * 17f))) continue;
                var uv = new Vector2(u,v);
                if (Enumerable.Range(0, LWLayout.Lakes.Length).Any(i => LWLayout.LakeF(i,uv) < 1.018f)) continue;
                allowed[z,x] = true;
            }
            // Explicitly cut road and stream corridors even where their terrain texture is blended.
            void Clear(Vector2[] points, float halfWidth)
            {
                var brush = Mathf.CeilToInt((halfWidth + 1.5f) * DetailResolution / size.x);
                for (var i = 1; i < points.Length; i++)
                {
                    var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(points[i-1], points[i]) * DetailResolution * 2f));
                    for (var step = 0; step <= steps; step++)
                    {
                        var p = Vector2.Lerp(points[i-1], points[i], step / (float)steps) * DetailResolution;
                        for (var z = Mathf.Max(0,(int)p.y-brush); z <= Mathf.Min(DetailResolution-1,(int)p.y+brush); z++)
                        for (var x = Mathf.Max(0,(int)p.x-brush); x <= Mathf.Min(DetailResolution-1,(int)p.x+brush); x++)
                            if ((new Vector2(x+.5f,z+.5f)-p).sqrMagnitude <= brush*brush)
                                allowed[z,x] = false;
                    }
                }
            }

            var sampler = new LWTerrain(new LWSettings { size = (int)size.x, height = size.y,
                heightmapResolution = data.heightmapResolution, compactReserve = true });
            foreach (var road in LWLayout.BuildRoads(size.x))
            {
                var path = new SampledPath();
                sampler.SamplePath(road, path, 2f);
                Clear(path.p.ToArray(), road.width * .5f);
            }
            if (groundCover)
            {
                Clear(ReserveForestArt.NorthTrail, 2f);
                Clear(ReserveForestArt.SouthTrail, 2f);
            }
            foreach (var river in LWLayout.BuildRivers())
                Clear(river.pts.ToArray(), river.width * .54f);
            return allowed;
        }

        internal static void ApplyFieldTerrain(Terrain terrain)
        {
            var data = terrain.terrainData;
            var grassMask = TerrainPlantingMask(terrain, true);
            var protectedSites = GameObject.Find("Campsites").transform.Cast<Transform>()
                .Append(GameObject.Find("CentralHub").transform)
                .Concat(GameObject.Find("Reserve security cameras").transform.Cast<Transform>())
                .Select(site => site.position).ToArray();
            var heightResolution = data.heightmapResolution;
            var heights = data.GetHeights(0, 0, heightResolution, heightResolution);
            var origin = terrain.GetPosition();
            for (var z = 0; z < heightResolution; z++)
            for (var x = 0; x < heightResolution; x++)
            {
                var u = x / (float)(heightResolution - 1);
                var v = z / (float)(heightResolution - 1);
                var gx = Mathf.Min((int)(u * DetailResolution), DetailResolution - 1);
                var gz = Mathf.Min((int)(v * DetailResolution), DetailResolution - 1);
                if (gx < 8 || gz < 8 || gx >= DetailResolution - 8 || gz >= DetailResolution - 8 ||
                    !grassMask[gz,gx]) continue;
                var px = origin.x + u * data.size.x;
                var pz = origin.z + v * data.size.z;
                if (protectedSites.Any(site => (new Vector2(px - site.x, pz - site.z)).sqrMagnitude < 42f * 42f)) continue;
                var open = 0;
                for (var dz = -8; dz <= 8; dz += 4)
                    for (var dx = -8; dx <= 8; dx += 4)
                        if (grassMask[gz + dz, gx + dx]) open++;
                var weight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(15, 25, open));
                var relief = (Mathf.PerlinNoise(u * 58f, v * 58f) - .5f) * 2.4f +
                    (Mathf.PerlinNoise(u * 175f + 13f, v * 175f) - .5f) * .73f;
                heights[z,x] = Mathf.Clamp01(heights[z,x] + weight * relief / data.size.y);
            }
            data.SetHeights(0, 0, heights);
            data.SetTreeInstances(data.treeInstances, true);

            var coarse = data.GetDetailLayer(0,0,DetailResolution,DetailResolution,0);
            var tall = data.GetDetailLayer(0,0,DetailResolution,DetailResolution,4);
            var ferns = data.GetDetailLayer(0,0,DetailResolution,DetailResolution,5);
            const int dense = DetailResolution * 2;
            data.SetDetailResolution(dense, 16);
            var fine = new int[dense,dense];
            var accent = new int[dense,dense];
            var fern = new int[dense,dense];
            long grassCount = 0;
            for (var z = 0; z < dense; z++)
            for (var x = 0; x < dense; x++)
            {
                fine[z,x] = 2 * coarse[z / 2,x / 2];
                if (z % 2 == 0 && x % 2 == 0)
                {
                    accent[z,x] = tall[z / 2,x / 2];
                    fern[z,x] = ferns[z / 2,x / 2];
                }
                grassCount += fine[z,x];
            }
            data.SetDetailLayer(0,0,0,fine);
            data.SetDetailLayer(0,0,4,accent);
            data.SetDetailLayer(0,0,5,fern);
            terrain.detailObjectDistance = 24f;
            UpgradeProps(GameObject.Find("Campsites").transform);
            EditorUtility.SetDirty(data);
            Debug.Log($"FIELD GRASS: {grassCount:N0} authored fine grass instances before distance culling.");
        }

        private static void PaintGrass(Terrain terrain, bool[,] allowed)
        {
            var data = terrain.terrainData;
            var prototypes = data.detailPrototypes;
            var fine = ReserveForestArt.DetailPlant("Reserve_MeadowGrass", new Color(.32f,.40f,.20f), false, true);
            var tall = ReserveForestArt.DetailPlant("Forest_GrassTuft", new Color(.36f,.42f,.23f), false);
            var fern = ReserveForestArt.DetailPlant("Forest_FernClump", new Color(.26f,.37f,.16f), true);
            for (var i = 0; i < prototypes.Length; i++)
            {
                var plant = i == 4 ? tall : i == 5 ? fern : fine;
                prototypes[i] = new DetailPrototype { prototype = plant, usePrototypeMesh = true, useInstancing = true,
                    renderMode = DetailRenderMode.VertexLit, minWidth = i == 0 ? 1.0f : .58f, maxWidth = i == 0 ? 1.52f : 1.1f,
                    minHeight = i == 0 ? .35f : .63f, maxHeight = i == 0 ? .78f : 1.13f,
                    noiseSpread = .24f, healthyColor = Color.white, dryColor = Color.white };
            }
            data.SetDetailResolution(DetailResolution, 16);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = prototypes;
            var counts = new int[prototypes.Length][,];
            for (var i = 0; i < counts.Length; i++) counts[i] = new int[DetailResolution, DetailResolution];
            for (var z = 0; z < DetailResolution; z++)
            for (var x = 0; x < DetailResolution; x++)
            {
                if (!allowed[z,x]) continue;
                var patch = Mathf.PerlinNoise(x * .127f, z * .129f);
                counts[0][z,x] = Mathf.RoundToInt(21 + patch * 14);
                if (patch > .62f) counts[4][z,x] = 2;
                if (patch < .29f) counts[5][z,x] = 1;
            }
            for (var i = 0; i < counts.Length; i++) data.SetDetailLayer(0, 0, i, counts[i]);
            terrain.detailObjectDensity = 1f;
            terrain.detailObjectDistance = 46f;
            Debug.Log($"RESERVE COVER: {counts[0].Cast<int>().Sum():N0} grass placements, 46 m detail range.");
        }

        private static void UpgradeForest(Terrain terrain, bool[,] allowed, Transform camps)
        {
            var data = terrain.terrainData;
            var prototypes = data.treePrototypes.Where(p => p.prefab.name != SaplingName).ToArray();
            var original = data.treeInstances.Where(tree => tree.prototypeIndex < prototypes.Length).ToArray();
            var atlas = ReserveSurfaceTextures.Canopy();
            var bark = LWAssets.Mat("Reserve_ReferenceBark", new Color(.39f,.30f,.23f), .14f);
            bark.mainTexture = ReserveSurfaceTextures.Bark();
            bark.enableInstancing = true;
            var foliage = LWAssets.Mat("Reserve_ReferenceNeedles", new Color(.275f,.397f,.265f), .13f);
            foliage.shader = Shader.Find("The Last Watch/Painted Needles");
            ReserveSurfaceTextures.ConfigureFoliage(foliage, atlas);
            foliage.SetFloat("_VertexShading", 1f);
            var distant = ReserveCanopy.Spruce("Reserve_ReferenceSpruce_Horizon", 0, 2);
            foreach (var prototype in prototypes)
            {
                var name = prototype.prefab.name;
                if (name == "Rock_Boulder" || name == "Tree_Oak" || name == "Tree_Birch") continue;
                var path = AssetDatabase.GetAssetPath(prototype.prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var group = root.GetComponent<LODGroup>();
                    var lods = group.GetLODs();
                    var variant = name == "Tree_Pine" ? 1 : name == "Tree_OldGrowth" ? 2 : 0;
                    for (var i = 0; i < lods.Length; i++)
                    {
                        var part = (MeshRenderer)lods[i].renderers[0];
                        part.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        part.transform.localScale = Vector3.one;
                        part.GetComponent<MeshFilter>().sharedMesh = ReserveCanopy.Spruce("Reserve_ReferenceSpruce_" + variant + "_" + i, variant, i);
                        part.sharedMaterials = i == 2 ? new[] { foliage } : new[] { bark, foliage };
                        part.shadowCastingMode = i == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    }
                    group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            var young = new GameObject(SaplingName);
            var lodGroup = young.AddComponent<LODGroup>();
            var youngLods = new LOD[3];
            for (var i = 0; i < youngLods.Length; i++)
            {
                var child = new GameObject("LOD" + i, typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(young.transform, false);
                child.GetComponent<MeshFilter>().sharedMesh = distant;
                var part = child.GetComponent<MeshRenderer>();
                part.sharedMaterial = foliage;
                part.shadowCastingMode = ShadowCastingMode.Off;
                youngLods[i] = new LOD(i == 0 ? .19f : i == 1 ? .07f : .018f, new Renderer[] { part });
            }
            lodGroup.SetLODs(youngLods);
            lodGroup.RecalculateBounds();
            var prefab = PrefabUtility.SaveAsPrefabAsset(young, Generated + "Prefabs/" + SaplingName + ".prefab");
            Object.DestroyImmediate(young);
            data.treePrototypes = prototypes.Append(new TreePrototype { prefab = prefab }).ToArray();

            var renderer = new SerializedObject(terrain.GetComponent<ReserveForestRenderer>());
            var priorMaterial = (Material)renderer.FindProperty("distantMaterial").objectReferenceValue;
            renderer.FindProperty("distantTree").objectReferenceValue = distant;
            renderer.FindProperty("additionalTreesStart").intValue = 0;
            renderer.FindProperty("additionalTrees").objectReferenceValue = null;
            // The existing horizon broadleaves share this material.
            ReserveSurfaceTextures.ConfigureFoliage(priorMaterial, atlas);
            renderer.ApplyModifiedPropertiesWithoutUndo();

            var baseline = original.Where(tree => prototypes[tree.prototypeIndex].prefab.name != "Rock_Boulder").ToArray();
            var target = baseline.Length * 7;
            var populated = new List<TreeInstance>(original.Length + target);
            populated.AddRange(original);
            var random = new System.Random(86163);
            var size = data.size;
            var origin = terrain.GetPosition();
            var clearing = camps.Cast<Transform>().Select(camp => camp.position - origin)
                .Append(GameObject.Find("CentralHub").transform.position - origin).ToArray();
            var occupied = new HashSet<Vector2Int>();
            Vector2Int Cell(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / .76f), Mathf.FloorToInt(z / .76f));
            foreach (var tree in original) occupied.Add(Cell(tree.position.x * size.x, tree.position.z * size.z));
            var next = 0;
            for (var pass = 0; next < target && pass < 4; pass++)
            foreach (var tree in baseline)
            {
                if (next >= target) break;
                var planted = 0;
                for (var trial = 0; trial < 38 && planted < 7 && next < target; trial++)
                {
                    var radius = Mathf.Lerp(1.35f, 5.8f + 3f * pass, (float)random.NextDouble());
                    var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    var x = tree.position.x * size.x + Mathf.Cos(angle) * radius;
                    var z = tree.position.z * size.z + Mathf.Sin(angle) * radius;
                    var u = x / size.x;
                    var v = z / size.z;
                    if (u <= 0 || u >= 1 || v <= 0 || v >= 1 ||
                        !allowed[(int)(v * DetailResolution),(int)(u * DetailResolution)]) continue;
                    if (clearing.Any(site => (site.x-x)*(site.x-x) + (site.z-z)*(site.z-z) < 29f * 29f)) continue;
                    if (!occupied.Add(Cell(x,z))) continue;
                    var growth = Mathf.Lerp(.078f,.212f,(float)random.NextDouble());
                    populated.Add(new TreeInstance { position = new Vector3(u, data.GetInterpolatedHeight(u,v) / size.y, v),
                        heightScale = growth, widthScale = growth * .83f, rotation = angle,
                        color = Color.white, lightmapColor = Color.white, prototypeIndex = prototypes.Length });
                    next++;
                    planted++;
                }
            }
            if (next != target) throw new InvalidOperationException($"Could only distribute {next} of {target} saplings.");
            data.SetTreeInstances(populated.ToArray(), false);
            data.RefreshPrototypes();
            Debug.Log($"RESERVE FOREST: {baseline.Length:N0} original trees + {next:N0} saplings = {baseline.Length + next:N0} trees (8×).");
        }

        private static void UpgradeProps(Transform camps)
        {
            var surfaces = new[]
            {
                ("Bld_RedBrick", new Color(.45f,.24f,.19f), "Masonry", .44f),
                ("Ground_Asphalt", new Color(.32f,.33f,.32f), "Aggregate", .14f),
                ("Ground_Concrete", new Color(.65f,.61f,.53f), "Aggregate", .22f),
                ("Roadside_Stucco", new Color(.64f,.57f,.47f), "Plaster", .24f),
                ("Roadside_Navy", new Color(.32f,.36f,.37f), "Plaster", .31f),
                ("Rock_Boulder", new Color(.54f,.55f,.48f), "Aggregate", .15f),
                ("Wood", new Color(.50f,.36f,.25f), "Timber", .23f),
                ("SecurityCamera_Housing", new Color(.72f,.74f,.69f), "Plaster", .48f)
            };
            foreach (var (name, tint, surface, smoothness) in surfaces)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Generated + "Materials/" + name + ".mat");
                if (!material) continue;
                material.color = tint;
                material.SetFloat("_Smoothness", smoothness);
                material.mainTexture = SurfaceTexture(surface, false);
                material.mainTextureScale = surface == "Masonry" ? new Vector2(12, 4) :
                    surface == "Aggregate" ? new Vector2(28, 24) : new Vector2(4, 3);
                material.SetTexture("_BumpMap", SurfaceTexture(surface, true));
                material.SetFloat("_BumpScale", surface == "Masonry" ? .7f : .36f);
                material.EnableKeyword("_NORMALMAP");
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            var rubber = LWAssets.Mat("Reserve_TireSidewall", new Color(.075f,.078f,.075f), .30f);
            var metal = LWAssets.Mat("Reserve_BrushedAlloy", new Color(.43f,.46f,.47f), .53f,.56f);
            var trim = LWAssets.Mat("Reserve_VehicleTrim", new Color(.095f,.105f,.102f), .39f,.20f);
            var tail = LWAssets.Mat("Reserve_TailGlass", new Color(.40f,.085f,.055f), .66f,.12f);
            var bodyOutline = ProfileMesh("Reserve_RoundedVehicleBody", .12f, false);
            var cabinOutline = ProfileMesh("Reserve_RakedVehicleCabin", .07f, true);
            var camOutline = ProfileMesh("Reserve_SealedCameraHousing", .095f, false);
            var rim = ProfileMesh("Reserve_HexWheelHub", .23f, false);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var box = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);

            var legacyTrim = new[] { "Wheel hub", "Headlamp insert", "Rear lamp insert", "Door mirror", "Door handle" };
            foreach (var part in Object.FindObjectsByType<MeshRenderer>().Where(part => legacyTrim.Contains(part.name)))
                Object.DestroyImmediate(part.gameObject);

            foreach (var wheel in Object.FindObjectsByType<MeshRenderer>().Where(part => part.name == "Wheel"))
            {
                wheel.sharedMaterial = rubber;
                var side = Mathf.Sign(wheel.transform.localPosition.x);
                var car = wheel.transform.parent;
                var local = wheel.transform.localPosition;
                Part(car, "Wheel hub " + wheel.transform.GetSiblingIndex(), rim, metal, local + Vector3.right * side * (wheel.transform.localScale.y + .008f),
                    new Vector3(.035f, wheel.transform.localScale.x*.66f, wheel.transform.localScale.z*.66f));
            }
            foreach (var shell in Object.FindObjectsByType<MeshFilter>().Where(part =>
                part.name == "Body" && part.transform.parent.Find("Wheel")))
            {
                shell.sharedMesh = bodyOutline;
                var car = shell.transform.parent;
                var cabin = car.Find("Cabin");
                if (!cabin) continue;
                cabin.GetComponent<MeshFilter>().sharedMesh = cabinOutline;
                var roof = car.Find("RoofTop");
                if (roof) roof.localScale = new Vector3(1.34f,.07f,1.74f);
                var oldLights = car.Find("Headlights");
                if (oldLights)
                {
                    var lens = oldLights.GetComponent<MeshRenderer>().sharedMaterial;
                    oldLights.gameObject.SetActive(false);
                    foreach (var side in new[] {-1f,1f})
                    {
                        var suffix = side < 0 ? " left" : " right";
                        Part(car, "Headlamp insert" + suffix, bodyOutline, lens, new Vector3(side*.65f,.84f,2.098f), new Vector3(.36f,.13f,.096f));
                        Part(car, "Rear lamp insert" + suffix, bodyOutline, tail, new Vector3(side*.682f,.84f,-2.105f), new Vector3(.26f,.14f,.095f));
                        Part(car, "Door mirror" + suffix, bodyOutline, trim, new Vector3(side*.854f,1.33f,.42f), new Vector3(.22f,.13f,.24f));
                        Part(car, "Door handle" + suffix, box, metal, new Vector3(side*.886f,1.015f,-.39f), new Vector3(.026f,.045f,.21f));
                    }
                    Part(car, "Radiator grille", bodyOutline, trim, new Vector3(0,.79f,2.177f), new Vector3(.85f,.21f,.085f));
                    Part(car, "Front bumper", bodyOutline, trim, new Vector3(0,.52f,2.159f), new Vector3(1.54f,.14f,.18f));
                    Part(car, "Rear bumper", bodyOutline, trim, new Vector3(0,.51f,-2.145f), new Vector3(1.55f,.15f,.18f));
                }
            }

            foreach (var head in GameObject.Find("Reserve security cameras").GetComponentsInChildren<Transform>()
                .Where(item => item.name == "Camera head"))
            {
                var housing = head.Find("Camera body");
                housing.GetComponent<MeshFilter>().sharedMesh = camOutline;
                head.Find("Weather hood").GetComponent<MeshFilter>().sharedMesh = camOutline;
                var plate = head.Find("Front plate");
                plate.GetComponent<MeshFilter>().sharedMesh = camOutline;
                for (var index = 0; index < 3; index++)
                    foreach (var side in new[] {-1f,1f})
                        Part(housing, "Housing cooling ribs " + index + " " + side, box, trim,
                            new Vector3(side*.463f,-.26f,.05f + index*.105f), new Vector3(.07f,.075f,.042f));
            }

            var canvas = SurfaceTexture("Canvas", false);
            var tentColors = new[] { new Color(.32f,.39f,.27f), new Color(.53f,.44f,.28f), new Color(.31f,.38f,.42f) };
            var tents = camps.GetComponentsInChildren<Transform>().Where(item => item.name == "Tent").ToArray();
            for (var i = 0; i < tents.Length; i++)
            {
                var tint = tentColors[i % tentColors.Length];
                var material = LWAssets.Mat("Reserve_WeatheredCanvas" + i % tentColors.Length, tint, .11f);
                material.mainTexture = canvas;
                material.mainTextureScale = new Vector2(3f,3f);
                var body = tents[i].Find("Body").GetComponent<MeshRenderer>();
                body.sharedMaterial = material;
                Part(tents[i], "Rainfly ridge tape", bodyOutline, trim, new Vector3(0,1.655f,0), new Vector3(.046f,.039f,3.32f));
            }
        }

        private static Mesh ProfileMesh(string name, float bevel, bool cabin)
        {
            var mesh = new MeshBuilder(1);
            Vector3 Point(int index, float y)
            {
                var outline = new[] { new Vector2(-.5f+bevel,-.5f),new Vector2(.5f-bevel,-.5f),
                    new Vector2(.5f,-.5f+bevel),new Vector2(.5f,.5f-bevel),new Vector2(.5f-bevel,.5f),
                    new Vector2(-.5f+bevel,.5f),new Vector2(-.5f,.5f-bevel),new Vector2(-.5f,-.5f+bevel) };
                var p = outline[index];
                var shrink = y == .5f ? (cabin ? .77f : .90f) : y == -.5f ? .91f : 1f;
                var slope = cabin && y == .5f && p.y > 0 ? .13f : 0;
                return new Vector3(p.x * shrink, y, p.y * shrink - slope);
            }
            var levels = new[] { -.5f, -.5f+bevel, .5f-bevel, .5f };
            for (var i = 0; i < 8; i++)
            {
                var next = (i+1)%8;
                for (var row = 1; row < levels.Length; row++)
                    mesh.Quad(0, Point(i,levels[row-1]),Point(next,levels[row-1]),Point(next,levels[row]),Point(i,levels[row]),Vector3.zero);
                mesh.TriFacing(0,Vector3.up*.5f,Point(i,.5f),Point(next,.5f),Vector3.up);
                mesh.TriFacing(0,Vector3.down*.5f,Point(i,-.5f),Point(next,-.5f),Vector3.down);
            }
            return mesh.Fill(LWAssets.MeshAsset(name));
        }

        private static void Part(Transform root, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var child = root.Find(name);
            if (!child) child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            child.SetParent(root,false);
            child.SetLocalPositionAndRotation(position,Quaternion.identity);
            child.localScale = scale;
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            child.GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        }

        private static Texture2D SurfaceTexture(string surface, bool normal)
        {
            var path = Generated + "Textures/Reserve_Surface_" + surface + (normal ? "_Normal" : "") + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            const int size = 256;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels = new Color[size*size];
            var random = new System.Random(371);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var grit = (float)random.NextDouble();
                var broad = Mathf.PerlinNoise(x*.035f,y*.047f);
                var grain = Mathf.PerlinNoise(x*.16f,y*(surface == "Timber" ? .025f : .16f));
                var row = y / 32;
                var brickX = (x + (row%2)*32) % 64;
                var mortar = surface == "Masonry" && (y%32 < 3 || brickX < 3);
                var value = mortar ? .35f : Mathf.Clamp01(.57f + .14f*grain + .18f*broad + .12f*grit);
                if (surface == "Canvas") value = .68f + .16f * ((x+y)%4 == 0 ? 1f : grain);
                pixels[y*size+x] = mortar && !normal ? new Color(.78f,.80f,.78f) : new Color(value,value,value,1);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(LWAssets.FullPath(path),texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            if (normal)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.NormalMap;
                importer.convertToNormalmap = true;
                importer.heightmapScale = .15f;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
