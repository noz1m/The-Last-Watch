using System.Linq;
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class SituationPanelController : MonoBehaviour
    {
        [SerializeField] private Text situationLabel;
        [SerializeField] private Text incidentsLabel;
        [SerializeField] private Text assistanceLabel;
        [SerializeField] private Button dispatchNextButton;
        [SerializeField] private Button nextCallButton;
        [SerializeField] private Button locateIncidentButton;
        [SerializeField] private Button completePatrolButton;
        [SerializeField] private Button requestHelpButton;
        [SerializeField] private Button acceptHelpButton;
        [SerializeField] private Button completeHelpButton;
        [SerializeField] private Button northTowerButton;
        [SerializeField] private Button southTowerButton;
        [SerializeField] private AudioSource notificationSource;
        [SerializeField] private AudioClip criticalIncidentClip;
        [SerializeField] private AudioClip assistanceClip;
        [SerializeField] private Text notificationLabel;
        [SerializeField] private Text actionHintLabel;
        [SerializeField] private Text outcomeLabel;
        [SerializeField] private Text callsTabLabel;
        [SerializeField] private Text radioTabLabel;
        [SerializeField] private PatrolTeamPicker teamPicker;
        [SerializeField] private float notificationDuration = 3f;
        [SerializeField] private TowerId tower = TowerId.North;

        private GameCompositionRoot root;
        private IncidentSimulationController simulation;
        private ReserveCoopSession coop;
        private string selectedIncidentId;

        private void Awake()
        {
            if (notificationSource) WatchAudio.Route(notificationSource, Bus.UI);
            root = FindAnyObjectByType<GameCompositionRoot>();
            coop = root == null ? null : root.GetComponent<ReserveCoopSession>();
            if (teamPicker != null) teamPicker.Bind(Refresh);
            if (dispatchNextButton != null) dispatchNextButton.onClick.AddListener(DispatchSelected);
            if (nextCallButton != null) nextCallButton.onClick.AddListener(SelectNextCall);
            if (locateIncidentButton != null) locateIncidentButton.onClick.AddListener(LocateIncident);
            if (completePatrolButton != null) completePatrolButton.onClick.AddListener(CompletePatrol);
            if (requestHelpButton != null) requestHelpButton.onClick.AddListener(RequestHelp);
            if (acceptHelpButton != null) acceptHelpButton.onClick.AddListener(AcceptHelp);
            if (completeHelpButton != null) completeHelpButton.onClick.AddListener(CompleteHelp);
            if (northTowerButton != null) northTowerButton.onClick.AddListener(SelectNorthTower);
            if (southTowerButton != null) southTowerButton.onClick.AddListener(SelectSouthTower);
            if (root != null)
            {
                simulation = root.GetComponent<IncidentSimulationController>();
                root.IncidentService.IncidentChanged += RefreshAfterIncidentChange;
                root.IncidentService.PatrolArrived += NotifyPatrolArrival;
                root.IncidentService.TimeAdvanced += Refresh;
                root.AssistanceService.RequestChanged += RefreshAfterAssistanceChange;
                root.SessionService.StateChanged += RefreshAfterSessionChange;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (notificationRoutine != null) StopCoroutine(notificationRoutine);
            notificationRoutine = null;
            if (notificationLabel != null) notificationLabel.enabled = false;
        }

        private void OnDestroy()
        {
            if (dispatchNextButton != null) dispatchNextButton.onClick.RemoveListener(DispatchSelected);
            if (nextCallButton != null) nextCallButton.onClick.RemoveListener(SelectNextCall);
            if (locateIncidentButton != null) locateIncidentButton.onClick.RemoveListener(LocateIncident);
            if (completePatrolButton != null) completePatrolButton.onClick.RemoveListener(CompletePatrol);
            if (root != null)
            {
                root.IncidentService.IncidentChanged -= RefreshAfterIncidentChange;
                root.IncidentService.PatrolArrived -= NotifyPatrolArrival;
                root.IncidentService.TimeAdvanced -= Refresh;
                root.AssistanceService.RequestChanged -= RefreshAfterAssistanceChange;
                root.SessionService.StateChanged -= RefreshAfterSessionChange;
            }
        }

        public void Refresh()
        {
            if (root == null || situationLabel == null)
            {
                return;
            }

            UpdateTowerButtonVisuals();
            var selectedIncident = GetSelectedIncident();
            if (teamPicker != null) teamPicker.Refresh(root.Patrols, tower, GetAssignmentSector);

            var builder = new StringBuilder();
            situationLabel.supportRichText = true;
            builder.Append("⟦situationPanelController.teams_free⟧")
                .Append(root.ObservationService.CountAvailable(tower))
                .AppendLine();

            foreach (var sector in root.ObservationService.GetObservableSectors(tower))
            {
                if (sector.CanBeObservedBy(tower))
                {
                    builder.Append(GetSectorCaption(sector.Id))
                        .Append(": <color=")
                        .Append(GetConditionColor(sector.Condition))
                        .Append(">")
                        .Append(sector.Condition switch { SectorCondition.Stable => "⟦situationPanelController.calm⟧", SectorCondition.Alert => "⟦situationPanelController.alert⟧", SectorCondition.Damaged => "⟦situationPanelController.damage⟧", SectorCondition.Critical => "⟦situationPanelController.critical⟧", _ => "⟦situationPanelController.lost⟧" })
                        .Append("</color>")
                        .AppendLine();
                }
            }

            situationLabel.SetLocalized(builder.ToString());

            if (incidentsLabel != null)
            {
                incidentsLabel.supportRichText = true;
                var incidentsBuilder = new StringBuilder();
                var activeCalls = 0;
                var deadline = simulation != null ? simulation.IncidentDeadline : IncidentSimulationController.DefaultIncidentDeadline;
                foreach (var incident in root.Incidents.VisibleTo(tower))
                {
                    if (incident.Status != IncidentStatus.Resolved)
                    {
                        activeCalls++;
                        incidentsBuilder.Append(incident == selectedIncident ? "> " : "  ");
                        incidentsBuilder.Append("<color=").Append(GetPriorityColor(incident.Priority)).Append('>')
                            .Append(GetIncidentTitle(incident.Type)).Append("</color>")
                            .Append(" / ").Append(GetSectorCaption(incident.SectorId));
                        if (incident.Status == IncidentStatus.Assigned)
                        {
                            var unit = root.Patrols.Get(incident.AssignedUnitId);
                            incidentsBuilder.Append(" · ").Append(PatrolTeamPicker.Caption(unit));
                            incidentsBuilder.Append(unit.HasArrived
                                ? "  " + (root.Teams.Status(incident.Id) ?? "⟦operationsWorkspace.on_site⟧")
                                : "⟦situationPanelController.eta⟧" + Math.Ceiling(unit.TravelRemaining.TotalSeconds) + "⟦situationPanelController.s⟧");
                        }
                        incidentsBuilder.Append(incident.WasEscalated
                            ? "⟦situationPanelController.color_ff_a_f_overdue⟧"
                            : incident.HasFieldResponse && incident.Status == IncidentStatus.Assigned &&
                              root.Patrols.Get(incident.AssignedUnitId).HasArrived ? "⟦situationPanelController.on_time⟧"
                            : "⟦situationPanelController.remaining⟧" + Math.Max(0, Math.Ceiling((deadline - incident.Age).TotalSeconds)) + "⟦situationPanelController.s⟧");
                        incidentsBuilder.AppendLine();
                    }
                }

                incidentsLabel.SetLocalized(activeCalls == 0 ? "⟦situationPanelController.no_active_calls⟧" : incidentsBuilder.ToString());
                if (callsTabLabel != null) callsTabLabel.SetLocalized($"⟦situationPanelController.calls¦{activeCalls}⟧");
            }

            if (assistanceLabel != null)
            {
                var assistanceBuilder = new StringBuilder();
                var activeRequests = 0;
                foreach (var request in root.AssistanceService.Requests)
                {
                    if ((request.RequestingTower == tower || request.TargetTower == tower) &&
                        (request.Status == AssistanceRequestStatus.Requested ||
                         request.Status == AssistanceRequestStatus.Accepted))
                    {
                        activeRequests++;
                        var incident = root.Incidents.GetIncident(request.IncidentId);
                        var team = request.Status == AssistanceRequestStatus.Accepted
                            ? PatrolTeamPicker.Caption(root.Patrols.Get(request.AssignedUnitId))
                            : PatrolTeamPicker.Role(PatrolSpecialization.RequiredFor(incident.Type));
                        assistanceBuilder.Append(request.RequestingTower == TowerId.North ? "⟦securityDashboard.a⟧" : "⟦securityDashboard.b⟧")
                            .Append(" → ")
                            .Append(request.TargetTower == TowerId.North ? "⟦securityDashboard.a⟧" : "⟦securityDashboard.b⟧")
                            .Append(" · ")
                            .Append(team)
                            .Append(" / ")
                            .Append(GetSectorCaption(incident.SectorId))
                            .AppendLine();
                    }
                }

                assistanceLabel.SetLocalized(activeRequests == 0 ? "⟦situationPanelController.no_help_requests⟧" : assistanceBuilder.ToString());
                if (radioTabLabel != null) radioTabLabel.SetLocalized(activeRequests == 0 ? "⟦operationsWorkspace.radio⟧" : $"⟦situationPanelController.radio¦{activeRequests}⟧");
            }

            UpdateActionAvailability(selectedIncident);
            if (outcomeLabel != null)
            {
                var outcome = ShiftOutcomeEvaluator.Evaluate(
                    root.Session,
                    root.IncidentService.Incidents
                );
                outcomeLabel.SetLocalized(outcome.Status == ShiftOutcomeStatus.InProgress
                    ? string.Empty
                    : (outcome.Status == ShiftOutcomeStatus.Success ? "⟦shift.success⟧" : "⟦shift.failed⟧") + "⟦shift.score⟧" + outcome.Score +
                        "⟦shift.resolved⟧" + outcome.ResolvedIncidents +
                        "⟦shift.open⟧" + outcome.UnresolvedIncidents +
                        "⟦shift.late⟧" + outcome.EscalatedIncidents);
            }
        }

        private void UpdateActionAvailability(Incident selectedIncident)
        {
            var sessionRunning = root.SessionService.State == GameSessionState.Running;
            if (!sessionRunning)
            {
                if (dispatchNextButton != null) dispatchNextButton.interactable = false;
                if (nextCallButton != null) nextCallButton.interactable = false;
                if (locateIncidentButton != null) locateIncidentButton.interactable = false;
                if (completePatrolButton != null) completePatrolButton.interactable = false;
                if (requestHelpButton != null) requestHelpButton.interactable = false;
                if (acceptHelpButton != null) acceptHelpButton.interactable = false;
                if (completeHelpButton != null) completeHelpButton.interactable = false;
                if (actionHintLabel != null)
                {
                    actionHintLabel.SetLocalized(root.SessionService.State == GameSessionState.NotStarted
                        ? "⟦common.start_a_shift_and_resolve⟧"
                        : "⟦common.press_new_shift_to_play⟧");
                }
                return;
            }

            var hasOpenIncident = selectedIncident != null;
            if (nextCallButton != null)
            {
                var pendingCount = 0;
                foreach (var incident in root.Incidents.VisibleTo(tower))
                {
                    if (incident.IsAwaitingDispatch) pendingCount++;
                    if (pendingCount == 2) break;
                }
                nextCallButton.interactable = pendingCount >= 2;
            }
            if (locateIncidentButton != null)
            {
                locateIncidentButton.interactable = hasOpenIncident;
            }
            var selectedUnit = FindReadyUnit(selectedIncident);
            if (dispatchNextButton != null)
            {
                dispatchNextButton.interactable = selectedUnit != null;
            }

            var hasArrivedPatrol = FindPatrolToComplete(tower) != null;
            if (completePatrolButton != null)
            {
                completePatrolButton.interactable = hasArrivedPatrol;
            }

            if (requestHelpButton != null)
            {
                requestHelpButton.interactable = hasOpenIncident && !HasActiveOutgoingHelp();
            }

            if (acceptHelpButton != null)
            {
                var incomingUnit = TryGetPendingHelp(out var incoming)
                    ? FindReadyUnit(root.Incidents.GetIncident(incoming.IncidentId))
                    : null;
                acceptHelpButton.interactable = incomingUnit != null;
                var label = acceptHelpButton.GetComponentInChildren<Text>(true);
                if (label != null)
                    label.SetLocalized(incomingUnit == null ? "⟦operationsFlood.accept⟧" : "⟦situationPanelController.send⟧" + PatrolTeamPicker.Caption(incomingUnit));
            }

            var hasArrivedHelp = TryGetArrivedHelp(out _);
            if (completeHelpButton != null)
            {
                completeHelpButton.interactable = hasArrivedHelp;
            }

            if (actionHintLabel != null)
            {
                actionHintLabel.SetLocalized(!hasOpenIncident
                    ? (HasActiveIncidents()
                        ? (hasArrivedPatrol || hasArrivedHelp
                            ? "⟦situationPanelController.team_on_site_confirm_completion⟧"
                            : "⟦situationPanelController.check_arrival_time_under_calls⟧")
                        : "⟦situationPanelController.you_can_end_the_shift⟧")
                    : $"⟦situationPanelController.selected¦{GetIncidentTitle(selectedIncident.Type)}¦{GetSectorCaption(selectedIncident.SectorId)}⟧" +
                      (selectedUnit != null ? PatrolTeamPicker.Caption(selectedUnit)
                          : PatrolTeamPicker.Role(PatrolSpecialization.RequiredFor(selectedIncident.Type)) + "⟦situationPanelController.busy⟧"));
            }
        }

        private void LocateIncident()
        {
            var incident = GetSelectedIncident();
            if (incident == null) return;

            var signals = root.GetComponent<ReserveIncidentSignals>();
            var camera = root.GetComponent<ObservationCameraController>();
            var origin = coop != null && coop.IsGuest ? (Vector3?)camera.TargetCamera.transform.position : null;
            if (signals != null && signals.TryLocate(incident.SectorId, out var direction, origin))
            {
                selectedIncidentId = incident.Id;
                camera.Select(direction);
            }
        }

        private Incident GetSelectedIncident()
        {
            if (root == null || root.Session.State != GameSessionState.Running) return null;

            if (selectedIncidentId != null)
            {
                foreach (var incident in root.Incidents.VisibleTo(tower))
                {
                    if (incident.Id == selectedIncidentId && incident.IsAwaitingDispatch)
                    {
                        return incident;
                    }
                }
                selectedIncidentId = null;
            }

            return root.IncidentService.TryGetNextIncident(out var suggested) ? suggested : null;
        }

        private void SelectNextCall()
        {
            var selected = GetSelectedIncident();
            if (selected == null) return;

            Incident first = null;
            var afterSelected = false;
            foreach (var incident in root.Incidents.VisibleTo(tower))
            {
                if (!incident.IsAwaitingDispatch) continue;
                first ??= incident;
                if (afterSelected)
                {
                    first = incident;
                    break;
                }
                afterSelected = incident == selected;
            }

            selectedIncidentId = first?.Id;
            Refresh();
        }
        private bool HasActiveIncidents()
        {
            foreach (var incident in root.Incidents.VisibleTo(tower))
            {
                if (incident.Status != IncidentStatus.Resolved) return true;
            }

            return false;
        }

        private bool TryGetPendingHelp(out AssistanceRequest request)
        {
            try
            {
                request = root.AssistanceService.GetPendingFor(tower);
                return true;
            }
            catch (InvalidOperationException)
            {
                request = null;
                return false;
            }
        }

        private bool HasActiveOutgoingHelp()
        {
            foreach (var request in root.AssistanceService.Requests)
            {
                if (request.RequestingTower == tower &&
                    (request.Status == AssistanceRequestStatus.Requested ||
                     request.Status == AssistanceRequestStatus.Accepted))
                {
                    return true;
                }
            }

            return false;
        }


        private bool TryGetArrivedHelp(out AssistanceRequest request)
        {
            try
            {
                request = root.AssistanceService.GetAcceptedFor(tower);
                return root.Patrols.Get(request.AssignedUnitId).HasArrived && !root.Teams.Busy(request.IncidentId);
            }
            catch (InvalidOperationException)
            {
                request = null;
                return false;
            }
        }

        private void RefreshAfterIncidentChange(Incident incident)
        {
            Refresh();
            var shouldNotifyCritical = incident.Priority == IncidentPriority.Critical &&
                (incident.Status == IncidentStatus.Reported ||
                 incident.Status == IncidentStatus.Escalated);
            if (shouldNotifyCritical && notificationSource != null && notificationSource.isActiveAndEnabled &&
                criticalIncidentClip != null)
            {
                notificationSource.PlayOneShot(criticalIncidentClip);
            }
            if (shouldNotifyCritical) ShowNotification("⟦common.critical⟧" + GetIncidentTitle(incident.Type));
        }

        private void RefreshAfterAssistanceChange(AssistanceRequest request)
        {
            Refresh();
            if (notificationSource != null && notificationSource.isActiveAndEnabled && assistanceClip != null)
            {
                notificationSource.PlayOneShot(assistanceClip);
            }
            ShowNotification("⟦common.assistance⟧" + (request.Status == AssistanceRequestStatus.Accepted ? "⟦help.accepted⟧" : request.Status == AssistanceRequestStatus.Requested ? "⟦help.requested⟧" : "⟦help.completed⟧"));
        }

        private void RefreshAfterSessionChange(
            object sender,
            GameSessionStateChangedEventArgs args
        )
        {
            Refresh();
        }

        private Coroutine notificationRoutine;

        private void ShowNotification(string message)
        {
            if (!isActiveAndEnabled || notificationLabel == null) return;
            if (notificationRoutine != null) StopCoroutine(notificationRoutine);
            notificationRoutine = StartCoroutine(ShowNotificationRoutine(message));
        }


        private void NotifyPatrolArrival(Incident incident)
        {
            ShowNotification("⟦common.patrol_on_site⟧" + GetSectorCaption(incident.SectorId));
        }

        private IEnumerator ShowNotificationRoutine(string message)
        {
            notificationLabel.SetLocalized(message);
            notificationLabel.enabled = true;
            yield return new WaitForSeconds(notificationDuration);
            notificationLabel.enabled = false;
            notificationRoutine = null;
        }

        private void DispatchSelected()
        {
            var incident = GetSelectedIncident();
            var unit = FindReadyUnit(incident);
            if (unit == null) return;
            if (coop != null && coop.Relay(CoopAction.Dispatch, incident.Id, unit.Id)) return;
            try
            {
                root.IncidentService.AssignUnit(tower, incident.Id, unit.Id);
            }
            catch (InvalidOperationException)
            {
                Refresh();
            }
        }

        private PatrolUnit FindReadyUnit(Incident incident)
        {
            if (incident == null) return null;
            var role = PatrolSpecialization.RequiredFor(incident.Type);
            return root.Patrols.FindAvailable(tower, role, teamPicker == null ? null : teamPicker.PreferredId(tower, role));
        }

        private string GetAssignmentSector(string incidentId) =>
            GetSectorCaption(root.Incidents.GetIncident(incidentId).SectorId);

        private void RequestHelp()
        {
            var incident = GetSelectedIncident();
            if (incident == null || HasActiveOutgoingHelp()) return;
            if (coop != null && coop.Relay(CoopAction.RequestHelp, incident.Id)) return;

            try
            {
                var targetTower = tower == TowerId.North ? TowerId.South : TowerId.North;
                var requestId = "help-" + incident.Id + "-" + Guid.NewGuid().ToString("N");
                root.AssistanceService.Request(requestId, tower, targetTower, incident.Id);
                selectedIncidentId = incident.Id;
                Refresh();
            }
            catch (InvalidOperationException)
            {
                Refresh();
            }
        }

        private void CompletePatrol()
        {
            if (coop != null && coop.Relay(CoopAction.CompletePatrol)) return;
            if (root == null || root.SessionService.State != GameSessionState.Running)
            {
                return;
            }

            var unit = FindPatrolToComplete(tower);
            if (unit != null)
            {
                var incident = root.Incidents.GetIncident(unit.AssignmentId);
                root.IncidentService.Resolve(incident.Id);
                ShowNotification("⟦common.sector_checked⟧" + GetSectorCaption(incident.SectorId));
            }
        }

        private PatrolUnit FindPatrolToComplete(TowerId owner)
        {
            PatrolUnit selected = null;
            foreach (var unit in root.Patrols.Units)
            {
                if (unit.Owner != owner || !unit.HasArrived ||
                    root.Teams.Busy(unit.AssignmentId) || IsAssistancePatrol(unit.Id))
                {
                    continue;
                }

                if (selected == null || string.CompareOrdinal(unit.Id, selected.Id) < 0)
                {
                    selected = unit;
                }
            }

            return selected;
        }

        private bool IsAssistancePatrol(string unitId)
        {
            foreach (var request in root.AssistanceService.Requests)
            {
                if (request.Status == AssistanceRequestStatus.Accepted &&
                    request.AssignedUnitId == unitId)
                {
                    return true;
                }
            }

            return false;
        }

        private void AcceptHelp()
        {
            if (root == null || root.Session.State != GameSessionState.Running || !TryGetPendingHelp(out var request)) return;
            var unit = FindReadyUnit(root.Incidents.GetIncident(request.IncidentId));
            if (unit == null) return;
            if (coop != null && coop.Relay(CoopAction.AcceptHelp, request.Id, unit.Id)) return;

            try
            {
                root.AssistanceService.Accept(request.Id, unit.Id);
                Refresh();
            }
            catch (InvalidOperationException)
            {
                Refresh();
            }
        }

        private void CompleteHelp()
        {
            if (coop != null && coop.Relay(CoopAction.CompleteHelp)) return;
            if (root != null && root.Session.State == GameSessionState.Running &&
                TryGetArrivedHelp(out var request))
            {
                root.AssistanceService.Complete(request.Id);
            }
        }

        private void SelectNorthTower()
        {
            SelectTower(TowerId.North);
        }

        private void SelectSouthTower()
        {
            SelectTower(TowerId.South);
        }

        [SerializeField] private DispatcherStations dispatchers;

        private void SelectTower(TowerId owner)
        {
            if (dispatchers != null) dispatchers.TrySwitch(owner);
            else if (coop == null || !coop.PlayingOnline) AssignTower(owner);
        }

        internal void AssignTower(TowerId owner)
        {
            tower = owner;
            selectedIncidentId = null;
            Refresh();
        }

        internal void UpdateReplica() => Refresh();

        internal bool ApplyRemoteAction(TowerId owner, CoopAction action, string relatedId, string unitId)
        {
            var state = root.Session.State;
            if (action == CoopAction.StartShift && state == GameSessionState.NotStarted)
            {
                root.SessionService.Start();
                return true;
            }
            if (state != GameSessionState.Running) return false;

            switch (action)
            {
                case CoopAction.EndShift:
                    if (root.Flood.Active) return false;
                    root.SessionService.Finish();
                    return true;
                case CoopAction.SetPriority:
                    if (owner != TowerId.South || string.IsNullOrEmpty(relatedId) ||
                        !Enum.TryParse<IncidentPriority>(unitId, out var priority)) return false;
                    root.Incidents.SetPriority(owner, relatedId, priority);
                    return true;
                case CoopAction.PublishIncident:
                    if (owner != TowerId.South || string.IsNullOrEmpty(relatedId)) return false;
                    IncidentPriority? published = null;
                    if (!string.IsNullOrEmpty(unitId))
                    {
                        if (!Enum.TryParse<IncidentPriority>(unitId, out var chosen)) return false;
                        published = chosen;
                    }
                    root.IncidentService.Publish(owner, relatedId, published);
                    return true;
                case CoopAction.Dispatch:
                    if (root.Flood.Active && owner != TowerId.North) return false;
                    if (string.IsNullOrEmpty(relatedId) || string.IsNullOrEmpty(unitId)) return false;
                    root.IncidentService.AssignUnit(owner, relatedId, unitId);
                    return true;
                case CoopAction.CompletePatrol:
                    var patrol = string.IsNullOrEmpty(relatedId)
                        ? FindPatrolToComplete(owner)
                        : root.Patrols.Units.FirstOrDefault(u => u.Owner == owner && u.AssignmentId == relatedId);
                    if (patrol == null || !patrol.HasArrived || root.Teams.Busy(patrol.AssignmentId)) return false;
                    root.IncidentService.Resolve(patrol.AssignmentId);
                    return true;
                case CoopAction.RequestHelp:
                    if (string.IsNullOrEmpty(relatedId)) return false;
                    var partner = owner == TowerId.North ? TowerId.South : TowerId.North;
                    root.AssistanceService.Request(Guid.NewGuid().ToString("N"), owner, partner, relatedId);
                    return true;
                case CoopAction.AcceptHelp:
                    if (string.IsNullOrEmpty(relatedId) || string.IsNullOrEmpty(unitId)) return false;
                    var pending = root.Assistance.Get(relatedId);
                    if (pending.TargetTower != owner) return false;
                    root.AssistanceService.Accept(pending.Id, unitId);
                    return true;
                case CoopAction.CompleteHelp:
                    var accepted = root.AssistanceService.GetAcceptedFor(owner);
                    if (!root.Patrols.Get(accepted.AssignedUnitId).HasArrived || root.Teams.Busy(accepted.IncidentId)) return false;
                    root.AssistanceService.Complete(accepted.Id);
                    return true;
                default:
                    return false;
            }
        }

        private void UpdateTowerButtonVisuals()
        {
            if (northTowerButton != null)
            {
                northTowerButton.interactable = coop == null || !coop.PlayingOnline;
                northTowerButton.image.color = tower == TowerId.North
                    ? new Color32(31,103,94,255)
                    : new Color32(38,54,64,255);
            }

            if (southTowerButton != null)
            {
                southTowerButton.interactable = coop == null || !coop.PlayingOnline;
                southTowerButton.image.color = tower == TowerId.South
                    ? new Color32(31,103,94,255)
                    : new Color32(38,54,64,255);
            }
        }

        private static string GetConditionColor(SectorCondition condition)
        {
            switch (condition)
            {
                case SectorCondition.Alert:
                    return "#FFD166";
                case SectorCondition.Damaged:
                    return "#FF9F1C";
                case SectorCondition.Critical:
                    return "#FF5A5F";
                case SectorCondition.Lost:
                    return "#B00020";
                default:
                    return "#7BE495";
            }
        }

        private static string GetPriorityColor(IncidentPriority priority)
        {
            switch (priority)
            {
                case IncidentPriority.Critical:
                    return "#FF5A5F";
                case IncidentPriority.High:
                    return "#FF9F1C";
                case IncidentPriority.Normal:
                    return "#FFD166";
                default:
                    return "#7BE495";
            }
        }

        private string GetSectorCaption(string sectorId)
        {
            if (OperationsUi.SectorNames.TryGetValue(sectorId, out var names)) return names.Full;
            return root.Sectors.Contains(sectorId) ? root.Sectors.Get(sectorId).Name : sectorId;
        }

        private static string GetIncidentTitle(IncidentType type) => OperationsUi.IncidentTypeName(type);
    }
}
