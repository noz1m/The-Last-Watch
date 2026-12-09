using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ReserveWeather : MonoBehaviour
    {
        private static readonly int NorthCabin = Shader.PropertyToID("_NorthCabinWorldToLocal");
        private static readonly int SouthCabin = Shader.PropertyToID("_SouthCabinWorldToLocal");

        [SerializeField] private MeshRenderer rainfall;
        [SerializeField] private Transform northCabin;
        [SerializeField] private Transform southCabin;
        [SerializeField] private Renderer[] wetPanes;
        [SerializeField] private bool startsRaining = true;

        public bool IsRaining { get; private set; }
        internal ReserveFog Fog { get; private set; }

        private void Awake()
        {
            Fog = GetComponent<ReserveFog>();
            // The shader places the shared drop field around each rendering camera.
            rainfall.localBounds = new Bounds(Vector3.zero, new Vector3(2300f, 600f, 2300f));
            var properties = new MaterialPropertyBlock();
            rainfall.GetPropertyBlock(properties);
            properties.SetMatrix(NorthCabin, northCabin.worldToLocalMatrix);
            properties.SetMatrix(SouthCabin, southCabin.worldToLocalMatrix);
            rainfall.SetPropertyBlock(properties);
            SetRaining(startsRaining);
        }

        public void SetRaining(bool raining)
        {
            IsRaining = raining;
            rainfall.enabled = raining;
            foreach (var pane in wetPanes) pane.enabled = raining;
        }

        internal bool IsSheltered(Vector3 position) =>
            IsInsideCabin(northCabin, position) || IsInsideCabin(southCabin, position);

        private static bool IsInsideCabin(Transform cabin, Vector3 position)
        {
            // Match the sheltered bounds used to mask falling drops in ReserveRain.shader.
            var local = cabin.InverseTransformPoint(position);
            return Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z)) < 5.3f &&
                local.y > -.2f && local.y < 4.35f;
        }
    }
}
