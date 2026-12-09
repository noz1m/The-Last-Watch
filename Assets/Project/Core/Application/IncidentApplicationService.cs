using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class IncidentApplicationService
    {
        private readonly IncidentCoordinator coordinator;

        public GameEventLog EventLog => coordinator.EventLog;

        public System.Collections.Generic.IReadOnlyCollection<Incident> Incidents =>
            coordinator.Incidents;

        public Incident GetNextIncident()
        {
            return coordinator.GetNextIncident();
        }

        public bool TryGetNextIncident(out Incident incident)
        {
            return coordinator.TryGetNextIncident(out incident);
        }

        public event Action<Incident> IncidentChanged
        {
            add => coordinator.IncidentChanged += value;
            remove => coordinator.IncidentChanged -= value;
        }

        public event Action TimeAdvanced
        {
            add => coordinator.TimeAdvanced += value;
            remove => coordinator.TimeAdvanced -= value;
        }

        public event Action<Incident> PatrolArrived
        {
            add => coordinator.PatrolArrived += value;
            remove => coordinator.PatrolArrived -= value;
        }

        public IncidentApplicationService(IncidentCoordinator coordinator)
        {
            this.coordinator = coordinator ??
                throw new ArgumentNullException(nameof(coordinator));
        }

        public string ReportFromTower(
            TowerId tower,
            string incidentId,
            string sectorId,
            IncidentType type,
            bool asSignal = false
        )
        {
            var incident = new Incident(incidentId, sectorId, type);
            coordinator.ReportFromTower(tower, incident, asSignal);
            return incident.Id;
        }

        public void Publish(TowerId tower, string incidentId, IncidentPriority? priority = null)
        {
            coordinator.Publish(tower, incidentId, priority);
        }

        public string AssignNextAvailableUnit(string unitId)
        {
            return coordinator.AssignNextIncident(unitId);
        }

        public string AssignNextAvailableUnit(TowerId requestingTower, string unitId)
        {
            var incident = System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.ThenBy(
                    System.Linq.Enumerable.ThenByDescending(
                        System.Linq.Enumerable.OrderByDescending(
                            System.Linq.Enumerable.Where(coordinator.VisibleTo(requestingTower), i => i.IsAwaitingDispatch),
                            i => i.Priority),
                        i => i.Age),
                    i => i.Id, StringComparer.Ordinal));
            if (incident == null)
            {
                throw new InvalidOperationException("There are no open incidents.");
            }

            AssignUnit(requestingTower, incident.Id, unitId);
            return incident.Id;
        }

        public void AssignUnit(TowerId requestingTower, string incidentId, string unitId)
        {
            coordinator.AssignUnit(requestingTower, incidentId, unitId);
        }

        public void Resolve(string incidentId)
        {
            coordinator.Resolve(incidentId);
        }

        public void Advance(TimeSpan elapsed, TimeSpan escalationThreshold)
        {
            coordinator.Advance(elapsed, escalationThreshold);
        }
    }
}
