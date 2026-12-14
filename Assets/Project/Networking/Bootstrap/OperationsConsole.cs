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
    public sealed partial class OperationsConsole : MonoBehaviour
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
        private Button coordinatorSpotlights, coordination;
        private string brigadeIncidentId, priorityIncidentId;
        private RectTransform priorityActions;
        private Button northGate, westGate, cameraPower;
        internal MapMarkers Annotations { get; } = new();
        private SecurityDashboard deskSecurity, fullMap, leftMap;
        private Transform cameraWall;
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
        private const string SpotlightTitle = "⟦operationsConsole.spotlights⟧";
        private static readonly string[] SpotlightCorners = { "⟦operationsConsole.northwest⟧", "⟦operationsConsole.northeast⟧", "⟦operationsConsole.southeast⟧", "⟦operationsConsole.southwest⟧" };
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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
            Button(walkingActions, "⟦operationsConsole.v_view⟧", new Rect(6, 6, 139, 38), player.TogglePerspective);
            flashlightAction = Button(walkingActions, "⟦operationsConsole.u_light⟧", new Rect(151, 6, 139, 38), player.ToggleFlashlight);
            walkingActions.gameObject.SetActive(false);
            player.WalkingActions = walkingActions;
            BuildDevicePrompt(parent);
            BuildWorkspace(parent);
            BuildHud(hud);
            fullMap = new SecurityDashboard(workspace, root, tracking, infrastructure, terrain, reserveChart, Annotations,
                () => fullMap.SetOpen(false), fullScreen: true);
            lobby = Layer(parent, "⟦operationsConsole.main_menu⟧");
            BuildLobby(lobby);
            pause = Layer(parent, "⟦operationsConsole.pause_menu⟧");
            BuildPause(pause);
            pause.gameObject.AddComponent<CanvasGroup>();
            options = Panel(parent, "⟦operationsConsole.settings_and_guide⟧", new Vector2(.5f,.5f), Vector2.zero, new Vector2(550, 360));
            options.GetComponent<Image>().raycastTarget = true;
            BuildOptions(options);
            invite = Panel(parent, "⟦operationsConsole.connect_partner⟧", new Vector2(.5f,.5f), Vector2.zero, new Vector2(544, 355));
            invite.GetComponent<Image>().raycastTarget = true;
            BuildInvite(invite);
            shiftOutcomePanel = Layer(parent, "⟦operationsConsole.shift_results⟧");
            BuildShiftOutcome(shiftOutcomePanel);
            BuildFlood(parent);
            pause.gameObject.SetActive(false);
            options.gameObject.SetActive(false);
            invite.gameObject.SetActive(false);
            shiftOutcomePanel.gameObject.SetActive(false);
            if (securityMonitorSurface)
            {
                securityMonitorSurface.SetParent(workspace, false);
                securityMonitorSurface.SetSiblingIndex(1);
                securityMonitorSurface.localScale = Vector3.one;
                securityMonitorSurface.localRotation = Quaternion.identity;
                securityMonitorSurface.pivot = Vector2.one * .5f;
                Fill(securityMonitorSurface);
                securityMonitorSurface.anchoredPosition3D = Vector3.zero;
                deskSecurityRaycaster = securityMonitorSurface.GetComponent<GraphicRaycaster>();
                if (!securityMonitorSurface.GetComponent<RectMask2D>())
                    securityMonitorSurface.gameObject.AddComponent<RectMask2D>();
                deskSecurity = new SecurityDashboard(securityMonitorSurface, root, tracking, infrastructure, terrain,
                    reserveChart, Annotations, CloseSecurity, deskMonitor: true, expand: OpenFullMap);
            }
            lobby.gameObject.SetActive(root.Session.State != GameSessionState.Running);
            legacyHud = drawer.GetComponent<CanvasGroup>();
            var legacyCanvas = legacyHud.GetComponentInParent<Canvas>(true);
            if (legacyCanvas) legacyCanvas.enabled = false;
            var legacyRaycaster = legacyCanvas ? legacyCanvas.GetComponent<GraphicRaycaster>() : null;
            if (legacyRaycaster) legacyRaycaster.enabled = false;
            BuildJournal();
            cameraSurface = MakeMonitorCanvas("Desk surveillance controls", .53f);
            cameraRaycaster = cameraSurface.GetComponent<GraphicRaycaster>();
            cameraControls = Layer(cameraSurface, "⟦operationsConsole.camera_controls⟧");
            surveillance.AttachToMonitor(cameraControls, terrain);
            cameraControls.gameObject.SetActive(false);
            cameraWall = stations.GetTower(TowerId.North).Find("Watch-Terminal/Desk feeds");
            player.TryLeaveMonitor = TryLeaveCameraMonitor;
            BuildLogistics();
            leftMap = new SecurityDashboard(consoleSurface, root, tracking, infrastructure, terrain, reserveChart, Annotations,
                () => leftMap.SetOpen(false), fullScreen: true, deskMap: true);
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
            obj.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2.5f;
            return rect;
        }

        private bool TryFocusDeskDisplay(Vector2 pointer)
        {
            if (!choosingMonitor || player.IsWalking || InMenu || fullMap.IsOpen) return false;
            var camera = observation.TargetCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(consoleSurface, pointer, camera))
                FocusMonitor(false, openMap: true);
            else if (RectTransformUtility.RectangleContainsScreenPoint(cameraSurface, pointer, camera))
                FocusMonitor(true);
            else
                return false;

            return true;
        }

        private void AttachDeskSurfaces()
        {
            var terminal = stations.ActiveTowerTransform.Find("Watch-Terminal");
            DeskLoom.Fit(terminal);
            if (consoleSurface.parent == terminal) return;
            ResetWorkspace();
            consoleSurface.SetParent(terminal, false);
            cameraSurface.SetParent(terminal, false);
            // The live grid shares the right screen’s local position on both desks.
            if (cameraWall) cameraWall.SetParent(terminal, false);
            if (!player.IsWalking && lobby && !lobby.gameObject.activeSelf) ShowMonitorChooser();
        }

        private void FocusMonitor(bool secondary, bool openMap = false)
        {
            choosingMonitor = false;
            secondaryScreen = secondary;
            if (secondary || openMap) ResetWorkspace();
            leftMap.SetOpen(secondary || openMap);
            cameraControls.gameObject.SetActive(secondary);
            surveillance.SetRightMonitorFocused(secondary);
            framedAspect = observation.TargetCamera.aspect;
            player.FocusDesk(secondary);
        }

        private bool TryLeaveCameraMonitor()
        {
            if (!InMenu && BackFromWorkspace()) return true;
            if (InMenu || choosingMonitor || (!secondaryScreen && !leftMap.IsOpen && !logistics.gameObject.activeSelf)) return false;
            ShowMonitorChooser();
            return true;
        }

        private void ShowMonitorChooser()
        {
            if (InMenu) return;
            deskWasSeated = true;
            choosingMonitor = true;
            secondaryScreen = false;
            ResetWorkspace();
            leftMap.SetOpen(true);
            cameraControls.gameObject.SetActive(false);
            surveillance.SetRightMonitorFocused(false);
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
            if (deskSecurityRaycaster) deskSecurityRaycaster.enabled = false;
            fullMap.SetOpen(true);
        }

        private void OpenDispatch()
        {
            if (dispatchOpen) ResetWorkspace();
            else OpenJournal(0);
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
            yield return new WaitForSecondsRealtime(.35f);
            ShowOptions(0);
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot(prefix + "-language.png");
            yield return new WaitForSecondsRealtime(.3f);
            options.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(.6f);
            Play();
            player.TryUseDesk();
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(prefix + "-choose.png");
            yield return new WaitForSecondsRealtime(.25f);
            FocusMonitor(false, openMap: true);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-left-map.png");
            yield return new WaitForSecondsRealtime(.3f);
            var chart = consoleSurface.GetComponentInChildren<SecurityMapGraphic>();
            chart.SetZoom(3);
            chart.MapClicked(chart.Extent * .55f);
            yield return new WaitForSecondsRealtime(.25f);
            ScreenCapture.CaptureScreenshot(prefix + "-map-pin.png");
            yield return new WaitForSecondsRealtime(.3f);
            Annotations.Remove(Annotations.Items[Annotations.Items.Count - 1]);
            leftMap.Refresh();
            chart.ResetView();
            yield return terrain.GetComponent<ReserveForestRenderer>().Benchmark("interactive map", frame =>
            {
                chart.SetZoom(1 + 3 * (1 - Mathf.Cos(frame * .0174533f)));
                chart.PanBy(new Vector2(Mathf.Sin(frame * .05f), Mathf.Cos(frame * .05f)) * 3);
            });
            chart.ResetView();
            leftMap.SetOpen(false);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-observer.png");
            yield return null;
            yield return PreviewTools(prefix, true);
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
            brigades.Find(LocalizationManager.HierarchyName("⟦operationsConsole.to_map⟧")).GetComponent<Button>().onClick.Invoke();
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
            yield return PreviewTools(prefix, false);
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
            var image = Layer(parent, "⟦operationsConsole.dimmer⟧").gameObject.AddComponent<Image>();
            image.color = color;
        }

        private Button inviteFriend;

        private void BuildLobby(RectTransform layer)
        {
            ReserveBackdrop.Add(layer);
            var left = Rect(layer, "⟦operationsConsole.navigation⟧", Vector2.up, new Vector2(45, -234), new Vector2(365, 308));
            var shade = left.gameObject.AddComponent<Image>();
            shade.color = new Color32(3, 9, 10, 105);
            shade.raycastTarget = false;

            Button Entry(int row, string caption, Action action)
            {
                var item = Button(left, caption, new Rect(16, 5 + row * 50, 332, 48), action);
                var text = item.GetComponentInChildren<Text>();
                text.alignment = TextAnchor.MiddleLeft;
                text.fontStyle = FontStyle.Bold;
                text.resizeTextMaxSize = text.fontSize = row == 0 ? 26 : 21;
                text.color = new Color32(247, 241, 224, 255);
                var shadow = text.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0, 0, 0, .95f);
                shadow.effectDistance = new Vector2(1, -2);
                var line = Rect(item.transform, "Focus", Vector2.zero, new Vector2(7, 0), new Vector2(218, 2))
                    .gameObject.AddComponent<Image>();
                line.raycastTarget = false;
                item.image.color = Color.clear;
                item.targetGraphic = line;
                var colors = item.colors;
                colors.normalColor = row == 0 ? new Color32(230, 193, 127, 216) : Color.clear;
                colors.highlightedColor = colors.selectedColor = Color.white;
                colors.pressedColor = Accent;
                colors.disabledColor = Color.clear;
                item.colors = colors;
                return item;
            }

            play = Entry(0, "⟦operationsConsole.quick_play⟧", Play);
            campaignButton = Entry(1, "⟦operationsConsole.story_high_water⟧", () => OpenFlood(true));
            Entry(2, "⟦operationsConsole.co_op⟧", ShowInvite);
            Entry(3, "⟦operationsConsole.settings⟧", () => ShowOptions(0));
            Entry(4, "⟦operationsConsole.guide⟧", () => ShowOptions(1));
            Entry(5, "⟦operationsConsole.exit⟧", Application.Quit);

            var dock = Rect(layer, "⟦operationsConsole.lobby⟧", new Vector2(.5f, 0), new Vector2(0, 15), new Vector2(1030, 67));
            dock.gameObject.AddComponent<Image>().color = new Color32(6, 13, 15, 222);
            clock = Label(dock, "", new Rect(18, 7, 105, 53), 16, Ink);
            lobbyStatus = Label(dock, "", new Rect(134, 6, 244, 55), 14, Accent);
            north = Button(dock, "⟦operationsConsole.tower_a_observer⟧", new Rect(388, 13, 230, 41), () => stations.TrySwitch(TowerId.North));
            south = Button(dock, "⟦operationsConsole.tower_b_coordinator⟧", new Rect(626, 13, 246, 41), () => stations.TrySwitch(TowerId.South));
            readyButton = Button(dock, "⟦operationsConsole.ready⟧", new Rect(880, 13, 136, 41),
                () => coop.LocalReady = !coop.LocalReady, true);
            inviteFriend = Button(dock, "⟦operationsConsole.add_friend⟧", new Rect(880, 13, 136, 41), ShowInvite);
            readyButton.transform.SetAsLastSibling();
        }

        private void BuildHud(RectTransform layer)
        {
            var header = Panel(layer, "⟦operationsConsole.shift_and_conditions⟧", Vector2.up, new Vector2(18, -18), new Vector2(1244, 72));
            Label(header, "⟦operationsConsole.reserve_dispatch⟧", new Rect(16, 8, 410, 32), 24, Ink);
            // Tower A opens spotlights from its menu; tower B keeps this header button.
            coordination = Button(header, "⟦operationsConsole.coordination⟧", new Rect(804, 16, 208, 40),
                () => logistics.gameObject.SetActive(true));
            coordinatorSpotlights = Button(header, "⟦operationsConsole.spotlights_k⟧", new Rect(1024, 16, 204, 40), OpenSpotlights);
            shiftStatus = Label(header, "", new Rect(17, 42, 776, 22), 15, Muted);
            var tools = Panel(layer, "⟦operationsConsole.operations⟧", Vector2.up, new Vector2(18, -104), new Vector2(218, 494));
            Label(tools, "⟦operationsConsole.operations_344⟧", new Rect(14, 12, 190, 28), 14, Accent);
            observerTools = Rect(tools, "⟦operationsConsole.tools_a⟧", Vector2.up, Vector2.zero, tools.sizeDelta);
            coordinatorTools = Rect(tools, "⟦operationsConsole.tools_b⟧", Vector2.up, Vector2.zero, tools.sizeDelta);
            overviewHint = Fit(header, "", new Rect(462,10,330,32),16,Accent);
            BuildTools(observerTools, true);
            BuildTools(coordinatorTools, false);
            // Tower A opens the log from its menu; tower B keeps this button.
            Button(coordinatorTools, "⟦operationsConsole.log_and_calls⟧", new Rect(14, 364, 190, 40), OpenDispatch).gameObject.name = LocalizationManager.HierarchyName("⟦operationsConsole.dispatch⟧");
            cameraPowerHeading = Label(tools, "⟦operationsConsole.power⟧", new Rect(14, 414, 190, 22), 12, Muted);
            cameraPower = Button(tools, "⟦operationsConsole.camera_power⟧", new Rect(14, 440, 190, 40), surveillance.ToggleDeskPower);

            var mapPanel = Panel(layer, "⟦operationsConsole.reserve_overview⟧", Vector2.up, new Vector2(248, -104), new Vector2(754, 494));
            Label(mapPanel, "⟦operationsConsole.reserve_map⟧", new Rect(15, 12, 460, 38), 20, Ink);
            Button(mapPanel, "⟦operationsConsole.expand_map⟧", new Rect(556, 12, 184, 38), OpenFullMap, true);
            BuildOverviewMap(mapPanel);
            BuildBrigades();

            var status = Panel(layer, "⟦operationsConsole.status⟧", Vector2.up, new Vector2(1014, -104), new Vector2(248, 494));
            Label(status, "⟦operationsConsole.available_teams⟧", new Rect(14, 12, 220, 28), 14, Accent);
            teamNames = Label(status, "", new Rect(14, 47, 168, 119), 14, Ink, TextAnchor.UpperLeft);
            teamCounts = Label(status, "", new Rect(182, 47, 52, 119), 14, Accent, TextAnchor.UpperRight);
            teamNames.lineSpacing = teamCounts.lineSpacing = 1.25f;
            gatePanel = Rect(status, "⟦operationsConsole.power_and_gates⟧", Vector2.up, new Vector2(0, -181), new Vector2(248, 123));
            gridStatus = Label(gatePanel, "", new Rect(14, 4, 220, 24), 14, Accent);
            northGate = Button(gatePanel, "⟦operationsConsole.north_gate⟧", new Rect(14, 32, 220, 36), () => infrastructure.RequestToggle(0));
            westGate = Button(gatePanel, "⟦operationsConsole.west_gate⟧", new Rect(14, 74, 220, 36), () => infrastructure.RequestToggle(1));

            BuildAvailability(status);
            var quick = Panel(layer, "⟦operationsConsole.session_controls⟧", LowerCenter, new Vector2(0, 18), new Vector2(1244, 90));
            Label(quick, "⟦operationsConsole.session_controls_360⟧", new Rect(14, 7, 300, 24), 14, Muted);
            dayButton = Button(quick, "⟦operationsConsole.day_night⟧", new Rect(14, 37, 192, 40), () => lighting.SetNight(!lighting.IsNight));
            rainButton = Button(quick, "⟦operationsConsole.rain⟧", new Rect(218, 37, 192, 40), () => weather.SetRaining(!weather.IsRaining));
            Button(quick, "⟦operationsConsole.monitor_selection⟧", new Rect(422, 37, 192, 40), ShowMonitorChooser);
            nextTower = Button(quick, "⟦operationsConsole.other_tower⟧", new Rect(626, 37, 192, 40), () => stations.TrySwitch(
                stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North));
            Button(quick, "⟦operationsConsole.stand_up⟧", new Rect(830, 37, 192, 40), player.BeginWalking);
            Button(quick, "⟦operationsConsole.menu⟧", new Rect(1034, 37, 192, 40), TogglePause);

            detail = Layer(sheet, "⟦operationsConsole.selected_tool⟧");
            BuildReadouts();
            spotlightActions = Rect(detail, "⟦operationsConsole.spotlight_controls⟧", Vector2.up, new Vector2(486, -240), new Vector2(760, 250));
            for (int i = 0; i < spotlightButtons.Length; i++)
            {
                var index = i;
                spotlightButtons[i] = Button(spotlightActions, "", new Rect((i < 2 ? i : 3 - i) * 383, i / 2 * 128, 369, 114),
                    () => ToggleSpotlight(index));
                spotlightButtons[i].gameObject.name = SpotlightCorners[i];
                var text = spotlightButtons[i].GetComponentInChildren<Text>();
                text.resizeTextMaxSize = text.fontSize = 20;
                TerminalSymbol.Add(spotlightButtons[i].transform,2,18,45,24);
            }
            publishButton = Button(detail, "⟦operationsConsole.publish⟧", new Rect(490, 570, 747, 56), PublishSelected, true);
            publishButton.gameObject.name = "Publish incident";
            finishShiftButton = Button(detail, "⟦operationsConsole.end_shift⟧", new Rect(490, 570, 747, 56), FinishShift, true);
            finishShiftButton.gameObject.name = "Finish shift";
            finishShiftButton.gameObject.SetActive(false);
            priorityActions = Rect(detail, "⟦operationsConsole.coordinator_actions⟧", Vector2.up, new Vector2(490, -493), new Vector2(750, 60));
            Button(priorityActions, "⟦operationsConsole.next_call⟧", new Rect(0, 0, 196, 54), SelectNextPriorityIncident);
            var titles = new[] { "⟦operationsConsole.low⟧", "⟦operationsConsole.normal⟧", "⟦operationsConsole.high⟧", "⟦operationsConsole.critical⟧" };
            for (var i = 0; i < titles.Length; i++)
            {
                var priority = (IncidentPriority)(i + 1);
                Button(priorityActions, titles[i], new Rect(207 + i * 137, 0, 129, 54), () => SetPriority(priority));
            }
            Hover(finishShiftButton,hint,"⟦operationsConsole.end_shift_and_see_results⟧");
            Hover(publishButton,hint,"⟦operationsConsole.send_selected_call_to_the⟧");
            for (int i=0; i<spotlightButtons.Length; i++)
                Hover(spotlightButtons[i],hint,"⟦operationsConsole.toggle_spotlight⟧"+SpotlightCorners[i]);
            detail.gameObject.SetActive(false);
        }

        private void BuildLogistics()
        {
            foreach (var (id, _, anchor) in SecurityDashboard.Sectors)
            {
                var landmark = GameObject.Find(anchor);
                if (landmark) sectorPositions.Add(id, Planar(landmark.transform.position));
            }
            logistics = Layer(consoleSurface, "⟦operationsConsole.team_coordination⟧");
            Dim(logistics, new Color32(13, 21, 25, 255));
            var header = Panel(logistics, "⟦operationsConsole.coordination⟧", Vector2.up, new Vector2(18, -18), new Vector2(1244, 68));
            Label(header, "⟦operationsConsole.team_coordination⟧", new Rect(16, 8, 430, 49), 24, Ink);
            Button(header, "⟦operationsConsole.monitor_selection⟧", new Rect(1024, 14, 204, 40), ShowMonitorChooser);

            var fleet = Panel(logistics, "GPS", Vector2.up, new Vector2(18, -102), new Vector2(738, 268));
            Label(fleet, "⟦operationsConsole.team_gps_current_sector_target⟧", new Rect(16, 12, 700, 26), 16, Accent);
            logisticsTeams = Label(fleet, "", new Rect(16, 48, 700, 202), 17, Ink, TextAnchor.UpperLeft);
            var moving = Panel(logistics, "⟦operationsConsole.contacts⟧", Vector2.up, new Vector2(18, -384), new Vector2(738, 314));
            Label(moving, "⟦operationsConsole.tracked_objects⟧", new Rect(16, 12, 700, 26), 16, Accent);
            logisticsContacts = Label(moving, "", new Rect(16, 48, 700, 250), 17, Ink, TextAnchor.UpperLeft);
            var tasks = Panel(logistics, "⟦operationsConsole.local_tasks⟧", Vector2.up, new Vector2(772, -102), new Vector2(490, 596));
            Label(tasks, "⟦operationsConsole.local_tasks_386⟧", new Rect(16, 12, 458, 26), 16, Accent);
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
            logisticsTeams.SetLocalized(string.Join("\n", active.Take(8).Select(unit =>
            {
                var call = root.Incidents.Incidents.FirstOrDefault(incident => incident.Id == unit.AssignmentId);
                if (call == null) return $"{TeamName(unit.Type)} · {unit.AssignmentId}";
                var current = SectorName(PatrolSector(unit, call));
                var route = unit.HasArrived ? $"⟦operationsConsole.on_site¦{current}⟧"
                    : $"⟦operationsConsole.s¦{current}¦{SectorName(call.SectorId)}¦{Math.Ceiling(unit.TravelRemaining.TotalSeconds)}⟧";
                return $"{TeamName(unit.Type)} · {unit.Id}    {route}";
            }).DefaultIfEmpty("⟦operationsConsole.no_teams_deployed⟧")));
            logisticsContacts.SetLocalized(SensorSummary());
            logisticsTasks.SetLocalized(string.Join("\n", root.Assistance.Requests
                .Where(request => request.TargetTower == TowerId.South &&
                    (request.Status == AssistanceRequestStatus.Requested || request.Status == AssistanceRequestStatus.Accepted))
                .Take(7).Select(request => $"{request.Id} · {(request.Status == AssistanceRequestStatus.Accepted ? "⟦operationsWorkspace.accepted⟧" : "⟦ui.pending_confirmation⟧")}")
                .DefaultIfEmpty("⟦operationsConsole.no_open_help_requests⟧")));
        }

        // Candidate label offsets around a landmark at 1x, in pixels (marker 116x26): centre, above/below, sides, diagonals.
        private static readonly Vector2[] OverviewLabelSpots =
        {
            new(0, 0), new(0, 30), new(0, -30), new(-120, 0), new(120, 0), new(0, 60), new(0, -60),
            new(-120, 30), new(120, 30), new(-120, -30), new(120, -30)
        };

        private static string SectorName(string id) => id != null && SectorNames.TryGetValue(id, out var name) ? name.Full : id;

        // Tower A's left-monitor map: wheel zooms 1x..8x, left drag pans within the map (SecurityMapGraphic,
        // drawn empty here: grid and perimeter off). Zoom, pan and the selected call live on these objects,
        // so they survive the brigades view covering the map.
        private void BuildOverviewMap(RectTransform mapPanel)
        {
            var viewport = Rect(mapPanel, "⟦operationsConsole.map_area⟧", Vector2.up, new Vector2(14, -62), new Vector2(726, 326));
            viewport.gameObject.AddComponent<RectMask2D>();
            var center = new Vector2(.5f, .5f);
            overviewChart = Rect(viewport, "⟦operationsConsole.reserve_map⟧", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<RawImage>();
            overviewChart.texture = reserveChart;
            overviewChart.uvRect = new Rect(0, .12f, 1, .76f);
            overviewChart.raycastTarget = false;
            overviewView = Rect(viewport, "⟦operationsConsole.map_zoom⟧", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<SecurityMapGraphic>();
            overviewView.BindChart(overviewChart);
            overviewView.ShowGrid = overviewView.ShowPerimeter = false;
            overviewView.ViewChanged = PositionOverviewMap;
            var summary = Panel(mapPanel, "⟦operationsConsole.incident_summary⟧", Vector2.up, new Vector2(14, -396), new Vector2(726, 82));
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
                overviewSummary.SetLocalized(string.Join("\n", Visible.Where(call => call.Status != IncidentStatus.Resolved)
                    .OrderByDescending(call => call.Priority).Take(4)
                    .Select(call => $"{SectorName(call.SectorId)} · {IncidentTypeName(call.Type)} · {PriorityName(call.Priority)} · {IncidentStatusName(call)}")
                    .DefaultIfEmpty("⟦operationsConsole.no_published_incidents⟧")));
        }

        private void BuildBrigades()
        {
            brigades = Rect(sheet, "⟦operationsConsole.team_cards⟧", Vector2.up, new Vector2(34, -114), new Vector2(754,494));
            brigades.localScale = Vector3.one * 1.08f;
            Dim(brigades, new Color32(20, 29, 34, 255));
            Label(brigades, "⟦operationsConsole.observer_teams⟧", new Rect(15, 12, 215, 37), 20, Ink);
            Button(brigades, "⟦operationsConsole.to_map⟧", new Rect(577, 12, 161, 36), () => brigades.gameObject.SetActive(false));
            requestHelpButton = Button(brigades, "⟦operationsConsole.request_b_team⟧", new Rect(236, 12, 190, 36), RequestPartnerBrigade);
            reportSignalButton = Button(brigades, "⟦operationsConsole.notify_b⟧", new Rect(432, 12, 139, 36), ReportSignalToPartner);
            cameraButton = Button(brigades, "⟦operationsConsole.sector_camera⟧", new Rect(290, 61, 140, 36), ShowSectorCamera);
            reportTypeButton = Button(brigades, "", new Rect(436, 61, 108, 36), () =>
            {
                reportType = (IncidentType)(((int)reportType + 1) % Enum.GetValues(typeof(IncidentType)).Length);
                RefreshBrigades();
            });
            Hover(requestHelpButton,hint,"⟦operationsConsole.request_tower_b_assistance_for⟧");
            Hover(cameraButton,hint,"⟦operationsConsole.open_selected_sector_feed⟧");
            brigadeIncident = Label(brigades, "", new Rect(15, 55, 270, 56), 14, Ink, TextAnchor.UpperLeft);
            Button(brigades, "⟦operationsConsole.next_call⟧", new Rect(550, 61, 188, 36), () =>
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
                var portrait = Rect(card, "⟦operationsConsole.portrait⟧", Vector2.up, new Vector2(10, -8), new Vector2(72, 96)).gameObject.AddComponent<RawImage>();
                portrait.color = new Color32(28, 38, 44, 255);
                portrait.raycastTarget = false;
                portraits.Bind(role, portrait);
                Label(card, TeamName(role), new Rect(90, 8, 128, 40), 16, Accent);
                var status = Label(card, "", new Rect(90, 50, 128, 52), 14, Ink, TextAnchor.UpperLeft);
                var send = Button(card, "⟦operationsConsole.dispatch_405⟧", new Rect(12, 110, 206, 36), () => SendBrigade(role));
                Hover(send,hint,"⟦operationsConsole.send_available_team⟧"+TeamName(role));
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
                Notify("⟦operationsConsole.team_requested_from_b⟧");
            }
            catch (InvalidOperationException) { Notify("⟦operationsConsole.request_denied_already_sent_or⟧"); }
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
                Notify("⟦operationsConsole.b_already_received_this_signal⟧");
                return;
            }
            var id = $"signal-{selectedSectorId}-{reportType}-{root.Incidents.Incidents.Count(call => call.SectorId == selectedSectorId && call.Type == reportType) + 1}";
            try
            {
                root.IncidentService.ReportFromTower(TowerId.North, id, selectedSectorId, reportType, asSignal: true);
                Notify($"⟦operationsConsole.sent_to_b¦{SectorName(selectedSectorId)}¦{IncidentTypeName(reportType)}⟧");
            }
            catch (InvalidOperationException) { Notify("⟦operationsConsole.tower_a_cannot_see_this⟧"); }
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
            brigadeIncident.SetLocalized((incident == null && selectedSectorId != null
                ? $"⟦operationsConsole.sector_no_calls_you_can¦{SectorName(selectedSectorId)}⟧"
                : pending.Length == 0 ? "⟦operationsConsole.no_calls_awaiting_dispatch⟧"
                : incident == null ? "⟦operationsConsole.select_an_incident_sector_on⟧"
                : $"{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)} · {PriorityName(incident.Priority)}    ({Array.IndexOf(pending, incident) + 1}/{pending.Length})") + notice);
            var canObserve = sectorId != null && ReserveSectors.TryGet(sectorId, out var definition) &&
                definition.ObservingTowers.Contains(TowerId.North);
            requestHelpButton.interactable = incident != null && !root.Assistance.Requests.Any(r =>
                r.IncidentId == incident.Id && r.RequestingTower == TowerId.North &&
                (r.Status == AssistanceRequestStatus.Requested || r.Status == AssistanceRequestStatus.Accepted));
            reportSignalButton.interactable = incident == null && selectedSectorId != null && canObserve;
            cameraButton.interactable = SurveillanceMonitor.ChannelForSector(sectorId) >= 0;
            Caption(reportTypeButton, "⟦operationsConsole.type⟧" + IncidentTypeName(reportType));
            reportTypeButton.interactable = incident == null && selectedSectorId != null;
            foreach (var card in brigadeCards)
            {
                var total = root.Patrols.Units.Count(unit => unit.Owner == TowerId.North && unit.Type == card.Role);
                var available = root.Patrols.Units.Count(unit => unit.Owner == TowerId.North && unit.Type == card.Role &&
                    unit.Status == PatrolUnitStatus.Available);
                var unit = root.Patrols.FindAvailable(TowerId.North, card.Role);
                var correctRole = incident != null && PatrolSpecialization.RequiredFor(incident.Type) == card.Role;
                card.Send.interactable = correctRole && unit != null;
                card.Status.SetLocalized($"⟦operationsConsole.available_of_n¦{available}¦{total}⟧" + (available == 0 ? "⟦operationsConsole.no_team_available⟧"
                    : incident == null ? "⟦operationsConsole.standing_by⟧" : correctRole ? $"⟦operationsConsole.ready_419¦{unit.Id}⟧" : "⟦operationsConsole.different_specialty⟧"));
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
                ? new[] { "⟦operationsConsole.map⟧", "⟦operationsConsole.log⟧", "⟦operationsConsole.spotlights_423⟧", "⟦operationsConsole.teams⟧", "⟦operationsConsole.time⟧", "⟦operationsConsole.pa_system⟧" }
                : new[] { "⟦operationsConsole.monitoring⟧", "⟦operationsConsole.sensors⟧", "⟦operationsConsole.team_gps⟧", "⟦operationsConsole.sos_help⟧", "⟦operationsConsole.power_grid⟧", "⟦operationsConsole.priorities⟧" };
            for (var i = 0; i < titles.Length; i++)
            {
                var index = i;
                var tool = Button(parent, titles[i], new Rect(14, 52 + i * 48, 190, 40), () => ActivateTool(observer, index));
                DecorateTool(tool, observer, index);
            }
        }

        private void BuildDevicePrompt(RectTransform parent)
        {
            devicePrompt = Rect(parent, "⟦operationsConsole.device_hint⟧", LowerCenter, new Vector2(0, 90), new Vector2(310, 40));
            var background = devicePrompt.gameObject.AddComponent<Image>();
            background.color = new Color32(12, 20, 25, 205);
            background.raycastTarget = false;
            var keycap = Rect(devicePrompt, "⟦operationsConsole.key⟧", Vector2.up, new Vector2(8, -7), new Vector2(26, 26));
            var keyFill = keycap.gameObject.AddComponent<Image>();
            keyFill.color = new Color32(44, 59, 68, 230);
            keyFill.raycastTarget = false;
            var outline = keycap.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(142, 164, 176, 155);
            outline.effectDistance = new Vector2(1, -1);
            deviceKey = Label(keycap, "", new Rect(0, 0, 26, 26), 15, Ink, TextAnchor.MiddleCenter);
            deviceAction = Label(devicePrompt, "", new Rect(44, 0, 258, 40), 15, Ink);
            var status = Panel(devicePrompt, "⟦operationsConsole.radio_message⟧", LowerCenter, new Vector2(0, 47), new Vector2(310, 58));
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
                    deviceKey.SetLocalized("K");
                    deviceAction.SetLocalized(ActiveSpotlights && ActiveSpotlights.IsOn(zone.SpotlightIndex)
                        ? "⟦operationsConsole.switch_spotlight_off⟧" : "⟦operationsConsole.switch_spotlight_on⟧");
                    break;
                case TowerInteractionZone.DeviceType.DeskTransceiver:
                    if (!escapePressed && keyboard?.rKey.wasPressedThisFrame == true)
                    {
                        radio.SendCall(0);
                        showDeviceStatus = true;
                    }
                    deviceKey.SetLocalized("R");
                    deviceAction.SetLocalized("⟦operationsConsole.radio_check_link⟧");
                    break;
                case TowerInteractionZone.DeviceType.StatusPanel:
                    if (!escapePressed && keyboard?.yKey.wasPressedThisFrame == true)
                    {
                        radio.SendCall(1);
                        showDeviceStatus = true;
                    }
                    deviceKey.SetLocalized("Y");
                    deviceAction.SetLocalized("⟦operationsConsole.console_get_tower_status⟧");
                    break;
                case TowerInteractionZone.DeviceType.Binoculars:
                    deviceKey.SetLocalized("E");
                    deviceAction.SetLocalized("⟦operationsConsole.use_binoculars⟧");
                    break;
                case TowerInteractionZone.DeviceType.MessageReceiver:
                    if (!escapePressed && keyboard?.tKey.wasPressedThisFrame == true)
                        showDeviceStatus = !showDeviceStatus;
                    deviceKey.SetLocalized("T");
                    deviceAction.SetLocalized(showDeviceStatus ? "⟦operationsConsole.hide_message⟧" : "⟦operationsConsole.receiver_last_message⟧");
                    break;
            }
            deviceStatus.transform.parent.gameObject.SetActive(showDeviceStatus);
            if (showDeviceStatus) deviceStatus.SetLocalized(radio.LatestMessage);
        }

        private void BuildPause(RectTransform layer)
        {
            Dim(layer, new Color32(5, 11, 12, 180));
            var panel = Panel(layer, "⟦operationsConsole.pause_controls⟧", new Vector2(.5f, .5f), Vector2.zero, new Vector2(360, 505));
            Label(panel, "⟦operationsConsole.shift_paused⟧", new Rect(20, 13, 320, 42), 28, Ink, TextAnchor.MiddleCenter);
            Button(panel, "⟦operationsConsole.resume⟧", new Rect(20, 62, 320, 38), ClosePause, true);
            Button(panel, "⟦operationsConsole.settings⟧", new Rect(20, 106, 320, 38), () => ShowOptions(0));
            Button(panel, "⟦operationsConsole.invite_friend⟧", new Rect(20, 150, 320, 38), ShowInvite);
            Button(panel, "⟦operationsConsole.shift_log⟧", new Rect(20, 194, 320, 38), () => ShowOptions(2));
            Button(panel, "⟦operationsConsole.main_menu_448⟧", new Rect(20, 238, 320, 38), ReturnToLobby);
            Button(panel, "⟦operationsConsole.quit_game⟧", new Rect(20, 282, 320, 38), Application.Quit);
            Label(panel, "⟦operationsConsole.co_op_link⟧", new Rect(20, 333, 320, 26), 16, Accent);
            pauseStatus = Label(panel, "", new Rect(20, 363, 320, 83), 15, Ink, TextAnchor.UpperLeft);
            Button(panel, "⟦operationsConsole.share_team⟧", new Rect(20, 451, 320, 38), () =>
            {
                ClosePause();
                if (shareCrew && shareCrew.interactable) shareCrew.onClick.Invoke();
                else if (!player.IsWalking) { FocusMonitor(false); OpenJournal(1); }
                else SelectDetail("⟦operationsConsole.help⟧");
            });
        }

        private void BuildOptions(RectTransform panel)
        {
            settingsTitle = Label(panel, "", new Rect(20, 14, 510, 200), 17, Ink, TextAnchor.UpperLeft);
            sessionSettings = Layer(panel, "⟦operationsConsole.graphics_and_sound⟧");
            Label(sessionSettings, "⟦settings.language⟧", new Rect(20, 67, 140, 34), 16, Ink);
            Button russian = null, english = null;
            void ChooseLanguage(string code)
            {
                LocalizationManager.SetLanguage(code);
                Style(russian, code == "ru");
                Style(english, code == "en");
            }
            russian = Button(sessionSettings, "⟦language.ru⟧", new Rect(174, 67, 166, 34),
                () => ChooseLanguage("ru"), LocalizationManager.Language == "ru");
            english = Button(sessionSettings, "⟦language.en⟧", new Rect(354, 67, 166, 34),
                () => ChooseLanguage("en"), LocalizationManager.Language == "en");
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                renderPipeline = pipeline;
                Label(sessionSettings, "⟦operationsConsole.d_render_scale⟧", new Rect(20, 103, 510, 28), 16, Muted);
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
            Button(sessionSettings, "⟦operationsConsole.k_uhd_full_screen⟧", new Rect(20, 190, 243, 40),
                () => Screen.SetResolution(3840, 2160, FullScreenMode.FullScreenWindow));
            Button(sessionSettings, "⟦operationsConsole.p_window⟧", new Rect(277, 190, 243, 40),
                () => Screen.SetResolution(1920, 1080, FullScreenMode.Windowed));
            cinematicFocus = GameObject.Find("Reserve cinematic focus")?.GetComponent<Volume>();
            if (cinematicFocus)
            {
                cinematicFocusEnabled = PlayerPrefs.GetInt(CinematicFocusPreference, 0) != 0;
                cinematicFocusButton = Button(sessionSettings, FocusLabel(), new Rect(20, 293, 243, 40), () =>
                {
                    cinematicFocusEnabled = !cinematicFocusEnabled;
                    cinematicFocusButton.GetComponentInChildren<Text>().SetLocalized(FocusLabel());
                    PlayerPrefs.SetInt(CinematicFocusPreference, cinematicFocusEnabled ? 1 : 0);
                    PlayerPrefs.Save();
                });
            }
            Slider(sessionSettings, "⟦operationsConsole.radio_volume⟧", 254, radio.Volume, value => radio.Volume = value);
            Button(panel, "⟦operationsConsole.close⟧", new Rect(365, 293, 165, 40), () => options.gameObject.SetActive(false));
        }

        private string FocusLabel() => cinematicFocusEnabled ? "⟦operationsConsole.cinematic_focus_on⟧" : "⟦operationsConsole.cinematic_focus_off⟧";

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
                label.SetLocalized(scale == percent ? $"⟦operationsConsole.active¦{scale}⟧" : $"{scale}%");
            }
            if (!save) return;
            PlayerPrefs.SetInt(RenderScalePreference, percent);
            PlayerPrefs.Save();
        }

        private void BuildInvite(RectTransform panel)
        {
            Label(panel, "⟦operationsConsole.invite_partner⟧", new Rect(20, 15, 504, 38), 24, Ink);
            inviteStatus = Label(panel, "", new Rect(20, 60, 504, 82), 16, Muted, TextAnchor.UpperLeft);
            address = Input(panel, "⟦operationsConsole.host_ip_address⟧", new Rect(20, 151, 322, 43));
            code = Input(panel, "⟦operationsConsole.invite_code⟧", new Rect(353, 151, 171, 43));
            Button(panel, "⟦operationsConsole.host⟧", new Rect(20, 211, 153, 43), coop.Host);
            Button(panel, "⟦operationsConsole.join⟧", new Rect(184, 211, 170, 43), () => coop.Join(address.text.Trim(), code.text.Trim()), true);
            Button(panel, "⟦operationsConsole.disconnect⟧", new Rect(365, 211, 159, 43), coop.Stop);
            Button(panel, "⟦operationsConsole.close⟧", new Rect(368, 289, 156, 43), () => invite.gameObject.SetActive(false));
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
            var track = Rect(body, "⟦operationsConsole.track⟧", new Vector2(0, .5f), Vector2.zero, new Vector2(280, 4));
            track.gameObject.AddComponent<Image>().color = Muted;
            var container = Layer(body, "⟦operationsConsole.slider_travel⟧");
            container.offsetMin = new Vector2(9, 0);
            container.offsetMax = new Vector2(-9, 0);
            var knob = Rect(container, "⟦operationsConsole.handle⟧", new Vector2(.5f, .5f), Vector2.zero, new Vector2(18, 26));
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
            if (UpdateFlood(keyboard, escapePressed)) return;
            if (escapePressed && !InMenu && logistics.gameObject.activeSelf) logistics.gameObject.SetActive(false);
            else if (escapePressed && !InMenu && !choosingMonitor && !secondaryScreen && leftMap.IsOpen) leftMap.SetOpen(false);
            else if (escapePressed && !lobby.gameObject.activeSelf && (InMenu || !BackFromWorkspace())) TogglePause();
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
            deskPrompt.gameObject.SetActive(!InMenu && !WorkspaceOpen && (player.CanUseDesk || (!player.IsWalking && !secondaryScreen && (choosingMonitor || !leftMap.IsOpen) && !logistics.gameObject.activeSelf)));
            walkingActions.gameObject.SetActive(!InMenu && player.IsWalking && player.HasLeftDesk && !player.IsUsingBinoculars);
            if (walkingActions.gameObject.activeSelf)
                flashlightAction.GetComponentInChildren<Text>().SetLocalized(player.FlashlightOn ? "⟦operationsConsole.u_light_on⟧" : "⟦operationsConsole.u_light⟧");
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
            hud.gameObject.SetActive(seated && !secondaryScreen && !choosingMonitor && !leftMap.IsOpen && !logistics.gameObject.activeSelf);
            ShowLegacyHud(seated && !choosingMonitor && !secondaryScreen && dispatchOpen);
            surveillance.SetDeskActive(seated && (choosingMonitor || secondaryScreen));
            cameraRaycaster.enabled = seated && !choosingMonitor && secondaryScreen;
            consoleSurface.GetComponent<GraphicRaycaster>().enabled = seated && !choosingMonitor && !secondaryScreen && !WorkspaceOpen;
            if (player.IsWalking)
            {
                if (WorkspaceOpen || logistics.gameObject.activeSelf) ResetWorkspace();
                leftMap.SetOpen(false);
                cameraControls.gameObject.SetActive(false);
                choosingMonitor = false;
                secondaryScreen = false;
                CloseSecurity();
                surveillance.SetRightMonitorFocused(false);
            }
            UpdateWorkspace();
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + .2f;
                Refresh();
                deskSecurity?.Refresh();
                leftMap.Refresh();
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
                deskSecurityRaycaster.enabled = !observer && securityOpen && !fullMap.IsOpen && !player.IsWalking && !InMenu &&
                    Cursor.lockState != CursorLockMode.Locked;
            }
            RefreshOverviewMarkers(observer);
            observerTools.gameObject.SetActive(observer);
            coordinatorTools.gameObject.SetActive(!observer);
            coordinatorSpotlights.gameObject.SetActive(!observer);
            var role = observer ? "⟦operationsConsole.tower_a_observer⟧" : "⟦operationsConsole.tower_b_coordinator⟧";
            var now = DateTime.Now;
            if (root.Flood.Game is { Finished: false } progress)
                now = new DateTime(now.Year, 5, progress.Day).AddHours(6 + (progress.Part - 1) * 6)
                    .AddMinutes(progress.Briefing ? 0 : Math.Min(359, (progress.elapsed - progress.partStarted) * 1.6));
            var activeCall = Visible.FirstOrDefault(incident => incident.Status != IncidentStatus.Resolved);
            var assistance = root.Assistance.Requests.FirstOrDefault(request =>
                request.TargetTower == stations.ActiveTower && request.Status == AssistanceRequestStatus.Requested);
            gatePanel.gameObject.SetActive(!observer);
            coordination.gameObject.SetActive(!observer);
            Caption(cameraPower, surveillance.CamerasPowered ? "⟦operationsConsole.on⟧" : "⟦operationsConsole.off⟧");
            Style(cameraPower, surveillance.CamerasPowered);

            if (!observer)
            {
                gridStatus.SetLocalized($"⟦ui.power_grid¦{(infrastructure.MovingCount == 0 ? "⟦ui.standby⟧" : "⟦ui.motors_running⟧")}⟧");
                Caption(northGate, infrastructure.IsOpen(0) ? "⟦operationsConsole.north_close⟧" : "⟦operationsConsole.north_open⟧");
                Caption(westGate, infrastructure.IsOpen(1) ? "⟦operationsConsole.west_close⟧" : "⟦operationsConsole.west_open⟧");
            }
            var fogVisible = weather.Fog && weather.Fog.Strength > .05f;
            var alert = !observer && assistance != null
                ? "SOS · " + SectorName(root.Incidents.GetIncident(assistance.IncidentId).SectorId)
                : !observer && activeCall != null ? "⟦operationsConsole.event⟧" + SectorName(activeCall.SectorId)
                : weather.IsRaining && fogVisible ? "⟦operationsConsole.rain_and_fog_low_visibility⟧"
                : weather.IsRaining ? "⟦operationsConsole.rain_low_visibility⟧"
                : fogVisible ? "⟦operationsConsole.fog_low_visibility⟧"
                : lighting.IsNight ? "6 °C" : "14 °C";
            if (!string.IsNullOrEmpty(coop.LastRejection) &&
                Time.realtimeSinceStartupAsDouble - coop.LastRejectionAt < RejectionShownSeconds)
                alert = coop.LastRejection;
            shiftStatus.SetLocalized($"{role}    /    {now:HH:mm} · {(lighting.IsNight ? "⟦operationsFlood.night⟧" : "⟦operationsFlood.day⟧")}    /    {alert}");
            var owned = root.Patrols.Units.Where(unit => unit.Owner == stations.ActiveTower).GroupBy(unit => unit.Type).ToArray();
            UpdateAvailability();
            teamNames.SetLocalized(string.Join("\n", owned.Select(group => TeamName(group.Key))));
            teamCounts.SetLocalized(string.Join("\n", owned.Select(group =>
                $"{group.Count(unit => unit.Status == PatrolUnitStatus.Available)} / {group.Count()}")));
            var waiting = coop.PlayingOnline || coop.HasConnectionAttempt;
            var link = coop.Connected ? (coop.PartnerReady ? "⟦operationsConsole.partner_ready⟧" : "⟦operationsConsole.partner_connected_waiting⟧") : waiting ? "⟦operationsConsole.waiting_for_partner⟧" : "⟦operationsConsole.solo⟧";
            lobbyStatus.SetLocalized($"{link}\n{role}");
            pauseStatus.SetLocalized($"⟦ui.you_npartner_n¦{role}¦{(coop.Connected ? "⟦ui.online⟧" : "⟦ui.offline⟧")}⟧" +
                (waiting ? "⟦operationsConsole.online_shift_continues⟧" : "⟦operationsConsole.request_help_at_dispatch⟧"));
            inviteStatus.SetLocalized($"{link}\n{coop.Status}" + (string.IsNullOrEmpty(coop.InviteCode) ? "" : $"⟦operationsConsole.ninvite_code¦{coop.InviteCode}⟧"));
            clock.SetLocalized($"{now:HH:mm}\n{now:dd.MM.yyyy}");
            north.interactable = !waiting && !observer;
            south.interactable = !waiting && observer;
            nextTower.interactable = !waiting;
            campaignButton.interactable = !coop.IsGuest && (!waiting || (coop.Connected && coop.LocalReady && coop.PartnerReady));
            play.interactable = !waiting || (coop.Connected && coop.LocalReady && coop.PartnerReady);
            dayButton.interactable = lighting;
            rainButton.interactable = weather;
            Caption(dayButton, lighting.IsNight ? "⟦operationsConsole.day⟧" : "⟦operationsConsole.night⟧");
            Caption(rainButton, weather.IsRaining ? "⟦operationsConsole.rain_on⟧" : "⟦operationsConsole.rain_off⟧");
            readyButton.gameObject.SetActive(waiting);
            inviteFriend.gameObject.SetActive(!waiting);
            Caption(readyButton, coop.LocalReady ? "⟦operationsConsole.ready_501⟧" : "⟦operationsConsole.ready⟧");
            if (WorkspaceOpen) RefreshWorkspace();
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
            PatrolUnitType.FireCrew          => "⟦operationsConsole.firefighters⟧",
            PatrolUnitType.Ranger            => "⟦operationsConsole.rangers⟧",
            PatrolUnitType.Maintenance       => "⟦operationsConsole.technicians⟧",
            PatrolUnitType.SearchAndRescue   => "⟦operationsConsole.rescuers⟧",
            PatrolUnitType.WildlifeSpecialist => "⟦operationsConsole.biologists⟧",
            PatrolUnitType.Hunter            => "⟦operationsConsole.hunters⟧",
            _                               => type.ToString()
        };

        private void ActivateTool(bool observer, int index)
        {
            ResetWorkspace();
            if (!observer && index == 5) { SelectDetail("⟦operationsConsole.priorities⟧"); return; }
            if (observer)
            {
                switch (index)
                {
                    case 0:
                        OpenFullMap();
                        break;
                    case 1:
                        OpenJournal(0);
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
                        SelectDetail("⟦operationsConsole.shift_time⟧");
                        break;
                    case 5:
                        PlayLoudspeaker();
                        SelectDetail("⟦operationsConsole.loudspeaker⟧");
                        break;
                }
                return;
            }

            if (index <= 1) { OpenSecurity(index == 1); return; }
            if (index == 3) { OpenJournal(1); return; }
            SelectDetail(index switch
            {
                2 => "⟦operationsConsole.team_gps⟧",
                4 => "⟦operationsConsole.power_grid⟧",
                _ => "⟦operationsConsole.help⟧"
            });

        }

        /// <summary>Opens tower B's security map; <paramref name="sensorMap"/> is the «Датчики» view with all sensor layers.</summary>
        private void OpenSecurity(bool sensorMap = false)
        {
            if (player.IsWalking || !tracking.CanRead || deskSecurity == null) return;
            securityOpen = true;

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
            if (title != null) { gpsPage = 0; RefreshDetail(); }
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
                    button.GetComponentInChildren<Text>().SetLocalized($"{SpotlightCorners[i]} · {(on ? "⟦ui.on⟧" : "⟦ui.off⟧")}");
                    Style(button, on);
                }
            }

            priorityActions.gameObject.SetActive(selectedDetail == "⟦operationsConsole.priorities⟧" && stations.ActiveTower == TowerId.South);
            publishButton.gameObject.SetActive(selectedDetail == "⟦operationsConsole.priorities⟧" && stations.ActiveTower == TowerId.South);
            if (finishShiftButton && root.Flood.Active) Caption(finishShiftButton, "⟦operationsConsole.operations_log_tab⟧");
            if (finishShiftButton)
                finishShiftButton.gameObject.SetActive(selectedDetail == "⟦operationsConsole.shift_time⟧" && root.Session.State == GameSessionState.Running);
            RefreshReadouts();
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
            return incident == null ? "⟦operationsConsole.no_calls_awaiting_dispatch⟧"
                : $"{(incident.IsPublished ? "" : "⟦ui.signal_unpublished_hidden_from_tower⟧")}{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)}\n{incident.Id} · {PriorityName(incident.Priority)}" +
                  (incident.IsPublished ? "⟦operationsConsole.published⟧" : "⟦operationsConsole.nchoose_a_priority_and_press⟧");
        }

        /// <summary>Tower B confirms the selected signal: publishes it with its current priority (idempotent on the host).</summary>
        private void PublishSelected()
        {
            if (stations.ActiveTower != TowerId.South || selectedDetail != "⟦operationsConsole.priorities⟧") return;
            var incident = PriorityCalls().FirstOrDefault(call => call.Id == priorityIncidentId);
            if (incident == null || incident.IsPublished) return;
            if (!coop.Relay(CoopAction.PublishIncident, incident.Id, incident.Priority.ToString()))
                root.IncidentService.Publish(TowerId.South, incident.Id, incident.Priority);
            RefreshDetail();
        }

        private void SetPriority(IncidentPriority priority)
        {
            if (stations.ActiveTower != TowerId.South || selectedDetail != "⟦operationsConsole.priorities⟧" ||
                !PriorityCalls().Any(call => call.Id == priorityIncidentId)) return;
            if (!coop.Relay(CoopAction.SetPriority, priorityIncidentId, priority.ToString()))
                root.Incidents.SetPriority(TowerId.South, priorityIncidentId, priority);
            RefreshDetail();
        }

        private string SensorSummary()
        {
            tracking.CopyContacts(contacts);
            return contacts.Count == 0 ? "⟦operationsConsole.no_active_motion_markers⟧" : string.Join("\n", contacts.Take(6)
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
            if (!speaker.isPlaying)
            {
                speaker.clip = siren;
                speaker.Play();
                FindAnyObjectByType<ReserveWildlifeHabitat>()?.ReportNoise(speaker.transform.position, 100f);
            }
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
            root.Flood.Save();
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
            var panel = Panel(layer, "⟦operationsConsole.shift_results_card⟧", new Vector2(.5f, .5f), Vector2.zero, new Vector2(520, 340));
            shiftOutcomeTitle = Label(panel, "⟦operationsConsole.shift_results_518⟧", new Rect(24, 18, 472, 40), 24, Accent, TextAnchor.MiddleCenter);
            shiftOutcomeStats = Label(panel, "", new Rect(28, 70, 464, 178), 17, Ink, TextAnchor.UpperLeft);
            Button(panel, "⟦operationsConsole.new_shift⟧", new Rect(28, 268, 224, 44), ReturnToLobby, true);
            Button(panel, "⟦operationsConsole.exit⟧", new Rect(268, 268, 224, 44), Application.Quit);
        }

        private void FinishShift()
        {
            if (root.Session.State != GameSessionState.Running) return;
            if (root.Flood.Active) { OpenFlood(false); return; }
            if (!coop.Relay(CoopAction.EndShift))
                root.SessionService.Finish();
            ShowShiftOutcome();
        }

        private void ShowShiftOutcome()
        {
            if (!shiftOutcomePanel) return;
            ResetWorkspace();
            var outcome = ShiftOutcomeEvaluator.Evaluate(root.Session, root.IncidentService.Incidents);
            var elapsed = shiftStartedAt >= 0 ? TimeSpan.FromSeconds(Math.Max(0, Time.unscaledTimeAsDouble - shiftStartedAt)) : TimeSpan.Zero;
            var success = outcome.Status == ShiftOutcomeStatus.Success;
            shiftOutcomeTitle.SetLocalized(success ? "⟦operationsConsole.shift_over_success⟧" : "⟦operationsConsole.shift_over_open_calls⟧");
            shiftOutcomeTitle.color = success ? Accent : Warning;
            shiftOutcomeStats.SetLocalized(
                $"⟦operationsConsole.final_score_n¦{outcome.Score}⟧" +
                $"⟦operationsConsole.incidents_resolved_n¦{outcome.ResolvedIncidents}⟧" +
                $"⟦operationsConsole.still_open_n¦{outcome.UnresolvedIncidents}⟧" +
                $"⟦operationsConsole.escalations_n¦{outcome.EscalatedIncidents}⟧" +
                $"⟦operationsConsole.shift_length¦{elapsed:mm\\:ss}⟧");
            if (root.Flood.Game is { Finished: true } game)
            {
                shiftOutcomeTitle.SetLocalized("⟦operationsConsole.high_water_epilogue⟧");
                shiftOutcomeTitle.color = Accent;
                shiftOutcomeStats.SetLocalized(Stats(game) + $"⟦operationsConsole.n_missions_late_n_n¦{game.late}⟧" + game.Ending);
            }
            player.IsInterfaceOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            shiftOutcomePanel.SetAsLastSibling();
            shiftOutcomePanel.gameObject.SetActive(true);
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
            settingsTitle.rectTransform.sizeDelta = new Vector2(510, showSettings ? 51 : 266);
            settingsTitle.SetLocalized(page switch
            {
                0 => "⟦operationsConsole.settings_n_nchange_time_and⟧",
                1 => "⟦operationsConsole.guide_n_ntower_a_operates⟧",
                _ => ""
            });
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
                .Select(item => $"#{item.Sequence}   {SectorName(item.SectorId)}   {SecurityDashboard.EventName(item.Type)}   {item.UnitId}");
            settingsTitle.SetLocalized("⟦operationsConsole.shift_log_n_n⟧" + string.Join("\n", events.DefaultIfEmpty("⟦operationsConsole.no_events_yet⟧")));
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
