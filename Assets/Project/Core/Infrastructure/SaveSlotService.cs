#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Infrastructure
{
    public sealed class SaveSlotService
    {
        private readonly string directory;
        private readonly AtomicFileStore fileStore;
        private readonly WorldSnapshotBinarySerializer serializer;

        public SaveSlotService(
            string directory,
            AtomicFileStore fileStore,
            WorldSnapshotBinarySerializer serializer
        )
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("Save directory is required.", nameof(directory));
            }

            this.directory = directory;
            this.fileStore = fileStore ?? throw new ArgumentNullException(nameof(fileStore));
            this.serializer = serializer ??
                throw new ArgumentNullException(nameof(serializer));
        }

        public void Save(string slot, WorldSnapshot snapshot)
        {
            ValidateSlot(slot);
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var data = serializer.Serialize(snapshot);
            var path = GetPath(slot);

            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", true);
                if (File.Exists(path + ".sha256"))
                {
                    File.Copy(path + ".sha256", path + ".bak.sha256", true);
                }
            }

            fileStore.WriteBytes(path, data);
            fileStore.WriteText(path + ".sha256", ComputeChecksum(data));
        }

        public WorldSnapshot Load(string slot)
        {
            ValidateSlot(slot);
            var path = GetPath(slot);
            var data = fileStore.ReadBytes(path);
            var expectedChecksum = fileStore.ReadText(path + ".sha256");
            if (!string.Equals(ComputeChecksum(data), expectedChecksum, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Save slot checksum mismatch.");
            }

            return serializer.Deserialize(data);
        }

        public WorldSnapshot LoadBackup(string slot)
        {
            ValidateSlot(slot);
            var path = GetPath(slot) + ".bak";
            var data = fileStore.ReadBytes(path);
            var expectedChecksum = fileStore.ReadText(path + ".sha256");
            if (!string.Equals(ComputeChecksum(data), expectedChecksum, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Backup save checksum mismatch.");
            }

            return serializer.Deserialize(data);
        }

        public WorldSnapshot LoadOrBackup(string slot)
        {
            try
            {
                return Load(slot);
            }
            catch (FileNotFoundException)
            {
                return LoadBackup(slot);
            }
            catch (InvalidDataException)
            {
                return LoadBackup(slot);
            }
        }

        public bool HasSnapshot(string slot)
        {
            ValidateSlot(slot);
            var path = GetPath(slot);
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        public WorldSnapshot LoadLatestValid(IEnumerable<string> slots)
        {
            if (slots == null)
            {
                throw new ArgumentNullException(nameof(slots));
            }

            WorldSnapshot? latest = null;
            foreach (var slot in slots)
            {
                try
                {
                    latest = Load(slot);
                }
                catch (FileNotFoundException)
                {
                }
                catch (InvalidDataException)
                {
                }
            }

            if (latest == null)
            {
                throw new InvalidOperationException("No valid save slot was found.");
            }

            return latest;
        }

        private string GetPath(string slot)
        {
            return Path.Combine(directory, slot + ".snapshot");
        }

        private static void ValidateSlot(string slot)
        {
            if (string.IsNullOrWhiteSpace(slot) ||
                slot.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                slot.Contains(".."))
            {
                throw new ArgumentException("Invalid save slot name.", nameof(slot));
            }
        }

        private static string ComputeChecksum(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", string.Empty);
            }
        }
    }
}
