using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class PatrolSnapshotTests
    {
        [Test]
        public void SnapshotRestoresDispatchedPatrolState()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(roster, sectors);
            incidents.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            incidents.AssignUnit("fire-01", "north-ranger-01");
            var snapshot = new WorldSnapshotService(sectors, incidents, roster).Capture();
            var restoredRoster = new PatrolRoster();
            restoredRoster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));

            new WorldSnapshotService(sectors, incidents)
                .Restore(snapshot, restoredRoster);

            Assert.That(
                restoredRoster.Get("north-ranger-01").Status,
                Is.EqualTo(PatrolUnitStatus.Dispatched)
            );
            Assert.That(
                restoredRoster.Get("north-ranger-01").AssignmentId,
                Is.EqualTo("fire-01")
            );
        }
    }
}
