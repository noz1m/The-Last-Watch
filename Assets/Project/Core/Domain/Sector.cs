using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public enum SectorCondition
    {
        Stable,
        Alert,
        Damaged,
        Critical,
        Lost
    }

    public sealed class Sector
    {
        private readonly HashSet<TowerId> observingTowers;

        public string Id { get; }
        public string Name { get; }
        public SectorCondition Condition { get; private set; }
        public IReadOnlyCollection<TowerId> ObservingTowers => observingTowers;

        public Sector(string id, string name, IEnumerable<TowerId> observingTowers)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Sector id is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Sector name is required.", nameof(name));
            }

            if (observingTowers == null)
            {
                throw new ArgumentNullException(nameof(observingTowers));
            }

            Id = id;
            Name = name;
            Condition = SectorCondition.Stable;
            this.observingTowers = new HashSet<TowerId>(observingTowers);

            if (this.observingTowers.Count == 0)
            {
                throw new ArgumentException(
                    "A sector must be observable by at least one tower.",
                    nameof(observingTowers)
                );
            }
        }

        public bool CanBeObservedBy(TowerId tower)
        {
            return observingTowers.Contains(tower);
        }

        public void ApplyIncident(IncidentType incidentType)
        {
            var impact = incidentType switch
            {
                IncidentType.Fire => SectorCondition.Critical,
                IncidentType.FenceBreach => SectorCondition.Damaged,
                IncidentType.EquipmentFailure => SectorCondition.Damaged,
                _ => SectorCondition.Alert
            };

            if (impact > Condition)
            {
                Condition = impact;
            }
        }

        public void Recover()
        {
            if (Condition != SectorCondition.Lost)
            {
                Condition = SectorCondition.Stable;
            }
        }

        public void MarkLost()
        {
            Condition = SectorCondition.Lost;
        }

        public void RestoreCondition(SectorCondition condition)
        {
            if (!Enum.IsDefined(typeof(SectorCondition), condition))
            {
                throw new ArgumentOutOfRangeException(nameof(condition));
            }

            Condition = condition;
        }

    }
}
