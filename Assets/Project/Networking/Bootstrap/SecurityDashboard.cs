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
            "Датчики движения", "Бригады", "Периметр / ограждение", "События", "Журнал событий",
            "Тепловое сканирование", "Акустические датчики", "Нарушения периметра", "SOS"
        };
        private static readonly string[] Icons = { "⊙", "▦", "▥", "◆", "≡", "◈", "≈", "◇", "!" };
        internal static readonly (string Id, string Code, string Anchor)[] Sectors = {
            (ReserveSectors.NorthernWetlands,"A1","sector-north"), (ReserveSectors.SouthernForest,"C2","sector-south"),
            (ReserveSectors.SharedBorder,"B2","sector-border"), (ReserveSectors.EastCampground,"A3","Camp_LakesideCamp"),
            (ReserveSectors.WestAccessRoad,"B1","Reserve West Gate"), (ReserveSectors.RangerBase,"B3","Park Ranger SUV"),
            (ReserveSectors.FireStation,"C1","01 Emergency Services Base"), (ReserveSectors.ForestLake,"C3","Lake_ForestLake"),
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
        private readonly bool fullScreen;
        private readonly List<Vector2> pins = new();
        private readonly Button toolsButton, pinButton, removeButton;
        private readonly Text roleLabel;
        private bool toolsVisible, placingPin;
        private readonly RectTransform zoomControls;
        private int selectedPin = -1;
        private readonly GameCompositionRoot root;
        private readonly TowerTrackingNetwork tracking;
        private readonly ReserveInfrastructure infrastructure;
        private readonly Terrain terrain;
        private readonly Dictionary<string, (string Code, Vector2 Position)> sites = new();
        private readonly List<TowerTrackingNetwork.Sensor> sensors = new();
        private readonly List<TowerTrackingNetwork.Contact> contacts = new();
        private readonly List<Button> markers = new();
        private readonly List<(Vector2 Position, string Label, string Detail, Color Color)> data = new();
        private readonly Button[] nav = new Button[Pages.Length];
        private readonly Text pageTitle, readout, selected, mapStatus, brightnessStatus;
        private readonly RawImage map;
        private readonly RectTransform markerLayer;
        private readonly SecurityMapGraphic overlay;
        private readonly Button gridButton, borderButton, sensorButton, eventButton, filterButton, coverageButton;
        private bool perimeterEnabled = true;
        private bool showSensors = true, showEvents = true, contactOnly, coverage = true;
        private float brightness = .76f;
        private int page;
        private bool sensorMap;
        private string selection;
        internal bool IsOpen => layer.gameObject.activeSelf;

        internal SecurityDashboard(Transform parent, GameCompositionRoot game, TowerTrackingNetwork network,
            ReserveInfrastructure gates, Terrain ground, Texture chart, System.Action close, bool deskMonitor = false, bool fullScreen = false, System.Action expand = null)
        {
            this.fullScreen = fullScreen;
            root = game;
            tracking = network;
            infrastructure = gates;
            terrain = ground;
            layer = Rect(parent, deskMonitor ? "Панель безопасности · монитор" : "Панель безопасности", Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(layer);
            layer.gameObject.AddComponent<Image>().color = new Color32(12, 19, 25, 255);
            frame = Rect(layer, "Рабочая область", new Vector2(.5f,.5f), Vector2.zero, new Vector2(1280,720));
            var header = Panel(frame, "Заголовок", Vector2.up, new Vector2(20, -16), new Vector2(1240, 61));
            Label(header, fullScreen ? "Карта заповедника" : "Панель безопасности", new Rect(16, 8, 400, 42), 24, Ink);
            roleLabel = Label(header, "", new Rect(fullScreen ? 420 : 374, 11, 234, 36), 15, Accent);
            Button(header, deskMonitor ? "Диспетчер" : "Закрыть", new Rect(1090, 11, 136, 36), close);

            if (fullScreen)
            {
                toolsButton = Button(header, "Слои и данные", new Rect(720, 11, 116, 36), () =>
                {
                    toolsVisible = !toolsVisible;
                    LayoutMap();
                    Refresh();
                });
                pinButton = Button(header, "Новая метка", new Rect(844, 11, 116, 36), () =>
                {
                    placingPin = !placingPin;
                    PositionMap();
                });
                removeButton = Button(header, "Удалить метку", new Rect(968, 11, 114, 36), () =>
                {
                    if (selectedPin < 0 || selectedPin >= pins.Count) return;
                    pins.RemoveAt(selectedPin);
                    selectedPin = -1;
                    selection = null;
                    Refresh();
                });
            }
            else if (expand != null)
                Button(header, "Развернуть карту", new Rect(930, 11, 152, 36), expand, true);
            sidebar = Panel(frame, "Навигация", Vector2.up, new Vector2(20, -92), new Vector2(222, 603));
            Label(sidebar, "МОНИТОРИНГ", new Rect(14, 10, 190, 28), 15, Accent);
            for (var i = 0; i < Pages.Length; i++)
            {
                var index = i;
                nav[i] = Button(sidebar, Icons[i] + "   " + Pages[i], new Rect(10, 48 + 49 * i, 202, 42),
                    () => { page = index; sensorMap = false; selection = null; Refresh(); });
                var caption = nav[i].GetComponentInChildren<Text>();
                caption.alignment = TextAnchor.MiddleLeft;
                caption.resizeTextMaxSize = 15;
            }
            

            settings = Panel(frame, "Настройки экрана", Vector2.up, new Vector2(257, -92), new Vector2(306, 603));
            Label(settings, "НАСТРОЙКИ ЭКРАНА", new Rect(14, 10, 278, 34), 19, Ink);
            Label(settings, "ЯРКОСТЬ КАРТЫ", new Rect(14, 50, 274, 23), 13, Muted);
            brightnessStatus = Label(settings, "", new Rect(107, 76, 158, 33), 16, Ink);
            Button(settings, "−", new Rect(14, 77, 38, 32), () => AdjustBrightness(-.1f));
            Button(settings, "+", new Rect(57, 77, 38, 32), () => AdjustBrightness(.1f));
            Label(settings, "СЛОИ КАРТЫ", new Rect(14, 122, 274, 25), 13, Muted);
            gridButton = Button(settings, "", new Rect(14, 153, 135, 33), () => { overlay.ShowGrid = !overlay.ShowGrid; Refresh(); });
            borderButton = Button(settings, "", new Rect(157, 153, 135, 33), () => { perimeterEnabled = !perimeterEnabled; Refresh(); });
            sensorButton = Button(settings, "", new Rect(14, 191, 135, 33), () => { showSensors = !showSensors; Refresh(); });
            eventButton = Button(settings, "", new Rect(157, 191, 135, 33), () => { showEvents = !showEvents; Refresh(); });
            Label(settings, "ОТОБРАЖЕНИЕ ДАТЧИКОВ", new Rect(14, 235, 274, 25), 13, Muted);
            filterButton = Button(settings, "", new Rect(14, 266, 278, 33), () => { contactOnly = !contactOnly; Refresh(); });
            coverageButton = Button(settings, "Радиусы", new Rect(14, 304, 278, 33),
                () => { coverage = !coverage; Refresh(); });
            pageTitle = Label(settings, "", new Rect(14, 351, 278, 27), 16, Accent);
            readout = Label(settings, "", new Rect(14, 384, 278, 196), 13, Ink, TextAnchor.UpperLeft);

            mapPanel = Panel(frame, "Тактическая карта", Vector2.up, new Vector2(578, -92), new Vector2(682, 603));
            Label(mapPanel, "Тактическая карта   ↑ С", new Rect(14, 11, 350, 35), 19, Ink);
            zoomControls = Rect(mapPanel, "Масштаб", Vector2.one, new Vector2(-14, -12), new Vector2(147, 32));
            Button(zoomControls, "−", new Rect(0, 0, 37, 32), () => overlay.SetZoom(overlay.Zoom - .25f));
            Button(zoomControls, "+", new Rect(42, 0, 37, 32), () => overlay.SetZoom(overlay.Zoom + .25f));
            Button(zoomControls, "Сброс", new Rect(84, 0, 63, 32), () => overlay.ResetView());
            viewport = Rect(mapPanel, "Область карты", Vector2.up, new Vector2(14, -53), new Vector2(654, 464));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color32(13, 24, 30, 255);
            var center = new Vector2(.5f, .5f);
            map = Rect(viewport, "Карта заповедника", center, Vector2.zero, viewport.sizeDelta).gameObject.AddComponent<RawImage>();
            map.texture = chart;
            map.raycastTarget = false;
            overlay = Rect(viewport, "Сетка и периметр", center, Vector2.zero, viewport.sizeDelta).gameObject.AddComponent<SecurityMapGraphic>();
            markerLayer = Rect(overlay.transform, "Отметки", center, Vector2.zero, viewport.sizeDelta);
            overlay.ViewChanged = () => { if (IsOpen) PositionMap(); };
            overlay.MapClicked = position =>
            {
                if (!placingPin)
                {
                    selectedPin = -1;
                    selection = PinDescription(position).Replace("Метка", "Координаты");
                    PositionMap();
                    return;
                }
                pins.Add(position);
                selectedPin = pins.Count - 1;
                selection = PinDescription(position);
                placingPin = false;
                Refresh();
            };
            selected = Label(mapPanel, "", new Rect(14, 522, 650, 36), 14, Ink);
            mapStatus = Label(mapPanel, "", new Rect(14, 560, 650, 29), 12, Muted);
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
            else placingPin = false;
        }

        private void LayoutMap()
        {
            var coordinator = tracking.CanRead;
            sidebar.gameObject.SetActive(coordinator && (!fullScreen || toolsVisible));
            settings.gameObject.SetActive(!fullScreen || toolsVisible);
            var left = !fullScreen || toolsVisible ? (coordinator ? 578 : 341) : 20;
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
            var size = terrain.terrainData.size;
            return $"Метка · восток {position.x * size.x:F0} м · север {position.y * size.z:F0} м";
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
            if (!fullScreen && !coordinator) { SetOpen(false); return; }
            roleLabel.text = coordinator ? "БАШНЯ Б  /  КООРДИНАТОР" : "БАШНЯ А  /  НАБЛЮДАТЕЛЬ";
            borderButton.gameObject.SetActive(coordinator);
            sensorButton.gameObject.SetActive(coordinator);
            filterButton.gameObject.SetActive(coordinator);
            coverageButton.gameObject.SetActive(coordinator);
            overlay.ShowPerimeter = coordinator && perimeterEnabled;
            var area = layer.rect.size;
            var fit = Mathf.Min(area.x / 1280f, area.y / 720f);
            if (fit > 0) frame.localScale = Vector3.one * fit;
            tracking.CopySensors(sensors);
            tracking.CopyContacts(contacts);
            var incidents = root.Incidents.VisibleTo(coordinator ? TowerId.South : TowerId.North).Where(i => i.Status != IncidentStatus.Resolved).ToArray();
            var requests = root.Assistance.Requests.Where(r => r.Status == AssistanceRequestStatus.Requested &&
                r.TargetTower == TowerId.South).ToArray();
            data.Clear();
            if (coordinator && showSensors)
            {
                foreach (var sensor in sensors)
                {
                    var count = contacts.Count(c => c.SensorId == sensor.Id);
                    if (contactOnly && count == 0) continue;
                    var label = $"{sensor.Id} · контактов: {count}" + (coverage ? $" · радиус {sensor.Radius:F0} м" : "");
                    Add(Normalize(sensor.Position), "⊙", label, count > 0 ? Warning : Accent);
                }
                foreach (var contact in contacts)
                    Add(Normalize(contact.Position), "●", $"Движение · {contact.TargetId} · {contact.SensorId}", MotionRed);
            }
            if (overlay.ShowPerimeter)
            {
                for (var i = 0; i < 2; i++)
                    Add(Normalize(infrastructure.GatePosition(i)), "▥",
                        $"Ворота {(i == 0 ? "Север" : "Запад")} · {(infrastructure.IsOpen(i) ? "открыты" : "закрыты")}",
                        infrastructure.IsOpen(i) || !sensorMap ? Warning : Accent);
                if (sensorMap)
                    foreach (var incident in incidents.Where(i => i.Type == IncidentType.FenceBreach))
                        if (sites.TryGetValue(incident.SectorId, out var site))
                            Add(site.Position + new Vector2(.017f, -.02f), "◇", $"Ограждение нарушено · сектор {site.Code}", MotionRed);
            }
            if (showEvents)
            {
                // One «!» per sector («! ×N» when several calls share it), so equal markers never stack.
                foreach (var calls in incidents.GroupBy(i => i.SectorId))
                    if (sites.TryGetValue(calls.Key, out var site))
                    {
                        var first = calls.First();
                        var count = calls.Count();
                        Add(site.Position + new Vector2(.017f, .019f), count > 1 ? $"! ×{count}" : "!", count > 1
                            ? $"Вызовов: {count} · сектор {site.Code} · {string.Join(", ", calls.Select(i => IncidentTypeName(i.Type)))}"
                            : $"{(first.IsPublished ? "" : "СИГНАЛ · ")}{IncidentTypeName(first.Type)} · сектор {site.Code} · {PriorityName(first.Priority)} · {IncidentStatusName(first)}",
                            coordinator ? MotionRed : Warning);
                    }
                if (coordinator && page == 1)
                    foreach (var unit in root.Patrols.Units.Where(unit => unit.Status == PatrolUnitStatus.Dispatched))
                    {
                        var assignment = incidents.FirstOrDefault(incident => incident.Id == unit.AssignmentId);
                        if (assignment != null && sites.TryGetValue(assignment.SectorId, out var destination))
                            Add(destination.Position + new Vector2(.02f,-.024f), "▦",
                                $"{unit.Id} · пункт назначения {destination.Code} · {unit.TravelRemaining.TotalSeconds:F0} с", Accent);
                    }
                foreach (var request in coordinator ? requests : requests.Take(0))
                {
                    var incident = incidents.FirstOrDefault(i => i.Id == request.IncidentId);
                    if (incident != null && sites.TryGetValue(incident.SectorId, out var site))
                        Add(site.Position + new Vector2(-.022f, -.016f), "SOS", $"SOS · сектор {site.Code} · {IncidentTypeName(incident.Type)}", new Color32(255, 136, 128, 255));
                }
            }
            // Fire encounters are the simulated heat sources. The detector reports one threshold crossing per sector.
            if (coordinator && showSensors && sensorMap)
                foreach (var sectorId in HeatSectors(incidents))
                    if (sites.TryGetValue(sectorId, out var site))
                        Add(FreeSpot(site.Position), "ИК", $"ИК · {site.Code} · превышен порог", HeatYellow);
            if (fullScreen)
            {
                Add(new Vector2(.48f, .55f), "Штаб", "Центральный узел", Ink);
                Add(new Vector2(.72f, .85f), "Озеро", "Северное озеро", new Color32(173, 218, 232, 255));
                Add(new Vector2(.53f, .30f), "Озеро", "Лесное озеро", new Color32(173, 218, 232, 255));
            }
            if (overlay.ShowGrid) AddSectorLabels();
            if (fullScreen)
                foreach (var pin in pins)
                    Add(pin, "✦", PinDescription(pin), new Color32(255, 196, 99, 255));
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
            Caption(gridButton, ToggleLabel("Секторы", overlay.ShowGrid));
            Caption(borderButton, ToggleLabel("Периметр", overlay.ShowPerimeter));
            Caption(sensorButton, ToggleLabel("Датчики", showSensors));
            Caption(eventButton, ToggleLabel("События", showEvents));
            Caption(filterButton, contactOnly ? "Показать все датчики" : "Только датчики с движением");
            Caption(coverageButton, ToggleLabel("Показывать радиус в карточке", coverage));
            pageTitle.text = !coordinator ? "ОТМЕТКИ" : sensorMap ? "ДАТЧИКИ · СВОДКА" : Pages[page].ToUpperInvariant();
            readout.text = !coordinator ? Lines(pins.Select(PinDescription), "Отметок пока нет.") : sensorMap ? SensorSummary(incidents, requests) : page switch
            {
                0 => Lines(sensors.Where(s => !contactOnly || contacts.Any(c => c.SensorId == s.Id))
                    .Select(s => $"{s.Id} · {contacts.Count(c => c.SensorId == s.Id)} контакта" + (coverage ? $" · {s.Radius:F0} м" : "")), "Датчиков в выборке нет."),
                1 => Lines(root.Patrols.Units.Where(u => u.Status == PatrolUnitStatus.Dispatched)
                    .Select(u => $"{u.Id} · {u.AssignmentId} · {u.TravelRemaining.TotalSeconds:F0} с"), "Бригад в пути нет."),
                2 => $"Северные ворота: {(infrastructure.IsOpen(0) ? "открыты" : "закрыты")}\nЗападные ворота: {(infrastructure.IsOpen(1) ? "открыты" : "закрыты")}\n\nПунктир — схема периметра.",
                3 => Lines(incidents.Select(i => $"{i.SectorId} · {IncidentTypeName(i.Type)}"), "Активных событий нет."),
                4 => Lines(root.IncidentService.EventLog.Records.Reverse().Select(e => $"#{e.Sequence} · {e.SectorId} · {EventName(e.Type)}"), "Записей ещё нет."),
                5 => HeatReadout(incidents, id => sites.TryGetValue(id, out var site) ? site.Code : id),
                6 => "Акустическая телеметрия недоступна. В сцене отсутствуют акустические датчики.",
                7 => Lines(incidents.Where(i => i.Type == IncidentType.FenceBreach).Select(i => $"{i.SectorId} · нарушение ограждения"), "Нарушений ограждения нет."),
                _ => Lines(requests.Select(r => $"{r.RequestingTower} → {r.TargetTower} · {r.IncidentId}"), "Активных запросов SOS нет.")
            };
            overlay.SetVerticesDirty();
            PositionMap();
        }

        private string SensorSummary(Incident[] incidents, AssistanceRequest[] requests)
        {
            string Code(string sectorId) => sites.TryGetValue(sectorId, out var site) ? site.Code : sectorId;
            string Tower(TowerId tower) => tower == TowerId.North ? "А" : "Б";
            var breaches = incidents.Where(i => i.Type == IncidentType.FenceBreach).Select(i => Code(i.SectorId)).ToArray();
            return $"● Движение: {contacts.Count}\n" +
                   HeatReadout(incidents, Code) + "\n" +
                   $"▥ Ворота С: {(infrastructure.IsOpen(0) ? "открыты" : "закрыты")} · З: {(infrastructure.IsOpen(1) ? "открыты" : "закрыты")}\n" +
                   $"◇ Ограждение: {(breaches.Length == 0 ? "без нарушений" : "нарушено · " + string.Join(", ", breaches))}\n\n" +
                   "SOS · ВХОДЯЩИЕ ЗАПРОСЫ\n" + string.Join("\n", requests.Take(4).Select(r =>
                   {
                       var incident = incidents.FirstOrDefault(i => i.Id == r.IncidentId);
                       return $"{Tower(r.RequestingTower)} → {Tower(r.TargetTower)} · {(incident == null ? r.IncidentId : Code(incident.SectorId) + " · " + IncidentTypeName(incident.Type))}";
                   }).DefaultIfEmpty("Запросов нет."));
        }

        private static IEnumerable<string> HeatSectors(IEnumerable<Incident> incidents) => incidents
            .Where(incident => incident.Type == IncidentType.Fire && incident.Status != IncidentStatus.Resolved)
            .Select(incident => incident.SectorId)
            .Distinct();

        internal static string HeatReadout(IEnumerable<Incident> incidents, Func<string, string> sectorName) =>
            Lines(HeatSectors(incidents).Select(id => $"ИК · {sectorName(id)} · превышен порог"), "ИК · в пределах порога");

        private static string EventName(GameEventType type) => type switch
        {
            GameEventType.IncidentReported => "Получен сигнал",
            GameEventType.UnitAssigned => "Бригада отправлена",
            GameEventType.IncidentEscalated => "Ситуация ухудшилась",
            GameEventType.IncidentResolved => "Происшествие закрыто",
            GameEventType.UnitArrived => "Бригада прибыла",
            _ => type.ToString()
        };

        private static string ToggleLabel(string label, bool active) => (active ? "✓  " : "·  ") + label;
        private static string Lines(IEnumerable<string> lines, string empty) =>
            string.Join("\n", lines.Take(7).DefaultIfEmpty(empty));

        /// <summary>
        /// Adds one code label per sector, placed at the first spot around its landmark that no other marker
        /// (gate, sensor, incident, HQ, lake or earlier sector) already occupies, so all nine stay readable.
        /// Runs before the pins: pin selection counts them from the end of <see cref="data"/>.
        /// </summary>
        private void AddSectorLabels()
        {
            foreach (var site in sites)
            {
                var status = root.Sectors.Sectors.FirstOrDefault(s => s.Id == site.Key);
                if (status == null) continue;
                Add(FreeSpot(site.Value.Position), site.Value.Code, $"{status.Name} · {status.Condition}",
                    status.Condition == SectorCondition.Stable ? Muted : Warning);
            }
        }

        /// <summary>First <see cref="LabelSpots"/> offset around <paramref name="anchor"/> that no marker in
        /// <see cref="data"/> occupies; falls back to the first spot when all are taken.</summary>
        private Vector2 FreeSpot(Vector2 anchor)
        {
            foreach (var spot in LabelSpots)
            {
                var candidate = anchor + spot;
                if (!data.Any(d => Mathf.Abs(d.Position.x - candidate.x) < LabelSize.x &&
                                   Mathf.Abs(d.Position.y - candidate.y) < LabelSize.y)) return candidate;
            }
            return anchor + LabelSpots[0];
        }

        private void Add(Vector2 position, string caption, string description, Color tint) =>
            data.Add((position, caption, description, tint));

        private void PositionMap()
        {
            map.rectTransform.sizeDelta = overlay.MapSize * overlay.Zoom;
            map.rectTransform.anchoredPosition = overlay.Pan;
            map.color = new Color(brightness, brightness, brightness, 1);
            brightnessStatus.text = $"{brightness:P0}";
            while (markers.Count < data.Count)
            {
                var index = markers.Count;
                var button = Button(markerLayer, "", new Rect(0, 0, 52, 26), () =>
                {
                    if (index >= data.Count) return;
                    selection = data[index].Detail;
                    selectedPin = data[index].Label == "✦" ? index - (data.Count - pins.Count) : -1;
                    PositionMap();
                });
                button.GetComponentInChildren<Text>().resizeTextMaxSize = 13;
                button.GetComponentInChildren<Text>().resizeTextMinSize = 12;
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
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
                rect.anchoredPosition = overlay.Project(row.Position);
                rect.sizeDelta = new Vector2(row.Label.Length == 1 ? 23 : row.Label.Length <= 3 ? 38 : row.Label.Length <= 5 ? 52 : 66, 24);
                var text = marker.GetComponentInChildren<Text>();
                var motion = row.Label == "●"; // pooled buttons: reset size, plate and order for every other row
                marker.image.enabled = !motion; // motion: a bare red dot, no dark plate
                marker.transform.SetSiblingIndex(i); // pooled buttons: restore data order every refresh
                text.resizeTextMaxSize = 13;
                text.resizeTextMinSize = 12;
                text.resizeTextForBestFit = !motion; // best fit at 21 in a 17 px box draws nothing
                text.fontSize = motion ? 21 : text.fontSize;
                text.horizontalOverflow = motion ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
                text.verticalOverflow = motion ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
                text.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.x - 6, 22);
                text.rectTransform.anchoredPosition = new Vector2(3, -1);
                text.text = row.Label;
                text.color = row.Color;
            }
            for (var i = 0; i < data.Count; i++)
                if (data[i].Label == "●") markers[i].transform.SetAsLastSibling(); // motion dots above every stacked marker
            if (fullScreen)
            {
                removeButton.interactable = selectedPin >= 0;
                Style(pinButton, placingPin);
                Caption(pinButton, placingPin ? "Отмена" : "Новая метка");
                Style(toolsButton, toolsVisible);
            }
            selected.text = placingPin ? "Щёлкните на карте, чтобы поставить метку." : selection ?? "Выберите отметку, чтобы увидеть её статус.";
            mapStatus.text = $"{overlay.Zoom:F1}×   ·   Колесо: масштаб   ·   Перетаскивание: панорама" +
                (tracking.CanRead ? $"   ·   {contacts.Count} контактов / {sensors.Count} датчиков" : "");
        }
    }
}
