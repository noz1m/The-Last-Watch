using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class DispatcherRadio : MonoBehaviour
    {
        private static readonly string[] Calls = { "⟦dispatcherRadio.radio_check⟧", "⟦dispatcherRadio.report_status⟧", "⟦dispatcherRadio.stay_in_touch⟧" };
        private static readonly string[] Replies = { "⟦dispatcherRadio.copy_loud_and_clear⟧", "⟦dispatcherRadio.post_online_no_change⟧", "⟦dispatcherRadio.copy_standing_by⟧" };
        [SerializeField] private DispatcherStations stations;
        [SerializeField] private ReserveCoopSession coop;

        private bool open;
        private string latest = "⟦dispatcherRadio.channel_ready⟧";
        private string outgoing;
        public string LatestMessage => latest;
        /// <summary>Who spoke last ("" for channel status lines such as "busy").</summary>
        public string LatestFrom { get; private set; } = "";
        /// <summary>What was said, without the sender prefix.</summary>
        public string LatestBody { get; private set; } = "⟦dispatcherRadio.channel_ready⟧";
        /// <summary>Grows by one with every new line on the channel, so a HUD can tell a new message from a repeat.</summary>
        public int MessageSerial { get; private set; }
        internal bool UsesOperationsHud { get; set; }
        private AudioSource toneSource;
        private AudioClip tone;

        internal void PlayReceiveTone()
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
                WatchAudio.Route(toneSource, Bus.Radio);
                toneSource.playOnAwake = false;
                toneSource.ignoreListenerPause = true;
            }
            toneSource.PlayOneShot(tone);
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
                    Post("", coop.Connected ? "⟦dispatcherRadio.channel_busy_try_again_shortly⟧" : "⟦dispatcherRadio.waiting_for_second_post⟧");
                    return false;
                }
            }
            else
            {
                Post(Partner, code == 1 ? Situation() : Replies[code]);
                PlayReceiveTone();
            }
            outgoing = "⟦dispatcherRadio.you⟧" + Calls[code];
            return true;
        }

        internal bool Receive(int code)
        {
            if (code < 0 || code >= Calls.Length) return false;
            Post(Partner, Calls[code]);
            open = true;
            PlayReceiveTone();
            return true;
        }

        /// <summary>A line from the other post that the shift's story puts on the air (with the receive tone).</summary>
        internal void Announce(string body)
        {
            Post(Partner, body);
            PlayReceiveTone();
        }

        private void Post(string from, string body)
        {
            LatestFrom = from;
            LatestBody = body;
            latest = from.Length == 0 ? body : from + " • " + body;
            MessageSerial++;
        }

        private string Partner => stations.ActiveTower == TowerId.North ? "⟦dispatcherRadio.tower_b⟧" : "⟦dispatcherRadio.tower_a⟧";

        private string Situation()
        {
            var root = GetComponent<GameCompositionRoot>();
            if (!root || root.Session.State != GameSessionState.Running) return Replies[1];
            int waiting = 0, travelling = 0, arrived = 0;
            foreach (var incident in root.Incidents.VisibleTo(stations.ActiveTower))
            {
                if (incident.IsAwaitingDispatch) waiting++;
                else if (incident.Status == IncidentStatus.Assigned)
                {
                    if (root.Patrols.Get(incident.AssignedUnitId).HasArrived) arrived++;
                    else travelling++;
                }
            }
            if (waiting + travelling + arrived == 0) return Replies[1];
            return $"⟦dispatcherRadio.post_online_waiting_en_route¦{waiting}¦{travelling}¦{arrived}⟧";
        }

        private void OnGUI()
        {
            if (!open || UsesOperationsHud) return;
            var width = Mathf.Min(330f, Screen.width - 32f);
            if (width <= 0f) return;
            GUILayout.BeginArea(new Rect(16f, Mathf.Max(12f, (Screen.height - 175f) * .5f), width, 180f), GUI.skin.box);
            GUILayout.Label(LocalizationManager.Resolve("⟦dispatcherRadio.radio⟧" + Partner + "⟦dispatcherRadio.r_close⟧"));
            if (!string.IsNullOrEmpty(outgoing)) GUILayout.Label(LocalizationManager.Resolve(outgoing));
            GUILayout.Label(LocalizationManager.Resolve(latest));
            for (var index = 0; index < Calls.Length; index++)
                if (GUILayout.Button(LocalizationManager.Resolve($"F{index + 6}  {Calls[index]}"))) SendCall(index);
            GUILayout.EndArea();
        }
    }
}
