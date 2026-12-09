using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class CommandAuditLogTests
    {
        [Test]
        public void AuditedGatewayRecordsAcceptedAndRejectedCommands()
        {
            var roster = new PatrolRoster();
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(roster, sectors);
            var gateway = new DispatchCommandGateway(
                new DispatchCommandProcessor(
                    new IncidentApplicationService(incidents),
                    new AssistanceCoordinator(roster, incidents)
                )
            );
            var audit = new CommandAuditLog();
            var auditedGateway = new AuditedCommandGateway(gateway, audit);
            var limiter = new CommandRateLimiter(1, TimeSpan.FromSeconds(1));
            var command = new DispatchCommandDto
            {
                CommandId = "audit-01",
                Sequence = 1,
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            var accepted = auditedGateway.ExecuteAuthenticated(
                command,
                TowerId.North,
                TimeSpan.Zero,
                limiter
            );
            var rejected = auditedGateway.ExecuteAuthenticated(
                new DispatchCommandDto
                {
                    CommandId = "audit-02",
                    Sequence = 2,
                    Type = DispatchCommandType.ReportIncident,
                    Id = "fire-02",
                    SectorId = "sector-north",
                    Tower = TowerId.North,
                    IncidentType = IncidentType.Fire
                },
                TowerId.North,
                TimeSpan.FromMilliseconds(100),
                limiter
            );

            Assert.That(accepted.Succeeded, Is.True);
            Assert.That(rejected.Succeeded, Is.False);
            Assert.That(audit.Records, Has.Count.EqualTo(2));
            Assert.That(audit.Records[0].Sequence, Is.EqualTo(1));
            Assert.That(audit.Records[1].Error, Does.Contain("rate limit"));
        }

        [Test]
        public void AuditLogEvictsOldestRecordsAfterCapacityIsReached()
        {
            var log = new CommandAuditLog(2);
            var success = CommandExecutionResultDto.FromResult(
                CommandExecutionResult.Success("ok")
            );

            log.Append("command-01", TowerId.North, success);
            log.Append("command-02", TowerId.North, success);
            log.Append("command-03", TowerId.North, success);

            Assert.That(log.Records, Has.Count.EqualTo(2));
            Assert.That(log.Records[0].CommandId, Is.EqualTo("command-02"));
            Assert.That(log.Records[1].CommandId, Is.EqualTo("command-03"));
            Assert.That(log.Records[1].Sequence, Is.EqualTo(3));
        }
    }
}
