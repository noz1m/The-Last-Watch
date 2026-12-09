using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveValleyUpgrade
    {
        private const string Scene = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Folder = LWAssets.Root + "/Terrain/";
        private const string OriginalTerrain = Folder + "NorthernValleys_TerrainData.asset";
        private const string ValleyTerrain = Folder + "NorthernValleys_ValleyTerrain.asset";
        private const string OriginalWater = LWAssets.Root + "/Meshes/Water_River_North.asset";
        private const string ValleyWater = LWAssets.Root + "/Meshes/Water_River_North_Valley.asset";
        private const string OriginalHorizon = LWAssets.Root + "/Meshes/NorthernValleys_DistantLandscape.asset";
        private const string ValleyHorizon = LWAssets.Root + "/Meshes/NorthernValleys_ValleyHorizon.asset";

        [MenuItem("The Last Watch/Build dense valley and river")]
        private static void ApplyFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Apply();
        }

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            var terrain = Object.FindObjectsByType<Terrain>().Single();
            var river = GameObject.Find("Water").transform.Find("River_North").GetComponent<MeshFilter>();
            var source = AssetDatabase.LoadAssetAtPath<TerrainData>(OriginalTerrain);
            var sourceWater = AssetDatabase.LoadAssetAtPath<Mesh>(OriginalWater);
            if (!source || !sourceWater) throw new InvalidOperationException("Missing original valley TerrainData or river mesh.");

            // Build from the source assets on every run. Density and excavation never accumulate.
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(ValleyTerrain);
            if (!data)
            {
                if (!AssetDatabase.CopyAsset(OriginalTerrain, ValleyTerrain))
                    throw new InvalidOperationException("Could not create the editable valley TerrainData.");
                data = AssetDatabase.LoadAssetAtPath<TerrainData>(ValleyTerrain);
            }
            else
            {
                int h = source.heightmapResolution;
                data.SetHeights(0, 0, source.GetHeights(0, 0, h, h));
                data.SetAlphamaps(0, 0, source.GetAlphamaps(0, 0, source.alphamapWidth, source.alphamapHeight));
                data.SetTreeInstances(source.treeInstances, false);
                foreach (int layer in new[] { 0, 5 })
                    data.SetDetailLayer(0, 0, layer, source.GetDetailLayer(0, 0, source.detailWidth, source.detailHeight, layer));
            }

            var channel = ReadRiver(river.transform, sourceWater, terrain.GetPosition());
            float oldGrade = MaximumGrade(channel, 400f);
            // Bring the spring inside the terrain so the upstream end disappears into land.
            channel = channel.Where(section => section.Distance >= 54f).ToArray();
            float springDistance = channel[0].Distance;
            for (int i = 0; i < channel.Length; i++) channel[i].Distance -= springDistance;
            GradeRiver(channel);
            var bridgeDecks = GameObject.Find("Bridges").transform.Cast<Transform>()
                .Select(bridge => bridge.Find("Deck")?.GetComponent<Renderer>())
                .Where(deck => deck).Select(deck =>
                {
                    var bounds = deck.bounds;
                    bounds.center -= terrain.GetPosition();
                    return bounds;
                }).ToArray();
            var banks = new RiverBanks(data, channel, bridgeDecks);
            banks.Sculpt();
            var mesh = BuildWater(river.transform, terrain.GetPosition(), channel);
            river.sharedMesh = mesh;
            terrain.terrainData = data;
            terrain.GetComponent<TerrainCollider>().terrainData = data;
            FitHorizon(terrain);
            banks.Paint();
            PlantValley(terrain, banks);
            terrain.treeDistance = 570f;
            terrain.treeBillboardDistance = 115f;
            terrain.treeCrossFadeLength = 24f;
            terrain.treeMaximumFullLODCount = 300;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.58f, .65f, .69f);
            RenderSettings.fogDensity = .00152f;
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"VALLEY RIVER: {channel.Length} sections, source slope {oldGrade:P2} -> {MaximumGrade(channel, 400f):P2}, " +
                $"original source/mouth {channel[0].OriginalHeight:F1}/{channel[^1].OriginalHeight:F1} m, " +
                $"new source/mouth {channel[0].Center.y:F1}/{channel[^1].Center.y:F1} m.");

            // The terrain and water changed, so wildlife must use the regenerated land/air mask.
            ReserveWildlifePopulation.Apply();
            ReserveForestArt.BakeOcclusion();
        }

        private struct RiverSection
        {
            public Vector3 Center, Across;
            public float Distance, OriginalHeight, OldHalfWidth, HalfWidth;
        }

        private static RiverSection[] ReadRiver(Transform transform, Mesh mesh, Vector3 origin)
        {
            // The authored river mesh is a continuous strip. UV.y identifies each cross section,
            // and UV.x distinguishes its two banks, even when triangles have unshared vertices.
            var points = mesh.vertices;
            var uv = mesh.uv;
            var rows = Enumerable.Range(0, points.Length).GroupBy(i => uv[i].y).OrderBy(row => row.Key);
            return rows.Select(row =>
            {
                var left = transform.TransformPoint(points[row.First(i => uv[i].x < .5f)]) - origin;
                var right = transform.TransformPoint(points[row.First(i => uv[i].x > .5f)]) - origin;
                var center = (left + right) * .5f;
                var across = right - left;
                across.y = 0;
                return new RiverSection { Center = center, Across = across.normalized, Distance = row.Key * 10f,
                    OriginalHeight = center.y, OldHalfWidth = across.magnitude * .5f };
            }).ToArray();
        }

        private static void GradeRiver(RiverSection[] sections)
        {
            // Start at sea level and work upstream. No section can climb more than 2.2 cm per metre.
            for (int i = sections.Length - 1; i >= 0; i--)
            {
                ref var section = ref sections[i];
                float downstream = i + 1 < sections.Length ? sections[i + 1].Center.y : section.OriginalHeight;
                float length = i + 1 < sections.Length ? Planar(sections[i + 1].Center - section.Center).magnitude : 0;
                section.Center.y = Mathf.Clamp(section.OriginalHeight, downstream, downstream + .022f * length);
                float mouth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(20, 115, sections[^1].Distance - section.Distance));
                float variation = Mathf.Sin(section.Distance * .031f) * .045f + Mathf.Sin(section.Distance * .083f) * .016f;
                float spring = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 47, section.Distance));
                section.HalfWidth = section.OldHalfWidth * Mathf.Lerp(.26f, Mathf.Lerp(.74f + variation, 1f, 1f - mouth), spring);
            }

            var heights = new float[sections.Length];
            for (int pass = 0; pass < 9; pass++)
            {
                for (int i = 1; i < sections.Length - 1; i++)
                    heights[i] = (sections[i - 1].Center.y + sections[i].Center.y * 2 + sections[i + 1].Center.y) * .25f;
                for (int i = 1; i < sections.Length - 1; i++) sections[i].Center.y = heights[i];
            }
            for (int i = sections.Length - 2; i >= 0; i--)
            {
                float next = sections[i + 1].Center.y;
                float distance = Planar(sections[i + 1].Center - sections[i].Center).magnitude;
                sections[i].Center.y = Mathf.Clamp(sections[i].Center.y, next, next + .022f * distance);
            }
        }

        private static Vector3 Planar(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private static float MaximumGrade(RiverSection[] sections, float range)
        {
            float grade = 0f;
            for (int i = 1; i < sections.Length && sections[i].Distance < range; i++)
                grade = Mathf.Max(grade, Mathf.Abs(sections[i].Center.y - sections[i - 1].Center.y) /
                    Planar(sections[i].Center - sections[i - 1].Center).magnitude);
            return grade;
        }

        private static Mesh BuildWater(Transform transform, Vector3 origin, RiverSection[] sections)
        {
            var builder = new MeshBuilder(1);
            for (int i = 1; i < sections.Length; i++)
            {
                Vector3 Edge(RiverSection row, float sign) =>
                    transform.InverseTransformPoint(origin + row.Center + row.Across * (row.HalfWidth * sign));
                var a = sections[i - 1];
                var b = sections[i];
                var al = Edge(a, -1);
                var ar = Edge(a, 1);
                var bl = Edge(b, -1);
                var br = Edge(b, 1);
                var u0 = a.Distance / 10f;
                var u1 = b.Distance / 10f;
                builder.AddUVTri(0, al, ar, br, new Vector2(0, u0), new Vector2(1, u0), new Vector2(1, u1), Vector3.up);
                builder.AddUVTri(0, al, br, bl, new Vector2(0, u0), new Vector2(1, u1), new Vector2(0, u1), Vector3.up);
            }

            var target = AssetDatabase.LoadAssetAtPath<Mesh>(ValleyWater);
            if (!target)
            {
                target = new Mesh { name = "Water_River_North_Valley" };
                AssetDatabase.CreateAsset(target, ValleyWater);
            }
            builder.Fill(target, true);
            EditorUtility.SetDirty(target);
            return target;
        }

        private static void FitHorizon(Terrain terrain)
        {
            // Follow the changed terrain edge with the existing collider-free backdrop ring.
            const int ringSize = 48 * 4;
            var filter = GameObject.Find("Distant landscape").GetComponent<MeshFilter>();
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(OriginalHorizon);
            var points = source.vertices;
            if (points.Length % ringSize != 0)
                throw new InvalidOperationException("Unexpected reserve horizon ring layout.");
            var origin = terrain.GetPosition();
            var center = origin + terrain.terrainData.size * .5f;
            for (int i = 0; i < ringSize; i++)
            {
                var edge = filter.transform.TransformPoint(points[i]);
                edge.x = Mathf.Clamp(edge.x, origin.x, origin.x + terrain.terrainData.size.x);
                edge.z = Mathf.Clamp(edge.z, origin.z, origin.z + terrain.terrainData.size.z);
                float height = terrain.SampleHeight(edge) + origin.y;
                float offset = height - edge.y;
                if (Mathf.Abs(offset) < .3f) continue;
                for (int index = i; index < points.Length; index += ringSize)
                {
                    var point = filter.transform.TransformPoint(points[index]);
                    float distance = Planar(point - edge).magnitude;
                    point.y += offset * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 510f, distance)));
                    if (index < ringSize)
                    {
                        point = Vector3.MoveTowards(point, new Vector3(center.x, point.y, center.z), 1.5f);
                        point.y = height - .35f;
                    }
                    points[index] = filter.transform.InverseTransformPoint(point);
                }
            }
            var target = AssetDatabase.LoadAssetAtPath<Mesh>(ValleyHorizon);
            if (!target)
            {
                target = Object.Instantiate(source);
                target.name = "NorthernValleys_ValleyHorizon";
                AssetDatabase.CreateAsset(target, ValleyHorizon);
            }
            target.vertices = points;
            target.RecalculateBounds();
            target.RecalculateNormals();
            EditorUtility.SetDirty(target);
            filter.sharedMesh = target;
        }

        private sealed class RiverBanks
        {
            private readonly TerrainData data;
            private readonly RiverSection[] sections;
            private readonly int resolution;
            private readonly float stepX, stepZ;
            private readonly float[,] distances;
            private readonly float[,] blend;
            private readonly int[,] segment;
            private readonly float[,] along;
            private readonly Bounds[] crossings;

            public RiverBanks(TerrainData data, RiverSection[] sections, Bounds[] crossings)
            {
                this.data = data;
                this.sections = sections;
                this.crossings = crossings;
                resolution = data.heightmapResolution;
                stepX = data.size.x / (resolution - 1);
                stepZ = data.size.z / (resolution - 1);
                distances = new float[resolution, resolution];
                blend = new float[resolution, resolution];
                segment = new int[resolution, resolution];
                along = new float[resolution, resolution];
                for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++) distances[z, x] = float.PositiveInfinity;

                for (int i = 1; i < sections.Length; i++)
                {
                    var a = Planar(sections[i - 1].Center);
                    var b = Planar(sections[i].Center);
                    var axis = b - a;
                    // A broader blend at the headwaters connects the channel to the existing hills.
                    float width = Mathf.Lerp(28f, 205f, 1 - Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(160, 520, sections[i].Distance)));
                    int maxZ = Mathf.Min(resolution - 1, Mathf.CeilToInt((Mathf.Max(a.z, b.z) + width) / stepZ));
                    int maxX = Mathf.Min(resolution - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + width) / stepX));
                    for (int z = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z) - width) / stepZ)); z <= maxZ; z++)
                    for (int x = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - width) / stepX)); x <= maxX; x++)
                    {
                        var from = new Vector3(x * stepX, 0, z * stepZ) - a;
                        float t = Mathf.Clamp01(Vector3.Dot(from, axis) / axis.sqrMagnitude);
                        float distance = (from - axis * t).sqrMagnitude;
                        if (distance >= width * width || distance >= distances[z, x]) continue;
                        distances[z, x] = distance;
                        blend[z, x] = width;
                        segment[z, x] = i;
                        along[z, x] = t;
                    }
                }
            }

            private (int X, int Z) Cell(float u, float v) =>
                (Mathf.Clamp(Mathf.RoundToInt(u * (resolution - 1)), 0, resolution - 1),
                    Mathf.Clamp(Mathf.RoundToInt(v * (resolution - 1)), 0, resolution - 1));

            public float Distance(float u, float v)
            {
                var (x, z) = Cell(u, v);
                return Mathf.Sqrt(distances[z, x]);
            }

            private (float Height, float HalfWidth) Channel(int x, int z)
            {
                int i = segment[z, x];
                if (i == 0) return (0f, 0f);
                var a = sections[i - 1];
                var b = sections[i];
                float t = along[z, x];
                return (Mathf.Lerp(a.Center.y, b.Center.y, t), Mathf.Lerp(a.HalfWidth, b.HalfWidth, t));
            }

            public void Sculpt()
            {
                var heights = data.GetHeights(0, 0, resolution, resolution);
                for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++)
                {
                    if (segment[z, x] == 0) continue;
                    float distance = Mathf.Sqrt(distances[z, x]);
                    var (water, half) = Channel(x, z);
                    float bank = Mathf.Max(0, distance - half);
                    // The painted shoreline is inside the water strip by ~1.4 m. This overlap hides its edge.
                    float edge = Mathf.Max(1f, half - 1.4f);
                    float land = distance < edge
                        ? water - Mathf.Lerp(1.8f, .07f, Mathf.Pow(distance / edge, 2.4f))
                        : water + Mathf.Lerp(.06f, 3.2f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(edge, half + 14, distance)));
                    float outer = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(7f, blend[z, x] - half, bank));
                    if (segment[z, x] < 15)
                    {
                        var upstream = Planar(sections[1].Center - sections[0].Center).normalized;
                        var point = new Vector3(x * stepX, 0, z * stepZ) - Planar(sections[0].Center);
                        float head = Vector3.Dot(point, upstream);
                        if (head < 9f)
                            land = Mathf.Lerp(water + 1.1f, land, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1f, 9f, head)));
                    }
                    // Leave the graded road and the final metres of each bridge approach in place.
                    if (distance > half)
                    {
                        var point = new Vector3(x * stepX, 0, z * stepZ);
                        foreach (var deck in crossings)
                        {
                            float dx = Mathf.Max(0f, Mathf.Abs(point.x - deck.center.x) - deck.extents.x);
                            float dz = Mathf.Max(0f, Mathf.Abs(point.z - deck.center.z) - deck.extents.z);
                            float protect = 1f - Mathf.SmoothStep(0, 1, Mathf.Sqrt(dx * dx + dz * dz) / 13f);
                            outer *= 1f - protect * Mathf.SmoothStep(0, 1, (distance - half) / 2.5f);
                        }
                    }
                    float next = Mathf.Lerp(heights[z, x] * data.size.y, land, outer);
                    heights[z, x] = Mathf.Clamp01(next / data.size.y);
                }
                data.SetHeights(0, 0, heights);
            }

            public void Paint()
            {
                int w = data.alphamapWidth;
                int h = data.alphamapHeight;
                var weights = data.GetAlphamaps(0, 0, w, h);
                int Layer(string name) => Array.FindIndex(data.terrainLayers, layer => layer.name == name);
                int gravel = Layer("TL_Gravel"), sand = Layer("TL_Sand"), grass = Layer("TL_Grass"), forest = Layer("TL_ForestFloor");
                for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    var (hx, hz) = Cell((x + .5f) / w, (z + .5f) / h);
                    var (_, half) = Channel(hx, hz);
                    if (half <= 0) continue;
                    float distance = Mathf.Sqrt(distances[hz, hx]);
                    float jitter = (Mathf.PerlinNoise(x * .092f, z * .092f) - .5f) * 4f;
                    if (distance > half + 12 + jitter || (weights[z, x, gravel] > .65f && distance > half + 4)) continue;
                    float sediment = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(half - 2, half + 8 + jitter, distance));
                    float influence = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(half + 3, half + 12 + jitter, distance));
                    for (int layer = 0; layer < data.alphamapLayers; layer++) weights[z, x, layer] *= 1f - influence;
                    weights[z, x, sand] += influence * sediment * .66f;
                    weights[z, x, gravel] += influence * sediment * .34f;
                    weights[z, x, grass] += influence * (1 - sediment) * .71f;
                    weights[z, x, forest] += influence * (1 - sediment) * .29f;
                }
                data.SetAlphamaps(0, 0, weights);
            }
        }

        private static void PlantValley(Terrain terrain, RiverBanks banks)
        {
            var data = terrain.terrainData;
            var types = data.treePrototypes;
            int Index(string name) => Array.FindIndex(types, type => type.prefab.name == name);
            var conifers = new[] { Index("Tree_DemoSpruce"), Index("Tree_Pine"), Index("Tree_OldGrowth") };
            var deciduous = new[] { Index("Tree_Birch"), Index("Tree_Oak") };
            int sapling = Index("Tree_ReserveSapling");
            if (conifers.Concat(deciduous).Append(sapling).Any(index => index < 0))
                throw new InvalidOperationException("Missing a reserve tree prototype.");
            var materials = types.Select(type => type.prefab)
                .Concat(data.detailPrototypes.Where(detail => detail.usePrototypeMesh).Select(detail => detail.prototype))
                .Where(prefab => prefab).SelectMany(prefab => prefab.GetComponentsInChildren<MeshRenderer>(true))
                .SelectMany(renderer => renderer.sharedMaterials).Where(material => material).Distinct();
            foreach (var material in materials)
            {
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            var original = data.treeInstances;
            var instances = new List<TreeInstance>(original.Length + 18000);
            instances.AddRange(original);
            var occupied = new Dictionary<Vector2Int, List<Vector2>>();
            const float spacing = 4.5f;
            Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / spacing), Mathf.FloorToInt(p.y / spacing));
            void Reserve(Vector2 p)
            {
                var key = Key(p);
                if (!occupied.TryGetValue(key, out var list)) occupied.Add(key, list = new List<Vector2>(2));
                list.Add(p);
            }
            bool HasRoom(Vector2 p)
            {
                var cell = Key(p);
                for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    if (!occupied.TryGetValue(cell + new Vector2Int(x, z), out var nearby)) continue;
                    foreach (var point in nearby)
                        if ((p - point).sqrMagnitude < spacing * spacing) return false;
                }
                return true;
            }
            var size = data.size;
            foreach (var tree in original)
                if (tree.prototypeIndex != sapling)
                    Reserve(new Vector2(tree.position.x * size.x, tree.position.z * size.z));

            var origin = terrain.GetPosition();
            Vector2 PlanPosition(Transform item) => new Vector2(item.position.x - origin.x, item.position.z - origin.z);
            var complexes = GameObject.Find("American roadside corridor").transform.Cast<Transform>().Select(PlanPosition).ToArray();
            var clearings = GameObject.Find("Campsites").transform.Cast<Transform>()
                .Concat(new[] { "Prototype-Tower-Room", "South watchtower", "CentralHub" }.Select(name => GameObject.Find(name).transform))
                .Select(PlanPosition).ToArray();
            var lookoutNames = new[] { "Prototype-Tower-Room", "South watchtower" };
            var protectedViews = GameObject.Find("Reserve wildlife").transform.Cast<Transform>()
                .Where(child => child.name.StartsWith("Watcher ", StringComparison.Ordinal))
                .OrderBy(child => child.name)
                .Select((watcher, i) => (
                    Eye: PlanPosition(GameObject.Find(lookoutNames[i]).GetComponentInChildren<TheLastWatch.Networking.Bootstrap.TowerBinocularMount>().View),
                    Watcher: PlanPosition(watcher))).ToArray();
            float DistanceTo(Vector2[] locations, Vector2 p)
            {
                float squared = float.PositiveInfinity;
                foreach (var location in locations) squared = Mathf.Min(squared, (p - location).sqrMagnitude);
                return Mathf.Sqrt(squared);
            }
            bool InLookout(Vector2 p)
            {
                foreach (var (eye, watcher) in protectedViews)
                {
                    var line = watcher - eye;
                    if (line.sqrMagnitude < 1f) continue;
                    float t = Mathf.Clamp01(Vector2.Dot(p - eye, line) / line.sqrMagnitude);
                    if ((p - eye - line * t).sqrMagnitude < 6.5f * 6.5f) return true;
                }
                return false;
            }
            bool Allowed(bool[,] mask, float u, float v) =>
                u > 0 && u < 1 && v > 0 && v < 1 && mask[(int)(v * mask.GetLength(0)), (int)(u * mask.GetLength(1))];

            var allowed = ReserveVisualUpgrade.TerrainPlantingMask(terrain, false);
            var random = new System.Random(20261201);
            int shrubs = 0;
            float Roll() => (float)random.NextDouble();
            for (float z = 5f; z < size.z - 7f; z += 5.6f)
            for (float x = 5f; x < size.x - 7f; x += 5.6f)
            {
                var p = new Vector2(x + Roll() * 5.6f, z + Roll() * 5.6f);
                float u = p.x / size.x, v = p.y / size.z;
                if (!Allowed(allowed, u, v) || DistanceTo(clearings, p) < 27f || InLookout(p)) continue;
                float bank = banks.Distance(u, v);
                if (bank < 10f || !HasRoom(p)) continue;
                bool nearRiver = bank < 62f;
                float clusters = Mathf.PerlinNoise(p.x * .0107f, p.y * .0107f);
                float accept = nearRiver || DistanceTo(complexes, p) < 225f ? .86f : Mathf.Lerp(.23f, .74f, clusters);
                if (Roll() > accept) continue;
                var family = Roll() < (nearRiver ? .45f : .24f) ? deciduous : conifers;
                float growth = Mathf.Lerp(.85f, 1.35f, Roll());
                instances.Add(new TreeInstance { position = new Vector3(u, 0, v), heightScale = growth,
                    widthScale = growth * Mathf.Lerp(.88f, 1.06f, Roll()), rotation = Roll() * Mathf.PI * 2,
                    prototypeIndex = family[random.Next(family.Length)], color = Color.white, lightmapColor = Color.white });
                Reserve(p);
            }

            // Short mixed broadleaf clusters obscure ground-level sightlines without another prefab or material.
            for (float z = 6f; z < size.z - 6f; z += 4.7f)
            for (float x = 6f; x < size.x - 6f; x += 4.7f)
            {
                var p = new Vector2(x + Roll() * 4.7f, z + Roll() * 4.7f);
                float u = p.x / size.x, v = p.y / size.z;
                float bank = banks.Distance(u, v);
                if (bank < 9f || (bank > 53f && DistanceTo(complexes, p) > 140f) ||
                    !Allowed(allowed, u, v) || DistanceTo(clearings, p) < 22f || InLookout(p) ||
                    Mathf.PerlinNoise(x * .065f, z * .065f) < .54f || Roll() > .66f) continue;
                float growth = Mathf.Lerp(.20f, .30f, Roll());
                instances.Add(new TreeInstance { position = new Vector3(u, 0, v), heightScale = growth * .72f,
                    widthScale = growth, rotation = Roll() * Mathf.PI * 2, prototypeIndex = deciduous[1],
                    color = Color.white, lightmapColor = Color.white });
                shrubs++;
            }
            data.SetTreeInstances(instances.ToArray(), true);
            data.RefreshPrototypes();

            // Add clumps with the existing terrain detail layers and preserve grass-free access routes.
            var coverMask = ReserveVisualUpgrade.TerrainPlantingMask(terrain, true);
            int width = data.detailWidth, height = data.detailHeight;
            var grass = data.GetDetailLayer(0, 0, width, height, 0);
            var ferns = data.GetDetailLayer(0, 0, width, height, 5);
            for (int z = 0; z < height; z++)
            for (int x = 0; x < width; x++)
            {
                float u = (x + .5f) / width, v = (z + .5f) / height;
                float bank = banks.Distance(u, v);
                if (bank < 7.5f)
                {
                    grass[z, x] = 0;
                    ferns[z, x] = 0;
                    continue;
                }
                if (!Allowed(coverMask, u, v) || (bank > 64f &&
                    DistanceTo(complexes, new Vector2(u * size.x, v * size.z)) > 155f)) continue;
                float clump = Mathf.PerlinNoise(x * .13f, z * .13f);
                if (clump > .58f) ferns[z, x] = Mathf.Max(ferns[z, x], 2);
                if (clump > .33f) grass[z, x] = Mathf.Max(grass[z, x], 5);
            }
            data.SetDetailLayer(0, 0, 0, grass);
            data.SetDetailLayer(0, 0, 5, ferns);
            Debug.Log($"VALLEY FOREST: {instances.Count - original.Length - shrubs:N0} new mature trees, {shrubs:N0} broadleaf shrubs, {instances.Count:N0} terrain instances.");
        }
    }
}
