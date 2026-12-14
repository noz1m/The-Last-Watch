using System;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class OperationsConsole
    {
        private RectTransform floodLayer, floodCard;
        private Text floodKicker, floodHeading, floodStats, floodCopy, floodNote, floodTicker;
        private Button campaignButton, floodLeft, floodRight, floodBack;
        private readonly Button[] floodRows = new Button[4], priorities = new Button[4];
        private readonly string[] rowIds = new string[4];
        private bool floodLobby, confirmNew, oldInterface, oldVisible;
        private CursorLockMode oldLock;
        private int shownChapter = -1;
        private float floodRefresh;
        private string feedback = "";
        private RectTransform floodMeters;
        private readonly Image[] meterBars = new Image[3];
        private readonly Text[] meterLabels = new Text[3];
        private Text chapterProgress;
        private readonly Image[] callProgress = new Image[FloodCampaign.CallsPerChapter];
        private readonly System.Collections.Generic.HashSet<string> heardCalls = new();
        private bool wasDisconnected;

        private void BuildIndicators()
        {
            floodMeters = Rect(floodCard,"⟦operationsFlood.reserve_status⟧", Vector2.up, new Vector2(32,-95),new Vector2(760,42));
            for (int i=0;i<meterBars.Length;i++)
            {
                var x = i*258;
                meterLabels[i] = Label(floodMeters,"",new Rect(x,0,244,24),16,Ink);
                var track = Rect(floodMeters,"⟦operationsFlood.gauge⟧",Vector2.up,new Vector2(x,-29),new Vector2(244,5));
                track.gameObject.AddComponent<Image>().color = new Color32(50,68,79,255);
                meterBars[i] = Rect(track,"⟦operationsFlood.level⟧",Vector2.up,Vector2.zero,new Vector2(244,5)).gameObject.AddComponent<Image>();
                foreach (var threshold in new[]{40,75})
                    Rect(track,"⟦operationsFlood.threshold⟧",Vector2.up,new Vector2(2.44f*threshold,2),new Vector2(2,9))
                        .gameObject.AddComponent<Image>().color = Ink;
            }
            chapterProgress = Label(floodMeters,"",new Rect(530,-68,230,21),14,Muted,TextAnchor.MiddleRight);
            for (int i=0;i<callProgress.Length;i++)
                callProgress[i] = Rect(floodMeters,$"⟦operationsFlood.mission_indicator¦{i+1}⟧",Vector2.up,new Vector2(599+i*24,42),new Vector2(17,6))
                    .gameObject.AddComponent<Image>();
        }

        private void DrawIndicators(FloodCampaign game)
        {
            void Meter(int index,string name,int value)
            {
                meterLabels[index].SetLocalized($"{name}   {value}  •  " +
                    (value < 40 ? "⟦operationsFlood.at_risk⟧" : value >= 75 ? "⟦operationsFlood.stable⟧" : "⟦operationsFlood.under_control⟧"));
                meterBars[index].rectTransform.sizeDelta = new Vector2(2.44f*value,5);
                meterBars[index].color = value < 40 ? Warning : value >= 75 ? Accent : new Color32(131,178,211,255);
            }
            Meter(0,"⟦floodCampaign.people⟧",game.people);
            Meter(1,"⟦floodCampaign.nature⟧",game.nature);
            Meter(2,"⟦floodCampaign.access⟧",game.access);
            int done=0;
            for (int i=0;i<callProgress.Length;i++)
            {
                bool closed = false;
                if (i < game.issued)
                {
                    var id = $"D{game.Day:00}-{game.Part}-{i+1}";
                    foreach (var call in root.IncidentService.Incidents)
                        if (call.Id == id) { closed = call.Status == IncidentStatus.Resolved; break; }
                }
                if (closed) done++;
                callProgress[i].color = closed ? Accent : i<game.issued ? Warning : new Color32(60,81,92,255);
            }
            chapterProgress.SetLocalized($"⟦operationsFlood.closed¦{done}¦{callProgress.Length}⟧");
        }

        private static string Stats(FloodCampaign g) =>
            $"⟦operationsFlood.people_nature_access¦{g.people}¦{g.nature}¦{g.access}⟧";

        private void BuildFlood(RectTransform parent)
        {
            floodTicker = Label(parent,"",new Rect(22,12,600,36),16,Ink);
            floodTicker.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            floodLayer = Layer(parent,"⟦operationsFlood.operations_log⟧");
            Dim(floodLayer,new Color32(4,12,17,201));
            floodCard = Panel(floodLayer,"⟦operationsFlood.high_water⟧",Vector2.one*.5f,Vector2.zero,new Vector2(824,570));
            floodKicker = Label(floodCard,"",new Rect(32,20,520,26),16,Accent);
            floodKicker.resizeTextForBestFit = true;
            floodKicker.resizeTextMinSize = 13;
            floodKicker.resizeTextMaxSize = 16;
            floodHeading = Label(floodCard,"",new Rect(30,49,760,48),32,Ink);
            floodStats = Label(floodCard,"",new Rect(32,101,760,29),18,Accent);
            floodCopy = Label(floodCard,"",new Rect(32,145,760,253),19,Ink,TextAnchor.UpperLeft);
            BuildIndicators();
            floodCopy.resizeTextForBestFit = true;
            floodCopy.resizeTextMinSize = 16;
            floodCopy.resizeTextMaxSize = 19;
            for (var i=0;i<4;i++)
            {
                int index = i;
                floodRows[i] = Button(floodCard,"⟦operationsFlood.call⟧",new Rect(32,207+i*52,580,46),()=>HandleRow(index,false));
                floodRows[i].name = LocalizationManager.HierarchyName($"⟦operationsFlood.mission_card¦{i+1}⟧");
                priorities[i] = Button(floodCard,"⟦operationsFlood.priority⟧",new Rect(620,207+i*52,172,46),()=>HandleRow(index,true));
            }
            floodNote = Label(floodCard,"",new Rect(32,420,760,46),16,Warning);
            floodLeft = Button(floodCard,"⟦operationsFlood.accept⟧",new Rect(32,475,303,64),()=>FloodAction(1),true);
            floodRight = Button(floodCard,"⟦operationsFlood.switch_post⟧",new Rect(345,475,303,64),()=>FloodAction(2));
            floodBack = Button(floodCard,"⟦operationsFlood.back⟧",new Rect(658,475,134,64),CloseFlood);
            floodLayer.gameObject.SetActive(false);
        }

        private void OpenFlood(bool fromLobby)
        {
            if (floodLayer.gameObject.activeSelf) return;
            floodLobby = fromLobby;
            confirmNew = false;
            feedback = "";
            oldInterface = player.IsInterfaceOpen;
            oldVisible = Cursor.visible;
            oldLock = Cursor.lockState;
            player.IsInterfaceOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            floodLayer.SetAsLastSibling();
            floodLayer.gameObject.SetActive(true);
            DrawFlood();
        }

        private void CloseFlood()
        {
            if (!floodLayer.gameObject.activeSelf) return;
            floodLayer.gameObject.SetActive(false);
            player.IsInterfaceOpen = oldInterface;
            Cursor.lockState = oldLock;
            Cursor.visible = oldVisible;
        }

        private void FloodAction(int side)
        {
            var director = root.Flood;
            if (floodLobby)
            {
                if (coop.IsGuest || !campaignButton.interactable || root.Session.State != GameSessionState.NotStarted) return;
                if (director.HasSave && side == 2 && !confirmNew) { confirmNew = true; DrawFlood(); return; }
                if (!director.HasSave && side == 2) { CloseFlood(); return; }
                if (!director.Begin(side == 1 && director.HasSave)) { DrawFlood(); return; }
                CloseFlood();
                Play();
                return;
            }
            if (coop.PlayingOnline && !coop.Connected) { ReturnToLobby(); return; }
            if (director.Game.Briefing)
            {
                director.Choose(side);
                if (!coop.PlayingOnline) stations.TrySwitch(TowerId.South);
                feedback = "";
            }
            else if (side == 1) { CloseFlood(); return; }
            else if (!coop.PlayingOnline)
            {
                stations.TrySwitch(stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North);
                feedback = "";
            }
            DrawFlood();
        }

        private bool UpdateFlood(Keyboard keyboard, bool escape)
        {
            var game = root.Flood.Game;
            var open = floodLayer.gameObject.activeSelf;
            var tab = keyboard?.tabKey.wasPressedThisFrame == true;
            floodTicker.enabled = game != null && !open && !InMenu;
            if (open && (escape || tab || floodLobby && root.Session.State != GameSessionState.NotStarted))
            {
                CloseFlood();
                return true;
            }
            if (game != null && root.Session.State == GameSessionState.Finished)
            {
                CloseFlood();
                if (!shiftOutcomePanel.gameObject.activeSelf) ShowShiftOutcome();
                return true;
            }
            if (game != null && !game.Finished && !InMenu)
            {
                if (shownChapter != game.chapter)
                {
                    shownChapter = game.chapter;
                    if (game.Part == 1) heardCalls.Clear();
                    feedback = "";
                    lighting.SetNight(game.Part == 3);
                    weather.SetWeather(game.Day switch {
                        5 or 9 => ReserveWeather.State.Storm,
                        1 or 2 or 6 or 8 => ReserveWeather.State.Rain,
                        _ => ReserveWeather.State.Clear
                    });
                    OpenFlood(false);
                }
                else if (tab) OpenFlood(false);
                if (Time.unscaledTime >= floodRefresh)
                {
                    // In solo play the operator is responsible for both desks. Online A hears
                    // only published calls, including when B publishes out of arrival order.
                    foreach (var call in root.Incidents.VisibleTo(coop.PlayingOnline ? stations.ActiveTower : TowerId.South))
                    {
                        if (!heardCalls.Add(call.Id) || !call.IsAwaitingDispatch) continue;
                        radio.PlayReceiveTone();
                    }
                    var count = root.Incidents.VisibleTo(stations.ActiveTower).Count(i=>i.Status != IncidentStatus.Resolved);
                    floodTicker.SetLocalized($"⟦operationsFlood.tab_day¦{game.Day:00}⟧" +
                        (game.Briefing ? "⟦operationsFlood.decision_needed⟧" : $"⟦operationsFlood.active¦{count}¦{game.issued}⟧") + "   " + root.Flood.Error);
                    if (floodLayer.gameObject.activeSelf) DrawFlood();
                    floodRefresh = Time.unscaledTime + .2f;
                }
            }
            bool disconnected = game != null && coop.PlayingOnline && !coop.Connected;
            if (disconnected && !wasDisconnected && !InMenu) OpenFlood(false);
            wasDisconnected = disconnected;
            if (!floodLayer.gameObject.activeSelf) return false;
            var size = floodLayer.rect.size;
            floodCard.localScale = Vector3.one * Mathf.Min(1f,Mathf.Min(size.x/860f,size.y/606f));
            return true;
        }

        private void DrawFlood()
        {
            var director = root.Flood;
            var game = director.Game;
            var onDuty = !floodLobby && game != null && !game.Briefing && !game.Finished;
            floodLeft.interactable = floodRight.interactable = true;
            floodNote.SetLocalized(director.Error);
            floodStats.gameObject.SetActive(floodLobby);
            floodMeters.gameObject.SetActive(!floodLobby);
            if (!floodLobby && coop.PlayingOnline && !coop.Connected)
            {
                floodNote.SetLocalized("⟦operationsFlood.disconnected_the_host_saves_progress⟧");
                Caption(floodLeft,"⟦operationsFlood.main_menu⟧");
                floodRight.gameObject.SetActive(false);
                for (int i=0;i<4;i++)
                {
                    floodRows[i].gameObject.SetActive(false);
                    priorities[i].gameObject.SetActive(false);
                }
                return;
            }
            Caption(floodBack, floodLobby ? "⟦operationsFlood.back⟧" : "⟦operationsFlood.close_ntab⟧");
            for (int i=0;!onDuty && i<4;i++)
            {
                floodRows[i].gameObject.SetActive(false);
                priorities[i].gameObject.SetActive(false);
            }
            if (floodLobby)
            {
                floodKicker.SetLocalized("⟦operationsFlood.reserve_story_campaign⟧");
                floodHeading.SetLocalized("⟦operationsFlood.high_water⟧");
                floodStats.SetLocalized("⟦operationsFlood.days_decisions_hours_operators⟧");
                floodCopy.SetLocalized("⟦operationsFlood.spring_floods_cut_off_the⟧");
                if (string.IsNullOrEmpty(director.Error)) floodNote.SetLocalized(confirmNew ?
                    "⟦operationsFlood.restart_your_first_decision_will⟧" :
                    "⟦operationsFlood.host_saves_automatically_every_seconds⟧");
                Caption(floodLeft,director.HasSave ? "⟦operationsFlood.continue⟧" : "⟦operationsFlood.start_duty⟧");
                Caption(floodRight,director.HasSave ? (confirmNew ? "⟦operationsFlood.confirm_new_game⟧" : "⟦operationsFlood.restart⟧") : "⟦operationsFlood.return_to_lobby⟧");
                floodRight.gameObject.SetActive(director.HasSave);
                return;
            }
            if (game == null || game.Finished) return;
            floodRight.gameObject.SetActive(true);
            var story = game.Story;
            var period = game.Part == 1 ? "⟦operationsFlood.morning⟧" : game.Part == 2 ? "⟦operationsFlood.day⟧" : "⟦operationsFlood.night⟧";
            floodKicker.SetLocalized($"⟦operationsFlood.high_water_day_of¦{game.Day:00}¦{period}¦{SectorName(ReserveSectors.All[story.Sector].Id)}⟧");
            floodHeading.SetLocalized(FloodStory.Titles[game.Day-1]);
            DrawIndicators(game);
            if (!onDuty)
            {
                floodCopy.SetLocalized(story.Message + "⟦operationsFlood.n_none_crew_is_available⟧" + game.lastReport);
                if (game.FollowUp != null)
                    floodCopy.SetLocalized(floodCopy.SourceText() + "⟦operationsFlood.n_nyesterday_morning⟧" + game.RadioMessage);
                if (string.IsNullOrEmpty(director.Error)) floodNote.SetLocalized(coop.IsGuest ? "⟦operationsFlood.host_decides⟧" :
                    "⟦operationsFlood.no_delays_otherwise_per_delay⟧");
                string Impact(IncidentType a, IncidentType b) => $"{FloodCampaign.Factor(a)} +5    /    {FloodCampaign.Factor(b)} −4";
                Caption(floodLeft,story.Left+"\n"+Impact(story.LeftRisk,story.RightRisk));
                Caption(floodRight,story.Right+"\n"+Impact(story.RightRisk,story.LeftRisk));
                floodLeft.interactable = floodRight.interactable = !coop.IsGuest;
                return;
            }
            var northRole = stations.ActiveTower == TowerId.North;
            var calls = root.Incidents.VisibleTo(stations.ActiveTower).Where(i=>i.Status != IncidentStatus.Resolved)
                .OrderByDescending(i=>i.Age).ThenBy(i=>i.Id).Take(4).ToArray();
            var remaining = Math.Max(0,(int)Math.Ceiling(game.next-game.elapsed));
            var status = game.issued == 7 ? "⟦operationsFlood.finish_missions⟧" :
                remaining == 0 ? "⟦operationsFlood.receiving_calls⟧" : $"⟦operationsFlood.next_contact_in_s¦{remaining}⟧";
            floodCopy.SetLocalized((northRole ? "⟦operationsFlood.a_dispatch_and_return⟧" : "⟦operationsFlood.b_priority_and_publication⟧") +
                $"     •     {game.issued}/7     •     {status}\n" + (game.choice == 1 ? story.Left : story.Right));
            var followUp = calls.FirstOrDefault(game.IsFollowUp);
            if (followUp != null)
                floodCopy.SetLocalized($"⟦operationsFlood.follow_up_n¦{game.issued}¦{status}⟧" + game.RadioMessage);
            for (int i=calls.Length;i<4;i++)
            {
                floodRows[i].gameObject.SetActive(false);
                priorities[i].gameObject.SetActive(false);
            }
            if (calls.Any(c=>!c.IsPublished)) feedback = "";
            if (followUp != null && !northRole && !followUp.IsPublished)
                feedback = "⟦operationsFlood.normal_priority_for_routine_checks⟧";
            if (calls.Length == 0) floodCopy.SetLocalized(floodCopy.SourceText() + "\n\n" + (northRole ? (coop.PlayingOnline ? "⟦operationsFlood.no_published_calls_check_contact⟧" :
                root.IncidentService.Incidents.Any(i=>!i.IsPublished) ? "⟦operationsFlood.b_received_a_signal_switch⟧" : "⟦operationsFlood.channel_clear_await_signal⟧") : "⟦operationsFlood.channel_clear_await_signal⟧"));
            for (int i=0;i<calls.Length;i++) DrawRow(i,calls[i],northRole);
            if (string.IsNullOrEmpty(director.Error)) floodNote.SetLocalized(string.IsNullOrEmpty(feedback) ?
                (northRole ? "⟦operationsFlood.escalation_in_s_dispatch_a⟧" :
                "⟦operationsFlood.set_priority_on_the_right⟧") : feedback);
            Caption(floodLeft,"⟦operationsFlood.back_to_desk⟧");
            Caption(floodRight,northRole ? "⟦operationsFlood.go_to_b_signals⟧" : "⟦operationsFlood.go_to_a_missions⟧");
            floodRight.gameObject.SetActive(!coop.PlayingOnline);
        }

        private PatrolUnit Available(Incident call) => root.Patrols.Units.FirstOrDefault(u =>
            u.Owner == TowerId.North && u.Status == PatrolUnitStatus.Available && u.Type == PatrolSpecialization.RequiredFor(call.Type));

        private void DrawRow(int i, Incident call, bool northRole)
        {
            rowIds[i] = call.Id;
            var row = floodRows[i];
            row.gameObject.SetActive(true);
            priorities[i].gameObject.SetActive(true);
            priorities[i].interactable = !northRole && call.IsAwaitingDispatch;
            Caption(priorities[i],PriorityName(call.Priority) + (priorities[i].interactable ? "  ›" : ""));
            var assigned = call.Status == IncidentStatus.Assigned;
            var unit = assigned ? root.Patrols.Get(call.AssignedUnitId) : Available(call);
            var action = assigned ? (unit.HasArrived ? (root.Teams.Status(call.Id) ?? "⟦operationsFlood.complete⟧") : $"⟦operationsFlood.en_route_s¦{Math.Ceiling(unit.TravelRemaining.TotalSeconds)}⟧") :
                !northRole ? (call.IsPublished ? "⟦operationsFlood.sent⟧" : "⟦operationsConsole.publish⟧") :
                unit == null ? "⟦operationsFlood.team_busy⟧" : "⟦operationsConsole.dispatch_405⟧";
            row.interactable = assigned ? unit.HasArrived && !root.Teams.Busy(call.Id) && unit.Owner == stations.ActiveTower :
                northRole ? unit != null : !call.IsPublished;
            var secondsLeft = Math.Max(0,30 - (int)call.Age.TotalSeconds);
            bool reached = assigned && unit.HasArrived && call.HasFieldResponse;
            var age = call.WasEscalated ? "⟦operationsFlood.escalated⟧" : reached ? "⟦operationsFlood.on_time⟧" : $"⟦operationsFlood.s_left¦{secondsLeft}⟧";
            row.GetComponentInChildren<Text>().color = call.WasEscalated || (!reached && secondsLeft <= 8) ? Warning : Ink;
            string detail = root.Flood.Game.Detail(call);
            Caption(row,$"{SectorName(call.SectorId)}  /  {IncidentTypeName(call.Type)}  •  {age}\n{(assigned || northRole ? TeamName(PatrolSpecialization.RequiredFor(call.Type)) : detail)}    •    {action}");
        }

        private void HandleRow(int index, bool priority)
        {
            var call = root.Incidents.VisibleTo(stations.ActiveTower).FirstOrDefault(i=>i.Id == rowIds[index]);
            if (call == null || call.Status == IncidentStatus.Resolved) return;
            var southRole = stations.ActiveTower == TowerId.South;
            if (call.IsAwaitingDispatch && southRole)
            {
                var value = priority ? (IncidentPriority)((int)call.Priority%4+1) : call.Priority;
                if (!coop.Relay(priority ? CoopAction.SetPriority : CoopAction.PublishIncident,call.Id,value.ToString()))
                {
                    if (priority) root.Incidents.SetPriority(TowerId.South,call.Id,value);
                    else root.IncidentService.Publish(TowerId.South,call.Id,value);
                }
                feedback = priority ? "" : "⟦operationsFlood.sent_to_a_standard_priority⟧" + PriorityName(root.Flood.Game.TargetPriority(call));
            }
            else if (call.IsAwaitingDispatch && !priority && !southRole && Available(call) is PatrolUnit unit)
            {
                root.IncidentService.AssignUnit(TowerId.North,call.Id,unit.Id);
                feedback = $"⟦operationsFlood.deployed_track_mission_status¦{TeamName(unit.Type)}⟧";
            }
            else if (!priority && call.Status == IncidentStatus.Assigned)
            {
                var patrol = root.Patrols.Get(call.AssignedUnitId);
                if (!patrol.HasArrived || patrol.Owner != stations.ActiveTower || root.Teams.Busy(call.Id)) return;
                if (!coop.Relay(CoopAction.CompletePatrol,call.Id)) root.IncidentService.Resolve(call.Id);
                feedback = SectorName(call.SectorId) + "⟦operationsFlood.mission_complete⟧";
            }
            DrawFlood();
        }
    }
}
