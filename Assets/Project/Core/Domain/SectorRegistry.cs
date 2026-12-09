using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public sealed class SectorRegistry
    {
        private readonly Dictionary<string, Sector> sectors =
            new Dictionary<string, Sector>();

        public IReadOnlyCollection<Sector> Sectors => sectors.Values;

        public void Add(Sector sector)
        {
            if (sector == null)
            {
                throw new ArgumentNullException(nameof(sector));
            }

            if (!sectors.TryAdd(sector.Id, sector))
            {
                throw new InvalidOperationException(
                    "A sector with this id already exists."
                );
            }
        }

        /// <summary>
        /// Returns true when a sector with this ID is registered.
        /// <example><code>if (!registry.Contains(ReserveSectors.FireStation)) { ... }</code></example>
        /// </summary>
        public bool Contains(string sectorId)
        {
            return sectorId != null && sectors.ContainsKey(sectorId);
        }

        public Sector Get(string sectorId)
        {
            if (string.IsNullOrWhiteSpace(sectorId))
            {
                throw new ArgumentException("Sector id is required.", nameof(sectorId));
            }

            if (!sectors.TryGetValue(sectorId, out var sector))
            {
                throw new KeyNotFoundException("Sector was not found.");
            }

            return sector;
        }

        public bool CanObserve(TowerId tower, string sectorId)
        {
            return Get(sectorId).CanBeObservedBy(tower);
        }

        public void ApplyIncident(Incident incident)
        {
            if (incident == null)
            {
                throw new ArgumentNullException(nameof(incident));
            }

            Get(incident.SectorId).ApplyIncident(incident.Type);
        }

        public void RecoverFromIncident(Incident incident)
        {
            if (incident == null)
            {
                throw new ArgumentNullException(nameof(incident));
            }

            Get(incident.SectorId).Recover();
        }
    }
}
