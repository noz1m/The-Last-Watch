using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class DispatchCommandGatewayTests
    {
        [Test]
        public void GatewayConvertsDtoToCommandAndBackToDto()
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
            var dto = new DispatchCommandDto
            {
                CommandId = "command-01",
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            var result = gateway.Execute(dto);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo("fire-01"));
        }

        [Test]
        public void GatewayRejectsIncompleteDtoBeforeDomainExecution()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            var gateway = new DispatchCommandGateway(
                new DispatchCommandProcessor(
                    new IncidentApplicationService(incidents),
                    new AssistanceCoordinator(roster, incidents)
                )
            );

            var result = gateway.Execute(
                new DispatchCommandDto
                {
                    CommandId = "command-02",
                    Type = DispatchCommandType.ReportIncident,
                    Id = "fire-01"
                }
            );

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Does.Contain("Sector id"));
            Assert.That(incidents.Incidents, Is.Empty);
        }

        [Test]
        public void DuplicateCommandReturnsOriginalResultWithoutRepeatingMutation()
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
            var command = new DispatchCommandDto
            {
                CommandId = "command-03",
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            var firstResult = gateway.Execute(command);
            var secondResult = gateway.Execute(command);

            Assert.That(secondResult, Is.SameAs(firstResult));
            Assert.That(incidents.Incidents, Has.Count.EqualTo(1));
        }

        [Test]
        public void GatewayEvictsOldCommandIdsAfterConfiguredCapacity()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            var gateway = new DispatchCommandGateway(
                new DispatchCommandProcessor(
                    new IncidentApplicationService(incidents),
                    new AssistanceCoordinator(roster, incidents)
                ),
                1
            );

            gateway.Execute(new DispatchCommandDto
            {
                CommandId = "command-01",
                Type = DispatchCommandType.ResolveIncident,
                Id = "missing-01"
            });
            gateway.Execute(new DispatchCommandDto
            {
                CommandId = "command-02",
                Type = DispatchCommandType.ResolveIncident,
                Id = "missing-02"
            });

            var result = gateway.Execute(new DispatchCommandDto
            {
                CommandId = "command-01",
                Type = DispatchCommandType.ResolveIncident,
                Id = "missing-01"
            });

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Is.Not.Empty);
        }

        [Test]
        public void GatewayRejectsUnsupportedProtocolVersion()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            var gateway = new DispatchCommandGateway(
                new DispatchCommandProcessor(
                    new IncidentApplicationService(incidents),
                    new AssistanceCoordinator(roster, incidents)
                )
            );

            var result = gateway.Execute(new DispatchCommandDto
            {
                ProtocolVersion = 99,
                CommandId = "command-version-01",
                Type = DispatchCommandType.ResolveIncident,
                Id = "missing-01"
            });

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Does.Contain("protocol version"));
            Assert.That(incidents.Incidents, Is.Empty);
        }

        [Test]
        public void GatewayRejectsUnsupportedTowerValue()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            var gateway = new DispatchCommandGateway(
                new DispatchCommandProcessor(
                    new IncidentApplicationService(incidents),
                    new AssistanceCoordinator(roster, incidents)
                )
            );

            var result = gateway.Execute(new DispatchCommandDto
            {
                CommandId = "command-tower-01",
                Type = DispatchCommandType.ResolveIncident,
                Id = "missing-01",
                Tower = (TowerId)99
            });

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Does.Contain("tower"));
        }
    }
}
