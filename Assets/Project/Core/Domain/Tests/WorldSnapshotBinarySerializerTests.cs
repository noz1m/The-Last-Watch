using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSnapshotBinarySerializerTests
    {
        [Test]
        public void SerializerRoundTripsSnapshotWithoutChangingChecksum()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            incidents.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();
            var serializer = new WorldSnapshotBinarySerializer();

            var restored = serializer.Deserialize(serializer.Serialize(snapshot));

            Assert.That(restored.Checksum, Is.EqualTo(snapshot.Checksum));
        }

        [TestCase(1, 0)]
        [TestCase(2, 5)]
        [TestCase(3, 5)]
        public void TravelSurvivesSaveAndLegacyUnitsAreAlreadyOnSite(int version, int expectedSeconds)
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("north", "Northern wetlands", new[] { TowerId.North }));
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("ranger", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster, sectors, (_, _) => TimeSpan.FromSeconds(8));
            var service = new WorldSnapshotService(sectors, coordinator, roster);
            coordinator.ReportFromTower(TowerId.North, new Incident("fire", "north", IncidentType.Fire));
            coordinator.AssignUnit("fire", "ranger");
            coordinator.Advance(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(30));
            Assert.That(() => coordinator.Resolve("fire"), Throws.InvalidOperationException);
            Assert.That(coordinator.GetIncident("fire").Status, Is.EqualTo(IncidentStatus.Assigned));

            var snapshot = service.Capture();
            var stored = new WorldSnapshot(snapshot.Sectors, snapshot.Incidents, snapshot.PatrolUnits, version);
            var serializer = new WorldSnapshotBinarySerializer();
            var loadedRoster = new PatrolRoster();
            loadedRoster.Add(new PatrolUnit("ranger", TowerId.North, PatrolUnitType.Ranger));
            var restored = service.Restore(new WorldSnapshotMigrator().Migrate(
                serializer.Deserialize(serializer.Serialize(stored))), loadedRoster);

            Assert.That(loadedRoster.Get("ranger").TravelRemaining, Is.EqualTo(TimeSpan.FromSeconds(expectedSeconds)));
            restored.Incidents.Advance(TimeSpan.FromSeconds(expectedSeconds), TimeSpan.FromSeconds(30));
            if (expectedSeconds > 0)
            {
                Assert.That(restored.Incidents.EventLog.Records[0].Type, Is.EqualTo(GameEventType.UnitArrived));
            }

            restored.Incidents.Resolve("fire");
            Assert.That(loadedRoster.Get("ranger").Status, Is.EqualTo(PatrolUnitStatus.Available));
            var finished = new WorldSnapshotService(restored.Sectors, restored.Incidents, loadedRoster).Capture();
            var restoredAgain = service.Restore(finished, roster);
            Assert.That(restoredAgain.Incidents.GetIncident("fire").Status, Is.EqualTo(IncidentStatus.Resolved));
        }

        [TestCase(2, IncidentStatus.Escalated, true)]
        [TestCase(2, IncidentStatus.Resolved, false)]
        [TestCase(3, IncidentStatus.Resolved, true)]
        public void EscalationHistoryRoundTripsWhenStored(int version, IncidentStatus status, bool expected)
        {
            var late = new IncidentSnapshot("fire", "north", IncidentType.Fire, IncidentPriority.Critical,
                status, string.Empty, TimeSpan.FromSeconds(40), wasEscalated: true);
            var snapshot = new WorldSnapshot(Array.Empty<SectorSnapshot>(), new[] { late },
                Array.Empty<PatrolUnitSnapshot>(), version);
            var serializer = new WorldSnapshotBinarySerializer();
            var loaded = new WorldSnapshotMigrator().Migrate(serializer.Deserialize(serializer.Serialize(snapshot)));

            foreach (var incident in loaded.Incidents)
            {
                Assert.That(Incident.FromSnapshot(incident).WasEscalated, Is.EqualTo(expected));
            }
        }
    }
}
