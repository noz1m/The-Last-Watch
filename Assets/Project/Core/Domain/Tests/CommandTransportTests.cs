using System;
using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class CommandTransportTests
    {
        [Test]
        public void LocalTransportUsesAuthenticatedGatewayPath()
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
            var transport = new LocalCommandTransport(gateway);
            var result = transport.Send(
                new DispatchCommandDto
                {
                    CommandId = "transport-01",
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

            Assert.That(result.Succeeded, Is.True);
        }
    }
}
