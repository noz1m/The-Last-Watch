using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class ReserveForestRenderer
    {
        public const float MinimumAdultHeight = 16f;
        public const float MinimumTrunkSpacing = 4.6f;
        public const float TreeLineHeight = 104f;
        public const float TreeSlopeLimit = 24f;
        public const byte PlantingAllowed = 1;
        public const byte LowlandBiome = 2;
        public const int PlantingMaskSide = 256;
        public const string LegacySaplingName = "Tree_ReserveSapling";

        [SerializeField] private TextAsset plantingMask;
        private NativeArray<byte> biomeMask;
        public int AdultTreeCount { get; private set; }

        private void LoadPlantingMask()
        {
            if (plantingMask && plantingMask.dataSize == PlantingMaskSide * PlantingMaskSide)
                biomeMask = plantingMask.GetData<byte>();
        }

        private bool IsLowland(float u, float v)
        {
            if (!biomeMask.IsCreated) return true;
            var x = Mathf.Clamp((int)(u * PlantingMaskSide), 0, PlantingMaskSide - 1);
            var z = Mathf.Clamp((int)(v * PlantingMaskSide), 0, PlantingMaskSide - 1);
            return (biomeMask[z * PlantingMaskSide + x] & LowlandBiome) != 0;
        }

        public static Bounds PrefabTreeBounds(GameObject prefab)
        {
            var lod = prefab.GetComponent<LODGroup>();
            var renderer = lod ? lod.GetLODs()[0].renderers[0] : prefab.GetComponentInChildren<MeshRenderer>();
            var bounds = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            var local = prefab.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            var center = local.MultiplyPoint3x4(bounds.center);
            var result = new Bounds(center, Vector3.zero);
            var e = bounds.extents;
            for (var corner = 0; corner < 8; corner++)
            {
                var offset = new Vector3((corner & 1) == 0 ? -e.x : e.x,
                    (corner & 2) == 0 ? -e.y : e.y, (corner & 4) == 0 ? -e.z : e.z);
                result.Encapsulate(local.MultiplyPoint3x4(bounds.center + offset));
            }
            return result;
        }

        private static Matrix4x4 MatchProxy(Vector3 groundedBase, Quaternion rotation, Bounds proxy, Vector3 dimensions)
        {
            var scale = new Vector3(dimensions.x / proxy.size.x, dimensions.y / proxy.size.y, dimensions.z / proxy.size.z);
            var root = groundedBase - rotation * (Vector3.up * proxy.min.y * scale.y);
            return Matrix4x4.TRS(root, rotation, scale);
        }

        private static bool ReserveHorizonStem(Vector3 position, Dictionary<Vector2Int, List<Vector2>> stems)
        {
            const float spacing = MinimumTrunkSpacing;
            var point = new Vector2(position.x, position.z);
            var cell = new Vector2Int(Mathf.FloorToInt(point.x / spacing), Mathf.FloorToInt(point.y / spacing));
            for (var z = -1; z <= 1; z++)
            for (var x = -1; x <= 1; x++)
                if (stems.TryGetValue(cell + new Vector2Int(x, z), out var neighbors))
                    foreach (var neighbor in neighbors)
                        if ((point - neighbor).sqrMagnitude < spacing * spacing) return false;
            if (!stems.TryGetValue(cell, out var list)) stems.Add(cell, list = new List<Vector2>(2));
            list.Add(point);
            return true;
        }
    }
}
