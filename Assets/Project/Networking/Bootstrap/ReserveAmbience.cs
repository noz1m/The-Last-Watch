using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ReserveWeather))]
    public sealed class ReserveAmbience : MonoBehaviour
    {
        [SerializeField] private ReserveDayNight lighting;
        [SerializeField] private AudioListener listener;
        [SerializeField] private Terrain terrain;
        [Header("Seamless stereo recordings")]
        [SerializeField] private AudioClip windAndLeaves;
        [SerializeField] private AudioClip daytimeBirds;
        [SerializeField] private AudioClip nightInsects;
        [SerializeField] private AudioClip rainOnLeaves;
        [Header("Short mono recordings for 3D playback")]
        [SerializeField] private AudioClip[] birdCalls;
        [SerializeField] private AudioClip[] nightCalls;
        [SerializeField] private AudioClip[] animalCalls;
        [SerializeField, Min(.1f)] private float fadeSeconds = 4f;
        [SerializeField, Range(0f, 1f)] private float gain = .8f;

        internal AudioClip BirdRecording(int voice)
        {
            if (voice == 1 && nightCalls is { Length: > 0 }) return nightCalls[0];
            if (voice is 2 or 3 && birdCalls is { Length: > 0 }) return birdCalls[(voice-2)%birdCalls.Length];
            return null;
        }

        private const int WildlifeVoices = 3;
        private const float Silent = .001f;

        private sealed class Voice
        {
            public AudioSource Source;
            public AudioLowPassFilter Filter;
            public float Gain;
            public Habitat Habitat;
        }

        private enum Habitat { Day, Night, Both }
        private ReserveWeather weather;
        private Voice wind, birds, insects, rain;
        private Voice[] wildlife;
        private float nightBlend, rainBlend, cabinBlend;
        private float nextBird, nextAnimal, nextNightCall;

        private void Awake()
        {
            weather = GetComponent<ReserveWeather>();
            // The wide stereo beds keep the forest present across the map. Calls use a small
            // pool of mono point sources and keep their world position until playback ends.
            wind = CreateVoice("Wind and foliage", windAndLeaves, true);
            birds = CreateVoice("Daytime birds", daytimeBirds, true);
            insects = CreateVoice("Night insects", nightInsects, true);
            rain = CreateVoice("Rain on leaves", rainOnLeaves, true);
            wildlife = new Voice[WildlifeVoices];
            for (var i = 0; i < wildlife.Length; i++)
                wildlife[i] = CreateVoice("Wildlife voice " + (i + 1), null, false);
        }

        private void OnEnable()
        {
            var now = Time.unscaledTime;
            nextBird = now + Random.Range(2f, 6f);
            nextNightCall = now + Random.Range(5f, 12f);
            nextAnimal = now + Random.Range(8f, 22f);
        }

        private void OnDisable()
        {
            if (wildlife == null) return;
            wind.Source.Stop();
            birds.Source.Stop();
            insects.Source.Stop();
            rain.Source.Stop();
            foreach (var voice in wildlife) voice.Source.Stop();
        }

        private void Update()
        {
            if (!listener || !listener.isActiveAndEnabled) return;
            var delta = Time.unscaledDeltaTime;
            var step = delta / Mathf.Max(.1f, fadeSeconds);
            nightBlend = Mathf.MoveTowards(nightBlend, lighting && lighting.IsNight ? 1f : 0f, step);
            rainBlend = Mathf.MoveTowards(rainBlend, weather.IsRaining ? 1f : 0f, step);
            var ear = listener.transform.position;
            cabinBlend = Mathf.MoveTowards(cabinBlend, weather.IsSheltered(ear) ? 1f : 0f, delta * 2f);
            var outdoors = Mathf.Lerp(1f, .55f, cabinBlend) * gain;
            var cutoff = Mathf.Lerp(22000f, 1800f, cabinBlend);

            // A slow gust modulates the unobtrusive bed without changing the pitch of calls.
            var gust = Mathf.PerlinNoise(Time.unscaledTime * .075f, .42f);
            MixBed(wind, (.16f + gust * .17f + rainBlend * .05f) * outdoors, cutoff, delta);
            MixBed(birds, .24f * Activity(Habitat.Day) * outdoors, cutoff, delta);
            MixBed(insects, .29f * Activity(Habitat.Night) * outdoors, cutoff, delta);
            MixBed(rain, .45f * rainBlend * outdoors, Mathf.Lerp(22000f, 3100f, cabinBlend), delta);

            var now = Time.unscaledTime;
            Schedule(ref nextBird, now, birdCalls, Habitat.Day, 6f, 16f, ear);
            Schedule(ref nextNightCall, now, nightCalls, Habitat.Night, 19f, 46f, ear);
            Schedule(ref nextAnimal, now, animalCalls, Habitat.Both, 15f, 35f, ear);
            foreach (var voice in wildlife)
            {
                if (!voice.Source.isPlaying) continue;
                voice.Source.volume = voice.Gain * Activity(voice.Habitat) * outdoors;
                voice.Filter.cutoffFrequency = cutoff;
            }
        }

        private float Activity(Habitat habitat) => habitat switch
        {
            Habitat.Day => (1f - nightBlend) * Mathf.Lerp(1f, .04f, rainBlend),
            Habitat.Night => nightBlend * Mathf.Lerp(1f, .22f, rainBlend),
            _ => Mathf.Lerp(1f, .38f, rainBlend)
        };

        private void Schedule(ref float next, float now, AudioClip[] clips, Habitat habitat,
            float minInterval, float maxInterval, Vector3 ear)
        {
            if (now < next || clips == null || clips.Length == 0) return;
            if (Activity(habitat) < .28f)
            {
                next = now + Random.Range(2f, 5f);
                return;
            }

            next = now + Random.Range(minInterval, maxInterval);
            foreach (var voice in wildlife)
            {
                if (voice.Source.isPlaying) continue;
                var clip = clips[Random.Range(0, clips.Length)];
                if (!clip) return;
                voice.Habitat = habitat;
                voice.Gain = Random.Range(.32f, .56f);
                voice.Source.transform.position = PickPosition(ear, habitat);
                voice.Source.clip = clip;
                voice.Source.pitch = Random.Range(.92f, 1.08f);
                voice.Source.volume = 0f;
                voice.Source.Play();
                return;
            }
        }

        private Vector3 PickPosition(Vector3 ear, Habitat habitat)
        {
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            var angle = Random.Range(0f, Mathf.PI * 2f);
            var radius = Random.Range(18f, 55f);
            var point = ear + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            point.x = Mathf.Clamp(point.x, origin.x + 1f, origin.x + size.x - 1f);
            point.z = Mathf.Clamp(point.z, origin.z + 1f, origin.z + size.z - 1f);
            var height = habitat == Habitat.Both ? .6f : Random.Range(5f, 13f);
            point.y = terrain.SampleHeight(point) + origin.y + height;
            return point;
        }

        private static void MixBed(Voice voice, float volume, float cutoff, float delta)
        {
            var source = voice.Source;
            // Keep silent layers stopped. Every restart uses a fresh offset within the loop.
            if (!source.clip) return;
            source.volume = Mathf.MoveTowards(source.volume, volume, delta * .28f);
            voice.Filter.cutoffFrequency = cutoff;
            if (source.volume > Silent && !source.isPlaying)
            {
                source.timeSamples = Random.Range(0, source.clip.samples);
                source.Play();
            }
            else if (source.volume <= Silent && source.isPlaying)
                source.Stop();
        }

        private Voice CreateVoice(string label, AudioClip clip, bool loop)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var source = node.AddComponent<AudioSource>();
            WatchAudio.Route(source, Bus.Ambient);
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.volume = 0f;
            source.spatialBlend = loop ? 0f : 1f;
            source.dopplerLevel = 0f;
            source.priority = loop ? 160 : 176;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 8f;
            source.maxDistance = 100f;
            var filter = node.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 22000f;
            return new Voice { Source = source, Filter = filter };
        }
    }
}
