using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P8 — Превращает локацию в густой непроходимый заповедный лес.
    ///
    /// Три прохода:
    ///   1. ДЕРЕВЬЯ   — Poisson-disk посадка ~80 000 деревьев; ячейка 4.5 м,
    ///                  смешанные виды по шуму (ель/сосна/берёза/дуб/старовозрастные).
    ///                  Защитные зоны: дороги, реки, озёра, тропинки, башни.
    ///   2. ПОДСТИЛКА — детальные объекты (кустарники, папоротники, ветки, пни)
    ///                  в 4–6 × гуще, чем P4/ForestUnderstoryPass.
    ///   3. ПОКРЫТИЕ  — все alphamap-пиксели без дорог/троп/лагерей окрашиваются
    ///                  в ForestFloor/лесную подстилку — голой земли не остаётся.
    ///
    /// Идемпотентен: предыдущие инстансы деревьев сохраняются как base-слой,
    /// скрипт лишь добавляет дополнительные деревья (не удаляет существующие).
    /// </summary>
    public static class P8_DenseForest
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        // ── Tuning ────────────────────────────────────────────────────────────────

        private const float MinTreeSpacingM   = 4.5f;   // Poisson disk radius
        private const float JitterFraction    = 0.6f;   // random offset within cell
        private const float MaxSlopeDeg       = 36f;    // no trees on steep cliffs
        private const float BoulderFrequency  = 0.04f;  // fraction of tree slots → boulder

        // Exclusion clearances (metres from centre-line or boundary)
        private const float ClearRoadM        = 14f;
        private const float ClearRiverM       = 10f;
        private const float ClearLakeM        = 6f;    // from lake edge
        private const float ClearTrailM       = 6f;
        private const float ClearTowerM       = 55f;   // around north/south towers
        private const float ClearHubM         = 50f;   // around CentralHub / campsites
        private const float ClearExistingTreeM = 2.0f; // don't stack on existing trees

        // Species noise frequency bands
        private const float SpruceNoise1 = 0.0028f;
        private const float BirchNoise   = 0.0045f;
        private const float OldGrowNoise = 0.0019f;

        // Detail (understory) density multipliers — 5× denser than ForestUnderstoryPass
        private const float BushChanceMax   = 0.28f;  // was 0.06
        private const float ShrubChanceMax  = 0.26f;  // was 0.06
        private const float FernChanceMax   = 0.55f;  // was 0.14
        private const float BranchChanceMax = 0.30f;  // was 0.075
        private const float StumpChance     = 0.008f; // was 0.0013
        private const float LogChance       = 0.009f; // was 0.0017

        [MenuItem("Tools/The Last Watch/P8 — Dense Impenetrable Forest")]
        public static void Apply()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindFirstObjectByType<Terrain>();
            if (!terrain) { Debug.LogError("[P8] No Terrain in scene."); return; }

            PlantDenseTrees(terrain);
            PaintForestFloor(terrain);
            PlantDenseUnderstory(terrain);

            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            Debug.Log("[P8] Dense forest complete — trees, floor paint, and understory applied.");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 1. TREES
        // ══════════════════════════════════════════════════════════════════════════

        private static void PlantDenseTrees(Terrain terrain)
        {
            var data   = terrain.terrainData;
            var size   = data.size;
            var origin = terrain.GetPosition();
            var scale  = size.x;

            var prototypes = data.treePrototypes;
            if (prototypes.Length == 0) { Debug.LogWarning("[P8] No tree prototypes in terrain — skipping tree pass."); return; }

            int IdOf(params string[] names)
            {
                foreach (var n in names)
                    for (var i = 0; i < prototypes.Length; i++)
                        if (prototypes[i].prefab && (prototypes[i].prefab.name == n || prototypes[i].prefab.name.Contains(n))) return i;
                return 0;
            }

            var idSpruce    = IdOf("Tree_Spruce",  "Spruce",  "Fir");
            var idPine      = IdOf("Tree_Pine",    "Pine");
            var idBirch     = IdOf("Tree_Birch",   "Birch");
            var idOak       = IdOf("Tree_Oak",     "Oak");
            var idOldGrowth = IdOf("Tree_OldGrowth","OldGrowth","Old");
            var idBoulder   = IdOf("Rock_Boulder", "Boulder", "Rock");

            // Build exclusion helpers
            var roads   = LWLayout.BuildRoads(scale);
            var rivers  = LWLayout.BuildRivers();
            var towers  = new[] { "Prototype-Tower-Room", "South watchtower" }
                              .Select(GameObject.Find).Where(g => g != null)
                              .Select(g => Norm(g.transform.position, terrain)).ToArray();
            var hubs    = FindSites(terrain);

            // Start from existing instances (keep them)
            var existing = data.treeInstances.ToList();

            // Build a quick spatial hash of existing trees to avoid stacking
            float cellSz   = MinTreeSpacingM / size.x;
            var occupied   = new HashSet<long>(existing.Select(ti =>
                HashCell(ti.position.x, ti.position.z, cellSz)));

            var rng  = new System.Random(8812);
            var added = 0;

            var cellsX = Mathf.FloorToInt(size.x / MinTreeSpacingM);
            var cellsZ = Mathf.FloorToInt(size.z / MinTreeSpacingM);

            for (var gz = 0; gz < cellsZ; gz++)
            for (var gx = 0; gx < cellsX; gx++)
            {
                // Random point within cell
                var jx = ((gx + 0.5f + ((float)rng.NextDouble() - 0.5f) * JitterFraction) / cellsX);
                var jz = ((gz + 0.5f + ((float)rng.NextDouble() - 0.5f) * JitterFraction) / cellsZ);
                jx = Mathf.Clamp(jx, 0.001f, 0.999f);
                jz = Mathf.Clamp(jz, 0.001f, 0.999f);

                var uv  = new Vector2(jx, jz);
                var wx  = jx * size.x;
                var wz  = jz * size.z;

                // ── Exclusions ────────────────────────────────────────────────
                if (data.GetSteepness(jx, jz) > MaxSlopeDeg) continue;
                if (roads.Any(r  => SegDist(uv, r.pts)  * scale < r.width * 0.5f + ClearRoadM))  continue;
                if (rivers.Any(r => SegDist(uv, r.pts)  * scale < r.width * 0.5f + ClearRiverM)) continue;
                var lakeBlocked = false;
                for (var li = 0; li < LWLayout.Lakes.Length; li++)
                    if (LWLayout.LakeF(li, uv) < 1.0f + ClearLakeM / 100f) { lakeBlocked = true; break; }
                if (lakeBlocked) continue;
                if (TrailDist(uv) * scale < ClearTrailM) continue;
                if (towers.Any(t  => (uv - t).magnitude * scale < ClearTowerM))  continue;
                if (hubs.Any(h    => (uv - h).magnitude * scale < ClearHubM))    continue;

                // Spatial hash — no two trees closer than MinTreeSpacingM
                var hkey = HashCell(jx, jz, cellSz);
                if (occupied.Contains(hkey)) continue;
                occupied.Add(hkey);

                // ── Species selection (noise) ─────────────────────────────────
                var spruceN    = Mathf.PerlinNoise(wx * SpruceNoise1 + 7.1f, wz * SpruceNoise1 + 3.2f);
                var birchN     = Mathf.PerlinNoise(wx * BirchNoise   + 50f,  wz * BirchNoise + 12f);
                var oldN       = Mathf.PerlinNoise(wx * OldGrowNoise + 200f, wz * OldGrowNoise + 80f);
                var rv         = (float)rng.NextDouble();

                int proto;
                if (rv < BoulderFrequency)
                    proto = idBoulder;                        // 4% → boulder
                else if (oldN > 0.82f && rv < 0.08f)
                    proto = idOldGrowth;                      // 4% scattered old-growth
                else if (birchN > 0.62f && spruceN < 0.45f)
                    proto = rv < 0.6f ? idBirch : idOak;     // bright valleys: birch/oak
                else if (spruceN > 0.55f)
                    proto = rv < 0.72f ? idSpruce : idPine;  // dark highland: spruce/pine
                else
                    proto = rv < 0.5f ? idPine : idSpruce;   // mixed everywhere else

                var heightScale = 0.72f + (float)rng.NextDouble() * 0.56f;
                var widthScale  = heightScale * (0.88f + (float)rng.NextDouble() * 0.26f);

                existing.Add(new TreeInstance {
                    position        = new Vector3(jx, data.GetInterpolatedHeight(jx, jz) / size.y, jz),
                    prototypeIndex  = proto,
                    heightScale     = heightScale,
                    widthScale      = widthScale,
                    rotation        = (float)(rng.NextDouble() * Math.PI * 2),
                    color           = Color.white,
                    lightmapColor   = Color.white,
                });
                added++;
            }

            data.SetTreeInstances(existing.ToArray(), true);
            terrain.Flush();
            Debug.Log($"[P8] Trees: {added:N0} added, {existing.Count:N0} total. " +
                      $"Terrain {size.x:N0}×{size.z:N0} m, cell {MinTreeSpacingM} m.");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 2. FOREST FLOOR PAINT — no bare ground visible
        // ══════════════════════════════════════════════════════════════════════════

        private static void PaintForestFloor(Terrain terrain)
        {
            var data   = terrain.terrainData;
            var layers = data.terrainLayers;
            var width  = data.alphamapWidth;
            var height = data.alphamapHeight;
            var scale  = data.size.x;

            var floorIdx  = Array.FindIndex(layers, l => l && l.name == "TL_ForestFloor");
            var litterIdx = Array.FindIndex(layers, l => l && l.name == "TL_LeafLitter");
            var dirtIdx   = Array.FindIndex(layers, l => l && l.name == "TL_Dirt");
            var grassIdx  = Array.FindIndex(layers, l => l && l.name == "TL_Grass");

            if (floorIdx < 0 && litterIdx < 0)
            {
                Debug.LogWarning("[P8] No ForestFloor or LeafLitter terrain layer found — run P4 first to create layers.");
                return;
            }

            var alpha = data.GetAlphamaps(0, 0, width, height);
            var sites = FindSites(terrain);
            var roads = LWLayout.BuildRoads(scale);
            int painted = 0;

            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                var uv  = new Vector2((x + .5f) / width, (z + .5f) / height);
                var wx  = uv.x * scale;
                var wz  = uv.y * scale;

                // Don't overwrite roads, gravel, or areas near trails/towers
                if (roads.Any(r => SegDist(uv, r.pts) * scale < r.width + 4f)) continue;
                if (TrailDist(uv) * scale < 5f) continue;
                if (sites.Any(s => (uv - s).magnitude * scale < 30f)) continue;

                // Forest floor coverage: Perlin noise for leaf-litter patches
                var floorNoise = Mathf.PerlinNoise(wx * 0.018f + 1.1f, wz * 0.018f + 8.4f);
                var target     = floorIdx >= 0 ? floorIdx : litterIdx;
                // Weight: 0.55–0.95 depending on noise — always dominant in forest
                var weight = Mathf.SmoothStep(0.55f, 0.95f, floorNoise);

                // Blend remaining into grass (keeps some colour variation)
                var remaining = 1f - weight;
                var sum = 0f;
                for (var i = 0; i < alpha.GetLength(2); i++) sum += alpha[z, x, i];
                if (sum < 0.001f) continue;

                // Set forest floor as dominant, blend rest proportionally
                for (var i = 0; i < alpha.GetLength(2); i++) alpha[z, x, i] *= remaining / sum;
                alpha[z, x, target] += weight;
                painted++;
            }

            data.SetAlphamaps(0, 0, alpha);
            Debug.Log($"[P8] Forest floor: {painted:N0} texels painted over bare ground.");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 3. DENSE UNDERSTORY
        // ══════════════════════════════════════════════════════════════════════════

        private static void PlantDenseUnderstory(Terrain terrain)
        {
            var data   = terrain.terrainData;
            var size   = data.size;
            var origin = terrain.GetPosition();

            var prototypes = data.detailPrototypes;
            if (prototypes.Length == 0) { Debug.LogWarning("[P8] No detail prototypes — run P4 first."); return; }

            var w = data.detailWidth;
            var h = data.detailHeight;

            // Identify existing layers by prototype name
            int LayerOf(params string[] names) {
                foreach (var n in names)
                    for (var i = 0; i < prototypes.Length; i++)
                        if (prototypes[i].prototype && prototypes[i].prototype.name.Contains(n)) return i;
                return -1;
            }
            var bush    = LayerOf("shrub_02", "shrub");
            var shrub   = LayerOf("shrub_03", "shrub_0");
            var fern    = LayerOf("fern_02",  "fern");
            var branch  = LayerOf("dry_branch");
            var stump   = LayerOf("tree_stump");
            var log     = LayerOf("dead_tree_trunk", "dead_tree");
            var grass   = LayerOf("Reserve_MeadowGrass", "GrassTuft", "grass");

            // Collect layers to modify
            var layers = new Dictionary<int, int[,]>();
            void Ensure(int idx) { if (idx >= 0 && !layers.ContainsKey(idx)) layers[idx] = data.GetDetailLayer(0, 0, w, h, idx); }
            foreach (var idx in new[] { bush, shrub, fern, branch, stump, log, grass })
                Ensure(idx);

            var sites = FindSites(terrain);
            var roads = LWLayout.BuildRoads(size.x);
            var rng   = new System.Random(7747);

            for (var gz = 0; gz < h; gz++)
            for (var gx = 0; gx < w; gx++)
            {
                var uv = new Vector2((gx + .5f) / w, (gz + .5f) / h);
                var wx = uv.x * size.x;
                var wz = uv.y * size.z;

                // Skip exclusion zones
                if (data.GetSteepness(uv.x, uv.y) > 30f) continue;
                if (TrailDist(uv) * size.x < 4f) continue;
                if (sites.Any(s => (uv - s).magnitude * size.x < 22f)) continue;
                if (roads.Any(r => SegDist(uv, r.pts) * size.x < r.width + 6f)) continue;

                // Clump noise — creates dense patches and natural gaps
                var clump   = Mathf.PerlinNoise(wx * 0.045f + 11f, wz * 0.045f);
                var openGap = Mathf.PerlinNoise(wx * 0.011f + 400f, wz * 0.011f);
                var thick   = Mathf.SmoothStep(0.2f, 0.75f, clump) * Mathf.SmoothStep(0.15f, 0.45f, openGap);

                void Stamp(int layer, float chance, int max)
                {
                    if (layer < 0) return;
                    if (rng.NextDouble() >= chance * thick) return;
                    var prev = layers[layer][gz, gx];
                    var add  = 1 + (max > 1 && rng.NextDouble() < 0.4 ? rng.Next(1, max) : 0);
                    layers[layer][gz, gx] = Mathf.Min(15, prev + add);
                }

                Stamp(bush,   BushChanceMax,   1);
                Stamp(shrub,  ShrubChanceMax,  2);
                Stamp(fern,   FernChanceMax,   3);
                Stamp(branch, BranchChanceMax, 2);
                if (rng.NextDouble() < StumpChance) Stamp(stump, 1f, 1);
                if (rng.NextDouble() < LogChance)   Stamp(log,   1f, 1);

                // Thin grass where thick undergrowth is present (so plants are visible)
                if (grass >= 0 && layers.ContainsKey(grass))
                {
                    var hasBigPlant = (bush  >= 0 && layers[bush][gz,gx]  > 0) ||
                                      (log   >= 0 && layers[log][gz,gx]   > 0);
                    if (hasBigPlant)
                        layers[grass][gz, gx] = 0;
                    else if (thick > 0.55f)
                        layers[grass][gz, gx] = Mathf.Max(0, (int)(layers[grass][gz, gx] * 0.4f));
                }
            }

            // Write all modified layers back
            foreach (var kv in layers)
                data.SetDetailLayer(0, 0, kv.Key, kv.Value);

            data.RefreshPrototypes();
            terrain.Flush();
            Debug.Log($"[P8] Understory: {layers.Count} detail layers updated with dense understory.");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // Helpers
        // ══════════════════════════════════════════════════════════════════════════

        private static Vector2 Norm(Vector3 world, Terrain terrain) =>
            new Vector2(
                (world.x - terrain.GetPosition().x) / terrain.terrainData.size.x,
                (world.z - terrain.GetPosition().z) / terrain.terrainData.size.z);

        private static List<Vector2> FindSites(Terrain terrain)
        {
            var sites = new List<Vector2>();
            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower", "CentralHub" })
            {
                var go = GameObject.Find(name);
                if (go) sites.Add(Norm(go.transform.position, terrain));
            }
            var t = terrain.transform.parent;
            if (t)
            {
                var camps = t.Find("Campsites");
                if (camps) foreach (Transform c in camps) sites.Add(Norm(c.position, terrain));
            }
            return sites;
        }

        private static readonly Vector2[] NorthTrail = {
            new(.381f,.72f), new(.393f,.747f), new(.455f,.763f), new(.396f,.791f),
            new(.481f,.815f), new(.426f,.837f), LWLayout.NorthPeak
        };
        private static readonly Vector2[] SouthTrail = {
            new(.531f,.257f), new(.513f,.234f), new(.459f,.207f), new(.527f,.185f),
            new(.455f,.162f), new(.503f,.144f), LWLayout.SouthPeak
        };

        private static float TrailDist(Vector2 uv) =>
            Mathf.Min(SegDist(uv, NorthTrail), SegDist(uv, SouthTrail));

        private static float SegDist(Vector2 point, IReadOnlyList<Vector2> path)
        {
            var best = float.PositiveInfinity;
            for (var i = 1; i < path.Count; i++)
            {
                var ab = path[i] - path[i - 1];
                var t  = Mathf.Clamp01(Vector2.Dot(point - path[i - 1], ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
                best   = Mathf.Min(best, (point - path[i - 1] - ab * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        private static long HashCell(float u, float v, float cellSz)
        {
            var gx = (int)(u / cellSz);
            var gz = (int)(v / cellSz);
            return ((long)gx << 32) | (uint)gz;
        }
    }
}
