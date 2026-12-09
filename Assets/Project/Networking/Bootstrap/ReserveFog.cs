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
        [SerializeField, Min(.001f)] private float extinctionPerMetre = .011f;
        [SerializeField] private float groundLayerOffset = 45f;
        [SerializeField, Min(1f)] private float heightFalloff = 65f;
        [SerializeField, Min(1f)] private float denseViewDistance = 650f;
        [SerializeField] private Color dayScattering = new(.69f, .76f, .79f);
        [SerializeField] private Color nightScattering = new(.28f, .36f, .47f);

        private static readonly int WaterOptics = Shader.PropertyToID("_ReserveFogWaterOptics");
        private static readonly int WaterTint = Shader.PropertyToID("_ReserveFogWaterTint");
        internal static ReserveFog Active { get; private set; }
        public bool IsFogRequested { get; private set; }
        public float Strength => Mathf.SmoothStep(0f, 1f, blend);
        private float blend;
        private float clearViewDistance;
        private float fogBaseHeight;
        private bool waterFogActive;

        private void OnEnable()
        {
            Active = this;
            clearViewDistance = playerCamera.farClipPlane;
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
            if (playerCamera) playerCamera.farClipPlane = clearViewDistance;
            blend = 0f;
            IsFogRequested = false;
        }

        internal void Toggle() => IsFogRequested = !IsFogRequested;

        private void LateUpdate()
        {
            // Transparent freshwater is composited after the screen-space fog pass.
            if (Active != this) return;
            if (blend <= 0f)
            {
                ClearWaterFog();
                return;
            }
            Shader.SetGlobalVector(WaterOptics, Optics(cctvCamera));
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
            var next = Mathf.MoveTowards(blend, IsFogRequested ? 1f : 0f,
                Time.unscaledDeltaTime / Mathf.Max(.1f, transitionSeconds));
            if (next == blend) return;
            blend = next;
            // Only cull more aggressively once the fog can hide the distant terrain edge.
            var clipBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, blend));
            playerCamera.farClipPlane = Mathf.Lerp(clearViewDistance,
                Mathf.Min(clearViewDistance, denseViewDistance), clipBlend);
        }

        internal bool Affects(Camera camera) => camera == playerCamera || camera == cctvCamera;

        internal Vector4 Optics(Camera camera) =>
            new(extinctionPerMetre * Strength, fogBaseHeight, heightFalloff, camera == cctvCamera ? 4f : 6f);

        internal Color ScatteringColor => lighting && lighting.IsNight ? nightScattering : dayScattering;
    }
}
