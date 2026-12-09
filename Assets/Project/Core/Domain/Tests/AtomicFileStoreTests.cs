using System;
using System.IO;
using NUnit.Framework;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class AtomicFileStoreTests
    {
        [Test]
        public void StoreWritesAndReadsText()
        {
            var path = Path.Combine(
                Path.GetTempPath(),
                "the-last-watch-" + Guid.NewGuid().ToString("N"),
                "snapshot.dat"
            );
            var store = new AtomicFileStore();

            try
            {
                store.WriteText(path, "snapshot-v1");
                Assert.That(store.ReadText(path), Is.EqualTo("snapshot-v1"));

                store.WriteText(path, "snapshot-v2");
                Assert.That(store.ReadText(path), Is.EqualTo("snapshot-v2"));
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
