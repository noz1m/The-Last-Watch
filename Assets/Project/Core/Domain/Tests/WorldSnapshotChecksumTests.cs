using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSnapshotChecksumTests
    {
        [Test]
        public void EquivalentSnapshotsHaveTheSameChecksum()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var first = new WorldSnapshotService(sectors, incidents).Capture();
            var second = new WorldSnapshotService(sectors, incidents).Capture();

            Assert.That(first.Checksum, Is.EqualTo(second.Checksum));
        }

        [Test]
        public void RestoreRejectsWrongChecksum()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();

            Assert.That(
                () => new WorldSnapshotService(sectors, incidents)
                    .Restore(snapshot, new PatrolRoster(), "invalid"),
                Throws.InvalidOperationException
            );
        }
    }
}
