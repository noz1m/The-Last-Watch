using System;
using System.Collections.Generic;
using System.Linq;

namespace TheLastWatch.Core.Domain
{
    public sealed class IncidentCoordinator
    {
        private readonly PatrolRoster roster;
        private readonly Func<PatrolUnit, Incident, TimeSpan> travelTime;
        private readonly bool requireSpecialist;
        private readonly SectorRegistry sectorRegistry = new SectorRegistry();
        public GameEventLog EventLog { get; }
        private bool canReportFromTower;
        private readonly Dictionary<string, Incident> incidents =
            new Dictionary<string, Incident>();

        public IReadOnlyCollection<Incident> Incidents => incidents.Values;
        public event Action<Incident> IncidentChanged = delegate { };
        public event Action<Incident> PatrolArrived = delegate { };
        public event Action TimeAdvanced = delegate { };

        public IncidentCoordinator(PatrolRoster roster)
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            EventLog = new GameEventLog();
        }

        public IncidentCoordinator(PatrolRoster roster, SectorRegistry sectorRegistry)
            : this(roster)
        {
            this.sectorRegistry = sectorRegistry ??
                throw new ArgumentNullException(nameof(sectorRegistry));
            canReportFromTower = true;
        }

        public IncidentCoordinator(
            PatrolRoster roster,
            SectorRegistry sectorRegistry,
            Func<PatrolUnit, Incident, TimeSpan> travelTime,
            bool requireSpecialist = false
        ) : this(roster, sectorRegistry)
        {
            this.travelTime = travelTime ?? throw new ArgumentNullException(nameof(travelTime));
            this.requireSpecialist = requireSpecialist;
        }

        public IncidentCoordinator(
            PatrolRoster roster,
            SectorRegistry sectorRegistry,
            GameEventLog eventLog
        ) : this(roster, sectorRegistry)
        {
            EventLog = eventLog ?? throw new ArgumentNullException(nameof(eventLog));
        }

        public void Report(Incident incident)
        {
            AddIncident(incident, true);
        }

        private void AddIncident(Incident incident, bool notify)
        {
            if (incident == null)
            {
                throw new ArgumentNullException(nameof(incident));
            }

            if (!incidents.TryAdd(incident.Id, incident))
            {
                throw new InvalidOperationException(
                    "An incident with this id already exists."
                );
            }

            EventLog.Append(
                GameEventType.IncidentReported,
                incident.Id,
                incident.SectorId
            );
            if (notify)
            {
                IncidentChanged(incident);
            }
        }

        public void Restore(Incident incident)
        {
            if (incident == null)
            {
                throw new ArgumentNullException(nameof(incident));
            }

            if (!incidents.TryAdd(incident.Id, incident))
            {
                throw new InvalidOperationException(
                    "An incident with this id already exists."
                );
            }
        }

        public void ReportFromTower(TowerId tower, Incident incident, bool asSignal = false)
        {
            if (incident == null)
            {
                throw new ArgumentNullException(nameof(incident));
            }

            if (!canReportFromTower)
            {
                throw new InvalidOperationException(
                    "A sector registry is required to report from a tower."
                );
            }

            if (!sectorRegistry.CanObserve(tower, incident.SectorId))
            {
                throw new InvalidOperationException(
                    "The tower cannot observe the incident sector."
                );
            }

            if (incidents.TryGetValue(incident.Id, out var existing))
            {
                if (existing.SectorId == incident.SectorId && existing.Type == incident.Type)
                {
                    return; // Idempotent: the same report arriving again is not a duplicate.
                }
            }
            else if (asSignal)
            {
                incident.MarkSignal();
            }

            AddIncident(incident, false);
            RefreshSectorCondition(incident.SectorId);
            IncidentChanged(incident);
        }

        /// <summary>Incidents the tower may see: tower B sees raw signals too, tower A only published incidents.</summary>
        public IEnumerable<Incident> VisibleTo(TowerId tower) =>
            tower == TowerId.South ? incidents.Values : incidents.Values.Where(i => i.IsPublished);

        /// <summary>Confirms a signal and publishes it, optionally setting its priority. Repeating it is a no-op.</summary>
        public void Publish(TowerId tower, string incidentId, IncidentPriority? priority = null)
        {
            if (tower != TowerId.South)
                throw new InvalidOperationException("Only the coordinator can publish an incident.");
            var incident = GetIncident(incidentId);
            if (incident.IsPublished && (!priority.HasValue || priority.Value == incident.Priority)) return;
            if (priority.HasValue && priority.Value != incident.Priority) incident.SetPriority(priority.Value);
            incident.MarkPublished();
            IncidentChanged(incident);
        }

        private void EnsurePublishedFor(TowerId tower, string incidentId)
        {
            if (tower != TowerId.South && !GetIncident(incidentId).IsPublished)
                throw new InvalidOperationException("The incident has not been published yet.");
        }

        public void SetPriority(TowerId tower, string incidentId, IncidentPriority priority)
        {
            if (tower != TowerId.South)
                throw new InvalidOperationException("Only the coordinator can set incident priority.");
            var incident = GetIncident(incidentId);
            incident.SetPriority(priority);
            IncidentChanged(incident);
        }

        public void AssignUnit(string incidentId, string unitId)
        {
            AssignUnit(incidentId, unitId, null);
        }

        internal void AssignUnit(string incidentId, string unitId, Action onAssigned)
        {
            var incident = GetIncident(incidentId);
            var unit = roster.Get(unitId);

            if (incident.Status != IncidentStatus.Reported &&
                incident.Status != IncidentStatus.Escalated)
            {
                throw new InvalidOperationException(
                    "Only an open incident can be assigned."
                );
            }

            if (unit.Status != PatrolUnitStatus.Available)
            {
                throw new InvalidOperationException(
                    "Only an available patrol unit can be assigned."
                );
            }

            if (requireSpecialist && unit.Type != PatrolSpecialization.RequiredFor(incident.Type))
            {
                throw new InvalidOperationException("The incident requires a different unit specialization.");
            }

            unit.Dispatch(incident.Id, travelTime?.Invoke(unit, incident) ?? TimeSpan.Zero);
            incident.Assign(unit.Id);
            EventLog.Append(
                GameEventType.UnitAssigned,
                incident.Id,
                incident.SectorId,
                unit.Id
            );
            onAssigned?.Invoke();
            IncidentChanged(incident);
        }

        public void AssignUnit(
            TowerId requestingTower,
            string incidentId,
            string unitId
        )
        {
            var unit = roster.Get(unitId);
            if (unit.Owner != requestingTower)
            {
                throw new InvalidOperationException(
                    "A tower can only dispatch its own patrol units."
                );
            }

            EnsurePublishedFor(requestingTower, incidentId);
            var current = GetIncident(incidentId);
            if (current.Status == IncidentStatus.Assigned && current.AssignedUnitId == unitId)
            {
                return; // Idempotent: repeating the same dispatch creates nothing new.
            }

            AssignUnit(incidentId, unitId);
        }

        public Incident GetNextIncident()
        {
            if (!TryGetNextIncident(out var nextIncident))
            {
                throw new InvalidOperationException("There are no open incidents.");
            }

            return nextIncident;
        }

        public bool TryGetNextIncident(out Incident nextIncident)
        {
            nextIncident = incidents.Values
                .Where(incident => incident.IsAwaitingDispatch)
                .OrderByDescending(incident => incident.Priority)
                .ThenByDescending(incident => incident.Age)
                .ThenBy(incident => incident.Id, StringComparer.Ordinal)
                .FirstOrDefault();

            return nextIncident != null;
        }

        public string AssignNextIncident(string unitId)
        {
            var incident = GetNextIncident();
            AssignUnit(incident.Id, unitId);
            return incident.Id;
        }

        public void Advance(TimeSpan elapsed, TimeSpan escalationThreshold)
        {
            if (elapsed < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsed));
            }

            if (escalationThreshold <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(escalationThreshold));
            }

            foreach (var incident in incidents.Values)
            {
                var wasEscalated = incident.WasEscalated;
                // Count the entire response time, including travel, but never penalize the
                // player for automatic work or the return trip. A tick can span arrival.
                bool onTime = false;
                if (incident.HasFieldResponse && incident.Status == IncidentStatus.Assigned)
                {
                    var remaining = roster.Get(incident.AssignedUnitId).TravelRemaining;
                    onTime = remaining == TimeSpan.Zero ||
                        (remaining <= elapsed && remaining < escalationThreshold - incident.Age);
                }
                incident.Advance(elapsed, onTime ? TimeSpan.MaxValue : escalationThreshold);
                var newlyEscalated = !wasEscalated && incident.WasEscalated;
                if (newlyEscalated)
                {
                    EventLog.Append(GameEventType.IncidentEscalated, incident.Id, incident.SectorId);
                }

                var justArrived = false;
                if (incident.Status == IncidentStatus.Assigned)
                {
                    var unit = roster.Get(incident.AssignedUnitId);
                    if (elapsed > TimeSpan.Zero && !unit.HasArrived)
                    {
                        unit.AdvanceTravel(elapsed);
                        justArrived = unit.HasArrived;
                        if (justArrived)
                        {
                            EventLog.Append(GameEventType.UnitArrived, incident.Id, incident.SectorId, unit.Id);
                        }
                    }
                }
                if (newlyEscalated || justArrived)
                {
                    IncidentChanged(incident);
                }
                if (justArrived)
                {
                    PatrolArrived(incident);
                }
            }

            TimeAdvanced();
        }

        public void Resolve(string incidentId)
        {
            var incident = GetIncident(incidentId);

            if (incident.Status != IncidentStatus.Assigned)
            {
                throw new InvalidOperationException(
                    "Only an assigned incident can be resolved."
                );
            }

            var unit = roster.Get(incident.AssignedUnitId);
            if (!unit.HasArrived)
            {
                throw new InvalidOperationException("The patrol is still en route.");
            }

            incident.Resolve();
            unit.CompleteAssignment();
            EventLog.Append(
                GameEventType.IncidentResolved,
                incident.Id,
                incident.SectorId,
                unit.Id
            );
            if (canReportFromTower)
            {
                RefreshSectorCondition(incident.SectorId);
            }

            IncidentChanged(incident);
        }

        private void RefreshSectorCondition(string sectorId)
        {
            var sector = sectorRegistry.Get(sectorId);
            sector.Recover();
            foreach (var incident in incidents.Values)
            {
                if (incident.SectorId == sectorId && incident.Status != IncidentStatus.Resolved)
                {
                    sector.ApplyIncident(incident.Type);
                }
            }
        }

        public Incident GetIncident(string incidentId)
        {
            if (string.IsNullOrWhiteSpace(incidentId))
            {
                throw new ArgumentException(
                    "Incident id is required.",
                    nameof(incidentId)
                );
            }

            if (!incidents.TryGetValue(incidentId, out var incident))
            {
                throw new KeyNotFoundException("Incident was not found.");
            }

            return incident;
        }
    }
}
