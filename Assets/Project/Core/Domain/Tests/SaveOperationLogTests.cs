using System;
using System.IO;
using NUnit.Framework;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class SaveOperationLogTests
    {
        [Test]
        public void AuditedSaveServiceRecordsSuccessfulSaveAndLoad()
        {
            var directory = Path.Combine(Path.GetTempPath(), "the-last-watch-" + Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "world.snapshot");
            var service = new WorldSaveService(
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );
            var log = new SaveOperationLog();
            var audited = new AuditedWorldSaveService(service, log);
            var snapshot = new WorldSnapshot(
                new SectorSnapshot[0],
                new IncidentSnapshot[0],
                new PatrolUnitSnapshot[0]
            );

            try
            {
                audited.Save(path, snapshot);
                audited.LoadMigrated(path);

                Assert.That(log.Records, Has.Count.EqualTo(2));
                Assert.That(log.Records[0].Type, Is.EqualTo(SaveOperationType.Saved));
                Assert.That(log.Records[1].Type, Is.EqualTo(SaveOperationType.Loaded));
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
        public void SaveOperationLogEvictsOldestRecords()
        {
            var log = new SaveOperationLog(2);
            log.Append(SaveOperationType.Saved, "slot-01");
            log.Append(SaveOperationType.Loaded, "slot-01");
            log.Append(SaveOperationType.Failed, "slot-01", "checksum");

            Assert.That(log.Records, Has.Count.EqualTo(2));
            Assert.That(log.Records[0].Type, Is.EqualTo(SaveOperationType.Loaded));
            Assert.That(log.Records[1].Type, Is.EqualTo(SaveOperationType.Failed));
            Assert.That(log.Records[1].Sequence, Is.EqualTo(3));
        }
    }
}
