using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSaveMigrationTests
    {
        [Test]
        public void LoadingLegacySnapshotMigratesAndCreatesBackup()
        {
            var legacy = new WorldSnapshot(
                new[]
                {
                    new SectorSnapshot("sector-north", "North", SectorCondition.Alert, new[] { TowerId.North }),
                    new SectorSnapshot("sector-south", "South", SectorCondition.Stable, new[] { TowerId.South }),
                    new SectorSnapshot("sector-border", "Border", SectorCondition.Damaged, new[] { TowerId.North, TowerId.South })
                },
                new IncidentSnapshot[0],
                new PatrolUnitSnapshot[0],
                0
            );
            var directory = Path.Combine(Path.GetTempPath(), "the-last-watch-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "world.snapshot");
            var fileStore = new AtomicFileStore();
            var serializer = new WorldSnapshotBinarySerializer();
            var saveService = new WorldSaveService(fileStore, serializer);

            try
            {
                fileStore.WriteBytes(path, serializer.Serialize(legacy));
                var migrated = saveService.LoadMigrated(path);

                Assert.That(migrated.Version, Is.EqualTo(WorldSnapshot.CurrentVersion));
                Assert.That(migrated.Sectors.Select(sector => sector.Id),
                    Is.EquivalentTo(ReserveSectors.All.Select(sector => sector.Id)));
                Assert.That(migrated.Sectors.Single(sector => sector.Id == ReserveSectors.NorthernWetlands).Condition,
                    Is.EqualTo(SectorCondition.Alert));
                Assert.That(migrated.Sectors.Single(sector => sector.Id == ReserveSectors.SharedBorder).Condition,
                    Is.EqualTo(SectorCondition.Damaged));
                Assert.That(migrated.Sectors.Single(sector => sector.Id == ReserveSectors.ForestLake).Condition,
                    Is.EqualTo(SectorCondition.Stable));
                Assert.That(File.Exists(path + ".bak"), Is.True);
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }
    }
}
