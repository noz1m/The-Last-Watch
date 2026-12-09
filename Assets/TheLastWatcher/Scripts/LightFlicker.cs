using UnityEngine;

namespace TheLastWatcher
{
    /// <summary>Мерцание света костра / маяка вышки.</summary>
    [RequireComponent(typeof(Light))]
    public class LightFlicker : MonoBehaviour
    {
        public float baseIntensity = 2.5f;
        public float amplitude = 0.6f;
        public float speed = 6f;
        [Tooltip("Режим маяка: плавное мигание вместо мерцания огня")]
        public bool beacon = false;

        Light _light;
        float _seed;

        void Awake()
        {
            _light = GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed + _seed;
            float k = beacon
                ? Mathf.Clamp01(Mathf.Sin(t) * 0.5f + 0.5f)
                : Mathf.PerlinNoise(t, _seed) * 2f - 1f;
            _light.intensity = beacon ? baseIntensity * k : baseIntensity + k * amplitude;
        }
    }
}
