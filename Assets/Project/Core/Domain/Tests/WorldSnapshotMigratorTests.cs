using NUnit.Framework;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSnapshotMigratorTests
    {
        [Test]
        public void VersionZeroSnapshotMigratesToCurrentVersion()
        {
            var legacy = new WorldSnapshot(
                new SectorSnapshot[0],
                new IncidentSnapshot[0],
                new PatrolUnitSnapshot[0],
                0
            );

            var migrated = new WorldSnapshotMigrator().Migrate(legacy);

            Assert.That(migrated.Version, Is.EqualTo(WorldSnapshot.CurrentVersion));
        }
    }
}
