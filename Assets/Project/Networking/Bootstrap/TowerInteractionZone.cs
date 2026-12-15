using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    public sealed class TowerInteractionZone : MonoBehaviour
    {
        internal enum DeviceType
        {
            // Values are serialized in both tower scenes.
            Floodlights = 0,
            DeskTransceiver = 1,
            MessageReceiver = 2,
            Binoculars = 3,
            StatusPanel = 4,
            PowerPanel = 5
        }

        [SerializeField] private DeviceType device;
        [SerializeField, Range(0, TowerSpotlights.Count - 1)] private int spotlightIndex;
        private BoxCollider trigger;

        internal DeviceType Device => device;
        internal int SpotlightIndex => spotlightIndex;
        internal Vector3 Center => transform.TransformPoint(trigger.center);

        private void Awake() => trigger = GetComponent<BoxCollider>();

        /// <summary>Sets the device of a zone built at runtime (scene zones are configured in the inspector).</summary>
        internal void Configure(DeviceType type) => device = type;

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

        // Sample the player's body center so teleports and disabled controllers need no trigger callbacks.
        internal bool Contains(Vector3 point) =>
            isActiveAndEnabled && trigger.enabled && trigger.isTrigger &&
            (trigger.ClosestPoint(point) - point).sqrMagnitude < .000001f;
    }
}
