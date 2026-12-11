using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Reads Unity's WindZone and pushes wind parameters into the global shader
    /// properties used by ReserveFoliage.shader. Place on the same GameObject as
    /// (or alongside) the WindZone in the scene.
    /// If no WindZone is found it uses inspector fallback values.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ReserveWindDriver : MonoBehaviour
    {
        [Header("Fallback (used when no WindZone in scene)")]
        [SerializeField] [Range(0f, 1f)] private float fallbackStrength = 0.35f;
        [SerializeField] [Range(0.1f, 4f)] private float fallbackFrequency = 1.4f;

        [Header("Gust modulation")]
        [SerializeField] [Range(0f, 1f)] private float gustAmount = 0.4f;
        // Period of gust swell, seconds.
        [SerializeField] [Range(5f, 60f)] private float gustPeriod = 18f;

        private static readonly int StrengthId   = Shader.PropertyToID("_WindStrength");
        private static readonly int FrequencyId  = Shader.PropertyToID("_WindFrequency");
        private static readonly int GustId       = Shader.PropertyToID("_WindGust");

        private WindZone _zone;

        private void Awake() => _zone = FindAnyObjectByType<WindZone>();

        private void Update()
        {
            float strength, frequency;
            if (_zone != null)
            {
                float gust = _zone.windMain * Mathf.Abs(Mathf.Sin(Time.time / gustPeriod * Mathf.PI));
                strength  = Mathf.Clamp01(_zone.windMain + gust * _zone.windTurbulence);
                frequency = Mathf.Clamp(_zone.windPulseMagnitude + 1f, 0.3f, 4f);
            }
            else
            {
                float gust = Mathf.Abs(Mathf.Sin(Time.time / gustPeriod * Mathf.PI));
                strength  = fallbackStrength * (0.7f + 0.3f * gust);
                frequency = fallbackFrequency;
            }

            Shader.SetGlobalFloat(StrengthId,  strength);
            Shader.SetGlobalFloat(FrequencyId, frequency);
            Shader.SetGlobalFloat(GustId,      gustAmount);
        }
    }
}
