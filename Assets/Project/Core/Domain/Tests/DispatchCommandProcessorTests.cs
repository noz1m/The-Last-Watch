using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class DispatchCommandProcessorTests
    {
        [Test]
        public void ProcessorReturnsStructuredSuccess()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var incidents = new IncidentCoordinator(roster, sectors);
            var processor = new DispatchCommandProcessor(
                new IncidentApplicationService(incidents),
                new AssistanceCoordinator(roster, incidents)
            );
            var command = new DispatchCommand(
                DispatchCommandType.ReportIncident,
                "fire-01",
                "",
                "sector-north",
                TowerId.North,
                TowerId.South,
                IncidentType.Fire
            );

            var result = processor.Execute(command);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value, Is.EqualTo("fire-01"));
        }

        [Test]
        public void ProcessorReturnsFailureWithoutThrowingForInvalidCommand()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            var processor = new DispatchCommandProcessor(
                new IncidentApplicationService(incidents),
                new AssistanceCoordinator(roster, incidents)
            );
            var command = new DispatchCommand(
                DispatchCommandType.ResolveIncident,
                "missing",
                "",
                "",
                TowerId.North,
                TowerId.South,
                IncidentType.Fire
            );

            var result = processor.Execute(command);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Error, Is.Not.Empty);
        }
    }
}
