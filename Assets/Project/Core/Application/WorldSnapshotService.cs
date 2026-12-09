using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class WorldSnapshotService
    {
        private readonly SectorRegistry sectors;
        private readonly IncidentCoordinator incidents;
        private readonly PatrolRoster roster;
        private readonly Func<PatrolUnit, Incident, TimeSpan> travelTime;
        private readonly bool requireSpecialist;

        public WorldSnapshotService(
            SectorRegistry sectors,
            IncidentCoordinator incidents
        ) : this(sectors, incidents, new PatrolRoster())
        {
        }

        public WorldSnapshotService(
            SectorRegistry sectors,
            IncidentCoordinator incidents,
            PatrolRoster roster,
            Func<PatrolUnit, Incident, TimeSpan> travelTime = null,
            bool requireSpecialist = false
        )
        {
            this.sectors = sectors ?? throw new ArgumentNullException(nameof(sectors));
            this.incidents = incidents ??
                throw new ArgumentNullException(nameof(incidents));
            this.roster = roster;
            this.travelTime = travelTime;
            this.requireSpecialist = requireSpecialist;
        }

        public WorldSnapshot Capture()
        {
            var sectorSnapshots = new List<SectorSnapshot>();
            foreach (var sector in sectors.Sectors)
            {
                sectorSnapshots.Add(
                    new SectorSnapshot(
                        sector.Id,
                        sector.Name,
                        sector.Condition,
                        sector.ObservingTowers
                    )
                );
            }

            var incidentSnapshots = new List<IncidentSnapshot>();
            foreach (var incident in incidents.Incidents)
            {
                incidentSnapshots.Add(
                    new IncidentSnapshot(
                        incident.Id,
                        incident.SectorId,
                        incident.Type,
                        incident.Priority,
                        incident.Status,
                        incident.AssignedUnitId,
                        incident.Age,
                        incident.WasEscalated,
                        incident.IsPublished
                    )
                );
            }

            var patrolSnapshots = new List<PatrolUnitSnapshot>();
            if (roster != null)
            {
                foreach (var unit in roster.Units)
                {
                    patrolSnapshots.Add(
                        new PatrolUnitSnapshot(
                            unit.Id,
                            unit.Owner,
                            unit.Type,
                            unit.Status,
                            unit.AssignmentId,
                            unit.TravelRemaining
                        )
                    );
                }
            }

            return new WorldSnapshot(sectorSnapshots, incidentSnapshots, patrolSnapshots);
        }

        public RestoredWorld Restore(WorldSnapshot snapshot, PatrolRoster roster)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return Restore(snapshot, roster, snapshot.Checksum);
        }

        public RestoredWorld Restore(
            WorldSnapshot snapshot,
            PatrolRoster roster,
            string expectedChecksum
        )
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            if (snapshot.Version != WorldSnapshot.CurrentVersion)
            {
                throw new InvalidOperationException(
                    "Unsupported world snapshot version."
                );
            }

            if (!string.Equals(snapshot.Checksum, expectedChecksum, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("World snapshot checksum mismatch.");
            }

            ValidateSnapshot(snapshot, roster);

            foreach (var unitSnapshot in snapshot.PatrolUnits)
            {
                roster.Get(unitSnapshot.Id).RestoreState(
                    unitSnapshot.Status,
                    unitSnapshot.AssignmentId,
                    unitSnapshot.TravelRemaining
                );
            }

            var restoredSectors = new SectorRegistry();
            foreach (var sectorSnapshot in snapshot.Sectors)
            {
                var sector = new Sector(
                    sectorSnapshot.Id,
                    sectorSnapshot.Name,
                    sectorSnapshot.ObservingTowers
                );
                sector.RestoreCondition(sectorSnapshot.Condition);
                restoredSectors.Add(sector);
            }

            var restoredIncidents = travelTime == null
                ? new IncidentCoordinator(roster, restoredSectors)
                : new IncidentCoordinator(roster, restoredSectors, travelTime, requireSpecialist);
            foreach (var incidentSnapshot in snapshot.Incidents)
            {
                restoredSectors.Get(incidentSnapshot.SectorId);
                restoredIncidents.Restore(Incident.FromSnapshot(incidentSnapshot));
            }

            return new RestoredWorld(restoredSectors, restoredIncidents);
        }

        private static void ValidateSnapshot(WorldSnapshot snapshot, PatrolRoster roster)
        {
            var sectorIds = new HashSet<string>();
            foreach (var sector in snapshot.Sectors)
            {
                if (!sectorIds.Add(sector.Id) ||
                    string.IsNullOrWhiteSpace(sector.Id) ||
                    !Enum.IsDefined(typeof(SectorCondition), sector.Condition))
                {
                    throw new InvalidOperationException("World snapshot contains an invalid sector.");
                }
            }

            var incidentIds = new HashSet<string>();
            var incidentsById = new Dictionary<string, IncidentSnapshot>();
            foreach (var incident in snapshot.Incidents)
            {
                if (!incidentIds.Add(incident.Id) ||
                    string.IsNullOrWhiteSpace(incident.Id) ||
                    !sectorIds.Contains(incident.SectorId) ||
                    incident.Age < TimeSpan.Zero ||
                    !Enum.IsDefined(typeof(IncidentStatus), incident.Status) ||
                    !Enum.IsDefined(typeof(IncidentPriority), incident.Priority))
                {
                    throw new InvalidOperationException("World snapshot contains an invalid incident.");
                }

                if (incident.Status == IncidentStatus.Assigned &&
                    string.IsNullOrWhiteSpace(incident.AssignedUnitId))
                {
                    throw new InvalidOperationException(
                        "Assigned incident is missing its patrol unit."
                    );
                }

                incidentsById.Add(incident.Id, incident);
            }

            var unitIds = new HashSet<string>();
            var unitsById = new Dictionary<string, PatrolUnitSnapshot>();
            foreach (var unit in snapshot.PatrolUnits)
            {
                if (!unitIds.Add(unit.Id) || string.IsNullOrWhiteSpace(unit.Id))
                {
                    throw new InvalidOperationException("World snapshot contains an invalid patrol unit.");
                }

                if (!Enum.IsDefined(typeof(PatrolUnitStatus), unit.Status) ||
                    unit.TravelRemaining < TimeSpan.Zero ||
                    (unit.Status != PatrolUnitStatus.Dispatched && unit.TravelRemaining != TimeSpan.Zero))
                {
                    throw new InvalidOperationException("World snapshot contains an invalid patrol status or travel time.");
                }

                if (unit.Status == PatrolUnitStatus.Dispatched &&
                    string.IsNullOrWhiteSpace(unit.AssignmentId))
                {
                    throw new InvalidOperationException(
                        "Dispatched patrol unit is missing its assignment."
                    );
                }

                if (unit.Status == PatrolUnitStatus.Dispatched &&
                    (!incidentsById.TryGetValue(unit.AssignmentId, out var assignedIncident) ||
                     assignedIncident.Status != IncidentStatus.Assigned ||
                     assignedIncident.AssignedUnitId != unit.Id))
                {
                    throw new InvalidOperationException(
                        "Dispatched patrol unit references an invalid incident assignment."
                    );
                }

                var runtimeUnit = roster.Get(unit.Id);
                if (runtimeUnit.Owner != unit.Owner || runtimeUnit.Type != unit.Type)
                {
                    throw new InvalidOperationException(
                        "Patrol unit identity does not match the snapshot."
                    );
                }

                unitsById.Add(unit.Id, unit);
            }

            foreach (var incident in snapshot.Incidents)
            {
                if (incident.Status == IncidentStatus.Assigned)
                {
                    if (!unitsById.TryGetValue(incident.AssignedUnitId, out var unit) ||
                        unit.Status != PatrolUnitStatus.Dispatched ||
                        unit.AssignmentId != incident.Id)
                    {
                        throw new InvalidOperationException(
                            "Assigned incident and patrol unit state do not match."
                        );
                    }
                }
            }
        }
    }

    public sealed class RestoredWorld
    {
        public SectorRegistry Sectors { get; }
        public IncidentCoordinator Incidents { get; }

        public RestoredWorld(
            SectorRegistry sectors,
            IncidentCoordinator incidents
        )
        {
            Sectors = sectors;
            Incidents = incidents;
        }
    }
}
