using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Monitor A2 as a recorder: an even 6×4 wall of every channel (the last cell is the recorder status), and one
    /// channel at a time at exactly 16:9 with an on-screen display: camera, sector, ● REC, timecode and signal state.
    /// The wall draws only thumbnails and the single view only its HD feed, so the two never compete for the camera.
    /// </summary>
    public sealed partial class SurveillanceMonitor
    {
        private sealed class WallTile
        {
            public int Channel;
            public Button Button;
            public RawImage Video;
            public Image Border;
            public Text Caption, NoSignal;
            public RectTransform Alert;
            public Text AlertText;
        }

        private const int WallColumns = 6;
        private const int WallRows = 4;
        private static readonly Vector2 WallTileSize = new(198f, 111.375f);
        private const float WallGap = 8f;
        private const float WallLeft = 24f;
        private const float WallTop = 72f;
        private static readonly Vector2 SingleFeedSize = new(1120f, 630f);
        private const float SingleFeedTop = 16f;

        private bool gridMode = true;
        private RectTransform wall, singleFeed;
        private WallTile[] wallTiles = Array.Empty<WallTile>();
        private Text wallClock, osdClock, osdSignal, statusSignal, statusAlerts;
        private Image wallRecDot, osdRecDot, statusRecDot;
        private Button prevButton, wallButton;
        private int clockSecond = -1;

        /// <summary>True while the wall of all channels is shown, false while one channel fills the monitor.</summary>
        internal bool ShowsWall => gridMode && feedPanel && feedPanel.activeInHierarchy;

        private void BuildWall(RectTransform recorder, RectTransform footer)
        {
            // Single view: the selected feed at exactly 16:9, the picture filling it edge to edge.
            singleFeed = (RectTransform)recorder.Find("Selected feed");
            PlaceRect(singleFeed, (1280f - SingleFeedSize.x) * .5f, SingleFeedTop, SingleFeedSize);
            for (var node = mainImage.transform; node && node != singleFeed; node = node.parent)
            {
                foreach (var fitter in node.GetComponents<AspectRatioFitter>()) fitter.enabled = false;
                Fill((RectTransform)node);
            }
            mainImage.uvRect = new Rect(0, 0, 1, 1);
            BuildOsd();

            // Wall: one tile per channel, then the recorder status in the remaining cell.
            wall = Rect(recorder, "Camera wall", Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(wall);
            var title = Label(wall, "⟦surveillanceMonitor.wall_title⟧", new Rect(WallLeft, 20, 300, 36), TypeScale.Heading, Ink, TextAnchor.MiddleLeft, FontRole.SemiBold);
            Label(wall, $"⟦surveillanceMonitor.wall_count¦{generalChannels.Length}⟧", new Rect(WallLeft + title.preferredWidth + Spacing.L, 23, 300, 30), TypeScale.Body, Muted);
            (wallRecDot, wallClock) = RecLine(wall, new Rect(1280 - WallLeft - 300, 22, 300, 32));
            wallTiles = new WallTile[generalChannels.Length];
            for (var i = 0; i < wallTiles.Length; i++) wallTiles[i] = BuildTile(i, generalChannels[i]);
            var cell = wallTiles.Length;
            if (cell < WallColumns * WallRows) BuildStatusCell(CellPosition(cell));

            // Footer: «‹ Пред.», «Все камеры», «След. ›» for the single view, right of the thermal button.
            prevButton = FooterButton(footer, "⟦surveillanceMonitor.prev⟧", -468, 110, () => StepChannel(-1));
            prevButton.gameObject.name = "Previous Camera-Button";
            wallButton = FooterButton(footer, "⟦surveillanceMonitor.all_cameras⟧", -310, 150, ShowWall);
            wallButton.gameObject.name = "Camera wall-Button";
            ApplyWallMode();
        }

        private static void PlaceRect(RectTransform rect, float x, float y, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = size;
        }

        private static Button FooterButton(RectTransform footer, string caption, float right, float width, Action click)
        {
            var button = Button(footer, caption, new Rect(0, 0, width, Spacing.ControlHeight), click);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(right, -4);
            return button;
        }

        private static Vector2 CellPosition(int cell) => new(
            WallLeft + cell % WallColumns * (WallTileSize.x + WallGap), WallTop + cell / WallColumns * (WallTileSize.y + WallGap));

        private static (Image Dot, Text Clock) RecLine(Transform parent, Rect bounds)
        {
            var clock = MonoLabel(parent, "", bounds, TypeScale.Body, Ink, TextAnchor.MiddleRight);
            var dot = StatusDot(parent, "REC", Vector2.up, new Vector2(bounds.x, -(bounds.y + bounds.height * .5f - 5)), 10, Danger);
            return (dot, clock);
        }

        private void BuildOsd()
        {
            // The scene's caption strip becomes the top of the on-screen display, inside the picture.
            var header = (RectTransform)mainCaption.transform.parent;
            header.SetParent(singleFeed, false);
            header.anchorMin = new Vector2(0, 1);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(.5f, 1);
            header.anchoredPosition = Vector2.zero;
            header.sizeDelta = new Vector2(0, 44);
            header.SetAsLastSibling();
            var shade = header.GetComponent<Image>();
            if (shade) shade.color = new Color(0, 0, 0, .5f);
            var caption = mainCaption.rectTransform;
            caption.anchorMin = Vector2.zero;
            caption.anchorMax = Vector2.one;
            caption.offsetMin = new Vector2(Spacing.L, 0);
            caption.offsetMax = new Vector2(-330, 0);
            mainCaption.alignment = TextAnchor.MiddleLeft;
            mainCaption.fontSize = TypeScale.BodyLarge;
            SetRole(mainCaption, FontRole.SemiBold);
            (osdRecDot, osdClock) = RecLine(header, new Rect(SingleFeedSize.x - Spacing.L - 300, 8, 300, 28));
            var signal = Card(singleFeed, "Signal", Vector2.up, new Vector2(Spacing.M, -(SingleFeedSize.y - Spacing.M - 26)), new Vector2(170, 26),
                new Color(0, 0, 0, .55f), Color.clear, Spacing.RadiusMonitor);
            osdSignal = Label(signal, "", new Rect(Spacing.S, 0, 154, 26), TypeScale.Caption, Ink, TextAnchor.MiddleLeft, FontRole.SemiBold);
            osdSignal.gameObject.name = "Signal state";
        }

        private WallTile BuildTile(int index, int channel)
        {
            var position = CellPosition(index);
            var card = Card(wall, $"Camera tile {channel + 1:00}", Vector2.up, new Vector2(position.x, -position.y), WallTileSize,
                Color.black, BorderSubtle, Spacing.RadiusMonitor);
            var tile = new WallTile { Channel = channel, Border = card.Find("Border").GetComponent<Image>() };
            var video = Rect(card, "Video", Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(video);
            video.offsetMin = video.offsetMax = Vector2.zero;
            tile.Video = video.gameObject.AddComponent<RawImage>();
            tile.Video.raycastTarget = false;
            tile.Video.material = previews.Length > 0 ? previews[0].material : null;
            card.Find("Border").SetAsLastSibling();
            tile.NoSignal = Label(card, "⟦surveillanceMonitor.no_signal⟧", new Rect(0, 0, WallTileSize.x, WallTileSize.y - 26),
                TypeScale.Body, Muted, TextAnchor.MiddleCenter);
            var bar = Rect(card, "Caption", Vector2.zero, Vector2.zero, new Vector2(0, 26));
            bar.anchorMax = Vector2.right;
            bar.pivot = Vector2.zero;
            var barFill = bar.gameObject.AddComponent<Image>();
            barFill.color = new Color(0, 0, 0, .55f);
            barFill.raycastTarget = false;
            tile.Caption = Label(bar, "", new Rect(Spacing.S, 0, WallTileSize.x - Spacing.L, 26), TypeScale.Caption, Ink, TextAnchor.MiddleLeft, FontRole.Medium);
            (tile.Alert, tile.AlertText) = Badge(card, "", new Rect(Spacing.S, Spacing.S, 180, 22), new Color(0, 0, 0, .65f), Warning);
            tile.Alert.gameObject.name = "Alert";
            tile.Button = card.gameObject.AddComponent<Button>();
            var surface = card.GetComponent<Image>();
            surface.raycastTarget = true;
            tile.Button.targetGraphic = surface;
            tile.Button.transition = Selectable.Transition.None;
            tile.Button.onClick.AddListener(() => OpenChannel(channel));
            tile.Caption.SetLocalized($"{channel + 1:00}   {ChannelName(channel)}");
            tile.Caption.resizeTextForBestFit = true;
            tile.Caption.resizeTextMaxSize = tile.Caption.fontSize;
            tile.Caption.resizeTextMinSize = 10;
            return tile;
        }

        private void BuildStatusCell(Vector2 position)
        {
            var card = Card(wall, "Recorder status", Vector2.up, new Vector2(position.x, -position.y), new Vector2(WallTileSize.x * 2 + WallGap, WallTileSize.y), Surface, BorderSubtle, Spacing.RadiusMonitor);
            Label(card, "⟦surveillanceMonitor.recorder⟧", new Rect(Spacing.L, Spacing.M, 260, 18), TypeScale.Caption, Muted, TextAnchor.MiddleLeft, FontRole.SemiBold);
            statusRecDot = StatusDot(card, "REC", Vector2.up, new Vector2(Spacing.L, -43), 10, Danger);
            Label(card, "⟦surveillanceMonitor.recording⟧", new Rect(Spacing.L + 18, 36, 250, 24), TypeScale.Body, Ink);
            statusSignal = Label(card, "", new Rect(Spacing.L, 62, 175, 24), TypeScale.Body, Ink);
            statusAlerts = Label(card, "", new Rect(200, 12, 194, 40), TypeScale.Body, Muted, TextAnchor.UpperLeft);
            Label(card, "⟦surveillanceMonitor.wall_hint⟧", new Rect(200, 56, 194, 48), TypeScale.Caption, Muted, TextAnchor.UpperLeft);
        }

        /// <summary>Opens one channel full screen (a wall tile, the A1 «Камера сектора», the captures).</summary>
        private void OpenChannel(int channel)
        {
            gridMode = false;
            ApplyWallMode();
            SelectChannel(channel);
        }

        private void ShowWall()
        {
            if (!feedPanel.activeInHierarchy) return;
            gridMode = true;
            requestedChannel = -1;
            ApplyWallMode();
        }

        /// <summary>
        /// One Esc step on monitor A2: the tower panorama and a single channel both go back to the wall.
        /// Returns false at the wall, where Esc belongs to the console (the menu).
        /// </summary>
        internal bool TryStepBack()
        {
            if (!rightMonitorFocused || !HasCameraAccess) return false;
            if (towerScreen && towerScreen.gameObject.activeSelf)
            {
                gridMode = true;
                ShowReserveScreen();
                return true;
            }
            if (!feedPanel.activeInHierarchy || gridMode) return false;
            ShowWall();
            return true;
        }

        private void ApplyWallMode()
        {
            if (!wall) return;
            wall.gameObject.SetActive(gridMode);
            singleFeed.gameObject.SetActive(!gridMode);
            foreach (var button in previewButtons) button.gameObject.SetActive(false);
            prevButton.gameObject.SetActive(!gridMode);
            nextButton.gameObject.SetActive(!gridMode);
            wallButton.gameObject.SetActive(!gridMode);
            if (thermalButton) thermalButton.gameObject.SetActive(!gridMode);
            if (gridMode && focusButton) focusButton.gameObject.SetActive(false);
            clockSecond = -1;
            RefreshWall();
        }

        private void RefreshWall()
        {
            if (!wall || !gridMode) return;
            var live = 0;
            foreach (var tile in wallTiles)
            {
                var rendered = powered && feedRendered[tile.Channel];
                if (rendered) live++;
                tile.Video.texture = rendered ? feeds[tile.Channel] : null;
                tile.Video.color = rendered ? Color.white : Color.black;
                tile.NoSignal.gameObject.SetActive(!rendered);
                var alert = Alert(tile.Channel);
                tile.Alert.gameObject.SetActive(alert);
                if (alert)
                {
                    tile.AlertText.SetLocalized(events.Title(tile.Channel));
                    tile.Alert.sizeDelta = new Vector2(Mathf.Min(WallTileSize.x - Spacing.L, tile.AlertText.preferredWidth + Spacing.L), tile.Alert.sizeDelta.y);
                    tile.AlertText.rectTransform.sizeDelta = new Vector2(tile.Alert.sizeDelta.x - 12, tile.AlertText.rectTransform.sizeDelta.y);
                }
                tile.Border.color = alert ? Warning : BorderSubtle;
                tile.Button.interactable = powered;
            }
            if (!statusSignal) return;
            statusSignal.SetLocalized($"⟦surveillanceMonitor.signal_of¦{live}¦{wallTiles.Length}⟧");
            var alerts = wallTiles.Where(tile => Alert(tile.Channel)).Select(tile => $"{tile.Channel + 1:00}").ToArray();
            statusAlerts.SetLocalized(alerts.Length == 0 ? "⟦surveillanceMonitor.no_alerts⟧" : $"⟦surveillanceMonitor.alerts¦{string.Join(", ", alerts)}⟧");
            statusAlerts.color = alerts.Length == 0 ? Muted : Warning;
        }

        /// <summary>Timecode, blinking ● REC and the signal line; text changes once a second.</summary>
        private static void SetBlink(Graphic dot, bool on)
        {
            if (dot && dot.enabled != on) dot.enabled = on;
        }

        private static void PlaceClock(Graphic dot, Text clock, string stamp)
        {
            clock.text = stamp;
            // The dot sits just left of the right-aligned «REC», whatever the font's width.
            var right = clock.rectTransform.anchoredPosition.x + clock.rectTransform.sizeDelta.x;
            dot.rectTransform.anchoredPosition = new Vector2(right - clock.preferredWidth - 16, dot.rectTransform.anchoredPosition.y);
        }

        private void UpdateOsd()
        {
            if (!wall || !feedPanel.activeInHierarchy) return;
            var blink = powered && Time.unscaledTime % 1f < .6f;
            SetBlink(wallRecDot, blink);
            SetBlink(osdRecDot, blink);
            SetBlink(statusRecDot, blink);
            var now = DateTime.Now;
            if (now.Second == clockSecond) return;
            clockSecond = now.Second;
            var stamp = $"REC   {now:dd.MM.yyyy   HH:mm:ss}";
            PlaceClock(wallRecDot, wallClock, stamp);
            PlaceClock(osdRecDot, osdClock, stamp);
            var rendered = powered && (selectedFeedChannel == ActiveChannel || feedRendered[ActiveChannel]);
            osdSignal.SetLocalized(!rendered ? "⟦surveillanceMonitor.no_signal⟧" : ThermalMode ? "⟦surveillanceMonitor.thermal⟧" : "⟦surveillanceMonitor.signal_ok⟧");
            osdSignal.color = rendered ? Ink : Warning;
            RefreshWall();
        }
    }
}
