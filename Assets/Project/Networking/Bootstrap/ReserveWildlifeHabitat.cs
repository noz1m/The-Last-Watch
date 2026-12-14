using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed partial class ReserveWildlifeHabitat : MonoBehaviour
    {
        public const byte GroundCell = 1;
        public const byte AirCell = 2;

        [SerializeField] private Terrain ground;
        [SerializeField] private ReserveMapArea reserve;
        [SerializeField] private TextAsset walkable;
        [SerializeField] private int columns;
        [SerializeField] private float spacing;
        [SerializeField] private Transform observer;
        [SerializeField] private Camera worldView;
        [SerializeField] private Camera securityView;

        private Vector3 origin;
        private Vector3 size;
        private ReserveForestRenderer forest;
        private Unity.Collections.NativeArray<byte> land;
        private readonly Collider[] obstacles = new Collider[12];
        private readonly Plane[] worldPlanes = new Plane[6];
        private readonly Plane[] securityPlanes = new Plane[6];
        private int testedFrame = -1;
        private bool hasWorldView, hasSecurityView;
        public Vector3 ObserverPosition => observer ? observer.position : Vector3.positiveInfinity;

        public void Configure(Terrain terrain, ReserveMapArea area, TextAsset mask, int width, float resolution,
            Transform player, Camera playerCamera, Camera cctv)
        {
            ground = terrain;
            reserve = area;
            walkable = mask;
            columns = width;
            spacing = resolution;
            observer = player;
            worldView = playerCamera;
            securityView = cctv;
        }

        private void Awake()
        {
            origin = ground.GetPosition();
            size = ground.terrainData.size;
            land = walkable.GetData<byte>();
            forest = ground.GetComponent<ReserveForestRenderer>();
            Populate();
        }

        public float Height(Vector3 at) => origin.y + ground.SampleHeight(at);

        public bool IsInside(Vector3 point) =>
            reserve && reserve.Contains(point) && point.x >= origin.x + spacing &&
            point.z >= origin.z + spacing && point.x <= origin.x + size.x - spacing &&
            point.z <= origin.z + size.z - spacing;

        public bool IsWalkable(Vector3 point) => CellAt(point) == GroundCell;

        public bool IsFlyable(Vector3 point) => CellAt(point) != 0;

        private byte CellAt(Vector3 point)
        {
            if (!IsInside(point)) return 0;
            var local = point - origin;
            int x = Mathf.FloorToInt(local.x / spacing);
            int z = Mathf.FloorToInt(local.z / spacing);
            int index = z * columns + x;
            return (uint)index < land.Length ? land[index] : (byte)0;
        }

        internal bool FlightRouteClear(Vector3 from, Vector3 to)
        {
            var offset = to - from;
            offset.y = 0f;
            int count = Mathf.Max(1, Mathf.CeilToInt(offset.magnitude / spacing));
            for (int i = 1; i <= count; i++)
                if (!IsFlyable(from + offset * (i / (float)count))) return false;
            return true;
        }

        // Try a fan of progressively shorter legs. Never choose a random route back at the threat.
        internal bool TryRetreat(Vector3 from, Vector3 away, float radius, float reach,
            float side, bool seekCover, out Vector3 goal)
        {
            away.y = 0;
            away = away.sqrMagnitude < .001f ? Vector3.forward : away.normalized;
            goal = from;
            float best = float.NegativeInfinity;
            for (float length = reach; length >= 1; length *= .5f)
            {
                for (int i = 0; i <= 8; i++)
                {
                    float angle = ((i + 1) / 2) * 22f * (i % 2 == 0 ? -side : side);
                    var point = from + Quaternion.Euler(0, angle, 0) * away * length;
                    if (!RouteClear(from, point, radius)) continue;
                    if (i == 0 && !seekCover) { goal = point; return true; }
                    float score = Vector3.Dot(point - from, away) + length * .25f;
                    if (seekCover)
                    {
                        var eye = ObserverPosition + Vector3.up * 1.6f;
                        var chest = new Vector3(point.x, Height(point) + 1.5f, point.z);
                        if (Physics.Linecast(eye, chest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            score += reach * 2;
                        else if (forest && forest.TrunkBlocks(point, radius + 1.8f)) score += reach * .65f;
                    }
                    if (score <= best) continue;
                    best = score;
                    goal = point;
                }
                if (best >= length * .8f) break;
            }
            return best > float.NegativeInfinity;
        }

        public bool RouteClear(Vector3 from, Vector3 to, float clearance)
        {
            var delta = to - from;
            delta.y = 0f;
            var count = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / Mathf.Clamp(clearance, .15f, .6f)));
            float height = Height(from);
            for (int i = 1; i <= count; i++)
            {
                var point = from + delta * (i / (float)count);
                if (!IsWalkable(point)) return false;
                var surface = Height(point);
                if (Mathf.Abs(surface - height) > .1f + clearance * .7f) return false;
                height = surface;
                if (BlockedAt(point, surface, clearance)) return false;
            }
            return true;
        }

        internal bool BlockedAt(Vector3 point, float surface, float clearance)
        {
            if (forest && forest.TrunkBlocks(point, clearance)) return true;
            point.y = surface + clearance + .10f;
            int count = Physics.OverlapSphereNonAlloc(point, clearance, obstacles,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(obstacles[i] is TerrainCollider) && !(obstacles[i] is CharacterController)) return true;
            return false;
        }

        internal Vector3 UnobstructedSpawn(Vector3 position, float clearance)
        {
            position.y = Height(position);
            if (IsWalkable(position) && !BlockedAt(position, position.y, clearance)) return position;
            for (int i = 0; i < 128; i++)
            {
                var point = position + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (.65f + i * .27f);
                if (!IsWalkable(point)) continue;
                point.y = Height(point);
                if (!BlockedAt(point, point.y, clearance)) return point;
            }
            return position;
        }

        internal bool SafeToRemove(Bounds bounds)
        {
            if (!worldView || bounds.SqrDistance(ObserverPosition) < 35 * 35) return false;
            // The monitor can render manually even with its Camera component disabled.
            return Hidden(worldView, bounds) && (!securityView || Hidden(securityView, bounds));
        }

        private readonly Plane[] removalPlanes = new Plane[6];
        private bool Hidden(Camera view, Bounds bounds)
        {
            GeometryUtility.CalculateFrustumPlanes(view, removalPlanes);
            if (!GeometryUtility.TestPlanesAABB(removalPlanes, bounds)) return true;
            var eye = view.transform.position;
            for (int i = 0; i <= 8; i++)
            {
                var point = i == 8 ? bounds.center : bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                if (!Physics.Linecast(eye, point, out var hit, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || hit.collider is CharacterController) return false;
            }
            return true;
        }

        // Wildlife still follows routes out of view. Detailed pose properties are needed only for a rendering camera.
        internal bool PoseCanBeSeen(Vector3 position, float radius)
        {
            if (testedFrame != Time.frameCount)
            {
                testedFrame = Time.frameCount;
                hasWorldView = CaptureFrustum(worldView, worldPlanes);
                hasSecurityView = CaptureFrustum(securityView, securityPlanes);
            }
            var bounds = new Bounds(position + Vector3.up * (radius * .45f), Vector3.one * (radius * 2.2f));
            return (hasWorldView && GeometryUtility.TestPlanesAABB(worldPlanes, bounds)) ||
                (hasSecurityView && GeometryUtility.TestPlanesAABB(securityPlanes, bounds));
        }

        private static bool CaptureFrustum(Camera camera, Plane[] planes)
        {
            if (!camera || !camera.isActiveAndEnabled) return false;
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            return true;
        }
    }
}
