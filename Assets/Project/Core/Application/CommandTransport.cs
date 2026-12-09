using System;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Core.Application
{
    public interface ICommandTransport
    {
        CommandExecutionResultDto Send(
            DispatchCommandDto command,
            TowerId authenticatedTower,
            TimeSpan serverTime,
            CommandRateLimiter rateLimiter
        );
    }

    public sealed class LocalCommandTransport : ICommandTransport
    {
        private readonly DispatchCommandGateway gateway;

        public LocalCommandTransport(DispatchCommandGateway gateway)
        {
            this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
        }

        public CommandExecutionResultDto Send(
            DispatchCommandDto command,
            TowerId authenticatedTower,
            TimeSpan serverTime,
            CommandRateLimiter rateLimiter
        )
        {
            return gateway.ExecuteAuthenticated(
                command,
                authenticatedTower,
                serverTime,
                rateLimiter
            );
        }
    }

    public sealed class AuditedCommandTransport : ICommandTransport
    {
        private readonly ICommandTransport transport;
        private readonly CommandAuditLog auditLog;

        public AuditedCommandTransport(
            ICommandTransport transport,
            CommandAuditLog auditLog
        )
        {
            this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
            this.auditLog = auditLog ?? throw new ArgumentNullException(nameof(auditLog));
        }

        public CommandExecutionResultDto Send(
            DispatchCommandDto command,
            TowerId authenticatedTower,
            TimeSpan serverTime,
            CommandRateLimiter rateLimiter
        )
        {
            var result = transport.Send(
                command,
                authenticatedTower,
                serverTime,
                rateLimiter
            );
            auditLog.Append(command.CommandId, authenticatedTower, result);
            return result;
        }
    }
}
