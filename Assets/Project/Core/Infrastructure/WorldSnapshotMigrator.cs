using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Infrastructure
{
    /// <summary>
    /// Upgrades loaded world snapshots to <see cref="WorldSnapshot.CurrentVersion"/>.
    /// <example><code>
    /// var snapshot = new WorldSnapshotMigrator().Migrate(serializer.Deserialize(bytes));
    /// root.RestoreWorld(snapshot);
    /// </code></example>
    /// </summary>
    public sealed class WorldSnapshotMigrator
    {
        /// <summary>
        /// Explicit table that maps the sector IDs of three-sector saves (versions 0–3) to the stable
        /// nine-sector IDs. The legacy IDs were promoted unchanged, so the scene's serialized
        /// references stay valid. A future rename would change only this table.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> LegacySectorIds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "sector-north", ReserveSectors.NorthernWetlands },
                { "sector-south", ReserveSectors.SouthernForest },
                { "sector-border", ReserveSectors.SharedBorder }
            };

        /// <summary>
        /// Returns the snapshot unchanged if it is current. Otherwise returns a current-version copy:
        /// legacy sector IDs are remapped, saved conditions and incidents are kept, and every missing
        /// reserve sector is added in its default (Stable) condition.
        /// </summary>
        public WorldSnapshot Migrate(WorldSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            switch (snapshot.Version)
            {
                case WorldSnapshot.CurrentVersion:
                    return snapshot;

                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                    return new WorldSnapshot(
                        MigrateSectors(snapshot.Sectors),
                        MigrateIncidents(snapshot.Incidents),
                        snapshot.PatrolUnits
                    );

                default:
                    throw new InvalidOperationException(
                        "Unsupported world snapshot version."
                    );
            }
        }

        private static string MapSectorId(string sectorId)
        {
            // IDs outside the legacy table (sectors already in the nine-sector layout or custom
            // test data) are kept as they are.
            return sectorId != null && LegacySectorIds.TryGetValue(sectorId, out var mapped)
                ? mapped
                : sectorId;
        }

        private static List<SectorSnapshot> MigrateSectors(IReadOnlyCollection<SectorSnapshot> saved)
        {
            var savedById = new Dictionary<string, SectorSnapshot>(StringComparer.Ordinal);
            var unknown = new List<SectorSnapshot>();
            foreach (var sector in saved)
            {
                var id = MapSectorId(sector.Id);
                if (ReserveSectors.TryGet(id, out _))
                {
                    savedById[id] = sector;
                }
                else
                {
                    unknown.Add(sector);
                }
            }

            var result = new List<SectorSnapshot>(ReserveSectors.All.Count + unknown.Count);
            foreach (var definition in ReserveSectors.All)
            {
                // Labels and observing towers come from the stable layout. Only the condition is saved
                // state. A sector that is missing from the save starts in the default Stable condition.
                var condition = savedById.TryGetValue(definition.Id, out var sector)
                    ? sector.Condition
                    : SectorCondition.Stable;
                result.Add(new SectorSnapshot(definition.Id, definition.Name, condition, definition.ObservingTowers));
            }

            result.AddRange(unknown);
            return result;
        }

        private static List<IncidentSnapshot> MigrateIncidents(IReadOnlyCollection<IncidentSnapshot> saved)
        {
            var result = new List<IncidentSnapshot>(saved.Count);
            foreach (var incident in saved)
            {
                var sectorId = MapSectorId(incident.SectorId);
                result.Add(sectorId == incident.SectorId
                    ? incident
                    : new IncidentSnapshot(
                        incident.Id,
                        sectorId,
                        incident.Type,
                        incident.Priority,
                        incident.Status,
                        incident.AssignedUnitId,
                        incident.Age,
                        incident.WasEscalated,
                        incident.IsPublished
                    ));
            }

            return result;
        }
    }
}
