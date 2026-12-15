using System;
using System.Collections;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class OperationsConsole
    {
        private RectTransform workspace, sheet, summary, gauge, availability;
        private CanvasGroup workspaceGroup;
        private Text heading, station, hint, overviewHint, readiness, summaryTitle, summaryBody;
        private Text kicker, value, description, gaugeLabel;
        private Button replay, nextGps;
        private readonly (Text Key, Text Value, Text Note)[] metrics = new (Text, Text, Text)[4];
        private int gpsPage;
        private string currentPage;
        private float openedAt;
        private bool WorkspaceOpen => dispatchOpen || selectedDetail != null || securityOpen ||
            (fullMap != null && fullMap.IsOpen) || (brigades && brigades.gameObject.activeSelf);

        private static RectTransform Strip(Transform parent, float x, float y, float width, float height, Color color)
        {
            var bar = Rect(parent, "⟦operationsWorkspace.bar⟧", Vector2.up, new Vector2(x,-y), new Vector2(width,height));
            var fill = bar.gameObject.AddComponent<Image>();
            fill.color = color;
            fill.raycastTarget = false;
            return bar;
        }

        private static Text Fit(Transform parent, string title, Rect bounds, int size, Color color)
        {
            var text = Label(parent, title, bounds, size, color);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            return text;
        }

        internal static void Hover(Button button, Text rail, string message)
        {
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            void Bind(EventTriggerType type, string text)
            {
                var entry = new EventTrigger.Entry {eventID = type};
                entry.callback.AddListener(_ => rail.SetLocalized(text));
                trigger.triggers.Add(entry);
            }
            Bind(EventTriggerType.PointerEnter, message);
            Bind(EventTriggerType.PointerExit, "");
        }

        private void BuildWorkspace(Transform parent)
        {
            workspace = Layer(parent, "⟦operationsWorkspace.dispatch_desk⟧");
            workspace.gameObject.AddComponent<Image>().color = new Color32(9,18,23,255);
            workspaceGroup = workspace.gameObject.AddComponent<CanvasGroup>();
            workspaceGroup.alpha = 0;
            workspaceGroup.interactable = workspaceGroup.blocksRaycasts = false;
            sheet = Rect(workspace, "⟦operationsWorkspace.console⟧", Vector2.one * .5f, Vector2.zero, new Vector2(1280,720));
            Strip(sheet, 36, 31, 5, 55, Accent);
            station = Label(sheet, "", new Rect(58,24,950,25), 14, Accent);
            heading = Label(sheet, "", new Rect(56,48,960,46), 34, Ink);
            SetRole(heading, FontRole.SemiBold);
            // Back is a secondary action: one primary button per screen, and it is never navigation.
            var back = Button(sheet, "⟦operationsWorkspace.back_esc⟧", new Rect(1084,39,160,Spacing.ControlHeight), () => BackFromWorkspace());
            Strip(sheet, 36, 659, 1208, 1, Muted);
            hint = Label(sheet, "", new Rect(36,669,1190,34), 17, Muted);
            Hover(back, hint, "⟦operationsWorkspace.return_to_previous_screen⟧");
            summary = Panel(sheet,"⟦operationsWorkspace.summary⟧",Vector2.up,new Vector2(868,-114),new Vector2(376,532));
            summaryTitle = Fit(summary, "",new Rect(24,23,332,76),26,Accent);
            summaryBody = Fit(summary, "",new Rect(24,116,332,380),19,Ink);
            summaryBody.alignment = TextAnchor.UpperLeft;
            summaryBody.lineSpacing = 1.24f;
        }

        private void ResetWorkspace()
        {
            if (logistics) logistics.gameObject.SetActive(false);
            fullMap?.SetOpen(false);
            CloseSecurity();
            dispatchOpen = false;
            if (legacyHud) ShowLegacyHud(false);
            if (brigades) brigades.gameObject.SetActive(false);
            if (detail) SelectDetail(null);
            currentPage = null;
            if (workspaceGroup)
            {
                workspaceGroup.interactable = workspaceGroup.blocksRaycasts = false;
                workspaceGroup.alpha = 0;
            }
        }

        private bool BackFromWorkspace()
        {
            if (!WorkspaceOpen) return false;
            if (fullMap.IsOpen && securityOpen) fullMap.SetOpen(false);
            else ResetWorkspace();
            EventSystem.current?.SetSelectedGameObject(null);
            return true;
        }

        private void UpdateWorkspace()
        {
            if (!WorkspaceOpen)
            {
                if (currentPage != null) ResetWorkspace();
                return;
            }
            if (securityOpen && !tracking.CanRead) { ResetWorkspace(); return; }
            var page = fullMap.IsOpen ? "⟦operationsConsole.map⟧" : securityOpen ? "⟦operationsConsole.monitoring⟧" :
                dispatchOpen ? drawer.SelectedPage switch
                {
                    1 => "⟦operationsWorkspace.radio_and_help⟧",
                    2 => "⟦operationsWorkspace.team_log⟧",
                    3 => "⟦operationsWorkspace.tower_view⟧",
                    _ => "⟦operationsWorkspace.call_log⟧"
                } : selectedDetail ?? "⟦operationsConsole.teams⟧";
            if (page != currentPage)
            {
                openedAt = Time.unscaledTime;
                currentPage = page;
                heading.SetLocalized(page);
                hint.SetLocalized("");
                EventSystem.current?.SetSelectedGameObject(null);
                RefreshWorkspace();
            }
            if (hint.text.Length==0) hint.SetLocalized(page switch
            {
                "⟦operationsConsole.teams⟧" => "⟦operationsWorkspace.select_a_call_then_send⟧",
                "⟦operationsWorkspace.radio_and_help⟧" => "⟦operationsWorkspace.select_a_call_to_request⟧",
                "⟦operationsWorkspace.call_log⟧" => "⟦operationsWorkspace.press_next_call_to_change⟧",
                "⟦operationsWorkspace.team_log⟧" => "⟦operationsWorkspace.choose_a_team_for_the⟧",
                "⟦operationsWorkspace.tower_view⟧" => "⟦operationsWorkspace.choose_a_view_direction_then⟧",
                "⟦operationsConsole.priorities⟧" => "⟦operationsWorkspace.choose_priority_and_publish_the⟧",
                _ => "⟦operationsWorkspace.esc_back_to_terminal⟧"
            });
            workspaceGroup.blocksRaycasts = true;
            workspaceGroup.interactable = !InMenu;
            var t = Mathf.SmoothStep(0,1,(Time.unscaledTime - openedAt) / .21f);
            workspaceGroup.alpha = t;
            var area = workspace.rect.size;
            sheet.localScale = Vector3.one * Mathf.Min(area.x/1280,area.y/720);
            sheet.anchoredPosition = Vector2.down * (16 * (1-t));
            if (selectedDetail == "⟦operationsConsole.loudspeaker⟧" && speaker && speaker.isPlaying)
                SetGauge(speaker.time / Mathf.Max(.01f,siren.length));
        }

        private void RefreshWorkspace()
        {
            station.SetLocalized(shiftStatus.SourceText());
            summary.gameObject.SetActive(dispatchOpen || brigades.gameObject.activeSelf);
            if (!summary.gameObject.activeSelf) return;
            // «Бригады» lists the queue as rows to pick from; the other pages keep the text summary.
            var picking = brigades.gameObject.activeSelf && !dispatchOpen;
            queue.gameObject.SetActive(picking);
            summaryBody.gameObject.SetActive(!picking);
            if (picking)
            {
                summaryTitle.SetLocalized("⟦operationsWorkspace.awaiting_dispatch⟧");
                RefreshQueue();
                return;
            }
            if (dispatchOpen && drawer.SelectedPage==1)
            {
                var tower = stations.ActiveTower;
                var requests = root.Assistance.Requests.Where(r=>(r.TargetTower==tower || r.RequestingTower==tower) &&
                    (r.Status==AssistanceRequestStatus.Requested || r.Status==AssistanceRequestStatus.Accepted));
                summaryTitle.SetLocalized("⟦operationsWorkspace.help_requests⟧");
                summaryBody.SetLocalized(string.Join("\n\n",requests.Select(r =>
                    $"{(r.TargetTower==tower ? "⟦ui.incoming⟧" : "⟦ui.outgoing⟧")} · {SectorName(root.Incidents.GetIncident(r.IncidentId).SectorId)}\n" +
                    (r.Status==AssistanceRequestStatus.Accepted ? "⟦operationsWorkspace.accepted⟧" : "⟦operationsWorkspace.awaiting_reply⟧")).DefaultIfEmpty("⟦operationsWorkspace.no_active_requests_partner_link⟧")));
                return;
            }
            var pending = Visible.Where(i => i.IsAwaitingDispatch).OrderByDescending(i => i.Priority).ToArray();
            summaryTitle.SetLocalized(dispatchOpen ? "⟦operationsWorkspace.call_summary⟧" : "⟦operationsWorkspace.awaiting_dispatch⟧");
            summaryBody.SetLocalized(pending.Length == 0 ? "⟦operationsWorkspace.all_calls_resolved_or_assigned⟧" :
                string.Join("\n\n", pending.Take(4).Select(i =>
                    $"{SectorName(i.SectorId)}\n{IncidentTypeName(i.Type)} · {PriorityName(i.Priority)}")) +
                (pending.Length > 4 ? $"⟦operationsWorkspace.n_nalso_queued¦{pending.Length-4}⟧" : ""));
        }

        private void DecorateTool(Button tool, bool observer, int index)
        {
            var caption = tool.GetComponentInChildren<Text>();
            caption.alignment = TextAnchor.MiddleLeft;
            caption.rectTransform.anchoredPosition = new Vector2(44,-2);
            caption.rectTransform.sizeDelta = new Vector2(143,36);
            TerminalSymbol.Add(tool.transform,(observer ? 0 : 6)+index,12,10,20);
            var tips = observer ? new[] {"⟦operationsWorkspace.show_sectors_and_pins⟧", "⟦operationsWorkspace.calls_and_radio⟧", "⟦operationsWorkspace.perimeter_lights⟧",
                "⟦operationsWorkspace.select_and_send_teams⟧", "⟦operationsWorkspace.current_shift_results⟧", "⟦operationsWorkspace.sound_alarm⟧"} :
                new[] {"⟦operationsWorkspace.open_security_map⟧", "⟦operationsWorkspace.show_all_sensors⟧", "⟦operationsWorkspace.routes_and_arrivals⟧", "⟦operationsWorkspace.partner_requests⟧",
                    "⟦operationsWorkspace.check_backup_power⟧", "⟦operationsWorkspace.assess_and_relay_call⟧"};
            Hover(tool, overviewHint, tips[index]);
        }

        private void BuildAvailability(RectTransform panel)
        {
            readiness = Label(panel, "", new Rect(15,321,220,70), 20, Ink);
            var track = Strip(panel,15,402,218,7,ButtonBackground());
            availability = Strip(track,0,0,218,7,Accent);
            Label(panel,"⟦operationsWorkspace.dispatch_readiness⟧",new Rect(15,419,218,32),13,Muted);
        }

        private static Color ButtonBackground() => new Color32(42,65,74,255);

        private void UpdateAvailability()
        {
            int total = 0, free = 0;
            foreach (var unit in root.Patrols.Units)
                if (unit.Owner == stations.ActiveTower)
                {
                    total++;
                    if (unit.Status == PatrolUnitStatus.Available) free++;
                }
            readiness.SetLocalized(free == 0 ? "⟦operationsWorkspace.all_busy⟧" : $"⟦operationsWorkspace.available_of¦{free}¦{total}⟧");
            availability.sizeDelta = new Vector2(total == 0 ? 0 : 218f*free/total,7);
        }

        private void BuildReadouts()
        {
            var hero = Panel(detail,"⟦operationsWorkspace.metric⟧",Vector2.up,new Vector2(36,-114),new Vector2(426,530));
            hero.GetComponent<Image>().color = new Color32(18,43,48,255);
            Strip(hero,28,34,10,10,Accent);
            kicker = Fit(hero,"",new Rect(50,22,350,36),16,Accent);
            value = Fit(hero,"",new Rect(26,84,375,109),70,Ink);
            SetRole(value, FontRole.SemiBold);
            description = Fit(hero,"",new Rect(29,211,366,143),21,Ink);
            description.alignment = TextAnchor.UpperLeft;
            description.lineSpacing = 1.2f;
            var track = Strip(hero,29,411,368,9,ButtonBackground());
            gauge = Strip(track,0,0,368,9,Accent);
            gaugeLabel = Fit(hero,"",new Rect(29,431,368,78),17,Muted);
            for (var i=0;i<metrics.Length;i++)
            {
                var card = Panel(detail,"⟦operationsWorkspace.state⟧",Vector2.up,new Vector2(490+i%2*382,-114-i/2*188),new Vector2(366,171));
                metrics[i] = (Fit(card,"",new Rect(21,15,324,28),15,Muted),
                    Fit(card,"",new Rect(20,49,326,57),33,Ink),
                    Fit(card,"",new Rect(21,107,324,54),16,Accent));
            }
            detailText = Fit(detail,"",new Rect(490,487,750,71),19,Muted);
            replay = Button(detail,"⟦operationsWorkspace.repeat_alarm⟧",new Rect(490,570,747,56),PlayLoudspeaker,true);
            nextGps = Button(detail,"⟦operationsWorkspace.next_teams⟧",new Rect(490,570,747,56),()=>{ gpsPage++; RefreshDetail(); });
            Hover(replay,hint,"⟦operationsWorkspace.repeat_alarm_when_the_current⟧");
            Hover(nextGps,hint,"⟦operationsWorkspace.change_route_page⟧");
        }

        private void SetGauge(float fraction) => gauge.sizeDelta = new Vector2(368*Mathf.Clamp01(fraction),9);

        private void Hero(string key, string number, string text, float ratio, string legend, string note)
        {
            kicker.SetLocalized(key);
            value.SetLocalized(number);
            description.SetLocalized(text);
            SetGauge(ratio);
            gaugeLabel.SetLocalized(legend);
            detailText.SetLocalized(note);
        }

        private void Metric(int index, string title, string number, string note, bool warn = false)
        {
            var m = metrics[index];
            m.Key.transform.parent.gameObject.SetActive(true);
            m.Key.SetLocalized(title);
            m.Value.SetLocalized(number);
            m.Note.SetLocalized(note);
            m.Note.color = warn ? Warning : Accent;
        }

        private void RefreshReadouts()
        {
            var sound = selectedDetail == "⟦operationsConsole.loudspeaker⟧";
            var lights = ActiveSpotlights;
            var lit = 0;
            for (int i=0; lights && i<TowerSpotlights.Count; i++) if (lights.IsOn(i)) lit++;
            replay.gameObject.SetActive(sound);
            nextGps.gameObject.SetActive(false);
            foreach (var metric in metrics)
                metric.Key.transform.parent.gameObject.SetActive(selectedDetail != SpotlightTitle);
            detailText.gameObject.SetActive(selectedDetail != "⟦operationsConsole.priorities⟧");
            switch (selectedDetail)
            {
                case SpotlightTitle:
                    Hero("⟦operationsWorkspace.perimeter⟧", $"⟦operationsWorkspace.of¦{lit}¦{TowerSpotlights.Count}⟧", "⟦operationsWorkspace.control_each_side_of_the⟧",
                        (float)lit/TowerSpotlights.Count,$"⟦operationsWorkspace.lighting_load_kw¦{lit*.6f:F1}⟧","⟦operationsWorkspace.k_turn_all_lights_on⟧");
                    break;
                case "⟦operationsConsole.shift_time⟧":
                    var result = ShiftOutcomeEvaluator.Evaluate(root.Session,root.IncidentService.Incidents);
                    var duration = TimeSpan.FromSeconds(Math.Max(0,Time.unscaledTimeAsDouble-shiftStartedAt));
                    var total = result.ResolvedIncidents + result.UnresolvedIncidents;
                    Hero("⟦operationsWorkspace.since_shift_start⟧",$"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}",
                        $"{DateTime.Now:HH:mm}  ·  {(lighting.IsNight ? "⟦ui.night_shift⟧" : "⟦ui.day_shift⟧")}",
                        total == 0 ? 0 : (float)result.ResolvedIncidents/total,$"⟦operationsWorkspace.calls_closed_of¦{result.ResolvedIncidents}¦{total}⟧",
                        result.UnresolvedIncidents > 0 ? "⟦operationsWorkspace.open_calls_will_go_unanswered⟧" : "⟦operationsWorkspace.all_calls_handled_you_can⟧");
                    Metric(0,"⟦operationsWorkspace.done⟧",result.ResolvedIncidents.ToString(),"⟦operationsWorkspace.closed_calls⟧");
                    Metric(1,"⟦operationsWorkspace.active⟧",result.UnresolvedIncidents.ToString(),"⟦operationsWorkspace.awaiting_resolution⟧",result.UnresolvedIncidents>0);
                    Metric(2,"⟦operationsWorkspace.escalations⟧",result.EscalatedIncidents.ToString(),"⟦operationsWorkspace.response_deadline_passed⟧",result.EscalatedIncidents>0);
                    Metric(3,"⟦operationsWorkspace.result⟧",$"⟦operationsWorkspace.pts¦{result.Score}⟧","⟦operationsWorkspace.current_shift_score⟧");
                    break;
                case "⟦operationsConsole.loudspeaker⟧":
                    var playing = speaker && speaker.isPlaying;
                    replay.interactable = !playing;
                    Hero("⟦operationsWorkspace.outdoor_alert⟧",playing ? "⟦operationsWorkspace.on_air⟧" : "⟦operationsFlood.sent⟧",
                        "⟦operationsWorkspace.alarm_at_the_base_of⟧",playing ? speaker.time/siren.length : 1,
                        playing ? "⟦operationsWorkspace.broadcasting⟧" : "⟦operationsWorkspace.broadcast_complete⟧","⟦operationsWorkspace.repeat_once_the_signal_ends⟧");
                    Metric(0,"⟦operationsWorkspace.source⟧","⟦dispatcherRadio.tower_a⟧","⟦operationsWorkspace.local_loudspeaker⟧");
                    Metric(1,"⟦operationsWorkspace.duration⟧",$"⟦operationsWorkspace.s¦{siren.length:F1}⟧","⟦operationsWorkspace.single_alarm⟧");
                    Metric(2,"⟦operationsWorkspace.falloff⟧",$"⟦operationsWorkspace.from_m¦{speaker.minDistance:F0}⟧","⟦operationsWorkspace.volume_drops_with_distance⟧");
                    Metric(3,"⟦operationsWorkspace.channel⟧",playing ? "⟦operationsWorkspace.busy⟧" : "⟦operationsWorkspace.clear⟧",playing ? "⟦operationsWorkspace.transmitting⟧" : "⟦operationsWorkspace.ready_to_repeat⟧",playing);
                    break;
                case "⟦operationsConsole.power_grid⟧":
                    var motors = infrastructure.MovingCount;
                    float load = 1.4f + lit*.6f + motors*1.2f;
                    Hero("⟦operationsWorkspace.backup_load⟧",$"⟦operationsWorkspace.kw¦{load:F1}⟧",load > 4.2f ? "⟦operationsWorkspace.high_load_turn_off_unused⟧" : "⟦operationsWorkspace.load_normal⟧",
                        load/6,"⟦operationsWorkspace.backup_power_kw⟧","⟦operationsWorkspace.control_gates_from_the_main⟧");
                    for (int i=0; i<2; i++) Metric(i,i==0 ? "⟦operationsWorkspace.north_gate⟧" : "⟦operationsWorkspace.west_gate⟧",
                        infrastructure.IsOpen(i) ? "⟦operationsWorkspace.open⟧" : "⟦operationsWorkspace.closed⟧","⟦operationsWorkspace.reserve_perimeter⟧",infrastructure.IsOpen(i));
                    Metric(2,"⟦operationsWorkspace.lighting⟧",$"⟦operationsWorkspace.kw_721¦{lit*.6f:F1}⟧",$"⟦operationsWorkspace.lights_on¦{lit}⟧");
                    Metric(3,"⟦operationsWorkspace.motors⟧",$"⟦operationsWorkspace.kw_724¦{motors*1.2f:F1}⟧",$"⟦operationsWorkspace.moving¦{motors}⟧");
                    break;
                case "⟦operationsConsole.priorities⟧":
                    var status = PrioritySummary();
                    var calls = PriorityCalls();
                    var call = calls.FirstOrDefault(c=>c.Id==priorityIncidentId);
                    Hero("⟦operationsWorkspace.signal_queue⟧",call==null ? "⟦operationsWorkspace.no_calls⟧" : IncidentTypeName(call.Type),status,
                        calls.Length==0 ? 0 : (float)calls.Count(c=>c.IsPublished)/calls.Length,
                        $"⟦operationsWorkspace.sent_to_tower_a_of¦{calls.Count(c=>c.IsPublished)}¦{calls.Length}⟧","");
                    Metric(0,"⟦operationsWorkspace.sector⟧",call==null ? "—" : SectorName(call.SectorId),"⟦operationsWorkspace.incident_location⟧");
                    Metric(1,"⟦operationsWorkspace.urgency⟧",call==null ? "—" : PriorityName(call.Priority),"⟦operationsWorkspace.response_priority⟧",call!=null && (int)call.Priority>=3);
                    Metric(2,"⟦operationsWorkspace.link⟧",call==null ? "⟦operationsWorkspace.waiting⟧" : call.IsPublished ? "⟦operationsFlood.sent⟧" : "⟦operationsWorkspace.draft⟧","⟦operationsWorkspace.publish_for_observer⟧");
                    Metric(3,"⟦operationsWorkspace.queued⟧",calls.Length.ToString(),"⟦operationsWorkspace.awaiting_assignment⟧");
                    break;
                case "⟦operationsConsole.help⟧":
                    Hero("⟦operationsWorkspace.link⟧","⟦operationsConsole.help⟧","⟦operationsWorkspace.open_the_log_at_the⟧",0,"⟦operationsWorkspace.terminal_required⟧","");
                    foreach (var metric in metrics) metric.Key.transform.parent.gameObject.SetActive(false);
                    break;
                case "⟦operationsConsole.team_gps⟧":
                    RefreshRoutes();
                    break;
            }
        }

        private void RefreshRoutes()
        {
            var units = root.Patrols.Units.Where(u=>u.Status==PatrolUnitStatus.Dispatched).ToArray();
            var arrived = units.Count(u=>u.HasArrived);
            int pages = Math.Max(1,(units.Length+3)/4);
            gpsPage %= pages;
            Hero("⟦operationsWorkspace.team_missions⟧",$"⟦operationsWorkspace.en_route¦{units.Length-arrived}⟧",units.Length==0 ? "⟦operationsWorkspace.no_teams_currently_deployed⟧" : $"⟦operationsWorkspace.teams_on_site¦{arrived}⟧",
                units.Length==0 ? 0 : (float)arrived/units.Length,$"⟦operationsWorkspace.arrived_of¦{arrived}¦{units.Length}⟧",$"⟦operationsWorkspace.routes_page_of¦{gpsPage+1}¦{pages}⟧");
            nextGps.gameObject.SetActive(pages>1);
            if (units.Length==0)
            {
                for (int towerIndex=0;towerIndex<2;towerIndex++)
                {
                    var tower = towerIndex==0 ? TowerId.North : TowerId.South;
                    var roster = root.Patrols.Units.Where(u=>u.Owner==tower).ToArray();
                    var ready = roster.Count(u=>u.Status==PatrolUnitStatus.Available);
                    var name = towerIndex==0 ? "⟦operationsWorkspace.tower_a⟧" : "⟦operationsWorkspace.tower_b⟧";
                    Metric(towerIndex,name+"⟦operationsWorkspace.readiness⟧",$"⟦operationsWorkspace.of_750¦{ready}¦{roster.Length}⟧","⟦operationsWorkspace.available_teams⟧",ready==0);
                    Metric(towerIndex+2,name+"⟦operationsWorkspace.specialties⟧",
                        string.Join(" · ",roster.Select(u=>TeamName(u.Type)).Distinct()),"⟦operationsWorkspace.shift_roster⟧");
                }
                detailText.SetLocalized("⟦operationsWorkspace.team_routes_and_arrival_times⟧");
                return;
            }
            for (int i=0; i<4; i++)
            {
                int index = gpsPage*4+i;
                if (index>=units.Length)
                {
                    metrics[i].Key.transform.parent.gameObject.SetActive(false);
                    continue;
                }
                var unit = units[index];
                var call = root.Incidents.Incidents.FirstOrDefault(c=>c.Id==unit.AssignmentId);
                var route = call == null ? "" : SectorName(PatrolSector(unit,call)) + (unit.HasArrived ? "" : " → "+SectorName(call.SectorId));
                Metric(i,TeamName(unit.Type)+" · "+unit.Id,unit.HasArrived ? (root.Teams.Status(unit.AssignmentId) ?? "⟦operationsWorkspace.on_site⟧") : $"⟦operationsWorkspace.eta_s¦{Math.Ceiling(unit.TravelRemaining.TotalSeconds)}⟧",route+"\n"+unit.AssignmentId);
            }
        }
        private void BuildJournal()
        {
            var panel = (RectTransform)legacyHud.transform;
            panel.SetParent(sheet,false);
            panel.localScale = Vector3.one;
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.up;
            panel.anchoredPosition = new Vector2(36,-114);
            panel.sizeDelta = new Vector2(812,532);
            ShowLegacyHud(false);
            var border = (RectTransform)panel.Find("Dispatch border");
            if (border) border.sizeDelta = new Vector2(812,1);
            var pages = new[] {"Dispatch calls","Dispatch radio","Dispatch teams","Dispatch views"};
            foreach (var name in pages)
            {
                var page = (RectTransform)panel.Find(name);
                page.anchorMin = page.anchorMax = page.pivot = Vector2.up;
                page.anchoredPosition = new Vector2(325,-87);
                page.localScale = Vector3.one * 1.39f;
            }
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                if (button.transform.parent != panel) continue;
                var label = button.GetComponentInChildren<Text>(true);
                if (label) Fill(label.rectTransform);
            }
            var tabs = new[] {"Calls tab","Radio tab","Teams tab","Views tab"};
            var titles = new[] {"⟦operationsWorkspace.calls⟧","⟦operationsWorkspace.radio⟧","⟦operationsConsole.teams⟧","⟦operationsWorkspace.views⟧"};
            void Place(string name,float x,float y,float w,float h)
            {
                var item = (RectTransform)panel.Find(name);
                if (!item) return;
                item.anchorMin = item.anchorMax = item.pivot = Vector2.up;
                item.anchoredPosition = new Vector2(x,-y);
                item.sizeDelta = new Vector2(w,h);
                if (item.TryGetComponent<Text>(out var text))
                {
                    text.fontSize = 16;
                    text.horizontalOverflow = HorizontalWrapMode.Wrap;
                    text.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }
            for (int i=0;i<tabs.Length;i++)
            {
                Place(tabs[i],18+i*196,17,186,49);
                var tab = panel.Find(tabs[i]).GetComponent<Button>();
                if (i>1) Caption(tab,titles[i]);
                tab.GetComponentInChildren<Text>().fontSize = TypeScale.BodyLarge;
                Hover(tab,hint,new[] {"⟦operationsWorkspace.call_deadlines_and_status⟧","⟦operationsWorkspace.help_between_towers⟧","⟦operationsWorkspace.choose_a_specific_team⟧","⟦operationsWorkspace.change_viewing_direction⟧"}[i]);
            }
            Place("Session-Label",22,82,270,30);
            Place("Direction-Label",22,114,142,30);
            Place("Transition-Label",166,114,139,30);
            Place("Action-Hint-Label",22,149,278,82);
            Place("Outcome-Label",320,463,467,60);
            var actions = new[] {"Next Call","Locate Incident","Dispatch Next","Complete Patrol","Finish Shift","Start Shift"};
            var captions = new[] {"⟦operationsConsole.next_call⟧","⟦operationsWorkspace.locate_sector⟧","⟦operationsWorkspace.send_team⟧","⟦operationsWorkspace.finish_mission⟧","⟦operationsConsole.end_shift⟧","⟦observationPanelController.start_shift⟧"};
            for (int i=0;i<actions.Length;i++)
            {
                var name = actions[i]+"-Button";
                Place(name,22,236+Math.Min(i,4)*55,274,45);
                var action = panel.Find(name).GetComponent<Button>();
                var text = action.GetComponentInChildren<Text>(true);
                text.SetLocalized(captions[i]);
                text.fontSize = 16;
                Hover(action,hint,captions[i]);
            }
            foreach (var pair in new (string path,string title)[] {
                ("Dispatch calls/Calls title","⟦operationsWorkspace.incidents⟧"),("Dispatch radio/Radio title","⟦operationsWorkspace.partner_assistance⟧"),
                ("Dispatch radio/Request Help-Button","⟦operationsWorkspace.request⟧"),("Dispatch radio/Complete Help-Button","⟦operationsFlood.complete⟧"),
                ("Dispatch radio/North Tower-Button","⟦dispatcherRadio.tower_a⟧"),("Dispatch radio/South Tower-Button","⟦dispatcherRadio.tower_b⟧"),
                ("Dispatch views/Views title","⟦operationsWorkspace.view_direction⟧"),("Dispatch views/North-Button","⟦observationPanelController.north⟧"),
                ("Dispatch views/South-Button","⟦observationPanelController.south⟧"),("Dispatch views/East-Button","⟦observationPanelController.east⟧"),("Dispatch views/West-Button","⟦observationPanelController.west⟧")})
            {
                var item = panel.Find(pair.path);
                if (item) item.GetComponentInChildren<Text>(true).SetLocalized(pair.title);
            }
        }

        private void OpenJournal(int tab)
        {
            ResetWorkspace();
            dispatchOpen = true;
            ShowLegacyHud(true);
            drawer.OpenPage(tab);
        }

        private IEnumerator PreviewTools(string prefix, bool observer)
        {
            for (int i=0;i<6;i++)
            {
                ActivateTool(observer,i);
                yield return new WaitForSecondsRealtime(.4f);
                ScreenCapture.CaptureScreenshot(prefix + (observer ? "-a" : "-b") + i + ".png");
                yield return new WaitForEndOfFrame();
                BackFromWorkspace();
                yield return null;
            }
        }
    }
}
