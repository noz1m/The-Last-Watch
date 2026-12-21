using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    internal sealed class SecurityDashboard
    {
        private static readonly string[] Pages = {
            "⟦securityDashboard.motion_sensors⟧", "⟦operationsConsole.teams⟧", "⟦securityDashboard.perimeter_fence⟧", "⟦securityDashboard.events⟧", "⟦securityDashboard.event_log⟧",
            "⟦securityDashboard.thermal_scan⟧", "⟦securityDashboard.acoustic_sensors⟧", "⟦securityDashboard.perimeter_breaches⟧", "SOS"
        };
        private static readonly string[] Icons = { "⊙", "▦", "▥", "◆", "≡", "◈", "≈", "◇", "!" };
        internal static readonly (string Id, string Code, string Anchor)[] Sectors = {
            (ReserveSectors.NorthernWetlands,"A1","sector-north"), (ReserveSectors.SouthernForest,"C2","sector-south"),
            (ReserveSectors.SharedBorder,"B2","sector-border"), (ReserveSectors.EastCampground,"A3","Camp_LakesideCamp"),
            (ReserveSectors.WestAccessRoad,"B1","Reserve West Gate"), (ReserveSectors.RangerBase,"B3","Park Ranger SUV"),
            (ReserveSectors.FireStation,"C1","01 Emergency Services Base"), (ReserveSectors.ForestLake,"C3","Camp_ForestLakeCamp"),
            (ReserveSectors.RiverValley,"A2","Camp_RiverValleyCamp")
        };
        private static readonly Vector2[] LabelSpots =
        {
            new(0f, .04f), new(0f, -.04f), new(-.05f, 0f), new(.05f, 0f), new(0f, .09f), new(0f, -.09f),
            new(-.05f, .05f), new(.05f, .05f), new(-.05f, -.05f), new(.05f, -.05f)
        };
        private static readonly Vector2 LabelSize = new(.045f, .06f); // a 52x26 marker in map units
        private static readonly Color MotionRed = new Color32(235, 64, 52, 255);
        private static readonly Color HeatYellow = new Color32(255, 210, 64, 255);
        private readonly RectTransform layer, frame, sidebar, settings, mapPanel, viewport;
        private readonly bool fullScreen, deskMap;
        private readonly MapMarkers pins;
        private readonly Button pinLayerButton;
        private readonly Text coordinates;
        private readonly List<MapMarkerInput> inputs = new();
        private readonly Button toolsButton, pinButton, removeButton;
        private readonly Text roleLabel, scaleText, duty;
        private bool toolsVisible, placingPin;
        private readonly RectTransform zoomControls;
        private MapMarkers.Marker selectedPin;
        private readonly GameCompositionRoot root;
        private readonly IncidentEffects effects;
        private readonly TowerTrackingNetwork tracking;
        private readonly ReserveInfrastructure infrastructure;
        private readonly Terrain terrain;
        private readonly Dictionary<string, (string Code, Vector2 Position)> sites = new();
        private readonly List<TowerTrackingNetwork.Sensor> sensors = new();
        private readonly List<TowerTrackingNetwork.Contact> contacts = new();
        private readonly List<Button> markers = new();
        private readonly List<(Vector2 Position, string Label, string Detail, Color Color, MapMarkers.Marker Item)> data = new();
        private readonly Button[] nav = new Button[Pages.Length];
        private readonly Text pageTitle, readout, selected, mapStatus, brightnessStatus;
        private readonly RawImage map;
        private readonly RectTransform markerLayer;
        private readonly SecurityMapGraphic overlay;
        private readonly Button gridButton, borderButton, sensorButton, eventButton, filterButton, coverageButton;
        private bool perimeterEnabled = true;
        private bool showSensors = true, showEvents = true, contactOnly, coverage = true;
        private float brightness = .88f;
        private int page;
        private bool sensorMap;
        private string selection;
        internal bool IsOpen => layer.gameObject.activeSelf;

        internal SecurityDashboard(Transform parent, GameCompositionRoot game, TowerTrackingNetwork network,
            ReserveInfrastructure gates, Terrain ground, Texture chart, MapMarkers annotations, System.Action close, bool deskMonitor = false, bool fullScreen = false, System.Action expand = null, bool deskMap = false)
        {
            this.fullScreen = fullScreen;
            this.deskMap = deskMap;
            root = game;
            effects = game.GetComponent<IncidentEffects>();
            tracking = network;
            infrastructure = gates;
            terrain = ground;
            pins = annotations;
            layer = Rect(parent, deskMonitor ? "⟦securityDashboard.security_monitor⟧" : "⟦securityDashboard.security_dashboard⟧", Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(layer);
            layer.gameObject.AddComponent<Image>().color = new Color32(6, 15, 16, 255);
            frame = Rect(layer, "⟦securityDashboard.workspace⟧", new Vector2(.5f,.5f), Vector2.zero, new Vector2(1280,720));
            var header = Panel(frame, "⟦securityDashboard.header⟧", Vector2.up, new Vector2(20, -16), new Vector2(1240, 61));
            Label(header, fullScreen ? "⟦operationsConsole.reserve_map⟧" : "⟦securityDashboard.security_dashboard⟧", new Rect(16, 8, 282, 42), 24, Ink);
            roleLabel = Label(header, "", new Rect(306, 11, 255, 36), 15, Accent);
            duty = Label(header, "", new Rect(570, 11, 135, 36), 14, Accent, TextAnchor.MiddleCenter);
            var back = Button(header, deskMonitor ? "⟦securityDashboard.dispatch⟧" : "⟦securityDashboard.close⟧", new Rect(1090, 11, 136, 36), close);
            Caption(back, deskMap ? "⟦map.console⟧" : "⟦securityDashboard.back_esc⟧");
            if (deskMap) layer.name = "Left tactical display";

            if (fullScreen)
            {
                toolsButton = Button(header, "⟦securityDashboard.map_layers⟧", new Rect(720, 11, 116, 36), () =>
                {
                    toolsVisible = !toolsVisible;
                    LayoutMap();
                    Refresh();
                });
                pinButton = Button(header, "⟦securityDashboard.new_pin⟧", new Rect(844, 11, 116, 36), () =>
                {
                    placingPin = !placingPin;
                    PositionMap();
                });
                removeButton = Button(header, "⟦securityDashboard.delete_pin⟧", new Rect(968, 11, 114, 36), () =>
                {
                    if (selectedPin == null) return;
                    pins.Remove(selectedPin);
                    selectedPin = null;
                    selection = null;
                    Refresh();
                });
            }
            else if (expand != null)
                Button(header, "⟦operationsConsole.expand_map⟧", new Rect(930, 11, 152, 36), expand, true);
            sidebar = Panel(frame, "⟦operationsConsole.navigation⟧", Vector2.up, new Vector2(20, -92), new Vector2(222, 603));
            Label(sidebar, "⟦securityDashboard.monitoring⟧", new Rect(14, 10, 190, 28), 15, Accent);
            for (var i = 0; i < Pages.Length; i++)
            {
                var index = i;
                nav[i] = Button(sidebar, Icons[i] + "   " + Pages[i], new Rect(10, 48 + 49 * i, 202, 42),
                    () =>
                    {
                        page = index;
                        sensorMap = false;
                        selection = null;
                        if (deskMap && !toolsVisible) { toolsVisible = true; LayoutMap(); }
                        Refresh();
                    });
                var caption = nav[i].GetComponentInChildren<Text>();
                caption.alignment = TextAnchor.MiddleLeft;
                caption.resizeTextMaxSize = 15;
            }
            

            settings = Panel(frame, "⟦securityDashboard.display_settings⟧", Vector2.up, new Vector2(257, -92), new Vector2(306, 603));
            Label(settings, "⟦securityDashboard.display_settings_846⟧", new Rect(14, 10, 278, 34), 19, Ink);
            Label(settings, "⟦securityDashboard.map_brightness⟧", new Rect(14, 50, 274, 23), 13, Muted);
            brightnessStatus = Label(settings, "", new Rect(107, 76, 158, 33), 16, Ink);
            Button(settings, "−", new Rect(14, 77, 38, 32), () => AdjustBrightness(-.1f));
            Button(settings, "+", new Rect(57, 77, 38, 32), () => AdjustBrightness(.1f));
            Label(settings, "⟦securityDashboard.map_layers_848⟧", new Rect(14, 122, 274, 25), 13, Muted);
            gridButton = Button(settings, "", new Rect(14, 153, 135, 33), () => { overlay.ShowGrid = !overlay.ShowGrid; Refresh(); });
            borderButton = Button(settings, "", new Rect(157, 153, 135, 33), () => { perimeterEnabled = !perimeterEnabled; Refresh(); });
            sensorButton = Button(settings, "", new Rect(14, 191, 135, 33), () => { showSensors = !showSensors; Refresh(); });
            eventButton = Button(settings, "", new Rect(157, 191, 135, 33), () => { showEvents = !showEvents; Refresh(); });
            Label(settings, "⟦securityDashboard.sensor_display⟧", new Rect(14, 235, 274, 25), 13, Muted);
            filterButton = Button(settings, "", new Rect(14, 266, 278, 33), () => { contactOnly = !contactOnly; Refresh(); });
            coverageButton = Button(settings, "⟦securityDashboard.radii⟧", new Rect(14, 304, 135, 33),
                () => { coverage = !coverage; Refresh(); });
            pinLayerButton = Button(settings, "", new Rect(157, 304, 135, 33), () =>
            {
                pins.SetVisible(MapMarkers.User, !pins.Visible(MapMarkers.User));
                selectedPin = null;
                selection = null;
                Refresh();
            });
            pageTitle = Label(settings, "", new Rect(14, 351, 278, 27), 16, Accent);
            readout = Label(settings, "", new Rect(14, 384, 278, 196), 13, Ink, TextAnchor.UpperLeft);

            mapPanel = Panel(frame, "⟦securityDashboard.tactical_map⟧", Vector2.up, new Vector2(578, -92), new Vector2(682, 603));
            Label(mapPanel, "⟦securityDashboard.tactical_map_n⟧", new Rect(14, 11, 206, 35), 17, Ink);
            coordinates = Label(mapPanel, "", new Rect(224, 11, 258, 35), 15, Accent, TextAnchor.MiddleCenter);
            zoomControls = Rect(mapPanel, "⟦securityDashboard.zoom⟧", Vector2.one, new Vector2(-14, -12), new Vector2(147, 32));
            Button(zoomControls, "−", new Rect(0, 0, 37, 32), () => overlay.SetZoom(overlay.Zoom - .25f));
            Button(zoomControls, "+", new Rect(42, 0, 37, 32), () => overlay.SetZoom(overlay.Zoom + .25f));
            Button(zoomControls, "⟦securityDashboard.reset⟧", new Rect(84, 0, 63, 32), () => overlay.ResetView());
            viewport = Rect(mapPanel, "⟦operationsConsole.map_area⟧", Vector2.up, new Vector2(14, -53), new Vector2(654, 464));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color32(13, 24, 30, 255);
            var center = new Vector2(.5f, .5f);
            map = Rect(viewport, "⟦operationsConsole.reserve_map⟧", center, Vector2.zero, viewport.sizeDelta).gameObject.AddComponent<RawImage>();
            map.texture = chart;
            map.raycastTarget = false;
            header.GetComponent<Image>().color = new Color32(12, 26, 27, 255);
            sidebar.GetComponent<Image>().color = new Color32(11, 24, 25, 255);
            mapPanel.GetComponent<Image>().color = new Color32(11, 24, 25, 255);
            settings.GetComponent<Image>().color = new Color32(14, 29, 29, 255);
            overlay = Rect(viewport, "⟦securityDashboard.grid_and_perimeter⟧", center, Vector2.zero, viewport.sizeDelta).gameObject.AddComponent<SecurityMapGraphic>();
            overlay.BindChart(map);
            overlay.WorldWidth = terrain.terrainData.size.x;
            overlay.Extent = new Vector2(overlay.WorldWidth, terrain.terrainData.size.z);
            overlay.CursorMoved = m => coordinates.text = m.HasValue
                ? $"X {m.Value.x:F2}    Y {m.Value.y:F2}" : "";
            scaleText = Label(viewport, "", new Rect(0, 0, 128, 20), 13, Ink, TextAnchor.MiddleRight);
            scaleText.rectTransform.anchorMin = scaleText.rectTransform.anchorMax = scaleText.rectTransform.pivot = Vector2.right;
            scaleText.rectTransform.anchoredPosition = new Vector2(-18, 22);
            var scaleShadow = scaleText.gameObject.AddComponent<Shadow>();
            scaleShadow.effectColor = Color.black;
            markerLayer = Rect(overlay.transform, "⟦securityDashboard.pins⟧", center, Vector2.zero, viewport.sizeDelta);
            overlay.ViewChanged = () => { if (IsOpen) MoveView(); };
            overlay.MapClicked = position =>
            {
                if (!fullScreen) return;
                pins.SetVisible(MapMarkers.User, true);
                selectedPin = pins.AddMarker(position.x, position.y);
                selection = PinDescription(position);
                placingPin = false;
                Refresh();
            };
            selected = Label(mapPanel, "", new Rect(14, 522, 650, 36), 14, Ink);
            mapStatus = Label(mapPanel, "", new Rect(14, 560, 650, 29), 12, Muted);
            var help = Label(mapPanel,"",new Rect(14,581,650,20),13,Accent);
            OperationsConsole.Hover(back,help,"⟦securityDashboard.close_map_and_return_to⟧");
            OperationsConsole.Hover(gridButton,help,"⟦securityDashboard.toggle_sector_grid⟧");
            OperationsConsole.Hover(filterButton,help,"⟦securityDashboard.filter_sensors_by_motion⟧");
            if (pinButton) OperationsConsole.Hover(pinButton,help,"⟦securityDashboard.choose_a_location_for_a⟧");
            foreach (var s in Sectors)
            {
                var landmark = GameObject.Find(s.Anchor);
                if (landmark) sites.Add(s.Id, (s.Code, Normalize(landmark.transform.position)));
            }
            layer.gameObject.SetActive(false);
        }

        /// <summary>
        /// Tower B «Датчики»: the same map with every layer on (motion, heat, gates and fence, SOS) plus heat and
        /// fence-breach markers and a short summary with incoming SOS beside the map. Any page button leaves it.
        /// </summary>
        internal void ShowSensorMap(bool on)
        {
            sensorMap = on;
            if (on)
            {
                page = 0;
                selection = null;
                showSensors = showEvents = perimeterEnabled = true;
                contactOnly = false;
            }
            Refresh();
        }

        internal void SetOpen(bool open)
        {
            var visible = open && (fullScreen || tracking.CanRead);
            if (IsOpen == visible) return;
            layer.gameObject.SetActive(visible);
            if (visible)
            {
                LayoutMap();
                Refresh();
            }
            else { placingPin = false; hovered = -1; }
        }

        private void LayoutMap()
        {
            var coordinator = tracking.CanRead;
            sidebar.gameObject.SetActive(coordinator && (deskMap || !fullScreen || toolsVisible));
            settings.gameObject.SetActive(!fullScreen || toolsVisible);
            var left = !fullScreen || toolsVisible ? (coordinator ? 578 : 341) : deskMap && coordinator ? 257 : 20;
            settings.anchoredPosition = new Vector2(coordinator ? 257 : 20, -92);
            mapPanel.anchoredPosition = new Vector2(left, -92);
            mapPanel.sizeDelta = new Vector2(1260 - left, 603);
            viewport.sizeDelta = new Vector2(mapPanel.sizeDelta.x - 28, 464);
            selected.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewport.sizeDelta.x);
            mapStatus.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, viewport.sizeDelta.x);
            overlay.rectTransform.sizeDelta = viewport.sizeDelta;
            overlay.SetZoom(overlay.Zoom);
            markerLayer.sizeDelta = viewport.sizeDelta;
        }

        private string PinDescription(Vector2 position)
        {
            return $"⟦securityDashboard.pin_east_m_north_m¦{position.x:F2}¦{position.y:F2}⟧";
        }

        private void AdjustBrightness(float amount)
        {
            brightness = Mathf.Clamp(brightness + amount, .35f, 1);
            PositionMap();
        }

        private Vector2 Normalize(Vector3 world)
        {
            var p = world - terrain.GetPosition();
            var size = terrain.terrainData.size;
            return new Vector2(p.x / size.x, p.z / size.z);
        }

        internal void Refresh()
        {
            if (!IsOpen) return;
            var coordinator = tracking.CanRead;
            if (deskMap && sidebar.gameObject.activeSelf != coordinator) LayoutMap();
            if (!fullScreen && !coordinator) { SetOpen(false); return; }
            roleLabel.SetLocalized(coordinator ? "⟦securityDashboard.tower_b_coordinator⟧" : "⟦securityDashboard.tower_a_observer⟧");
            borderButton.gameObject.SetActive(coordinator);
            sensorButton.gameObject.SetActive(coordinator);
            filterButton.gameObject.SetActive(coordinator);
            coverageButton.gameObject.SetActive(coordinator);
            overlay.ShowPerimeter = (coordinator || deskMap) && perimeterEnabled;
            var area = layer.rect.size;
            var fit = Mathf.Min(area.x / 1280f, area.y / 720f);
            if (fit > 0) frame.localScale = Vector3.one * fit;
            tracking.CopySensors(sensors);
            tracking.CopyContacts(contacts);
            var incidents = root.Incidents.VisibleTo(coordinator ? TowerId.South : TowerId.North).Where(i => i.Status != IncidentStatus.Resolved).ToArray();
            var requests = root.Assistance.Requests.Where(r => r.Status == AssistanceRequestStatus.Requested &&
                r.TargetTower == TowerId.South).ToArray();
            var owner = coordinator ? TowerId.South : TowerId.North;
            int available = 0, total = 0;
            foreach (var unit in root.Patrols.Units)
            {
                if (unit.Owner != owner) continue;
                total++;
                if (unit.Status == PatrolUnitStatus.Available) available++;
            }
            duty.SetLocalized($"⟦map.teams¦{available}¦{total}⟧");
            data.Clear();
            if (coordinator && showSensors)
            {
                foreach (var sensor in sensors)
                {
                    var count = contacts.Count(c => c.SensorId == sensor.Id);
                    if (contactOnly && count == 0) continue;
                    var label = $"⟦securityDashboard.contacts¦{sensor.Id}¦{count}⟧" + (coverage ? $"⟦securityDashboard.radius_m¦{sensor.Radius:F0}⟧" : "");
                    Add(Normalize(sensor.Position), "⊙", label, count > 0 ? Warning : Accent);
                }
                foreach (var contact in contacts)
                    Add(Normalize(contact.Position), "●", $"⟦securityDashboard.motion¦{contact.TargetId}¦{contact.SensorId}⟧", MotionRed);
            }
            if (coordinator && overlay.ShowPerimeter)
            {
                for (var i = 0; i < 2; i++)
                    Add(Normalize(infrastructure.GatePosition(i)), "▥",
                        $"⟦ui.gate¦{(i == 0 ? "⟦observationPanelController.north⟧" : "⟦observationPanelController.west⟧")}¦{(infrastructure.IsOpen(i) ? "⟦ui.open⟧" : "⟦ui.closed⟧")}⟧",
                        infrastructure.IsOpen(i) || !sensorMap ? Warning : Accent);
                if (sensorMap)
                    foreach (var incident in incidents.Where(i => i.Type == IncidentType.FenceBreach))
                        if (sites.TryGetValue(incident.SectorId, out var site))
                            Add(site.Position + new Vector2(.017f, -.02f), "◇", $"⟦securityDashboard.fence_breach_sector¦{site.Code}⟧", MotionRed);
            }
            if (showEvents)
            {
                // One «!» per sector («! ×N» when several calls share it), so equal markers never stack.
                foreach (var calls in incidents.GroupBy(i => i.SectorId))
                    if (sites.TryGetValue(calls.Key, out var site))
                    {
                        var first = calls.First();
                        var count = calls.Count();
                        Add(FreeSpot(site.Position), count > 1 ? $"! ×{count}" : "!", count > 1
                            ? $"⟦ui.calls_sector¦{count}¦{site.Code}¦{string.Join(", ", calls.Select(i => IncidentTypeName(i.Type)))}⟧"
                            : $"⟦ui.sector¦{(first.IsPublished ? "" : "⟦ui.signal⟧")}¦{IncidentTypeName(first.Type)}¦{site.Code}¦{PriorityName(first.Priority)}¦{IncidentStatusName(first)}⟧",
                            coordinator ? MotionRed : Warning);
                    }
                if (coordinator && page == 1)
                    foreach (var unit in root.Patrols.Units.Where(unit => unit.Status == PatrolUnitStatus.Dispatched))
                    {
                        var assignment = incidents.FirstOrDefault(incident => incident.Id == unit.AssignmentId);
                        if (assignment != null && sites.TryGetValue(assignment.SectorId, out var destination))
                            Add(FreeSpot(destination.Position), "▦",
                                $"⟦securityDashboard.destination_s¦{unit.Id}¦{destination.Code}¦{unit.TravelRemaining.TotalSeconds:F0}⟧", Accent);
                    }
                foreach (var request in coordinator ? requests : requests.Take(0))
                {
                    var incident = incidents.FirstOrDefault(i => i.Id == request.IncidentId);
                    if (incident != null && sites.TryGetValue(incident.SectorId, out var site))
                        Add(FreeSpot(site.Position), "SOS", $"⟦securityDashboard.sos_sector¦{site.Code}¦{IncidentTypeName(incident.Type)}⟧", new Color32(255, 136, 128, 255));
                }
            }
            // Fire encounters are the simulated heat sources. The detector reports one threshold crossing per sector.
            if (coordinator && showSensors && sensorMap)
                foreach (var sectorId in HeatSectors(incidents, effects))
                    if (sites.TryGetValue(sectorId, out var site))
                        Add(FreeSpot(site.Position), "⟦securityDashboard.ir⟧", $"⟦securityDashboard.ir_above_threshold¦{site.Code}⟧", HeatYellow);
            if (fullScreen)
            {
                Add(new Vector2(.48f, .55f), "⟦securityDashboard.hq⟧", "⟦securityDashboard.central_hub⟧", Ink);
                Add(new Vector2(.72f, .85f), "⟦securityDashboard.lake⟧", "⟦securityDashboard.north_lake⟧", new Color32(173, 218, 232, 255));
                Add(new Vector2(.53f, .30f), "⟦securityDashboard.lake⟧", "⟦operationsUi.forest_lake⟧", new Color32(173, 218, 232, 255));
            }
            if (overlay.ShowGrid) AddSectorLabels();
            foreach (var pin in pins.Items)
                if (pins.Visible(pin.Layer))
                    data.Add((overlay.ToUV(pin.Point), pin.Symbol, pin.Tooltip ?? PinDescription(pin.Point), pin.Tint, pin));
            if (selectedPin != null)
            {
                if (!pins.Items.Contains(selectedPin) || !pins.Visible(selectedPin.Layer)) selectedPin = null;
                selection = selectedPin == null ? null : selectedPin.Tooltip ?? PinDescription(selectedPin.Point);
            }
            Caption(pinLayerButton, ToggleLabel("⟦securityDashboard.pins⟧", pins.Visible(MapMarkers.User)));
            for (var i = 0; i < nav.Length; i++)
            {
                Style(nav[i], i == page);
                if (i == 8)
                {
                    var palette = nav[i].colors;
                    palette.normalColor = new Color32(i == page ? (byte)128 : (byte)94, 36, 42, 255);
                    palette.highlightedColor = new Color32(147, 49, 54, 255);
                    nav[i].colors = palette;
                }
            }
            Caption(gridButton, ToggleLabel("⟦securityDashboard.sectors⟧", overlay.ShowGrid));
            Caption(borderButton, ToggleLabel("⟦securityDashboard.perimeter⟧", overlay.ShowPerimeter));
            Caption(sensorButton, ToggleLabel("⟦operationsConsole.sensors⟧", showSensors));
            Caption(eventButton, ToggleLabel("⟦securityDashboard.events⟧", showEvents));
            Caption(filterButton, contactOnly ? "⟦operationsWorkspace.show_all_sensors⟧" : "⟦securityDashboard.motion_only⟧");
            Caption(coverageButton, ToggleLabel("⟦securityDashboard.show_radius_in_card⟧", coverage));
            pageTitle.SetLocalized(!coordinator ? "⟦securityDashboard.pins_888⟧" : sensorMap ? "⟦securityDashboard.sensors_summary⟧" : Pages[page]);
            string Area(string id) => id != null && SectorNames.TryGetValue(id,out var sector) ? sector.Short : id;
            readout.SetLocalized(!coordinator ? Lines(pins.Items.Where(p => pins.Visible(p.Layer)).Select(p => p.Tooltip ?? PinDescription(p.Point)), "⟦securityDashboard.no_pins_yet⟧") : sensorMap ? SensorSummary(incidents, requests) : page switch
            {
                0 => Lines(sensors.Where(s => !contactOnly || contacts.Any(c => c.SensorId == s.Id))
                    .Select(s => $"⟦securityDashboard.contacts_891¦{s.Id}¦{contacts.Count(c => c.SensorId == s.Id)}⟧" + (coverage ? $"⟦securityDashboard.m¦{s.Radius:F0}⟧" : "")), "⟦securityDashboard.no_matching_sensors⟧"),
                1 => Lines(root.Patrols.Units.Where(u => u.Status == PatrolUnitStatus.Dispatched)
                    .Select(u => $"⟦securityDashboard.s¦{u.Id}¦{u.AssignmentId}¦{u.TravelRemaining.TotalSeconds:F0}⟧"), "⟦securityDashboard.no_teams_en_route⟧"),
                2 => $"⟦ui.north_gate_nwest_gate_n¦{(infrastructure.IsOpen(0) ? "⟦ui.open⟧" : "⟦ui.closed⟧")}¦{(infrastructure.IsOpen(1) ? "⟦ui.open⟧" : "⟦ui.closed⟧")}⟧",
                3 => Lines(incidents.Select(i => $"{Area(i.SectorId)} · {IncidentTypeName(i.Type)}"), "⟦securityDashboard.no_active_events⟧"),
                4 => Lines(root.IncidentService.EventLog.Records.Reverse().Select(e => $"#{e.Sequence} · {Area(e.SectorId)} · {EventName(e.Type)}"), "⟦securityDashboard.no_entries_yet⟧"),
                5 => HeatReadout(incidents, id => sites.TryGetValue(id, out var site) ? site.Code : id, effects),
                6 => "⟦securityDashboard.no_acoustic_sensors_connected⟧",
                7 => Lines(incidents.Where(i => i.Type == IncidentType.FenceBreach).Select(i => $"⟦securityDashboard.fence_breach¦{Area(i.SectorId)}⟧"), "⟦securityDashboard.no_fence_breaches⟧"),
                _ => Lines(requests.Select(r => $"{Tower(r.RequestingTower)} → {Tower(r.TargetTower)} · {r.IncidentId}"), "⟦securityDashboard.no_active_sos_requests⟧")
            });
            PositionMap();
        }

        private static string Tower(TowerId tower) =>
            tower == TowerId.North ? "⟦securityDashboard.a⟧" : "⟦securityDashboard.b⟧";

        private string SensorSummary(Incident[] incidents, AssistanceRequest[] requests)
        {
            string Code(string sectorId) => sites.TryGetValue(sectorId, out var site) ? site.Code : sectorId;
            var breaches = incidents.Where(i => i.Type == IncidentType.FenceBreach).Select(i => Code(i.SectorId)).ToArray();
            return $"⟦securityDashboard.motion_n¦{contacts.Count}⟧" +
                   HeatReadout(incidents, Code, effects) + "\n" +
                   $"⟦ui.gates_n_w_n¦{(infrastructure.IsOpen(0) ? "⟦ui.open⟧" : "⟦ui.closed⟧")}¦{(infrastructure.IsOpen(1) ? "⟦ui.open⟧" : "⟦ui.closed⟧")}⟧" +
                   $"⟦ui.fence_n_n¦{(breaches.Length == 0 ? "⟦ui.intact⟧" : "⟦ui.breach⟧" + string.Join(", ", breaches))}⟧" +
                   "⟦securityDashboard.sos_incoming_requests_n⟧" + string.Join("\n", requests.Take(4).Select(r =>
                   {
                       var incident = incidents.FirstOrDefault(i => i.Id == r.IncidentId);
                       return $"{Tower(r.RequestingTower)} → {Tower(r.TargetTower)} · {(incident == null ? r.IncidentId : Code(incident.SectorId) + " · " + IncidentTypeName(incident.Type))}";
                   }).DefaultIfEmpty("⟦securityDashboard.no_requests⟧"));
        }

        private static IEnumerable<string> HeatSectors(IEnumerable<Incident> incidents, IncidentEffects effects) => incidents
            .Where(incident => incident.Type == IncidentType.Fire && incident.Status != IncidentStatus.Resolved &&
                (!effects || !effects.Extinguished(incident)))
            .Select(incident => incident.SectorId)
            .Distinct();

        internal static string HeatReadout(IEnumerable<Incident> incidents, Func<string, string> sectorName, IncidentEffects effects = null) =>
            Lines(HeatSectors(incidents, effects).Select(id =>
            {
                int count = effects ? effects.BurningPoints(id) : 1;
                return $"⟦securityDashboard.ir_above_threshold_912¦{sectorName(id)}⟧" + (count > 1 ? $" ×{count}" : "");
            }), "⟦securityDashboard.ir_within_threshold⟧");

        internal static string EventName(GameEventType type) => type switch
        {
            GameEventType.IncidentReported => "⟦securityDashboard.signal_received⟧",
            GameEventType.UnitAssigned => "⟦securityDashboard.team_dispatched⟧",
            GameEventType.IncidentEscalated => "⟦securityDashboard.conditions_worsened⟧",
            GameEventType.IncidentResolved => "⟦securityDashboard.incident_closed⟧",
            GameEventType.UnitArrived => "⟦securityDashboard.team_arrived⟧",
            _ => type.ToString()
        };

        private static string ToggleLabel(string label, bool active) => (active ? "✓  " : "·  ") + label;
        private static string Lines(IEnumerable<string> lines, string empty) =>
            string.Join("\n", lines.Take(7).DefaultIfEmpty(empty));

        /// <summary>
        /// Adds one code label per sector, placed at the first spot around its landmark that no other marker
        /// (gate, sensor, incident, HQ, lake or earlier sector) already occupies, so all nine stay readable.
        /// </summary>
        private void AddSectorLabels()
        {
            foreach (var site in sites)
            {
                var status = root.Sectors.Sectors.FirstOrDefault(s => s.Id == site.Key);
                if (status == null) continue;
                Add(FreeSpot(site.Value.Position), site.Value.Code, SectorNames[site.Key].Full + " · " + (status.Condition switch
                {
                    SectorCondition.Stable => "⟦situationPanelController.calm⟧",
                    SectorCondition.Alert => "⟦situationPanelController.alert⟧",
                    SectorCondition.Damaged => "⟦situationPanelController.damage⟧",
                    SectorCondition.Critical => "⟦situationPanelController.critical⟧",
                    _ => "⟦situationPanelController.lost⟧"
                }),
                    status.Condition == SectorCondition.Stable ? Muted : Warning);
            }
        }

        /// <summary>First <see cref="LabelSpots"/> offset around <paramref name="anchor"/> that no marker in
        /// <see cref="data"/> occupies; falls back to the first spot when all are taken.</summary>
        private Vector2 FreeSpot(Vector2 anchor)
        {
            float dx = Mathf.Max(LabelSize.x, 51 / overlay.MapSize.x);
            float dy = Mathf.Max(LabelSize.y, 27 / overlay.MapSize.y);
            foreach (var spot in LabelSpots)
            {
                var candidate = anchor + Vector2.Scale(spot, new Vector2(dx / .05f, dy / .04f));
                if (candidate.x < .03f || candidate.x > .97f || candidate.y < .035f || candidate.y > .965f) continue;
                if (!data.Any(d => Mathf.Abs(d.Position.x - candidate.x) < dx &&
                                   Mathf.Abs(d.Position.y - candidate.y) < dy)) return candidate;
            }
            return anchor + LabelSpots[0];
        }

        private void Add(Vector2 position, string caption, string description, Color tint) =>
            data.Add((position, caption, description, tint, null));

        private void MoveView()
        {
            scaleText.SetLocalized($"⟦map.meters¦{overlay.ScaleMeters:0}⟧");
            // Draw only the visible tile. Its corners use the same inverse as pointer hits.
            map.rectTransform.sizeDelta = overlay.MapSize;
            map.uvRect = new Rect(overlay.Unproject(-overlay.MapSize * .5f), Vector2.one / overlay.Zoom);
            for (int i = 0; i < data.Count && i < markers.Count; i++)
            {
                var row = data[i];
                var uv = row.Item == null ? row.Position : overlay.ToUV(row.Item.Point);
                ((RectTransform)markers[i].transform).anchoredPosition = overlay.Project(uv);
            }
            mapStatus.SetLocalized($"⟦securityDashboard.wheel_zoom_drag_pan¦{overlay.Zoom:F1}⟧" +
                (tracking.CanRead ? $"⟦securityDashboard.contacts_sensors¦{contacts.Count}¦{sensors.Count}⟧" : ""));
        }

        private int hovered = -1;
        private void ShowDetail()
        {
            selected.SetLocalized(placingPin ? "⟦securityDashboard.click_the_map_to_place⟧" :
                hovered >= 0 && hovered < data.Count ? data[hovered].Detail :
                selection ?? "⟦securityDashboard.select_a_pin_to_see⟧");
        }

        private void PositionMap()
        {
            map.color = new Color(brightness, brightness, brightness, 1);
            brightnessStatus.SetLocalized($"{brightness:P0}");
            while (markers.Count < data.Count)
            {
                var index = markers.Count;
                var button = Button(markerLayer, "", new Rect(0, 0, 52, 26), () =>
                {
                    if (index >= data.Count) return;
                    selection = data[index].Detail;
                    selectedPin = data[index].Item;
                    selectedPin?.Click();
                    PositionMap();
                });
                button.GetComponentInChildren<Text>().resizeTextMaxSize = 13;
                button.GetComponentInChildren<Text>().resizeTextMinSize = 12;
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                var input = button.gameObject.AddComponent<MapMarkerInput>();
                input.Chart = overlay;
                input.Hover = over =>
                {
                    if (over) hovered = index;
                    else if (hovered == index) hovered = -1;
                    input.Item?.Hover(over);
                    ShowDetail();
                };
                input.Moved = item =>
                {
                    selectedPin = item;
                    selection = item.Tooltip ?? PinDescription(item.Point);
                    hovered = -1;
                    selected.SetLocalized(selection);
                    if (removeButton) removeButton.interactable = true;
                    MoveView();
                };
                inputs.Add(input);
                markers.Add(button);
            }
            for (var i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                marker.gameObject.SetActive(i < data.Count);
                marker.image.raycastTarget = !placingPin;
                if (i >= data.Count) continue;
                var row = data[i];
                var rect = (RectTransform)marker.transform;
                inputs[i].Item = row.Item;
                var sector = row.Label.Length == 2 && char.IsDigit(row.Label[1]);
                rect.sizeDelta = new Vector2(row.Label.Length == 1 ? 25 : row.Label.Length <= 3 ? 40 : row.Label.Length <= 5 ? 52 : 66, 25);
                var style = marker.colors;
                style.normalColor = sector ? new Color32(5, 14, 13, 164) : new Color32(6, 16, 19, 238);
                style.highlightedColor = new Color32(44, 83, 68, 255);
                marker.colors = style;
                var text = marker.GetComponentInChildren<Text>();
                var motion = row.Label == "●"; // pooled buttons: reset size, plate and order for every other row
                marker.image.enabled = !motion; // motion: a bare red dot, no dark plate
                marker.transform.SetSiblingIndex(i); // pooled buttons: restore data order every refresh
                text.resizeTextMaxSize = sector ? TypeScale.BodyLarge : TypeScale.Body;
                text.resizeTextMinSize = TypeScale.Caption;
                text.resizeTextForBestFit = !motion; // best fit at 21 in a 17 px box draws nothing
                text.fontSize = motion ? 21 : text.fontSize;
                text.horizontalOverflow = motion ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
                text.verticalOverflow = motion ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
                text.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.x - 6, 22);
                text.rectTransform.anchoredPosition = new Vector2(3, -1);
                text.SetLocalized(row.Label);
                text.fontStyle = sector ? FontStyle.Bold : FontStyle.Normal;
                text.color = sector && row.Color == Muted ? Ink : row.Color;
            }
            for (var i = 0; i < data.Count; i++)
                if (data[i].Label == "●") markers[i].transform.SetAsLastSibling(); // motion dots above every stacked marker
            if (fullScreen)
            {
                removeButton.interactable = selectedPin != null;
                Style(pinButton, placingPin);
                Caption(pinButton, placingPin ? "⟦securityDashboard.cancel⟧" : "⟦securityDashboard.new_pin⟧");
                Style(toolsButton, toolsVisible);
            }
            ShowDetail();
            MoveView();
        }
    }
}
