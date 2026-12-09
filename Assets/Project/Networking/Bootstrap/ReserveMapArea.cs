using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ReserveMapArea : MonoBehaviour
    {
        [SerializeField] private Terrain terrain;
        [SerializeField] private ReserveControlZone[] zones;

        public bool Contains(Vector3 position)
        {
            var local = position - terrain.GetPosition();
            var size = terrain.terrainData.size;
            return local.x >= 0f && local.x <= size.x &&
                   local.z >= 0f && local.z <= size.z &&
                   local.y >= -10f && local.y <= size.y + 50f;
        }

        public ReserveControlZone ZoneAt(Vector3 position)
        {
            foreach (var zone in zones)
                if (zone.Contains(position)) return zone;
            return null;
        }
    }
}
