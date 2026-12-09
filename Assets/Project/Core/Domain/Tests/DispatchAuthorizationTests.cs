using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class DispatchAuthorizationTests
    {
        [Test]
        public void AuthenticatedTowerMustMatchCommandTower()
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
                CommandId = "command-auth-01",
                Sequence = 1,
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            var result = gateway.ExecuteAuthenticated(command, TowerId.South);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(incidents.Incidents, Is.Empty);
        }

        [Test]
        public void MatchingAuthenticatedTowerCanExecuteCommand()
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
                CommandId = "command-auth-02",
                Sequence = 1,
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            var result = gateway.ExecuteAuthenticated(command, TowerId.North);

            Assert.That(result.Succeeded, Is.True);
        }

        [Test]
        public void OlderAuthenticatedSequenceIsRejected()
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

            var first = new DispatchCommandDto
            {
                CommandId = "command-auth-03",
                Sequence = 2,
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-01",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };
            var stale = new DispatchCommandDto
            {
                CommandId = "command-auth-04",
                Sequence = 1,
                Type = DispatchCommandType.ReportIncident,
                Id = "fire-02",
                SectorId = "sector-north",
                Tower = TowerId.North,
                IncidentType = IncidentType.Fire
            };

            Assert.That(
                gateway.ExecuteAuthenticated(first, TowerId.North).Succeeded,
                Is.True
            );
            var staleResult = gateway.ExecuteAuthenticated(stale, TowerId.North);

            Assert.That(staleResult.Succeeded, Is.False);
            Assert.That(incidents.Incidents, Has.Count.EqualTo(1));
        }
    }
}
