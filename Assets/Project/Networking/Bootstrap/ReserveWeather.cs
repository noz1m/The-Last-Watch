using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Controls reserve weather states (Clear / Rain / Storm) while keeping full compatibility
    /// with the shared raindrop shader field, cabin shelter masking, wet window panes, and ReserveFog.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReserveWeather : MonoBehaviour
    {
        public enum State { Clear, Rain, Storm }

        private static readonly int NorthCabin = Shader.PropertyToID("_NorthCabinWorldToLocal");
        private static readonly int SouthCabin = Shader.PropertyToID("_SouthCabinWorldToLocal");
        private static readonly int WetnessId = Shader.PropertyToID("_GlobalWetness");

        [Header("Scene Rain & Shelter")]
        [SerializeField] private MeshRenderer rainfall;
        [SerializeField] private Transform northCabin;
        [SerializeField] private Transform southCabin;
        [SerializeField] private Renderer[] wetPanes;
        [SerializeField] private bool startsRaining = false;

        [Header("Rain VFX (P3)")]
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private Light rainLightingFlash;

        [Header("Fog")]
        [SerializeField] private ReserveFog _fog;

        [Header("Volumes")]
        [SerializeField] private Volume weatherVolume;

        [Header("Settings")]
        [SerializeField] private float transitionDuration = 4f;
        [Tooltip("How fast the ground gets wet (0-1 wetness shader property).")]
        [SerializeField] [Range(0f, 1f)] private float maxWetness = 0.72f;

        public State CurrentState { get; private set; } = State.Clear;
        private Coroutine _transition;
        private Coroutine _lightning;

        public ReserveFog Fog => _fog != null ? _fog : (_fog = GetComponent<ReserveFog>());
        public bool IsRaining => CurrentState != State.Clear;

        private void Awake()
        {
            if (_fog == null) _fog = GetComponent<ReserveFog>();
            if (rainfall == null) rainfall = GetComponent<MeshRenderer>();

            if (rainfall != null)
            {
                // The shader places the shared drop field around each rendering camera.
                rainfall.localBounds = new Bounds(Vector3.zero, new Vector3(2300f, 600f, 2300f));
                var properties = new MaterialPropertyBlock();
                rainfall.GetPropertyBlock(properties);
                if (northCabin != null) properties.SetMatrix(NorthCabin, northCabin.worldToLocalMatrix);
                if (southCabin != null) properties.SetMatrix(SouthCabin, southCabin.worldToLocalMatrix);
                rainfall.SetPropertyBlock(properties);
            }

            ApplyImmediate(startsRaining ? State.Rain : State.Clear);
        }

        private void OnDisable()
        {
            if (_transition != null) { StopCoroutine(_transition); _transition = null; }
            if (_lightning != null) { StopCoroutine(_lightning); _lightning = null; }
        }

        public void SetRaining(bool on) => SetWeather(on ? State.Rain : State.Clear);

        public void SetWeather(State target)
        {
            bool raining = target != State.Clear;
            ApplySurfaceRain(raining);

            if (target == CurrentState) return;
            CurrentState = target;

            if (_transition != null) StopCoroutine(_transition);
            if (_lightning != null) { StopCoroutine(_lightning); _lightning = null; }

            if (!isActiveAndEnabled)
            {
                ApplyImmediate(target);
                return;
            }

            _transition = StartCoroutine(TransitionTo(target));
        }

        public void SetClear() => SetWeather(State.Clear);
        public void SetRain() => SetWeather(State.Rain);
        public void SetStorm() => SetWeather(State.Storm);

        /// <summary>Returns true if the given world position is inside either watchtower cabin.</summary>
        public bool IsSheltered(Vector3 worldPos) =>
            IsInsideCabin(northCabin, worldPos) || IsInsideCabin(southCabin, worldPos);

        private static bool IsInsideCabin(Transform cabin, Vector3 position)
        {
            if (cabin == null) return false;
            // Match the sheltered bounds used to mask falling drops in ReserveRain.shader.
            var local = cabin.InverseTransformPoint(position);
            return Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z)) < 5.3f &&
                local.y > -0.2f && local.y < 4.35f;
        }

        private void ApplySurfaceRain(bool raining)
        {
            if (rainfall != null) rainfall.enabled = raining;
            if (wetPanes != null)
            {
                for (var i = 0; i < wetPanes.Length; i++)
                {
                    if (wetPanes[i] != null) wetPanes[i].enabled = raining;
                }
            }
        }

        private void ApplyImmediate(State target)
        {
            CurrentState = target;
            bool raining = target != State.Clear;
            ApplySurfaceRain(raining);
            Shader.SetGlobalFloat(WetnessId, raining ? maxWetness : 0f);

            if (weatherVolume != null)
                weatherVolume.weight = target == State.Clear ? 0f : (target == State.Storm ? 1f : 0.65f);

            if (rainParticles != null)
            {
                var em = rainParticles.emission;
                em.enabled = raining;
                em.rateOverTime = target == State.Clear ? 0f : (target == State.Rain ? 180f : 420f);
            }
        }

        private IEnumerator TransitionTo(State target)
        {
            float startWetness = Shader.GetGlobalFloat(WetnessId);
            float startVolumeWeight = weatherVolume != null ? weatherVolume.weight : 0f;
            float startEmission = rainParticles != null ? rainParticles.emission.rateOverTime.constant : 0f;

            float targetWetness = target == State.Clear ? 0f : maxWetness;
            float targetVolume = target == State.Clear ? 0f : (target == State.Storm ? 1f : 0.65f);
            float targetEmission = target == State.Clear ? 0f : (target == State.Rain ? 180f : 420f);

            float duration = Mathf.Max(0.05f, transitionDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                Shader.SetGlobalFloat(WetnessId, Mathf.Lerp(startWetness, targetWetness, t));
                if (weatherVolume != null)
                    weatherVolume.weight = Mathf.Lerp(startVolumeWeight, targetVolume, t);

                if (rainParticles != null)
                {
                    var em = rainParticles.emission;
                    em.enabled = true;
                    em.rateOverTime = Mathf.Lerp(startEmission, targetEmission, t);
                }

                yield return null;
            }

            Shader.SetGlobalFloat(WetnessId, targetWetness);
            if (weatherVolume != null) weatherVolume.weight = targetVolume;

            if (rainParticles != null)
            {
                var em = rainParticles.emission;
                em.enabled = target != State.Clear;
                em.rateOverTime = targetEmission;
            }

            if (target == State.Storm && rainLightingFlash != null)
                _lightning = StartCoroutine(LightningLoop());

            _transition = null;
        }

        private IEnumerator LightningLoop()
        {
            while (CurrentState == State.Storm)
            {
                yield return new WaitForSeconds(Random.Range(4f, 18f));
                if (CurrentState != State.Storm || rainLightingFlash == null) yield break;
                float intensity = rainLightingFlash.intensity;
                rainLightingFlash.intensity = 8f;
                yield return new WaitForSeconds(0.07f);
                rainLightingFlash.intensity = 0f;
                yield return new WaitForSeconds(0.09f);
                rainLightingFlash.intensity = 5f;
                yield return new WaitForSeconds(0.05f);
                rainLightingFlash.intensity = intensity;
            }
        }
    }
}
