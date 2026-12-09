using NUnit.Framework;
using TheLastWatch.Core.Application;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class DispatchCommandFactoryTests
    {
        [Test]
        public void FactoryCreatesSequentialAuthenticatedCommands()
        {
            var factory = new DispatchCommandFactory(new CommandSequenceGenerator());

            var first = factory.ReportIncident(
                TowerId.North,
                "fire-01",
                "sector-north",
                IncidentType.Fire
            );
            var second = factory.ReportIncident(
                TowerId.North,
                "fire-02",
                "sector-north",
                IncidentType.Fire
            );

            Assert.That(first.Sequence, Is.EqualTo(1));
            Assert.That(second.Sequence, Is.EqualTo(2));
            Assert.That(first.CommandId, Is.Not.EqualTo(second.CommandId));
            Assert.That(first.ProtocolVersion, Is.EqualTo(1));
        }
    }
}
