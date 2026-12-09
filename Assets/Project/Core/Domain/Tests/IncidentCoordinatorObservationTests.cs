using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class IncidentCoordinatorObservationTests
    {
        [Test]
        public void TowerCanReportAnIncidentFromAnObservedSector()
        {
            var roster = new PatrolRoster();
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(roster, sectors);
            var incident = new Incident("fire-01", "sector-north", IncidentType.Fire);

            coordinator.ReportFromTower(TowerId.North, incident);

            Assert.That(coordinator.GetIncident("fire-01"), Is.SameAs(incident));
        }

        [Test]
        public void TowerCannotReportAnIncidentFromAnUnobservedSector()
        {
            var roster = new PatrolRoster();
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(roster, sectors);
            var incident = new Incident("fire-01", "sector-north", IncidentType.Fire);

            Assert.That(
                () => coordinator.ReportFromTower(TowerId.South, incident),
                Throws.InvalidOperationException
            );
        }
    }
}
