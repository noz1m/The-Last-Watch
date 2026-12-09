using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SectorConditionTests
    {
        [Test]
        public void FireMakesSectorCriticalAndResolutionRecoversIt()
        {
            var sector = new Sector(
                "sector-north",
                "Northern wetlands",
                new[] { TowerId.North }
            );

            sector.ApplyIncident(IncidentType.Fire);
            Assert.That(sector.Condition, Is.EqualTo(SectorCondition.Critical));

            sector.Recover();
            Assert.That(sector.Condition, Is.EqualTo(SectorCondition.Stable));
        }

        [Test]
        public void LostSectorCannotRecover()
        {
            var sector = new Sector(
                "sector-north",
                "Northern wetlands",
                new[] { TowerId.North }
            );

            sector.MarkLost();
            sector.Recover();

            Assert.That(sector.Condition, Is.EqualTo(SectorCondition.Lost));
        }
    }
}
