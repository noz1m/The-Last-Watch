using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastWatch.Networking.Bootstrap
{
    internal enum CoopAction { StartShift, EndShift, Dispatch, CompletePatrol, RequestHelp, AcceptHelp, CompleteHelp, ToggleNorthGate, ToggleWestGate, SetPriority, ToggleSpotlight, PublishIncident }

    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class ReserveCoopSession : MonoBehaviour
    {
        private const int Version = 6;
        internal const int Port = 47777;
        private const double ConnectionTimeout = 8;
        private const double PoseInterval = 0.1;
        private const double SnapshotInterval = 0.35;

        [Serializable]
        private sealed class Packet
        {
            public int version;
            public string kind;
            public string code;
            public string world;
            public int state;
            public CoopAction action;
            public string incident;
            public string unit;
            public ActiveRequest[] requests;
            public Vector3 position;
            public float yaw;
            public int radio;
            public bool ready;
            public int gates;
            public int spotlights;
        }

        [Serializable]
        private sealed class ActiveRequest
        {
            public string id;
            public TowerId requester;
            public string incident;
            public string unit;
        }

        [SerializeField] private Transform southTower;
        [SerializeField] private TowerPlayerController player;
        [SerializeField] private SituationPanelController controller;
        [SerializeField] private GameObject partnerModel;
        private readonly WorldSnapshotBinarySerializer serializer = new WorldSnapshotBinarySerializer();
        private GameCompositionRoot root;
        private TowerSpotlights northSpotlights, southSpotlights;
        private TcpListener listener;
        private TcpClient connecting;
        private Task connection;
        private CoopLink link;
        private double connectionDeadline;
        private double lastReceive;
        private double nextPose;
        private double nextSnapshot;
        private double nextCommandWindow;
        private int commandCount;
        private bool joined;
        private bool guest;
        private bool hasPartnerPose;
        private Vector3 partnerPosition;
        private Quaternion partnerRotation;
        private double nextRadioSend;
        private double nextRadioReceive;
        private string address;
        private string invite;

        internal string InviteCode => Hosting ? invite : string.Empty;
        internal bool LocalReady { get; set; }
        internal bool PartnerReady { get; private set; }
        internal bool Hosting => listener != null;
        internal bool PlayingOnline => Hosting || guest;
        internal bool Connected => joined;
        internal bool IsGuest => guest;
        internal bool HasConnectionAttempt => connecting != null || (!PlayingOnline && link != null);
        internal string Status { get; private set; } = "Play together over a local network.";
        /// <summary>The host's latest rejection as shown to the guest, or empty before any. Read with <see cref="LastRejectionAt"/>.</summary>
        internal string LastRejection { get; private set; } = string.Empty;
        /// <summary><see cref="Time.realtimeSinceStartupAsDouble"/> when <see cref="LastRejection"/> arrived.</summary>
        internal double LastRejectionAt { get; private set; }

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
            var stations = GetComponent<DispatcherStations>();
            northSpotlights = stations?.GetTower(TowerId.North)?.GetComponent<TowerSpotlights>();
            southSpotlights = stations?.GetTower(TowerId.South)?.GetComponent<TowerSpotlights>();
            partnerModel.SetActive(false);
        }

        internal void Host()
        {
            if (PlayingOnline || HasConnectionAttempt) return;
            var next = new TcpListener(IPAddress.Any, Port);
            try
            {
                next.Start(1);
                listener = next;
                invite = RandomInvite();
                address = GetLocalAddress();
                GetComponent<DispatcherStations>()?.ReturnHostToNorth();
                controller.AssignTower(TowerId.North);
                GetComponent<WorldAutoSaveController>().enabled = false;
                SetHostStatus();
            }
            catch (SocketException)
            {
                next.Stop();
                Status = "Could not open the co-op port. Close other hosting sessions and retry.";
            }
        }

        internal void Join(string host, string code)
        {
            if (PlayingOnline || HasConnectionAttempt) return;
            if (!IPAddress.TryParse(host?.Trim(), out var ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
                code == null || code.Length != 6 || !code.All(char.IsDigit))
            {
                Status = "Enter the host IPv4 address and six-digit invite.";
                return;
            }

            connecting = new TcpClient(AddressFamily.InterNetwork);
            invite = code;
            connectionDeadline = Time.realtimeSinceStartupAsDouble + ConnectionTimeout;
            connection = connecting.ConnectAsync(ip, Port);
            Status = "Connecting to the north tower…";
        }

        internal void Stop()
        {
            var reload = guest;
            CloseLink();
            CloseConnecting();
            listener?.Stop();
            listener = null;
            guest = false;
            if (reload)
            {
                SceneManager.LoadScene(gameObject.scene.buildIndex);
                return;
            }
            GetComponent<WorldAutoSaveController>().enabled = true;
            Status = "Play together over a local network.";
            controller.Refresh();
        }

        internal bool Relay(CoopAction action, string relatedId = null, string unitId = null)
        {
            if (!guest) return false;
            if (joined) Send(new Packet { kind = "command", action = action, incident = relatedId, unit = unitId });
            return true;
        }

        internal bool SendRadio(int call)
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (!joined || now < nextRadioSend) return false;
            nextRadioSend = now + .45;
            Send(new Packet { kind = "radio", radio = call });
            return true;
        }

        private void Update()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            if (connecting != null) PollConnection(now);
            if (Hosting && link == null && listener.Pending())
            {
                link = new CoopLink(listener.AcceptTcpClient());
                connectionDeadline = now + ConnectionTimeout;
            }
            if (link == null) return;

            for (var index = 0; index < 16 && link.TryReceive(out var json); index++)
            {
                if (!Receive(json, now))
                {
                    LostConnection("Invite rejected or incompatible co-op data.");
                    return;
                }
            }
            if (!link.Open || now > (joined ? lastReceive + ConnectionTimeout : connectionDeadline))
            {
                LostConnection(link.Error ?? "The connection closed or timed out.");
                return;
            }
            if (!joined) return;
            if (now >= nextPose)
            {
                var pose = player.transform;
                Send(new Packet { kind = "pose", position = pose.position, yaw = pose.eulerAngles.y, ready = LocalReady });
                nextPose = now + PoseInterval;
            }
            if (Hosting && now >= nextSnapshot)
            {
                SendSnapshot();
                nextSnapshot = now + SnapshotInterval;
            }
            if (hasPartnerPose)
            {
                var weight = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
                var model = partnerModel.transform;
                model.SetPositionAndRotation(Vector3.Lerp(model.position, partnerPosition, weight),
                    Quaternion.Slerp(model.rotation, partnerRotation, weight));
            }
        }

        private void PollConnection(double now)
        {
            if (connection.IsCompletedSuccessfully)
            {
                link = new CoopLink(connecting);
                connecting = null;
                connection = null;
                Send(new Packet { kind = "hello", code = invite });
                return;
            }
            if (!connection.IsCompleted && now <= connectionDeadline) return;
            CloseConnecting();
            Status = "Connection failed. Check the host address and Wi-Fi.";
        }

        private bool Receive(string json, double now)
        {
            try
            {
                var message = JsonUtility.FromJson<Packet>(json);
                if (message == null || message.version != Version) return false;
                lastReceive = now;
                if (!joined)
                {
                    if (Hosting && message.kind == "hello" && message.code == invite)
                    {
                        joined = true;
                        nextCommandWindow = now;
                        Status = "Connected · North Tower";
                        Send(new Packet { kind = "welcome" });
                        SendSnapshot();
                        return true;
                    }
                    if (!Hosting && message.kind == "welcome")
                    {
                        joined = true;
                        guest = true;
                        GetComponent<PrototypeScenarioSeeder>().enabled = false;
                        GetComponent<IncidentSimulationController>().enabled = false;
                        GetComponent<IncidentWaveController>().enabled = false;
                        GetComponent<WorldAutoSaveController>().enabled = false;
                        controller.AssignTower(TowerId.South);
                        player.MoveToTower(southTower);
                        Status = "Connected · South Tower";
                        return true;
                    }
                    return false;
                }

                switch (message.kind)
                {
                    case "radio":
                        var radio = GetComponent<DispatcherRadio>();
                        if (!radio) return false;
                        if (now < nextRadioReceive) return true;
                        nextRadioReceive = now + .4;
                        return radio.Receive(message.radio);
                    case "camera-power" when Hosting:
                        // Accept the legacy packet without changing the operator’s camera state.
                        return true;
                    case "pose":
                        return ApplyPartnerPose(message);
                    case "world" when guest:
                        return ApplySnapshot(message);
                    case "command" when Hosting:
                        if (now >= nextCommandWindow)
                        {
                            nextCommandWindow = now + 1;
                            commandCount = 0;
                        }
                        if (++commandCount > 12) return false;
                        if (!TryApplyRemoteAction(message, out var reason))
                            Send(new Packet { kind = "rejected", code = reason });
                        else
                            nextSnapshot = now;
                        return true;
                    case "rejected" when guest:
                        Status = string.IsNullOrEmpty(message.code)
                            ? "Действие недоступно. Проверьте текущий статус вызова."
                            : "Хост отклонил: " + (RejectionTexts.TryGetValue(message.code, out var text) ? text : message.code);
                        LastRejection = Status;
                        LastRejectionAt = Time.realtimeSinceStartupAsDouble;
                        return true;
                    default:
                        return false;
                }
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException ||
                exception is FormatException || exception is System.IO.IOException || exception is KeyNotFoundException)
            {
                return false;
            }
        }

        /// <summary>
        /// Russian wording for the host's rejection reasons, keyed by the domain's English message.
        /// The domain keeps English messages (tests match them); only the guest's screen is translated.
        /// An unknown reason is shown as sent.
        /// </summary>
        private static readonly Dictionary<string, string> RejectionTexts = new()
        {
            ["A tower can only dispatch its own patrol units."] = "башня может отправлять только свои бригады.",
            ["Only an available patrol unit can be assigned."] = "бригада занята.",
            ["Only an open incident can be assigned."] = "происшествие уже не ожидает отправки.",
            ["Only an assigned incident can be resolved."] = "закрыть можно только происшествие с назначенной бригадой.",
            ["The incident requires a different unit specialization."] = "нужна бригада другой специализации.",
            ["The patrol is still en route."] = "бригада ещё в пути.",
            ["There are no open incidents."] = "нет открытых происшествий.",
            ["The incident has not been published yet."] = "происшествие ещё не опубликовано координатором.",
            ["Only the coordinator can publish an incident."] = "публикует происшествие только координатор (башня Б).",
            ["Incident was not found."] = "происшествие не найдено.",
            ["An incident with this id already exists."] = "происшествие с таким ID уже есть.",
            ["The tower cannot observe the incident sector."] = "сектор не виден с этой башни.",
            ["Only the coordinator can set incident priority."] = "приоритет задаёт только координатор (башня Б).",
            ["An active assistance request already exists for this incident."] = "запрос помощи по этому происшествию уже отправлен.",
            ["An assistance request with this id already exists."] = "запрос помощи с таким ID уже есть.",
            ["Assistance must be requested from the other tower."] = "помощь запрашивают у другой башни.",
            ["Only incidents awaiting dispatch can receive assistance requests."] = "помощь можно запросить только для происшествия, ожидающего отправки.",
            ["Only the target tower can accept its assistance request."] = "принять запрос может только башня, которой он адресован.",
            ["Only a requested assistance task can be accepted."] = "этот запрос помощи уже обработан.",
            ["Only an accepted assistance task can be completed."] = "завершить можно только принятый запрос помощи.",
            ["Assistance request was not found."] = "запрос помощи не найден.",
            ["No pending assistance request was found."] = "нет ожидающих запросов помощи.",
            ["No accepted assistance request was found."] = "нет принятых запросов помощи.",
            ["The assistance incident is no longer pending."] = "происшествие по запросу уже не ожидает помощи.",
            ["The assistance assignment is invalid."] = "назначение по запросу помощи недействительно."
        };

        /// <summary>Applies a guest command on the host. On failure <paramref name="reason"/> explains why and is sent back to the guest.</summary>
        private bool TryApplyRemoteAction(Packet message, out string reason)
        {
            reason = "Хост не принял действие.";
            try
            {
                if (message.action == CoopAction.ToggleSpotlight)
                    return root.Session.State == GameSessionState.Running && southSpotlights &&
                        int.TryParse(message.incident, NumberStyles.None, CultureInfo.InvariantCulture, out var index) &&
                        southSpotlights.Toggle(index);
                if (message.action == CoopAction.ToggleNorthGate || message.action == CoopAction.ToggleWestGate)
                {
                    var infrastructure = GetComponent<ReserveInfrastructure>();
                    return infrastructure && infrastructure.ApplyToggle(message.action == CoopAction.ToggleNorthGate ? 0 : 1);
                }
                return controller.ApplyRemoteAction(TowerId.South, message.action, message.incident, message.unit);
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException ||
                                              exception is KeyNotFoundException)
            {
                reason = exception.Message;
                return false;
            }
        }

        private void SendSnapshot()
        {
            var requests = new List<ActiveRequest>();
            foreach (var request in root.AssistanceService.Requests)
            {
                if (request.Status != AssistanceRequestStatus.Requested && request.Status != AssistanceRequestStatus.Accepted) continue;
                requests.Add(new ActiveRequest
                {
                    id = request.Id,
                    requester = request.RequestingTower,
                    incident = request.IncidentId,
                    unit = request.AssignedUnitId
                });
            }
            Send(new Packet
            {
                kind = "world",
                world = Convert.ToBase64String(serializer.Serialize(root.WorldSnapshots.Capture())),
                state = (int)root.Session.State,
                requests = requests.ToArray(),
                gates = GetComponent<ReserveInfrastructure>()?.OpenMask ?? 0,
                spotlights = (northSpotlights?.Mask ?? 0) | ((southSpotlights?.Mask ?? 0) << TowerSpotlights.Count)
            });
        }

        private bool ApplySnapshot(Packet message)
        {
            if (string.IsNullOrEmpty(message.world) || message.requests == null || message.requests.Length > 32 ||
                !Enum.IsDefined(typeof(GameSessionState), message.state)) return false;
            root.RestoreWorld(serializer.Deserialize(Convert.FromBase64String(message.world)));
            foreach (var request in message.requests)
            {
                if (request == null) return false;
                root.Assistance.RestoreActiveRequest(request.id, request.requester, request.incident, request.unit);
            }
            GetComponent<ReserveInfrastructure>()?.ApplyMask(message.gates);
            northSpotlights?.ApplyMask(message.spotlights);
            southSpotlights?.ApplyMask(message.spotlights >> TowerSpotlights.Count);
            root.Session.ApplyReplicatedState((GameSessionState)message.state);
            controller.UpdateReplica();
            GetComponent<ReserveIncidentSignals>().Refresh();
            return true;
        }

        private bool ApplyPartnerPose(Packet message)
        {
            var position = message.position;
            var map = GetComponent<ReserveMapArea>();
            var inBounds = map != null ? map.Contains(position) : position.sqrMagnitude <= 45000f && position.y >= -10f;
            if (!inBounds ||
                float.IsNaN(message.yaw) || message.yaw < 0f || message.yaw > 360f) return false;
            PartnerReady = message.ready;
            partnerPosition = position;
            partnerRotation = Quaternion.Euler(0, message.yaw, 0);
            if (!hasPartnerPose)
            {
                partnerModel.transform.SetPositionAndRotation(partnerPosition, partnerRotation);
                partnerModel.SetActive(true);
                hasPartnerPose = true;
            }
            return true;
        }

        private void Send(Packet message)
        {
            message.version = Version;
            link.Send(JsonUtility.ToJson(message));
        }

        private void SetHostStatus() => Status = $"Host {address}:{Port}   Invite {invite}";

        private void LostConnection(string explanation)
        {
            CloseLink();
            if (Hosting)
            {
                SetHostStatus();
                return;
            }
            Status = guest ? "Partner disconnected. Leave co-op to return to solo." : explanation;
        }

        private void CloseLink()
        {
            link?.Dispose();
            link = null;
            joined = false;
            LocalReady = PartnerReady = false;
            hasPartnerPose = false;
            nextRadioSend = nextRadioReceive = 0;
            partnerModel.SetActive(false);
        }

        private void CloseConnecting()
        {
            if (connecting == null) return;
            connecting.Close();
            if (connection != null)
            {
                _ = connection.ContinueWith(task => { _ = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            }
            connecting = null;
            connection = null;
        }

        private void OnDestroy()
        {
            link?.Dispose();
            CloseConnecting();
            listener?.Stop();
        }

        private static string RandomInvite()
        {
            using var random = RandomNumberGenerator.Create();
            var bytes = new byte[4];
            random.GetBytes(bytes);
            return (BitConverter.ToUInt32(bytes, 0) % 1000000).ToString("D6", CultureInfo.InvariantCulture);
        }

        private static string GetLocalAddress()
        {
            try
            {
                return NetworkInterface.GetAllNetworkInterfaces()
                    .Where(network => network.OperationalStatus == OperationalStatus.Up &&
                        (network.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                         network.NetworkInterfaceType == NetworkInterfaceType.Ethernet))
                    .OrderByDescending(network => network.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    .SelectMany(network => network.GetIPProperties().UnicastAddresses)
                    .Select(entry => entry.Address)
                    .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    ?.ToString() ?? "IPv4 unavailable";
            }
            catch (NetworkInformationException)
            {
                return "IPv4 unavailable";
            }
        }
    }
}
