using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace TheLastWatch.Core.Domain
{
    [Serializable]
    public sealed class SectorSnapshot
    {
        public string Id { get; }
        public string Name { get; }
        public SectorCondition Condition { get; }
        public IReadOnlyCollection<TowerId> ObservingTowers { get; }

        public SectorSnapshot(
            string id,
            string name,
            SectorCondition condition,
            IReadOnlyCollection<TowerId> observingTowers
        )
        {
            Id = id;
            Name = name;
            Condition = condition;
            ObservingTowers = observingTowers;
        }
    }

    [Serializable]
    public sealed class IncidentSnapshot
    {
        public string Id { get; }
        public string SectorId { get; }
        public IncidentType Type { get; }
        public IncidentPriority Priority { get; }
        public IncidentStatus Status { get; }
        public string AssignedUnitId { get; }
        public TimeSpan Age { get; }
        public bool WasEscalated { get; }
        public bool IsPublished { get; }

        public IncidentSnapshot(
            string id,
            string sectorId,
            IncidentType type,
            IncidentPriority priority,
            IncidentStatus status,
            string assignedUnitId,
            TimeSpan age,
            bool wasEscalated = false,
            bool isPublished = true
        )
        {
            IsPublished = isPublished;
            Id = id;
            SectorId = sectorId;
            Type = type;
            Priority = priority;
            Status = status;
            AssignedUnitId = assignedUnitId;
            Age = age;
            WasEscalated = wasEscalated || status == IncidentStatus.Escalated;
        }
    }

    [Serializable]
    public sealed class PatrolUnitSnapshot
    {
        public string Id { get; }
        public TowerId Owner { get; }
        public PatrolUnitType Type { get; }
        public PatrolUnitStatus Status { get; }
        public string AssignmentId { get; }
        public TimeSpan TravelRemaining { get; }

        public PatrolUnitSnapshot(
            string id,
            TowerId owner,
            PatrolUnitType type,
            PatrolUnitStatus status,
            string assignmentId,
            TimeSpan travelRemaining = default
        )
        {
            Id = id;
            Owner = owner;
            Type = type;
            Status = status;
            AssignmentId = assignmentId ?? string.Empty;
            TravelRemaining = travelRemaining;
        }
    }

    [Serializable]
    public sealed class WorldSnapshot
    {
        /// <summary>
        /// Version 4 is the nine-sector layout. Snapshots from versions 0–3 may hold only the three
        /// legacy sectors. WorldSnapshotMigrator maps those sectors and fills in the rest.
        /// The binary format is the same as version 3.
        /// </summary>
        public const int CurrentVersion = 5;

        public int Version { get; }
        public IReadOnlyCollection<SectorSnapshot> Sectors { get; }
        public IReadOnlyCollection<IncidentSnapshot> Incidents { get; }
        public IReadOnlyCollection<PatrolUnitSnapshot> PatrolUnits { get; }
        public string Checksum => WorldSnapshotChecksum.Compute(this);

        public WorldSnapshot(
            IReadOnlyCollection<SectorSnapshot> sectors,
            IReadOnlyCollection<IncidentSnapshot> incidents
        ) : this(sectors, incidents, new List<PatrolUnitSnapshot>(), CurrentVersion)
        {
        }

        public WorldSnapshot(
            IReadOnlyCollection<SectorSnapshot> sectors,
            IReadOnlyCollection<IncidentSnapshot> incidents,
            IReadOnlyCollection<PatrolUnitSnapshot> patrolUnits,
            int version = CurrentVersion
        )
        {
            if (version < 0 || version > CurrentVersion)
            {
                throw new ArgumentOutOfRangeException(nameof(version));
            }

            Version = version;
            Sectors = sectors ?? throw new ArgumentNullException(nameof(sectors));
            Incidents = incidents ?? throw new ArgumentNullException(nameof(incidents));
            PatrolUnits = patrolUnits ?? new List<PatrolUnitSnapshot>();
        }
    }

    public static class WorldSnapshotChecksum
    {
        public static string Compute(WorldSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var builder = new StringBuilder();
            builder.Append(snapshot.Version).Append('|');

            foreach (var sector in snapshot.Sectors.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                builder.Append(sector.Id).Append('|')
                    .Append(sector.Name).Append('|')
                    .Append((int)sector.Condition).Append('|');

                foreach (var tower in sector.ObservingTowers.OrderBy(item => item))
                {
                    builder.Append((int)tower).Append(',');
                }

                builder.Append(';');
            }

            foreach (var incident in snapshot.Incidents.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                builder.Append(incident.Id).Append('|')
                    .Append(incident.SectorId).Append('|')
                    .Append((int)incident.Type).Append('|')
                    .Append((int)incident.Priority).Append('|')
                    .Append((int)incident.Status).Append('|')
                    .Append(incident.AssignedUnitId).Append('|')
                    .Append(incident.Age.Ticks);
                if (snapshot.Version >= 3)
                {
                    builder.Append('|').Append(incident.WasEscalated ? '1' : '0');
                }
                if (snapshot.Version >= 5)
                {
                    builder.Append('|').Append(incident.IsPublished ? '1' : '0');
                }
                builder.Append(';');
            }

            foreach (var unit in snapshot.PatrolUnits.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                builder.Append(unit.Id).Append('|')
                    .Append((int)unit.Owner).Append('|')
                    .Append((int)unit.Type).Append('|')
                    .Append((int)unit.Status).Append('|')
                    .Append(unit.AssignmentId);
                if (snapshot.Version >= 2)
                {
                    builder.Append('|').Append(unit.TravelRemaining.Ticks);
                }
                builder.Append(';');
            }

            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(builder.ToString());
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
            }
        }
    }
}
