using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSnapshotTests
    {
        [Test]
        public void SnapshotCapturesSectorsAndIncidents()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            incidents.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            sectors.ApplyIncident(incidents.GetIncident("fire-01"));
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();

            Assert.That(snapshot.Version, Is.EqualTo(WorldSnapshot.CurrentVersion));
            Assert.That(snapshot.Sectors, Has.Count.EqualTo(1));
            Assert.That(snapshot.Incidents, Has.Count.EqualTo(1));
            Assert.That(snapshot.Incidents.GetEnumerator().MoveNext(), Is.True);
        }

        [Test]
        public void SnapshotRestoresSectorConditionAndIncidentState()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var incident = new Incident("fire-01", "sector-north", IncidentType.Fire);
            incidents.Report(incident);
            sectors.ApplyIncident(incident);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();

            var restored = new WorldSnapshotService(sectors, incidents)
                .Restore(snapshot, new PatrolRoster());

            Assert.That(
                restored.Sectors.Get("sector-north").Condition,
                Is.EqualTo(SectorCondition.Critical)
            );
            Assert.That(
                restored.Incidents.GetIncident("fire-01").Status,
                Is.EqualTo(IncidentStatus.Reported)
            );
        }
    }
}
