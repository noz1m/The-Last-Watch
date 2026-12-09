#nullable enable

using System;
using System.IO;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Infrastructure
{
    public sealed class WorldSaveService
    {
        private readonly AtomicFileStore fileStore;
        private readonly WorldSnapshotBinarySerializer serializer;
        private readonly WorldSnapshotMigrator migrator;

        public WorldSaveService(
            AtomicFileStore fileStore,
            WorldSnapshotBinarySerializer serializer,
            WorldSnapshotMigrator? migrator = null
        )
        {
            this.fileStore = fileStore ?? throw new ArgumentNullException(nameof(fileStore));
            this.serializer = serializer ??
                throw new ArgumentNullException(nameof(serializer));
            this.migrator = migrator ?? new WorldSnapshotMigrator();
        }

        public void Save(string path, WorldSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var data = serializer.Serialize(snapshot);
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", true);
            }

            fileStore.WriteBytes(path, data);
        }

        public WorldSnapshot Load(string path)
        {
            return serializer.Deserialize(fileStore.ReadBytes(path));
        }

        public WorldSnapshot LoadMigrated(string path)
        {
            var loaded = Load(path);
            var migrated = migrator.Migrate(loaded);
            if (!ReferenceEquals(loaded, migrated))
            {
                Save(path, migrated);
            }

            return migrated;
        }
    }
}
