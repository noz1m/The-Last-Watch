using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Gaze-directed dynamic quality system (non-VR foveated analogue):
    ///
    ///   • When the camera is stationary or moving slowly the LOD Bias is raised to
    ///     its maximum — every object in the view frustum renders at the highest
    ///     available LOD and mipmap level.
    ///
    ///   • When the camera rotates fast (pan, turn) the bias drops so the GPU budget
    ///     is used for throughput rather than sub-pixel detail the player cannot see
    ///     during motion blur.
    ///
    ///   • A centre-screen raycast each frame writes the gaze hit point to the global
    ///     shader property _FocusWorldPoint (+ _FocusRadius).  Shaders can read this
    ///     to boost local detail (caustics, wave octaves, AO strength) exactly where
    ///     the player is looking, while the periphery stays cheaper.
    ///
    ///   • Shadow distance scales with camera pitch: looking straight ahead gives full
    ///     distance; looking at the sky wastes shadow maps so they shrink automatically.
    ///
    ///   • Mipmap streaming is configured once at Awake: Unity's built-in streamer then
    ///     keeps the highest-resolution mips loaded for objects that occupy more screen
    ///     area, without any per-frame script overhead.
    ///
    /// Attach to any persistent scene object (e.g. GameCompositionRoot or Weather System).
    /// No serialised references required; everything is found at runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReserveFoveatedRenderer : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("LOD Bias")]
        [SerializeField, Range(1f, 4f)]
        private float gazeLodBias = 2.8f;      // stationary / slow gaze: maximum detail

        [SerializeField, Range(0.5f, 2f)]
        private float motionLodBias = 1.1f;    // fast rotation: save GPU

        [SerializeField, Range(1f, 30f)]
        private float motionThreshold = 8f;    // deg/s above which we start reducing bias

        [SerializeField, Range(0.5f, 5f)]
        private float adaptSpeed = 2.0f;       // bias lerp speed

        [Header("Shadow Distance")]
        [SerializeField]
        private bool dynamicShadowDistance = true;

        [SerializeField, Range(20f, 200f)]
        private float maxShadowDistance = 110f; // horizon view

        [SerializeField, Range(10f, 80f)]
        private float minShadowDistance = 25f;  // sky view — wasted

        [Header("Focus Raycast")]
        [SerializeField]
        private bool gazeRaycast = true;

        [SerializeField, Range(10f, 500f)]
        private float gazeMaxDistance = 350f;

        [SerializeField, Range(2f, 40f)]
        private float focusRadiusNear = 6f;    // radius at close range

        [SerializeField, Range(10f, 80f)]
        private float focusRadiusFar = 28f;    // radius at max range

        [Header("Mip Streaming")]
        [SerializeField]
        private bool enableMipStreaming = true;

        [SerializeField, Range(64, 1024)]
        private int mipmapRenderersPerFrame = 512;

        [SerializeField, Range(0, 4)]
        private int mipmapMaxReduction = 1;    // allow stripping at most 1 mip level on periphery

        // ── Shader IDs ─────────────────────────────────────────────────────────────

        private static readonly int IdFocusPoint  = Shader.PropertyToID("_FocusWorldPoint");
        private static readonly int IdFocusRadius = Shader.PropertyToID("_FocusRadius");
        private static readonly int IdGazeBias    = Shader.PropertyToID("_GazeLodBias");

        // ── State ──────────────────────────────────────────────────────────────────

        private Camera     _cam;
        private float      _currentBias;
        private Vector3    _lastForward;
        private float      _angularVelocitySmooth;
        private Vector3    _currentFocusPoint;

        // ── Unity Lifecycle ────────────────────────────────────────────────────────

        private void Awake()
        {
            _cam = Camera.main;
            _currentBias = gazeLodBias;
            ApplyBias(_currentBias);
            ConfigureMipStreaming();
        }

        private void OnEnable()
        {
            if (_cam) _lastForward = _cam.transform.forward;
            _currentFocusPoint = transform.position + Vector3.forward * 50f;
        }

        private void Update()
        {
            if (!_cam) { _cam = Camera.main; return; }
            var dt = Time.deltaTime;

            // ── Measure angular velocity (degrees / second) ──────────────────────
            var forward  = _cam.transform.forward;
            var angleDeg = Vector3.Angle(_lastForward, forward);
            _lastForward = forward;
            _angularVelocitySmooth = Mathf.Lerp(
                _angularVelocitySmooth,
                angleDeg / Mathf.Max(dt, 0.001f),
                adaptSpeed * dt);

            // ── Adapt LOD Bias ───────────────────────────────────────────────────
            var t      = Mathf.Clamp01(_angularVelocitySmooth / motionThreshold);
            var target = Mathf.Lerp(gazeLodBias, motionLodBias, t * t);  // quadratic: more aggressive reduction
            _currentBias = Mathf.Lerp(_currentBias, target, adaptSpeed * dt);
            ApplyBias(_currentBias);

            // ── Gaze Raycast ─────────────────────────────────────────────────────
            if (gazeRaycast)
                UpdateFocusPoint(forward, t);

            // ── Dynamic Shadow Distance ──────────────────────────────────────────
            if (dynamicShadowDistance)
                UpdateShadowDistance(forward, t, dt);
        }

        private void OnDisable()
        {
            // Restore safe defaults so the editor and other scenes are unaffected.
            QualitySettings.lodBias      = 1f;
            QualitySettings.shadowDistance = maxShadowDistance;
            Shader.SetGlobalVector(IdFocusPoint,  Vector3.zero);
            Shader.SetGlobalFloat(IdFocusRadius, 20f);
            Shader.SetGlobalFloat(IdGazeBias,    1f);
        }

        // ── Private Helpers ────────────────────────────────────────────────────────

        private void ApplyBias(float bias)
        {
            QualitySettings.lodBias = bias;
            Shader.SetGlobalFloat(IdGazeBias, bias);
        }

        private void UpdateFocusPoint(Vector3 forward, float motionT)
        {
            if (Physics.Raycast(_cam.transform.position, forward, out var hit, gazeMaxDistance))
            {
                // Smooth focus point: snaps fast when stationary, lags during motion
                // so periphery blur does not expose a stale sharp focus patch.
                var snapSpeed = Mathf.Lerp(12f, 2f, motionT);
                _currentFocusPoint = Vector3.Lerp(_currentFocusPoint, hit.point, snapSpeed * Time.deltaTime);

                // Radius grows with distance so it always covers a useful screen area.
                var distNorm = Mathf.Clamp01(hit.distance / gazeMaxDistance);
                var radius   = Mathf.Lerp(focusRadiusNear, focusRadiusFar, distNorm);

                Shader.SetGlobalVector(IdFocusPoint,  _currentFocusPoint);
                Shader.SetGlobalFloat(IdFocusRadius, radius);
            }
            else
            {
                // No terrain hit (looking at sky): push focus point far away.
                var skyPoint = _cam.transform.position + forward * gazeMaxDistance;
                _currentFocusPoint = Vector3.Lerp(_currentFocusPoint, skyPoint, 3f * Time.deltaTime);
                Shader.SetGlobalVector(IdFocusPoint,  _currentFocusPoint);
                Shader.SetGlobalFloat(IdFocusRadius, focusRadiusFar);
            }
        }

        private void UpdateShadowDistance(Vector3 forward, float motionT, float dt)
        {
            // Looking upward → sky in view → shadow maps wasted on empty space → shrink.
            var upwardness  = Mathf.Clamp01(forward.y);                        // 0=horizon, 1=straight up
            var distFactor  = Mathf.Lerp(1f, 0.22f, upwardness);              // sky view: 22 % of max
            var motionFactor = Mathf.Lerp(1f, 0.65f, motionT);               // fast rotation: 65 % of max
            var distTarget   = maxShadowDistance * distFactor * motionFactor;
            distTarget       = Mathf.Max(distTarget, minShadowDistance);

            QualitySettings.shadowDistance = Mathf.Lerp(
                QualitySettings.shadowDistance, distTarget, adaptSpeed * dt);
        }

        private void ConfigureMipStreaming()
        {
            if (!enableMipStreaming) return;
            QualitySettings.streamingMipmapsActive           = true;
            QualitySettings.streamingMipmapsAddAllCameras    = true;
            QualitySettings.streamingMipmapsRenderersPerFrame = mipmapRenderersPerFrame;
            QualitySettings.streamingMipmapsMaxLevelReduction = mipmapMaxReduction;
            // Memory budget: Unity automatically reclaims mips for off-screen objects.
            // The budget is set once; streaming keeps the highest resident mips
            // for objects that cover the most screen area.
        }
    }
}
