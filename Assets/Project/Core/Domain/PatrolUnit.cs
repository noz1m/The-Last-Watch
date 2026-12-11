using System;

namespace TheLastWatch.Core.Domain
{
    public enum TowerId
    {
        North,
        South
    }

    public enum PatrolUnitType
    {
        Ranger,
        SearchAndRescue,
        Maintenance,
        FireCrew,
        WildlifeSpecialist,
        Hunter
    }

    public enum PatrolUnitStatus
    {
        Available,
        Dispatched,
        Unavailable
    }

    public sealed class PatrolUnit
    {
        public string Id { get; }
        public TowerId Owner { get; }
        public PatrolUnitType Type { get; }
        public PatrolUnitStatus Status { get; private set; }
        public string AssignmentId { get; private set; } = string.Empty;
        public TimeSpan TravelRemaining { get; private set; }
        public bool HasArrived => Status == PatrolUnitStatus.Dispatched && TravelRemaining == TimeSpan.Zero;

        public event EventHandler<PatrolUnitStatusChangedEventArgs> StatusChanged = delegate { };

        public PatrolUnit(string id, TowerId owner, PatrolUnitType type)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Patrol unit id is required.", nameof(id));
            }

            Id = id;
            Owner = owner;
            Type = type;
            Status = PatrolUnitStatus.Available;
        }

        public void Dispatch(string assignmentId, TimeSpan travelTime = default)
        {
            if (string.IsNullOrWhiteSpace(assignmentId))
            {
                throw new ArgumentException(
                    "Assignment id is required.",
                    nameof(assignmentId)
                );
            }

            if (Status != PatrolUnitStatus.Available)
            {
                throw new InvalidOperationException(
                    "Only an available patrol unit can be dispatched."
                );
            }

            if (travelTime < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(travelTime));
            }

            AssignmentId = assignmentId;
            TravelRemaining = travelTime;
            ChangeStatus(PatrolUnitStatus.Dispatched);
        }

        internal void AdvanceTravel(TimeSpan elapsed)
        {
            TravelRemaining = elapsed >= TravelRemaining ? TimeSpan.Zero : TravelRemaining - elapsed;
        }

        public void CompleteAssignment()
        {
            if (!HasArrived)
            {
                throw new InvalidOperationException(
                    "A patrol unit must arrive before completing its assignment."
                );
            }

            AssignmentId = string.Empty;
            ChangeStatus(PatrolUnitStatus.Available);
        }

        public void SetUnavailable()
        {
            if (Status == PatrolUnitStatus.Dispatched)
            {
                throw new InvalidOperationException(
                    "A dispatched patrol unit must complete or cancel its assignment first."
                );
            }

            ChangeStatus(PatrolUnitStatus.Unavailable);
        }

        public void RestoreState(PatrolUnitStatus status, string assignmentId, TimeSpan travelRemaining = default)
        {
            if (!Enum.IsDefined(typeof(PatrolUnitStatus), status))
            {
                throw new ArgumentOutOfRangeException(nameof(status));
            }

            if (status == PatrolUnitStatus.Dispatched &&
                string.IsNullOrWhiteSpace(assignmentId))
            {
                throw new ArgumentException(
                    "A dispatched unit requires an assignment id.",
                    nameof(assignmentId)
                );
            }

            if (travelRemaining < TimeSpan.Zero ||
                (status != PatrolUnitStatus.Dispatched && travelRemaining != TimeSpan.Zero))
            {
                throw new ArgumentOutOfRangeException(nameof(travelRemaining));
            }

            Status = status;
            AssignmentId = assignmentId ?? string.Empty;
            TravelRemaining = travelRemaining;
        }

        private void ChangeStatus(PatrolUnitStatus nextStatus)
        {
            var previousStatus = Status;
            Status = nextStatus;
            StatusChanged(
                this,
                new PatrolUnitStatusChangedEventArgs(previousStatus, nextStatus)
            );
        }
    }

    public sealed class PatrolUnitStatusChangedEventArgs : EventArgs
    {
        public PatrolUnitStatus PreviousStatus { get; }
        public PatrolUnitStatus CurrentStatus { get; }

        public PatrolUnitStatusChangedEventArgs(
            PatrolUnitStatus previousStatus,
            PatrolUnitStatus currentStatus
        )
        {
            PreviousStatus = previousStatus;
            CurrentStatus = currentStatus;
        }
    }
}
