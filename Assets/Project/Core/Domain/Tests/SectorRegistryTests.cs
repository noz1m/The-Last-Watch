using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SectorRegistryTests
    {
        [Test]
        public void TowerCanObserveOnlyItsAssignedSectors()
        {
            var registry = new SectorRegistry();
            registry.Add(
                new Sector(
                    "sector-north",
                    "Northern wetlands",
                    new[] { TowerId.North }
                )
            );
            registry.Add(
                new Sector(
                    "sector-border",
                    "Shared border",
                    new[] { TowerId.North, TowerId.South }
                )
            );

            Assert.That(registry.CanObserve(TowerId.North, "sector-north"), Is.True);
            Assert.That(registry.CanObserve(TowerId.South, "sector-north"), Is.False);
            Assert.That(registry.CanObserve(TowerId.North, "sector-border"), Is.True);
            Assert.That(registry.CanObserve(TowerId.South, "sector-border"), Is.True);
        }

        [Test]
        public void DuplicateSectorIdsAreRejected()
        {
            var registry = new SectorRegistry();
            registry.Add(
                new Sector("sector-north", "Northern wetlands", new[] { TowerId.North })
            );

            Assert.That(
                () => registry.Add(
                    new Sector("sector-north", "Duplicate", new[] { TowerId.South })
                ),
                Throws.InvalidOperationException
            );
        }
    }
}
