using System;

namespace TheLastWatch.Core.Domain
{
    public enum IncidentType
    {
        LostTourist,
        Fire,
        FenceBreach,
        InjuredAnimal,
        EquipmentFailure,
        Trespass,
        Poaching
    }

    public enum IncidentStatus
    {
        Reported,
        Assigned,
        Resolved,
        Escalated
    }

    public enum IncidentPriority
    {
        Low = 1,
        Normal = 2,
        High = 3,
        Critical = 4
    }

    public sealed class Incident
    {
        public string Id { get; }
        public string SectorId { get; }
        public IncidentType Type { get; }
        public IncidentPriority Priority { get; private set; }
        public IncidentStatus Status { get; private set; }
        public string AssignedUnitId { get; private set; } = string.Empty;
        public TimeSpan Age { get; private set; }
        public bool WasEscalated { get; private set; }
        /// <summary>False while the incident is a raw signal that only the coordinator (tower B) can see; true once published.</summary>
        public bool IsPublished { get; private set; } = true;
        /// <summary>These teams perform and close their own field work after arrival.</summary>
        public bool HasFieldResponse => Type is IncidentType.Fire or IncidentType.EquipmentFailure or IncidentType.LostTourist;
        public bool IsAwaitingDispatch => Status == IncidentStatus.Reported || Status == IncidentStatus.Escalated;

        public Incident(
            string id,
            string sectorId,
            IncidentType type,
            IncidentPriority? priority = null
        )
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Incident id is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(sectorId))
            {
                throw new ArgumentException("Sector id is required.", nameof(sectorId));
            }

            Id = id;
            SectorId = sectorId;
            Type = type;
            Priority = priority ?? GetDefaultPriority(type);
            Status = IncidentStatus.Reported;
            Age = TimeSpan.Zero;
        }

        public static Incident FromSnapshot(IncidentSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (snapshot.Age < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(snapshot));
            }

            if (!Enum.IsDefined(typeof(IncidentType), snapshot.Type) ||
                !Enum.IsDefined(typeof(IncidentPriority), snapshot.Priority) ||
                !Enum.IsDefined(typeof(IncidentStatus), snapshot.Status))
            {
                throw new InvalidOperationException(
                    "Incident snapshot contains an invalid enum value."
                );
            }

            if (snapshot.Status == IncidentStatus.Assigned &&
                string.IsNullOrWhiteSpace(snapshot.AssignedUnitId))
            {
                throw new InvalidOperationException(
                    "Assigned incident snapshot requires a patrol unit."
                );
            }

            var incident = new Incident(
                snapshot.Id,
                snapshot.SectorId,
                snapshot.Type,
                snapshot.Priority
            );
            incident.Status = snapshot.Status;
            incident.AssignedUnitId = snapshot.AssignedUnitId ?? string.Empty;
            incident.Age = snapshot.Age;
            incident.WasEscalated = snapshot.WasEscalated;
            incident.IsPublished = snapshot.IsPublished;
            return incident;
        }

        private Incident(
            string id,
            string sectorId,
            IncidentType type,
            IncidentPriority priority
        )
        {
            Id = id;
            SectorId = sectorId;
            Type = type;
            Priority = priority;
            Status = IncidentStatus.Reported;
            Age = TimeSpan.Zero;
        }

        private Incident(
            string id,
            string sectorId,
            IncidentType type,
            IncidentPriority priority,
            IncidentStatus status,
            string assignedUnitId,
            TimeSpan age
        ) : this(id, sectorId, type, priority)
        {
            Status = status;
            AssignedUnitId = assignedUnitId ?? string.Empty;
            Age = age;
        }

        private static IncidentPriority GetDefaultPriority(IncidentType type)
        {
            return type switch
            {
                IncidentType.Fire => IncidentPriority.Critical,
                IncidentType.FenceBreach => IncidentPriority.High,
                IncidentType.InjuredAnimal => IncidentPriority.High,
                IncidentType.LostTourist => IncidentPriority.Normal,
                _ => IncidentPriority.Low
            };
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

            if (Status == IncidentStatus.Resolved)
            {
                return;
            }

            Age += elapsed;

            if (!WasEscalated && Age >= escalationThreshold)
            {
                Escalate();
            }
        }

        internal void MarkSignal() => IsPublished = false;

        internal void MarkPublished() => IsPublished = true;

        internal void SetPriority(IncidentPriority priority)
        {
            if (!Enum.IsDefined(typeof(IncidentPriority), priority))
                throw new ArgumentOutOfRangeException(nameof(priority));
            if (!IsAwaitingDispatch)
                throw new InvalidOperationException("Only incidents awaiting dispatch can be reprioritized.");
            Priority = priority;
        }

        public void Assign(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new ArgumentException("Unit id is required.", nameof(unitId));
            }

            if (Status != IncidentStatus.Reported && Status != IncidentStatus.Escalated)
            {
                throw new InvalidOperationException(
                    "Only a reported incident can be assigned."
                );
            }

            AssignedUnitId = unitId;
            Status = IncidentStatus.Assigned;
        }

        public void Resolve()
        {
            if (Status != IncidentStatus.Assigned)
            {
                throw new InvalidOperationException(
                    "Only an assigned incident can be resolved."
                );
            }

            Status = IncidentStatus.Resolved;
        }

        public void Escalate()
        {
            if (Status == IncidentStatus.Resolved)
            {
                throw new InvalidOperationException(
                    "A resolved incident cannot be escalated."
                );
            }

            WasEscalated = true;
            if (Status == IncidentStatus.Reported)
            {
                Status = IncidentStatus.Escalated;
            }
        }
    }
}
