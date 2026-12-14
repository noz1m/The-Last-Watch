using System.Collections;
using System.IO;
using System.Linq;
using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Run-and-observe capture for a two-instance co-op session on one machine. Does nothing unless the
    /// player is launched with <c>-coop-capture host|guest &lt;absolute folder&gt;</c>.
    /// The host opens the session, writes its invite to <c>invite.txt</c> and, once the shift runs, reports one
    /// fire in the northern wetlands; the guest joins 127.0.0.1,
    /// starts the shift, asks the host to dispatch a crew owned by tower A, waits for the host's rejection,
    /// saves <c>guest-rejected.png</c>, where the radio panel on tower B's desk shows the reason.
    /// Both instances quit when the guest is done or after a time limit.
    /// An optional fourth argument <c>signal</c> runs the Story 004 scenario instead: a signal appears, tower B
    /// publishes it, tower A sees it, sends its own crew, tower B tracks it, and the host saves and reloads
    /// the world (see <see cref="RunSignalHost"/> and <see cref="RunSignalGuest"/>).
    /// </summary>
    public sealed class CoopCaptureOnArg : MonoBehaviour
    {
        private const double TimeLimitSeconds = 90;
        private string role, folder, scenario = "reject";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            var index = System.Array.IndexOf(args, "-coop-capture");
            if (index < 0 || index + 2 >= args.Length) return;
            var go = new GameObject(nameof(CoopCaptureOnArg));
            DontDestroyOnLoad(go);
            var capture = go.AddComponent<CoopCaptureOnArg>();
            capture.role = args[index + 1];
            capture.folder = args[index + 2];
            if (index + 3 < args.Length && !args[index + 3].StartsWith("-")) capture.scenario = args[index + 3];
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            yield return Until(() => FindAnyObjectByType<ReserveCoopSession>() != null);
            yield return null;
            var coop = FindAnyObjectByType<ReserveCoopSession>();
            if (coop == null) { Log("no ReserveCoopSession in the scene"); Application.Quit(1); yield break; }
            var signal = scenario == "signal";
            yield return role == "host" ? (signal ? RunSignalHost(coop) : RunHost(coop)) : (signal ? RunSignalGuest(coop) : RunGuest(coop));
            Application.Quit();
        }

        private IEnumerator RunHost(ReserveCoopSession coop)
        {
            coop.Host();
            File.WriteAllText(Path.Combine(folder, "invite.txt"), coop.InviteCode);
            Log("host invite " + coop.InviteCode);
            var done = Path.Combine(folder, "guest.done");
            yield return Until(() => coop.Connected);
            Log("host connected: " + coop.Connected);
            var root = coop.GetComponent<GameCompositionRoot>();
            yield return Until(() => root.Session.State == GameSessionState.Running);
            // A known open incident so the guest has something to try; random waves may take minutes.
            root.IncidentService.ReportFromTower(TowerId.North, "capture-fire", ReserveSectors.NorthernWetlands, IncidentType.Fire);
            Log("host reported capture-fire, shift " + root.Session.State);
            yield return Until(() => File.Exists(done));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "host.png"));
            for (var i = 0; i < 3; i++) yield return null;
        }

        private IEnumerator RunGuest(ReserveCoopSession coop)
        {
            var invitePath = Path.Combine(folder, "invite.txt");
            yield return Until(() => File.Exists(invitePath) && File.ReadAllText(invitePath).Length == 6);
            coop.Join("127.0.0.1", File.ReadAllText(invitePath));
            yield return Until(() => coop.Connected);
            Log("guest connected: " + coop.Connected);

            var root = coop.GetComponent<GameCompositionRoot>();
            coop.Relay(CoopAction.StartShift);
            yield return Until(() => root.Session.State == GameSessionState.Running);
            yield return Until(() => root.Incidents.Incidents.Any(i => i.Status == IncidentStatus.Reported));
            var incident = root.Incidents.Incidents.FirstOrDefault(i => i.Status == IncidentStatus.Reported);
            var unit = incident == null ? null : root.Patrols.Units
                .Where(u => u.Owner == TowerId.North && u.Status == PatrolUnitStatus.Available)
                .OrderByDescending(u => u.Type == PatrolSpecialization.RequiredFor(incident.Type))
                .FirstOrDefault();
            if (incident == null || unit == null) Log("no open incident or tower A crew to try");
            else
            {
                Log($"guest asks to dispatch {unit.Id} (tower A) to {incident.Id}");
                coop.Relay(CoopAction.Dispatch, incident.Id, unit.Id);
                yield return Until(() => coop.Status.StartsWith("⟦reserveCoopSession.host_declined⟧"));
            }

            Log("guest status: " + coop.Status);
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "guest-rejected.png"));
            for (var i = 0; i < 3; i++) yield return null;
            File.WriteAllText(Path.Combine(folder, "guest.done"), coop.Status);
        }

        private const string SignalId = "s4-signal";

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name));
            for (var i = 0; i < 3; i++) yield return null;
        }

        private static string Describe(Incident incident, GameCompositionRoot root) =>
            $"{incident.Id} sector={incident.SectorId} priority={incident.Priority} status={incident.Status} " +
            $"published={incident.IsPublished} unit={incident.AssignedUnitId} " +
            $"unitStatus={(string.IsNullOrEmpty(incident.AssignedUnitId) ? "-" : root.Patrols.Get(incident.AssignedUnitId).Status.ToString())}";

        /// <summary>Host (tower A): signal invisible, B publishes, A sees it and dispatches its own crew, then save and reload.</summary>
        private IEnumerator RunSignalHost(ReserveCoopSession coop)
        {
            coop.Host();
            File.WriteAllText(Path.Combine(folder, "invite.txt"), coop.InviteCode);
            yield return Until(() => coop.Connected);
            var root = coop.GetComponent<GameCompositionRoot>();
            var console = FindAnyObjectByType<OperationsConsole>();
            yield return Until(() => root.Session.State == GameSessionState.Running);
            var waves = root.GetComponent<IncidentWaveController>();
            if (waves) waves.enabled = false;
            root.IncidentService.ReportFromTower(TowerId.North, SignalId, ReserveSectors.NorthernWetlands, IncidentType.Fire, asSignal: true);
            console.CaptureObserverMap();
            Log($"host signal reported; visible to A: {root.Incidents.VisibleTo(TowerId.North).Count(i => i.Id == SignalId)}, total incidents {root.Incidents.Incidents.Count}");
            yield return Shot("host-before.png");
            File.WriteAllText(Path.Combine(folder, "signal.ready"), SignalId);

            yield return Until(() => root.Incidents.GetIncident(SignalId).IsPublished);
            Log("host sees published: " + Describe(root.Incidents.GetIncident(SignalId), root));
            console.CaptureObserverMap();
            yield return Shot("host-published.png");
            console.CaptureObserverBrigades(SignalId);
            yield return Shot("host-brigades.png");
            var sent = console.CaptureSendBrigade(SignalId);
            Log("host sent own crew: " + sent + " " + Describe(root.Incidents.GetIncident(SignalId), root));
            yield return Shot("host-dispatched.png");
            // Repeating the dispatch for the same ID must not duplicate or fail.
            var again = root.Incidents.GetIncident(SignalId);
            root.IncidentService.AssignUnit(TowerId.North, SignalId, again.AssignedUnitId);
            Log("host repeated dispatch, still one incident: " + (root.Incidents.Incidents.Count(i => i.Id == SignalId) == 1));

            yield return Until(() => File.Exists(Path.Combine(folder, "guest.done")));
            var before = Describe(root.Incidents.GetIncident(SignalId), root);
            var serializer = new WorldSnapshotBinarySerializer();
            var bytes = serializer.Serialize(root.WorldSnapshots.Capture());
            root.RestoreWorld(serializer.Deserialize(bytes));
            var after = Describe(root.Incidents.GetIncident(SignalId), root);
            Log("save/load before: " + before);
            Log("save/load after:  " + after);
            Log("save/load keeps id, status and crew: " + (before == after));
            yield return Shot("host-after-load.png");
        }

        /// <summary>Guest (tower B): publishes the signal, then tracks tower A's crew on its way.</summary>
        private IEnumerator RunSignalGuest(ReserveCoopSession coop)
        {
            var invitePath = Path.Combine(folder, "invite.txt");
            yield return Until(() => File.Exists(invitePath) && File.ReadAllText(invitePath).Length == 6);
            coop.Join("127.0.0.1", File.ReadAllText(invitePath));
            yield return Until(() => coop.Connected);
            var root = coop.GetComponent<GameCompositionRoot>();
            var console = FindAnyObjectByType<OperationsConsole>();
            coop.Relay(CoopAction.StartShift);
            yield return Until(() => root.Session.State == GameSessionState.Running);
            yield return Until(() => File.Exists(Path.Combine(folder, "signal.ready")) &&
                                     root.Incidents.Incidents.Any(i => i.Id == SignalId));
            Log("guest sees signal: " + Describe(root.Incidents.GetIncident(SignalId), root));
            console.CaptureCoordinator(SignalId, 5);
            yield return Shot("guest-priorities-before.png");
            coop.Relay(CoopAction.PublishIncident, SignalId, IncidentPriority.High.ToString());
            yield return Until(() => root.Incidents.GetIncident(SignalId).IsPublished);
            console.CaptureCoordinator(SignalId, 5);
            Log("guest after publish: " + Describe(root.Incidents.GetIncident(SignalId), root));
            yield return Shot("guest-priorities.png");
            yield return Until(() => root.Incidents.GetIncident(SignalId).Status == IncidentStatus.Assigned);
            console.CaptureCoordinator(SignalId, 2);
            Log("guest tracks: " + Describe(root.Incidents.GetIncident(SignalId), root));
            yield return Shot("guest-tracking.png");
            File.WriteAllText(Path.Combine(folder, "guest.done"), coop.Status);
        }

        private static IEnumerator Until(System.Func<bool> check)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + TimeLimitSeconds;
            while (!check() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        }

        private void Log(string line) =>
            File.AppendAllText(Path.Combine(folder, role + ".log"), line + "\n");
    }
}
