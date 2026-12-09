#nullable enable

using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public sealed class PatrolRoster
    {
        private readonly Dictionary<string, PatrolUnit> units =
            new Dictionary<string, PatrolUnit>();

        public IReadOnlyCollection<PatrolUnit> Units => units.Values;

        public void Add(PatrolUnit unit)
        {
            if (unit == null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (!units.TryAdd(unit.Id, unit))
            {
                throw new InvalidOperationException(
                    "A patrol unit with this id already exists."
                );
            }
        }

        public PatrolUnit Get(string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId))
            {
                throw new ArgumentException("Patrol unit id is required.", nameof(unitId));
            }

            if (!units.TryGetValue(unitId, out var unit))
            {
                throw new KeyNotFoundException("Patrol unit was not found.");
            }

            return unit;
        }

        public int CountAvailable(TowerId tower)
        {
            var count = 0;
            foreach (var unit in units.Values)
            {
                if (unit.Owner == tower && unit.Status == PatrolUnitStatus.Available)
                {
                    count++;
                }
            }

            return count;
        }

        public PatrolUnit GetAvailable(TowerId tower)
        {
            return FindAvailable(tower) ?? throw new InvalidOperationException(
                "No available patrol unit was found."
            );
        }

        public PatrolUnit? FindAvailable(TowerId tower, PatrolUnitType? type = null, string? preferredId = null)
        {
            PatrolUnit? selected = null;
            foreach (var unit in units.Values)
            {
                if (unit.Owner != tower || unit.Status != PatrolUnitStatus.Available ||
                    (type.HasValue && unit.Type != type.Value))
                {
                    continue;
                }

                if (unit.Id == preferredId) return unit;
                if (selected == null || string.CompareOrdinal(unit.Id, selected.Id) < 0) selected = unit;
            }

            return selected;
        }
    }
}
