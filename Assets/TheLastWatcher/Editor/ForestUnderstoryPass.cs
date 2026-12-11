using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Forest = TheLastWatch.Networking.Bootstrap.ReserveForestRenderer;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Story 005, pass 1 (forest): gentle terrain relief, bushes / ferns / fallen branches / stumps / logs from
    /// CC0 Poly Haven models (Assets/Downloaded/Poly Haven Forest Understory) as instanced Terrain details, and a
    /// fallen-leaf terrain layer. Implements acceptance criteria 1, 3 and 8 of
    /// production/epics/the-last-watch/story-005-forest-and-workstations.md (design/game-brief.md, "Look and references").
    /// Run: Unity -batchmode -projectPath . -executeMethod TheLastWatcher.MapGen.ForestUnderstoryPass.Apply -quit
    /// The pass is idempotent: relief is stored as a delta file and replaced on re-run; details/layer are replaced by name.
    /// </summary>
    public static class ForestUnderstoryPass
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Source = "Assets/Downloaded/Poly Haven Forest Understory/";
        private const string Generated = "Assets/TheLastWatcher/Generated/";
        private const string ReliefFile = Generated + "Terrain/Reserve_ForestRelief.bytes";

        // ---- Tuning (editor-time design numbers; all are own decisions, listed in the story report) ----
        private const float BroadHillM = 2.2f;      // ~120 m wavelength swells
        private const float MidHillM = 0.7f;        // ~42 m wavelength
        private const float FineRollM = 0.18f;      // ~17 m wavelength
        private const int MaskGrid = 256;           // coarse protection mask: 8 m cells on a 2048 m terrain
        private const float MinSightClearanceM = 1f; // same limit RefineTowerTerrainAndForest enforces
        private const float TreeCellM = 16f;
        private const float MaxDetailSlopeDeg = 32f;

        private sealed class Kind
        {
            public string Name, Lod;
            public float TargetSizeM;       // footprint of the prototype in metres
            public float HeightBoost = 1f;  // extra vertical stretch so the plant clears the 0.4-0.8 m meadow grass
            public bool Alpha;
            public float Smoothness;
        }

        private static readonly Kind[] Kinds = {
            new Kind { Name = "shrub_02", Lod = "LOD0", TargetSizeM = 3.0f, HeightBoost = 1.8f, Alpha = true, Smoothness = .10f },
            new Kind { Name = "shrub_03", Lod = "LOD1", TargetSizeM = 1.8f, HeightBoost = 2.0f, Alpha = true, Smoothness = .10f },
            new Kind { Name = "fern_02", Lod = "LOD1", TargetSizeM = 1.8f, HeightBoost = 1.8f, Alpha = true, Smoothness = .12f },
            new Kind { Name = "dry_branches_medium_01", Lod = "LOD1", TargetSizeM = 1.6f, Alpha = false, Smoothness = .06f },
            new Kind { Name = "tree_stump_02", Lod = "LOD0", TargetSizeM = 1.4f, HeightBoost = 1.3f, Alpha = false, Smoothness = .08f },
            new Kind { Name = "dead_tree_trunk", Lod = "LOD0", TargetSizeM = 3.2f, HeightBoost = 1.4f, Alpha = false, Smoothness = .08f },
        };

        [MenuItem("The Last Watch/Forest pass: relief + understory + leaf litter")]
        public static void Apply()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("No Terrain in the scene.");
            ApplyRelief(terrain);
            var density = TreeDensity(terrain);
            ApplyLeafLitter(terrain, density);
            ApplyUnderstory(terrain, density);
            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            Debug.Log("FOREST PASS done: relief, leaf litter and understory applied. Re-bake occlusion if desired (ReserveForestArt.BakeOcclusion).");
        }

        // ------------------------------------------------------------------ relief

        private static void ApplyRelief(Terrain terrain)
        {
            var data = terrain.terrainData;
            var res = data.heightmapResolution;
            var size = data.size;
            var origin = terrain.GetPosition();
            var heights = data.GetHeights(0, 0, res, res);

            // Remove the previous run's delta so the pass never stacks.
            float[] previous = null;
            if (File.Exists(ReliefFile))
            {
                var bytes = File.ReadAllBytes(ReliefFile);
                if (bytes.Length == res * res * 4)
                {
                    previous = new float[res * res];
                    Buffer.BlockCopy(bytes, 0, previous, 0, bytes.Length);
                    for (var z = 0; z < res; z++)
                    for (var x = 0; x < res; x++) heights[z, x] -= previous[z * res + x];
                }
            }

            var mask = BuildProtectionMask(terrain);
            var delta = new float[res * res];
            for (var z = 0; z < res; z++)
            for (var x = 0; x < res; x++)
            {
                var wx = x * size.x / (res - 1);
                var wz = z * size.z / (res - 1);
                var m = SampleMask(mask, wx / size.x, wz / size.z);
                if (m <= 0f) continue;
                var n = (Mathf.PerlinNoise(wx / 120f + 31.7f, wz / 120f + 7.3f) - .5f) * 2f * BroadHillM +
                        (Mathf.PerlinNoise(wx / 42f + 90.1f, wz / 42f + 12.9f) - .5f) * 2f * MidHillM +
                        (Mathf.PerlinNoise(wx / 17f + 4.4f, wz / 17f + 58.2f) - .5f) * 2f * FineRollM;
                delta[z * res + x] = m * n / size.y;
            }

            // Keep both tower sightlines at least as clear as the existing 1 m rule; fall back to weaker relief if not.
            var north = GameObject.Find("Prototype-Tower-Room")?.transform;
            var south = GameObject.Find("South watchtower")?.transform;
            var applied = 1f;
            foreach (var factor in new[] { 1f, .75f, .5f, .25f, 0f })
            {
                var candidate = (float[,])heights.Clone();
                for (var z = 0; z < res; z++)
                for (var x = 0; x < res; x++) candidate[z, x] = Mathf.Clamp01(candidate[z, x] + delta[z * res + x] * factor);
                if (!north || !south || Sightline(candidate, terrain, north, south) >= MinSightClearanceM &&
                    Sightline(candidate, terrain, south, north) >= MinSightClearanceM)
                {
                    heights = candidate;
                    applied = factor;
                    break;
                }
                applied = 0f;
            }
            if (applied == 0f) { for (var i = 0; i < delta.Length; i++) delta[i] = 0; }
            else for (var i = 0; i < delta.Length; i++) delta[i] *= applied;

            data.SetHeights(0, 0, heights);
            var stored = new byte[delta.Length * 4];
            Buffer.BlockCopy(delta, 0, stored, 0, stored.Length);
            File.WriteAllBytes(ReliefFile, stored);

            // Trees and boulders keep their planar position but must follow the new ground.
            var trees = data.treeInstances;
            for (var i = 0; i < trees.Length; i++)
                trees[i].position = new Vector3(trees[i].position.x,
                    data.GetInterpolatedHeight(trees[i].position.x, trees[i].position.z) / size.y, trees[i].position.z);
            data.SetTreeInstances(trees, true);
            terrain.Flush();
            Debug.Log($"FOREST RELIEF: strength {applied:P0} (sightline rule), {trees.Length:N0} trees re-seated, protected mask {MaskGrid}x{MaskGrid}.");
        }

        private static float Sightline(float[,] heights, Terrain terrain, Transform from, Transform to)
        {
            var heading = to.position - from.position;
            heading.y = 0;
            heading.Normalize();
            var offset = heading * (6.35f / Mathf.Max(Mathf.Abs(heading.x), Mathf.Abs(heading.z)));
            var a = from.position + offset + Vector3.up * 1.72f;
            var b = to.position + Vector3.up * 5.3f;
            var low = float.MaxValue;
            for (var step = 1; step < 450; step++)
            {
                var p = Vector3.Lerp(a, b, step / 450f);
                low = Mathf.Min(low, p.y - HeightAt(heights, terrain, p.x, p.z));
            }
            return low;
        }

        private static float HeightAt(float[,] heights, Terrain terrain, float wx, float wz)
        {
            var data = terrain.terrainData;
            var res = heights.GetLength(0);
            var origin = terrain.GetPosition();
            var fx = Mathf.Clamp((wx - origin.x) / data.size.x, 0f, 1f) * (res - 1);
            var fz = Mathf.Clamp((wz - origin.z) / data.size.z, 0f, 1f) * (res - 1);
            int x0 = Mathf.Min((int)fx, res - 2), z0 = Mathf.Min((int)fz, res - 2);
            float tx = fx - x0, tz = fz - z0;
            var h = Mathf.Lerp(Mathf.Lerp(heights[z0, x0], heights[z0, x0 + 1], tx),
                Mathf.Lerp(heights[z0 + 1, x0], heights[z0 + 1, x0 + 1], tx), tz);
            return origin.y + h * data.size.y;
        }

        [MenuItem("Tools/The Last Watch/Bake Lowland Tree Planting Mask")]
        public static void BakeLowlandTreePlanting()
        {
            const string path = Generated + "Terrain/Reserve_LowlandPlanting.bytes";
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain || !terrain.TryGetComponent<TheLastWatch.Networking.Bootstrap.ReserveForestRenderer>(out var forest))
                throw new InvalidOperationException("The reserve forest renderer is missing.");
            var protection = BuildProtectionMask(terrain, plantingTrees: true);
            var data = terrain.terrainData;
            var layers = data.terrainLayers;
            var rockLayer = Array.FindIndex(layers, layer => layer && layer.name == "TL_Rock");
            var snowLayer = Array.FindIndex(layers, layer => layer && layer.name == "TL_Snow");
            var aw = data.alphamapWidth;
            var ah = data.alphamapHeight;
            var surface = data.GetAlphamaps(0, 0, aw, ah);
            var mask = new byte[MaskGrid * MaskGrid];
            var count = 0;
            for (var z = 0; z < MaskGrid; z++)
            for (var x = 0; x < MaskGrid; x++)
            {
                bool lowland = true;
                for (var dz = 0; dz <= 4 && lowland; dz++)
                for (var dx = 0; dx <= 4 && lowland; dx++)
                {
                    var u = (x + dx * .25f) / MaskGrid;
                    var v = (z + dz * .25f) / MaskGrid;
                    var ax = Mathf.Min(aw - 1, (int)(u * aw));
                    var az = Mathf.Min(ah - 1, (int)(v * ah));
                    lowland = data.GetInterpolatedHeight(u, v) <= Forest.TreeLineHeight &&
                        data.GetSteepness(u, v) <= Forest.TreeSlopeLimit &&
                        (rockLayer < 0 || surface[az, ax, rockLayer] < .52f) &&
                        (snowLayer < 0 || surface[az, ax, snowLayer] < .25f);
                }
                if (!lowland) continue;
                var index = z * MaskGrid + x;
                mask[index] = Forest.LowlandBiome;
                if (protection[z, x] <= .05f) continue;
                mask[index] |= Forest.PlantingAllowed;
                count++;
            }
            var rocks = Array.FindIndex(data.treePrototypes, prototype => prototype.prefab.name == "Rock_Boulder");
            var originals = data.treeInstances;
            var retained = originals.Where(tree =>
            {
                if (tree.prototypeIndex == rocks) return true;
                var u = tree.position.x;
                var v = tree.position.z;
                var x = Mathf.Clamp((int)(u * MaskGrid), 0, MaskGrid - 1);
                var z = Mathf.Clamp((int)(v * MaskGrid), 0, MaskGrid - 1);
                return (mask[z * MaskGrid + x] & Forest.LowlandBiome) != 0 &&
                    data.GetInterpolatedHeight(u, v) <= Forest.TreeLineHeight &&
                    data.GetSteepness(u, v) <= Forest.TreeSlopeLimit;
            }).ToArray();
            if (retained.Length != originals.Length) data.SetTreeInstances(retained, false);
            Debug.Log($"RESERVE TREE LINE: removed {originals.Length - retained.Length} legacy mountain trees.");
            ReserveGroundCover.Bake(terrain);
            AssetDatabase.SaveAssets();

            File.WriteAllBytes(path, mask);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var binding = new SerializedObject(forest);
            binding.FindProperty("plantingMask").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            binding.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save lowland tree planting mask.");
            Debug.Log($"RESERVE LOWLAND MASK: {count}/{mask.Length} cells suitable for new trees.");
        }

        public static void BakeLowlandAndBuild()
        {
            BakeLowlandTreePlanting();
            AutonomousBuildMac.BuildStaging();
        }

        /// <summary>1 where relief may be applied, 0 near roads, rivers, lakes, trails, tower pads, camps, the hub, coast and any placed prop.</summary>
        private static float[,] BuildProtectionMask(Terrain terrain, bool plantingTrees = false)
        {
            var data = terrain.terrainData;
            var size = data.size;
            var origin = terrain.GetPosition();
            var cell = size.x / MaskGrid;
            var mask = new float[MaskGrid, MaskGrid];
            var scale = size.x;
            var roads = LWLayout.BuildRoads(scale);
            var rivers = LWLayout.BuildRivers();
            for (var z = 0; z < MaskGrid; z++)
            for (var x = 0; x < MaskGrid; x++)
            {
                var uv = new Vector2((x + .5f) / MaskGrid, (z + .5f) / MaskGrid);
                var m = 1f;
                foreach (var road in roads)
                    m = Mathf.Min(m, Ramp(PathDistance(uv, road.pts) * scale, road.width * .5f + 12f, road.width * .5f + 60f));
                foreach (var river in rivers)
                    if (m > 0f) m = Mathf.Min(m, Ramp(PathDistance(uv, river.pts) * scale, river.width * .5f + 10f, river.width * .5f + 55f));
                if (m > 0f)
                    m = Mathf.Min(m, Ramp(Mathf.Min(PathDistance(uv, ReserveForestArt.NorthTrail), PathDistance(uv, ReserveForestArt.SouthTrail)) * scale, 6f, 40f));
                for (var lake = 0; lake < LWLayout.Lakes.Length && m > 0f; lake++)
                    m = Mathf.Min(m, Ramp(LWLayout.LakeF(lake, uv), 1.03f, 1.5f));
                m = Mathf.Min(m, Ramp(uv.x - LWLayout.CoastX(uv.y), .012f, .05f));
                m = Mathf.Min(m, Ramp(Mathf.Min(Mathf.Min(uv.x, 1f - uv.x), Mathf.Min(uv.y, 1f - uv.y)) * scale, 20f, 80f));
                mask[z, x] = m;
            }

            // Props and sites are rasterised, blurred into a ramp, then multiplied in.
            var blocked = new float[MaskGrid, MaskGrid];
            void Disc(Vector3 world, float radius)
            {
                var cx = (world.x - origin.x) / cell;
                var cz = (world.z - origin.z) / cell;
                var r = radius / cell;
                for (var z = Mathf.Max(0, (int)(cz - r)); z <= Mathf.Min(MaskGrid - 1, (int)(cz + r)); z++)
                for (var x = Mathf.Max(0, (int)(cx - r)); x <= Mathf.Min(MaskGrid - 1, (int)(cx + r)); x++)
                    if ((x + .5f - cx) * (x + .5f - cx) + (z + .5f - cz) * (z + .5f - cz) <= r * r) blocked[z, x] = 1f;
            }
            void Site(string name, float radius)
            {
                var go = GameObject.Find(name);
                if (go) Disc(go.transform.position, radius);
            }
            Site("Prototype-Tower-Room", plantingTrees ? 26f : 60f);
            Site("South watchtower", plantingTrees ? 26f : 60f);
            Site("Tower approach", plantingTrees ? 19f : 60f);
            Site("South tower stairs", plantingTrees ? 19f : 60f);
            Site("CentralHub", 60f);
            var map = terrain.transform.parent;
            if (map && map.Find("Campsites")) foreach (Transform camp in map.Find("Campsites")) Disc(camp.position, 40f);
            var roadside = GameObject.Find("American roadside corridor");
            if (roadside) foreach (Transform part in roadside.transform) Disc(part.position, 70f);
            Disc(origin + new Vector3(LWLayout.Hub.x * size.x, 0, LWLayout.Hub.y * size.z), LWLayout.HubFlatRadiusM);
            var art = map ? map.Find("Forest Art") : null;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                if (art && renderer.transform.IsChildOf(art)) continue;
                var b = renderer.bounds;
                if (b.size.x > 80f || b.size.z > 80f) continue; // roads, water, backdrops are handled by their paths
                Disc(b.center, Mathf.Max(b.extents.x, b.extents.z) + 6f);
            }
            for (var pass = 0; pass < 3; pass++) blocked = Blur(blocked, 3);
            for (var z = 0; z < MaskGrid; z++)
            for (var x = 0; x < MaskGrid; x++)
                mask[z, x] *= 1f - Mathf.Clamp01(blocked[z, x] * 2.2f);
            return mask;
        }

        private static float[,] Blur(float[,] source, int radius)
        {
            var n = source.GetLength(0);
            var temp = new float[n, n];
            var result = new float[n, n];
            for (var z = 0; z < n; z++)
            for (var x = 0; x < n; x++)
            {
                float sum = 0; int count = 0;
                for (var d = -radius; d <= radius; d++) { var xx = x + d; if (xx < 0 || xx >= n) continue; sum += source[z, xx]; count++; }
                temp[z, x] = sum / count;
            }
            for (var z = 0; z < n; z++)
            for (var x = 0; x < n; x++)
            {
                float sum = 0; int count = 0;
                for (var d = -radius; d <= radius; d++) { var zz = z + d; if (zz < 0 || zz >= n) continue; sum += temp[zz, x]; count++; }
                result[z, x] = sum / count;
            }
            return result;
        }

        private static float SampleMask(float[,] mask, float u, float v)
        {
            var n = mask.GetLength(0);
            var fx = Mathf.Clamp(u * n - .5f, 0, n - 1.001f);
            var fz = Mathf.Clamp(v * n - .5f, 0, n - 1.001f);
            int x0 = (int)fx, z0 = (int)fz;
            float tx = fx - x0, tz = fz - z0;
            return Mathf.Lerp(Mathf.Lerp(mask[z0, x0], mask[z0, x0 + 1], tx), Mathf.Lerp(mask[z0 + 1, x0], mask[z0 + 1, x0 + 1], tx), tz);
        }

        private static float Ramp(float value, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private static float PathDistance(Vector2 point, IReadOnlyList<Vector2> path)
        {
            var best = float.PositiveInfinity;
            for (var i = 1; i < path.Count; i++)
            {
                var from = path[i - 1];
                var direction = path[i] - from;
                var t = Mathf.Clamp01(Vector2.Dot(point - from, direction) / Mathf.Max(1e-9f, direction.sqrMagnitude));
                best = Mathf.Min(best, (point - from - direction * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        // ------------------------------------------------------------------ forest density

        /// <summary>Smoothed tree count per 16 m cell, 0..1 (about 14 trees per cell = 1).</summary>
        private static float[,] TreeDensity(Terrain terrain)
        {
            var data = terrain.terrainData;
            var n = Mathf.CeilToInt(data.size.x / TreeCellM);
            var grid = new float[n, n];
            var prototypes = data.treePrototypes;
            foreach (var tree in data.treeInstances)
            {
                var name = prototypes[tree.prototypeIndex].prefab.name;
                if (name == "Rock_Boulder" || name == "Tree_ReserveSapling") continue;
                var x = Mathf.Clamp((int)(tree.position.x * n), 0, n - 1);
                var z = Mathf.Clamp((int)(tree.position.z * n), 0, n - 1);
                grid[z, x] += 1f / 14f;
            }
            grid = Blur(grid, 1);
            for (var z = 0; z < n; z++)
            for (var x = 0; x < n; x++) grid[z, x] = Mathf.Clamp01(grid[z, x]);
            return grid;
        }

        private static float Density(float[,] density, float u, float v)
        {
            var n = density.GetLength(0);
            return density[Mathf.Clamp((int)(v * n), 0, n - 1), Mathf.Clamp((int)(u * n), 0, n - 1)];
        }

        // ------------------------------------------------------------------ leaf litter layer

        private static void ApplyLeafLitter(Terrain terrain, float[,] density)
        {
            var data = terrain.terrainData;
            var folder = Source + "forest_leaves_04/";
            var maskPath = Generated + "Textures/Understory_LeafLitter_Mask.png";
            WriteMask(folder + "arm.png", maskPath);
            var layerPath = Generated + "Terrain/TL_LeafLitter.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (!layer)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, layerPath);
            }
            layer.diffuseTexture = ImportTexture(folder + "Diffuse.jpg", TextureImporterType.Default, true);
            layer.normalMapTexture = ImportTexture(folder + "nor_gl.jpg", TextureImporterType.NormalMap, false);
            layer.maskMapTexture = ImportTexture(maskPath, TextureImporterType.Default, false);
            layer.tileSize = new Vector2(2.4f, 2.4f);
            layer.normalScale = .7f;
            layer.smoothness = .06f;
            layer.maskMapRemapMin = Vector4.zero;
            layer.maskMapRemapMax = new Vector4(0, 1, 1, .36f);
            EditorUtility.SetDirty(layer);

            var layers = data.terrainLayers.ToList();
            var index = layers.FindIndex(item => item && item.name == "TL_LeafLitter");
            if (index < 0)
            {
                if (layers.Count >= 8) { Debug.LogWarning("FOREST PASS: terrain already has 8 layers, leaf litter layer skipped."); return; }
                layers.Add(layer);
                data.terrainLayers = layers.ToArray();
                index = layers.Count - 1;
            }
            var floor = layers.FindIndex(item => item && item.name == "TL_ForestFloor");
            var grass = layers.FindIndex(item => item && item.name == "TL_Grass");
            if (floor < 0 || grass < 0) { Debug.LogWarning("FOREST PASS: ForestFloor/Grass layers missing, leaves not painted."); return; }

            var width = data.alphamapWidth;
            var height = data.alphamapHeight;
            var alpha = data.GetAlphamaps(0, 0, width, height);
            var painted = 0;
            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                alpha[z, x, floor] += alpha[z, x, index]; // idempotent re-run
                alpha[z, x, index] = 0;
                var u = (x + .5f) / width;
                var v = (z + .5f) / height;
                var source = alpha[z, x, floor] + alpha[z, x, grass];
                if (source < .5f) continue;
                var weight = Mathf.SmoothStep(.2f, .65f, Density(density, u, v)) *
                    Mathf.SmoothStep(.34f, .55f, Mathf.PerlinNoise(u * 2048f / 22f + 201f, v * 2048f / 22f)) * .95f;
                if (weight <= .01f) continue;
                alpha[z, x, index] = weight * source;
                alpha[z, x, floor] *= 1 - weight;
                alpha[z, x, grass] *= 1 - weight;
                painted++;
            }
            data.SetAlphamaps(0, 0, alpha);
            Debug.Log($"FOREST LEAF LITTER: {painted:N0} alphamap texels carry fallen leaves (layer {index}).");
        }

        private static void WriteMask(string armPath, string maskPath)
        {
            var arm = ReadPixels(armPath);
            var mask = new Texture2D(arm.width, arm.height, TextureFormat.RGBA32, false, true);
            var source = arm.GetPixels();
            var output = new Color[source.Length];
            // Poly Haven ARM: R = ambient occlusion, G = roughness, B = metallic. URP terrain mask: G = AO, A = smoothness.
            for (var i = 0; i < source.Length; i++)
                output[i] = new Color(source[i].b, source[i].r, .5f, 1f - source[i].g);
            mask.SetPixels(output);
            mask.Apply();
            File.WriteAllBytes(maskPath, mask.EncodeToPNG());
            Object.DestroyImmediate(mask);
            Object.DestroyImmediate(arm);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Texture2D ImportTexture(string path, TextureImporterType type, bool srgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); importer = (TextureImporter)AssetImporter.GetAtPath(path); }
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Reads a source texture uncompressed through the importer, then restores normal import settings.</summary>
        private static Texture2D ReadPixels(string path, bool srgb = false)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.isReadable = true;
            importer.sRGBTexture = srgb;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            var copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return copy;
        }

        // ------------------------------------------------------------------ understory details

        private static void ApplyUnderstory(Terrain terrain, float[,] density)
        {
            var data = terrain.terrainData;
            var prototypes = data.detailPrototypes.ToList();
            var indices = new int[Kinds.Length];
            for (var k = 0; k < Kinds.Length; k++)
            {
                var prefab = BuildPrefab(Kinds[k]);
                var prototype = new DetailPrototype {
                    prototype = prefab, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                    minWidth = .85f, maxWidth = 1.2f, minHeight = .8f * Kinds[k].HeightBoost, maxHeight = 1.3f * Kinds[k].HeightBoost,
                    healthyColor = Color.white, dryColor = Color.white
                };
                var existing = prototypes.FindIndex(p => p.prototype && p.prototype.name == prefab.name);
                if (existing < 0) { prototypes.Add(prototype); existing = prototypes.Count - 1; }
                else prototypes[existing] = prototype;
                indices[k] = existing;
            }
            data.detailPrototypes = prototypes.ToArray();

            var w = data.detailWidth;
            var h = data.detailHeight;
            var mask = ReserveVisualUpgrade.TerrainPlantingMask(terrain, true);
            var maskSize = mask.GetLength(0);
            var size = data.size;
            var origin = terrain.GetPosition();
            var sites = new[] { "Tower approach", "South tower stairs" }.Select(GameObject.Find).Where(go => go)
                .Select(go => go.transform.position).ToArray();
            var grids = Kinds.Select(_ => new int[h, w]).ToArray();
            var random = new System.Random(5005);
            var totals = new int[Kinds.Length];
            for (var z = 0; z < h; z++)
            for (var x = 0; x < w; x++)
            {
                var u = (x + .5f) / w;
                var v = (z + .5f) / h;
                if (!mask[Mathf.Min(maskSize - 1, (int)(v * maskSize)), Mathf.Min(maskSize - 1, (int)(u * maskSize))]) continue;
                if (data.GetSteepness(u, v) > MaxDetailSlopeDeg) continue;
                var d = Density(density, u, v);
                var px = origin.x + u * size.x;
                var pz = origin.z + v * size.z;
                var near = sites.Any(s => (s.x - px) * (s.x - px) + (s.z - pz) * (s.z - pz) < 130f * 130f) ? 2f : 1f;
                // Clumps and open gaps: low-frequency noise decides where undergrowth is thick and where it thins out.
                var clump = Mathf.SmoothStep(.35f, .7f, Mathf.PerlinNoise(px * .045f + 11f, pz * .045f));
                var gap = Mathf.SmoothStep(.28f, .45f, Mathf.PerlinNoise(px * .012f + 400f, pz * .012f));
                var thick = (.35f + .65f * clump) * gap;

                void Put(int kind, float chance, int maximum)
                {
                    if (random.NextDouble() >= chance) return;
                    var count = 1 + (maximum > 1 && random.NextDouble() < .35 ? random.Next(1, maximum) : 0);
                    grids[kind][z, x] = count;
                    totals[kind] += count;
                }
                Put(0, Mathf.Lerp(.008f, .06f, d) * thick * near, 1);            // bush
                Put(1, Mathf.Lerp(.015f, .06f, d) * thick * near, 2);             // low shrub
                Put(2, Mathf.Lerp(.03f, .14f, d) * (.4f + .6f * clump) * near, 2); // fern
                Put(3, (.008f + .075f * d * d) * near, 2);                         // fallen branches
                Put(4, .0013f * d, 1);                                             // stump
                Put(5, .0017f * d, 1);                                             // fallen log
            }
            ThinGrass(terrain, density, grids);
            for (var k = 0; k < Kinds.Length; k++)
            {
                data.SetDetailLayer(0, 0, indices[k], grids[k]);
                Debug.Log($"FOREST UNDERSTORY {Kinds[k].Name}: {totals[k]:N0} instances (detail layer {indices[k]}).");
            }
            data.RefreshPrototypes();
            terrain.Flush();
        }

        /// <summary>Imports the FBX so the mesh footprint equals <c>TargetSizeM</c>; Terrain detail multipliers then stay near 1.</summary>
        /// <summary>
        /// The meadow grass (0.4-0.8 m) hid the new understory. Thin it under dense forest in patches and clear a 3x3 cell
        /// halo around every placed plant, branch, stump and log. The original grass layers are kept in a backup file so
        /// re-running never thins twice.
        /// </summary>
        private static void ThinGrass(Terrain terrain, float[,] density, int[][,] grids)
        {
            var data = terrain.terrainData;
            var w = data.detailWidth;
            var h = data.detailHeight;
            var prototypes = data.detailPrototypes;
            var origin = terrain.GetPosition();
            var backup = Generated + "Terrain/Reserve_GrassOriginal.bytes";
            foreach (var name in new[] { "Reserve_MeadowGrass", "Forest_GrassTuft" })
            {
                var layer = Array.FindIndex(prototypes, p => p.prototype && p.prototype.name == name);
                if (layer < 0) continue;
                var file = backup.Replace(".bytes", "_" + name + ".bytes");
                int[,] source;
                if (File.Exists(file) && File.ReadAllBytes(file).Length == w * h)
                {
                    var bytes = File.ReadAllBytes(file);
                    source = new int[h, w];
                    for (var i = 0; i < bytes.Length; i++) source[i / w, i % w] = bytes[i];
                }
                else
                {
                    source = data.GetDetailLayer(0, 0, w, h, layer);
                    var bytes = new byte[w * h];
                    for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)Mathf.Min(255, source[i / w, i % w]);
                    File.WriteAllBytes(file, bytes);
                }
                var result = new int[h, w];
                for (var z = 0; z < h; z++)
                for (var x = 0; x < w; x++)
                {
                    var u = (x + .5f) / w;
                    var v = (z + .5f) / h;
                    var px = origin.x + u * data.size.x;
                    var pz = origin.z + v * data.size.z;
                    var patch = Mathf.SmoothStep(.3f, .6f, Mathf.PerlinNoise(px * .03f + 77f, pz * .03f + 5f));
                    var keep = 1f - .4f * Mathf.SmoothStep(.35f, .8f, Density(density, u, v)) * patch;
                    result[z, x] = Mathf.RoundToInt(source[z, x] * keep);
                }
                // Bare ground only under big plants: 3x3 cells under bushes and logs, the own cell under low shrubs and stumps.
                // Ferns and fallen branches stay inside the grass.
                for (var z = 0; z < h; z++)
                for (var x = 0; x < w; x++)
                {
                    var halo = grids[0][z, x] > 0 || grids[5][z, x] > 0 ? 1 : grids[1][z, x] > 0 || grids[4][z, x] > 0 ? 0 : -1;
                    if (halo < 0) continue;
                    for (var dz = -halo; dz <= halo; dz++)
                    for (var dx = -halo; dx <= halo; dx++)
                        if (z + dz >= 0 && z + dz < h && x + dx >= 0 && x + dx < w) result[z + dz, x + dx] = 0;
                }
                data.SetDetailLayer(0, 0, layer, result);
            }
        }

        private static GameObject BuildPrefab(Kind kind)
        {
            var folder = Source + kind.Name + "/";
            var fbx = folder + kind.Name + "_" + kind.Lod + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (importer == null) throw new InvalidOperationException("Missing " + fbx);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.globalScale = 1f;
            importer.useFileScale = false;
            importer.isReadable = true;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            var mesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault();
            if (!mesh) throw new InvalidOperationException("No mesh in " + fbx);
            var footprint = Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.z);
            if (footprint > 1e-5f && Mathf.Abs(kind.TargetSizeM / footprint - 1f) > .01f)
            {
                importer.globalScale = kind.TargetSizeM / footprint;
                importer.SaveAndReimport();
                mesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().First();
            }

            var material = BuildMaterial(kind, folder);
            var root = new GameObject("Understory_" + kind.Name);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var path = Generated + "Prefabs/Understory_" + kind.Name + ".prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material BuildMaterial(Kind kind, string folder)
        {
            var colorPath = folder + kind.Name + "_diff_1k.jpg";
            Texture2D baseMap;
            if (kind.Alpha)
            {
                var diffuse = ReadPixels(colorPath, true);
                var alpha = ReadPixels(folder + kind.Name + "_alpha_1k.png");
                var combined = new Texture2D(diffuse.width, diffuse.height, TextureFormat.RGBA32, true, false);
                var pixels = diffuse.GetPixels();
                for (var y = 0; y < diffuse.height; y++)
                for (var x = 0; x < diffuse.width; x++)
                {
                    var a = alpha.GetPixelBilinear((x + .5f) / diffuse.width, (y + .5f) / diffuse.height).r;
                    var c = pixels[y * diffuse.width + x];
                    pixels[y * diffuse.width + x] = new Color(c.r, c.g, c.b, a);
                }
                combined.SetPixels(pixels);
                combined.Apply();
                var path = Generated + "Textures/Understory_" + kind.Name + "_Base.png";
                File.WriteAllBytes(path, combined.EncodeToPNG());
                Object.DestroyImmediate(combined);
                Object.DestroyImmediate(diffuse);
                Object.DestroyImmediate(alpha);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = .5f;
                importer.SaveAndReimport();
                baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            else baseMap = ImportTexture(colorPath, TextureImporterType.Default, true);

            var materialPath = Generated + "Materials/Understory_" + kind.Name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", kind.Smoothness);
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            if (kind.Alpha)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", .5f);
                material.SetFloat("_Cull", 0f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = 2450;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
