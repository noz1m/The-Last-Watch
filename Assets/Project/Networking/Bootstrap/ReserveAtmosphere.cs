using TheLastWatch.Networking.Bootstrap;
using UnityEngine;

/// Runtime atmospheric particle driver.
/// Follows the main camera; switches between leaf/pollen (day) and firefly (night) modes.
[DisallowMultipleComponent]
public sealed class ReserveAtmosphere : MonoBehaviour
{
    [SerializeField] ParticleSystem _leaves;
    [SerializeField] ParticleSystem _pollen;
    [SerializeField] ParticleSystem _fireflies;

    const float k_FollowSpeed  = 55f;   // m/s snap to camera
    const float k_LeafRate     = 8f;
    const float k_PollenRate   = 22f;
    const float k_FireflyRate  = 1.5f;

    Transform _camT;
    ReserveDayNight _dayNight;
    bool _dayNightChecked;
    int _appliedNight = -1;

    void OnEnable()
    {
        RefreshCam();
        _dayNightChecked = false;
        _appliedNight = -1;
        if (_dayNight == null) { _dayNight = FindAnyObjectByType<ReserveDayNight>(); _dayNightChecked = true; }
    }

    void RefreshCam()
    {
        var c = Camera.main;
        _camT = c != null ? c.transform : null;
    }

    void LateUpdate()
    {
        if (_camT == null) { RefreshCam(); return; }
        if (!_dayNightChecked) { _dayNight = FindAnyObjectByType<ReserveDayNight>(); _dayNightChecked = true; }

        transform.position = Vector3.MoveTowards(
            transform.position, _camT.position, k_FollowSpeed * Time.deltaTime);

        int night = IsNight() ? 1 : 0;
        if (night != _appliedNight)
        {
            _appliedNight = night;
            bool isNight = night == 1;
            SetRate(_leaves,    isNight ? 0f : k_LeafRate);
            SetRate(_pollen,    isNight ? 0f : k_PollenRate);
            SetRate(_fireflies, isNight ? k_FireflyRate : 0f);
        }
    }

    bool IsNight()
    {
        if (_dayNight != null) return _dayNight.IsNight;
        var sun = RenderSettings.sun;
        return sun != null && sun.transform.forward.y > 0.08f;
    }

    static void SetRate(ParticleSystem ps, float rate)
    {
        if (ps == null) return;
        var e = ps.emission;
        e.rateOverTime = rate;
    }
}
