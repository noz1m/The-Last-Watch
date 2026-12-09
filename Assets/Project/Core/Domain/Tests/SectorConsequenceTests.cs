using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SectorConsequenceTests
    {
        [Test]
        public void SectorReflectsItsMostSevereUnresolvedIncident()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit("north-ranger-02", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(roster, sectors);
            var fire = new Incident("fire-01", "sector-north", IncidentType.Fire);
            var breach = new Incident("breach-01", "sector-north", IncidentType.FenceBreach);

            coordinator.ReportFromTower(TowerId.North, fire);
            coordinator.ReportFromTower(TowerId.North, breach);
            Assert.That(sectors.Get("sector-north").Condition, Is.EqualTo(SectorCondition.Critical));

            coordinator.AssignUnit("fire-01", "north-ranger-01");
            coordinator.AssignUnit("breach-01", "north-ranger-02");
            coordinator.Resolve("fire-01");

            Assert.That(
                sectors.Get("sector-north").Condition,
                Is.EqualTo(SectorCondition.Damaged)
            );

            coordinator.Resolve("breach-01");

            Assert.That(
                sectors.Get("sector-north").Condition,
                Is.EqualTo(SectorCondition.Stable)
            );
        }
    }
}
