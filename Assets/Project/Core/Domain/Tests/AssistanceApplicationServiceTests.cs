using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class AssistanceApplicationServiceTests
    {
        [Test]
        public void ServiceDelegatesAssistanceWorkflowToDomain()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire-01", "sector-border", IncidentType.Fire));
            var service = new AssistanceApplicationService(
                new AssistanceCoordinator(roster, incidents)
            );

            var request = service.Request(
                "help-01",
                TowerId.North,
                TowerId.South,
                "fire-01"
            );
            service.Accept(request.Id, "south-ranger-01");
            service.Complete(request.Id);

            Assert.That(request.Status, Is.EqualTo(AssistanceRequestStatus.Completed));
        }
    }
}
