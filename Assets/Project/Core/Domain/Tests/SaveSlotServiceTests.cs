using System;
using System.IO;
using NUnit.Framework;
using TheLastWatch.Core.Application;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SaveSlotServiceTests
    {
        [Test]
        public void SaveSlotRoundTripsSnapshotAndRejectsCorruption()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();
            var directory = Path.Combine(Path.GetTempPath(), "the-last-watch-" + Guid.NewGuid().ToString("N"));
            var service = new SaveSlotService(
                directory,
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );

            try
            {
                service.Save("slot-01", snapshot);
                Assert.That(service.Load("slot-01").Checksum, Is.EqualTo(snapshot.Checksum));

                File.AppendAllText(Path.Combine(directory, "slot-01.snapshot"), "corrupt");
                Assert.That(() => service.Load("slot-01"), Throws.TypeOf<InvalidDataException>());
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [Test]
        public void SavingSecondVersionCreatesVerifiedBackup()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();
            var directory = Path.Combine(Path.GetTempPath(), "the-last-watch-" + Guid.NewGuid().ToString("N"));
            var service = new SaveSlotService(
                directory,
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );

            try
            {
                service.Save("slot-01", snapshot);
                service.Save("slot-01", snapshot);

                Assert.That(
                    service.LoadBackup("slot-01").Checksum,
                    Is.EqualTo(snapshot.Checksum)
                );
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        [Test]
        public void LoadOrBackupFallsBackWhenPrimarySlotIsCorrupted()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();
            var directory = Path.Combine(Path.GetTempPath(), "the-last-watch-" + Guid.NewGuid().ToString("N"));
            var service = new SaveSlotService(
                directory,
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );

            try
            {
                service.Save("slot-01", snapshot);
                service.Save("slot-01", snapshot);
                File.AppendAllText(Path.Combine(directory, "slot-01.snapshot"), "corrupt");

                Assert.That(
                    service.LoadOrBackup("slot-01").Checksum,
                    Is.EqualTo(snapshot.Checksum)
                );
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
