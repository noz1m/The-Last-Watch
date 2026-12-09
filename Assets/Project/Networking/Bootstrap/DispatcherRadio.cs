using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class DispatcherRadio : MonoBehaviour
    {
        private static readonly string[] Calls = { "Radio check", "Report station status", "Stand by" };
        private static readonly string[] Replies = { "Copy. I hear you clearly.", "Station on duty. No change to report.", "Copy. Standing by." };
        [SerializeField] private DispatcherStations stations;
        [SerializeField] private ReserveCoopSession coop;

        private bool open;
        private string latest = "Канал готов к связи.";
        private string outgoing;
        public string LatestMessage => latest;
        public float Volume { get; set; } = .7f;
        internal bool UsesOperationsHud { get; set; }
        private AudioSource toneSource;
        private AudioClip tone;

        private void PlayReceiveTone()
        {
            if (!tone)
            {
                const int sampleRate = 22050;
                var samples = new float[2646];
                for (var i = 0; i < samples.Length; i++)
                {
                    var t = i / (float)sampleRate;
                    samples[i] = .16f * Mathf.Sin(t * Mathf.PI * 2 * (i < samples.Length / 2 ? 650 : 970)) *
                        Mathf.Sin(i * Mathf.PI / samples.Length);
                }
                tone = AudioClip.Create("Radio receive", samples.Length, 1, sampleRate, false);
                tone.SetData(samples, 0);
                toneSource = gameObject.AddComponent<AudioSource>();
                toneSource.playOnAwake = false;
                toneSource.ignoreListenerPause = true;
            }
            toneSource.PlayOneShot(tone, Volume);
        }

        private void OnDestroy()
        {
            if (tone) Destroy(tone);
        }

        public bool SendCall(int code)
        {
            if (code < 0 || code >= Calls.Length) return false;
            if (coop.PlayingOnline || coop.HasConnectionAttempt)
            {
                if (!coop.SendRadio(code))
                {
                    latest = coop.Connected ? "Radio busy. Try again in a moment." : "Waiting for the other dispatcher to connect.";
                    return false;
                }
            }
            else
            {
                latest = OtherTower + ": " + Replies[code];
                PlayReceiveTone();
            }
            outgoing = "You: " + Calls[code];
            return true;
        }

        internal bool Receive(int code)
        {
            if (code < 0 || code >= Calls.Length) return false;
            latest = OtherTower + ": " + Calls[code];
            open = true;
            PlayReceiveTone();
            return true;
        }

        private TowerId OtherTower => stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North;

        private void OnGUI()
        {
            if (!open || UsesOperationsHud) return;
            var width = Mathf.Min(330f, Screen.width - 32f);
            if (width <= 0f) return;
            GUILayout.BeginArea(new Rect(16f, Mathf.Max(12f, (Screen.height - 175f) * .5f), width, 180f), GUI.skin.box);
            GUILayout.Label("RADIO  /  " + OtherTower + " tower    [R close]");
            if (!string.IsNullOrEmpty(outgoing)) GUILayout.Label(outgoing);
            GUILayout.Label(latest);
            for (var index = 0; index < Calls.Length; index++)
                if (GUILayout.Button($"F{index + 6}  {Calls[index]}")) SendCall(index);
            GUILayout.EndArea();
        }
    }
}
