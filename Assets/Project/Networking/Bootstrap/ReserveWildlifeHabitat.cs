using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ReserveWildlifeHabitat : MonoBehaviour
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

        public bool RouteClear(Vector3 from, Vector3 to, float clearance)
        {
            var delta = to - from;
            delta.y = 0f;
            var count = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 1.1f));
            float height = Height(from);
            for (int i = 1; i <= count; i++)
            {
                var point = from + delta * (i / (float)count);
                if (!IsWalkable(point)) return false;
                var surface = Height(point);
                if (Mathf.Abs(surface - height) > .76f) return false;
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
            if (!BlockedAt(position, Height(position), clearance)) return position;
            for (int i = 0; i < 32; i++)
            {
                var point = position + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (.65f + i * .27f);
                if (!IsWalkable(point)) continue;
                point.y = Height(point);
                if (!BlockedAt(point, point.y, clearance)) return point;
            }
            return position;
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
