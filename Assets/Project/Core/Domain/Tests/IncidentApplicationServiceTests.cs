using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class IncidentApplicationServiceTests
    {
        [Test]
        public void ServiceReportsAndAssignsIncidentThroughOneApi()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var service = new IncidentApplicationService(
                new IncidentCoordinator(roster, sectors)
            );

            service.ReportFromTower(
                TowerId.North,
                "fire-01",
                "sector-north",
                IncidentType.Fire
            );
            Assert.That(service.TryGetNextIncident(out var nextIncident), Is.True);
            Assert.That(nextIncident.Id, Is.EqualTo("fire-01"));

            var assignedIncidentId = service.AssignNextAvailableUnit("north-ranger-01");

            Assert.That(assignedIncidentId, Is.EqualTo("fire-01"));
            Assert.That(service.TryGetNextIncident(out _), Is.False);
            Assert.That(service.EventLog.Records, Has.Count.EqualTo(2));
        }

        [Test]
        public void ServiceAdvancesTimeAndRecordsEscalation()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var service = new IncidentApplicationService(
                new IncidentCoordinator(new PatrolRoster(), sectors)
            );
            service.ReportFromTower(
                TowerId.North,
                "fire-01",
                "sector-north",
                IncidentType.Fire
            );

            service.Advance(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1));

            Assert.That(
                service.EventLog.Records[1].Type,
                Is.EqualTo(GameEventType.IncidentEscalated)
            );
        }
    }
}
