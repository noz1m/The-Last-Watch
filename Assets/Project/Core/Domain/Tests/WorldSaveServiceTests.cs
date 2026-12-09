using System;
using System.IO;
using NUnit.Framework;
using TheLastWatch.Core.Application;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class WorldSaveServiceTests
    {
        [Test]
        public void SaveServiceWritesAndLoadsWorldSnapshot()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(new PatrolRoster(), sectors);
            var snapshot = new WorldSnapshotService(sectors, incidents).Capture();
            var path = Path.Combine(
                Path.GetTempPath(),
                "the-last-watch-" + Guid.NewGuid().ToString("N"),
                "world.snapshot"
            );
            var saveService = new WorldSaveService(
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );

            try
            {
                saveService.Save(path, snapshot);
                var loaded = saveService.Load(path);

                Assert.That(loaded.Checksum, Is.EqualTo(snapshot.Checksum));
            }
            finally
            {
                var directory = Path.GetDirectoryName(path);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory);
                }
            }
        }
    }
}
