using System;
using System.Collections.Generic;

namespace TheLastWatch.Core.Domain
{
    public enum GameEventType
    {
        IncidentReported,
        UnitAssigned,
        IncidentEscalated,
        IncidentResolved,
        UnitArrived
    }

    public sealed class GameEventRecord
    {
        public int Sequence { get; }
        public GameEventType Type { get; }
        public string IncidentId { get; }
        public string SectorId { get; }
        public string UnitId { get; }

        public GameEventRecord(
            int sequence,
            GameEventType type,
            string incidentId,
            string sectorId,
            string unitId
        )
        {
            Sequence = sequence;
            Type = type;
            IncidentId = incidentId;
            SectorId = sectorId;
            UnitId = unitId ?? string.Empty;
        }
    }

    public sealed class GameEventLog
    {
        private readonly List<GameEventRecord> records = new List<GameEventRecord>();
        private readonly int maxRecords;
        private int nextSequence = 1;

        public IReadOnlyList<GameEventRecord> Records => records;

        public GameEventLog(int maxRecords = 4096)
        {
            if (maxRecords <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRecords));
            }

            this.maxRecords = maxRecords;
        }

        public void Append(
            GameEventType type,
            string incidentId,
            string sectorId,
            string unitId = ""
        )
        {
            if (string.IsNullOrWhiteSpace(incidentId))
            {
                throw new ArgumentException("Incident id is required.", nameof(incidentId));
            }

            if (string.IsNullOrWhiteSpace(sectorId))
            {
                throw new ArgumentException("Sector id is required.", nameof(sectorId));
            }

            if (records.Count >= maxRecords)
            {
                records.RemoveAt(0);
            }

            records.Add(
                new GameEventRecord(
                    nextSequence++,
                    type,
                    incidentId,
                    sectorId,
                    unitId
                )
            );
        }
    }
}
