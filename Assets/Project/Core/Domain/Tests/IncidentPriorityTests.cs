using System;
using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class IncidentPriorityTests
    {
        [Test]
        public void CoordinatorSelectsCriticalIncidentBeforeOlderNormalIncident()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            var tourist = new Incident("tourist-01", "sector-north", IncidentType.LostTourist);
            var fire = new Incident("fire-01", "sector-north", IncidentType.Fire);
            coordinator.Report(tourist);
            coordinator.Advance(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10));
            coordinator.Report(fire);

            Assert.That(coordinator.GetNextIncident(), Is.SameAs(fire));
        }

        [Test]
        public void AssignNextIncidentReturnsSelectedIncidentId()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));

            var assignedId = coordinator.AssignNextIncident("north-ranger-01");

            Assert.That(assignedId, Is.EqualTo("fire-01"));
            Assert.That(
                coordinator.GetIncident(assignedId).Status,
                Is.EqualTo(IncidentStatus.Assigned)
            );
        }
    }
}
