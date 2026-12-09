using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class TowerOwnershipTests
    {
        [Test]
        public void TowerCannotDispatchAnotherTowersUnit()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-border", "Shared border", new[] { TowerId.North, TowerId.South }));
            var service = new IncidentApplicationService(
                new IncidentCoordinator(roster, sectors)
            );
            service.ReportFromTower(
                TowerId.North,
                "fire-01",
                "sector-border",
                IncidentType.Fire
            );

            Assert.That(
                () => service.AssignNextAvailableUnit(TowerId.North, "south-ranger-01"),
                Throws.InvalidOperationException
            );
            Assert.That(
                roster.Get("south-ranger-01").Status,
                Is.EqualTo(PatrolUnitStatus.Available)
            );
        }
    }
}
