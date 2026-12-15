using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.OperationsUi;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Tower A's left monitor: the call list under the overview map, the «Бригады» page (selected call, one card per
    /// profession, the dispatch bar) and the call queue beside it. Every disabled action says why on screen.
    /// </summary>
    public sealed partial class OperationsConsole
    {
        private sealed class BrigadeCard
        {
            public PatrolUnitType Role;
            public Image Border;
            public Image[] Dots;
            public Text Count, Reason;
            public Button Send;
        }

        private sealed class CallRow
        {
            public Button Button;
            public Image Dot;
            public Text Sector, Details, Status;
            public string IncidentId;
        }

        private const int OverviewRows = 4;
        private const int QueueRows = 6;
        private const float BrigadeWidth = 814f;
        private const float CardGap = 10f;
        private const int MaxCrewDots = 4;

        private readonly List<BrigadeCard> brigadeCards = new();
        private readonly CallRow[] overviewRows = new CallRow[OverviewRows];
        private readonly CallRow[] queueRows = new CallRow[QueueRows];
        private RectTransform callStrip, queue;
        private Image callStripe;
        private Text callTitle, callDetails, dispatchMessage, queueMore;

        // ---- Overview: the call list under the map -------------------------------------------------------

        private void BuildOverviewCalls(RectTransform mapPanel)
        {
            var list = Card(mapPanel, "⟦operationsConsole.incident_summary⟧", Vector2.up, new Vector2(14, -360),
                new Vector2(726, 118), SurfaceInset, BorderSubtle, Spacing.RadiusMonitor);
            for (var i = 0; i < OverviewRows; i++)
            {
                var row = CallRowButton(list, $"Call row {i + 1}", new Rect(Spacing.Xs, Spacing.Xs + i * 27.5f, 718, 26), false);
                row.Sector.rectTransform.sizeDelta = new Vector2(190, 26);
                row.Details.rectTransform.anchoredPosition = new Vector2(220, 0);
                row.Details.rectTransform.sizeDelta = new Vector2(300, 26);
                row.Sector.horizontalOverflow = HorizontalWrapMode.Overflow;
                overviewRows[i] = row;
            }
        }

        private CallRow CallRowButton(Transform parent, string name, Rect bounds, bool twoLines)
        {
            var row = new CallRow { Button = Button(parent, "", bounds, null, ButtonVariant.Ghost) };
            row.Button.gameObject.name = name;
            row.Button.onClick.RemoveAllListeners();
            row.Button.onClick.AddListener(() => OpenCall(row.IncidentId));
            var middle = bounds.height * .5f;
            row.Dot = StatusDot(row.Button.transform, "Priority", Vector2.up, new Vector2(Spacing.M, twoLines ? -16 : -(middle - 4)), 8, Danger);
            if (twoLines)
            {
                row.Sector = Label(row.Button.transform, "", new Rect(28, 6, bounds.width - 36, 24), TypeScale.BodyLarge, Ink, TextAnchor.MiddleLeft, FontRole.SemiBold);
                row.Details = Label(row.Button.transform, "", new Rect(28, 30, bounds.width - 36, 22), TypeScale.Body, Muted);
                row.Status = row.Details;
            }
            else
            {
                row.Sector = Label(row.Button.transform, "", new Rect(28, 0, 190, bounds.height), TypeScale.Body, Ink, TextAnchor.MiddleLeft, FontRole.SemiBold);
                row.Details = Label(row.Button.transform, "", new Rect(220, 0, 260, bounds.height), TypeScale.Body, Muted);
                row.Status = Label(row.Button.transform, "", new Rect(480, 0, bounds.width - 492, bounds.height), TypeScale.Body, Muted, TextAnchor.MiddleRight);
            }
            return row;
        }

        /// <summary>Open calls for the active tower: calls waiting for a crew first (highest priority, oldest), then calls with a crew.</summary>
        private Incident[] OpenCalls() => Visible.Where(call => call.Status != IncidentStatus.Resolved)
            .OrderByDescending(call => call.IsAwaitingDispatch).ThenByDescending(call => call.Priority)
            .ThenByDescending(call => call.Age).ToArray();

        private void RefreshOverviewCalls(bool observer)
        {
            if (overviewRows[0] == null) return;
            var calls = OpenCalls();
            var shown = calls.Length > OverviewRows ? OverviewRows - 1 : calls.Length;
            for (var i = 0; i < OverviewRows; i++)
            {
                var row = overviewRows[i];
                if (i < shown)
                {
                    FillRow(row, calls[i], observer);
                    row.Details.SetLocalized($"{IncidentTypeName(calls[i].Type)} · {PriorityName(calls[i].Priority)} · {CallAge(calls[i])}");
                    row.Status.SetLocalized(IncidentStatusName(calls[i]));
                    row.Status.color = calls[i].Status == IncidentStatus.Escalated ? Warning : Muted;
                    continue;
                }
                row.IncidentId = null;
                row.Button.interactable = false;
                row.Dot.enabled = false;
                row.Sector.SetLocalized(i == 0 && calls.Length == 0 ? "⟦operationsConsole.no_published_incidents⟧"
                    : i == shown && calls.Length > OverviewRows ? $"⟦brigades.more_calls¦{calls.Length - shown}⟧" : "");
                row.Sector.color = Muted;
                row.Details.SetLocalized("");
                row.Status.SetLocalized("");
            }
        }

        private void FillRow(CallRow row, Incident call, bool interactable)
        {
            row.IncidentId = call.Id;
            row.Button.interactable = interactable;
            row.Dot.enabled = true;
            row.Dot.color = call.IsAwaitingDispatch ? PriorityColor(call.Priority) : DisabledInk;
            row.Sector.SetLocalized(SectorName(call.SectorId));
            row.Sector.color = Ink;
            row.Details.SetLocalized($"{IncidentTypeName(call.Type)} · {PriorityName(call.Priority)}");
        }

        /// <summary>A click on a call (overview list or queue) opens «Бригады» with it selected; a call that already has a crew selects its sector.</summary>
        private void OpenCall(string incidentId)
        {
            if (stations.ActiveTower != TowerId.North || incidentId == null) return;
            var call = Visible.FirstOrDefault(incident => incident.Id == incidentId);
            if (call == null) return;
            selectedSectorId = call.SectorId;
            brigadeIncidentId = call.IsAwaitingDispatch ? call.Id : null;
            if (!brigades.gameObject.activeSelf)
            {
                SelectDetail(null);
                dispatchOpen = false;
                brigades.gameObject.SetActive(true);
            }
            RefreshBrigades();
            RefreshWorkspace();
        }

        /// <summary>Sector chips on the overview map: a dot in the colour of the most urgent open call, an accent outline on the selected sector.</summary>
        private void RefreshOverviewMarkers(bool observer)
        {
            var selectedSector = Visible.FirstOrDefault(call => call.Id == brigadeIncidentId && call.IsAwaitingDispatch)?.SectorId ?? selectedSectorId;
            foreach (var (id, _, marker) in overviewMarkers)
            {
                var open = Visible.Where(call => call.SectorId == id && call.Status != IncidentStatus.Resolved).ToArray();
                var waiting = open.Where(call => call.IsAwaitingDispatch).ToArray();
                var dot = marker.transform.Find("Incident").GetComponent<Image>();
                dot.enabled = open.Length > 0;
                dot.color = waiting.Length > 0 ? PriorityColor(waiting.Max(call => call.Priority)) : DisabledInk;
                var label = marker.GetComponentInChildren<Text>();
                label.rectTransform.anchoredPosition = new Vector2(open.Length > 0 ? 18 : 10, -2);
                label.rectTransform.sizeDelta = new Vector2(marker.GetComponent<RectTransform>().sizeDelta.x - (open.Length > 0 ? 26 : 20), 22);
                label.color = Ink;
                marker.interactable = observer;
                SetSelected(marker, observer && id == selectedSector);
            }
            RefreshOverviewCalls(observer);
        }

        // ---- «Бригады» page -------------------------------------------------------------------------------

        private void BuildBrigades()
        {
            brigades = Rect(sheet, "⟦operationsConsole.team_cards⟧", Vector2.up, new Vector2(36, -114), new Vector2(BrigadeWidth, 532));

            callStrip = Card(brigades, "Selected call", Vector2.up, Vector2.zero, new Vector2(BrigadeWidth, 72), Surface, BorderSubtle, Spacing.RadiusMonitor);
            callStripe = Rect(callStrip, "Priority", Vector2.up, Vector2.zero, new Vector2(4, 72)).gameObject.AddComponent<Image>();
            callStripe.raycastTarget = false;
            callTitle = Label(callStrip, "", new Rect(20, 10, 420, 28), TypeScale.Title, Ink, TextAnchor.MiddleLeft, FontRole.SemiBold);
            callTitle.resizeTextForBestFit = true;
            callTitle.resizeTextMinSize = TypeScale.BodyLarge;
            callTitle.resizeTextMaxSize = TypeScale.Title;
            callTitle.gameObject.name = "Title";
            callDetails = Label(callStrip, "", new Rect(20, 40, 440, 22), TypeScale.Body, Muted);
            var right = BrigadeWidth - Spacing.L;
            cameraButton = Button(callStrip, "⟦operationsConsole.sector_camera⟧", new Rect(right - 170, 16, 170, Spacing.ControlHeight), ShowSectorCamera);
            reportSignalButton = Button(callStrip, "⟦operationsConsole.notify_b⟧", new Rect(right - 170 - Spacing.S - 130, 16, 130, Spacing.ControlHeight), ReportSignalToPartner);
            reportTypeButton = Button(callStrip, "", new Rect(right - 170 - Spacing.S * 2 - 130 - 160, 16, 160, Spacing.ControlHeight), () =>
            {
                reportType = (IncidentType)(((int)reportType + 1) % Enum.GetValues(typeof(IncidentType)).Length);
                RefreshBrigades();
            });
            Hover(cameraButton, hint, "⟦operationsConsole.open_selected_sector_feed⟧");

            var roles = (PatrolUnitType[])Enum.GetValues(typeof(PatrolUnitType));
            var width = (BrigadeWidth - CardGap * (roles.Length - 1)) / roles.Length;
            foreach (var role in roles)
            {
                var index = brigadeCards.Count;
                var card = Card(brigades, TeamName(role), Vector2.up, new Vector2(index * (width + CardGap), -84), new Vector2(width, 352),
                    Surface, BorderSubtle, Spacing.RadiusMonitor);
                var inner = width - Spacing.L;
                var portrait = Rect(card, "⟦operationsConsole.portrait⟧", Vector2.up, new Vector2(Spacing.S, -Spacing.S), new Vector2(inner, inner * 4f / 3f))
                    .gameObject.AddComponent<RawImage>();
                portrait.color = SurfaceInset;
                portrait.raycastTarget = false;
                portraits.Bind(role, portrait);
                var top = Spacing.S + inner * 4f / 3f + Spacing.S;
                var name = Label(card, TeamName(role), new Rect(Spacing.Xs, top, width - Spacing.S, 24), TypeScale.BodyLarge, Ink, TextAnchor.MiddleCenter, FontRole.SemiBold);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = TypeScale.Body;
                name.resizeTextMaxSize = TypeScale.BodyLarge;
                var dots = new Image[MaxCrewDots];
                for (var d = 0; d < MaxCrewDots; d++)
                    dots[d] = StatusDot(card, "Crew", Vector2.up, new Vector2(0, -(top + 30)), 8, Success);
                var count = Label(card, "", new Rect(Spacing.Xs, top + 42, width - Spacing.S, 18), TypeScale.Caption, Muted, TextAnchor.MiddleCenter);
                var reason = Label(card, "", new Rect(Spacing.Xs, top + 66, width - Spacing.S, 44), TypeScale.Body, Muted, TextAnchor.UpperCenter);
                var send = Button(card, "⟦operationsConsole.dispatch_405⟧", new Rect(Spacing.S, 352 - Spacing.M - Spacing.ControlHeight, inner, Spacing.ControlHeight),
                    () => SendBrigade(role));
                Hover(send, hint, "⟦operationsConsole.send_available_team⟧" + TeamName(role));
                count.gameObject.name = "Count";
                reason.gameObject.name = "Reason";
                brigadeCards.Add(new BrigadeCard
                {
                    Role = role, Border = card.Find("Border").GetComponent<Image>(), Dots = dots, Count = count, Reason = reason, Send = send
                });
            }

            var bar = Card(brigades, "Dispatch", Vector2.up, new Vector2(0, -448), new Vector2(BrigadeWidth, 84), Surface, BorderSubtle, Spacing.RadiusMonitor);
            Label(bar, "⟦brigades.dispatch⟧", new Rect(Spacing.L, Spacing.M, 400, 18), TypeScale.Caption, Muted, TextAnchor.MiddleLeft, FontRole.SemiBold);
            dispatchMessage = Label(bar, "", new Rect(Spacing.L, 32, BrigadeWidth - 260, 44), TypeScale.Body, Ink, TextAnchor.UpperLeft);
            dispatchMessage.gameObject.name = "Message";
            requestHelpButton = Button(bar, "⟦operationsConsole.request_b_team⟧", new Rect(BrigadeWidth - Spacing.L - 210, 22, 210, Spacing.ControlHeight), RequestPartnerBrigade);
            Hover(requestHelpButton, hint, "⟦operationsConsole.request_tower_b_assistance_for⟧");

            queue = Rect(summary, "Call queue", Vector2.up, new Vector2(Spacing.L, -100), new Vector2(344, 420));
            for (var i = 0; i < QueueRows; i++)
                queueRows[i] = CallRowButton(queue, $"Queue row {i + 1}", new Rect(0, i * 66, 344, 60), true);
            queueMore = Label(queue, "", new Rect(Spacing.S, QueueRows * 66, 328, 20), TypeScale.Body, Muted);
            queue.gameObject.SetActive(false);
            brigades.gameObject.SetActive(false);
        }

        private void Notify(string text)
        {
            brigadeNotice = text;
            brigadeNoticeUntil = Time.unscaledTime + 6f;
            RefreshBrigades();
        }

        private static string CallAge(Incident call) => call.Age.TotalMinutes < 1
            ? "⟦brigades.age_now⟧" : $"⟦brigades.age_min¦{(int)call.Age.TotalMinutes}⟧";

        private void RefreshQueue()
        {
            var pending = PendingBrigadeCalls();
            var shown = Math.Min(pending.Length, QueueRows);
            for (var i = 0; i < QueueRows; i++)
            {
                var row = queueRows[i];
                row.Button.gameObject.SetActive(i < shown);
                if (i >= shown) continue;
                var call = pending[i];
                FillRow(row, call, true);
                row.Details.SetLocalized($"{IncidentTypeName(call.Type)} · {PriorityName(call.Priority)} · {CallAge(call)}");
                Style(row.Button, call.Id == brigadeIncidentId ? ButtonVariant.Secondary : ButtonVariant.Ghost);
                if (call.Id == brigadeIncidentId) SetSelected(row.Button, true);
            }
            queueMore.SetLocalized(pending.Length == 0 ? "⟦operationsWorkspace.all_calls_resolved_or_assigned⟧"
                : pending.Length > QueueRows ? $"⟦brigades.queue_more¦{pending.Length - QueueRows}⟧" : "");
            ((RectTransform)queueMore.transform).anchoredPosition = new Vector2(Spacing.S, pending.Length == 0 ? 0 : -shown * 66);
            ((RectTransform)queueMore.transform).sizeDelta = new Vector2(328, pending.Length == 0 ? 60 : 20);
            queueMore.alignment = TextAnchor.UpperLeft;
        }

        private void RefreshBrigades()
        {
            if (brigades.gameObject.activeInHierarchy) portraits.RenderOnce(this);
            var pending = PendingBrigadeCalls();
            var incident = pending.FirstOrDefault(call => call.Id == brigadeIncidentId);
            brigadeIncidentId = incident?.Id;
            var sectorId = incident?.SectorId ?? selectedSectorId;
            var sectorMode = incident == null && selectedSectorId != null;
            var canObserve = sectorId != null && ReserveSectors.TryGet(sectorId, out var definition) &&
                definition.ObservingTowers.Contains(TowerId.North);

            // Selected call
            callStripe.color = incident != null ? PriorityColor(incident.Priority) : BorderSubtle;
            if (incident != null)
            {
                callTitle.SetLocalized($"{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)}");
                callDetails.SetLocalized($"{PriorityName(incident.Priority)} · {IncidentStatusName(incident)} · " +
                                         $"⟦brigades.call_of¦{Array.IndexOf(pending, incident) + 1}¦{pending.Length}⟧");
            }
            else if (sectorMode)
            {
                callTitle.SetLocalized(SectorName(selectedSectorId));
                callDetails.SetLocalized(canObserve ? "⟦brigades.sector_quiet⟧" : "⟦operationsConsole.tower_a_cannot_see_this⟧");
            }
            else
            {
                callTitle.SetLocalized("⟦brigades.no_call_title⟧");
                callDetails.SetLocalized(pending.Length == 0 ? "⟦operationsConsole.no_calls_awaiting_dispatch⟧" : "⟦brigades.no_call_hint⟧");
            }
            var titleWidth = BrigadeWidth - 20 - Spacing.L - 170 - Spacing.M - (sectorMode ? 130 + 160 + Spacing.S * 2 : 0);
            callTitle.rectTransform.sizeDelta = new Vector2(titleWidth, 28);
            callDetails.rectTransform.sizeDelta = new Vector2(titleWidth, 22);
            cameraButton.interactable = SurveillanceMonitor.ChannelForSector(sectorId) >= 0;
            reportSignalButton.gameObject.SetActive(sectorMode);
            reportTypeButton.gameObject.SetActive(sectorMode);
            reportSignalButton.interactable = sectorMode && canObserve;
            reportTypeButton.interactable = sectorMode && canObserve;
            Caption(reportTypeButton, "⟦operationsConsole.type⟧" + IncidentTypeName(reportType));

            // Cards
            var required = incident != null ? PatrolSpecialization.RequiredFor(incident.Type) : (PatrolUnitType?)null;
            foreach (var card in brigadeCards)
            {
                var units = root.Patrols.Units.Where(unit => unit.Owner == TowerId.North && unit.Type == card.Role).ToArray();
                var available = units.Count(unit => unit.Status == PatrolUnitStatus.Available);
                var match = required == card.Role;
                var ready = match && available > 0;
                var shownDots = Math.Min(units.Length, MaxCrewDots);
                var cardWidth = ((RectTransform)card.Border.transform.parent).sizeDelta.x;
                for (var d = 0; d < MaxCrewDots; d++)
                {
                    card.Dots[d].enabled = d < shownDots;
                    card.Dots[d].color = d < available ? Success : DisabledInk;
                    var rect = card.Dots[d].rectTransform;
                    rect.anchoredPosition = new Vector2(cardWidth * .5f - (shownDots * 14 - 6) * .5f + d * 14, rect.anchoredPosition.y);
                }
                card.Count.SetLocalized($"⟦brigades.free_of¦{available}¦{units.Length}⟧");
                card.Reason.SetLocalized(incident == null ? "⟦brigades.pick_call⟧"
                    : available == 0 ? "⟦brigades.all_out⟧"
                    : match ? "⟦brigades.ready⟧"
                    : "⟦brigades.other_profile⟧");
                card.Reason.color = ready ? Success : match ? Warning : incident == null ? Muted : DisabledInk;
                card.Send.interactable = ready;
                Style(card.Send, ready ? ButtonVariant.Primary : ButtonVariant.Secondary);
                card.Border.color = ready ? Accent : match ? Warning : BorderSubtle;
            }

            // Dispatch bar
            var requiredFree = required.HasValue && root.Patrols.FindAvailable(TowerId.North, required.Value) != null;
            var requested = incident != null && root.Assistance.Requests.Any(r =>
                r.IncidentId == incident.Id && r.RequestingTower == TowerId.North &&
                (r.Status == AssistanceRequestStatus.Requested || r.Status == AssistanceRequestStatus.Accepted));
            var message = incident == null ? "⟦brigades.bar_pick⟧"
                : requiredFree ? $"⟦brigades.bar_ready¦{TeamName(required.Value)}¦{SectorName(incident.SectorId)} · {IncidentTypeName(incident.Type)}⟧"
                : $"⟦brigades.bar_none_free¦{TeamName(required.Value)}⟧";
            var notice = Time.unscaledTime < brigadeNoticeUntil ? brigadeNotice : null;
            dispatchMessage.SetLocalized(notice ?? message);
            dispatchMessage.color = notice != null ? Accent : incident != null && !requiredFree ? Warning : Ink;
            requestHelpButton.interactable = incident != null && !requested;
            Caption(requestHelpButton, requested ? "⟦brigades.requested⟧" : "⟦operationsConsole.request_b_team⟧");
            if (queue.gameObject.activeInHierarchy) RefreshQueue();
        }
    }
}
