using UnityEngine;

namespace TheLastWatcher
{
    public enum MapPOIType
    {
        LookoutTower,
        RangerBase,
        FireStation,
        RescueStation,
        Clinic,
        HunterLodge,
        Motel,
        GasStation,
        Store,
        Helipad,
        Campsite,
        CCTV,
        Bridge,
        Lake,
        PlayerSpawn
    }

    /// <summary>
    /// Точка интереса на карте. Генератор ставит этот компонент на каждую локацию,
    /// чтобы UI-карта, миникарта, квесты и система камер могли найти их через FindObjectsOfType.
    /// </summary>
    public class MapPOI : MonoBehaviour
    {
        public MapPOIType type;
        public string nameRu;
        public string nameEn;
        [Tooltip("Территория: A = Север, B = Юг, 0 = центр")]
        public string territory = "";

        /// <summary>Позиция объекта в UV карты (0..1) относительно террейна. Удобно для 2D-миникарты.</summary>
        public Vector2 GetMapUV(Terrain terrain)
        {
            if (terrain == null || terrain.terrainData == null) return Vector2.zero;
            Vector3 local = transform.position - terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            return new Vector2(local.x / size.x, local.z / size.z);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor();
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 2f, type == MapPOIType.CCTV ? 1.5f : 8f);
        }

        void OnDrawGizmosSelected()
        {
            UnityEditor.Handles.Label(transform.position + Vector3.up * 12f, string.IsNullOrEmpty(nameRu) ? name : nameRu);
        }

        Color GizmoColor()
        {
            switch (type)
            {
                case MapPOIType.LookoutTower: return new Color(1f, 0.55f, 0.1f);
                case MapPOIType.Campsite: return new Color(0.2f, 0.9f, 0.3f);
                case MapPOIType.CCTV: return Color.red;
                case MapPOIType.PlayerSpawn: return Color.cyan;
                default: return Color.yellow;
            }
        }
#endif
    }
}
