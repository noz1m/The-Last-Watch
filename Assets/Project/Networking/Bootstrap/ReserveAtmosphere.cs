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

    void OnEnable()
    {
        RefreshCam();
        if (_dayNight == null) _dayNight = FindAnyObjectByType<ReserveDayNight>();
    }

    void RefreshCam()
    {
        var c = Camera.main;
        _camT = c != null ? c.transform : null;
    }

    void LateUpdate()
    {
        if (_camT == null) { RefreshCam(); return; }
        if (_dayNight == null) _dayNight = FindAnyObjectByType<ReserveDayNight>();

        transform.position = Vector3.MoveTowards(
            transform.position, _camT.position, k_FollowSpeed * Time.deltaTime);

        bool night = IsNight();
        SetRate(_leaves,    night ? 0f : k_LeafRate);
        SetRate(_pollen,    night ? 0f : k_PollenRate);
        SetRate(_fireflies, night ? k_FireflyRate : 0f);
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
