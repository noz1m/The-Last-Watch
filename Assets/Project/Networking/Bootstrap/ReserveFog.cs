using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ReserveFog : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Camera cctvCamera;
        [SerializeField] private Terrain terrain;
        [SerializeField] private ReserveDayNight lighting;
        [SerializeField, Min(.1f)] private float transitionSeconds = 8f;
        [SerializeField, Min(.001f)] private float extinctionPerMetre = .0042f;
        [SerializeField] private float groundLayerOffset = 24f;
        [SerializeField, Min(1f)] private float heightFalloff = 55f;
        [SerializeField] private Color dayScattering = new(.58f, .65f, .67f);
        [SerializeField] private Color nightScattering = new(.19f, .25f, .31f);

        private static readonly int WaterOptics = Shader.PropertyToID("_ReserveFogWaterOptics");
        private static readonly int WaterTint = Shader.PropertyToID("_ReserveFogWaterTint");
        internal static ReserveFog Active { get; private set; }
        public bool IsFogRequested { get; private set; }
        public float Strength => Mathf.SmoothStep(0f, 1f, blend);
        private float blend;
        private float fogBaseHeight;
        private bool waterFogActive;

        private void OnEnable()
        {
            Active = this;
            // Keep a denser layer over the lowlands, with a thinner haze above the treetops.
            fogBaseHeight = terrain.GetPosition().y + groundLayerOffset;
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
                ClearWaterFog();
            }
            blend = 0f;
            IsFogRequested = false;
        }

        public void Toggle() => IsFogRequested = !IsFogRequested;

        private void LateUpdate()
        {
            // Transparent freshwater is composited after the screen-space fog pass.
            if (Active != this) return;
            if (blend <= 0f)
            {
                ClearWaterFog();
                return;
            }
            Shader.SetGlobalVector(WaterOptics, Optics);
            Shader.SetGlobalColor(WaterTint, ScatteringColor);
            waterFogActive = true;
        }

        private void ClearWaterFog()
        {
            if (!waterFogActive) return;
            Shader.SetGlobalVector(WaterOptics, Vector4.zero);
            waterFogActive = false;
        }

        private void Update()
        {
            blend = Mathf.MoveTowards(blend, IsFogRequested ? 1f : 0f,
                Time.unscaledDeltaTime / Mathf.Max(.1f, transitionSeconds));
        }

        internal bool Affects(Camera camera) => camera == playerCamera || camera == cctvCamera;

        internal Vector4 Optics => new(extinctionPerMetre * Strength, fogBaseHeight, heightFalloff, 0f);

        internal Color ScatteringColor => lighting && lighting.IsNight ? nightScattering : dayScattering;
    }
}
