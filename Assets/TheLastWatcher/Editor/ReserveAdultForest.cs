using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Forest = TheLastWatch.Networking.Bootstrap.ReserveForestRenderer;
using TowerBinocularMount = TheLastWatch.Networking.Bootstrap.TowerBinocularMount;

namespace TheLastWatcher.MapGen
{
    public static class ReserveAdultForest
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string MaskPath = "Assets/TheLastWatcher/Generated/Terrain/Reserve_LowlandPlanting.bytes";
        private const float MaximumSpacing = 7f;

        [MenuItem("Tools/The Last Watch/Bake Adult Forest")]
        public static void Bake()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("The reserve terrain is missing.");
            Replant(terrain);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the adult forest.");
        }

        public static void BakeAndBuild()
        {
            Bake();
            AutonomousBuildMac.BuildStaging();
        }

        internal static void Replant(Terrain terrain)
        {
            var mask = AssetDatabase.LoadAssetAtPath<TextAsset>(MaskPath);
            if (!mask || mask.dataSize != Forest.PlantingMaskSide * Forest.PlantingMaskSide)
                throw new InvalidOperationException("Bake the reserve lowland mask before planting the adult forest.");
            var flags = mask.GetData<byte>();
            var routeMask = ReserveVisualUpgrade.TerrainPlantingMask(terrain, true);
            var water = ReserveRepair.Wet(terrain, 4);
            var mast = GameObject.Find("RadioMast").transform.position - terrain.GetPosition();
            var data = terrain.terrainData;
            var size = data.size;
            var origin = terrain.GetPosition();
            var oldTypes = data.treePrototypes;
            var types = oldTypes.Where(type => type.prefab.name != Forest.LegacySaplingName).ToArray();
            var indices = oldTypes.Select(type => Array.IndexOf(types, type)).ToArray();
            var rock = Array.FindIndex(types, type => type.prefab.name == "Rock_Boulder");
            var spruce = Array.FindIndex(types, type => type.prefab.name == "Tree_DemoSpruce");
            var pine = Array.FindIndex(types, type => type.prefab.name == "Tree_Pine");
            var birch = Array.FindIndex(types, type => type.prefab.name == "Tree_Birch");
            var oak = Array.FindIndex(types, type => type.prefab.name == "Tree_Oak");
            var oldGrowth = Array.FindIndex(types, type => type.prefab.name == "Tree_OldGrowth");
            if (new[] { rock, spruce, pine, birch, oak, oldGrowth }.Any(i => i < 0))
                throw new InvalidOperationException("Mature tree or boulder prototypes are missing.");
            var bounds = types.Select(type => Forest.PrefabTreeBounds(type.prefab)).ToArray();
            var occupied = new Dictionary<Vector2Int, List<(Vector2 Position, float Spacing)>>();
            var clearingNames = new[] { "Tower approach", "South tower stairs", "Prototype-Tower-Room", "South watchtower" };
            var clearings = clearingNames.Select(GameObject.Find).Where(site => site).Select(site =>
                new Vector2(site.transform.position.x - origin.x, site.transform.position.z - origin.z)).ToArray();
            var rooms = clearingNames.Skip(2).Select(GameObject.Find).Where(site => site).ToArray();
            var towerRooms = rooms.Select(site =>
                new Vector2(site.transform.position.x - origin.x, site.transform.position.z - origin.z)).ToArray();
            var lookouts = new List<(Vector3 Eye, Vector2 Direction, float Pitch, float Range)>();
            void KeepView(Vector3 eye, Vector3 forward, float range)
            {
                var flat = new Vector2(forward.x, forward.z);
                if (flat.sqrMagnitude > .001f)
                    lookouts.Add((eye - origin, flat.normalized, forward.y / flat.magnitude, range));
            }
            for (var i = 0; i < rooms.Length; i++)
            {
                var mounts = rooms[i].GetComponentsInChildren<TowerBinocularMount>(true);
                foreach (var mount in mounts)
                    if (mount.View) KeepView(mount.View.position, mount.View.forward, 60f);
                var first = rooms[i].GetComponentInChildren<TowerBinocularMount>();
                if (rooms.Length == 2 && first && first.View)
                    KeepView(first.View.position, rooms[1 - i].transform.position + Vector3.up * 5.3f - first.View.position, 135f);
            }
            var cameraViews = ReserveCameraSightlines.CollectViews(terrain);
            var originals = data.treeInstances;
            var planted = new List<TreeInstance>();
            var shortest = float.PositiveInfinity;
            var tallest = 0f;

            Vector2Int Key(Vector2 point) =>
                new Vector2Int(Mathf.FloorToInt(point.x / MaximumSpacing), Mathf.FloorToInt(point.y / MaximumSpacing));

            void Occupy(Vector2 point, float spacing)
            {
                var key = Key(point);
                if (!occupied.TryGetValue(key, out var list))
                    occupied.Add(key, list = new List<(Vector2, float)>());
                list.Add((point, spacing));
            }

            bool TryPlant(Vector2 point, int kind, bool existing)
            {
                var u = point.x / size.x;
                var v = point.y / size.z;
                if (u <= 0f || u >= 1f || v <= 0f || v >= 1f) return false;
                if (water[(int)(v * water.GetLength(0)), (int)(u * water.GetLength(1))] ||
                    (point - new Vector2(mast.x, mast.z)).sqrMagnitude < 100f) return false;
                var maskWidth = Forest.PlantingMaskSide;
                var flagsAt = flags[(int)(v * maskWidth) * maskWidth + (int)(u * maskWidth)];
                var accepted = existing ? Forest.LowlandBiome : Forest.PlantingAllowed;
                if ((flagsAt & accepted) == 0 || !routeMask[(int)(v * routeMask.GetLength(0)), (int)(u * routeMask.GetLength(1))])
                    return false;
                foreach (var clearing in clearings)
                    if ((point - clearing).sqrMagnitude < 15f * 15f) return false;
                foreach (var room in towerRooms)
                {
                    var offset = point - room;
                    if (Mathf.Abs(offset.x) <= 34f && Mathf.Abs(offset.y) <= 34f &&
                        Mathf.Abs(offset.x - offset.y) < 10f && Mathf.Abs(offset.x + offset.y) < 61f)
                        return false;
                }
                var elevation = data.GetInterpolatedHeight(u, v);
                if (elevation > Forest.TreeLineHeight || data.GetSteepness(u, v) > Forest.TreeSlopeLimit) return false;

                var random = StableVariation(point);
                var height = Mathf.Lerp(17f, kind == oldGrowth ? 29f : kind == birch ? 23f : 27f, random);
                var widthRatio = Mathf.PerlinNoise(point.x * .133f + 6.1f, point.y * .139f + 13.6f);
                var heightScale = height / bounds[kind].size.y;
                var widthScale = Mathf.Clamp(heightScale * Mathf.Lerp(.88f, 1.16f, widthRatio), 1.19f, 2.2f);
                var crownRadius = Mathf.Max(bounds[kind].size.x, bounds[kind].size.z) * widthScale * .5f + 1.8f;
                foreach (var view in lookouts)
                {
                    var offset = point - new Vector2(view.Eye.x, view.Eye.z);
                    var along = Vector2.Dot(offset, view.Direction);
                    if (along < -crownRadius || along > view.Range) continue;
                    var across = Mathf.Abs(offset.x * view.Direction.y - offset.y * view.Direction.x);
                    var eyeHeight = view.Eye.y + view.Pitch * along;
                    if (across <= crownRadius + 2.5f + Mathf.Max(0f, along) * .15f &&
                        elevation + height >= eyeHeight - 3f) return false;
                }

                var spacing = Mathf.Clamp(bounds[kind].size.x * widthScale * .65f, Forest.MinimumTrunkSpacing, MaximumSpacing);
                var key = Key(point);
                for (var z = -1; z <= 1; z++)
                for (var x = -1; x <= 1; x++)
                {
                    if (!occupied.TryGetValue(key + new Vector2Int(x, z), out var neighbors)) continue;
                    foreach (var neighbor in neighbors)
                    {
                        var clearance = Mathf.Max(spacing, neighbor.Spacing);
                        if ((point - neighbor.Position).sqrMagnitude < clearance * clearance) return false;
                    }
                }

                // The mesh's actual lowest root point is embedded below the sampled terrain.
                var embed = Mathf.Lerp(.31f, .56f, widthRatio);
                var root = elevation - bounds[kind].min.y * heightScale - embed;
                var envelope = ReserveCameraSightlines.TreeEnvelope(origin + new Vector3(point.x, root, point.y),
                    bounds[kind], widthScale, heightScale);
                foreach (var cameraView in cameraViews)
                    if (cameraView.Blocks(envelope)) return false;
                planted.Add(new TreeInstance {
                    position = new Vector3(u, root / size.y, v),
                    widthScale = widthScale,
                    heightScale = heightScale,
                    rotation = StableVariation(new Vector2(point.y + 29f, point.x - 13f)) * 2f * Mathf.PI,
                    prototypeIndex = kind,
                    color = Color.white,
                    lightmapColor = Color.white
                });
                Occupy(point, spacing);
                shortest = Mathf.Min(shortest, height - embed);
                tallest = Mathf.Max(tallest, height - embed);
                return true;
            }

            foreach (var tree in originals)
            {
                if (indices[tree.prototypeIndex] != rock) continue;
                var boulder = tree;
                boulder.prototypeIndex = rock;
                planted.Add(boulder);
                Occupy(new Vector2(tree.position.x * size.x, tree.position.z * size.z), Forest.MinimumTrunkSpacing);
            }
            var rocks = planted.Count;
            foreach (var tree in originals)
            {
                var kind = indices[tree.prototypeIndex];
                if (kind < 0 || kind == rock) continue;
                TryPlant(new Vector2(tree.position.x * size.x, tree.position.z * size.z), kind, existing: true);
            }

            const float lattice = 5.1f;
            // Two offset passes fill remaining clear gaps while the spacing hash keeps trunks distinct.
            for (var pass = 0; pass < 2; pass++)
            for (var z = 0; (z + 1) * lattice < size.z; z++)
            for (var x = 0; (x + 1) * lattice < size.x; x++)
            {
                var center = new Vector2((x + (pass == 0 ? .37f : .78f)) * lattice,
                    (z + (pass == 0 ? .37f : .78f)) * lattice);
                var variation = StableVariation(center);
                var point = center + new Vector2(variation - .5f, StableVariation(new Vector2(center.y, -center.x)) - .5f) * 2.2f;
                var patch = Mathf.PerlinNoise(point.x * .011f + 19.4f, point.y * .01f + 14.3f);
                var kind = variation < .14f ? oldGrowth : patch > .57f ? (variation < .5f ? oak : birch) :
                    variation < .51f ? spruce : pine;
                TryPlant(point, kind, existing: false);
            }

            if (types.Length != oldTypes.Length)
            {
                // Unity remaps every existing instance on prototype removal. Clear the
                // replaced population first since the new indices were already computed above.
                data.SetTreeInstances(Array.Empty<TreeInstance>(), false);
                data.treePrototypes = types;
            }
            data.SetTreeInstances(planted.ToArray(), false);
            data.RefreshPrototypes();
            terrain.Flush();
            EditorUtility.SetDirty(data);
            Debug.Log($"RESERVE ADULT BAKE: {planted.Count - rocks} adult trees, {shortest:F2}–{tallest:F2} m above ground, " +
                $"minimum trunk spacing {Forest.MinimumTrunkSpacing:F1} m; grass detail range {terrain.detailObjectDistance:F0} m at {terrain.detailObjectDensity:P0}.");
        }

        private static float StableVariation(Vector2 point)
        {
            unchecked
            {
                var hash = (uint)Mathf.RoundToInt(point.x * 64f) * 0x9e3779b9u ^
                    (uint)Mathf.RoundToInt(point.y * 64f) * 0x85ebca6bu;
                hash = (hash ^ (hash >> 16)) * 0x7feb352du;
                hash = (hash ^ (hash >> 15)) * 0x846ca68bu;
                return ((hash ^ (hash >> 16)) >> 8) / 16777215f;
            }
        }
    }
}
