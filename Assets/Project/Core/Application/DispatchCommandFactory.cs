using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class DispatchCommandFactory
    {
        private readonly CommandSequenceGenerator sequences;

        public DispatchCommandFactory(CommandSequenceGenerator sequences)
        {
            this.sequences = sequences ??
                throw new ArgumentNullException(nameof(sequences));
        }

        public DispatchCommandDto ReportIncident(
            TowerId tower,
            string incidentId,
            string sectorId,
            IncidentType type
        )
        {
            return Create(
                tower,
                DispatchCommandType.ReportIncident,
                incidentId,
                string.Empty,
                sectorId,
                type
            );
        }

        public DispatchCommandDto AssignNextUnit(TowerId tower, string unitId)
        {
            return Create(
                tower,
                DispatchCommandType.AssignUnit,
                "assign-" + unitId,
                unitId,
                string.Empty,
                IncidentType.EquipmentFailure
            );
        }

        private DispatchCommandDto Create(
            TowerId tower,
            DispatchCommandType type,
            string id,
            string relatedId,
            string sectorId,
            IncidentType incidentType
        )
        {
            var sequence = sequences.Next(tower);
            return new DispatchCommandDto
            {
                ProtocolVersion = 1,
                CommandId = tower + "-" + sequence + "-" + type,
                Sequence = sequence,
                Type = type,
                Id = id,
                RelatedId = relatedId,
                SectorId = sectorId,
                Tower = tower,
                IncidentType = incidentType
            };
        }
    }
}
