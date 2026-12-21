using UnityEngine;
using UnityEngine.Audio;

namespace TheLastWatch.Networking.Bootstrap
{
    internal enum Bus { Master, Radio, Ambient, SFX, UI }

    // Sources keep their local distance, weather and animation envelopes.
    internal sealed class WatchAudio : MonoBehaviour
    {
        internal static readonly string[] Names = System.Enum.GetNames(typeof(Bus));
        private static AudioMixer mixer;
        private static readonly AudioMixerGroup[] groups = new AudioMixerGroup[Names.Length];
        private readonly float[] gains = new float[Names.Length];
        private readonly float[] targets = new float[Names.Length];
        private readonly float[] levels = new float[Names.Length];
        private readonly bool[] muted = new bool[Names.Length];
        private AudioSource preview;
        private AudioClip tick;
        private float nextTick;
        private bool dirty;

        internal static void Route(AudioSource source, Bus bus)
        {
            if (!mixer) mixer = Resources.Load<AudioMixer>("Watch");
            int i = (int)bus;
            if (!groups[i]) groups[i] = mixer.FindMatchingGroups(Names[i])[0];
            source.outputAudioMixerGroup = groups[i];
        }

        internal static float Default(int i) => i == (int)Bus.Radio ? .7f : 1f;
        internal float Level(int i) => levels[i];
        internal bool Muted(int i) => muted[i];
        private static string Preference(int i) => "Reserve" + Names[i] + "Volume";

        private void Awake()
        {
            preview = gameObject.AddComponent<AudioSource>();
            preview.playOnAwake = false;
            preview.ignoreListenerPause = true;
            Route(preview, Bus.UI);
            var samples = new float[2400];
            for (int j = 0; j < samples.Length; j++)
                samples[j] = .12f * Mathf.Sin(2 * Mathf.PI * 740 * j / 48000) * Mathf.Sin(Mathf.PI * j / samples.Length);
            tick = AudioClip.Create("Level check", samples.Length, 1, 48000, false);
            tick.SetData(samples, 0);
            for (int i = 0; i < Names.Length; i++)
            {
                levels[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(Preference(i), Default(i)));
                muted[i] = PlayerPrefs.GetInt(Preference(i) + "Muted") == 1;
                gains[i] = targets[i] = muted[i] ? 0 : levels[i];
                Apply(i);
            }
        }

        internal void Set(int i, float level, bool mute, bool audition = true)
        {
            levels[i] = level;
            muted[i] = mute;
            targets[i] = mute ? 0 : level;
            PlayerPrefs.SetFloat(Preference(i), level);
            PlayerPrefs.SetInt(Preference(i) + "Muted", mute ? 1 : 0);
            dirty = true;
            if (!audition || mute || Time.unscaledTime < nextTick) return;
            Route(preview, (Bus)i);
            preview.PlayOneShot(tick);
            nextTick = Time.unscaledTime + .12f;
        }

        private void Update()
        {
            for (int i = 0; i < Names.Length; i++)
            {
                if (gains[i] == targets[i]) continue;
                gains[i] = Mathf.MoveTowards(gains[i], targets[i], Time.unscaledDeltaTime * 10f);
                Apply(i);
            }
        }

        private void Apply(int i)
        {
            float db = 20 * Mathf.Log10(Mathf.Max(.0001f, gains[i]));
            if (!mixer.SetFloat(Names[i], db)) Debug.LogError("Missing mixer parameter " + Names[i]);
        }

        private void OnDestroy()
        {
            if (dirty) PlayerPrefs.Save();
            if (tick) Destroy(tick);
        }
    }
}
