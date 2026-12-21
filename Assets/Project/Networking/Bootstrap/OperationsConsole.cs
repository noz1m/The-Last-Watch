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
        private Text lobbyStatus, pauseStatus, shiftStatus, teamNames, teamCounts, detailText, settingsTitle, inviteStatus;
        private InputField address, code;
        private Button readyButton, nextTower, play, north, south;
        private RectTransform observerTools, coordinatorTools, gatePanel;
        private Text cameraPowerHeading, gridStatus, logisticsTeams, logisticsContacts, logisticsTasks;
        private RectTransform logistics, brigades, cameraControls;
        private readonly BrigadePortraits portraits = new();
        private readonly List<(string Id, Vector2 Position, Button Marker)> overviewMarkers = new();
        // Story 004: tower A's selected map sector, the incident type it would report, and the last result line.
        private string selectedSectorId, brigadeNotice = "";
        private double brigadeNoticeUntil;
        private IncidentType reportType = IncidentType.Fire;
        private Button requestHelpButton, reportSignalButton, cameraButton, reportTypeButton, publishButton;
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
        private RectTransform deskPrompt, cameraSurface;
        private bool deskWasSeated, choosingMonitor, securityOpen;
        private GraphicRaycaster cameraRaycaster, consoleRaycaster;
        private CanvasGroup pauseCanvasGroup;
        private bool secondaryScreen;
        private float framedAspect;
        private bool dispatchOpen;
        private GraphicRaycaster deskSecurityRaycaster;
        private RectTransform sessionSettings;
        private UniversalRenderPipelineAsset renderPipeline;
        private Volume cinematicFocus;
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
        private Text deviceKey, deviceAction;
        private float previousTimeScale = 1, refreshAt;
        private int section;
        private WatchTerminal terminal;
        private Button[] terminalButtons;
        internal bool TerminalEnabled { get; private set; }
        internal bool Solo => !coop || (!coop.PlayingOnline && !coop.HasConnectionAttempt);
        internal float SimulationRate
        {
            get => pausedSimulation ? previousTimeScale : Time.timeScale;
            set { if (pausedSimulation) previousTimeScale = value; else Time.timeScale = value; }
        }

        private void EnableTerminal(int index)
        {
            TerminalEnabled = index == 1;
            PlayerPrefs.SetInt("ReserveTerminal", index);
            for (int i = 0; i < terminalButtons.Length; i++) SetSelected(terminalButtons[i], i == index);
        }

        private bool InMenu => lobby.gameObject.activeSelf || pause.gameObject.activeSelf ||
            (shiftOutcomePanel && shiftOutcomePanel.gameObject.activeSelf);
        private readonly InputAction fogToggle = new("Toggle reserve fog", InputActionType.Button, "<Keyboard>/m");
        private static readonly Vector2 LowerCenter = new(.5f, 0);
        private static readonly Vector2 TopRight = Vector2.one;

        private void OnEnable()
        {
            if (terminal) terminal.enabled = true;
            fogToggle.performed += OnFogToggle;
            RefreshFogBinding();
        }

        private void OnDisable()
        {
            CancelBinding();
            fogToggle.Disable();
            fogToggle.performed -= OnFogToggle;
            if (terminal) terminal.enabled = false;
            if (pause && pause.gameObject.activeSelf) ClosePause();
        }

        private void RefreshFogBinding()
        {
            fogToggle.Disable();
            fogToggle.ApplyBindingOverride(0, WatchKeys.Path(Bind.Fog));
            fogToggle.Enable();
        }

        private void OnFogToggle(InputAction.CallbackContext context)
        {
            if (Capturing || (terminal && terminal.Blocks)) return;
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
            consoleRaycaster = consoleSurface.GetComponent<GraphicRaycaster>();
            hud = Layer(consoleSurface, "Desk operations");
            Dim(hud, new Color32(13, 21, 21, 255));
            BuildWalkingHud(parent);
            BuildWorkspace(parent);
            BuildHud(hud);
            fullMap = new SecurityDashboard(workspace, root, tracking, infrastructure, terrain, reserveChart, Annotations,
                () => fullMap.SetOpen(false), fullScreen: true);
            lobby = Layer(parent, "⟦operationsConsole.main_menu⟧");
            BuildLobby(lobby);
            pause = Layer(parent, "⟦operationsConsole.pause_menu⟧");
            BuildPause(pause);
            pauseCanvasGroup = pause.gameObject.AddComponent<CanvasGroup>();
            // Modal: a dimmed full-screen layer that blocks the screen behind it, with the window centered.
            options = Layer(parent, "⟦operationsConsole.settings_and_guide⟧");
            Dim(options, new Color32(5, 10, 12, 170)); // the dimmer also swallows clicks behind the window
            BuildOptions(Card(options, "Settings window", new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(SettingsWidth, SettingsHeight), Surface, BorderFocus, Spacing.RadiusMenu));
            invite = Panel(parent, "⟦operationsConsole.connect_partner⟧", new Vector2(.5f,.5f), Vector2.zero, new Vector2(544, 355));
            invite.GetComponent<Image>().raycastTarget = true;
            BuildInvite(invite);
            shiftOutcomePanel = Layer(parent, "⟦operationsConsole.shift_results⟧");
            BuildShiftOutcome(shiftOutcomePanel);
            BuildFlood(parent);
            pause.gameObject.SetActive(false);
            CloseOptions();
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
            player.DeskEntered += EnterDesk;
            var layer = Layer(parent, "Developer terminal");
            Dim(layer, new Color32(3, 8, 12, 172));
            terminal = gameObject.AddComponent<WatchTerminal>();
            terminal.Init(this, player, layer);
            player.Terminal = terminal;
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

        // The active tower's terminal, looked up once per tower switch rather than every frame.
        private Transform deskSurfacesTower, deskTerminal;

        private void AttachDeskSurfaces()
        {
            var tower = stations.ActiveTowerTransform;
            if (tower != deskSurfacesTower || !deskTerminal)
            {
                deskSurfacesTower = tower;
                deskTerminal = tower.Find("Watch-Terminal");
                DeskLoom.Fit(deskTerminal);
            }
            var terminal = deskTerminal;
            if (consoleSurface.parent == terminal) return;
            ResetWorkspace();
            consoleSurface.SetParent(terminal, false);
            cameraSurface.SetParent(terminal, false);
            // The live grid shares the right screen’s local position on both desks.
            if (cameraWall) cameraWall.SetParent(terminal, false);
            if (!player.IsWalking && lobby && !lobby.gameObject.activeSelf) EnterDesk();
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

        /// <summary>Sitting down goes straight to the work screen of the first monitor: no intermediate choice.</summary>
        private void EnterDesk()
        {
            if (InMenu) return;
            deskWasSeated = true;
            FocusMonitor(false);
        }

        /// <summary>Q at the desk: the other monitor, at its home screen.</summary>
        private void SwitchMonitor() => FocusMonitor(!secondaryScreen);

        /// <summary>Frames both monitors at once. Not reachable in play since UI task 5: kept for the
        /// workstation benchmark and preview captures, which measure the cost of both screens together.</summary>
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
            yield return null;
            string[] tabShots = { "graphics", "sound", "controls" };
            for (var tab = 1; tab <= tabShots.Length; tab++)
            {
                ShowSettingsTab(tab);
                yield return new WaitForSecondsRealtime(.3f);
                ScreenCapture.CaptureScreenshot($"{prefix}-settings-{tabShots[tab - 1]}.png");
                yield return null; // the capture happens at the end of this frame: switch tabs after it
            }
            ShowBindings(1);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-settings-devices.png");
            yield return null;
            ShowBindings(0);
            ShowOptions(2);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(prefix + "-journal.png");
            yield return new WaitForSecondsRealtime(.3f);
            CloseOptions();
            yield return new WaitForSecondsRealtime(.6f);
            Play();
            player.TryUseDesk();
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(prefix + "-seated.png");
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
            // Criterion 6: zoom, pan and the selected call must survive Brigades -> «Назад».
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
            BackFromWorkspace();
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
            // Monitor A2 opens on the wall of all channels; one pass of thumbnails takes about 1.7 s.
            yield return new WaitForSecondsRealtime(2.2f);
            ScreenCapture.CaptureScreenshot(prefix + "-cctv-wall.png");
            yield return null;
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
            radio.SendCall(1);
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(prefix + "-walking-radio.png");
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
            yield return new WaitForSecondsRealtime(.4f);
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


        private const float LobbyColumnWidth = 384f;

        /// <summary>
        /// Main menu: the shift is one decision (which post) and one action (start), so both sit on the
        /// first screen; everything else is a quiet secondary list below.
        /// </summary>
        private void BuildLobby(RectTransform layer)
        {
            ReserveBackdrop.Add(layer);

            // Readable wash behind the left column; clear over the logo and before the tower.
            var wash = new GameObject("Menu wash", typeof(RectTransform), typeof(Image));
            var washRect = (RectTransform)wash.transform;
            washRect.SetParent(layer, false);
            washRect.anchorMin = Vector2.zero;
            washRect.anchorMax = Vector2.up;
            washRect.pivot = new Vector2(0, .5f);
            washRect.sizeDelta = new Vector2(640, 0);
            var washImage = wash.GetComponent<Image>();
            washImage.sprite = MenuWashSprite();
            washImage.color = new Color(CanvasBg.r, CanvasBg.g, CanvasBg.b, .86f);
            washImage.raycastTarget = false;

            var column = Rect(layer, "Main menu", Vector2.up, new Vector2(56, -228), new Vector2(LobbyColumnWidth, 460));
            Label(column, "⟦lobby.your_post⟧", new Rect(0, 0, LobbyColumnWidth, 16), TypeScale.Caption, Accent,
                TextAnchor.MiddleLeft, FontRole.SemiBold);
            north = RoleCard(column, "⟦lobby.tower_a⟧", "⟦lobby.tower_a_duties⟧", 24, TowerId.North, out northMark);
            south = RoleCard(column, "⟦lobby.tower_b⟧", "⟦lobby.tower_b_duties⟧", 90, TowerId.South, out southMark);

            play = Button(column, "⟦lobby.start_shift⟧", new Rect(0, 164, LobbyColumnWidth, 48), Play, ButtonVariant.Primary);
            var playText = play.GetComponentInChildren<Text>();
            playText.fontSize = playText.resizeTextMaxSize = TypeScale.Title;
            lobbyStatus = Label(column, "", new Rect(0, 218, 256, 32), TypeScale.Body, Muted);
            readyButton = Button(column, "⟦operationsConsole.ready⟧", new Rect(264, 218, 120, 32),
                () => coop.LocalReady = !coop.LocalReady);

            Divider(column, Vector2.up, new Vector2(0, -262), LobbyColumnWidth);
            Button Entry(int row, string caption, Action action)
            {
                var item = Button(column, caption, new Rect(0, 274 + row * 37, LobbyColumnWidth, 35), action, ButtonVariant.Ghost);
                var text = item.GetComponentInChildren<Text>();
                text.alignment = TextAnchor.MiddleLeft;
                text.rectTransform.anchoredPosition = new Vector2(12, text.rectTransform.anchoredPosition.y);
                return item;
            }

            campaignButton = Entry(0, "⟦operationsConsole.story_high_water⟧", () => OpenFlood(true));
            Entry(1, "⟦operationsConsole.co_op⟧", ShowInvite);
            Entry(2, "⟦operationsConsole.settings⟧", () => ShowOptions(0));
            Entry(3, "⟦operationsConsole.guide⟧", () => ShowOptions(1));
            Entry(4, "⟦operationsConsole.exit⟧", Application.Quit);

            screenFade = new GameObject("Screen fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            screenFade.transform.SetParent(layer.parent, false);
            Fill(screenFade.rectTransform);
            screenFade.color = Color.black;
            screenFade.raycastTarget = false;
            screenFade.gameObject.SetActive(false);
        }

        private Image northMark, southMark, screenFade;

        /// <summary>A selectable post: title, one line of duties, and a selection dot.</summary>
        private Button RoleCard(Transform column, string title, string duties, float y, TowerId tower, out Image mark)
        {
            var card = Button(column, title, new Rect(0, y, LobbyColumnWidth, 58), () =>
            {
                if (stations.ActiveTower != tower) stations.TrySwitch(tower);
            });
            var heading = card.GetComponentInChildren<Text>();
            heading.alignment = TextAnchor.MiddleLeft;
            heading.rectTransform.anchoredPosition = new Vector2(44, -8);
            heading.rectTransform.sizeDelta = new Vector2(LobbyColumnWidth - 60, 22);
            heading.resizeTextMaxSize = heading.fontSize = TypeScale.BodyLarge;
            SetRole(heading, FontRole.SemiBold);
            Label(card.transform, duties, new Rect(44, 31, LobbyColumnWidth - 60, 18), TypeScale.Body, Muted);
            mark = StatusDot(card.transform, "Selection", Vector2.up, new Vector2(16, -23), 12, DisabledInk);
            return card;
        }

        /// <summary>Shows which post is taken: accent border and dot, raised fill; dimmed while co-op locks the choice.</summary>
        private static void SetRoleCard(Button card, Image mark, bool selected, bool editable)
        {
            card.interactable = editable;
            var colors = card.colors;
            colors.normalColor = selected ? ButtonSelected : ButtonFill;
            colors.highlightedColor = colors.selectedColor = selected ? ButtonSelected : ButtonHover;
            colors.disabledColor = selected ? ButtonSelected : ButtonDisabled;
            card.colors = colors;
            var border = card.transform.Find("Border")?.GetComponent<Image>();
            if (border) border.color = selected ? Accent : BorderSubtle;
            mark.color = selected ? Accent : DisabledInk;
        }

        /// <summary>Fades the world in from black after the menu closes.</summary>
        private IEnumerator FadeInWorld(float seconds = .45f)
        {
            screenFade.gameObject.SetActive(true);
            screenFade.transform.SetAsLastSibling();
            for (var t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                var k = t / seconds;
                screenFade.color = new Color(0, 0, 0, 1f - k * k * (3f - 2f * k));
                yield return null;
            }
            screenFade.gameObject.SetActive(false);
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
            // The keys replace the old session bar: standing up, switching monitors and the menu are one key each.
            KeyHints(layer, "Monitor keys", new Vector2(0, 0), new Vector2(32, 47), DeskKeys, Muted);

            detail = Layer(sheet, "⟦operationsConsole.selected_tool⟧");
            BuildReadouts();
            spotlightActions = Rect(detail, "⟦operationsConsole.spotlight_controls⟧", Vector2.up, new Vector2(486, -240), new Vector2(760, 250));
            for (int i = 0; i < spotlightButtons.Length; i++)
            {
                var index = i;
                spotlightButtons[i] = Button(spotlightActions, "", new Rect((i < 2 ? i : 3 - i) * 383, i / 2 * 128, 369, 114),
                    () => ToggleSpotlight(index));
                spotlightButtons[i].gameObject.name = LocalizationManager.HierarchyName(SpotlightCorners[i]);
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
            Button(header, "⟦operationsWorkspace.back_esc⟧", new Rect(1068, 14, 160, Spacing.ControlHeight),
                () => logistics.gameObject.SetActive(false));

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
            var viewport = Rect(mapPanel, "⟦operationsConsole.map_area⟧", Vector2.up, new Vector2(14, -62), new Vector2(726, 290));
            viewport.gameObject.AddComponent<RectMask2D>();
            var center = new Vector2(.5f, .5f);
            overviewChart = Rect(viewport, "⟦operationsConsole.reserve_map⟧", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<RawImage>();
            overviewChart.texture = reserveChart;
            // The same terrain scale as before the call list grew: 326 px showed 76% of the height, 290 px shows 67.6%.
            overviewChart.uvRect = new Rect(0, .162f, 1, .676f);
            overviewChart.raycastTarget = false;
            overviewView = Rect(viewport, "⟦operationsConsole.map_zoom⟧", center, Vector2.zero, viewport.sizeDelta)
                .gameObject.AddComponent<SecurityMapGraphic>();
            overviewView.BindChart(overviewChart);
            overviewView.ShowGrid = overviewView.ShowPerimeter = false;
            overviewView.ViewChanged = PositionOverviewMap;
            BuildOverviewCalls(mapPanel);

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
                StatusDot(marker.transform, "Incident", new Vector2(0, .5f), new Vector2(Spacing.S, 0), 8, Danger).enabled = false;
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

        private void UpdateDevicePrompt(bool escapePressed)
        {
            if (!InMenu && player.IsUsingBinoculars)
            {
                devicePrompt.gameObject.SetActive(true);
                SetKeyPrompt(deviceKey, deviceAction, "E", "⟦hud.lower_binoculars⟧");
                return;
            }
            var zone = InMenu ? null : player.NearbyInteraction();
            devicePrompt.gameObject.SetActive(zone);
            if (!zone) return;

            switch (zone.Device)
            {
                case TowerInteractionZone.DeviceType.Floodlights:
                    if (!escapePressed && WatchKeys.Down(Bind.Spotlights))
                        ToggleSpotlight(zone.SpotlightIndex);
                    SetKeyPrompt(deviceKey, deviceAction, "K", ActiveSpotlights && ActiveSpotlights.IsOn(zone.SpotlightIndex)
                        ? "⟦operationsConsole.switch_spotlight_off⟧" : "⟦operationsConsole.switch_spotlight_on⟧");
                    break;
                case TowerInteractionZone.DeviceType.DeskTransceiver:
                    if (!escapePressed && WatchKeys.Down(Bind.Radio)) radio.SendCall(0);
                    SetKeyPrompt(deviceKey, deviceAction, "R", "⟦operationsConsole.radio_check_link⟧");
                    break;
                case TowerInteractionZone.DeviceType.StatusPanel:
                    if (!escapePressed && WatchKeys.Down(Bind.Status)) radio.SendCall(1);
                    SetKeyPrompt(deviceKey, deviceAction, "Y", "⟦operationsConsole.console_get_tower_status⟧");
                    break;
                case TowerInteractionZone.DeviceType.Binoculars:
                    SetKeyPrompt(deviceKey, deviceAction, "E", "⟦operationsConsole.use_binoculars⟧");
                    break;
                case TowerInteractionZone.DeviceType.PowerPanel:
                    if (!escapePressed && WatchKeys.Down(Bind.Power) && player.TryOperatePowerSwitch())
                    {
                        devicePrompt.gameObject.SetActive(false);
                        break;
                    }
                    var panel = zone.GetComponentInParent<EmergencyPowerPanel>();
                    SetKeyPrompt(deviceKey, deviceAction, "Z", panel && panel.State.BreakerOn
                        ? "⟦power.switch_off⟧" : "⟦power.switch_on⟧");
                    break;
                case TowerInteractionZone.DeviceType.MessageReceiver:
                    if (!escapePressed && WatchKeys.Down(Bind.Receiver)) ShowRadioToast();
                    SetKeyPrompt(deviceKey, deviceAction, "T", "⟦operationsConsole.receiver_last_message⟧");
                    break;
            }
        }

        private void SwitchPost()
        {
            ClosePause();
            stations.TrySwitch(stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North);
        }

        private void BuildPause(RectTransform layer)
        {
            Dim(layer, new Color32(5, 11, 12, 180));
            var panel = Panel(layer, "⟦operationsConsole.pause_controls⟧", new Vector2(.5f, .5f), Vector2.zero, new Vector2(360, 549));
            Label(panel, "⟦operationsConsole.shift_paused⟧", new Rect(20, 13, 320, 42), 28, Ink, TextAnchor.MiddleCenter);
            Button(panel, "⟦operationsConsole.resume⟧", new Rect(20, 62, 320, 38), ClosePause, true);
            Button(panel, "⟦operationsConsole.settings⟧", new Rect(20, 106, 320, 38), () => ShowOptions(0));
            Button(panel, "⟦operationsConsole.invite_friend⟧", new Rect(20, 150, 320, 38), ShowInvite);
            Button(panel, "⟦operationsConsole.shift_log⟧", new Rect(20, 194, 320, 38), () => ShowOptions(2));
            // Solo play may change posts mid-shift (ТЗ: "один игрок со сменой поста"); this used to live in the desk's session bar.
            nextTower = Button(panel, "⟦pause.switch_post⟧", new Rect(20, 238, 320, 38), SwitchPost);
            Button(panel, "⟦operationsConsole.main_menu_448⟧", new Rect(20, 282, 320, 38), ReturnToLobby);
            Button(panel, "⟦operationsConsole.quit_game⟧", new Rect(20, 326, 320, 38), Application.Quit);
            Label(panel, "⟦operationsConsole.co_op_link⟧", new Rect(20, 377, 320, 26), 16, Accent);
            pauseStatus = Label(panel, "", new Rect(20, 407, 320, 83), 15, Ink, TextAnchor.UpperLeft);
            Button(panel, "⟦operationsConsole.share_team⟧", new Rect(20, 495, 320, 38), () =>
            {
                ClosePause();
                if (shareCrew && shareCrew.interactable) shareCrew.onClick.Invoke();
                else if (!player.IsWalking) { FocusMonitor(false); OpenJournal(1); }
                else SelectDetail("⟦operationsConsole.help⟧");
            });
        }

        private const float SettingsWidth = 660f, SettingsHeight = 460f;
        private const float SettingsPad = 24f, SettingsBodyTop = 122f, SettingsControlX = 330f;
        private WatchAudio soundBus;
        private Button resetSettings, invertY;
        private Button[] rateButtons;
        private Slider sensitivity;
        private readonly Slider[] levels = new Slider[5];
        private readonly Button[] mutes = new Button[5];
        private Text journalBody, qualityHint;
        private Button[] settingsTabs, qualityButtons, displayButtons, languageButtons, focusButtons;
        private RectTransform[] settingsPages;
        private RectTransform settingsTabStrip, settingsTabDivider;

        /// <summary>
        /// Settings window: four tabs of label-left / control-right rows. The same window shows the shift
        /// journal with the tabs hidden, so every popup of the game shares one frame.
        /// </summary>
        private void BuildOptions(RectTransform panel)
        {
            settingsTitle = Label(panel, "⟦settings.title⟧", new Rect(SettingsPad, 18, 420, 34), TypeScale.Heading, Ink,
                TextAnchor.MiddleLeft, FontRole.SemiBold);
            settingsTabStrip = Rect(panel, "Tabs", Vector2.up, new Vector2(SettingsPad, -64), new Vector2(SettingsWidth - SettingsPad * 2, 36));
            settingsTabs = Segmented(settingsTabStrip,
                new[] { "⟦settings.tab_game⟧", "⟦settings.tab_graphics⟧", "⟦settings.tab_sound⟧", "⟦settings.tab_controls⟧" },
                new Rect(0, 0, SettingsWidth - SettingsPad * 2, 36), ShowSettingsTab);
            settingsTabDivider = Divider(panel, Vector2.up, new Vector2(SettingsPad, -110), SettingsWidth - SettingsPad * 2);

            RectTransform Page(string name)
            {
                var page = Rect(panel, name, Vector2.up, new Vector2(SettingsPad, -SettingsBodyTop),
                    new Vector2(SettingsWidth - SettingsPad * 2, 268));
                return page;
            }
            sessionSettings = Page("⟦operationsConsole.graphics_and_sound⟧");
            settingsPages = new[] { sessionSettings, Page("Graphics"), Page("Sound"), Page("Controls") };
            BuildGameSettings(settingsPages[0]);
            BuildGraphicsSettings(settingsPages[1]);
            BuildSoundSettings(settingsPages[2]);
            BuildControlsGuide(settingsPages[3]);
            // The journal has no tabs, so its text starts right under the title.
            journalBody = Label(panel, "", new Rect(SettingsPad, 68, SettingsWidth - SettingsPad * 2, 322),
                TypeScale.Body, Ink, TextAnchor.UpperLeft, FontRole.Mono);
            journalBody.resizeTextForBestFit = false;

            Divider(panel, Vector2.up, new Vector2(SettingsPad, -400), SettingsWidth - SettingsPad * 2);
            Label(panel, "⟦settings.esc_close⟧", new Rect(SettingsPad, 412, 300, 36), TypeScale.Body, Muted);
            resetSettings = Button(panel, "⟦settings.reset⟧", new Rect(312, 412, 168, 36), ResetSettings);
            Button(panel, "⟦operationsConsole.close⟧", new Rect(SettingsWidth - SettingsPad - 140, 412, 140, 36),
                CloseOptions);
        }

        /// <summary>One settings row: a title and a one-line hint on the left; the control goes at <see cref="SettingsControlX"/>.</summary>
        private static Text SettingsRow(Transform page, float y, string title, string hint)
        {
            Label(page, title, new Rect(0, y, SettingsControlX - 16, 22), TypeScale.BodyLarge, Ink, TextAnchor.MiddleLeft, FontRole.Medium);
            return Label(page, hint, new Rect(0, y + 24, SettingsControlX - 16, 18), TypeScale.Body, Muted);
        }

        private float ControlWidth => SettingsWidth - SettingsPad * 2 - SettingsControlX;

        private void BuildGameSettings(RectTransform page)
        {
            SettingsRow(page, 8, "⟦settings.language⟧", "⟦settings.language_hint⟧");
            languageButtons = Segmented(page, new[] { "⟦language.ru⟧", "⟦language.en⟧" },
                new Rect(SettingsControlX, 10, ControlWidth, 36), index =>
                {
                    LocalizationManager.SetLanguage(index == 0 ? "ru" : "en");
                    RefreshSettingsSelection();
                });

            SettingsRow(page, 140, "⟦settings.mouse⟧", "⟦settings.mouse_hint⟧");
            player.LookSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("ReserveLook", 1), .1f, 2f);
            player.InvertY = PlayerPrefs.GetInt("ReserveInvert") == 1;
            sensitivity = VolumeSlider(page, 148, player.LookSpeed / 2, v =>
            {
                player.LookSpeed = v * 2;
                PlayerPrefs.SetFloat("ReserveLook", player.LookSpeed);
            }, 2);
            invertY = Button(page, "⟦settings.invert⟧", new Rect(516, 142, 96, 36), () =>
            {
                player.InvertY = !player.InvertY;
                PlayerPrefs.SetInt("ReserveInvert", player.InvertY ? 1 : 0);
                SetSelected(invertY, player.InvertY);
            });
            SetSelected(invertY, player.InvertY);
            Label(page, "⟦settings.terminal⟧", new Rect(0, 206, 310, 36), TypeScale.BodyLarge, Ink);
            terminalButtons = Segmented(page, new[] { "⟦settings.off⟧", "⟦settings.on⟧" },
                new Rect(SettingsControlX, 206, ControlWidth, 36), EnableTerminal);
            EnableTerminal(PlayerPrefs.GetInt("ReserveTerminal", 1));
            cinematicFocus = GameObject.Find("Reserve cinematic focus")?.GetComponent<Volume>();
            if (!cinematicFocus) return;
            cinematicFocusEnabled = PlayerPrefs.GetInt(CinematicFocusPreference, 0) != 0;
            SettingsRow(page, 74, "⟦settings.focus⟧", "⟦settings.focus_hint⟧");
            focusButtons = Segmented(page, new[] { "⟦settings.off⟧", "⟦settings.on⟧" },
                new Rect(SettingsControlX, 76, ControlWidth, 36), index =>
                {
                    cinematicFocusEnabled = index == 1;
                    PlayerPrefs.SetInt(CinematicFocusPreference, cinematicFocusEnabled ? 1 : 0);
                    PlayerPrefs.Save();
                    RefreshSettingsSelection();
                });
        }

        private void BuildGraphicsSettings(RectTransform page)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                renderPipeline = pipeline;
                Label(page, "⟦settings.quality⟧", new Rect(0, 8, 300, 22), TypeScale.BodyLarge, Ink, TextAnchor.MiddleLeft, FontRole.Medium);
                qualityHint = Label(page, "", new Rect(0, 32, 560, 18), TypeScale.Body, Muted);
                qualityButtons = Segmented(page,
                    new[] { "⟦settings.ultra⟧", "⟦settings.high⟧", "⟦settings.medium⟧", "⟦settings.low⟧" },
                    new Rect(0, 58, SettingsWidth - SettingsPad * 2, 36), index => SetRenderScale(RenderScalePercentages[index], true));
                var defaultScale = Screen.height >= 1600 ? 70 : 100;
                var saved = PlayerPrefs.HasKey(RenderScalePreference)
                    ? PlayerPrefs.GetInt(RenderScalePreference, defaultScale)
                    : defaultScale;
                SetRenderScale(RenderScalePercentages.Contains(saved) ? saved : defaultScale, false);
            }

            SettingsRow(page, 124, "⟦settings.display⟧", "⟦settings.display_hint⟧");
            displayButtons = Segmented(page, new[] { "⟦settings.fullscreen⟧", "⟦settings.windowed⟧" },
                new Rect(SettingsControlX, 126, ControlWidth, 36), index =>
                {
                    var native = Screen.currentResolution;
                    if (index == 0)
                    {
                        Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                    }
                    else
                    {
                        // Largest 16:9 window that leaves room for the menu bar and dock.
                        var (width, height) = native.width >= 2134 && native.height >= 1200 ? (1920, 1080)
                            : native.width >= 1778 && native.height >= 1000 ? (1600, 900) : (1280, 720);
                        Screen.SetResolution(width, height, FullScreenMode.Windowed);
                    }
                    PlayerPrefs.SetInt("ReserveDisplay", index);
                    selectedDisplay = index;
                    RefreshSettingsSelection();
                });
            selectedDisplay = Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0;
            var mode = Mathf.Clamp(PlayerPrefs.GetInt("ReserveDisplay", selectedDisplay), 0, 1);
            if (mode != selectedDisplay) displayButtons[mode].onClick.Invoke();
            Label(page, "⟦settings.rate⟧", new Rect(0, 184, 300, 24), TypeScale.BodyLarge, Ink);
            rateButtons = Segmented(page, new[] { "VSync", "30 FPS", "60 FPS", "120 FPS", "⟦settings.unlimited⟧" },
                new Rect(0, 218, 612, 36), SetRate);
            SetRate(Mathf.Clamp(PlayerPrefs.GetInt("ReserveRate", 0), 0, 4));
        }

        private int selectedDisplay;

        private void SetRate(int index)
        {
            QualitySettings.vSyncCount = index == 0 ? 1 : 0;
            Application.targetFrameRate = index switch { 1 => 30, 2 => 60, 3 => 120, _ => -1 };
            PlayerPrefs.SetInt("ReserveRate", index);
            for (int i = 0; i < rateButtons.Length; i++) SetSelected(rateButtons[i], i == index);
        }

        private void ResetSettings()
        {
            LocalizationManager.SetLanguage(LocalizationManager.InitialLanguage("", Application.systemLanguage));
            focusButtons?[0].onClick.Invoke();
            if (player.InvertY) invertY.onClick.Invoke();
            sensitivity.value = .5f;
            displayButtons[0].onClick.Invoke();
            if (renderPipeline) SetRenderScale(Screen.currentResolution.height >= 1600 ? 70 : 100, true);
            WatchKeys.Reset();
            RefreshBindings();
            EnableTerminal(1);
            SetRate(0);
            for (int i = 0; i < levels.Length; i++)
            {
                levels[i].value = WatchAudio.Default(i);
                soundBus.Set(i, levels[i].value, false, false);
                ShowMute(i);
            }
            RefreshSettingsSelection();
            PlayerPrefs.Save();
        }

        private void ShowMute(int i)
        {
            bool muted = soundBus.Muted(i);
            mutes[i].GetComponentInChildren<Text>(true).SetLocalized(muted ? "⟦settings.muted⟧" : "⟦settings.audible⟧");
            SetSelected(mutes[i], muted);
            levels[i].transform.Find("Track/Fill").GetComponent<Image>().color = muted ? Muted : Accent;
        }

        private void BuildSoundSettings(RectTransform page)
        {
            soundBus = gameObject.AddComponent<WatchAudio>();
            string[] titles = { "settings.master_volume", "operationsConsole.radio_volume", "settings.ambient", "settings.effects", "settings.ui" };
            string[] hints = { "master_hint", "radio_hint", "ambient_hint", "effects_hint", "ui_hint" };
            for (int row = 0; row < levels.Length; row++)
            {
                int i = row, y = 4 + row * 53;
                SettingsRow(page, y, "⟦" + titles[i] + "⟧", "⟦settings." + hints[i] + "⟧");
                levels[i] = VolumeSlider(page, y + 8, soundBus.Level(i), v => soundBus.Set(i, v, soundBus.Muted(i)));
                mutes[i] = Button(page, "", new Rect(522, y + 3, 90, 34), () =>
                {
                    soundBus.Set(i, levels[i].value, !soundBus.Muted(i));
                    ShowMute(i);
                });
                ShowMute(i);
            }
        }

        private Slider VolumeSlider(Transform page, float y, float volume, Action<float> change, int factor = 1)
        {
            var width = ControlWidth - 158;
            var body = Rect(page, "Volume", Vector2.up, new Vector2(SettingsControlX, -y), new Vector2(width, 24));
            body.gameObject.AddComponent<Image>().color = Color.clear;
            var slider = body.gameObject.AddComponent<Slider>();
            slider.minValue = factor == 1 ? 0 : .05f;
            var (_, fill) = ProgressBar(body, "Track", new Rect(0, 9, width, 6), Accent, BorderFocus);
            var travel = Layer(body, "⟦operationsConsole.slider_travel⟧");
            travel.offsetMin = new Vector2(9, 0);
            travel.offsetMax = new Vector2(-9, 0);
            var knob = StatusDot(travel, "⟦operationsConsole.handle⟧", new Vector2(.5f, .5f), Vector2.zero, 18, Ink);
            knob.rectTransform.sizeDelta = new Vector2(16, -8);
            slider.targetGraphic = knob;
            slider.handleRect = knob.rectTransform;
            var readout = Label(page, "", new Rect(SettingsControlX + width + 8, y, 48, 24), TypeScale.Body, Muted,
                TextAnchor.MiddleRight, FontRole.Mono);
            void Show(float value)
            {
                fill.rectTransform.sizeDelta = new Vector2(width * slider.normalizedValue, 6);
                readout.text = $"{Mathf.RoundToInt(value * factor * 100)}%";
            }
            slider.value = volume;
            Show(volume);
            slider.onValueChanged.AddListener(value =>
            {
                change(value);
                Show(value);
            });
            return slider;
        }

        private void ShowSettingsTab(int tab)
        {
            for (var i = 0; i < settingsPages.Length; i++)
            {
                settingsPages[i].gameObject.SetActive(i == tab);
                SetSelected(settingsTabs[i], i == tab);
            }
            RefreshSettingsSelection();
        }

        private void RefreshSettingsSelection()
        {
            for (var i = 0; i < languageButtons.Length; i++)
                SetSelected(languageButtons[i], (i == 0 ? "ru" : "en") == LocalizationManager.Language);
            if (focusButtons != null)
                for (var i = 0; i < focusButtons.Length; i++) SetSelected(focusButtons[i], (i == 1) == cinematicFocusEnabled);
            if (displayButtons != null)
                for (var i = 0; i < displayButtons.Length; i++) SetSelected(displayButtons[i], i == selectedDisplay);
            if (qualityButtons != null && renderPipeline)
            {
                var percent = Mathf.RoundToInt(renderPipeline.renderScale * 100f);
                for (var i = 0; i < qualityButtons.Length; i++) SetSelected(qualityButtons[i], RenderScalePercentages[i] == percent);
                qualityHint.SetLocalized($"⟦settings.quality_hint¦{percent}⟧");
            }
        }

        private string FocusLabel() => cinematicFocusEnabled ? "⟦operationsConsole.cinematic_focus_on⟧" : "⟦operationsConsole.cinematic_focus_off⟧";

        private void SetRenderScale(int percent, bool save)
        {
            renderPipeline.renderScale = percent / 100f;
            if (observation.TargetCamera.TryGetComponent<UniversalAdditionalCameraData>(out var cameraData))
            {
                var enableShadows = percent >= 70;
                var newlyEnabled = enableShadows && !cameraData.renderShadows;
                cameraData.renderShadows = enableShadows;
                if (save && newlyEnabled && terrain.TryGetComponent<ReserveForestRenderer>(out var forest))
                    forest.WarmupForest();
            }
            if (qualityButtons != null) RefreshSettingsSelection();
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

        private void Update()
        {
            if (terminal && terminal.Blocks) return;
            var keyboard = Keyboard.current;
            var escapePressed = keyboard?.escapeKey.wasPressedThisFrame == true ||
                (!InMenu && !player.IsInterfaceOpen && WatchKeys.Down(Bind.Pause));
            if (UpdateFlood(escapePressed)) return;
            // Esc closes the topmost popup first, before it means "back" or "pause".
            if (escapePressed && (options.gameObject.activeSelf || invite.gameObject.activeSelf))
            {
                CloseOptions();
                invite.gameObject.SetActive(false);
                escapePressed = false;
            }
            if (lobby.gameObject.activeSelf && !options.gameObject.activeSelf && !invite.gameObject.activeSelf &&
                play.interactable && (keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.numpadEnterKey.wasPressedThisFrame == true))
                Play();
            if (escapePressed && !InMenu && logistics.gameObject.activeSelf) logistics.gameObject.SetActive(false);
            else if (escapePressed && !InMenu && !choosingMonitor && !secondaryScreen && leftMap.IsOpen) leftMap.SetOpen(false);
            else if (escapePressed && !InMenu && secondaryScreen && surveillance.TryStepBack()) { }
            else if (escapePressed && !lobby.gameObject.activeSelf && (InMenu || !BackFromWorkspace())) TogglePause();
            if (pause.gameObject.activeSelf)
            {
                UpdateSimulationPause();
                if (pauseCanvasGroup)
                    pauseCanvasGroup.interactable = !options.gameObject.activeSelf && !invite.gameObject.activeSelf;
            }

            if (!player.IsWalking && !InMenu && WatchKeys.Down(Bind.Spotlights) &&
                !invite.gameObject.activeSelf && !options.gameObject.activeSelf)
                ToggleSpotlight(TowerSpotlights.ToggleAll);

            UpdateDevicePrompt(escapePressed);

            AttachDeskSurfaces();
            var seated = !player.IsWalking && !InMenu;
            if (cinematicFocus)
                cinematicFocus.weight = cinematicFocusEnabled && player.IsWalking && !player.IsUsingBinoculars && !InMenu ? 1f : 0f;
            UpdateWalkingHud();
            if (seated && !deskWasSeated) EnterDesk();
            if (seated && WatchKeys.Down(Bind.Monitor) && !invite.gameObject.activeSelf &&
                !options.gameObject.activeSelf && !fullMap.IsOpen) SwitchMonitor();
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
            if (consoleRaycaster)
                consoleRaycaster.enabled = seated && !choosingMonitor && !secondaryScreen && !WorkspaceOpen;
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
            lobbyStatus.SetLocalized(waiting ? link : link + "⟦lobby.enter_hint⟧");
            pauseStatus.SetLocalized($"⟦ui.you_npartner_n¦{role}¦{(coop.Connected ? "⟦ui.online⟧" : "⟦ui.offline⟧")}⟧" +
                (waiting ? "⟦operationsConsole.online_shift_continues⟧" : "⟦operationsConsole.request_help_at_dispatch⟧"));
            inviteStatus.SetLocalized($"{link}\n{coop.Status}" + (string.IsNullOrEmpty(coop.InviteCode) ? "" : $"⟦operationsConsole.ninvite_code¦{coop.InviteCode}⟧"));
            SetRoleCard(north, northMark, observer, !waiting);
            SetRoleCard(south, southMark, !observer, !waiting);
            nextTower.interactable = !waiting;
            campaignButton.interactable = !coop.IsGuest && (!waiting || (coop.Connected && coop.LocalReady && coop.PartnerReady));
            play.interactable = !waiting || (coop.Connected && coop.LocalReady && coop.PartnerReady);
            readyButton.gameObject.SetActive(waiting);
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
                WatchAudio.Route(speaker, Bus.SFX);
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
            StartCoroutine(FadeInWorld());
            player.BeginWalking();
            invite.gameObject.SetActive(false);
            CloseOptions();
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

        /// <summary>Opens the shared popup: 0 settings, 1 how to play (controls tab), 2 shift journal.</summary>
        private void CloseOptions()
        {
            CancelBinding();
            options.gameObject.SetActive(false);
            PlayerPrefs.Save();
        }

        private void ShowOptions(int page)
        {
            section = page;
            var journal = page == 2;
            resetSettings.gameObject.SetActive(!journal);
            settingsTabStrip.gameObject.SetActive(!journal);
            settingsTabDivider.gameObject.SetActive(!journal);
            journalBody.gameObject.SetActive(journal);
            if (journal)
            {
                foreach (var tabPage in settingsPages) tabPage.gameObject.SetActive(false);
                settingsTitle.SetLocalized("⟦operationsConsole.shift_log⟧");
                RefreshJournal();
            }
            else
            {
                settingsTitle.SetLocalized("⟦settings.title⟧");
                ShowSettingsTab(page == 1 ? 3 : 0);
            }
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
            var events = root.IncidentService.EventLog.Records.Reverse().Take(12)
                .Select(item => $"#{item.Sequence,-4} {SectorName(item.SectorId)}  ·  {SecurityDashboard.EventName(item.Type)}");
            journalBody.SetLocalized(string.Join("\n", events.DefaultIfEmpty("⟦operationsConsole.no_events_yet⟧")));
        }

        private void TogglePause()
        {
            if (pause.gameObject.activeSelf) { ClosePause(); return; }
            if (lobby.gameObject.activeSelf) return;

            CloseOptions();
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
            CloseOptions();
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
                player.DeskEntered -= EnterDesk;
            }
            RestoreSimulation();
            if (siren) Destroy(siren);
            portraits.Dispose();
        }
    }
}
