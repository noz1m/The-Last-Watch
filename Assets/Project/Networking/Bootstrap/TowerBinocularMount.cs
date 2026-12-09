using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class TowerBinocularMount : MonoBehaviour
    {
        [SerializeField] private Transform view;
        public Transform View => view;
    }
}
