using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public enum AssistanceRequestStatus
    {
        Requested,
        Accepted,
        Completed,
        Declined,
        Cancelled
    }

    public sealed class AssistanceRequest
    {
        public string Id { get; }
        public TowerId RequestingTower { get; }
        public TowerId TargetTower { get; }
        public string IncidentId { get; }
        public AssistanceRequestStatus Status { get; private set; }
        public string AssignedUnitId { get; private set; } = string.Empty;

        internal AssistanceRequest(
            string id,
            TowerId requestingTower,
            TowerId targetTower,
            string incidentId
        )
        {
            Id = id;
            RequestingTower = requestingTower;
            TargetTower = targetTower;
            IncidentId = incidentId;
            Status = AssistanceRequestStatus.Requested;
        }

        internal void Accept(string unitId)
        {
            AssignedUnitId = unitId;
            Status = AssistanceRequestStatus.Accepted;
        }

        internal void Complete()
        {
            Status = AssistanceRequestStatus.Completed;
        }

        internal void Cancel()
        {
            Status = AssistanceRequestStatus.Cancelled;
        }
    }

    public sealed class AssistanceCoordinator
    {
        private readonly PatrolRoster roster;
        private readonly IncidentCoordinator incidents;
        private readonly Dictionary<string, AssistanceRequest> requests =
            new Dictionary<string, AssistanceRequest>();

        public IReadOnlyCollection<AssistanceRequest> Requests => requests.Values;
        public event Action<AssistanceRequest> RequestChanged = delegate { };

        public AssistanceCoordinator(
            PatrolRoster roster,
            IncidentCoordinator incidents
        )
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            this.incidents = incidents ??
                throw new ArgumentNullException(nameof(incidents));
            this.incidents.IncidentChanged += HandleIncidentChanged;
        }

        public AssistanceRequest Request(
            string requestId,
            TowerId requestingTower,
            TowerId targetTower,
            string incidentId
        )
        {
            if (string.IsNullOrWhiteSpace(requestId))
            {
                throw new ArgumentException("Request id is required.", nameof(requestId));
            }

            if (requestingTower == targetTower)
            {
                throw new InvalidOperationException(
                    "Assistance must be requested from the other tower."
                );
            }

            var incident = incidents.GetIncident(incidentId);
            if (requestingTower != TowerId.South && !incident.IsPublished)
            {
                throw new InvalidOperationException("The incident has not been published yet.");
            }

            if (incident.Status != IncidentStatus.Reported && incident.Status != IncidentStatus.Escalated)
            {
                throw new InvalidOperationException(
                    "Only incidents awaiting dispatch can receive assistance requests."
                );
            }

            foreach (var existing in requests.Values)
            {
                if (existing.RequestingTower == requestingTower &&
                    existing.IncidentId == incidentId &&
                    (existing.Status == AssistanceRequestStatus.Requested ||
                     existing.Status == AssistanceRequestStatus.Accepted))
                {
                    throw new InvalidOperationException(
                        "An active assistance request already exists for this incident."
                    );
                }
            }

            if (!requests.TryAdd(
                    requestId,
                    new AssistanceRequest(
                        requestId,
                        requestingTower,
                        targetTower,
                        incidentId
                    )
                ))
            {
                throw new InvalidOperationException(
                    "An assistance request with this id already exists."
                );
            }

            RequestChanged(requests[requestId]);
            return requests[requestId];
        }

        public void Accept(string requestId, string unitId)
        {
            var request = Get(requestId);
            if (request.Status != AssistanceRequestStatus.Requested)
            {
                throw new InvalidOperationException(
                    "Only a requested assistance task can be accepted."
                );
            }

            var unit = roster.Get(unitId);
            if (unit.Owner != request.TargetTower)
            {
                throw new InvalidOperationException(
                    "Only the target tower can accept its assistance request."
                );
            }

            incidents.AssignUnit(request.IncidentId, unit.Id, () => request.Accept(unit.Id));
            RequestChanged(request);
        }

        public void Complete(string requestId)
        {
            var request = Get(requestId);
            if (request.Status != AssistanceRequestStatus.Accepted)
            {
                throw new InvalidOperationException(
                    "Only an accepted assistance task can be completed."
                );
            }

            incidents.Resolve(request.IncidentId);
        }

        private void HandleIncidentChanged(Incident incident)
        {
            if (incident.Status != IncidentStatus.Assigned && incident.Status != IncidentStatus.Resolved)
            {
                return;
            }

            List<AssistanceRequest> changed = null;
            foreach (var request in requests.Values)
            {
                if (request.IncidentId != incident.Id)
                {
                    continue;
                }

                if (request.Status == AssistanceRequestStatus.Requested)
                {
                    request.Cancel();
                }
                else if (incident.Status == IncidentStatus.Resolved &&
                         request.Status == AssistanceRequestStatus.Accepted)
                {
                    request.Complete();
                }
                else
                {
                    continue;
                }

                (changed ??= new List<AssistanceRequest>()).Add(request);
            }

            if (changed == null) return;
            foreach (var request in changed)
            {
                RequestChanged(request);
            }
        }

        public AssistanceRequest Get(string requestId)
        {
            if (!requests.TryGetValue(requestId, out var request))
            {
                throw new KeyNotFoundException("Assistance request was not found.");
            }

            return request;
        }

        public void RestoreActiveRequest(string id, TowerId requester, string incidentId, string assignedUnitId)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A request ID is required.", nameof(id));
            if (!Enum.IsDefined(typeof(TowerId), requester)) throw new ArgumentOutOfRangeException(nameof(requester));
            var target = requester == TowerId.North ? TowerId.South : TowerId.North;
            var incident = incidents.GetIncident(incidentId);
            var request = new AssistanceRequest(id, requester, target, incidentId);
            if (!string.IsNullOrEmpty(assignedUnitId))
            {
                var unit = roster.Get(assignedUnitId);
                if (unit.Owner != target || incident.Status != IncidentStatus.Assigned || incident.AssignedUnitId != unit.Id)
                    throw new InvalidOperationException("The assistance assignment is invalid.");
                request.Accept(unit.Id);
            }
            else if (!incident.IsAwaitingDispatch)
            {
                throw new InvalidOperationException("The assistance incident is no longer pending.");
            }
            requests.Add(id, request);
        }

        public AssistanceRequest GetPendingFor(TowerId targetTower)
        {
            foreach (var request in requests.Values)
            {
                if (request.TargetTower == targetTower &&
                    request.Status == AssistanceRequestStatus.Requested)
                {
                    return request;
                }
            }

            throw new InvalidOperationException("No pending assistance request was found.");
        }

        public AssistanceRequest GetAcceptedFor(TowerId targetTower)
        {
            foreach (var request in requests.Values)
            {
                if (request.TargetTower == targetTower &&
                    request.Status == AssistanceRequestStatus.Accepted)
                {
                    return request;
                }
            }

            throw new InvalidOperationException("No accepted assistance request was found.");
        }
    }
}
