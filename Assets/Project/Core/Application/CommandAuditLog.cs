using System;
using System.Collections.Generic;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public sealed class CommandAuditRecord
    {
        public int Sequence { get; }
        public string CommandId { get; }
        public TowerId Tower { get; }
        public bool Succeeded { get; }
        public string Error { get; }

        public CommandAuditRecord(
            int sequence,
            string commandId,
            TowerId tower,
            bool succeeded,
            string error
        )
        {
            Sequence = sequence;
            CommandId = commandId;
            Tower = tower;
            Succeeded = succeeded;
            Error = error ?? string.Empty;
        }
    }

    public sealed class CommandAuditLog
    {
        private readonly List<CommandAuditRecord> records =
            new List<CommandAuditRecord>();
        private readonly int maxRecords;

        public IReadOnlyList<CommandAuditRecord> Records => records;

        public CommandAuditLog(int maxRecords = 2048)
        {
            if (maxRecords <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRecords));
            }

            this.maxRecords = maxRecords;
        }

        public void Append(
            string commandId,
            TowerId tower,
            CommandExecutionResultDto result
        )
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (records.Count >= maxRecords)
            {
                records.RemoveAt(0);
            }

            records.Add(
                new CommandAuditRecord(
                    records.Count == 0 ? 1 : records[records.Count - 1].Sequence + 1,
                    commandId ?? string.Empty,
                    tower,
                    result.Succeeded,
                    result.Error
                )
            );
        }
    }

    public sealed class AuditedCommandGateway
    {
        private readonly DispatchCommandGateway gateway;
        private readonly CommandAuditLog auditLog;

        public CommandAuditLog AuditLog => auditLog;

        public AuditedCommandGateway(
            DispatchCommandGateway gateway,
            CommandAuditLog auditLog
        )
        {
            this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            this.auditLog = auditLog ?? throw new ArgumentNullException(nameof(auditLog));
        }

        public CommandExecutionResultDto ExecuteAuthenticated(
            DispatchCommandDto command,
            TowerId tower,
            TimeSpan serverTime,
            CommandRateLimiter rateLimiter
        )
        {
            var result = gateway.ExecuteAuthenticated(
                command,
                tower,
                serverTime,
                rateLimiter
            );
            auditLog.Append(command?.CommandId ?? string.Empty, tower, result);
            return result;
        }
    }
}
