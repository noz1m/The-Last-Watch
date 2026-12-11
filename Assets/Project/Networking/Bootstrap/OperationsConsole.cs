using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    [DefaultExecutionOrder(450)]
    [DisallowMultipleComponent]
    public sealed class OperationsConsole : MonoBehaviour
    {
        [SerializeField] private GameCompositionRoot root;
        [SerializeField] private TowerPlayerController player;
        [SerializeField] private Button startShift;
        [SerializeField] private Button shareCrew;
        [SerializeField] private SurveillanceMonitor surveillance;
        [SerializeField] private DispatchDrawer drawer;
        [SerializeField] private TowerTrackingNetwork tracking;
        [SerializeField] private ReserveDayNight lighting;
        [SerializeField] private ReserveWeather weather;
        [SerializeField] private Terrain terrain;
        [SerializeField] private Texture reserveChart;
        [SerializeField] private RectTransform securityMonitorSurface;
        [SerializeField] private DispatcherStations stations;
        [SerializeField] private ObservationCameraController observation;
        [SerializeField] private ReserveCoopSession coop;
        [SerializeField] private DispatcherRadio radio;
        [SerializeField] private ReserveInfrastructure infrastructure;

        private RectTransform lobby, pause, hud, detail, options, invite, shiftOutcomePanel;
        private Text shiftOutcomeTitle, shiftOutcomeStats;
        private Button finishShiftButton;
        private double shiftStartedAt = -1;
        private const double RejectionShownSeconds = 10;
        private Text lobbyStatus, pauseStatus, clock, shiftStatus, teamNames, teamCounts, detailText, settingsTitle, inviteStatus;
        private InputField address, code;
        private Button dayButton, rainButton, readyButton, nextTower, play, north, south;
        private RectTransform observerTools, coordinatorTools, gatePanel;
        private Text cameraPowerHeading, gridStatus, logisticsTeams, logisticsContacts, logisticsTasks, brigadeIncident;
        private RectTransform logistics, brigades, cameraControls;
        private readonly List<(PatrolUnitType Role, Text Status, Button Send)> brigadeCards = new();
        private readonly BrigadePortraits portraits = new();
        private readonly List<(string Id, Vector2 Position, Button Marker)> overviewMarkers = new();
        // Story 004: tower A's selected map sector, the incident type it would report, and the last result line.
        private string selectedSectorId, brigadeNotice = "";
        private double brigadeNoticeUntil;
        private IncidentType reportType = IncidentType.Fire;
        private Button requestHelpButton, reportSignalButton, cameraButton, reportTypeButton, publishButton;
        private Text overviewSummary;
        private IEnumerable<Incident> Visible => root.Incidents.VisibleTo(stations.ActiveTower);
        private SecurityMapGraphic overviewView;
        private RawImage overviewChart;
        private Button coordinatorSpotlights;
        private string brigadeIncidentId, priorityIncidentId;
        private RectTransform priorityActions;
        private Button northGate, westGate, cameraPower;
        private SecurityDashboard deskSecurity, fullMap;
        private RectTransform consoleSurface;
        private RectTransform lobbySurface;
        private RectTransform deskPrompt, cameraSurface, walkingActions;
        private Button flashlightAction;
        private bool deskWasSeated, choosingMonitor, securityOpen;
        private GraphicRaycaster cameraRaycaster;
        private bool secondaryScreen;
        private float framedAspect;
        private bool dispatchOpen;
        private GraphicRaycaster deskSecurityRaycaster;
        private RectTransform sessionSettings;
        private Button[] renderScaleButtons;
        private UniversalRenderPipelineAsset renderPipeline;
        private Volume cinematicFocus;
        private Button cinematicFocusButton;
        private bool cinematicFocusEnabled;
        private const string RenderScalePreference = "ReserveRenderScale";
        private const string CinematicFocusPreference = "ReserveCinematicFocus";
        private static readonly int[] RenderScalePercentages = { 125, 100, 85, 70 };
        private CanvasGroup legacyHud;
        private const string SpotlightTitle = "Прожекторы";
        private static readonly string[] SpotlightCorners = { "Северо-запад", "Северо-восток", "Юго-восток", "Юго-запад" };
        private RectTransform spotlightActions;
        private readonly Button[] spotlightButtons = new Button[TowerSpotlights.Count];
        private TowerSpotlights ActiveSpotlights => stations.ActiveTowerTransform.GetComponent<TowerSpotlights>();
        private AudioSource speaker;
        private AudioClip siren;
        private string selectedDetail;
        private readonly List<TowerTrackingNetwork.Contact> contacts = new();
        private bool closingMenu, pausedSimulation, previousCursorVisible, previousAudioPause;
        private CursorLockMode previousCursorLock;
        private RectTransform devicePrompt;
        private Text deviceKey, deviceAction, deviceStatus;
        private TowerInteractionZone promptedZone;
        private bool showDeviceStatus;
        private float previousTimeScale = 1, refreshAt;
        private int section;
        private bool InMenu => lobby.gameObject.activeSelf || pause.gameObject.activeSelf ||
            (shiftOutcomePanel && shiftOutcomePanel.gameObject.activeSelf);
        private readonly InputAction fogToggle = new("Toggle reserve fog", InputActionType.Button, "<Keyboard>/m");
        private static readonly Vector2 LowerCenter = new(.5f, 0);
        private static readonly Vector2 TopRight = Vector2.one;

        private void OnEnable()
        {
            fogToggle.performed += OnFogToggle;
            fogToggle.Enable();
        }

        private void OnDisable()
        {
            fogToggle.Disable();
            fogToggle.performed -= OnFogToggle;
            if (pause && pause.gameObject.activeSelf) ClosePause();
        }

        private void OnFogToggle(InputAction.CallbackContext context)
        {
            if (lobby && !InMenu && !invite.gameObject.activeSelf && !options.gameObject.activeSelf)
                weather.Fog?.Toggle();
        }

        private void Start()
        {
            var canvasObject = new GameObject("Operations UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var parent = (RectTransform)canvas.transform;
            lobbySurface = parent;
            consoleSurface = MakeMonitorCanvas("Desk operations screen", -.53f);
            hud = Layer(consoleSurface, "Desk operations");
            Dim(hud, new Color32(13, 21, 21, 255));
            deskPrompt = Panel(parent, "Desk interaction prompt", new Vector2(.5f, 1),
                new Vector2(0, -14), new Vector2(44, 44));
            Label(deskPrompt, "E", new Rect(0, 0, 44, 44), 29, Ink, TextAnchor.MiddleCenter);
            deskPrompt.gameObject.SetActive(false);
            walkingActions = Panel(parent, "Walking actions", LowerCenter, new Vector2(0, 22), new Vector2(296, 50));
            Button(walkingActions, "V · Сменить вид", new Rect(6, 6, 139, 38), player.TogglePerspective);
            flashlightAction = Button(walkingActions, "U · Фонарь", new Rect(151, 6, 139, 38), player.ToggleFlashlight);
            walkingActions.gameObject.SetActive(false);
            player.WalkingActions = walkingActions;
            BuildDevicePrompt(parent);
            BuildHud(hud);
            fullMap = new SecurityDashboard(parent, root, tracking, infrastructure, terrain, reserveChart,
                () => fullMap.SetOpen(false), fullScreen: true);
            lobby = Layer(parent, "Главное меню");
            BuildLobby(lobby);
            pause = Layer(parent, "Меню паузы");
            BuildPause(pause);
            pause.gameObject.AddComponent<CanvasGroup>();
            options = Panel(parent, "Настройки и руководство", new Vector2(.5f,.5f), Vector2.zero, new Vector2(550, 360));
            options.GetComponent<Image>().raycastTarget = true;
            BuildOptions(options);
            invite = Panel(parent, "Подключение напарника", new Vector2(.5f,.5f), Vector2.zero, new Vector2(544, 355));
            invite.GetComponent<Image>().raycastTarget = true;
            BuildInvite(invite);
            shiftOutcomePanel = Layer(parent, "Итоги смены");
            BuildShiftOutcome(shiftOutcomePanel);
            pause.gameObject.SetActive(false);
            options.gameObject.SetActive(false);
            invite.gameObject.SetActive(false);
            shiftOutcomePanel.gameObject.SetActive(false);
            if (securityMonitorSurface)
            {
                securityMonitorSurface.SetParent(consoleSurface, false);
                securityMonitorSurface.localPosition = new Vector3(0, 0, -.2f);
                securityMonitorSurface.localRotation = Quaternion.identity;
                securityMonitorSurface.localScale = Vector3.one;
                securityMonitorSurface.GetComponent<Canvas>().worldCamera = observation.TargetCamera;
                deskSecurityRaycaster = securityMonitorSurface.GetComponent<GraphicRaycaster>();
                if (!securityMonitorSurface.GetComponent<RectMask2D>())
                    securityMonitorSurface.gameObject.AddComponent<RectMask2D>();
                deskSecurity = new SecurityDashboard(securityMonitorSurface, root, tracking, infrastructure, terrain,
                    reserveChart, CloseSecurity, deskMonitor: true, expand: OpenFullMap);
            }
            lobby.gameObject.SetActive(root.Session.State != GameSessionState.Running);
            legacyHud = drawer.GetComponent<CanvasGroup>();
            var legacyCanvas = legacyHud.GetComponentInParent<Canvas>(true);
            if (legacyCanvas) legacyCanvas.enabled = false;
            var legacyRaycaster = legacyCanvas ? legacyCanvas.GetComponent<GraphicRaycaster>() : null;
            if (legacyRaycaster) legacyRaycaster.enabled = false;
            legacyHud.transform.SetParent(consoleSurface, false);
            var assistanceTitle = legacyHud.transform.Find("Dispatch radio/Radio title")?.GetComponent<Text>();
            if (assistanceTitle) assistanceTitle.text = "Помощь напарника";
            legacyHud.transform.SetAsLastSibling();
            var back = Button(legacyHud.transform, "К терминалу", new Rect(12, -43, 145, 34), OpenDispatch);
            var panel = (RectTransform)legacyHud.transform;
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
            panel.pivot = new Vector2(.5f, .5f);
            panel.anchoredPosition = new Vector2(0, -229);
            back.transform.SetAsLastSibling();
            cameraSurface = MakeMonitorCanvas("Desk surveillance controls", .53f);
            cameraRaycaster = cameraSurface.GetComponent<GraphicRaycaster>();
            cameraControls = Layer(cameraSurface, "Управление камерами");
            surveillance.AttachToMonitor(cameraControls, terrain);
            player.TryLeaveMonitor = TryLeaveCameraMonitor;
            BuildLogistics();
            SetMonitorLayers(cameraSurface);
            AttachDeskSurfaces();
            SetMonitorLayers(consoleSurface);
            if (root.Session.State == GameSessionState.Running)
            {
                lighting.SetNight(true);
                player.BeginWalking();
            }
            radio.UsesOperationsHud = true;
            startShift.onClick.AddListener(LeaveLobby);
            player.DeskEntered += ShowMonitorChooser;
            player.IsInterfaceOpen = lobby.gameObject.activeSelf;
            Refresh();
            if (!Application.isEditor)
                Debug.Log($"Reserve interface ready at {Time.realtimeSinceStartupAsDouble:F2} s");
            var args = Environment.GetCommandLineArgs();
            var preview = Array.IndexOf(args, "-operations-preview");
            if (preview >= 0 && preview + 1 < args.Length) StartCoroutine(CaptureExamples(args[preview + 1]));
        }

        private RectTransform MakeMonitorCanvas(string name, float x)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(RectMask2D));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(stations.ActiveTowerTransform.Find("Watch-Terminal"), false);
            rect.localPosition = new Vector3(x, 1.84f, -.142f);
            rect.localScale = Vector3.one * .000742f;
            rect.sizeDelta = new Vector2(1280, 720);
            var world = obj.GetComponent<Canvas>();
            world.renderMode = RenderMode.WorldSpace;
            world.worldCamera = observation.TargetCamera;
            world.sortingOrder = 5;
            return rect;
        }

        private bool TryFocusDeskDisplay(Vector2 pointer)
        {
            if (!choosingMonitor || player.IsWalking || InMenu || fullMap.IsOpen) return false;
            var camera = observation.TargetCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(consoleSurface, pointer, camera))
                FocusMonitor(false);
            else if (RectTransformUtility.RectangleContainsScreenPoint(cameraSurface, pointer, camera))
                FocusMonitor(true);
            else
                return false;

            return true;
        }

        private void AttachDeskSurfaces()
        {
            var terminal = stations.ActiveTowerTransform.Find("Watch-Terminal");
            if (consoleSurface.parent == terminal) return;
            consoleSurface.SetParent(terminal, false);
            cameraSurface.SetParent(terminal, false);
            CloseSecurity();
            dispatchOpen = false;
            SelectDetail(null);
            if (!player.IsWalking && lobby && !lobby.gameObject.activeSelf) ShowMonitorChooser();
        }

        private void FocusMonitor(bool secondary)
        {
            choosingMonitor = false;
            secondaryScreen = secondary;
            if (secondary)
            {
                dispatchOpen = false;
                CloseSecurity();
                SelectDetail(null);
            }
            surveillance.SetRightMonitorFocused(secondary && stations.ActiveTower == TowerId.North);
            framedAspect = observation.TargetCamera.aspect;
            player.FocusDesk(secondary);
        }

        private bool TryLeaveCameraMonitor()
        {
            if (!secondaryScreen || stations.ActiveTower != TowerId.North || InMenu) return false;
            ShowMonitorChooser();
            return true;
        }

        private void ShowMonitorChooser()
        {
            if (InMenu) return;
            deskWasSeated = true;
            choosingMonitor = true;
            secondaryScreen = false;
            if (brigades) brigades.gameObject.SetActive(false);
            surveillance.SetRightMonitorFocused(false);
            CloseSecurity();
            dispatchOpen = false;
            SelectDetail(null);
            framedAspect = observation.TargetCamera.aspect;
            player.FrameDeskPair();
        }

        private static void SetMonitorLayers(Transform root)
        {
            var layer = LayerMask.NameToLayer("UI");
            foreach (var node in root.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = layer;
        }

        private void OpenFullMap()
        {
            if (player.IsWalking || InMenu) return;
            dispatchOpen = false;
            SelectDetail(null);
            fullMap.SetOpen(true);
        }

        private void OpenDispatch()
        {
            dispatchOpen = !dispatchOpen;
            ShowLegacyHud(dispatchOpen);
        }

        // Hooks for the two-instance capture (CoopCaptureOnArg): they only drive the same screens a player opens.
        internal void CaptureSeat(bool rightMonitor)
        {
            if (player.IsWalking) player.TryUseDesk();
            FocusMonitor(rightMonitor);
        }

        // Story 005 workstation benchmark (ReserveForestRenderer, -workstation-benchmark): the same steps
        // CaptureExamples takes for the "choose" (tower A) and "south-choose" (tower B) shots.
        internal void CaptureStartShift() => Play();

        /// <summary>Sits at the desk of tower A (north) or B (south) and frames both monitors.
        /// Returns true when it had to move to the other tower: wait for the move, then call it again.</summary>
        internal bool CaptureChooser(bool south)
        {
            var tower = south ? TowerId.South : TowerId.North;
            if (player.IsWalking) player.TryUseDesk();
            if (stations.ActiveTower != tower && stations.TrySwitch(tower)) return true;
            ShowMonitorChooser();
            return false;
        }

        /// <summary>Focuses the right monitor and opens the tower CCTV screen, as the preview does (tower A only).</summary>
        internal SurveillanceMonitor CaptureSecurityScreen()
        {
            CaptureSeat(true);
            surveillance.OpenTowerScreen();
            return surveillance;
        }

        internal void CaptureObserverMap()
        {
            CaptureSeat(false);
            ActivateTool(true, 0);
            Refresh();
        }

        internal void CaptureObserverBrigades(string incidentId)
        {
            CaptureSeat(false);
            selectedSectorId = null;
            brigadeIncidentId = incidentId;
            ActivateTool(true, 3);
        }

        internal bool CaptureSendBrigade(string incidentId)
        {
            var incident = PendingBrigadeCalls().FirstOrDefault(call => call.Id == incidentId);
            if (incident == null) return false;
            brigadeIncidentId = incident.Id;
            SendBrigade(PatrolSpecialization.RequiredFor(incident.Type));
            return root.Incidents.GetIncident(incidentId).Status == IncidentStatus.Assigned;
        }

        internal void CaptureCoordinator(string incidentId, int tool)
        {
            CaptureSeat(false);
            priorityIncidentId = incidentId;
            ActivateTool(false, tool);
        }

        // Story 004 single-player proof: a signal on tower B's priorities, then the same call published on tower A.
        private IEnumerator CaptureSignalScenario(string prefix)
        {
            var signal = root.Incidents.Incidents.FirstOrDefault(call => !call.IsPublished && call.IsAwaitingDispatch);
            if (signal == null)
            {
                root.IncidentService.ReportFromTower(TowerId.North, "s4-signal", ReserveSectors.NorthernWetlands, IncidentType.Fire, asSignal: true);
                signal = root.Incidents.GetIncident("s4-signal");
            }
            player.BeginWalking();
            yield return new WaitForSecondsRealtime(.3f);
            player.TryUseDesk();
            stations.TrySwitch(TowerId.South);
            yield return new WaitForSecondsRealtime(.55f);
            ShowMonitorChooser();
            yield return new WaitForSecondsRealtime(.4f);
            FocusMonitor(false);
            priorityIncidentId = signal.Id;
            ActivateTool(false, 5);
            yield return new WaitForSecondsRealtime(.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(prefix + "-s4-coordinator-signal.png");
            yield return null;
            PublishSelected();
            SelectDetail(null);
            player.BeginWalking();
            yield return new WaitForSecondsRealtime(.3f);
            player.TryUseDesk();
            stations.TrySwitch(TowerId.North);
            yield return new WaitForSecondsRealtime(.55f);
            ShowMonitorChooser();
            yield return new WaitForSecondsRealtime(.4f);
            FocusMonitor(false);
            selectedSectorId = signal.SectorId;
            brigadeIncidentId = signal.Id;
            Refresh();
            yield return new WaitForSecondsRealtime(.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(prefix + "-s4-observer-published.png");
            yield return null;
            ActivateTool(true, 3);
            yield return new WaitForSecondsRealtime(.4f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(prefix + "-s4-observer-brigades.png");
            yield return null;
            brigades.gameObject.SetActive(false);
            selectedSectorId = null;
            brigadeIncidentId = null;
            // The remaining preview shots expect every call to be visible to tower A.
            foreach (var call in root.Incidents.Incidents.Where(call => !call.IsPublished).ToArray())
                root.IncidentService.Publish(TowerId.South, call.Id);
            Refresh();
        }

        private IEnumerator CaptureExamples(string prefix)
        {
            yield return new WaitForSecondsRealtime(.8f);
            ScreenCapture.CaptureScreenshot(prefix + "-lobby.png");
            yield return new WaitForSecondsRealtime(.6f);
            Play();
            player.TryUseDesk();
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(prefix + "-choose.png");
            yield return new WaitForSecondsRealtime(.25f);
            FocusMonitor(false);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-observer.png");
            yield return null;
            yield return CaptureSignalScenario(prefix);
            // Criterion 6: zoom, pan and the selected call must survive Brigades -> «К карте».
            // CaptureScreenshot grabs the end of the current frame, so each change waits a frame before it.
            overviewView.SetZoom(2f);
            overviewView.PanBy(new Vector2(-90, 40));
            brigadeIncidentId = PendingBrigadeCalls().FirstOrDefault()?.Id;
            Refresh();
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-observer-map-zoom.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            ActivateTool(true, 3);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-observer-brigades.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            brigades.Find("К карте").GetComponent<Button>().onClick.Invoke();
            Refresh();
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-observer-map-return.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            overviewView.ResetView();
            brigadeIncidentId = null;
            yield return null;
            OpenSpotlights();
            ToggleSpotlight(0);
            ToggleSpotlight(2);
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot(prefix + "-spotlights.png");
            yield return null;
            ToggleSpotlight(TowerSpotlights.ToggleAll);
            SelectDetail(null);
            FocusMonitor(true);
            surveillance.OpenTowerScreen();
            yield return new WaitForSecondsRealtime(.7f);
            for (var frame = 0; frame < 60 && !surveillance.PanoramaReady && surveillance.CamerasPowered; frame++)
                yield return null;
            ScreenCapture.CaptureScreenshot(prefix + "-north-camera-1.png");
            yield return null;
            surveillance.SelectTowerHalf(1);
            yield return new WaitForSecondsRealtime(.7f);
            ScreenCapture.CaptureScreenshot(prefix + "-north-camera-2.png");
            yield return new WaitForSecondsRealtime(.6f);
            surveillance.ResetFrameCost();
            for (var channel = 0; channel < surveillance.ChannelCount; channel++)
            {
                surveillance.PreviewChannel(channel);
                yield return new WaitForSecondsRealtime(.32f);
                ScreenCapture.CaptureScreenshot($"{prefix}-cam-{channel + 1:00}.png");
                yield return new WaitForSecondsRealtime(.13f);
            }
            yield return terrain.GetComponent<ReserveForestRenderer>().Benchmark("desk HD surveillance");
            System.IO.File.WriteAllText(prefix + "-cctv-frame-cost.txt", surveillance.FrameCostReport());
            surveillance.Close();
            player.BeginWalking();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-walking.png");
            yield return new WaitForSecondsRealtime(.4f);
            var room = stations.ActiveTowerTransform;
            var view = observation.TargetCamera.transform;
            player.enabled = false;
            view.position = room.TransformPoint(new Vector3(3.6f, 1.78f, -3.5f));
            view.rotation = Quaternion.LookRotation(room.TransformPoint(new Vector3(-1.15f, 1.05f, 2.3f)) - view.position);
            yield return null;
            ScreenCapture.CaptureScreenshot(prefix + "-dispatch-room.png");
            yield return new WaitForSecondsRealtime(.4f);
            player.enabled = true;
            player.TryUseDesk();
            stations.TrySwitch(TowerId.South);
            yield return new WaitForSecondsRealtime(.55f);
            ShowMonitorChooser();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-south-choose.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            FocusMonitor(true);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-coordinator-right.png");
            yield return null;
            FocusMonitor(false);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-coordinator.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            // AC-8: the sensor map should show every layer, so the preview (only) adds one motion contact,
            // a fire call (heat) if none is open and an SOS on an awaiting call if none is pending.
            var captureSensors = new List<TowerTrackingNetwork.Sensor>();
            tracking.CopySensors(captureSensors);
            var captureMotion = new GameObject("Capture motion contact").transform;
            if (captureSensors.Count > 0)
            {
                captureMotion.position = captureSensors[0].Position + Vector3.right * captureSensors[0].Radius * .5f;
                tracking.RegisterTarget("capture-motion", captureMotion);
            }
            try
            {
                if (!root.Incidents.Incidents.Any(i => i.Type == IncidentType.Fire && i.Status != IncidentStatus.Resolved))
                    root.IncidentService.ReportFromTower(TowerId.North, "capture-sensors-fire", ReserveSectors.SharedBorder, IncidentType.Fire);
                var call = root.Incidents.VisibleTo(TowerId.North).FirstOrDefault(i => i.IsAwaitingDispatch);
                if (call != null && !root.Assistance.Requests.Any(r => r.Status == AssistanceRequestStatus.Requested))
                    root.AssistanceService.Request("capture-sos", TowerId.North, TowerId.South, call.Id);
            }
            catch (Exception error) { Debug.LogWarning("Sensor map capture setup: " + error.Message); }
            yield return new WaitForSecondsRealtime(.3f);
            ActivateTool(false, 1);
            yield return null;
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-coordinator-sensors.png");
            yield return new WaitForEndOfFrame();
            yield return null;
            tracking.UnregisterTarget("capture-motion");
            Destroy(captureMotion.gameObject);
            CloseSecurity();
            SelectDetail(null);
            yield return terrain.GetComponent<ReserveForestRenderer>().Benchmark("desk coordinator");
            yield return new WaitForSecondsRealtime(.55f);
            OpenFullMap();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-map.png");
            yield return new WaitForSecondsRealtime(.4f);
            fullMap.SetOpen(false);
            OpenSecurity();
            yield return new WaitForSecondsRealtime(.55f);
            ScreenCapture.CaptureScreenshot(prefix + "-security.png");
            yield return new WaitForSecondsRealtime(.55f);
            TogglePause();
            yield return new WaitForSecondsRealtime(.55f);
            ScreenCapture.CaptureScreenshot(prefix + "-pause.png");
            yield return new WaitForSecondsRealtime(.55f);
            ClosePause();
            Application.Quit();
        }

        private static RectTransform Layer(Transform parent, string name)
        {
            var layer = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(layer);
            return layer;
        }

        private static void Dim(Transform parent, Color color)
        {
            var image = Layer(parent, "Затемнение").gameObject.AddComponent<Image>();
            image.color = color;
        }

        private void BuildLobby(RectTransform layer)
        {
            Dim(layer, new Color32(8, 15, 17, 162));
            var left = Panel(layer, "Навигация", Vector2.up, new Vector2(30, -54), new Vector2(360, 472));
            Label(left, "ЗАПОВЕДНИК", new Rect(24, 27, 312, 57), 43, Ink);
            Label(left, "THE LAST WATCH", new Rect(26, 88, 310, 30), 17, Accent);
            play = Button(left, "БЫСТРАЯ ИГРА", new Rect(24, 163, 312, 52), Play, true);
            Button(left, "НАСТРОЙКИ", new Rect(24, 224, 312, 52), () => ShowOptions(0));
            Button(left, "РУКОВОДСТВО", new Rect(24, 285, 312, 52), () => ShowOptions(1));
            Button(left, "ВЫХОД", new Rect(24, 390, 312, 46), Application.Quit);
            var right = Panel(layer, "Лобби", TopRight, new Vector2(-30, -54), new Vector2(330, 365));
            Label(right, "КООПЕРАТИВ", new Rect(20, 14, 290, 38), 24, Ink);
            lobbyStatus = Label(right, "", new Rect(20, 57, 290, 79), 16, Muted, TextAnchor.UpperLeft);
            Button(right, "ДОБАВИТЬ ДРУГА +", new Rect(20, 143, 290, 42), ShowInvite);
            north = Button(right, "БАШНЯ А · НАБЛЮДАТЕЛЬ", new Rect(20, 194, 290, 37), () => stations.TrySwitch(TowerId.North));
            south = Button(right, "БАШНЯ Б · КООРДИНАТОР", new Rect(20, 237, 290, 37), () => stations.TrySwitch(TowerId.South));
            readyButton = Button(right, "ГОТОВ", new Rect(20, 291, 290, 42),
                () => coop.LocalReady = !coop.LocalReady, true);
            var time = Panel(layer, "Часы", Vector2.zero, new Vector2(30, 28), new Vector2(230, 70));
            clock = Label(time, "", new Rect(15, 7, 200, 54), 19, Ink);
        }

        private void BuildHud(RectTransform layer)
        {
            var header = Panel(layer, "Смена и обстановка", Vector2.up, new Vector2(18, -18), new Vector2(1244, 72));
            Label(header, "Диспетчерская заповедника", new Rect(16, 8, 410, 32), 24, Ink);
            // Tower A opens spotlights from its menu; tower B keeps this header button.
            coordinatorSpotlights = Button(header, "Прожекторы   [K]", new Rect(1024, 16, 204, 40), OpenSpotlights);
            shiftStatus = Label(header, "", new Rect(17, 42, 970, 22), 15, Muted);
            var tools = Panel(layer, "Операции", Vector2.up, new Vector2(18, -104), new Vector2(218, 494));
            Label(tools, "ОПЕРАЦИИ", new Rect(14, 12, 190, 28), 14, Accent);
            observerTools = Rect(tools, "Инструменты А", Vector2.up, Vector2.zero, tools.sizeDelta);
            coordinatorTools = Rect(tools, "Инструменты В", Vector2.up, Vector2.zero, tools.sizeDelta);
            BuildTools(observerTools, true);
            BuildTools(coordinatorTools, false);
            // Tower A opens the log from its menu; tower B keeps this button.
            Button(coordinatorTools, "Журнал и вызовы", new Rect(14, 364, 190, 40), OpenDispatch).gameObject.name = "Диспетчерская";
            cameraPowerHeading = Label(tools, "ПИТАНИЕ", new Rect(14, 414, 190, 22), 12, Muted);
            cameraPower = Button(tools, "Питание камер", new Rect(14, 440, 190, 40), surveillance.ToggleDeskPower);

            var mapPanel = Panel(layer, "Обзор заповедника", Vector2.up, new Vector2(248, -104), new Vector2(754, 494));
            Label(mapPanel, "Карта заповедника", new Rect(15, 12, 460, 38), 20, Ink);
            Button(mapPanel, "Развернуть карту", new Rect(556, 12, 184, 38), OpenFullMap, true);
            BuildOverviewMap(mapPanel);
            BuildBrigades(mapPanel);

            var status = Panel(layer, "Статус", Vector2.up, new Vector2(1014, -104), new Vector2(248, 494));
            Label(status, "ДОСТУПНЫЕ БРИГАДЫ", new Rect(14, 12, 220, 28), 14, Accent);
            teamNames = Label(status, "", new Rect(14, 47, 168, 119), 14, Ink, TextAnchor.UpperLeft);
            teamCounts = Label(status, "", new Rect(182, 47, 52, 119), 14, Accent, TextAnchor.UpperRight);
            teamNames.lineSpacing = teamCounts.lineSpacing = 1.25f;
            gatePanel = Rect(status, "Электросеть и ворота", Vector2.up, new Vector2(0, -181), new Vector2(248, 123));
            gridStatus = Label(gatePanel, "", new Rect(14, 4, 220, 24), 14, Accent);
            northGate = Button(gatePanel, "Ворота Север", new Rect(14, 32, 220, 36), () => infrastructure.RequestToggle(0));
            westGate = Button(gatePanel, "Ворота Запад", new Rect(14, 74, 220, 36), () => infrastructure.RequestToggle(1));

            var quick = Panel(layer, "Управление сеансом", LowerCenter, new Vector2(0, 18), new Vector2(1244, 90));
            Label(quick, "УПРАВЛЕНИЕ СЕАНСОМ", new Rect(14, 7, 300, 24), 14, Muted);
            dayButton = Button(quick, "День / Ночь", new Rect(14, 37, 192, 40), () => lighting.SetNight(!lighting.IsNight));
            rainButton = Button(quick, "Дождь", new Rect(218, 37, 192, 40), () => weather.SetRaining(!weather.IsRaining));
            Button(quick, "Выбор монитора", new Rect(422, 37, 192, 40), ShowMonitorChooser);
            nextTower = Button(quick, "Другая башня", new Rect(626, 37, 192, 40), () => stations.TrySwitch(
                stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North));
            Button(quick, "Встать", new Rect(830, 37, 192, 40), player.BeginWalking);
            Button(quick, "Меню", new Rect(1034, 37, 192, 40), TogglePause);

            detail = Panel(layer, "Выбранный инструмент", LowerCenter, new Vector2(0, 199), new Vector2(550, 270));
            detailText = Label(detail, "", new Rect(14, 14, 522, 175), 16, Ink, TextAnchor.UpperLeft);
            Button(detail, "Закрыть", new Rect(398, 194, 138, 34), () => SelectDetail(null));
            spotlightActions = Rect(detail, "Управление прожекторами", Vector2.up, new Vector2(14, -77), new Vector2(522, 100));
            for (int i = 0; i < spotlightButtons.Length; i++)
            {
                var index = i;
                spotlightButtons[i] = Button(spotlightActions, "", new Rect(i % 2 * 266, i / 2 * 46, 256, 38),
                    () => ToggleSpotlight(index));
                spotlightButtons[i].gameObject.name = SpotlightCorners[i];
            }
            publishButton = Button(detail, "Опубликовать", new Rect(14, 194, 200, 34), PublishSelected, true);
            publishButton.gameObject.name = "Publish incident";
            finishShiftButton = Button(detail, "Завершить смену", new Rect(14, 194, 210, 34), FinishShift, true);
            finishShiftButton.gameObject.name = "Finish shift";
            finishShiftButton.gameObject.SetActive(false);
            priorityActions = Rect(detail, "Действия координатора", Vector2.up, new Vector2(14, -143), new Vector2(522, 38));
            Button(priorityActions, "Следующий вызов", new Rect(0, 0, 160, 35), SelectNextPriorityIncident);
            var titles = new[] { "Низкий", "Обычный", "Высокий", "Критический" };
            for (var i = 0; i < titles.Length; i++)
            {
                var priority = (IncidentPriority)(i + 1);
                Button(priorityActions, titles[i], new Rect(168 + i * 88, 0, 83, 35), () => SetPriority(priority));
            }
            detail.gameObject.SetActive(false);
        }

        private void BuildLogistics()
        {
            foreach (var (id, _, anchor) in SecurityDashboard.Sectors)
            {
                var landmark = GameObject.Find(anchor);
                if (landmark) sectorPositions.Add(id, Planar(landmark.transform.position));
            }
            logistics = Layer(cameraSurface, "Координация бригад");
            Dim(logistics, new Color32(13, 21, 25, 255));
            var header = Panel(logistics, "Координация", Vector2.up, new Vector2(18, -18), new Vector2(1244, 68));
            Label(header, "Координация бригад", new Rect(16, 8, 430, 49), 24, Ink);
            Button(header, "Выбор монитора", new Rect(1024, 14, 204, 40), ShowMonitorChooser);

            var fleet = Panel(logistics, "GPS", Vector2.up, new Vector2(18, -102), new Vector2(738, 268));
            Label(fleet, "GPS БРИГАД · ТЕКУЩИЙ СЕКТОР → НАЗНАЧЕНИЕ", new Rect(16, 12, 700, 26), 16, Accent);
            logisticsTeams = Label(fleet, "", new Rect(16, 48, 700, 202), 17, Ink, TextAnchor.UpperLeft);
            var moving = Panel(logistics, "Контакты", Vector2.up, new Vector2(18, -384), new Vector2(738, 314));
            Label(moving, "ОТСЛЕЖИВАЕМЫЕ ОБЪЕКТЫ", new Rect(16, 12, 700, 26), 16, Accent);
            logisticsContacts = Label(moving, "", new Rect(16, 48, 700, 250), 17, Ink, TextAnchor.UpperLeft);
            var tasks = Panel(logistics, "Местные задачи", Vector2.up, new Vector2(772, -102), new Vector2(490, 596));
            Label(tasks, "МЕСТНЫЕ ЗАДАЧИ", new Rect(16, 12, 458, 26), 16, Accent);
            logisticsTasks = Label(tasks, "", new Rect(16, 48, 458, 530), 17, Ink, TextAnchor.UpperLeft);
            logistics.gameObject.SetActive(false);
        }

        private readonly Dictionary<string, Vector2> sectorPositions = new();
        private static Vector2 Planar(Vector3 position) => new(position.x, position.z);

        private string NearestSector(Vector2 position)
        {
            var nearest = "—";
            var distance = float.PositiveInfinity;
            foreach (var (id, point) in sectorPositions)
            {
                var candidate = (point - position).sqrMagnitude;
                if (candidate >= distance) continue;
                nearest = id;
                distance = candidate;
            }
            return nearest;
        }

        private string PatrolSector(PatrolUnit unit, Incident call)
        {
            if (unit.HasArrived) return call.SectorId;
            var depot = unit.Type == PatrolUnitType.FireCrew ? ReserveSectors.FireStation : ReserveSectors.RangerBase;
            if (!sectorPositions.TryGetValue(depot, out var start) ||
                !sectorPositions.TryGetValue(call.SectorId, out var destination)) return depot;
            var total = root.CalculateTravelTime(unit, call).TotalSeconds;
            var progress = 1f - (float)(unit.TravelRemaining.TotalSeconds / total);
            return NearestSector(Vector2.Lerp(start, destination, progress));
        }

        private void RefreshLogistics()
        {
            var active = root.Patrols.Units.Where(unit => unit.Status == PatrolUnitStatus.Dispatched).ToArray();
            logisticsTeams.text = string.Join("\n", active.Take(8).Select(unit =>
            {
                var call = root.Incidents.Incidents.FirstOrDefault(incident => incident.Id == unit.AssignmentId);
                if (call == null) return $"{TeamName(unit.Type)} · {unit.AssignmentId}";
                var current = SectorName(PatrolSector(unit, call));
                var route = unit.HasArrived ? $"{current} · на месте"
                    : $"{current} → {SectorName(call.SectorId)} · {Math.Ceiling(unit.TravelRemaining.TotalSeconds)} с";
                return $"{TeamName(unit.Type)} · {unit.Id}    {route}";
            }).DefaultIfEmpty("Нет бригад на выезде."));
            logisticsContacts.text = SensorSummary();
            logisticsTasks.text = string.Join("\n", root.Assistance.Requests
                .Where(request => request.TargetTower == TowerId.South &&
                    (request.Status == AssistanceRequestStatus.Requested || request.Status == AssistanceRequestStatus.Accepted))
                .Take(7).Select(request => $"{request.Id} · {(request.Status == AssistanceRequestStatus.Accepted ? "Принят" : "Ожидает подтверждения")}")
                .DefaultIfEmpty("Нет открытых запросов помощи."));
        }

        // Candidate label offsets around a landmark at 1x, in pixels (marker 116x26): centre, above/below, sides, diagonals.
        private static readonly Vector2[] OverviewLabelSpots =
        {
            new(0, 0), new(0, 30), new(0, -30), new(-120, 0), new(120, 0), new(0, 60), new(0, -60),
            new(-120, 30), new(120, 30), new(-120, -30), new(120, -30)
        };

        private static string SectorName(string id) => SectorNames.TryGetValue(id, out var name) ? name.Full : id;

        // Tower A's left-monitor map: wheel zooms 1x..3x, left drag pans within the map (SecurityMapGraphic,
        // drawn empty here: grid and perimeter off). Zoom, pan and the selected call live on these objects,
        // so they survive the brigades view covering the map.
        private void BuildOverviewMap(RectTransform mapPanel)
        {
            var viewport = Rect(mapPanel, "Область карты", Vector2.up, new Vector2(14, -62), new Vector2(726, 326));
            viewport.gameObject.AddComponent<RectMask2D>();
            var center = new Vector2(.5f, .5f);
            overviewChart = Rect(viewport, "Карта заповедника", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<RawImage>();
            overviewChart.texture = reserveChart;
            overviewChart.uvRect = new Rect(0, .12f, 1, .76f);
            overviewChart.raycastTarget = false;
            overviewView = Rect(viewport, "Масштаб карты", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<SecurityMapGraphic>();
            overviewView.ShowGrid = overviewView.ShowPerimeter = false;
            overviewView.ViewChanged = PositionOverviewMap;
            var summary = Panel(mapPanel, "Сводка происшествий", Vector2.up, new Vector2(14, -396), new Vector2(726, 82));
            overviewSummary = Label(summary, "", new Rect(8, 4, 710, 74), 13, Ink, TextAnchor.UpperLeft);

            var crop = overviewChart.uvRect;
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            var markerSize = new Vector2(116, 26);
            var view = viewport.sizeDelta;
            var margin = new Vector2(markerSize.x * .5f / view.x, markerSize.y * .5f / view.y);
            // Two labels collide when their 1x boxes (plus a 4 px gap) overlap, in normalised map units.
            var footprint = new Vector2((markerSize.x + 4) / view.x, (markerSize.y + 4) / view.y);
            foreach (var (id, _, anchor) in SecurityDashboard.Sectors)
            {
                var landmark = GameObject.Find(anchor);
                if (!landmark) continue;
                var point = landmark.transform.position - origin;
                var site = new Vector2((point.x / size.x - crop.x) / crop.width, (point.z / size.z - crop.y) / crop.height);
                // First free 1x offset around the landmark (as SecurityDashboard.AddSectorLabels), kept inside the 1x view.
                Vector2? free = null;
                foreach (var spot in OverviewLabelSpots)
                {
                    var candidate = new Vector2(Mathf.Clamp(site.x + spot.x / view.x, margin.x, 1 - margin.x),
                        Mathf.Clamp(site.y + spot.y / view.y, margin.y, 1 - margin.y));
                    if (overviewMarkers.Any(other => Mathf.Abs(other.Position.x - candidate.x) < footprint.x &&
                                                     Mathf.Abs(other.Position.y - candidate.y) < footprint.y)) continue;
                    free = candidate;
                    break;
                }
                var position = free ?? new Vector2(Mathf.Clamp(site.x, margin.x, 1 - margin.x), Mathf.Clamp(site.y, margin.y, 1 - margin.y));
                var marker = Button(overviewView.transform, SectorNames[id].Short, new Rect(0, 0, markerSize.x, markerSize.y), () =>
                {
                    if (stations.ActiveTower != TowerId.North) return;
                    var call = PendingBrigadeCalls().FirstOrDefault(incident => incident.SectorId == id);
                    selectedSectorId = id;
                    brigadeIncidentId = call?.Id;
                    SelectDetail(null);
                    dispatchOpen = false;
                    brigades.gameObject.SetActive(true);
                    RefreshBrigades();
                });
                var rect = (RectTransform)marker.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = center;
                overviewMarkers.Add((id, position, marker));
            }
            PositionOverviewMap();
        }

        private void PositionOverviewMap()
        {
            overviewChart.rectTransform.sizeDelta = overviewView.MapSize * overviewView.Zoom;
            overviewChart.rectTransform.anchoredPosition = overviewView.Pan;
            foreach (var (_, position, marker) in overviewMarkers)
                ((RectTransform)marker.transform).anchoredPosition = overviewView.Project(position);
        }

        private void RefreshOverviewMarkers(bool observer)
        {
            var selectedSector = Visible.FirstOrDefault(call => call.Id == brigadeIncidentId && call.IsAwaitingDispatch)?.SectorId ?? selectedSectorId;
            foreach (var (id, _, marker) in overviewMarkers)
            {
                var pending = Visible.Any(call => call.SectorId == id && call.IsAwaitingDispatch);
                var active = pending || Visible.Any(call => call.SectorId == id && call.Status == IncidentStatus.Assigned);
                var name = SectorNames[id].Short;
                Caption(marker, active ? $"{name} !" : name);
                marker.GetComponentInChildren<Text>().color = observer && id == selectedSector ? Warning : Ink;
                marker.interactable = observer;
                Style(marker, active);
            }
            if (overviewSummary)
                overviewSummary.text = string.Join("\n", Visible.Where(call => call.Status != IncidentStatus.Resolved)
                    .OrderByDescending(call => call.Priority).Take(4)
                    .Select(call => $"{SectorName(call.SectorId)} · {IncidentTypeName(call.Type)} · {PriorityName(call.Priority)} · {IncidentStatusName(call)}")
                    .DefaultIfEmpty("Опубликованных происшествий нет."));
        }

        private void BuildBrigades(RectTransform mapPanel)
        {
            brigades = Layer(mapPanel, "Карточки бригад");
            Dim(brigades, new Color32(20, 29, 34, 255));
            Label(brigades, "Бригады наблюдателя", new Rect(15, 12, 215, 37), 20, Ink);
            Button(brigades, "К карте", new Rect(577, 12, 161, 36), () => brigades.gameObject.SetActive(false));
            requestHelpButton = Button(brigades, "Запросить бригаду Б", new Rect(236, 12, 190, 36), RequestPartnerBrigade);
            reportSignalButton = Button(brigades, "Сообщить Б", new Rect(432, 12, 139, 36), ReportSignalToPartner);
            cameraButton = Button(brigades, "Камера сектора", new Rect(290, 61, 140, 36), ShowSectorCamera);
            reportTypeButton = Button(brigades, "", new Rect(436, 61, 108, 36), () =>
            {
                reportType = (IncidentType)(((int)reportType + 1) % Enum.GetValues(typeof(IncidentType)).Length);
                RefreshBrigades();
            });
            brigadeIncident = Label(brigades, "", new Rect(15, 55, 270, 56), 14, Ink, TextAnchor.UpperLeft);
            Button(brigades, "Следующий вызов", new Rect(550, 61, 188, 36), () =>
            {
                var pending = PendingBrigadeCalls();
                var index = Array.FindIndex(pending, call => call.Id == brigadeIncidentId);
                if (pending.Length > 0) brigadeIncidentId = pending[(index + 1) % pending.Length].Id;
                RefreshBrigades();
            });
            foreach (PatrolUnitType role in Enum.GetValues(typeof(PatrolUnitType)))
            {
                var index = brigadeCards.Count;
                var x = 15 + (index % 3) * 244;
                var y = 116 + (index / 3) * 175;
                var card = Panel(brigades, TeamName(role), Vector2.up, new Vector2(x, -y), new Vector2(230, 159));
                var portrait = Rect(card, "Портрет", Vector2.up, new Vector2(10, -8), new Vector2(72, 96)).gameObject.AddComponent<RawImage>();
                portrait.color = new Color32(28, 38, 44, 255);
                portrait.raycastTarget = false;
                portraits.Bind(role, portrait);
                Label(card, TeamName(role), new Rect(90, 8, 128, 40), 16, Accent);
                var status = Label(card, "", new Rect(90, 50, 128, 52), 14, Ink, TextAnchor.UpperLeft);
                var send = Button(card, "Отправить", new Rect(12, 110, 206, 36), () => SendBrigade(role));
                brigadeCards.Add((role, status, send));
            }
            brigades.gameObject.SetActive(false);
        }

        private void Notify(string text)
        {
            brigadeNotice = text;
            brigadeNoticeUntil = Time.unscaledTime + 6f;
            RefreshBrigades();
        }

        /// <summary>Tower A asks tower B for a crew on the selected published call (the existing assistance request).</summary>
        private void RequestPartnerBrigade()
        {
            if (stations.ActiveTower != TowerId.North || !brigades.gameObject.activeInHierarchy) return;
            var incident = PendingBrigadeCalls().FirstOrDefault(call => call.Id == brigadeIncidentId);
            if (incident == null) return;
            try
            {
                root.AssistanceService.Request(Guid.NewGuid().ToString("N"), TowerId.North, TowerId.South, incident.Id);
                Notify("Запрос бригады отправлен Б.");
            }
            catch (InvalidOperationException) { Notify("Запрос не принят: он уже отправлен или вызов не ждёт бригаду."); }
        }

        /// <summary>
        /// Tower A reports what it sees: the signal goes to tower B unpublished, B confirms and publishes it.
        /// The same sector and type reported again while still open creates nothing new.
        /// </summary>
        private void ReportSignalToPartner()
        {
            if (stations.ActiveTower != TowerId.North || selectedSectorId == null) return;
            if (root.Incidents.Incidents.Any(call => call.SectorId == selectedSectorId && call.Type == reportType &&
                                                    call.Status != IncidentStatus.Resolved))
            {
                Notify("Такой сигнал уже передан Б.");
                return;
            }
            var id = $"signal-{selectedSectorId}-{reportType}-{root.Incidents.Incidents.Count(call => call.SectorId == selectedSectorId && call.Type == reportType) + 1}";
            try
            {
                root.IncidentService.ReportFromTower(TowerId.North, id, selectedSectorId, reportType, asSignal: true);
                Notify($"Сигнал передан Б: {SectorName(selectedSectorId)} · {IncidentTypeName(reportType)}.");
            }
            catch (InvalidOperationException) { Notify("Этот сектор не виден с башни А."); }
        }

        /// <summary>Jumps to the CCTV channel of the selected sector on tower A's right monitor.</summary>
        private void ShowSectorCamera()
        {
            var sectorId = PendingBrigadeCalls().FirstOrDefault(call => call.Id == brigadeIncidentId)?.SectorId ?? selectedSectorId;
            var channel = SurveillanceMonitor.ChannelForSector(sectorId);
            if (stations.ActiveTower != TowerId.North || channel < 0) return;
            brigades.gameObject.SetActive(false);
            FocusMonitor(true);
            surveillance.PreviewChannel(channel);
        }

        private Incident[] PendingBrigadeCalls() => Visible.Where(call => call.IsAwaitingDispatch)
            .OrderByDescending(call => call.Priority).ThenByDescending(call => call.Age).ToArray();

        private void RefreshBrigades()
        {
            if (brigades.gameObject.activeInHierarchy) portraits.RenderOnce(this);
            var pending = PendingBrigadeCalls();
            var incident = pending.FirstOrDefault(call => call.Id == brigadeIncidentId);
            brigadeIncidentId = incident?.Id;
            var sectorId = incident?.SectorId ?? selectedSectorId;
            var notice = Time.unscaledTime < brigadeNoticeUntil ? "\n" + brigadeNotice : "";
            brigadeIncident.text = (incident == null && selectedSectorId != null
                ? $"Сектор: {SectorName(selectedSectorId)} · вызовов нет. Можно сообщить Б."
                : pending.Length == 0 ? "Нет вызовов, ожидающих отправки."
                : incident == null ? "Выберите на карте сектор с происшествием"
                : $"{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)} · {PriorityName(incident.Priority)}    ({Array.IndexOf(pending, incident) + 1}/{pending.Length})") + notice;
            var canObserve = sectorId != null && ReserveSectors.TryGet(sectorId, out var definition) &&
                definition.ObservingTowers.Contains(TowerId.North);
            requestHelpButton.interactable = incident != null && !root.Assistance.Requests.Any(r =>
                r.IncidentId == incident.Id && r.RequestingTower == TowerId.North &&
                (r.Status == AssistanceRequestStatus.Requested || r.Status == AssistanceRequestStatus.Accepted));
            reportSignalButton.interactable = incident == null && selectedSectorId != null && canObserve;
            cameraButton.interactable = SurveillanceMonitor.ChannelForSector(sectorId) >= 0;
            Caption(reportTypeButton, "Тип: " + IncidentTypeName(reportType));
            reportTypeButton.interactable = incident == null && selectedSectorId != null;
            foreach (var card in brigadeCards)
            {
                var total = root.Patrols.Units.Count(unit => unit.Owner == TowerId.North && unit.Type == card.Role);
                var available = root.Patrols.Units.Count(unit => unit.Owner == TowerId.North && unit.Type == card.Role &&
                    unit.Status == PatrolUnitStatus.Available);
                var unit = root.Patrols.FindAvailable(TowerId.North, card.Role);
                var correctRole = incident != null && PatrolSpecialization.RequiredFor(incident.Type) == card.Role;
                card.Send.interactable = correctRole && unit != null;
                card.Status.text = $"Доступно {available} из {total}\n" + (available == 0 ? "Нет свободной бригады"
                    : incident == null ? "Ожидает вызова" : correctRole ? $"К отправке · {unit.Id}" : "Другой профиль вызова");
            }
        }

        private void SendBrigade(PatrolUnitType role)
        {
            if (stations.ActiveTower != TowerId.North || !brigades.gameObject.activeInHierarchy) return;
            var incident = PendingBrigadeCalls().FirstOrDefault(call => call.Id == brigadeIncidentId);
            var unit = root.Patrols.FindAvailable(TowerId.North, role);
            if (incident == null || unit == null || PatrolSpecialization.RequiredFor(incident.Type) != role) return;
            if (!coop.Relay(CoopAction.Dispatch, incident.Id, unit.Id))
                root.IncidentService.AssignUnit(TowerId.North, incident.Id, unit.Id);
            RefreshBrigades();
        }

        private void BuildTools(Transform parent, bool observer)
        {
            var titles = observer
                ? new[] { "Карта", "Журнал", "Прожектора", "Бригады", "Время", "Громкая связь" }
                : new[] { "Мониторинг", "Датчики", "GPS бригад", "SOS / помощь", "Электросеть", "Приоритеты" };
            for (var i = 0; i < titles.Length; i++)
            {
                var index = i;
                Button(parent, titles[i], new Rect(14, 52 + i * 48, 190, 40), () => ActivateTool(observer, index));
            }
        }

        private void BuildDevicePrompt(RectTransform parent)
        {
            devicePrompt = Rect(parent, "Подсказка устройства", LowerCenter, new Vector2(0, 90), new Vector2(310, 40));
            var background = devicePrompt.gameObject.AddComponent<Image>();
            background.color = new Color32(12, 20, 25, 205);
            background.raycastTarget = false;
            var keycap = Rect(devicePrompt, "Клавиша", Vector2.up, new Vector2(8, -7), new Vector2(26, 26));
            var keyFill = keycap.gameObject.AddComponent<Image>();
            keyFill.color = new Color32(44, 59, 68, 230);
            keyFill.raycastTarget = false;
            var outline = keycap.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(142, 164, 176, 155);
            outline.effectDistance = new Vector2(1, -1);
            deviceKey = Label(keycap, "", new Rect(0, 0, 26, 26), 15, Ink, TextAnchor.MiddleCenter);
            deviceAction = Label(devicePrompt, "", new Rect(44, 0, 258, 40), 15, Ink);
            var status = Panel(devicePrompt, "Сообщение рации", LowerCenter, new Vector2(0, 47), new Vector2(310, 58));
            status.GetComponent<Image>().color = new Color32(12, 20, 25, 220);
            deviceStatus = Label(status, "", new Rect(10, 3, 290, 52), 14, Ink);
            devicePrompt.gameObject.SetActive(false);
        }

        private void UpdateDevicePrompt(Keyboard keyboard, bool escapePressed)
        {
            var zone = InMenu ? null : player.NearbyInteraction();
            if (promptedZone != zone)
            {
                promptedZone = zone;
                showDeviceStatus = false;
            }
            devicePrompt.gameObject.SetActive(zone);
            if (!zone) return;

            switch (zone.Device)
            {
                case TowerInteractionZone.DeviceType.Floodlights:
                    if (!escapePressed && keyboard?.kKey.wasPressedThisFrame == true)
                        ToggleSpotlight(zone.SpotlightIndex);
                    deviceKey.text = "K";
                    deviceAction.text = ActiveSpotlights && ActiveSpotlights.IsOn(zone.SpotlightIndex)
                        ? "Выключить прожектор" : "Включить прожектор";
                    break;
                case TowerInteractionZone.DeviceType.Radio:
                    if (!escapePressed && keyboard?.rKey.wasPressedThisFrame == true)
                    {
                        radio.SendCall(0);
                        showDeviceStatus = true;
                    }
                    deviceKey.text = "R";
                    deviceAction.text = "Проверить связь по рации";
                    break;
                case TowerInteractionZone.DeviceType.RadioPanel:
                    if (!escapePressed && keyboard?.yKey.wasPressedThisFrame == true)
                    {
                        radio.SendCall(1);
                        showDeviceStatus = true;
                    }
                    deviceKey.text = "Y";
                    deviceAction.text = "Запросить статус по радио";
                    break;
                case TowerInteractionZone.DeviceType.Binoculars:
                    deviceKey.text = "E";
                    deviceAction.text = "Посмотреть в бинокль";
                    break;
                case TowerInteractionZone.DeviceType.Receiver:
                    if (!escapePressed && keyboard?.tKey.wasPressedThisFrame == true)
                        showDeviceStatus = !showDeviceStatus;
                    deviceKey.text = "T";
                    deviceAction.text = showDeviceStatus ? "Скрыть сообщение" : "Проверить радиоприёмник";
                    break;
            }
            deviceStatus.transform.parent.gameObject.SetActive(showDeviceStatus);
            if (showDeviceStatus) deviceStatus.text = radio.LatestMessage;
        }

        private void BuildPause(RectTransform layer)
        {
            Dim(layer, new Color32(5, 11, 12, 180));
            var panel = Panel(layer, "Управление паузой", new Vector2(.5f, .5f), Vector2.zero, new Vector2(360, 505));
            Label(panel, "ПАУЗА СМЕНЫ", new Rect(20, 13, 320, 42), 28, Ink, TextAnchor.MiddleCenter);
            Button(panel, "ПРОДОЛЖИТЬ", new Rect(20, 62, 320, 38), ClosePause, true);
            Button(panel, "НАСТРОЙКИ", new Rect(20, 106, 320, 38), () => ShowOptions(0));
            Button(panel, "ПРИГЛАСИТЬ ДРУГА +", new Rect(20, 150, 320, 38), ShowInvite);
            Button(panel, "ЖУРНАЛ СМЕНЫ", new Rect(20, 194, 320, 38), () => ShowOptions(2));
            Button(panel, "ВЫЙТИ В ГЛАВНОЕ МЕНЮ", new Rect(20, 238, 320, 38), ReturnToLobby);
            Button(panel, "ВЫЙТИ ИЗ ИГРЫ", new Rect(20, 282, 320, 38), Application.Quit);
            Label(panel, "КООПЕРАТИВ · СВЯЗЬ", new Rect(20, 333, 320, 26), 16, Accent);
            pauseStatus = Label(panel, "", new Rect(20, 363, 320, 83), 15, Ink, TextAnchor.UpperLeft);
            Button(panel, "ПЕРЕДАТЬ БРИГАДУ", new Rect(20, 451, 320, 38), () =>
            {
                ClosePause();
                if (shareCrew && shareCrew.interactable) shareCrew.onClick.Invoke();
                else SelectDetail("Помощь");
            });
        }

        private void BuildOptions(RectTransform panel)
        {
            settingsTitle = Label(panel, "", new Rect(20, 14, 510, 200), 17, Ink, TextAnchor.UpperLeft);
            sessionSettings = Layer(panel, "Графика и звук");
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                renderPipeline = pipeline;
                Label(sessionSettings, "Масштаб 3D-рендера", new Rect(20, 103, 510, 28), 16, Muted);
                renderScaleButtons = new Button[RenderScalePercentages.Length];
                for (var index = 0; index < renderScaleButtons.Length; index++)
                {
                    var scale = RenderScalePercentages[index];
                    renderScaleButtons[index] = Button(sessionSettings, $"{scale}%", new Rect(20 + index * 130, 138, 113, 40),
                        () => SetRenderScale(scale, true));
                }
                var saved = PlayerPrefs.GetInt(RenderScalePreference, 100);
                SetRenderScale(RenderScalePercentages.Contains(saved) ? saved : 100, false);
            }
            Button(sessionSettings, "4K UHD · полный экран", new Rect(20, 190, 243, 40),
                () => Screen.SetResolution(3840, 2160, FullScreenMode.FullScreenWindow));
            Button(sessionSettings, "1080p · окно", new Rect(277, 190, 243, 40),
                () => Screen.SetResolution(1920, 1080, FullScreenMode.Windowed));
            cinematicFocus = GameObject.Find("Reserve cinematic focus")?.GetComponent<Volume>();
            if (cinematicFocus)
            {
                cinematicFocusEnabled = PlayerPrefs.GetInt(CinematicFocusPreference, 0) != 0;
                cinematicFocusButton = Button(sessionSettings, FocusLabel(), new Rect(20, 293, 243, 40), () =>
                {
                    cinematicFocusEnabled = !cinematicFocusEnabled;
                    cinematicFocusButton.GetComponentInChildren<Text>().text = FocusLabel();
                    PlayerPrefs.SetInt(CinematicFocusPreference, cinematicFocusEnabled ? 1 : 0);
                    PlayerPrefs.Save();
                });
            }
            Slider(sessionSettings, "Громкость рации", 254, radio.Volume, value => radio.Volume = value);
            Button(panel, "ЗАКРЫТЬ", new Rect(365, 293, 165, 40), () => options.gameObject.SetActive(false));
        }

        private string FocusLabel() => cinematicFocusEnabled ? "Кинофокус · вкл." : "Кинофокус · выкл.";

        private void SetRenderScale(int percent, bool save)
        {
            renderPipeline.renderScale = percent / 100f;
            if (observation.TargetCamera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData))
            {
                var enableShadows = percent >= 85;
                var newlyEnabled = enableShadows && !cameraData.renderShadows;
                cameraData.renderShadows = enableShadows;
                if (save && newlyEnabled && terrain.TryGetComponent<ReserveForestRenderer>(out var forest))
                    forest.WarmupForest();
            }
            for (var index = 0; index < renderScaleButtons.Length; index++)
            {
                var label = renderScaleButtons[index].GetComponentInChildren<Text>();
                var scale = RenderScalePercentages[index];
                label.text = scale == percent ? $"{scale}% · Активно" : $"{scale}%";
            }
            if (!save) return;
            PlayerPrefs.SetInt(RenderScalePreference, percent);
            PlayerPrefs.Save();
        }

        private void BuildInvite(RectTransform panel)
        {
            Label(panel, "ПРИГЛАШЕНИЕ НАПАРНИКА", new Rect(20, 15, 504, 38), 24, Ink);
            inviteStatus = Label(panel, "", new Rect(20, 60, 504, 82), 16, Muted, TextAnchor.UpperLeft);
            address = Input(panel, "IP-адрес хоста", new Rect(20, 151, 322, 43));
            code = Input(panel, "Код входа", new Rect(353, 151, 171, 43));
            Button(panel, "СОЗДАТЬ", new Rect(20, 211, 153, 43), coop.Host);
            Button(panel, "ПОДКЛЮЧИТЬСЯ", new Rect(184, 211, 170, 43), () => coop.Join(address.text.Trim(), code.text.Trim()), true);
            Button(panel, "ОТКЛЮЧИТЬСЯ", new Rect(365, 211, 159, 43), coop.Stop);
            Button(panel, "ЗАКРЫТЬ", new Rect(368, 289, 156, 43), () => invite.gameObject.SetActive(false));
        }

        private static InputField Input(Transform parent, string hint, Rect bounds)
        {
            var rect = Rect(parent, hint, Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size);
            rect.gameObject.AddComponent<Image>().color = new Color32(31, 43, 43, 255);
            var input = rect.gameObject.AddComponent<InputField>();
            var textBounds = new Rect(10, 0, bounds.width - 20, bounds.height);
            input.textComponent = Label(rect, "", textBounds, 16, Ink);
            input.placeholder = Label(rect, hint, textBounds, 16, Muted);
            return input;
        }

        private static Slider Slider(Transform parent, string title, int y, float volume, Action<float> change)
        {
            Label(parent, title, new Rect(20, y - 22, 250, 22), 14, Muted);
            var body = Rect(parent, title, Vector2.up, new Vector2(30, -y), new Vector2(280, 28));
            var slider = body.gameObject.AddComponent<Slider>();
            var track = Rect(body, "Дорожка", new Vector2(0, .5f), Vector2.zero, new Vector2(280, 4));
            track.gameObject.AddComponent<Image>().color = Muted;
            var container = Layer(body, "Ход ползунка");
            container.offsetMin = new Vector2(9, 0);
            container.offsetMax = new Vector2(-9, 0);
            var knob = Rect(container, "Ручка", new Vector2(.5f, .5f), Vector2.zero, new Vector2(18, 26));
            slider.targetGraphic = knob.gameObject.AddComponent<Image>();
            slider.targetGraphic.color = Accent;
            slider.handleRect = knob;
            slider.value = volume;
            slider.onValueChanged.AddListener(value => change(value));
            return slider;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var escapePressed = keyboard?.escapeKey.wasPressedThisFrame == true;
            if (escapePressed && !lobby.gameObject.activeSelf) TogglePause();
            if (pause.gameObject.activeSelf)
            {
                UpdateSimulationPause();
                pause.GetComponent<CanvasGroup>().interactable =
                    !options.gameObject.activeSelf && !invite.gameObject.activeSelf;
            }

            if (!player.IsWalking && !InMenu && keyboard?.kKey.wasPressedThisFrame == true &&
                !invite.gameObject.activeSelf && !options.gameObject.activeSelf)
                ToggleSpotlight(TowerSpotlights.ToggleAll);

            UpdateDevicePrompt(keyboard, escapePressed);

            AttachDeskSurfaces();
            var seated = !player.IsWalking && !InMenu;
            if (cinematicFocus)
                cinematicFocus.weight = cinematicFocusEnabled && player.IsWalking && !player.IsUsingBinoculars && !InMenu ? 1f : 0f;
            deskPrompt.gameObject.SetActive(!InMenu && (player.CanUseDesk || !player.IsWalking));
            walkingActions.gameObject.SetActive(!InMenu && player.IsWalking && player.HasLeftDesk && !player.IsUsingBinoculars);
            if (walkingActions.gameObject.activeSelf)
                flashlightAction.GetComponentInChildren<Text>().text = player.FlashlightOn ? "U · Фонарь вкл." : "U · Фонарь";
            if (seated && !deskWasSeated) ShowMonitorChooser();
            if (seated && !Mathf.Approximately(framedAspect, observation.TargetCamera.aspect))
            {
                framedAspect = observation.TargetCamera.aspect;
                if (choosingMonitor) player.FrameDeskPair();
                else player.FocusDesk(secondaryScreen);
            }
            deskWasSeated = seated || (!player.IsWalking && InMenu);
            var mouse = Mouse.current;
            if (mouse?.leftButton.wasPressedThisFrame == true)
                TryFocusDeskDisplay(mouse.position.ReadValue());
            hud.gameObject.SetActive(seated && !choosingMonitor && !secondaryScreen);
            ShowLegacyHud(seated && !choosingMonitor && !secondaryScreen && dispatchOpen);
            surveillance.SetDeskActive(seated);
            var showLogistics = stations.ActiveTower == TowerId.South;
            logistics.gameObject.SetActive(showLogistics);
            cameraControls.gameObject.SetActive(!showLogistics);
            cameraRaycaster.enabled = seated && !choosingMonitor && secondaryScreen;
            consoleSurface.GetComponent<GraphicRaycaster>().enabled = seated && !choosingMonitor && !secondaryScreen;
            if (player.IsWalking)
            {
                dispatchOpen = false;
                fullMap.SetOpen(false);
                choosingMonitor = false;
                secondaryScreen = false;
                CloseSecurity();
                surveillance.SetRightMonitorFocused(false);
            }
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + .2f;
                Refresh();
                deskSecurity?.Refresh();
                fullMap.Refresh();
            }
        }

        private void Refresh()
        {
            if (lobby.gameObject.activeSelf && root.Session.State == GameSessionState.Running) LeaveLobby();
            if (root.Session.State == GameSessionState.Running && shiftStartedAt < 0)
                shiftStartedAt = Time.unscaledTimeAsDouble;
            if (shiftOutcomePanel && root.Session.State == GameSessionState.Finished && !shiftOutcomePanel.gameObject.activeSelf)
                ShowShiftOutcome();
            var observer = stations.ActiveTower == TowerId.North;
            if (deskSecurity != null)
            {
                deskSecurity.SetOpen(!observer && securityOpen);
                deskSecurityRaycaster.enabled = !observer && securityOpen && !player.IsWalking && !InMenu &&
                    Cursor.lockState != CursorLockMode.Locked;
            }
            RefreshOverviewMarkers(observer);
            observerTools.gameObject.SetActive(observer);
            coordinatorTools.gameObject.SetActive(!observer);
            coordinatorSpotlights.gameObject.SetActive(!observer);
            var role = observer ? "БАШНЯ А · НАБЛЮДАТЕЛЬ" : "БАШНЯ Б · КООРДИНАТОР";
            var now = DateTime.Now;
            var activeCall = Visible.FirstOrDefault(incident => incident.Status != IncidentStatus.Resolved);
            var assistance = root.Assistance.Requests.FirstOrDefault(request =>
                request.TargetTower == stations.ActiveTower && request.Status == AssistanceRequestStatus.Requested);
            gatePanel.gameObject.SetActive(!observer);
            cameraPower.gameObject.SetActive(observer);
            cameraPowerHeading.gameObject.SetActive(observer);
            Caption(cameraPower, surveillance.CamerasPowered ? "ВКЛЮЧЕНО" : "ВЫКЛЮЧЕНО");
            Style(cameraPower, surveillance.CamerasPowered);

            if (!observer)
            {
                gridStatus.text = $"ЭНЕРГОСЕТЬ · {(infrastructure.MovingCount == 0 ? "дежурный режим" : "приводы в работе")}";
                Caption(northGate, infrastructure.IsOpen(0) ? "Север · закрыть" : "Север · открыть");
                Caption(westGate, infrastructure.IsOpen(1) ? "Запад · закрыть" : "Запад · открыть");
            }
            var alert = !observer && assistance != null
                ? "SOS · " + SectorName(root.Incidents.GetIncident(assistance.IncidentId).SectorId)
                : !observer && activeCall != null ? "Событие · " + SectorName(activeCall.SectorId)
                : weather.IsRaining ? "Дождь · видимость ограничена"
                : weather.Fog && weather.Fog.Strength > .05f ? "Туман · видимость ограничена"
                : lighting.IsNight ? "6 °C" : "14 °C";
            if (!string.IsNullOrEmpty(coop.LastRejection) &&
                Time.realtimeSinceStartupAsDouble - coop.LastRejectionAt < RejectionShownSeconds)
                alert = coop.LastRejection;
            shiftStatus.text = $"{role}    /    {now:HH:mm} · {(lighting.IsNight ? "НОЧЬ" : "ДЕНЬ")}    /    {alert}";
            var owned = root.Patrols.Units.Where(unit => unit.Owner == stations.ActiveTower).GroupBy(unit => unit.Type).ToArray();
            teamNames.text = string.Join("\n", owned.Select(group => TeamName(group.Key)));
            teamCounts.text = string.Join("\n", owned.Select(group =>
                $"{group.Count(unit => unit.Status == PatrolUnitStatus.Available)} / {group.Count()}"));
            var waiting = coop.PlayingOnline || coop.HasConnectionAttempt;
            var link = coop.Connected ? (coop.PartnerReady ? "Напарник готов" : "Напарник подключён · не готов") : waiting ? "Ожидание напарника..." : "Одиночная игра";
            lobbyStatus.text = $"{link}\n{role}";
            pauseStatus.text = $"Вы: {role}\nНапарник: {(coop.Connected ? "в сети" : "не подключён")}\n" +
                (waiting ? "Смена продолжается в сетевой игре." : "Запрос помощи доступен в диспетчерской.");
            inviteStatus.text = $"{link}\n{coop.Status}" + (string.IsNullOrEmpty(coop.InviteCode) ? "" : $"\nКод приглашения: {coop.InviteCode}");
            clock.text = $"{now:HH:mm}\n{now:dd.MM.yyyy}";
            north.interactable = !waiting && !observer;
            south.interactable = !waiting && observer;
            nextTower.interactable = !waiting;
            play.interactable = !waiting || (coop.Connected && coop.LocalReady && coop.PartnerReady);
            dayButton.interactable = lighting;
            rainButton.interactable = weather;
            Caption(dayButton, lighting.IsNight ? "День" : "Ночь");
            Caption(rainButton, weather.IsRaining ? "Дождь: вкл" : "Дождь: выкл");
            readyButton.gameObject.SetActive(waiting);
            Caption(readyButton, coop.LocalReady ? "✓ ГОТОВ" : "ГОТОВ");
            if (selectedDetail != null) RefreshDetail();
            if (observer && brigades.gameObject.activeInHierarchy) RefreshBrigades();
            if (!observer && logistics.gameObject.activeInHierarchy) RefreshLogistics();
            if (options.gameObject.activeSelf && section == 2) RefreshJournal();
        }

        private void ShowLegacyHud(bool visible)
        {
            legacyHud.alpha = visible ? 1 : 0;
            legacyHud.interactable = visible;
            legacyHud.blocksRaycasts = visible;
            if (!visible && drawer.HasOpenPage) drawer.ClosePage();
        }

        private static string TeamName(PatrolUnitType type) => type switch
        {
            PatrolUnitType.FireCrew          => "Пожарные",
            PatrolUnitType.Ranger            => "Егеря",
            PatrolUnitType.Maintenance       => "Техники",
            PatrolUnitType.SearchAndRescue   => "Спасатели",
            PatrolUnitType.WildlifeSpecialist => "Биологи",
            PatrolUnitType.Hunter            => "Охотники",
            _                               => type.ToString()
        };

        private void ActivateTool(bool observer, int index)
        {
            if (!observer && index == 5) { SelectDetail("Приоритеты"); return; }
            if (observer)
            {
                brigades.gameObject.SetActive(false);
                switch (index)
                {
                    case 0:
                        dispatchOpen = false;
                        SelectDetail(null);
                        break;
                    case 1:
                        SelectDetail(null);
                        dispatchOpen = true;
                        break;
                    case 2:
                        OpenSpotlights();
                        break;
                    case 3:
                        dispatchOpen = false;
                        SelectDetail(null);
                        brigades.gameObject.SetActive(true);
                        RefreshBrigades();
                        break;
                    case 4:
                        SelectDetail("Время смены");
                        break;
                    case 5:
                        PlayLoudspeaker();
                        SelectDetail("Громкоговоритель");
                        break;
                }
                return;
            }

            if (index <= 1) { OpenSecurity(index == 1); return; }
            SelectDetail(index switch
            {
                2 => "GPS бригад",
                4 => "Электросеть",
                _ => "Помощь"
            });
            if (index == 3 && !player.IsWalking) { dispatchOpen = true; drawer.TogglePage(1); }
        }

        /// <summary>Opens tower B's security map; <paramref name="sensorMap"/> is the «Датчики» view with all sensor layers.</summary>
        private void OpenSecurity(bool sensorMap = false)
        {
            if (player.IsWalking || !tracking.CanRead || deskSecurity == null) return;
            securityOpen = true;
            securityMonitorSurface.SetAsLastSibling();
            deskSecurity.ShowSensorMap(sensorMap);
            deskSecurity.SetOpen(true);
            deskSecurityRaycaster.enabled = true;
        }

        private void CloseSecurity()
        {
            securityOpen = false;
            deskSecurity?.SetOpen(false);
            if (deskSecurityRaycaster) deskSecurityRaycaster.enabled = false;
        }

        private void OpenSpotlights()
        {
            dispatchOpen = false;
            CloseSecurity();
            brigades.gameObject.SetActive(false);
            SelectDetail(SpotlightTitle);
        }

        private void ToggleSpotlight(int index)
        {
            if (root.Session.State != GameSessionState.Running || !ActiveSpotlights) return;
            if (coop && coop.Relay(CoopAction.ToggleSpotlight, index.ToString())) return;
            ActiveSpotlights.Toggle(index);
            if (selectedDetail == SpotlightTitle) RefreshDetail();
        }

        private void SelectDetail(string title)
        {
            selectedDetail = title;
            detail.gameObject.SetActive(title != null);
            if (title != null) RefreshDetail();
        }

        private void RefreshDetail()
        {
            var showSpotlights = selectedDetail == SpotlightTitle;
            spotlightActions.gameObject.SetActive(showSpotlights);
            if (showSpotlights)
            {
                var lights = ActiveSpotlights;
                for (int i = 0; i < spotlightButtons.Length; i++)
                {
                    var button = spotlightButtons[i];
                    var on = lights && lights.IsOn(i);
                    button.interactable = lights && root.Session.State == GameSessionState.Running;
                    button.GetComponentInChildren<Text>().text = $"{SpotlightCorners[i]} · {(on ? "ВКЛ" : "ВЫКЛ")}";
                    Style(button, on);
                }
            }

            priorityActions.gameObject.SetActive(selectedDetail == "Приоритеты" && stations.ActiveTower == TowerId.South);
            publishButton.gameObject.SetActive(selectedDetail == "Приоритеты" && stations.ActiveTower == TowerId.South);
            if (finishShiftButton)
                finishShiftButton.gameObject.SetActive(selectedDetail == "Время смены" && root.Session.State == GameSessionState.Running);
            var content = selectedDetail switch
            {
                SpotlightTitle => "K · Включить все или погасить работающие",
                "Приоритеты" => PrioritySummary(),
                "Время смены" => ShiftTimeSummary(),
                "Теплосигналы" => SecurityDashboard.HeatReadout(Visible, SectorName),
                "Громкоговоритель" => "Передан звуковой сигнал у башни.",
                "Электросеть" => PowerGridSummary(),
                "GPS бригад" => string.Join("\n", root.Patrols.Units.Where(unit => unit.Status == PatrolUnitStatus.Dispatched)
                    .Select(unit => $"{unit.Id}   {unit.AssignmentId}   {Math.Ceiling(unit.TravelRemaining.TotalSeconds)} с")
                    .DefaultIfEmpty("Бригады в пути отсутствуют.")),
                "Помощь" => "Откройте «Связь» на рабочем терминале, чтобы запросить, подтвердить или завершить помощь.",
                "Бригады" => "Откройте карточки бригад за рабочим столом.",
                _ => "Управление · Башня А"
            };
            detailText.text = $"{selectedDetail.ToUpperInvariant()}\n\n{content}";
        }

        private Incident[] PriorityCalls() => Visible.Where(call => call.IsAwaitingDispatch)
            .OrderBy(call => call.Id, StringComparer.Ordinal).ToArray();

        private void SelectNextPriorityIncident()
        {
            var pending = PriorityCalls();
            var index = Array.FindIndex(pending, call => call.Id == priorityIncidentId);
            if (pending.Length > 0) priorityIncidentId = pending[(index + 1) % pending.Length].Id;
            RefreshDetail();
        }

        private string PrioritySummary()
        {
            var pending = PriorityCalls();
            var incident = pending.FirstOrDefault(call => call.Id == priorityIncidentId) ?? pending.FirstOrDefault();
            priorityIncidentId = incident?.Id;
            foreach (var action in priorityActions.GetComponentsInChildren<Button>()) action.interactable = incident != null;
            publishButton.interactable = incident != null && !incident.IsPublished;
            return incident == null ? "Нет вызовов, ожидающих отправки."
                : $"{(incident.IsPublished ? "" : "СИГНАЛ · не опубликован, башня А его не видит\n")}{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)}\n{incident.Id} · {PriorityName(incident.Priority)}" +
                  (incident.IsPublished ? " · опубликовано" : "\nВыберите приоритет и нажмите «Опубликовать».");
        }

        /// <summary>Tower B confirms the selected signal: publishes it with its current priority (idempotent on the host).</summary>
        private void PublishSelected()
        {
            if (stations.ActiveTower != TowerId.South || selectedDetail != "Приоритеты") return;
            var incident = PriorityCalls().FirstOrDefault(call => call.Id == priorityIncidentId);
            if (incident == null || incident.IsPublished) return;
            if (!coop.Relay(CoopAction.PublishIncident, incident.Id, incident.Priority.ToString()))
                root.IncidentService.Publish(TowerId.South, incident.Id, incident.Priority);
            RefreshDetail();
        }

        private void SetPriority(IncidentPriority priority)
        {
            if (stations.ActiveTower != TowerId.South || selectedDetail != "Приоритеты" ||
                !PriorityCalls().Any(call => call.Id == priorityIncidentId)) return;
            if (!coop.Relay(CoopAction.SetPriority, priorityIncidentId, priority.ToString()))
                root.Incidents.SetPriority(TowerId.South, priorityIncidentId, priority);
            RefreshDetail();
        }

        private string SensorSummary()
        {
            tracking.CopyContacts(contacts);
            return contacts.Count == 0 ? "Активных отметок движения нет." : string.Join("\n", contacts.Take(6)
                .Select(contact => $"{contact.SensorId} · {contact.TargetId} · {SectorName(NearestSector(Planar(contact.Position)))}"));
        }

        private void PlayLoudspeaker()
        {
            if (!siren)
            {
                const int rate = 22050;
                var samples = new float[rate * 2];
                for (var i = 0; i < samples.Length; i++)
                {
                    var t = i / (float)rate;
                    var envelope = Mathf.Clamp01(t * 12) * Mathf.Clamp01((2 - t) * 8);
                    samples[i] = .20f * envelope * Mathf.Sin(2 * Mathf.PI * (550 * t + 26 * Mathf.Sin(t * 3)));
                }
                siren = AudioClip.Create("Tower loudspeaker", samples.Length, 1, rate, false);
                siren.SetData(samples, 0);
            }
            if (!speaker)
            {
                speaker = new GameObject("Tower loudspeaker", typeof(AudioSource)).GetComponent<AudioSource>();
                speaker.transform.SetParent(transform, false);
                speaker.spatialBlend = 1;
                speaker.minDistance = 6;
                speaker.maxDistance = 100;
                speaker.playOnAwake = false;
            }
            speaker.transform.position = stations.ActiveTowerTransform.position + Vector3.up * 3;
            if (!speaker.isPlaying) speaker.PlayOneShot(siren);
        }

        private void Play()
        {
            if ((coop.PlayingOnline || coop.HasConnectionAttempt) && (!coop.Connected || !coop.LocalReady || !coop.PartnerReady))
            {
                ShowInvite();
                return;
            }
            if (root.Session.State != GameSessionState.Running)
                startShift.onClick.Invoke();
            else LeaveLobby();
        }

        private void LeaveLobby()
        {
            if (closingMenu || !lobby.gameObject.activeSelf || root.Session.State != GameSessionState.Running) return;
            lighting.SetNight(true);
            lobby.gameObject.SetActive(false);
            player.BeginWalking();
            invite.gameObject.SetActive(false);
            options.gameObject.SetActive(false);
            player.IsInterfaceOpen = false;
        }

        private void ReturnToLobby()
        {
            closingMenu = true;
            shiftStartedAt = -1;
            if (shiftOutcomePanel) shiftOutcomePanel.gameObject.SetActive(false);
            ClosePause();
            if (!coop.IsGuest && (coop.PlayingOnline || coop.HasConnectionAttempt)) coop.Stop();
            WorldAutoLoadController.ReloadFresh(gameObject.scene);
        }

        private void BuildShiftOutcome(RectTransform layer)
        {
            Dim(layer, new Color32(5, 11, 12, 210));
            var panel = Panel(layer, "Карточка итогов смены", new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 340));
            shiftOutcomeTitle = Label(panel, "ИТОГИ СМЕНЫ", new Rect(24, 18, 472, 40), 24, Accent, TextAnchor.MiddleCenter);
            shiftOutcomeStats = Label(panel, "", new Rect(28, 70, 464, 178), 17, Ink, TextAnchor.UpperLeft);
            Button(panel, "НОВАЯ СМЕНА", new Rect(28, 268, 224, 44), ReturnToLobby, true);
            Button(panel, "ВЫХОД", new Rect(268, 268, 224, 44), Application.Quit);
        }

        private void FinishShift()
        {
            if (root.Session.State != GameSessionState.Running) return;
            if (!coop.Relay(CoopAction.EndShift))
                root.SessionService.Finish();
            ShowShiftOutcome();
        }

        private void ShowShiftOutcome()
        {
            if (!shiftOutcomePanel) return;
            var outcome = ShiftOutcomeEvaluator.Evaluate(root.Session, root.IncidentService.Incidents);
            var elapsed = shiftStartedAt >= 0 ? TimeSpan.FromSeconds(Math.Max(0, Time.unscaledTimeAsDouble - shiftStartedAt)) : TimeSpan.Zero;
            var success = outcome.Status == ShiftOutcomeStatus.Success;
            shiftOutcomeTitle.text = success ? "СМЕНА ЗАВЕРШЕНА · УСПЕХ" : "СМЕНА ЗАВЕРШЕНА · ЕСТЬ ОТКРЫТЫЕ ВЫЗОВЫ";
            shiftOutcomeTitle.color = success ? Accent : Warning;
            shiftOutcomeStats.text =
                $"Итоговые очки: {outcome.Score}\n" +
                $"Закрыто происшествий: {outcome.ResolvedIncidents}\n" +
                $"Осталось открытых: {outcome.UnresolvedIncidents}\n" +
                $"Допущено эскалаций: {outcome.EscalatedIncidents}\n" +
                $"Длительность смены: {elapsed:mm\\:ss}";
            player.IsInterfaceOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            shiftOutcomePanel.SetAsLastSibling();
            shiftOutcomePanel.gameObject.SetActive(true);
        }

        private string ShiftTimeSummary()
        {
            var outcome = ShiftOutcomeEvaluator.Evaluate(root.Session, root.IncidentService.Incidents);
            var elapsed = shiftStartedAt >= 0 ? TimeSpan.FromSeconds(Math.Max(0, Time.unscaledTimeAsDouble - shiftStartedAt)) : TimeSpan.Zero;
            return $"{DateTime.Now:HH:mm} · {(lighting.IsNight ? "Ночь" : "День")} · Смена {elapsed:mm\\:ss}\n" +
                $"Закрыто: {outcome.ResolvedIncidents} · Активно: {outcome.UnresolvedIncidents} · Эскалаций: {outcome.EscalatedIncidents}\n" +
                $"Текущий счёт: {outcome.Score}";
        }

        private string PowerGridSummary()
        {
            var activeSpotlights = 0;
            var lights = ActiveSpotlights;
            if (lights)
                for (var i = 0; i < TowerSpotlights.Count; i++)
                    if (lights.IsOn(i)) activeSpotlights++;
            var loadKw = 1.4f + activeSpotlights * 0.6f + infrastructure.MovingCount * 1.2f;
            var loadState = loadKw > 4.2f ? "высокая нагрузка" : "норма";
            return $"Северные ворота: {(infrastructure.IsOpen(0) ? "открыты" : "закрыты")}\n" +
                $"Западные ворота: {(infrastructure.IsOpen(1) ? "открыты" : "закрыты")}\n" +
                $"Приводов в работе: {infrastructure.MovingCount} · Прожекторов Б: {activeSpotlights}\n" +
                $"Нагрузка резерва: {loadKw:F1} / 6.0 кВт ({loadState})";
        }

        private void ShowInvite()
        {
            Refresh();
            PlacePopup(invite);
            invite.gameObject.SetActive(true);
        }

        private void ShowOptions(int page)
        {
            section = page;
            var showSettings = page == 0;
            sessionSettings.gameObject.SetActive(showSettings);
            settingsTitle.text = page switch
            {
                0 => "НАСТРОЙКИ\n\nДень, ночь и осадки управляются с терминала.",
                1 => "РУКОВОДСТВО\n\nБашня А ведёт камеры башни и камеры заповедника.\nБашня Б отслеживает датчики, GPS и запросы о помощи.\nE — выбрать монитор у стола. M — переключить туман.\nПробел — прыжок. U — фонарик. Esc — меню паузы.",
                _ => ""
            };
            if (page == 2) RefreshJournal();
            PlacePopup(options);
            options.gameObject.SetActive(true);
        }

        private void PlacePopup(RectTransform popup)
        {
            var overlay = lobby.gameObject.activeSelf || pause.gameObject.activeSelf;
            popup.SetParent(overlay ? lobbySurface : consoleSurface, false);
            popup.SetAsLastSibling();
            if (!overlay) SetMonitorLayers(popup);
        }

        private void RefreshJournal()
        {
            var events = root.IncidentService.EventLog.Records.Reverse().Take(7)
                .Select(item => $"#{item.Sequence}   {item.SectorId}   {item.Type}   {item.UnitId}");
            settingsTitle.text = "ЖУРНАЛ СМЕНЫ\n\n" + string.Join("\n", events.DefaultIfEmpty("Событий пока нет."));
        }

        private void TogglePause()
        {
            if (pause.gameObject.activeSelf) { ClosePause(); return; }
            if (lobby.gameObject.activeSelf) return;

            options.gameObject.SetActive(false);
            invite.gameObject.SetActive(false);
            player.IsInterfaceOpen = true;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            EventSystem.current?.SetSelectedGameObject(null);
            UpdateSimulationPause();
            pause.SetAsLastSibling();
            pause.gameObject.SetActive(true);
            Refresh();
        }

        private void UpdateSimulationPause()
        {
            if (coop.PlayingOnline || coop.HasConnectionAttempt)
            {
                RestoreSimulation();
                return;
            }
            if (pausedSimulation) return;

            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            pausedSimulation = true;
        }

        private void RestoreSimulation()
        {
            if (!pausedSimulation) return;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            pausedSimulation = false;
        }

        private void ClosePause()
        {
            if (!pause.gameObject.activeSelf) return;
            RestoreSimulation();
            pause.gameObject.SetActive(false);
            invite.gameObject.SetActive(false);
            options.gameObject.SetActive(false);
            player.IsInterfaceOpen = false;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }

        private void OnDestroy()
        {
            fogToggle.Dispose();
            if (startShift) startShift.onClick.RemoveListener(LeaveLobby);
            if (player)
            {
                player.DeskEntered -= ShowMonitorChooser;
                player.TryLeaveMonitor = null;
            }
            RestoreSimulation();
            if (siren) Destroy(siren);
            portraits.Dispose();
        }
    }
}
