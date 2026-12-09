using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSnapshotValidationTests
    {
        [Test]
        public void InvalidSnapshotDoesNotMutatePatrolRoster()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var snapshot = new WorldSnapshot(
                new[]
                {
                    new SectorSnapshot(
                        "sector-north",
                        "Northern wetlands",
                        SectorCondition.Stable,
                        new[] { TowerId.North }
                    ),
                    new SectorSnapshot(
                        "sector-north",
                        "Duplicate",
                        SectorCondition.Stable,
                        new[] { TowerId.North }
                    )
                },
                Array.Empty<IncidentSnapshot>(),
                new[]
                {
                    new PatrolUnitSnapshot(
                        "north-ranger-01",
                        TowerId.North,
                        PatrolUnitType.Ranger,
                        PatrolUnitStatus.Dispatched,
                        "fire-01"
                    )
                }
            );

            Assert.That(
                () => new WorldSnapshotService(sectors, incidents).Restore(snapshot, roster),
                Throws.InvalidOperationException
            );
            Assert.That(
                roster.Get("north-ranger-01").Status,
                Is.EqualTo(PatrolUnitStatus.Available)
            );
        }

        [Test]
        public void AssignedIncidentMustMatchDispatchedPatrolSnapshot()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster, sectors);
            var snapshot = new WorldSnapshot(
                new[]
                {
                    new SectorSnapshot(
                        "sector-north",
                        "Northern wetlands",
                        SectorCondition.Stable,
                        new[] { TowerId.North }
                    )
                },
                new[]
                {
                    new IncidentSnapshot(
                        "fire-01",
                        "sector-north",
                        IncidentType.Fire,
                        IncidentPriority.Critical,
                        IncidentStatus.Assigned,
                        "north-ranger-01",
                        TimeSpan.Zero
                    )
                },
                new[]
                {
                    new PatrolUnitSnapshot(
                        "north-ranger-01",
                        TowerId.North,
                        PatrolUnitType.Ranger,
                        PatrolUnitStatus.Available,
                        string.Empty
                    )
                }
            );

            Assert.That(
                () => new WorldSnapshotService(sectors, incidents).Restore(snapshot, roster),
                Throws.InvalidOperationException
            );
        }
    }
}
