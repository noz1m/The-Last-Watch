using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class ObservationApplicationServiceTests
    {
        [Test]
        public void ServiceReturnsOnlyObservableSectorsAndAvailableUnits()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            sectors.Add(new Sector("sector-south", "Southern forest", new[] { TowerId.South }));
            var patrols = new PatrolRoster();
            patrols.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var service = new ObservationApplicationService(sectors, patrols);

            Assert.That(service.GetObservableSectors(TowerId.North), Has.Count.EqualTo(1));
            Assert.That(service.CountAvailable(TowerId.North), Is.EqualTo(1));
        }
    }
}
