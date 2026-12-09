using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Infrastructure
{
    public enum SaveOperationType
    {
        Saved,
        Loaded,
        Migrated,
        Failed
    }

    public sealed class SaveOperationRecord
    {
        public int Sequence { get; }
        public SaveOperationType Type { get; }
        public string Path { get; }
        public string Error { get; }

        public SaveOperationRecord(
            int sequence,
            SaveOperationType type,
            string path,
            string error
        )
        {
            Sequence = sequence;
            Type = type;
            Path = path ?? string.Empty;
            Error = error ?? string.Empty;
        }
    }

    public sealed class SaveOperationLog
    {
        private readonly List<SaveOperationRecord> records =
            new List<SaveOperationRecord>();
        private readonly int maxRecords;

        public IReadOnlyList<SaveOperationRecord> Records => records;

        public SaveOperationLog(int maxRecords = 2048)
        {
            if (maxRecords <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRecords));
            }

            this.maxRecords = maxRecords;
        }

        public void Append(SaveOperationType type, string path, string error = "")
        {
            if (records.Count >= maxRecords)
            {
                records.RemoveAt(0);
            }

            records.Add(
                new SaveOperationRecord(
                    records.Count == 0 ? 1 : records[records.Count - 1].Sequence + 1,
                    type,
                    path,
                    error
                )
            );
        }
    }

    public sealed class AuditedWorldSaveService
    {
        private readonly WorldSaveService service;
        private readonly SaveOperationLog log;

        public SaveOperationLog Log => log;

        public AuditedWorldSaveService(
            WorldSaveService service,
            SaveOperationLog log
        )
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
            this.log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public void Save(string path, TheLastWatch.Core.Domain.WorldSnapshot snapshot)
        {
            try
            {
                service.Save(path, snapshot);
                log.Append(SaveOperationType.Saved, path);
            }
            catch (Exception exception)
            {
                log.Append(SaveOperationType.Failed, path, exception.Message);
                throw;
            }
        }

        public TheLastWatch.Core.Domain.WorldSnapshot LoadMigrated(string path)
        {
            try
            {
                var migrated = service.LoadMigrated(path);
                log.Append(SaveOperationType.Loaded, path);
                return migrated;
            }
            catch (Exception exception)
            {
                log.Append(SaveOperationType.Failed, path, exception.Message);
                throw;
            }
        }
    }
}
