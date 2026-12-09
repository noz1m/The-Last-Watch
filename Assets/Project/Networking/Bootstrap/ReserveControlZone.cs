using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed class ReserveControlZone : MonoBehaviour
    {
        [SerializeField] private TowerId tower;
        [SerializeField] private string sectorId;
        [SerializeField, Min(1f)] private float radius = 120f;

        public TowerId Tower => tower;
        public string SectorId => sectorId;
        public float Radius => radius;

        public bool Contains(Vector3 position)
        {
            var offset = position - transform.position;
            return offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = tower == TowerId.North ? Color.cyan : new Color(1f, .55f, .18f);
            var previous = transform.position + Vector3.right * radius;
            for (var i = 1; i <= 48; i++)
            {
                var angle = i * 2f * Mathf.PI / 48f;
                var next = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
