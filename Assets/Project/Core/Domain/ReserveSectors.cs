using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    /// <summary>
    /// Data for one reserve sector: stable ID, display label and the towers that observe it.
    /// </summary>
    public sealed class ReserveSectorDefinition
    {
        /// <summary>Stable sector ID. Saves, the scene and network data store this value.</summary>
        public string Id { get; }

        /// <summary>Label shown on the map, the CCTV and the panels.</summary>
        public string Name { get; }

        /// <summary>Towers allowed to observe this sector and report incidents in it.</summary>
        public IReadOnlyCollection<TowerId> ObservingTowers { get; }

        /// <summary>Creates a sector definition. Use the entries in <see cref="ReserveSectors.All"/>.</summary>
        public ReserveSectorDefinition(string id, string name, IReadOnlyCollection<TowerId> observingTowers)
        {
            Id = id;
            Name = name;
            ObservingTowers = observingTowers;
        }

        /// <summary>
        /// Creates a new runtime sector in its default (Stable) condition.
        /// <example><code>registry.Add(ReserveSectors.All[0].CreateSector());</code></example>
        /// </summary>
        public Sector CreateSector()
        {
            return new Sector(Id, Name, ObservingTowers);
        }
    }

    /// <summary>
    /// The reserve's fixed nine-sector layout. These IDs are explicit constants. They are never
    /// derived from names or list order. The first three are the IDs that three-sector saves used.
    /// The scene stores them as text (control zones, incident signals, CCTV channels), so they were
    /// kept unchanged.
    /// <example><code>
    /// var registry = new SectorRegistry();
    /// ReserveSectors.AddMissingTo(registry); // registry now holds all nine sectors
    /// registry.Get(ReserveSectors.EastCampground);
    /// </code></example>
    /// </summary>
    public static class ReserveSectors
    {
        /// <summary>Northern wetlands, observed by tower A (North). Legacy ID.</summary>
        public const string NorthernWetlands = "sector-north";
        /// <summary>Southern forest, observed by tower B (South). Legacy ID.</summary>
        public const string SouthernForest = "sector-south";
        /// <summary>Shared border, observed by both towers. Legacy ID.</summary>
        public const string SharedBorder = "sector-border";
        /// <summary>East campground, observed by tower A (North).</summary>
        public const string EastCampground = "east-camp";
        /// <summary>West access road, observed by tower A (North).</summary>
        public const string WestAccessRoad = "west-road";
        /// <summary>Ranger base, observed by tower A (North).</summary>
        public const string RangerBase = "ranger-base";
        /// <summary>Fire station, observed by tower B (South).</summary>
        public const string FireStation = "fire-station";
        /// <summary>Forest lake, observed by tower B (South).</summary>
        public const string ForestLake = "forest-lake";
        /// <summary>River valley, observed by tower B (South).</summary>
        public const string RiverValley = "river-valley";

        private static readonly TowerId[] NorthOnly = { TowerId.North };
        private static readonly TowerId[] SouthOnly = { TowerId.South };
        private static readonly TowerId[] BothTowers = { TowerId.North, TowerId.South };

        /// <summary>All nine sectors, in a fixed order that the scenarios use for rotation.</summary>
        public static IReadOnlyList<ReserveSectorDefinition> All { get; } = new[]
        {
            new ReserveSectorDefinition(NorthernWetlands, "Northern wetlands", NorthOnly),
            new ReserveSectorDefinition(SouthernForest, "Southern forest", SouthOnly),
            new ReserveSectorDefinition(SharedBorder, "Shared border", BothTowers),
            new ReserveSectorDefinition(EastCampground, "East campground", NorthOnly),
            new ReserveSectorDefinition(WestAccessRoad, "West access road", NorthOnly),
            new ReserveSectorDefinition(RangerBase, "Ranger base", NorthOnly),
            new ReserveSectorDefinition(FireStation, "Fire station", SouthOnly),
            new ReserveSectorDefinition(ForestLake, "Forest lake", SouthOnly),
            new ReserveSectorDefinition(RiverValley, "River valley", SouthOnly)
        };

        /// <summary>
        /// Looks up the definition for a stable sector ID.
        /// <example><code>if (ReserveSectors.TryGet(id, out var definition)) label = definition.Name;</code></example>
        /// </summary>
        public static bool TryGet(string sectorId, out ReserveSectorDefinition definition)
        {
            foreach (var candidate in All)
            {
                if (candidate.Id == sectorId)
                {
                    definition = candidate;
                    return true;
                }
            }

            definition = null;
            return false;
        }

        /// <summary>
        /// Adds every reserve sector that the registry does not already contain. Added sectors
        /// start in their default condition. Existing sectors and their conditions are not changed.
        /// <example><code>ReserveSectors.AddMissingTo(restored.Sectors);</code></example>
        /// </summary>
        public static void AddMissingTo(SectorRegistry registry)
        {
            foreach (var definition in All)
            {
                if (!registry.Contains(definition.Id))
                {
                    registry.Add(definition.CreateSector());
                }
            }
        }
    }
}
