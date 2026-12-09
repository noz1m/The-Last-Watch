using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Infrastructure
{
    public sealed class WorldSnapshotBinarySerializer
    {
        private const string Magic = "TLW1";

        public byte[] Serialize(WorldSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                // Write the signature byte-by-byte. BinaryWriter.Write(byte[]) is
                // implementation-dependent in older Unity/Mono profiles and may
                // emit an array-length prefix, which would shift the payload.
                writer.Write((byte)'T');
                writer.Write((byte)'L');
                writer.Write((byte)'W');
                writer.Write((byte)'1');
                writer.Write(snapshot.Version);
                WriteSectors(writer, snapshot.Sectors);
                WriteIncidents(writer, snapshot.Incidents, snapshot.Version);
                WritePatrolUnits(writer, snapshot.PatrolUnits, snapshot.Version);
                writer.Flush();
                return stream.ToArray();
            }
        }

        public WorldSnapshot Deserialize(byte[] data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            try
            {
                using (var stream = new MemoryStream(data))
                using (var reader = new BinaryReader(stream))
                {
                    if (reader.ReadByte() != (byte)'T' ||
                        reader.ReadByte() != (byte)'L' ||
                        reader.ReadByte() != (byte)'W' ||
                        reader.ReadByte() != (byte)'1')
                    {
                        throw new InvalidDataException("Invalid world snapshot header.");
                    }

                    var version = reader.ReadInt32();
                    if (version < 0 || version > WorldSnapshot.CurrentVersion)
                    {
                        throw new InvalidDataException("Unsupported world snapshot version.");
                    }
                    var sectors = ReadSectors(reader);
                    var incidents = ReadIncidents(reader, version);
                    var patrolUnits = ReadPatrolUnits(reader, version);
                    return new WorldSnapshot(sectors, incidents, patrolUnits, version);
                }
            }
            catch (EndOfStreamException exception)
            {
                throw new InvalidDataException(
                    "World snapshot binary data is truncated.",
                    exception
                );
            }
        }

        private static void WriteSectors(BinaryWriter writer, IEnumerable<SectorSnapshot> sectors)
        {
            var list = new List<SectorSnapshot>(sectors);
            writer.Write(list.Count);
            foreach (var sector in list)
            {
                WriteString(writer, sector.Id);
                WriteString(writer, sector.Name);
                writer.Write((int)sector.Condition);
                writer.Write(sector.ObservingTowers.Count);
                foreach (var tower in sector.ObservingTowers)
                {
                    writer.Write((int)tower);
                }
            }
        }

        private static void WriteIncidents(BinaryWriter writer, IEnumerable<IncidentSnapshot> incidents, int version)
        {
            var list = new List<IncidentSnapshot>(incidents);
            writer.Write(list.Count);
            foreach (var incident in list)
            {
                WriteString(writer, incident.Id);
                WriteString(writer, incident.SectorId);
                writer.Write((int)incident.Type);
                writer.Write((int)incident.Priority);
                writer.Write((int)incident.Status);
                WriteString(writer, incident.AssignedUnitId);
                writer.Write(incident.Age.Ticks);
                if (version >= 3)
                {
                    writer.Write(incident.WasEscalated);
                }
                if (version >= 5)
                {
                    writer.Write(incident.IsPublished);
                }
            }
        }

        private static void WritePatrolUnits(BinaryWriter writer, IEnumerable<PatrolUnitSnapshot> units, int version)
        {
            var list = new List<PatrolUnitSnapshot>(units);
            writer.Write(list.Count);
            foreach (var unit in list)
            {
                WriteString(writer, unit.Id);
                writer.Write((int)unit.Owner);
                writer.Write((int)unit.Type);
                writer.Write((int)unit.Status);
                WriteString(writer, unit.AssignmentId);
                if (version >= 2)
                {
                    writer.Write(unit.TravelRemaining.Ticks);
                }
            }
        }

        private static List<SectorSnapshot> ReadSectors(BinaryReader reader)
        {
            var sectors = new List<SectorSnapshot>();
            var sectorCount = reader.ReadInt32();
            for (var i = 0; i < sectorCount; i++)
            {
                var id = ReadString(reader);
                var name = ReadString(reader);
                var condition = (SectorCondition)reader.ReadInt32();
                var towers = new List<TowerId>();
                var towerCount = reader.ReadInt32();
                for (var towerIndex = 0; towerIndex < towerCount; towerIndex++)
                {
                    towers.Add((TowerId)reader.ReadInt32());
                }

                sectors.Add(new SectorSnapshot(id, name, condition, towers));
            }

            return sectors;
        }

        private static List<IncidentSnapshot> ReadIncidents(BinaryReader reader, int version)
        {
            var incidents = new List<IncidentSnapshot>();
            var incidentCount = reader.ReadInt32();
            for (var i = 0; i < incidentCount; i++)
            {
                var id = ReadString(reader);
                var sectorId = ReadString(reader);
                var type = (IncidentType)reader.ReadInt32();
                var priority = (IncidentPriority)reader.ReadInt32();
                var status = (IncidentStatus)reader.ReadInt32();
                var assigned = ReadString(reader);
                var age = new TimeSpan(reader.ReadInt64());
                var escalated = version >= 3 && reader.ReadBoolean();
                var published = version < 5 || reader.ReadBoolean();
                incidents.Add(new IncidentSnapshot(id, sectorId, type, priority, status, assigned, age, escalated, published));
            }

            return incidents;
        }

        private static List<PatrolUnitSnapshot> ReadPatrolUnits(BinaryReader reader, int version)
        {
            var units = new List<PatrolUnitSnapshot>();
            var unitCount = reader.ReadInt32();
            for (var i = 0; i < unitCount; i++)
            {
                units.Add(
                    new PatrolUnitSnapshot(
                        ReadString(reader),
                        (TowerId)reader.ReadInt32(),
                        (PatrolUnitType)reader.ReadInt32(),
                        (PatrolUnitStatus)reader.ReadInt32(),
                        ReadString(reader),
                        version >= 2 ? new TimeSpan(reader.ReadInt64()) : TimeSpan.Zero
                    )
                );
            }

            return units;
        }

        private static void WriteString(BinaryWriter writer, string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            writer.Write(bytes.Length);
            writer.Write(bytes, 0, bytes.Length);
        }

        private static string ReadString(BinaryReader reader)
        {
            var length = reader.ReadInt32();
            if (length < 0 || length > 1024 * 1024)
            {
                throw new InvalidDataException("Invalid snapshot string length.");
            }

            var bytes = reader.ReadBytes(length);
            if (bytes.Length != length)
            {
                throw new EndOfStreamException();
            }

            return Encoding.UTF8.GetString(bytes);
        }
    }
}
