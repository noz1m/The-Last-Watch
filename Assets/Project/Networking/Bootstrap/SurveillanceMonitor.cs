using System;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using TheLastWatch.Core.Domain;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Tower A's CCTV: eleven reserve channels and the tower panorama on the right desk monitor.
    /// Both desks share camera channels and have independent power switches.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SurveillanceMonitor : MonoBehaviour
    {
        // Channel index -> sector, chosen by the landmark each camera mount looks at
        // (the scene's English label in brackets). Player-facing names come from OperationsUi.SectorNames.
        //  01 [NORTH DOCK]               -> NorthernWetlands  «Северные болота»
        //  02 [SOUTH POST · WATCHTOWER]  -> SouthernForest    «Южный лес»
        //  03 [EAST CAMPGROUND]          -> EastCampground    «Восточный кемпинг»
        //  04 [WEST ACCESS ROAD]         -> WestAccessRoad    «Западная дорога»
        //  05 [RANGER VEHICLE PARKING]   -> RangerBase        «База егерей»
        //  06 [FIRE STATION GARAGES]     -> FireStation       «Пожарная часть»
        //  07 [MOTEL COURTYARD]          -> SharedBorder      «Общая граница»
        //  08 [FOREST LAKE NORTH]        -> ForestLake        «Лесное озеро»
        //  09 [RIVER VALLEY CAMPGROUND]  -> RiverValley       «Речная долина»
        //  10 [RESERVE OVERVIEW]         -> no sector         «Обзор заповедника»
        //  11 [FOREST LAKE SOUTH]        -> ForestLake «Лесное озеро · II»
        private static readonly string[] ChannelSectors =
        {
            ReserveSectors.NorthernWetlands, ReserveSectors.SouthernForest, ReserveSectors.EastCampground,
            ReserveSectors.WestAccessRoad, ReserveSectors.RangerBase, ReserveSectors.FireStation,
            ReserveSectors.SharedBorder, ReserveSectors.ForestLake, ReserveSectors.RiverValley, null, ReserveSectors.ForestLake
        };
        private const string OverviewChannelName = "⟦operationsConsole.reserve_overview⟧";
        private const int SelectedFeedFps = 30;
        private const int PreviewFeedWidth = 480;
        private const int PreviewFeedHeight = 270;
        private const float ThumbnailWidth = 240f;
        private static readonly Vector2 ThumbnailSize = new(ThumbnailWidth, 135f);
        private const float ThumbnailStartX = 24f;
        private const float ThumbnailGapX = 8f;
        private const float MainPictureTop = 157f;
        private const float SideThumbnailStep = 157f;
        private const float SideThumbnailX = ThumbnailStartX + (ThumbnailWidth + ThumbnailGapX) * 4f;

        /// <summary>CPU time of the feed camera's renders of one kind (selected HD feed or thumbnails).</summary>
        private sealed class RenderCost
        {
            public int Count;
            public double TotalMs, MaxMs;

            public void Add(double ms)
            {
                Count++;
                TotalMs += ms;
                MaxMs = Math.Max(MaxMs, ms);
            }

            public override string ToString() => Count == 0 ? "⟦surveillanceMonitor.no_samples⟧"
                : $"⟦surveillanceMonitor.frames_avg_ms_max_ms¦{Count}¦{TotalMs / Count:F2}¦{MaxMs:F2}⟧";
        }

        private RenderCost selectedCost = new(), thumbnailCost = new();
        private readonly Stopwatch renderWatch = new();
        private RenderCost timedCost;
        private bool[] feedRendered;
        private int selectedFeedChannel = -1;
        [Serializable]
        private struct Channel
        {
            public string label;
            public string zoneId;
            public Transform mount;
            public RawImage deskImage;
            public float fieldOfView;
            public float farClip;
        }

        private float standardFarClip;
        [SerializeField] private Camera feedCamera;
        [SerializeField] private Channel[] channels;
        [SerializeField] private Transform[] towerPoleViews;
        [SerializeField] private GameObject southDesk;
        [SerializeField] private DispatcherStations stations;
        [SerializeField] private Button powerButton;
        [SerializeField] private Text powerLabel;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button dispatchButton;
        [SerializeField] private Text dispatchButtonLabel;
        [SerializeField] private CanvasGroup dispatchPanel;
        [SerializeField] private RawImage mainImage;
        [SerializeField] private Text mainCaption;
        [SerializeField] private GameObject feedPanel;
        [SerializeField] private RawImage[] previews;
        [SerializeField] private Text[] previewCaptions;
        [SerializeField] private Button[] previewButtons;

        [SerializeField] private Button towerToggle;
        [SerializeField] private GameObject towerPanel;
        [SerializeField] private Button towerClose;
        [SerializeField] private RawImage towerImage;
        [SerializeField] private Text towerCaption;
        [SerializeField] private Button[] towerButtons;
        [SerializeField] private int[] towerChannels;
        private int[] generalChannels;
        private UnityAction[] towerActions;
        private float defaultFieldOfView;

        private RenderTexture[] feeds;
        private double[] nextFrameTimes;
        private int[] previewChannels;
        private UnityAction[] previewActions;
        private int nextInRotation;
        private int requestedChannel;
        private double nextFeedRender;
        private RenderTexture selectedFeed;
        private bool deskActive, rightMonitorFocused;
        private RectTransform towerScreen;
        private readonly RawImage[] channelStrip = new RawImage[5];
        private readonly Text[] channelStripLabels = new Text[5];
        private readonly Button[] channelStripButtons = new Button[5];
        private readonly int[] channelStripChannels = { -1, -1, -1, -1, -1 };
        private Terrain terrain;
        private readonly Button[] halfButtons = new Button[2];
        private readonly RawImage[] panoramaViews = new RawImage[3];
        private readonly RenderTexture[] panoramaFeeds = new RenderTexture[6];
        private Text panoramaStatus, orbitBearing;
        private float orbitOffset;
        private int towerHalf, panoramaSlice, panoramaWriteBank;
        private double panoramaRefreshAt;
        private const float SliceAngle = 60f;
        internal bool PanoramaReady => panoramaViews[0] && panoramaViews[0].texture;
        private static float TowerSliceHeading(int half, int slice) => 45f + half * 180f + (slice - 1) * SliceAngle;
        internal const int SelectedFeedWidth = 1280;
        internal const int SelectedFeedHeight = 720;

        private bool northPowered = true, southPowered = true;
        private bool thermalMode;
        private Button thermalButton, focusButton;
        private SurveillanceEvents events;
        private static readonly Color AlertInk = new Color32(255, 188, 94, 255);
        private static readonly Color ThermalTint = new Color32(142, 255, 198, 255);
        private bool NorthDesk => !stations || stations.ActiveTower == TowerId.North;
        private bool powered => NorthDesk ? northPowered : southPowered;
        public bool HasCameraAccess => NorthDesk || stations.ActiveTower == TowerId.South;
        public bool CamerasPowered => powered;
        public bool ThermalMode => thermalMode && HasCameraAccess;
        public int ChannelCount => channels.Length;
        public int ActiveChannel { get; private set; }
        public bool IsTowerPanelOpen => towerPanel && towerPanel.activeInHierarchy;
        public bool IsOpen => feedPanel.activeInHierarchy || IsTowerPanelOpen;
        private int[] CurrentChannels => IsTowerPanelOpen ? towerChannels : generalChannels;

        private void OnEnable()
        {
            defaultFieldOfView = feedCamera.fieldOfView;
            standardFarClip = feedCamera.farClipPlane;
            generalChannels = Enumerable.Range(0, channels.Length)
                .Where(index => towerChannels == null || Array.IndexOf(towerChannels, index) < 0).ToArray();
            if (towerPanel && towerChannels != null && towerChannels.Length > 0)
            {
                towerToggle.onClick.AddListener(ToggleTower);
                towerClose.onClick.AddListener(Close);
                towerActions = new UnityAction[towerButtons.Length];
                for (var i = 0; i < towerButtons.Length; i++)
                {
                    var channel = towerChannels[i];
                    towerActions[i] = () => SelectChannel(channel);
                    towerButtons[i].onClick.AddListener(towerActions[i]);
                }
            }
            if (towerPanel) towerPanel.SetActive(false);
            feeds = new RenderTexture[channels.Length];
            feedRendered = new bool[channels.Length];
            nextFrameTimes = new double[channels.Length];
            previewChannels = new int[previews.Length];
            previewActions = new UnityAction[previews.Length];
            for (var i = 0; i < feeds.Length; i++)
            {
                feeds[i] = new RenderTexture(PreviewFeedWidth, PreviewFeedHeight, 16, RenderTextureFormat.ARGB32)
                {
                    name = $"CCTV {i + 1:00}",
                    useMipMap = false,
                    wrapMode = TextureWrapMode.Clamp
                };

            }

            selectedFeed = new RenderTexture(SelectedFeedWidth, SelectedFeedHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "Selected CCTV HD",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 2
            };
            // Allocate the reusable HD target during scene setup, before the first channel change.
            selectedFeed.Create();
            toggleButton.onClick.AddListener(Toggle);
            if (powerButton) powerButton.onClick.AddListener(TogglePower);
            if (southDesk) southDesk.SetActive(false);
            nextButton.onClick.AddListener(NextChannel);
            closeButton.onClick.AddListener(OpenTowerScreen);
            dispatchButton.onClick.AddListener(ToggleDispatch);
            for (var i = 0; i < previews.Length; i++)
            {
                var slot = i;
                previewActions[i] = () => SelectChannel(previewChannels[slot]);
                previewButtons[i].onClick.AddListener(previewActions[i]);
            }
            feedCamera.enabled = false;
            // UI lamps are useful from a lookout, but captions replace them on the recorder.
            feedCamera.cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
            feedPanel.SetActive(false);
            RenderPipelineManager.beginCameraRendering += BeginTimedRender;
            RenderPipelineManager.endCameraRendering += EndTimedRender;
            RefreshAccess();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginTimedRender;
            RenderPipelineManager.endCameraRendering -= EndTimedRender;
            if (toggleButton != null) toggleButton.onClick.RemoveListener(Toggle);
            if (towerToggle) towerToggle.onClick.RemoveListener(ToggleTower);
            if (towerClose) towerClose.onClick.RemoveListener(Close);
            if (towerActions != null)
                for (var i = 0; i < towerActions.Length; i++)
                    if (towerButtons[i]) towerButtons[i].onClick.RemoveListener(towerActions[i]);
            if (powerButton) powerButton.onClick.RemoveListener(TogglePower);
            if (nextButton != null) nextButton.onClick.RemoveListener(NextChannel);
            if (closeButton != null) closeButton.onClick.RemoveListener(OpenTowerScreen);
            if (dispatchButton != null) dispatchButton.onClick.RemoveListener(ToggleDispatch);
            for (var i = 0; i < previewButtons.Length; i++)
            {
                if (previewButtons[i] != null) previewButtons[i].onClick.RemoveListener(previewActions[i]);
            }
            Close();
            if (feedCamera != null)
            {
                feedCamera.enabled = false;
                feedCamera.targetTexture = null;
            }
            foreach (var view in panoramaViews) ClearImage(view);
            for (var i = 0; i < panoramaFeeds.Length; i++)
            {
                if (!panoramaFeeds[i]) continue;
                panoramaFeeds[i].Release();
                Destroy(panoramaFeeds[i]);
            }
            ClearImage(mainImage);
            ClearImage(towerImage);
            foreach (var image in previews) ClearImage(image);
            if (selectedFeed) { selectedFeed.Release(); Destroy(selectedFeed); }
            for (var i = 0; i < feeds.Length; i++)
            {
                ClearImage(channels[i].deskImage);
                feeds[i].Release();
                Destroy(feeds[i]);
            }
        }

        private static void ClearImage(RawImage image)
        {
            if (image != null && image.gameObject.scene.isLoaded) image.texture = null;
        }

        private void LateUpdate()
        {
            feedCamera.enabled = false;
            if (!deskActive || !powered) return;
            var now = Time.unscaledTimeAsDouble;
            if (!HasCameraAccess) return;
            // Share the existing low resolution CCTV targets. Never schedule a second
            // off-screen camera in the same frame.
            if (!rightMonitorFocused)
            {
                if (now < nextFeedRender) return;
                for (int i = 0; i < channels.Length; i++)
                {
                    int slot = (nextInRotation + i) % channels.Length;
                    if (!channels[slot].deskImage || now < nextFrameTimes[slot]) continue;
                    nextFeedRender = now + (feedRendered[slot] ? .24 : .06);
                    RenderChannel(slot, now);
                    nextInRotation = (slot + 1) % channels.Length;
                    break;
                }
                return;
            }
            if (towerScreen != null && towerScreen.gameObject.activeSelf)
            {
                RenderPanoramaSlice(now);
                return;
            }
            if (events != null && events.Poll(now)) RefreshCaptions();
            // At or below 30 FPS, reserve an occasional frame for overdue thumbnails.
            bool thumbnailDue = now >= nextFeedRender + .08 && !IsTowerPanelOpen;
            // The selected feed has a dedicated HD target. Thumbnails share the same camera.
            if (requestedChannel < 0 && IsOpen && !thumbnailDue && now >= nextFrameTimes[ActiveChannel])
            {
                RenderChannel(ActiveChannel, now);
                return;
            }
            if (requestedChannel < 0 && now < nextFeedRender) return;
            nextFeedRender = now + (IsOpen ? .15 : .40);
            // Submit at most one off-screen render per frame, using a single camera.
            if (requestedChannel >= 0)
            {
                RenderChannel(requestedChannel, now);
                requestedChannel = -1;
                return;
            }
            for (var i = 0; i < channels.Length; i++)
            {
                var channel = (nextInRotation + i) % channels.Length;
                if (now < nextFrameTimes[channel]) continue;
                if (IsOpen ? channel == ActiveChannel || IsTowerPanelOpen || (Array.IndexOf(previewChannels, channel) < 0 && Array.IndexOf(channelStripChannels, channel) < 0)
                           : !channels[channel].deskImage) continue;
                var firstThumbnail = !IsOpen && nextFrameTimes[channel] == 0;
                RenderChannel(channel, now);
                if (firstThumbnail) nextFeedRender = now + .07;
                nextInRotation = (channel + 1) % channels.Length;
                break;
            }
        }

        public void Close()
        {
            if (feedPanel != null) feedPanel.SetActive(false);
            if (towerPanel) towerPanel.SetActive(false);
            requestedChannel = -1;
        }

        internal void AttachToMonitor(RectTransform monitor, Terrain ground)
        {
            terrain = ground;
            events = new SurveillanceEvents(FindAnyObjectByType<GameCompositionRoot>(), ground, channels.Length);
            var recorder = (RectTransform)feedPanel.transform;
            recorder.SetParent(monitor, false);
            OperationsUi.Fill(recorder);

            // A compact strip leaves the smoke column and the approach visible.
            var header = (RectTransform)mainCaption.transform.parent;
            header.anchorMin = new Vector2(.008f,.903f);
            var pictureHeight = SideThumbnailStep * (previewButtons.Length - 1) + ThumbnailSize.y;
            PlacePicture((RectTransform)recorder.Find("Selected feed"), ThumbnailStartX, MainPictureTop,
                new Vector2(SideThumbnailX - ThumbnailStartX - ThumbnailGapX, pictureHeight));
            for (var i = 0; i < previewButtons.Length; i++)
            {
                PlacePicture((RectTransform)previewButtons[i].transform, SideThumbnailX,
                    MainPictureTop + SideThumbnailStep * i, ThumbnailSize);
            }

            var sideMatte = (RectTransform)previews[0].transform.parent;
            for (var i = 0; i < channelStrip.Length; i++)
            {
                var slot = i;
                var tile = OperationsUi.Panel(recorder, $"Camera strip {i + 1}", Vector2.up,
                    new Vector2(ThumbnailStartX + (ThumbnailSize.x + ThumbnailGapX) * i, -14), ThumbnailSize);
                var matte = OperationsUi.Rect(tile, "Video matte", Vector2.zero, Vector2.zero, Vector2.zero);
                matte.anchorMin = sideMatte.anchorMin;
                matte.anchorMax = sideMatte.anchorMax;
                var background = matte.gameObject.AddComponent<Image>();
                background.color = Color.black;
                background.raycastTarget = false;
                var image = OperationsUi.Rect(matte, "Video", Vector2.zero, Vector2.zero, Vector2.zero);
                OperationsUi.Fill(image);
                var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = ThumbnailSize.x / ThumbnailSize.y;
                channelStrip[i] = image.gameObject.AddComponent<RawImage>();
                channelStrip[i].raycastTarget = false;
                channelStrip[i].material = previews[0].material;
                var caption = OperationsUi.Rect(tile, "Caption", Vector2.zero, Vector2.zero, Vector2.zero);
                caption.anchorMax = Vector2.right;
                caption.sizeDelta = new Vector2(0, 23);
                caption.gameObject.AddComponent<Image>().color = new Color32(7, 13, 19, 225);
                caption.GetComponent<Image>().raycastTarget = false;
                channelStripLabels[i] = OperationsUi.Label(caption, "", new Rect(7, 0, 224, 23), 14, OperationsUi.Ink);
                var button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = tile.GetComponent<Image>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic.raycastTarget = true;
                button.onClick.AddListener(() => SelectChannel(channelStripChannels[slot]));
                channelStripButtons[i] = button;
            }

            var footer = (RectTransform)recorder.Find("Recorder controls");
            footer.anchorMin = new Vector2(.035f, .012f);
            footer.anchorMax = new Vector2(.685f, .083f);
            var instructions = footer.Find("Instructions")?.GetComponent<Text>();
            if (instructions) instructions.SetLocalized("⟦surveillanceMonitor.e_back_to_monitors⟧");
            OperationsUi.Caption(nextButton, "⟦surveillanceMonitor.next⟧");
            OperationsUi.Caption(closeButton, "⟦surveillanceMonitor.tower_panorama⟧");
            PositionFooterButton(nextButton, -194, 112);
            PositionFooterButton(closeButton, -10, 174);
            thermalButton = OperationsUi.Button(footer, "⟦surveillanceMonitor.thermal⟧", new Rect(0, 0, 136, 40), ToggleThermalMode);
            thermalButton.gameObject.name = "Thermal CCTV-Button";
            var thermalRect = (RectTransform)thermalButton.transform;
            thermalRect.anchorMin = thermalRect.anchorMax = thermalRect.pivot = Vector2.one;
            PositionFooterButton(thermalButton, -314, 136);
            focusButton = OperationsUi.Button(footer, "⟦surveillanceEvents.overview⟧", new Rect(0, 0, 148, 40), CycleFocus);
            focusButton.name = "CCTV incident focus";
            var focusRect = (RectTransform)focusButton.transform;
            focusRect.anchorMin = focusRect.anchorMax = focusRect.pivot = Vector2.one;
            PositionFooterButton(focusButton, -460, 148);
            OperationsUi.Style(focusButton, true);
            focusButton.gameObject.SetActive(false);
            RefreshThermalVisuals();

            BuildTowerScreen(monitor);
            ShowReserveScreen();
        }

        private static void PlacePicture(RectTransform rect, float x, float y, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = size;
        }

        private static void PositionFooterButton(Button button, float x, float width)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, -4);
            rect.sizeDelta = new Vector2(width, 40);
            OperationsUi.Style(button);
        }

        private void BuildTowerScreen(RectTransform monitor)
        {
            towerScreen = OperationsUi.Rect(monitor, "Tower panorama", Vector2.zero, Vector2.zero, Vector2.zero);
            OperationsUi.Fill(towerScreen);
            towerScreen.gameObject.AddComponent<Image>().color = new Color32(12, 19, 25, 255);
            var header = OperationsUi.Panel(towerScreen, "Camera header", Vector2.up, new Vector2(18, -18), new Vector2(1244, 62));
            OperationsUi.Label(header, "⟦surveillanceMonitor.tower_cameras⟧", new Rect(16, 8, 380, 44), 24, OperationsUi.Ink);
            for (var i = 0; i < 2; i++)
            {
                var half = i;
                halfButtons[i] = OperationsUi.Button(header, $"⟦surveillanceMonitor.camera¦{i + 1}⟧", new Rect(i == 0 ? 400 : 646, 12, 160, 38),
                    () => SelectTowerHalf(half));
            }
            var video = OperationsUi.Panel(towerScreen, "Panorama image", Vector2.up, new Vector2(18, -94), new Vector2(1244, 542));
            var positions = new[] { "⟦surveillanceMonitor.left⟧", "⟦surveillanceMonitor.centre⟧", "⟦surveillanceMonitor.right⟧" };
            for (var i = 0; i < panoramaViews.Length; i++)
            {
                var view = OperationsUi.Rect(video, $"Panorama slice {i + 1}", Vector2.up,
                    new Vector2(10 + i * 408, -10), new Vector2(402, 490)).gameObject.AddComponent<RawImage>();
                view.raycastTarget = false;
                panoramaViews[i] = view;
                OperationsUi.Label(video, positions[i],
                    new Rect(10 + i * 408, 506, 408, 22), 14, OperationsUi.Ink, TextAnchor.MiddleCenter);
            }
            panoramaStatus = OperationsUi.Label(towerScreen, "", new Rect(30, 645, 610, 42), 16, OperationsUi.Muted);
            panoramaStatus.gameObject.name = "Panorama status";
            OperationsUi.Button(towerScreen, "‹  15°", new Rect(851, 648, 92, 36), () => AdjustOrbit(-15));
            orbitBearing = OperationsUi.Label(towerScreen, "", new Rect(950, 648, 184, 36), 14,
                OperationsUi.Muted, TextAnchor.MiddleCenter);
            OperationsUi.Button(towerScreen, "15°  ›", new Rect(1141, 648, 92, 36), () => AdjustOrbit(15));
            ResetPanorama();
            OperationsUi.Button(towerScreen, "⟦surveillanceMonitor.reserve_cameras⟧", new Rect(1024, 30, 204, 38), ShowReserveScreen);
        }

        internal void SetRightMonitorFocused(bool focused)
        {
            if (rightMonitorFocused == focused) return;
            rightMonitorFocused = focused;
            if (!focused) StopFeed();
            towerHalf = 0;
            ShowReserveScreen();
        }

        internal void SelectTowerHalf(int half)
        {
            if (!rightMonitorFocused || half < 0 || half >= halfButtons.Length || half == towerHalf) return;
            towerHalf = half;
            orbitOffset = 0;
            ResetPanorama(keepFrame: true);
            RefreshCameraScreen();
        }

        internal void OpenTowerScreen()
        {
            if (!rightMonitorFocused || !HasCameraAccess) return;
            Close();
            orbitOffset = 0;
            if (towerScreen) towerScreen.gameObject.SetActive(true);
            ResetPanorama();
            RefreshCameraScreen();
        }

        private void AdjustOrbit(float delta)
        {
            if (!powered) return;
            var offset = Mathf.Clamp(orbitOffset + delta, -30, 30);
            if (Mathf.Approximately(offset, orbitOffset)) return;
            orbitOffset = offset;
            ResetPanorama(keepFrame: true);
            RefreshCameraScreen();
        }

        private void ShowReserveScreen() => ShowReserveScreen(ActiveChannel);

        private void ShowReserveScreen(int channel)
        {
            if (towerScreen) towerScreen.gameObject.SetActive(false);
            ResetPanorama();
            if (!HasCameraAccess)
            {
                Close();
                return;
            }
            feedPanel.SetActive(true);
            SelectChannel(channel);
            RefreshCameraScreen();
        }

        private void ResetPanorama(bool keepFrame = false)
        {
            panoramaSlice = 0;
            panoramaRefreshAt = 0;
            if (keepFrame) return;
            foreach (var view in panoramaViews)
            {
                if (!view) continue;
                view.texture = null;
                view.color = new Color32(15, 23, 29, 255);
            }
        }

        private void RefreshCameraScreen()
        {
            if (!towerScreen) return;
            for (var i = 0; i < halfButtons.Length; i++)
            {
                OperationsUi.Style(halfButtons[i], towerHalf == i);
                halfButtons[i].interactable = powered;
            }
            orbitBearing.SetLocalized($"⟦surveillanceMonitor.bearing¦{Mathf.Repeat(TowerSliceHeading(towerHalf, 1) + orbitOffset, 360):000}⟧");
            var tower = !stations || stations.ActiveTower == TowerId.North ? "⟦securityDashboard.a⟧" : "⟦securityDashboard.b⟧";
            panoramaStatus.SetLocalized($"⟦surveillanceMonitor.tower¦{tower}⟧" + (!powered ? "⟦surveillanceMonitor.power_off⟧"
                : !rightMonitorFocused ? "⟦surveillanceMonitor.select_right_monitor⟧"
                : $"⟦ui.camera¦{towerHalf + 1}¦{(towerHalf == 0 ? "⟦ui.northeast_side⟧" : "⟦ui.southwest_side⟧")}⟧"));
        }

        // Three inward angles sample each 180° side. Render one angle per frame on the shared CCTV camera.
        private void RenderPanoramaSlice(double now)
        {
            if (now < panoramaRefreshAt || !stations) return;
            var index = panoramaSlice;
            var bufferIndex = panoramaWriteBank * panoramaViews.Length + index;
            var target = panoramaFeeds[bufferIndex];
            if (!target)
            {
                target = new RenderTexture(384, 480, 16, RenderTextureFormat.ARGB32)
                {
                    name = $"Tower panorama slice {index + 1}",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                panoramaFeeds[bufferIndex] = target;
            }

            var slot = (stations.ActiveTower == TowerId.North ? 0 : 2) + towerHalf;
            var pole = towerPoleViews != null && slot < towerPoleViews.Length ? towerPoleViews[slot] : null;
            var pose = TowerPanoramaPose(stations.ActiveTowerTransform, terrain, towerHalf, index, orbitOffset, pole);
            feedCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            var aspect = target.width / (float)target.height;
            feedCamera.targetTexture = target;
            feedCamera.aspect = aspect;
            feedCamera.fieldOfView = 48f;
            feedCamera.farClipPlane = standardFarClip;
            feedCamera.enabled = true;
            panoramaSlice = (index + 1) % panoramaViews.Length;
            if (panoramaSlice == 0)
            {
                for (var i = 0; i < panoramaViews.Length; i++)
                {
                    panoramaViews[i].texture = panoramaFeeds[panoramaWriteBank * panoramaViews.Length + i];
                    panoramaViews[i].color = Color.white;
                }
                panoramaWriteBank = 1 - panoramaWriteBank;
                panoramaRefreshAt = now + .12;
            }
        }

        public static Pose TowerPanoramaPose(Transform tower, Terrain terrain, int half, int slice, float offset, Transform pole)
        {
            if (slice == 1 && Mathf.Approximately(offset, 0f) && pole)
                return new Pose(pole.position, pole.rotation);
            var center = tower.position;
            var footing = terrain ? terrain.SampleHeight(center) + terrain.GetPosition().y : center.y - 16f;
            var subject = new Vector3(center.x, (footing + center.y + 5.55f) * .5f, center.z);
            var bearing = Quaternion.Euler(0, TowerSliceHeading(half, slice) + offset, 0);
            var eye = center + bearing * (Vector3.forward * 39f) + Vector3.up * 3.5f;
            if (terrain) eye.y = Mathf.Max(eye.y, terrain.SampleHeight(eye) + terrain.GetPosition().y + 3f);
            var rotation = Quaternion.LookRotation(subject - eye);
            return new Pose(eye, rotation);
        }

        internal void SetDeskActive(bool active)
        {
            if (deskActive == active) return;
            deskActive = active;
            nextFeedRender = 0;
            if (!active)
            {
                StopFeed();
                ShowReserveScreen();
            }
        }

        /// <summary>The CCTV channel that watches <paramref name="sectorId"/>, or -1 when no channel does.</summary>
        internal static int ChannelForSector(string sectorId) => string.IsNullOrEmpty(sectorId) ? -1 : Array.IndexOf(ChannelSectors, sectorId);

        internal void PreviewChannel(int channel)
        {
            if (feedPanel.activeInHierarchy && !(towerScreen && towerScreen.gameObject.activeSelf)) SelectChannel(channel);
            else ShowReserveScreen(channel);
        }
        internal void ToggleDeskPower()
        {
            ApplyCameraPower(!powered);
        }

        private void ToggleDispatch()
        {
            var show = dispatchPanel.alpha < 1f;
            dispatchPanel.alpha = show ? 1f : 0f;
            dispatchPanel.interactable = show;
            dispatchPanel.blocksRaycasts = show;
            dispatchButtonLabel.SetLocalized(show ? "⟦common.hide_dispatch_controls⟧" : "⟦common.show_dispatch_controls⟧");
        }

        internal void Toggle() => TogglePanel(feedPanel, toggleButton, generalChannels);
        private void ToggleTower()
        {
            if (towerPanel && towerChannels != null && towerChannels.Length > 0)
                TogglePanel(towerPanel, towerToggle, towerChannels);
        }

        private void TogglePanel(GameObject panel, Button button, int[] available)
        {
            if (!deskActive || !rightMonitorFocused || !HasCameraAccess) return;
            if (panel.activeInHierarchy)
            {
                Close();
                return;
            }
            Close();
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
            var channel = Array.IndexOf(available, ActiveChannel) >= 0 ? ActiveChannel : available[0];
            SelectChannel(channel);
        }

        private void NextChannel() => StepChannel(1);

        private void StepChannel(int step)
        {
            var available = CurrentChannels;
            var active = Array.IndexOf(available, ActiveChannel);
            SelectChannel(available[(active + step + available.Length) % available.Length]);
        }

        private void SelectChannel(int channel)
        {
            if (!HasCameraAccess || feeds == null || Array.IndexOf(CurrentChannels, channel) < 0) return;
            ActiveChannel = channel;
            requestedChannel = powered && IsOpen ? channel : -1;
            var image = IsTowerPanelOpen ? towerImage : mainImage;
            image.enabled = powered;
            var hdReady = selectedFeedChannel == channel;
            image.texture = powered ? (hdReady || !feedRendered[channel] ? selectedFeed : feeds[channel]) : null;
            image.color = hdReady || feedRendered[channel] ? FeedTint() : Color.black;
            if (IsTowerPanelOpen)
            {
                RefreshCaptions();
                return;
            }

            var selectedIndex = Array.IndexOf(generalChannels, channel);
            var start = Mathf.Min(selectedIndex - selectedIndex % 4, Mathf.Max(0, generalChannels.Length - 4));
            for (var slot = 0; slot < previews.Length; slot++)
            {
                var index = start + slot;
                if (index >= selectedIndex) index++;
                var previewChannel = generalChannels[index % generalChannels.Length];
                previewChannels[slot] = previewChannel;
                previews[slot].enabled = powered;
                previewButtons[slot].interactable = powered;
                previews[slot].texture = powered && feedRendered[previewChannel] ? feeds[previewChannel] : null;
                previews[slot].color = feedRendered[previewChannel] ? Color.white : OperationsUi.Surface;
            }
            var offset = 1;
            for (var slot = 0; slot < channelStrip.Length && channelStrip[slot]; slot++)
            {
                var preview = -1;
                while (offset < generalChannels.Length)
                {
                    var candidate = generalChannels[(selectedIndex + offset++) % generalChannels.Length];
                    if (Array.IndexOf(previewChannels, candidate) >= 0) continue;
                    preview = candidate;
                    break;
                }
                channelStripChannels[slot] = preview;
                channelStripButtons[slot].gameObject.SetActive(preview >= 0);
                channelStripButtons[slot].interactable = powered;
                channelStrip[slot].texture = powered && preview >= 0 && feedRendered[preview] ? feeds[preview] : null;
                channelStrip[slot].color = powered && preview >= 0 && feedRendered[preview] ? Color.white : OperationsUi.Surface;
            }
            RefreshCaptions();
        }

        private void CycleFocus()
        {
            if (!powered || !HasCameraAccess || !IsOpen || events == null) return;
            events.Cycle(ActiveChannel);
            events.Poll(Time.unscaledTimeAsDouble);
            requestedChannel = ActiveChannel;
            RefreshCaptions();
        }

        private bool Alert(int channel) => powered && HasCameraAccess && events != null && events.HasAlert(channel);

        private void ThumbnailCaption(Text label, int channel)
        {
            if (channel < 0) { label.SetLocalized(""); return; }
            bool alert = Alert(channel);
            label.color = alert ? AlertInk : OperationsUi.Ink;
            label.SetLocalized(alert ? $"{channel+1:00} · {events.Title(channel)} · {ChannelName(channel)}"
                : $"{channel+1:00} · {ChannelName(channel)}");
        }

        private void RefreshCaptions()
        {
            if (IsTowerPanelOpen)
            {
                towerCaption.SetLocalized(ChannelTitle(ActiveChannel, selectedFeedChannel == ActiveChannel));
                return;
            }
            bool alert = Alert(ActiveChannel);
            mainCaption.color = alert ? AlertInk : OperationsUi.Ink;
            mainCaption.SetLocalized(ChannelTitle(ActiveChannel, selectedFeedChannel == ActiveChannel || feedRendered[ActiveChannel])
                + (alert ? $"    /    {events.Title(ActiveChannel)}   ·   {events.Detail(ActiveChannel)}" : ""));
            if (focusButton)
            {
                focusButton.gameObject.SetActive(alert);
                if (alert) OperationsUi.Caption(focusButton, events.ActionLabel(ActiveChannel));
            }
            for (var slot = 0; slot < channelStrip.Length && channelStripLabels[slot]; slot++)
                ThumbnailCaption(channelStripLabels[slot],channelStripChannels[slot]);
            for (var slot = 0; slot < previews.Length; slot++)
                ThumbnailCaption(previewCaptions[slot],previewChannels[slot]);
        }

        internal void RefreshAccess()
        {
            if (feeds == null) return;
            towerHalf = 0;
            if (towerScreen) ShowReserveScreen();
            toggleButton.gameObject.SetActive(HasCameraAccess);
            if (towerToggle) towerToggle.gameObject.SetActive(HasCameraAccess && towerChannels != null && towerChannels.Length > 0);
            if (powerButton) powerButton.gameObject.SetActive(HasCameraAccess);
            if (powerLabel) powerLabel.SetLocalized(powered ? "⟦common.camera_power_on⟧" : "⟦common.camera_power_off⟧");
            for (var i = 0; i < channels.Length; i++)
            {
                var image = channels[i].deskImage;
                if (!image) continue;
                image.enabled = powered && HasCameraAccess;
                image.texture = image.enabled ? feeds[i] : null;
                var strip = image.transform.parent && image.transform.parent.parent
                    ? image.transform.parent.parent.Find("Channel strip/Channel")?.GetComponent<Text>()
                    : null;
                if (strip) strip.SetLocalized($"{i + 1:00} · {ChannelName(i)}");
            }
            if (!HasCameraAccess) thermalMode = false;
            RefreshThermalVisuals();
            if (HasCameraAccess)
            {
                SelectChannel(Array.IndexOf(CurrentChannels, ActiveChannel) >= 0 ? ActiveChannel : CurrentChannels[0]);
                return;
            }
            Close();
            requestedChannel = -1;
            StopFeed();
            ClearImage(mainImage);
            ClearImage(towerImage);
            foreach (var preview in previews) ClearImage(preview);
            foreach (var preview in channelStrip) ClearImage(preview);
        }

        private void TogglePower()
        {
            if (!HasCameraAccess || !powerButton.gameObject.activeInHierarchy) return;
            ApplyCameraPower(!powered);
        }

        private void ApplyCameraPower(bool enabled)
        {
            if (powered == enabled) return;
            if (NorthDesk) northPowered = enabled;
            else southPowered = enabled;
            if (!enabled)
            {
                StopFeed();
                Array.Clear(feedRendered, 0, feedRendered.Length);
                selectedFeedChannel = -1;
            }
            if (feedPanel.activeSelf && HasCameraAccess)
                SelectChannel(ActiveChannel);
            if (powerLabel) powerLabel.SetLocalized(powered ? "⟦common.camera_power_on⟧" : "⟦common.camera_power_off⟧");
            for (int i = 0; i < channels.Length; i++)
            {
                var image = channels[i].deskImage;
                if (!image) continue;
                image.enabled = powered && HasCameraAccess;
                image.texture = image.enabled ? feeds[i] : null;
            }
            ResetPanorama();
            RefreshCameraScreen();
        }

        private void StopFeed()
        {
            if (!feedCamera) return;
            feedCamera.enabled = false;
            feedCamera.targetTexture = null;
        }

        private void RenderChannel(int channel, double now)
        {
            var mount = channels[channel].mount;
            if (!mount) return;
            var full = IsOpen && channel == ActiveChannel;
            feedCamera.transform.SetPositionAndRotation(mount.position, mount.rotation);
            feedCamera.fieldOfView = channels[channel].fieldOfView > 0f ? channels[channel].fieldOfView : defaultFieldOfView;
            feedCamera.farClipPlane = channels[channel].farClip > 0f ? channels[channel].farClip : standardFarClip;
            events?.Frame(feedCamera, channel, full, now);
            feedCamera.targetTexture = full ? selectedFeed : feeds[channel];
            feedCamera.aspect = 16f / 9f;
            feedCamera.enabled = true;
            nextFrameTimes[channel] = now + (full ? 1d / SelectedFeedFps : .75);
            if (full)
            {
                if (selectedFeedChannel == channel) return;
                selectedFeedChannel = channel;
                var image = IsTowerPanelOpen ? towerImage : mainImage;
                image.texture = selectedFeed;
                image.color = FeedTint();
                RefreshCaptions();
            }
            else if (!feedRendered[channel])
            {
                feedRendered[channel] = true;
                if (!IsOpen) return;
                for (var slot = 0; slot < previews.Length; slot++)
                {
                    if (previewChannels[slot] != channel) continue;
                    previews[slot].texture = feeds[channel];
                    previews[slot].color = Color.white;
                    ThumbnailCaption(previewCaptions[slot],channel);
                }
                for (var slot = 0; slot < channelStrip.Length && channelStrip[slot]; slot++)
                {
                    if (channelStripChannels[slot] != channel) continue;
                    channelStrip[slot].texture = feeds[channel];
                    channelStrip[slot].color = Color.white;
                }
            }
        }

        private Color FeedTint() => ThermalMode ? ThermalTint : Color.white;

        public void ToggleThermalMode()
        {
            if (!HasCameraAccess || !powered) return;
            thermalMode = !thermalMode;
            RefreshThermalVisuals();
            if (mainImage && (selectedFeedChannel == ActiveChannel || feedRendered[ActiveChannel]))
                mainImage.color = FeedTint();
            RefreshCaptions();
        }

        private void RefreshThermalVisuals()
        {
            if (!thermalButton) return;
            thermalButton.interactable = HasCameraAccess && powered;
            OperationsUi.Caption(thermalButton, ThermalMode ? "⟦surveillanceMonitor.thermal_on⟧" : "⟦surveillanceMonitor.thermal⟧");
            OperationsUi.Style(thermalButton, ThermalMode);
        }

        private static string ChannelName(int channel)
        {
            var sector = ChannelSectors[channel];
            if (sector == null) return OverviewChannelName;
            var name = OperationsUi.SectorNames[sector].Full;
            if (sector != ReserveSectors.ForestLake) return name;
            return name + (channel == ChannelForSector(sector) ? " · I" : " · II");
        }

        /// <summary>«КАМ 03 · Восточный кемпинг · СИГНАЛ»; no power or no rendered frame reads «НЕТ СИГНАЛА».</summary>
        private string ChannelTitle(int channel, bool rendered) =>
            $"⟦ui.cam¦{channel + 1:00}¦{ChannelName(channel)}¦{(powered && rendered ? (ThermalMode ? "⟦ui.thermal⟧" : "⟦ui.signal_988⟧") : "⟦ui.no_signal⟧")}⟧";

        // Times the feed camera's own render (main-thread CPU: culling, recording, submit). GPU time is not included.
        private void BeginTimedRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera != feedCamera) return;
            var target = camera.targetTexture;
            timedCost = target == selectedFeed ? selectedCost : Array.IndexOf(feeds, target) >= 0 ? thumbnailCost : null;
            if (timedCost != null) renderWatch.Restart();
        }

        private void EndTimedRender(ScriptableRenderContext context, Camera camera)
        {
            if (camera != feedCamera || timedCost == null) return;
            renderWatch.Stop();
            timedCost.Add(renderWatch.Elapsed.TotalMilliseconds);
            timedCost = null;
        }

        /// <summary>Clears the CCTV render-cost samples so a capture measures only its own window.</summary>
        internal void ResetFrameCost()
        {
            selectedCost = new RenderCost();
            thumbnailCost = new RenderCost();
        }

        /// <summary>
        /// Average and maximum CPU cost of CCTV renders since the last <see cref="ResetFrameCost"/>,
        /// one line for the selected HD feed and one for the thumbnails.
        /// </summary>
        internal string FrameCostReport() => LocalizationManager.Resolve(
            "⟦surveillanceMonitor.cctv_render_cost_main_thread⟧" +
            $"⟦surveillanceMonitor.selected_feed_x_up_to¦{SelectedFeedWidth}¦{SelectedFeedHeight}¦{SelectedFeedFps}¦{selectedCost}⟧" +
            $"⟦surveillanceMonitor.previews_x_every_s_per¦{PreviewFeedWidth}¦{PreviewFeedHeight}¦{thumbnailCost}⟧");
    }
}
