using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Companion to ReserveDayNight. Fade the "Night Color Volume" in/out when night toggles.
    /// Add this component on the same GameObject as ReserveDayNight, then assign the volume
    /// that P1_NightColorGrading created ("Night Color Volume" in the scene).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ReserveDayNight))]
    public sealed class ReserveNightVolume : MonoBehaviour
    {
        [SerializeField] private Volume nightVolume;
        [SerializeField] [Range(0.1f, 4f)] private float fadeDuration = 1.2f;

        private ReserveDayNight _dayNight;
        private bool _lastNight;
        private Coroutine _fade;

        private void Awake()
        {
            _dayNight = GetComponent<ReserveDayNight>();
        }

        private void Start()
        {
            _lastNight = _dayNight.IsNight;
            if (nightVolume != null)
                nightVolume.weight = _lastNight ? 1f : 0f;
        }

        private void LateUpdate()
        {
            if (nightVolume == null) return;
            bool now = _dayNight.IsNight;
            if (now == _lastNight) return;
            _lastNight = now;
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeVolume(now ? 1f : 0f));
        }

        private IEnumerator FadeVolume(float target)
        {
            float start = nightVolume.weight;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                nightVolume.weight = Mathf.Lerp(start, target, elapsed / fadeDuration);
                yield return null;
            }
            nightVolume.weight = target;
            _fade = null;
        }
    }
}
