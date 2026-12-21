using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    // Run after the active view and CCTV pose have been selected for this frame.
    [DefaultExecutionOrder(500)]
    public sealed partial class ReserveForestRenderer : MonoBehaviour
    {
        [SerializeField] private Terrain terrain;
        [SerializeField] private Camera playerView;
        [SerializeField] private Camera securityView;
        [SerializeField] private Mesh distantTree;
        [SerializeField] private Material distantMaterial;
        [SerializeField] private Mesh distantBroadleaf;
        [SerializeField] private MeshFilter backdrop;
        [SerializeField, Min(0)] private int sceneRendererIndex = 1;
        [SerializeField] private Mesh skylineMesh;
        [SerializeField] private Material skylineMaterial;
        private Batch skyline;
        private const float CellSize = 24f;
        private const float TrunkCellSize = 4f;
        private const float MaximumTrunkRadius = 1.05f;
        private const float NearDistance = 28f;
        private const float MediumDistance = 74f;
        private const float FarDistance = 1750f;
        private const float BinocularNearDistance = 55f;
        private const float BinocularMediumDistance = 158f;
        private const float BinocularFarDistance = 2450f;
        private const int BatchSize = 511;
        private const float MinLodScale = .78f;
        private const float MaxLodScale = 1.22f;
        private const int CellsPerLeaf = 6;
        private const int SecurityCacheEntries = 52; // 22 thumbnails, HD views and panorama slices
        private const int SecurityCacheMatrices = 49152;
        private const int OcclusionPatchSamples = 32;
        private const float OcclusionMinDistance = 220f;
        private float[,] occlusionFloor;
        private Vector3 occlusionOrigin;
        private Vector2 occlusionPatchSize;
        private static readonly ProfilerMarker CullAndSubmit = new("Reserve Woodland.CullAndSubmit");

        private enum FrustumStatus : byte { Outside, Intersect, Inside }

        private struct FastFrustum
        {
            private Vector3 n0, n1, n2, n3, n4, n5;
            private Vector3 a0, a1, a2, a3, a4, a5;
            private float d0, d1, d2, d3, d4, d5;

            public void Update(Plane[] planes)
            {
                Set(planes[0], out n0, out a0, out d0);
                Set(planes[1], out n1, out a1, out d1);
                Set(planes[2], out n2, out a2, out d2);
                Set(planes[3], out n3, out a3, out d3);
                Set(planes[4], out n4, out a4, out d4);
                Set(planes[5], out n5, out a5, out d5);
            }

            private static void Set(in Plane p, out Vector3 n, out Vector3 a, out float d)
            {
                n = p.normal;
                a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                d = p.distance;
            }

            public readonly FrustumStatus Classify(in Bounds b)
            {
                var c = b.center;
                var e = b.extents;
                bool allInside = true;

                float dist = n0.x * c.x + n0.y * c.y + n0.z * c.z + d0;
                float rad = a0.x * e.x + a0.y * e.y + a0.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                dist = n1.x * c.x + n1.y * c.y + n1.z * c.z + d1;
                rad = a1.x * e.x + a1.y * e.y + a1.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                dist = n2.x * c.x + n2.y * c.y + n2.z * c.z + d2;
                rad = a2.x * e.x + a2.y * e.y + a2.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                dist = n3.x * c.x + n3.y * c.y + n3.z * c.z + d3;
                rad = a3.x * e.x + a3.y * e.y + a3.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                dist = n4.x * c.x + n4.y * c.y + n4.z * c.z + d4;
                rad = a4.x * e.x + a4.y * e.y + a4.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                dist = n5.x * c.x + n5.y * c.y + n5.z * c.z + d5;
                rad = a5.x * e.x + a5.y * e.y + a5.z * e.z;
                if (dist + rad < 0f) return FrustumStatus.Outside;
                if (dist - rad < 0f) allInside = false;

                return allInside ? FrustumStatus.Inside : FrustumStatus.Intersect;
            }

            public readonly bool Intersects(in Bounds b)
            {
                var c = b.center;
                var e = b.extents;
                if (n0.x * c.x + n0.y * c.y + n0.z * c.z + d0 + a0.x * e.x + a0.y * e.y + a0.z * e.z < 0f) return false;
                if (n1.x * c.x + n1.y * c.y + n1.z * c.z + d1 + a1.x * e.x + a1.y * e.y + a1.z * e.z < 0f) return false;
                if (n2.x * c.x + n2.y * c.y + n2.z * c.z + d2 + a2.x * e.x + a2.y * e.y + a2.z * e.z < 0f) return false;
                if (n3.x * c.x + n3.y * c.y + n3.z * c.z + d3 + a3.x * e.x + a3.y * e.y + a3.z * e.z < 0f) return false;
                if (n4.x * c.x + n4.y * c.y + n4.z * c.z + d4 + a4.x * e.x + a4.y * e.y + a4.z * e.z < 0f) return false;
                if (n5.x * c.x + n5.y * c.y + n5.z * c.z + d5 + a5.x * e.x + a5.y * e.y + a5.z * e.z < 0f) return false;
                return true;
            }
        }

        private sealed class Cell
        {
            public Bounds Bounds;
            public SpeciesGroup[] Groups;
            public Matrix4x4[] Horizon, Skyline;
        }

        // Keep only occupied species. Cells beyond the terrain share an empty array.
        private readonly struct SpeciesGroup
        {
            public readonly int Kind;
            public readonly TreeDraw[] Trees;
            public readonly Matrix4x4[] Medium, Far;

            public SpeciesGroup(int kind, List<TreeDraw> trees, List<Matrix4x4> medium, List<Matrix4x4> far)
            {
                Kind = kind;
                Trees = trees.ToArray();
                Medium = medium?.ToArray() ?? System.Array.Empty<Matrix4x4>();
                Far = far?.ToArray() ?? System.Array.Empty<Matrix4x4>();
            }
        }

        private readonly struct TreeDraw
        {
            public readonly Matrix4x4 High;
            public readonly Bounds Bounds;
            public readonly float LodScaleSquared;
            public readonly int MediumIndex, FarIndex;

            public TreeDraw(Matrix4x4 high, Bounds bounds, float lodScale,
                int mediumIndex, int farIndex)
            {
                High = high;
                Bounds = bounds;
                LodScaleSquared = lodScale * lodScale;
                MediumIndex = mediumIndex;
                FarIndex = farIndex;
            }
        }

        private readonly struct CullNode
        {
            public readonly Bounds Bounds;
            public readonly int Start, Count, Left, Right;

            public CullNode(Bounds bounds, int start, int count, int left = -1, int right = -1)
            {
                Bounds = bounds;
                Start = start;
                Count = count;
                Left = left;
                Right = right;
            }
        }

        private readonly struct ForestView
        {
            public readonly Camera Camera;
            public readonly Vector3 Eye;
            public readonly float SkylineSquared, NearSquared, MediumSquared, LimitSquared, ShadowSquared;
            public readonly bool IsPlayer;

            public ForestView(Camera camera, float near, float medium, float limit, float shadowDistance, bool isPlayer)
            {
                Camera = camera;
                Eye = camera.transform.position;
                // Keep the detailed silhouette in narrow binocular views.
                // Outside the canopy blend, use the single instanced skyline stream.
                float range = 348f * Mathf.Max(1f, 55f / camera.fieldOfView);
                SkylineSquared = range * range;
                NearSquared = near * near;
                MediumSquared = medium * medium;
                LimitSquared = limit * limit;
                ShadowSquared = shadowDistance * shadowDistance;
                IsPlayer = isPlayer;
            }
        }

        private sealed class Batch
        {
            public readonly Matrix4x4[] Matrices = new Matrix4x4[BatchSize];
            public Mesh Mesh;
            public Material[] Materials;
            public Bounds Bounds;
            public Bounds MeshBounds;
            public long TriangleCount;
            public int Count;
            public bool CastsShadows;
        }

        private readonly struct CachedDraw
        {
            public readonly Batch Batch;
            public readonly Bounds Bounds;
            public readonly Matrix4x4[] Instances;

            public CachedDraw(Batch batch)
            {
                Batch = batch;
                Bounds = batch.Bounds;
                Instances = new Matrix4x4[batch.Count];
                System.Array.Copy(batch.Matrices, Instances, batch.Count);
            }
        }

        private sealed class CachedSecurityView
        {
            public Matrix4x4 CullingMatrix;
            public float ShadowDistance;
            public Vector3 LodDistances;
            public List<CachedDraw> Draws;
            public int MatrixCount;
        }

        // CCTV reuses fixed views. Matrices are capped independently of the number of camera poses.
        private readonly List<CachedSecurityView> securityCache = new(SecurityCacheEntries);
        private CachedSecurityView recordingSecurityView;
        private Matrix4x4 previousHdProjection;
        private int cachedSecurityMatrices;
        private int securityCacheHits, securityCacheMisses;
        private bool measureSecurityForest, bypassSecurityCache;
        private int measuredSecurityViews;
        private long securityForestTicks;

        private readonly Plane[] frustum = new Plane[6];
        private FastFrustum fastFrustum;
        private readonly Dictionary<Vector2Int, List<(Vector2 Center, float Radius)>> trunks = new();
        private Cell[] cells;
        private CullNode[] cullTree;
        private Batch[] batches;
        private Batch[] highNoShadowBatches;
        private int stoneIndex;
        private int firstMedium;
        private int firstFar;
        private int horizonBatch;
        private float legacyTreeDistance;
        private bool ownsTerrainRendering;

        public int SubmittedBatches { get; private set; }
        public long SubmittedTriangles { get; private set; }
        public int VisibleHighDetailInstances { get; private set; }
        public int OffscreenHighDetailInstances { get; private set; }
        public int TestedForestCells { get; private set; }
        public int ForestCellCount => cells?.Length ?? 0;

        private static Vector2Int TrunkCell(float x, float z) =>
            new Vector2Int(Mathf.FloorToInt(x / TrunkCellSize), Mathf.FloorToInt(z / TrunkCellSize));

        internal bool TrunkBlocks(Vector3 point, float clearance)
        {
            var minimum = TrunkCell(point.x - clearance - MaximumTrunkRadius, point.z - clearance - MaximumTrunkRadius);
            var maximum = TrunkCell(point.x + clearance + MaximumTrunkRadius, point.z + clearance + MaximumTrunkRadius);
            var position = new Vector2(point.x, point.z);
            for (int x = minimum.x; x <= maximum.x; x++)
            for (int z = minimum.y; z <= maximum.y; z++)
            {
                if (!trunks.TryGetValue(new Vector2Int(x, z), out var nearby)) continue;
                foreach (var trunk in nearby)
                {
                    var radius = trunk.Radius + clearance;
                    if ((position - trunk.Center).sqrMagnitude < radius * radius) return true;
                }
            }
            return false;
        }

        private IEnumerator Start()
        {
            var arguments = System.Environment.GetCommandLineArgs();
            var renderScale = System.Array.IndexOf(arguments, "-forest-render-scale");
            if (renderScale >= 0 && renderScale + 1 < arguments.Length &&
                int.TryParse(arguments[renderScale + 1], out var percent) && percent is >= 50 and <= 125 &&
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale = percent / 100f;
                if (playerView.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData))
                    cameraData.renderShadows = percent >= 125;
            }
            if (!Application.isEditor && ownsTerrainRendering && arguments.Contains("-forest-warmup") &&
                !arguments.Contains("-forest-no-warmup"))
            {
                yield return null; // Let URP initialize the renderer before explicit render requests.
                WarmupForest();
            }

            var grovePreview = System.Array.IndexOf(arguments, "-tower-grove-preview");
            if (grovePreview >= 0 && grovePreview + 1 < arguments.Length)
            {
                yield return ReviewGroves(arguments[grovePreview + 1]);
                yield break;
            }
            var workstation = System.Array.IndexOf(arguments, "-workstation-benchmark");
            if (workstation >= 0 && workstation + 1 < arguments.Length)
            {
                yield return WorkstationBenchmark(arguments[workstation + 1], !arguments.Contains("-forest-use-display-sync"),
                    arguments.Contains("-workstation-fog"));
                yield break;
            }
            var northDockReview = System.Array.IndexOf(arguments, "-north-dock-review");
            if (northDockReview >= 0 && northDockReview + 1 < arguments.Length)
            {
                yield return ReviewNorthDock(arguments[northDockReview + 1]);
                yield break;
            }
            if (!arguments.Contains("-forest-benchmark")) yield break;
            if (!arguments.Contains("-forest-use-display-sync"))
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            GameObject.Find("Start Shift-Button")?.GetComponent<Button>()?.onClick.Invoke();
            var dockPreview = System.Array.IndexOf(arguments, "-dock-preview");
            if (dockPreview >= 0 && dockPreview + 1 < arguments.Length)
            {
                GameObject.Find("CCTV-Button").GetComponent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.65f);
                ScreenCapture.CaptureScreenshot(arguments[dockPreview + 1]);
                yield return new WaitForSecondsRealtime(.5f);
                FindAnyObjectByType<SurveillanceMonitor>().Close();
            }
            var forestPreview = System.Array.IndexOf(arguments, "-forest-preview");
            var forestPreviewPrefix = forestPreview >= 0 && forestPreview + 1 < arguments.Length ? arguments[forestPreview + 1] : null;
            var player = FindAnyObjectByType<TowerPlayerController>();
            player.TryUseDesk();
            yield return Benchmark("desk");
            player.BeginWalking();
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            var approach = GameObject.Find("Tower approach").transform.position;
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            var mature = data.treeInstances.Where(tree => tree.heightScale > .35f)
                .Select(tree => origin + Vector3.Scale(tree.position, data.size))
                .Where(tree => (new Vector2(tree.x - approach.x, tree.z - approach.z)).sqrMagnitude < 35f * 35f).ToArray();
            var position = Enumerable.Range(0, 16).Select(index => approach + Quaternion.Euler(0,index*22.5f,0) * Vector3.forward * 23f)
                .OrderByDescending(candidate => mature.Select(tree =>
                    (new Vector2(tree.x-candidate.x, tree.z-candidate.z)).sqrMagnitude).DefaultIfEmpty(0f).Min()).First();
            position.y = terrain.GetPosition().y + terrain.SampleHeight(position) + .15f;
            player.transform.position = position;
            motor.enabled = true;
            yield return Benchmark("woodland");
            var screenshot = System.Array.IndexOf(arguments, "-forest-screenshot");
            if (screenshot >= 0 && screenshot + 1 < arguments.Length)
            {
                ScreenCapture.CaptureScreenshot(arguments[screenshot + 1]);
                yield return new WaitForSecondsRealtime(.5f);
            }
            if (arguments.Contains("-forest-turns"))
            {
                player.enabled = false;
                var forward = playerView.transform.rotation;
                yield return Benchmark("180-degree turns", frame =>
                    playerView.transform.rotation = (frame & 1) == 0
                        ? Quaternion.Euler(0f, 180f, 0f) * forward : forward);
                // Fast look-around: a full circle every 90 frames with pitch wobble, then snap turns at odd angles.
                yield return Benchmark("360-degree sweeps", frame =>
                    playerView.transform.rotation = Quaternion.Euler(Mathf.Sin(frame * .07f) * 18f, frame * 4f, 0f) * forward);
                yield return Benchmark("random snap turns", frame =>
                    playerView.transform.rotation = Quaternion.Euler(0f, (frame * 137.5f) % 360f, 0f) * forward);
                playerView.transform.rotation = forward;
                player.enabled = true;
            }
            var towerViews = System.Array.IndexOf(arguments, "-forest-tower-views");
            if (towerViews >= 0 && towerViews + 1 < arguments.Length)
            {
                player.enabled = false;
                var north = GameObject.Find("Prototype-Tower-Room").transform;
                var south = GameObject.Find("South watchtower").transform;
                yield return CaptureLookout(north, south, arguments[towerViews + 1] + "-north.png");
                yield return CaptureLookout(south, north, arguments[towerViews + 1] + "-south.png");
            }
            if (forestPreviewPrefix != null)
            {
                player.enabled = false;
                yield return CaptureForestGround(forestPreviewPrefix);
                yield return CaptureForestLookouts(forestPreviewPrefix);
            }
            if (forestPreviewPrefix != null)
            {
                player.enabled = true;
                yield return CaptureForestCctv(forestPreviewPrefix);
            }
            var wildlifePreview = System.Array.IndexOf(arguments, "-reserve-wildlife-preview");
            if (wildlifePreview >= 0 && wildlifePreview + 1 < arguments.Length)
            {
                player.enabled = false;
                var prefix = arguments[wildlifePreview + 1];
                var species = new[] { "Red fox · 1", "Gray wolf · 2", "Brown bear · 3", "Red squirrel · 4" };
                foreach (var name in species)
                {
                    var animal = GameObject.Find(name).transform;
                    var offset = Quaternion.Euler(0, 48f, 0) * animal.forward;
                    float range = name.StartsWith("Red squirrel", System.StringComparison.Ordinal) ? 1.5f : 4.5f;
                    var eye = animal.position + offset * range + Vector3.up * (range * .34f);
                    yield return CaptureRoadside(eye, animal.position + Vector3.up * (range * .12f), 35f, prefix + "-" + name + ".png");
                }
                var towers = new[] { "Prototype-Tower-Room", "South watchtower" };
                for (int i = 0; i < towers.Length; i++)
                {
                    var mount = GameObject.Find(towers[i]).GetComponentInChildren<TowerBinocularMount>().View;
                    var watcher = GameObject.Find($"Watcher {i + 1}").transform;
                    yield return CaptureRoadside(mount.position, watcher.position + Vector3.up * 1.6f,
                        11f, prefix + $"-lookout-{i + 1}.png");
                    yield return Benchmark($"watcher lookout {i + 1}");
                    var dayNight = FindAnyObjectByType<ReserveDayNight>();
                    dayNight.SetNight(true);
                    yield return CaptureRoadside(mount.position, watcher.position + Vector3.up * 1.6f,
                        8f, prefix + $"-lookout-night-{i + 1}.png");
                    dayNight.SetNight(false);
                }
            }
            var lightingReview = System.Array.IndexOf(arguments, "-reserve-lighting-review");
            if (lightingReview >= 0 && lightingReview + 1 < arguments.Length)
            {
                player.enabled = false;
                var prefix = arguments[lightingReview + 1];
                var lighting = FindAnyObjectByType<ReserveDayNight>();
                var tower = GameObject.Find("Prototype-Tower-Room").transform;
                var camp = GameObject.Find("Camp_ForestLakeCamp").transform;
                foreach (var night in new[] { false, true })
                {
                    lighting.SetNight(night);
                    var phase = night ? "night" : "day";
                    yield return CaptureRoadside(tower.TransformPoint(new Vector3(12,-2,12)),
                        tower.position, 58f, prefix + "-tower-" + phase + ".png");
                    var fire = camp.Find("Campfire");
                    var eye = fire.position + new Vector3(-7,3,-9);
                    eye.y = terrain.GetPosition().y + terrain.SampleHeight(eye) + 3f;
                    yield return CaptureRoadside(eye, fire.position + Vector3.up, 55f,
                        prefix + "-camp-" + phase + ".png");
                }
            }
            var modelPreview = System.Array.IndexOf(arguments, "-built-environment-preview");
            if (modelPreview >= 0 && modelPreview + 1 < arguments.Length)
            {
                player.enabled = false;
                FindAnyObjectByType<ReserveDayNight>()?.SetNight(false);
                var prefix = arguments[modelPreview + 1];
                var camp = GameObject.Find("Camp_ForestLakeCamp").transform;
                var engine = GameObject.Find("Engine 01 emerging from open bay").transform;
                var lookout = GameObject.Find("Prototype-Tower-Room").transform;
                var models = new[]
                {
                    ("car", camp.Find("Parking/Car"), new Vector3(4,2,5), .85f, 46f),
                    ("engine", engine, new Vector3(6,3,8), 1.65f, 54f),
                    ("tent", camp.Find("Tent"), new Vector3(3,1.45f,4), .75f, 50f),
                    ("supply", camp.Find("Field supply station"), new Vector3(-1.3f,1.05f,-1.8f), .29f, 47f),
                    ("motel", GameObject.Find("Room 101 courtyard entrance").transform,
                        new Vector3(.7f,1.66f,5.7f), 1.3f, 56f),
                    ("hearth", camp.Find("Campfire"), new Vector3(1.8f,1.4f,2.2f), .24f, 45f),
                    ("tower", lookout, new Vector3(12,-2,12), 0f, 58f),
                    ("building", GameObject.Find("Convenience store").transform, new Vector3(19,9,24), 3.1f, 55f),
                };
                foreach (var (name, model, offset, height, field) in models)
                    yield return CaptureRoadside(model.TransformPoint(offset), model.position + Vector3.up * height,
                        field, prefix + "-" + name + ".png");
                var bridge = GameObject.Find("Footbridge_3").transform;
                yield return CaptureRoadside(bridge.TransformPoint(new Vector3(0,1.6f,-7)),
                    bridge.TransformPoint(new Vector3(0,.35f,4)), 54f, prefix + "-bridge.png");
            }
            var roadsidePreview = System.Array.IndexOf(arguments, "-roadside-preview");
            if (roadsidePreview >= 0 && roadsidePreview + 1 < arguments.Length)
            {
                player.enabled = false;
                var lookout = GameObject.Find("Prototype-Tower-Room").transform
                    .Find("Perimeter binoculars/South binoculars").GetComponent<TowerBinocularMount>().View;
                var roadside = GameObject.Find("American roadside corridor").transform;
                var prefix = arguments[roadsidePreview + 1];
                var focus = (roadside.GetChild(0).position + roadside.GetChild(2).position) * .5f;
                yield return CaptureRoadside(lookout.position, focus + new Vector3(0, 4f, -33f), 24f, prefix + "-overview.png");
                for (var i = 0; i < roadside.childCount; i++)
                {
                    focus = roadside.GetChild(i).position + new Vector3(0, i == 0 ? 7f : 3f, -33f);
                    yield return CaptureRoadside(lookout.position, focus, 6.2f, prefix + "-" + (i + 1) + ".png");
                }
            }
            var artViews = System.Array.IndexOf(arguments, "-forest-art-views");
            if (artViews >= 0 && artViews + 1 < arguments.Length)
            {
                player.enabled = false;
                var prefix = arguments[artViews + 1];
                yield return CaptureForestSite("CentralHub", "hub", new Vector3(16, 0, -26), prefix);
                yield return CaptureForestSite("Camp_CedarCamp", "cedar", new Vector3(8, 0, -13), prefix);
                yield return CaptureForestSite("Camp_ForestLakeCamp", "forest-lake-camp", new Vector3(-7, 0, -10), prefix);
                yield return CaptureForestSite("Footbridge_3", "bridge", new Vector3(-8, 0, -14), prefix);
                yield return CaptureForestSite("Lake_ForestLake", "lake", new Vector3(110, 0, 20), prefix);
                var dayNight = FindAnyObjectByType<ReserveDayNight>();
                if (dayNight)
                {
                    dayNight.SetNight(true);
                    yield return CaptureForestSite("Camp_CedarCamp", "cedar-night", new Vector3(11, 0, -23), prefix);
                    dayNight.SetNight(false);
                }
            }
            var valleyPreview = System.Array.IndexOf(arguments, "-reserve-valley-preview");
            if (valleyPreview >= 0 && valleyPreview + 1 < arguments.Length)
            {
                player.enabled = false;
                var prefix = arguments[valleyPreview + 1];
                var river = GameObject.Find("River_North").GetComponent<MeshFilter>();
                var points = river.sharedMesh.vertices;
                for (int i = 0; i < 2; i++)
                {
                    var target = river.transform.TransformPoint(points[(i == 0 ? 18 : 152) * 6]);
                    var eye = target + new Vector3(-70f, 0, 62f);
                    eye.y = terrain.GetPosition().y + terrain.SampleHeight(eye) + 49f;
                    yield return CaptureRoadside(eye, target, 54f, prefix + $"-river-{i + 1}.png");
                    yield return Benchmark($"river valley {i + 1}");
                }
            }
            var cinematicPreview = System.Array.IndexOf(arguments, "-reserve-cinematic-preview");
            if (cinematicPreview >= 0 && cinematicPreview + 1 < arguments.Length)
            {
                player.enabled = false;
                yield return CaptureCinematicReserve(arguments[cinematicPreview + 1]);
            }
            Application.Quit();
        }

        private IEnumerator ReviewNorthDock(string prefix)
        {
            var console = FindAnyObjectByType<OperationsConsole>();
            var player = FindAnyObjectByType<TowerPlayerController>();
            var dayNight = FindAnyObjectByType<ReserveDayNight>();
            var dock = GameObject.Find("North Dock").transform;
            console.CaptureStartShift();
            yield return new WaitForSecondsRealtime(.5f);
            var monitor = console.CaptureSecurityScreen();
            monitor.PreviewChannel(0);
            yield return new WaitForSecondsRealtime(2.1f);
            ScreenCapture.CaptureScreenshot(prefix + "-cctv-night.png");
            yield return new WaitForEndOfFrame();
            yield return null;

            monitor.Close();
            player.BeginWalking();
            if (player.IsThirdPerson) player.TogglePerspective();
            player.IsInterfaceOpen = true; // Scripted walk takes input through the same controller as gameplay.
            var motor = player.GetComponent<CharacterController>();
            var start = GroundPoint(dock.TransformPoint(new Vector3(0f, 0f, -17f)), .06f);
            motor.enabled = false;
            player.transform.SetPositionAndRotation(start, dock.rotation);
            motor.enabled = true;
            Physics.SyncTransforms();
            var walked = false;
            var deck = dock.Find("Deck").GetComponent<Collider>();
            for (var step = 0; step < 720; step++)
            {
                player.Move(Vector2.up, 1f / 60f);
                if (dock.InverseTransformPoint(player.transform.position).z >= 4f && motor.isGrounded)
                {
                    var down = new Ray(player.transform.position + Vector3.up * .15f, Vector3.down);
                    walked = deck.Raycast(down, out var contact, .5f) && contact.normal.y > .9f;
                    break;
                }
                var eye = player.transform.position + Vector3.up * 1.7f;
                playerView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(dock.forward - Vector3.up * .12f));
                yield return null;
            }

            var end = dock.InverseTransformPoint(player.transform.position);
            Debug.Log($"NORTH DOCK WALK: {(walked ? "PASS" : "FAIL")}; dock-local endpoint {end:F2}.");
            if (!walked)
            {
                Application.Quit(1);
                yield break;
            }
            var walkingEye = player.transform.position + Vector3.up * 1.7f;
            playerView.transform.SetPositionAndRotation(walkingEye,
                Quaternion.LookRotation(dock.TransformPoint(new Vector3(3.95f, -.3f, 8f)) - walkingEye));
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-walk-night.png");
            yield return new WaitForEndOfFrame();
            dayNight.SetNight(false);
            yield return new WaitForSecondsRealtime(.45f);
            ScreenCapture.CaptureScreenshot(prefix + "-walk-day.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            Application.Quit();
        }

        private IEnumerator CaptureCinematicReserve(string prefix)
        {
            // These fixed cameras make it possible to compare the same water and lighting across builds.
            var overlay = GameObject.Find("Operations UI");
            if (overlay) overlay.GetComponent<Canvas>().enabled = false;
            var console = FindAnyObjectByType<OperationsConsole>();
            if (console) console.enabled = false;
            var focusObject = GameObject.Find("Reserve cinematic focus");
            var focus = focusObject ? focusObject.GetComponent<Volume>() : null;
            if (focus) focus.weight = 1f;
            var river = GameObject.Find("River_North").GetComponent<MeshFilter>();
            var points = river.sharedMesh.vertices;
            foreach (int row in new[] { 62, 152 })
            {
                int start = row * 6;
                var left = river.transform.TransformPoint(points[start]);
                var right = river.transform.TransformPoint(points[start + 1]);
                var downstream = river.transform.TransformPoint(points[start + 6 * 7]);
                var bank = right - left;
                bank.y = 0;
                var eye = left - bank.normalized * 2.4f;
                eye.y = terrain.GetPosition().y + terrain.SampleHeight(eye) + 2.15f;
                yield return CaptureRoadside(eye, Vector3.Lerp((left + right) * .5f, downstream, .72f),
                    58f, prefix + $"-river-{row}.png");
                yield return Benchmark($"cinematic river {row}");
            }
            if (focus) focus.weight = 0f;
        }

        // Story 005 (forest pass): capture points for checking materials, scale and light.
        // Usage: -forest-benchmark -forest-preview <path-prefix>  (write PNGs as <prefix>-cctv-N, -ground-*, -lookout-*).
        private IEnumerator CaptureForestCctv(string prefix)
        {
            // Sit at tower A's desk and focus the right monitor, as a player does, so PreviewChannel shows the feed.
            var console = FindAnyObjectByType<OperationsConsole>();
            var monitor = FindAnyObjectByType<SurveillanceMonitor>();
            var player = FindAnyObjectByType<TowerPlayerController>();
            var north = GameObject.Find("Prototype-Tower-Room");
            if (!console || !monitor || !player || !north) yield break;
            player.MoveToTower(north.transform, keepWalking: true);
            console.CaptureSeat(true);
            monitor.OpenTowerScreen();
            yield return new WaitForSecondsRealtime(.8f);
            if (monitor.PanoramaReady)
                ScreenCapture.CaptureScreenshot($"{prefix}-tower-panorama-1.png");
            monitor.SelectTowerHalf(1);
            yield return new WaitForSecondsRealtime(.8f);
            if (monitor.PanoramaReady)
                ScreenCapture.CaptureScreenshot($"{prefix}-tower-panorama-2.png");
            console.CaptureChooser(false);
            console.CaptureSeat(true);
            yield return new WaitForSecondsRealtime(.65f);
            if (!monitor.IsOpen)
            {
                Debug.LogError("CCTV review could not open the monitor.");
                yield break;
            }
            for (var channel = 0; channel < monitor.ChannelCount; channel++)
            {
                monitor.PreviewChannel(channel);
                yield return new WaitForSecondsRealtime(.8f);
                ScreenCapture.CaptureScreenshot($"{prefix}-cctv-{channel + 1}.png");
                yield return new WaitForSecondsRealtime(.45f);
            }
            monitor.Close();
        }

        private Vector3 GroundPoint(Vector3 point, float height)
        {
            point.y = terrain.GetPosition().y + terrain.SampleHeight(point) + height;
            return point;
        }

        /// <summary>Eye-level (1.7 m) and low close-up shots around both tower approaches.</summary>
        private IEnumerator CaptureForestGround(string prefix)
        {
            var sites = new[] { ("n", "Tower approach"), ("s", "South tower stairs") };
            foreach (var (tag, objectName) in sites)
            {
                var center = GameObject.Find(objectName).transform.position;
                var shot = 0;
                foreach (var radius in new[] { 20f, 32f })
                foreach (var angle in new[] { 30f, 150f, 270f })
                {
                    var spot = center + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius;
                    var eye = GroundPoint(spot, 1.7f);
                    var look = GroundPoint(center + Quaternion.Euler(0, angle + 25f, 0) * Vector3.forward * (radius * .4f), 1.2f);
                    yield return CaptureRoadside(eye, look, 62f, $"{prefix}-ground-{tag}-{++shot}.png");
                }
                // Close-ups of the undergrowth: bushes, ferns, branches and leaf litter at knee height.
                foreach (var angle in new[] { 90f, 210f })
                {
                    var spot = center + Quaternion.Euler(0, angle, 0) * Vector3.forward * 24f;
                    var eye = GroundPoint(spot, .9f);
                    var look = GroundPoint(spot + Quaternion.Euler(0, angle + 180f, 0) * Vector3.forward * 4f, .2f);
                    yield return CaptureRoadside(eye, look, 50f, $"{prefix}-close-{tag}-{++shot}.png");
                }
            }
        }

        /// <summary>Window-height views from each tower: toward the other tower, to both sides and away; day plus one night shot.</summary>
        private IEnumerator CaptureForestLookouts(string prefix)
        {
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var south = GameObject.Find("South watchtower").transform;
            var dayNight = FindAnyObjectByType<ReserveDayNight>();
            var towers = new[] { ("north", north, south), ("south", south, north) };
            foreach (var (tag, from, to) in towers)
            {
                var heading = to.position - from.position;
                heading.y = 0;
                var eye = from.position + heading.normalized * 6.35f + Vector3.up * 1.72f;
                var yaw = 0;
                foreach (var turn in new[] { 0f, -60f, 60f, 180f })
                {
                    var direction = Quaternion.Euler(0, turn, 0) * heading.normalized;
                    yield return CaptureRoadside(eye, eye + direction * 60f - Vector3.up * 3f, 62f, $"{prefix}-lookout-{tag}-{++yaw}.png");
                }
                if (!dayNight) continue;
                dayNight.SetNight(true);
                yield return CaptureRoadside(eye, eye + heading.normalized * 60f - Vector3.up * 3f, 62f, $"{prefix}-lookout-{tag}-night.png");
                dayNight.SetNight(false);
            }
        }

        private IEnumerator CaptureForestSite(string objectName, string phase, Vector3 offset, string prefix)
        {
            var target = GameObject.Find(objectName).transform.position;
            if (objectName.StartsWith("Camp_", System.StringComparison.Ordinal))
                target.y = terrain.GetPosition().y + terrain.SampleHeight(target);
            var eye = target + offset;
            eye.y = terrain.GetPosition().y + terrain.SampleHeight(eye) + 1.9f;
            playerView.fieldOfView = 59;
            playerView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target + Vector3.up - eye));
            yield return Benchmark(phase);
            ScreenCapture.CaptureScreenshot(prefix + "-" + phase + ".png");
            yield return new WaitForSecondsRealtime(.45f);
        }

        private IEnumerator CaptureRoadside(Vector3 eye, Vector3 target, float field, string file)
        {
            playerView.fieldOfView = field;
            playerView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSecondsRealtime(.43f);
        }

        private IEnumerator CaptureLookout(Transform from, Transform to, string file)
        {
            var direction = to.position - from.position;
            direction.y = 0;
            var offset = direction * (6.35f / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.z)));
            var mount = from.GetComponentInChildren<TowerBinocularMount>();
            var eye = mount ? mount.View.position : from.position + offset + Vector3.up * 1.72f;
            playerView.fieldOfView = mount ? TowerPlayerController.LookoutFov : 56f;
            playerView.transform.SetPositionAndRotation(eye,
                Quaternion.LookRotation(to.position + Vector3.up * 2f - eye));
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot(file);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Benchmark(from.name == "Prototype-Tower-Room" ? "north binocular" : "south binocular");
        }

        // Story 005 AC: frame time measured from both towers and while switching CCTV, budget 16.67 ms (60 FPS).
        // Usage: -workstation-benchmark <path-prefix> [-forest-use-display-sync] [-workstation-fog]
        private const float WorkstationWarmup = 1f;
        private const float WorkstationSample = 5f;
        private const float WorkstationChannelInterval = .5f;
        private const float FrameBudgetMs = 1000f / 60f;

        private IEnumerator WorkstationBenchmark(string prefix, bool uncapped, bool captureFog)
        {
            if (uncapped)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            var report = new System.Text.StringBuilder();
            var renderScale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline ? pipeline.renderScale : 1f;
            yield return null;
            yield return new WaitForSecondsRealtime(.8f);
            report.AppendLine($"WORKSTATION BENCHMARK {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"screen {Screen.width}x{Screen.height}; qualityLevel {QualitySettings.GetQualityLevel()} ({QualitySettings.names[QualitySettings.GetQualityLevel()]}); " +
                $"vSync {QualitySettings.vSyncCount}; targetFrameRate {Application.targetFrameRate}; renderScale {renderScale:F2}; " +
                $"{SystemInfo.graphicsDeviceType}; {SystemInfo.graphicsDeviceName}; budget {FrameBudgetMs:F2} ms");
            var console = FindAnyObjectByType<OperationsConsole>();
            if (!console)
            {
                report.AppendLine("ERROR: OperationsConsole not found in the scene");
                System.IO.File.WriteAllText(prefix + "-workstation-benchmark.txt", report.ToString());
                Application.Quit();
                yield break;
            }
            console.CaptureStartShift();
            yield return new WaitForSecondsRealtime(.6f);
            if (System.Environment.GetCommandLineArgs().Contains("-review-balcony"))
            {
                var walker = FindAnyObjectByType<TowerPlayerController>();
                walker.BeginWalking();
                walker.IsInterfaceOpen = true;
                var room = GameObject.Find("Prototype-Tower-Room").transform;
                var motor = walker.GetComponent<CharacterController>();
                motor.enabled = false;
                walker.transform.SetPositionAndRotation(room.TransformPoint(3.1f,.06f,-3f),room.rotation * Quaternion.Euler(0,180,0));
                motor.enabled = true;
                var samples = new List<float>();
                var gpu = new List<float>();
                foreach (var phase in new[]{"room","exit","balcony"})
                {
                    float time = 0;
                    void Pose(float dt)
                    {
                        time += dt;
                        if (phase == "exit" && room.InverseTransformPoint(walker.transform.position).z > -6.15f)
                            walker.Move(Vector2.up, dt);
                        var yaw = phase == "room" ? -45 + 70*time : phase == "exit" ? 180 : 180 + 55*time;
                        var pitch = phase == "room" ? -16 : 9;
                        playerView.transform.SetPositionAndRotation(walker.transform.position + Vector3.up*1.68f,
                            room.rotation * Quaternion.Euler(pitch,yaw,0));
                    }
                    samples.Clear();
                    gpu.Clear();
                    yield return SampleFrames(samples,null,gpu,phase,report,5f,Pose);
                    report.AppendLine(FrameStats(phase,samples));
                    report.AppendLine(FrameStats(phase+" GPU",gpu));
                    report.AppendLine($"endpoint {room.InverseTransformPoint(walker.transform.position)}");
                    foreach (int angle in phase=="room" ? new[]{-45,20,100,215} : new[]{180,245})
                    {
                        playerView.transform.rotation = room.rotation * Quaternion.Euler(phase=="room" ? (angle==20?-42:-6) : 9,angle,0);
                        yield return new WaitForSecondsRealtime(.18f);
                        ScreenCapture.CaptureScreenshot($"{prefix}-{phase}{angle}.png");
                        yield return new WaitForSecondsRealtime(.2f);
                    }
                }
                foreach (var landmark in new[]{"Park Ranger SUV","Ambulance at adjacent bay","Three motel wings"})
                {
                    var site = GameObject.Find(landmark).transform;
                    bool lodge = landmark == "Three motel wings";
                    var eye = site.TransformPoint(lodge ? new Vector3(7,3,-24) : new Vector3(5,2.2f,4));
                    var focus = site.TransformPoint(lodge ? new Vector3(0,3,-37) : Vector3.up*1.15f);
                    playerView.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                    yield return new WaitForSecondsRealtime(.4f);
                    ScreenCapture.CaptureScreenshot(prefix + "-" + landmark.Replace(" ","") + ".png");
                    yield return new WaitForSecondsRealtime(.25f);
                }
                System.IO.File.WriteAllText(prefix+"-review.txt",report.ToString());
                Application.Quit();
                yield break;
            }


            // 1. Tower A dispatcher seat (the "choose" frame: desk pair and windows).
            if (console.CaptureChooser(false)) { yield return new WaitForSecondsRealtime(.55f); console.CaptureChooser(false); }
            var fog = ReserveFog.Active;
            captureFog &= fog != null;
            if (captureFog)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(prefix + "-fog-clear.png");
                fog.Toggle();
                var deadline = Time.realtimeSinceStartup + 20f;
                while (fog.Strength < 1f && Time.realtimeSinceStartup < deadline) yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(prefix + "-fog-tower-a.png");
                report.AppendLine($"reserve fog strength: {fog.Strength:F2}");
            }
            var frames = new List<float>();
            var hotspots = new System.Text.StringBuilder();
            yield return SampleFrames(frames, null, null, "tower-A-desk", hotspots);
            report.AppendLine(FrameStats("tower-A-desk", frames));

            // 3. Tower A with the CCTV screen open, cycling every channel (CCTV is tower A only).
            var surveillance = console.CaptureSecurityScreen();
            yield return new WaitForSecondsRealtime(.7f);
            for (var frame = 0; frame < 60 && !surveillance.PanoramaReady && surveillance.CamerasPowered; frame++)
                yield return null;
#if DEVELOPMENT_BUILD
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-review-wall") >= 0)
            {
                surveillance.PreviewChannel(0);
                surveillance.TryStepBack();
                yield return new WaitForSecondsRealtime(3f);
                ScreenCapture.CaptureScreenshot(prefix + "-wall.png");
                yield return new WaitForSecondsRealtime(.5f);
            }
#endif
            surveillance.ResetFrameCost();
            measuredSecurityViews = 0;
            securityForestTicks = 0;
            measureSecurityForest = true;
            frames.Clear();
            var switches = 0;
            var gpuFrames = new List<float>();
            yield return SampleFrames(frames, () =>
            {
                if (surveillance.ChannelCount > 0) surveillance.PreviewChannel(switches % surveillance.ChannelCount);
                switches++;
            }, gpuFrames, "tower-A-cctv-switching", hotspots,
                Mathf.Max(WorkstationSample, surveillance.ChannelCount * WorkstationChannelInterval));
            measureSecurityForest = false;
            if (measuredSecurityViews > 0)
            {
                var average = securityForestTicks * 1000d / System.Diagnostics.Stopwatch.Frequency / measuredSecurityViews;
                report.AppendLine($"cctv forest CPU: {measuredSecurityViews} submissions, mean {average:F3} ms");
            }
            report.AppendLine(FrameStats("tower-A-cctv-switching", frames) +
                $"; channels {surveillance.ChannelCount}, switches {switches}, access {surveillance.HasCameraAccess}, powered {surveillance.CamerasPowered}");
            report.AppendLine(FrameStats("tower-A-cctv-gpu", gpuFrames));
            var driverMiB = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024d * 1024d);
            if (driverMiB > 0d) report.AppendLine($"graphics driver allocated memory: {driverMiB:F1} MiB");
            report.AppendLine("cctv render cost: " + surveillance.FrameCostReport().Replace('\n', ' '));
            report.AppendLine($"cctv forest cache: {securityCacheHits} hits, {securityCacheMisses} misses, " +
                $"{cachedSecurityMatrices * 64 / 1024} KiB of instance matrices");
            if (captureFog)
            {
                surveillance.PreviewChannel(surveillance.ChannelCount - 1);
                yield return new WaitForSecondsRealtime(.45f);
                ScreenCapture.CaptureScreenshot(prefix + "-fog-cctv.png");
                yield return null;
            }
            surveillance.Close();

            // 2. Tower B dispatcher seat (the "south-choose" frame).
            if (console.CaptureChooser(true)) { yield return new WaitForSecondsRealtime(.55f); console.CaptureChooser(true); }
            frames.Clear();
            yield return SampleFrames(frames, null, null, "tower-B-desk", hotspots);
            report.AppendLine(FrameStats("tower-B-desk", frames));

            // 4. Walking in tower B: the room, stairs and the world outside the windows, turning the view.
            var player = FindAnyObjectByType<TowerPlayerController>();
            if (player)
            {
                player.BeginWalking();
                var walked = 0f;
                frames.Clear();
                yield return SampleFrames(frames, null, null, "tower-B-walking", hotspots, 8f, elapsed =>
                {
                    walked += elapsed;
                    player.BenchmarkLook(elapsed * 70f, Mathf.Sin(walked * .7f) * 18f);
                    player.Move(new Vector2(Mathf.Sin(walked * .9f), Mathf.Cos(walked * .45f)), Time.deltaTime);
                });
                report.AppendLine(FrameStats("tower-B-walking", frames));
                player.TryUseDesk();
            }

            // 5. A longer stretch of the running shift at tower A: calls, crews, effects and radio arrive here.
            if (console.CaptureChooser(false)) { yield return new WaitForSecondsRealtime(.55f); console.CaptureChooser(false); }
            frames.Clear();
            yield return SampleFrames(frames, null, null, "tower-A-shift-75s", hotspots, 75f);
            report.AppendLine(FrameStats("tower-A-shift-75s", frames));
            // 6. Night, rain and a blackout with emergency lighting (other light and shader variants), seated and walking.
            var dayNight = FindAnyObjectByType<ReserveDayNight>();
            var weatherState = FindAnyObjectByType<ReserveWeather>();
            var power = FindAnyObjectByType<EmergencyPower>();
            if (dayNight) dayNight.SetNight(true);
            if (weatherState) weatherState.SetRain();
            if (power) power.TriggerBlackout();
            frames.Clear();
            yield return SampleFrames(frames, null, null, "tower-A-night-blackout", hotspots, 4f);
            report.AppendLine(FrameStats("tower-A-night-blackout", frames));
            if (player)
            {
                player.BeginWalking();
                var walkedNight = 0f;
                frames.Clear();
                yield return SampleFrames(frames, null, null, "tower-A-night-walking", hotspots, 5f, elapsed =>
                {
                    walkedNight += elapsed;
                    player.BenchmarkLook(elapsed * 80f, Mathf.Sin(walkedNight * .8f) * 20f);
                    player.Move(new Vector2(Mathf.Sin(walkedNight), Mathf.Cos(walkedNight * .5f)), Time.deltaTime);
                });
                report.AppendLine(FrameStats("tower-A-night-walking", frames));
                player.TryUseDesk();
            }
            if (power) power.RestoreMainPower();
            if (weatherState) weatherState.SetClear();
            if (dayNight) dayNight.SetNight(false);
            report.AppendLine("HOTSPOTS");
            report.Append(hotspots);
            if (captureFog)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(prefix + "-fog-tower-b.png");
                yield return new WaitForSecondsRealtime(.4f);
            }

            var text = report.ToString();
            Debug.Log(text);
            System.IO.File.WriteAllText(prefix + "-workstation-benchmark.txt", text);
            Application.Quit();
        }

        /// <summary>Warms up, then records Time.unscaledDeltaTime (ms) per frame; <paramref name="tick"/> runs at the start and every channel interval.</summary>
        private static IEnumerator SampleFrames(List<float> frames, System.Action tick, List<float> gpuFrames = null,
            string scenario = null, System.Text.StringBuilder hotspots = null, float seconds = WorkstationSample,
            System.Action<float> perFrame = null)
        {
            tick?.Invoke();
            var warmupEnd = Time.realtimeSinceStartup + WorkstationWarmup;
            while (Time.realtimeSinceStartup < warmupEnd)
            {
                perFrame?.Invoke(Time.unscaledDeltaTime);
                yield return null;
            }
            using var probe = hotspots != null ? new FrameHotspotProbe() : null;
            var timings = gpuFrames != null && FrameTimingManager.IsFeatureEnabled() ? new FrameTiming[1] : null;
            ulong lastSample = 0;
            var end = Time.realtimeSinceStartup + seconds;
            var nextTick = Time.realtimeSinceStartup + WorkstationChannelInterval;
            while (Time.realtimeSinceStartup < end)
            {
                if (timings != null) FrameTimingManager.CaptureFrameTimings();
                perFrame?.Invoke(Time.unscaledDeltaTime);
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                probe?.Sample(Time.unscaledDeltaTime * 1000f, 1000f / 40f);
                if (timings != null && FrameTimingManager.GetLatestTimings(1, timings) == 1 &&
                    timings[0].gpuFrameTime > 0d && timings[0].frameStartTimestamp != lastSample)
                {
                    lastSample = timings[0].frameStartTimestamp;
                    gpuFrames.Add((float)timings[0].gpuFrameTime);
                }
                if (tick == null || Time.realtimeSinceStartup < nextTick) continue;
                tick();
                nextTick += WorkstationChannelInterval;
            }
            if (probe != null) hotspots.Append(probe.Report(scenario));
        }

        private static string FrameStats(string scenario, List<float> frames)
        {
            if (frames.Count == 0) return $"{scenario}: no frames";
            var sorted = frames.ToArray();
            System.Array.Sort(sorted);
            float Rank(float p) => sorted[Mathf.Clamp(Mathf.CeilToInt(p * sorted.Length) - 1, 0, sorted.Length - 1)];
            var over = sorted.Count(ms => ms > FrameBudgetMs);
            return $"{scenario}: frames {sorted.Length}, median {Rank(.5f):F2} ms, p95 {Rank(.95f):F2} ms, p99 {Rank(.99f):F2} ms, " +
                $"max {sorted[^1]:F2} ms, over {FrameBudgetMs:F2} ms {over} ({100f * over / sorted.Length:F1}%), " +
                $"median {(Rank(.5f) <= FrameBudgetMs ? "within" : "over")} budget, p95 {(Rank(.95f) <= FrameBudgetMs ? "within" : "over")} budget";
        }

        private bool timingPlayer;
        private double playerSubmitMs;

        internal IEnumerator Benchmark(string phase, System.Action<int> setPose = null)
        {
            for (var i = 0; i < 120; i++) yield return null;
            var frames = new double[360];
            var submit = new double[frames.Length];
            timingPlayer = true;
            var drawBatches = new int[frames.Length];
            var forestTriangles = new long[frames.Length];
            var drawCalls = new long[frames.Length];
            var triangles = new long[frames.Length];
            using var drawRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var triangleRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            long gcMax = 0;
            var collections = System.GC.CollectionCount(0);
            var start = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < frames.Length; i++)
            {
                if (i > 0 && gcRecorder.Valid) gcMax = System.Math.Max(gcMax, gcRecorder.LastValue);
                setPose?.Invoke(i);
                yield return null;
                var now = Time.realtimeSinceStartupAsDouble;
                frames[i] = (now - start) * 1000;
                submit[i] = playerSubmitMs;
                drawBatches[i] = SubmittedBatches;
                forestTriangles[i] = SubmittedTriangles;
                if (drawRecorder.Valid) drawCalls[i] = drawRecorder.LastValue;
                if (triangleRecorder.Valid) triangles[i] = triangleRecorder.LastValue;
                start = now;
            }
            timingPlayer = false;
            var peak = System.Array.IndexOf(frames, frames.Max());
            var peakSubmit = submit[peak];
            System.Array.Sort(submit);
            var firstFrame = frames[0];
            var slowFrames = frames.Count(frame => frame > FrameBudgetMs);
            System.Array.Sort(frames);
            System.Array.Sort(drawBatches);
            System.Array.Sort(forestTriangles);
            System.Array.Sort(drawCalls);
            System.Array.Sort(triangles);
            var renderScale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline ? pipeline.renderScale : 1f;
            var viewOpt = GetComponent<ReserveViewOptimizer>();
            var viewOptInfo = viewOpt
                ? $"; viewOpt lights on {viewOpt.ActiveLocalLights}, off {viewOpt.CulledLocalLights} ({viewOpt.LastUpdateMs:F2} ms)"
                : string.Empty;
            Debug.Log($"FOREST BENCHMARK {phase} {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} optimized={ownsTerrainRendering}, scale={renderScale:P0}, vSync={QualitySettings.vSyncCount}: " +
                $"median {frames[179]:F2} ms, p95 {frames[341]:F2} ms, p99 {frames[356]:F2} ms, peak {frames[359]:F2} ms; " +
                $"forest batches {drawBatches[179]}, forest triangles {forestTriangles[179]}, draw calls {drawCalls[179]}, frame triangles {triangles[179]}, last SetPass {(passes.Valid ? passes.LastValue : -1)}; " +
                $"LOD0 visible {VisibleHighDetailInstances}, offscreen rejected {OffscreenHighDetailInstances}; " +
                $"forest cells tested {TestedForestCells}/{ForestCellCount}; " +
                $"first {firstFrame:F2} ms, over 16.67 ms {slowFrames}/{frames.Length}{viewOptInfo}; " +
                $"GC collections {System.GC.CollectionCount(0) - collections}, max GC alloc/frame {gcMax / 1024} KB; " +
                $"forest CPU p95 {submit[341]:F3} ms, on slowest frame {peakSubmit:F3} ms; " +
                $"PSO prewarmed {ReservePipelineWarmup.WarmedStateCount} in {ReservePipelineWarmup.WarmupMilliseconds:F0} ms.");
        }

        private void OnEnable()
        {
            if (!GetComponent<ReserveViewOptimizer>())
                gameObject.AddComponent<ReserveViewOptimizer>();
            if (!SystemInfo.supportsInstancing || !terrain) return;
            var arguments = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(arguments, "-legacy-forest") >= 0) return;
            bypassSecurityCache = System.Array.IndexOf(arguments, "-forest-no-cctv-cache") >= 0;
            if (cells == null && !BuildCells()) return;
            legacyTreeDistance = terrain.treeDistance;
            terrain.treeDistance = 0f;
            ownsTerrainRendering = true;
        }

        private void OnDisable()
        {
            if (ownsTerrainRendering && terrain) terrain.treeDistance = legacyTreeDistance;
            ownsTerrainRendering = false;
            timingPlayer = false;
            securityCache.Clear();
            cachedSecurityMatrices = 0;
            securityCacheHits = 0;
            securityCacheMisses = 0;
        }

        private bool BuildCells()
        {
            trunks.Clear();
            var prototypes = terrain.terrainData.treePrototypes;
            if (prototypes.Length < 2) return false;
            stoneIndex = System.Array.FindIndex(prototypes, prototype => prototype.prefab.name == "Rock_Boulder");
            if (stoneIndex < 0) return false;
            firstMedium = prototypes.Length;
            firstFar = prototypes.Length * 2;
            batches = new Batch[prototypes.Length * 3 + 1];
            skyline = skylineMesh && skylineMaterial && skylineMaterial.enableInstancing
                ? new Batch { Mesh = skylineMesh, Materials = new[] { skylineMaterial } }
                : null;
            batches[batches.Length - 1] = skyline;
            horizonBatch = -1;
            highNoShadowBatches = new Batch[prototypes.Length];
            var modelToTree = new Matrix4x4[prototypes.Length];
            var mediumToTree = new Matrix4x4[prototypes.Length];
            var farToTree = new Matrix4x4[prototypes.Length];
            var speciesBounds = new Bounds[prototypes.Length];
            for (var i = 0; i < prototypes.Length; i++)
            {
                var prefab = prototypes[i].prefab;
                if (prefab.name == LegacySaplingName) continue;
                var lods = prefab.GetComponent<LODGroup>()?.GetLODs();
                var model = lods != null && lods.Length > 0
                    ? lods[0].renderers[0].GetComponent<MeshFilter>() : prefab.GetComponentInChildren<MeshFilter>();
                if (!TryBuildBatch(model, out batches[i])) return false;
                speciesBounds[i] = PrefabTreeBounds(prefab);
                modelToTree[i] = prefab.transform.worldToLocalMatrix * model.transform.localToWorldMatrix;
                batches[i].CastsShadows = i != stoneIndex;
                if (batches[i].CastsShadows)
                {
                    highNoShadowBatches[i] = new Batch
                    {
                        Mesh = batches[i].Mesh,
                        Materials = batches[i].Materials,
                        CastsShadows = false
                    };
                }
                var medium = lods != null && lods.Length > 1 ? lods[1].renderers[0].GetComponent<MeshFilter>() : null;
                if (TryBuildBatch(medium, out batches[firstMedium + i]))
                {
                    mediumToTree[i] = prefab.transform.worldToLocalMatrix * medium.transform.localToWorldMatrix;
                    batches[firstMedium + i].CastsShadows = false;
                }
                if (i == stoneIndex) continue;
                var far = lods != null && lods.Length > 2 ? lods[2].renderers[0].GetComponent<MeshFilter>() : null;
                if (TryBuildBatch(far, out batches[firstFar + i]))
                {
                    farToTree[i] = prefab.transform.worldToLocalMatrix * far.transform.localToWorldMatrix;
                    if (horizonBatch < 0 || prefab.name == "Tree_DemoSpruce") horizonBatch = firstFar + i;
                }
            }
            foreach (var batch in batches)
            {
                if (batch == null) continue;
                batch.MeshBounds = batch.Mesh.bounds;
                for (int submesh = 0; submesh < batch.Mesh.subMeshCount; submesh++)
                    batch.TriangleCount += batch.Mesh.GetIndexCount(submesh) / 3;
            }
            foreach (var batch in highNoShadowBatches)
            {
                if (batch == null) continue;
                batch.MeshBounds = batch.Mesh.bounds;
                for (int submesh = 0; submesh < batch.Mesh.subMeshCount; submesh++)
                    batch.TriangleCount += batch.Mesh.GetIndexCount(submesh) / 3;
            }
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            BuildOcclusionFloor(data, origin);
            LoadPlantingMask();
            var tiles = new Dictionary<Vector2Int, (List<TreeDraw>[] trees, List<Matrix4x4>[] medium,
                List<Matrix4x4>[] far, List<Matrix4x4> horizon, List<Matrix4x4> skyline, Bounds bounds)>();
            static Vector2Int Key(Vector3 position) =>
                new Vector2Int(Mathf.FloorToInt(position.x / CellSize), Mathf.FloorToInt(position.z / CellSize));
            static int Append(List<Matrix4x4>[] bucket, int index, Matrix4x4 matrix)
            {
                var list = bucket[index] ??= new List<Matrix4x4>();
                list.Add(matrix);
                return list.Count - 1;
            }

            void Add(Vector3 position, Quaternion rotation, Vector3 scale, int kind, int rank)
            {
                var key = Key(position);
                if (!tiles.TryGetValue(key, out var tile))
                    tile = (new List<TreeDraw>[prototypes.Length], new List<Matrix4x4>[prototypes.Length],
                        new List<Matrix4x4>[prototypes.Length], null, null, new Bounds(position, Vector3.zero));
                var matrix = Matrix4x4.TRS(position, rotation, scale);
                if (kind < 0)
                {
                    matrix = MatchProxy(position, rotation, batches[horizonBatch].MeshBounds, scale);
                    (tile.horizon ??= new List<Matrix4x4>()).Add(matrix);
                    tile.bounds.Encapsulate(TransformBounds(batches[horizonBatch].MeshBounds, matrix));
                }
                else
                {
                    var full = matrix * modelToTree[kind];
                    var bounds = TransformBounds(batches[kind].MeshBounds, full);
                    var mediumIndex = -1;
                    var farIndex = -1;
                    if (batches[firstMedium + kind] != null)
                    {
                        var medium = matrix * mediumToTree[kind];
                        mediumIndex = Append(tile.medium, kind, medium);
                        bounds.Encapsulate(TransformBounds(batches[firstMedium + kind].MeshBounds, medium));
                    }
                    if (batches[firstFar + kind] != null)
                    {
                        var silhouette = matrix * farToTree[kind];
                        farIndex = Append(tile.far, kind, silhouette);
                        bounds.Encapsulate(TransformBounds(batches[firstFar + kind].MeshBounds, silhouette));
                    }
                    // Vary the crossover by size and a stable per-tree offset. Rotating the
                    // camera cannot change this choice, and trees do not switch in tile-sized blocks.
                    var height = bounds.size.y - 3f;
                    var stagger = ((unchecked((uint)rank * 2654435761u) >> 24) / 255f - .5f) * .18f;
                    var lodScale = Mathf.Clamp(.84f + height * .013f + stagger, MinLodScale, MaxLodScale);
                    tile.bounds.Encapsulate(bounds);
                    (tile.trees[kind] ??= new List<TreeDraw>()).Add(new TreeDraw(full, bounds, lodScale,
                        mediumIndex, farIndex));
                }
                // Pack a single instanced draw stream for the skyline, including the outer ring.
                if (skyline != null && kind != stoneIndex)
                {
                    var dimensions = kind < 0 ? scale : Vector3.Scale(speciesBounds[kind].size, scale);
                    var proxy = MatchProxy(position, rotation, skyline.MeshBounds, dimensions);
                    (tile.skyline ??= new List<Matrix4x4>()).Add(proxy);
                    tile.bounds.Encapsulate(TransformBounds(skyline.MeshBounds, proxy));
                }
                tiles[key] = tile;
            }

            AdultTreeCount = 0;
            var instances = data.treeInstances;
            for (var rank = 0; rank < instances.Length; rank++)
            {
                var instance = instances[rank];
                var kind = instance.prototypeIndex;
                if ((uint)kind >= (uint)prototypes.Length || batches[kind] == null) continue;
                var position = origin + Vector3.Scale(instance.position, data.size);
                var isTree = kind != stoneIndex;
                if (isTree)
                {
                    if (!IsLowland(instance.position.x, instance.position.z) ||
                        speciesBounds[kind].size.y * instance.heightScale < MinimumAdultHeight - .01f) continue;
                    RegisterTrunk(position, instance.widthScale);
                    AdultTreeCount++;
                }
                var tiltX = isTree ? Mathf.Sin(rank * 1.73f) * 2f : 0f;
                var tiltZ = isTree ? Mathf.Cos(rank * 2.37f) * 2f : 0f;
                Add(position, Quaternion.Euler(tiltX, instance.rotation * Mathf.Rad2Deg, tiltZ),
                    new Vector3(instance.widthScale, instance.heightScale, instance.widthScale), kind, rank);
            }

            BuildGroves(prototypes, speciesBounds);
            for (int i = 0; i < grove.Count; i++)
            {
                var tree = grove[i];
                Add(tree.Root, tree.Rotation, tree.Scale, tree.Kind, instances.Length + i);
            }

            // Sample only the land faces of the existing visual horizon and leave its coastline open.
            var horizon = backdrop ? backdrop.sharedMesh : null;
            if (horizonBatch >= 0 && horizon && horizon.isReadable)
            {
                var random = new System.Random(4510);
                var horizonStems = new Dictionary<Vector2Int, List<Vector2>>();
                var vertices = horizon.vertices;
                var indices = horizon.GetTriangles(0);
                for (var i = 0; i < indices.Length; i += 3)
                {
                    var a = backdrop.transform.TransformPoint(vertices[indices[i]]);
                    var b = backdrop.transform.TransformPoint(vertices[indices[i + 1]]);
                    var c = backdrop.transform.TransformPoint(vertices[indices[i + 2]]);
                    var middle = (a + b + c) / 3f - origin;
                    if (middle.x < -370f || middle.x > data.size.x + 370f || middle.z < -370f || middle.z > data.size.z + 370f)
                        continue;
                    if (Vector3.Angle(Vector3.Cross(b - a, c - a), Vector3.up) > TreeSlopeLimit) continue;
                    var count = Mathf.Min(48, Mathf.RoundToInt(Vector3.Cross(b - a, c - a).magnitude / 170f));
                    for (var sample = 0; sample < count; sample++)
                    {
                        var u = (float)random.NextDouble();
                        var v = (float)random.NextDouble();
                        if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                        var position = a + (b - a) * u + (c - a) * v;
                        var local = position - origin;
                        if (local.y > TreeLineHeight ||
                            (local.x >= 0f && local.x <= data.size.x && local.z >= 0f && local.z <= data.size.z) ||
                            TrunkBlocks(position, 4.5f) || !ReserveHorizonStem(position, horizonStems)) continue;
                        var age = (float)random.NextDouble();
                        Add(position - Vector3.up * .4f, Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0),
                            new Vector3(Mathf.Lerp(6f, 10f, age), Mathf.Lerp(18f, 28f, age), Mathf.Lerp(6f, 10f, age)), -1, 0);
                    }
                }
            }

            cells = tiles.Select(pair => new Cell {
                Bounds = pair.Value.bounds,
                Groups = PackSpecies(pair.Value.trees, pair.Value.medium, pair.Value.far),
                Skyline = pair.Value.skyline?.ToArray() ?? System.Array.Empty<Matrix4x4>(),
                Horizon = pair.Value.horizon?.ToArray() ?? System.Array.Empty<Matrix4x4>()
            }).ToArray();
            var nodes = new List<CullNode>();
            if (cells.Length != 0) BuildCullTree(nodes, 0, cells.Length);
            cullTree = nodes.ToArray();
            Debug.Log($"RESERVE ADULT FOREST: {AdultTreeCount} terrain trees, {cells.Sum(cell => cell.Horizon.Length)} horizon silhouettes.");
            return cullTree.Length != 0;
        }

        private static bool TryBuildBatch(MeshFilter filter, out Batch batch)
        {
            batch = null;
            if (!filter || !filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var renderer)) return false;
            var materials = renderer.sharedMaterials;
            if (materials.Length != filter.sharedMesh.subMeshCount ||
                materials.Any(material => !material || !material.enableInstancing)) return false;
            batch = new Batch { Mesh = filter.sharedMesh, Materials = materials };
            return true;
        }

        private static SpeciesGroup[] PackSpecies(List<TreeDraw>[] trees, List<Matrix4x4>[] medium,
            List<Matrix4x4>[] far)
        {
            int count = 0;
            foreach (var group in trees)
                if (group != null) count++;
            if (count == 0) return System.Array.Empty<SpeciesGroup>();
            var groups = new SpeciesGroup[count];
            int next = 0;
            for (int i = 0; i < trees.Length; i++)
                if (trees[i] != null) groups[next++] = new SpeciesGroup(i, trees[i], medium[i], far[i]);
            return groups;
        }

        internal void WarmupForest()
        {
            if (!ownsTerrainRendering || Application.isEditor) return;
            var approach = GameObject.Find("Tower approach");
            if (!approach || !playerView) return;
            var eye = approach.transform.position + Vector3.right * 24f;
            eye.y = terrain.GetPosition().y + terrain.SampleHeight(eye) + 1.7f;
            var target = new RenderTexture(320, 180, 24,
                playerView.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default)
            {
                name = "Reserve forest startup warmup"
            };
            var node = new GameObject("Reserve forest warmup camera") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var camera = node.AddComponent<Camera>();
                camera.CopyFrom(playerView);
                // The camera is enabled only during explicit URP render requests in this method.
                camera.enabled = false;
                camera.targetTexture = target;
                camera.aspect = target.width / (float)target.height;
                var cameraData = camera.GetUniversalAdditionalCameraData();
                var sourceData = playerView.GetUniversalAdditionalCameraData();
                cameraData.SetRenderer(sceneRendererIndex);
                cameraData.renderShadows = sourceData.renderShadows;
                cameraData.requiresDepthOption = sourceData.requiresDepthOption;
                cameraData.requiresColorOption = sourceData.requiresColorOption;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return;

                var start = Time.realtimeSinceStartupAsDouble;
                // Exercise real mesh layouts and depth/shadow passes on Metal across 360° (6 azimuths).
                // The positions are independent of the player camera and never appear on the screen.
                for (var side = 0; side < 6; side++)
                {
                    camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(4f, side * 60f, 0f));
                    DrawCamera(camera, NearDistance, MediumDistance, 440f, true, renderRequest: true);
                    RenderPipeline.SubmitRenderRequest(camera, request);
                }
                Debug.Log($"RESERVE RENDER WARMUP 6 views in {(Time.realtimeSinceStartupAsDouble - start) * 1000d:F0} ms");
            }
            finally
            {
                Destroy(node);
                target.Release();
                Destroy(target);
            }
        }

        private static Bounds TransformBounds(Bounds shape, Matrix4x4 matrix)
        {
            var e = shape.extents;
            var extents = new Vector3(
                Mathf.Abs(matrix.m00) * e.x + Mathf.Abs(matrix.m01) * e.y + Mathf.Abs(matrix.m02) * e.z,
                Mathf.Abs(matrix.m10) * e.x + Mathf.Abs(matrix.m11) * e.y + Mathf.Abs(matrix.m12) * e.z,
                Mathf.Abs(matrix.m20) * e.x + Mathf.Abs(matrix.m21) * e.y + Mathf.Abs(matrix.m22) * e.z);
            // Wind moves the largest needle tips by less than 1.3 world metres.
            return new Bounds(matrix.MultiplyPoint3x4(shape.center), extents * 2f + Vector3.one * 3f);
        }

        private int BuildCullTree(List<CullNode> nodes, int start, int count)
        {
            var bounds = cells[start].Bounds;
            for (var i = start + 1; i < start + count; i++) bounds.Encapsulate(cells[i].Bounds);
            var index = nodes.Count;
            nodes.Add(new CullNode(bounds, start, count));
            if (count <= CellsPerLeaf) return index;

            var axis = bounds.size.x >= bounds.size.z ? 0 : 2;
            System.Array.Sort(cells, start, count, Comparer<Cell>.Create((a, b) =>
                a.Bounds.center[axis].CompareTo(b.Bounds.center[axis])));
            var split = count / 2;
            var left = BuildCullTree(nodes, start, split);
            var right = BuildCullTree(nodes, start + split, count - split);
            nodes[index] = new CullNode(bounds, start, count, left, right);
            return index;
        }

        private void LateUpdate()
        {
            SubmittedBatches = 0;
            SubmittedTriangles = 0;
            VisibleHighDetailInstances = 0;
            OffscreenHighDetailInstances = 0;
            TestedForestCells = 0;
            if (!ownsTerrainRendering || cullTree.Length == 0) return;
            using var marker = CullAndSubmit.Auto();
            // As the field of view narrows, keep detail deeper in the small area seen through the optic.
            var magnification = playerView ? Mathf.InverseLerp(28f, 8f, playerView.fieldOfView) : 0f;
            var viewportDetail = playerView ? Mathf.Clamp(Mathf.Sqrt(playerView.pixelHeight / 720f), .9f, 1.08f) : 1f;
            var beginSubmit = timingPlayer ? Time.realtimeSinceStartupAsDouble : 0d;
            DrawCamera(playerView, Mathf.Lerp(NearDistance, BinocularNearDistance, magnification) * viewportDetail,
                Mathf.Lerp(MediumDistance, BinocularMediumDistance, magnification) * viewportDetail,
                Mathf.Lerp(FarDistance, BinocularFarDistance, magnification), true);
            if (timingPlayer) playerSubmitMs = (Time.realtimeSinceStartupAsDouble - beginSubmit) * 1000d;
            // Thumbnails need fewer geometric details than the selected HD channel.
            var securityDetail = securityView && securityView.targetTexture && securityView.targetTexture.width >= 1000;
            if (!securityView || !securityView.isActiveAndEnabled) return;
            if (!measureSecurityForest)
            {
                DrawCamera(securityView, securityDetail ? 24f : 11f, securityDetail ? 68f : 36f, 245f);
                return;
            }

            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            DrawCamera(securityView, securityDetail ? 24f : 11f, securityDetail ? 68f : 36f, 245f);
            securityForestTicks += System.Diagnostics.Stopwatch.GetTimestamp() - started;
            measuredSecurityViews++;
        }

        private void DrawCamera(Camera camera, float near, float medium, float limit, bool player = false, bool renderRequest = false)
        {
            if (!camera || (!renderRequest && !camera.isActiveAndEnabled)) return;
            // This is the finalized pose for the current frame, including hard cuts and CCTV switches.
            // The same resident data is available in every direction. There is no streaming on a turn.
            if (player && camera.farClipPlane <= 3f) return; // Full-screen desk monitor.
            var projection = camera.cullingMatrix;
            var distances = new Vector3(near, medium, Mathf.Min(limit, camera.farClipPlane));
            var shadowDistance = camera.GetUniversalAdditionalCameraData().renderShadows
                ? GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp
                    ? urp.shadowDistance : QualitySettings.shadowDistance
                : 0f;
            if (camera == securityView && !renderRequest && !bypassSecurityCache)
            {
                for (var i = 0; i < securityCache.Count; i++)
                {
                    var cached = securityCache[i];
                    if (cached.ShadowDistance != shadowDistance || !cached.CullingMatrix.Equals(projection) || !cached.LodDistances.Equals(distances)) continue;
                    securityCacheHits++;
                    securityCache.RemoveAt(i);
                    securityCache.Add(cached);
                    foreach (var draw in cached.Draws)
                        SubmitInstances(camera, draw.Batch, draw.Bounds, draw.Instances, draw.Instances.Length);
                    return;
                }
                securityCacheMisses++;
                // During optical zoom every frame is unique. Avoid copying the whole visible
                // forest and evicting fixed posts until the HD lens settles for two frames.
                bool hd = camera.targetTexture && camera.targetTexture.width >= 1000;
                if (!hd || previousHdProjection.Equals(projection))
                {
                    recordingSecurityView = new CachedSecurityView
                    {
                        CullingMatrix = projection,
                        ShadowDistance = shadowDistance,
                        LodDistances = distances,
                        Draws = new List<CachedDraw>(12)
                    };
                }
                if (hd) previousHdProjection = projection;
            }
            GeometryUtility.CalculateFrustumPlanes(projection, frustum);
            fastFrustum.Update(frustum);
            var view = new ForestView(camera, near, medium, distances.z, shadowDistance, player);
            VisitNode(0, view, false);
            for (var i = 0; i < batches.Length; i++)
                if (batches[i] != null) Submit(camera, batches[i]);
            for (var i = 0; i < highNoShadowBatches.Length; i++)
                if (highNoShadowBatches[i] != null) Submit(camera, highNoShadowBatches[i]);

            var recorded = recordingSecurityView;
            recordingSecurityView = null;
            if (recorded == null || recorded.MatrixCount > SecurityCacheMatrices) return;
            while (securityCache.Count > 0 && (securityCache.Count == SecurityCacheEntries ||
                cachedSecurityMatrices + recorded.MatrixCount > SecurityCacheMatrices))
            {
                cachedSecurityMatrices -= securityCache[0].MatrixCount;
                securityCache.RemoveAt(0);
            }
            securityCache.Add(recorded);
            cachedSecurityMatrices += recorded.MatrixCount;
        }

        private void VisitNode(int index, in ForestView view, bool parentInside)
        {
            ref readonly var node = ref cullTree[index];
            var nearest = node.Bounds.SqrDistance(view.Eye);
            if (nearest > view.LimitSquared) return;
            bool inside = parentInside;
            if (!inside)
            {
                var status = fastFrustum.Classify(node.Bounds);
                if (status == FrustumStatus.Outside) return;
                inside = status == FrustumStatus.Inside;
            }
            if (nearest >= OcclusionMinDistance * OcclusionMinDistance && IsBehindTerrain(node.Bounds, view.Eye))
                return;
            if (node.Left >= 0)
            {
                VisitNode(node.Left, view, inside);
                VisitNode(node.Right, view, inside);
                return;
            }

            for (var i = node.Start; i < node.Start + node.Count; i++)
                DrawCell(cells[i], view, inside);
        }

        private void BuildOcclusionFloor(TerrainData data, Vector3 origin)
        {
            var resolution = data.heightmapResolution;
            var intervals = resolution - 1;
            if (intervals < OcclusionPatchSamples || intervals % OcclusionPatchSamples != 0 ||
                data.holesResolution != intervals) return;

            var patches = intervals / OcclusionPatchSamples;
            var heights = data.GetHeights(0, 0, resolution, resolution);
            var holes = data.GetHoles(0, 0, intervals, intervals);
            occlusionFloor = new float[patches, patches];
            occlusionOrigin = origin;
            occlusionPatchSize = new Vector2(data.size.x / patches, data.size.z / patches);
            for (var z = 0; z < patches; z++)
            for (var x = 0; x < patches; x++)
            {
                var firstZ = z * OcclusionPatchSamples;
                var firstX = x * OcclusionPatchSamples;
                var lastZ = firstZ + OcclusionPatchSamples;
                var lastX = firstX + OcclusionPatchSamples;
                var minimum = float.PositiveInfinity;
                for (var row = firstZ; row <= lastZ; row++)
                for (var column = firstX; column <= lastX; column++)
                {
                    minimum = Mathf.Min(minimum, heights[row, column]);
                    if (row < lastZ && column < lastX && !holes[row, column])
                        minimum = float.NegativeInfinity;
                }
                // Leave margin for terrain LOD interpolation and the lower edge of fog cards.
                occlusionFloor[z, x] = origin.y + minimum * data.size.y - 4f;
            }
        }

        private bool IsBehindTerrain(Bounds bounds, Vector3 eye)
        {
            if (occlusionFloor == null) return false;
            var min = bounds.min;
            var max = bounds.max;
            var alongX = Mathf.Abs(bounds.center.x - eye.x) >= Mathf.Abs(bounds.center.z - eye.z);
            var start = alongX ? eye.x : eye.z;
            var low = alongX ? min.x : min.z;
            var high = alongX ? max.x : max.z;
            if (start >= low && start <= high) return false;

            // At an intervening vertical plane, bound every ray from the eye to the box.
            var near = (start < low ? low : high) - start;
            var far = (start < low ? high : low) - start;
            var section = near * .65f;
            var t0 = section / far;
            var t1 = section / near;
            var side = alongX ? eye.z : eye.x;
            var lowDelta = (alongX ? min.z : min.x) - side;
            var highDelta = (alongX ? max.z : max.x) - side;
            var sideMin = side + Mathf.Min(lowDelta * t0, lowDelta * t1);
            var sideMax = side + Mathf.Max(highDelta * t0, highDelta * t1);
            var roof = eye.y + (max.y - eye.y) * (max.y >= eye.y ? t1 : t0);

            var axisOrigin = alongX ? occlusionOrigin.x : occlusionOrigin.z;
            var sideOrigin = alongX ? occlusionOrigin.z : occlusionOrigin.x;
            var axisSize = alongX ? occlusionPatchSize.x : occlusionPatchSize.y;
            var sideSize = alongX ? occlusionPatchSize.y : occlusionPatchSize.x;
            var axisIndex = Mathf.FloorToInt((start + section - axisOrigin) / axisSize);
            var first = Mathf.FloorToInt((sideMin - sideOrigin) / sideSize);
            var last = Mathf.FloorToInt((sideMax - sideOrigin) / sideSize);
            var count = occlusionFloor.GetLength(0);
            if (axisIndex < 0 || axisIndex >= count || first < 0 || last >= count) return false;
            for (var i = first; i <= last; i++)
                if ((alongX ? occlusionFloor[i, axisIndex] : occlusionFloor[axisIndex, i]) <= roof)
                    return false;
            return true;
        }

        private void DrawCell(Cell cell, in ForestView view, bool parentInside)
        {
            if (view.IsPlayer) TestedForestCells++;
            var nearest = cell.Bounds.SqrDistance(view.Eye);
            if (nearest > view.LimitSquared) return;
            bool inside = parentInside;
            if (!inside)
            {
                var status = fastFrustum.Classify(cell.Bounds);
                if (status == FrustumStatus.Outside) return;
                inside = status == FrustumStatus.Inside;
            }
            if (skyline != null && nearest >= view.SkylineSquared)
            {
                Queue(view.Camera, skyline, cell.Bounds, cell.Skyline);
                return;
            }
            if (cell.Horizon.Length != 0)
            {
                var horizon = batches[horizonBatch];
                if (inside) Queue(view.Camera, horizon, cell.Bounds, cell.Horizon);
                else foreach (var matrix in cell.Horizon)
                {
                    var bounds = TransformBounds(horizon.MeshBounds, matrix);
                    if (fastFrustum.Intersects(bounds)) AppendVisible(view.Camera, horizon, bounds, matrix);
                }
            }
            if (cell.Groups.Length == 0) return;
            // Only submit packed buckets when the entire cell lies within the frustum.
            // At the boundary use conservative bounds enclosing all three tree LODs.
            if (nearest >= view.MediumSquared * MaxLodScale * MaxLodScale)
            {
                foreach (var group in cell.Groups)
                {
                    if (group.Far.Length == 0) continue;
                    var batch = batches[firstFar + group.Kind];
                    if (inside)
                    {
                        Queue(view.Camera, batch, cell.Bounds, group.Far);
                        continue;
                    }
                    for (int i = 0; i < group.Trees.Length; i++)
                    {
                        ref readonly var tree = ref group.Trees[i];
                        if (tree.FarIndex >= 0 && fastFrustum.Intersects(tree.Bounds))
                            AppendVisible(view.Camera, batch, tree.Bounds, group.Far[tree.FarIndex]);
                    }
                }
                return;
            }

            if (inside && nearest >= view.NearSquared * MaxLodScale * MaxLodScale)
            {
                var delta = view.Eye - cell.Bounds.center;
                var farthest = new Vector3(Mathf.Abs(delta.x), Mathf.Abs(delta.y), Mathf.Abs(delta.z)) + cell.Bounds.extents;
                if (farthest.sqrMagnitude < view.MediumSquared * MinLodScale * MinLodScale)
                {
                    foreach (var group in cell.Groups)
                        Queue(view.Camera, batches[firstMedium + group.Kind], cell.Bounds, group.Medium);
                    return;
                }
            }

            foreach (var group in cell.Groups)
                for (var i = 0; i < group.Trees.Length; i++) DrawTree(group, group.Trees[i], view, inside);
        }

        private void DrawTree(in SpeciesGroup group, in TreeDraw tree, in ForestView view, bool cellInside)
        {
            int kind = group.Kind;
            var distance = (tree.Bounds.center - view.Eye).sqrMagnitude;
            var useHigh = distance < view.NearSquared * tree.LodScaleSquared;
            if (!cellInside && !fastFrustum.Intersects(tree.Bounds))
            {
                if (view.IsPlayer && useHigh) OffscreenHighDetailInstances++;
                return;
            }

            // A pole can sit inside a broad crown even when its trunk is outside the frame.
            // Clear only the immediate CCTV lens, keeping the same exclusion in HD and tiles.
            if (!view.IsPlayer && tree.Bounds.SqrDistance(view.Eye) < 1f)
            {
                float x = tree.High.m03 - view.Eye.x, z = tree.High.m23 - view.Eye.z;
                if (x*x + z*z < 36f) return;
            }
            if (useHigh)
            {
                var noShadow = highNoShadowBatches[kind];
                var targetBatch = noShadow != null && distance > view.ShadowSquared ? noShadow : batches[kind];
                AppendVisible(view.Camera, targetBatch, tree.Bounds, tree.High);
                if (view.IsPlayer) VisibleHighDetailInstances++;
            }
            else if (distance < view.MediumSquared * tree.LodScaleSquared)
            {
                if (tree.MediumIndex >= 0)
                    AppendVisible(view.Camera, batches[firstMedium + kind], tree.Bounds,
                        group.Medium[tree.MediumIndex]);
            }
            else if (tree.FarIndex >= 0)
                AppendVisible(view.Camera, batches[firstFar + kind], tree.Bounds,
                    group.Far[tree.FarIndex]);
        }

        private void AppendVisible(Camera camera, Batch batch, Bounds bounds, Matrix4x4 matrix)
        {
            if (batch.Count == 0) batch.Bounds = bounds;
            else batch.Bounds.Encapsulate(bounds);
            batch.Matrices[batch.Count++] = matrix;
            if (batch.Count == BatchSize) Submit(camera, batch);
        }

        private void Queue(Camera camera, Batch batch, Bounds bounds, Matrix4x4[] instances)
        {
            if (batch == null) return;
            var offset = 0;
            while (offset < instances.Length)
            {
                if (batch.Count == 0) batch.Bounds = bounds;
                else batch.Bounds.Encapsulate(bounds);
                var count = Mathf.Min(BatchSize - batch.Count, instances.Length - offset);
                System.Array.Copy(instances, offset, batch.Matrices, batch.Count, count);
                batch.Count += count;
                offset += count;
                if (batch.Count == BatchSize) Submit(camera, batch);
            }
        }

        private void Submit(Camera camera, Batch batch)
        {
            if (batch.Count == 0) return;
            if (recordingSecurityView != null)
            {
                recordingSecurityView.Draws.Add(new CachedDraw(batch));
                recordingSecurityView.MatrixCount += batch.Count;
            }
            SubmitInstances(camera, batch, batch.Bounds, batch.Matrices, batch.Count);
            batch.Count = 0;
        }

        private void SubmitInstances(Camera camera, Batch batch, Bounds bounds, Matrix4x4[] matrices, int count)
        {
            for (var submesh = 0; submesh < batch.Materials.Length; submesh++)
            {
                var parameters = new RenderParams(batch.Materials[submesh]) {
                    camera = camera, worldBounds = bounds,
                    shadowCastingMode = batch.CastsShadows && camera != securityView ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = camera != securityView,
                    lightProbeUsage = LightProbeUsage.Off
                };
                Graphics.RenderMeshInstanced(parameters, batch.Mesh, submesh, matrices, count);
                SubmittedBatches++;
            }
            SubmittedTriangles += batch.TriangleCount * count;
        }
    }
}
