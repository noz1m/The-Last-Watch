using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class AuditedCommandTransportTests
    {
        [Test]
        public void AuditedTransportRecordsCommandResult()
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
            var log = new CommandAuditLog();
            var transport = new AuditedCommandTransport(
                new LocalCommandTransport(gateway),
                log
            );

            transport.Send(
                new DispatchCommandDto
                {
                    CommandId = "audited-transport-01",
                    Sequence = 1,
                    Type = DispatchCommandType.ReportIncident,
                    Id = "fire-01",
                    SectorId = "sector-north",
                    Tower = TowerId.North,
                    IncidentType = IncidentType.Fire
                },
                TowerId.North,
                TimeSpan.Zero,
                new CommandRateLimiter(10, TimeSpan.FromSeconds(1))
            );

            Assert.That(log.Records, Has.Count.EqualTo(1));
            Assert.That(log.Records[0].Succeeded, Is.True);
        }
    }
}
