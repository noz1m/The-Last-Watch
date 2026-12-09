using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class IncidentCoordinatorTests
    {
        [Test]
        public void IncidentChangedEventSeesUpdatedSectorCondition()
        {
            var roster = new PatrolRoster();
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(roster, sectors);
            SectorCondition conditionAtNotification = SectorCondition.Stable;
            coordinator.IncidentChanged += _ =>
                conditionAtNotification = sectors.Get("sector-north").Condition;

            coordinator.ReportFromTower(
                TowerId.North,
                new Incident("fire-01", "sector-north", IncidentType.Fire)
            );

            Assert.That(conditionAtNotification, Is.EqualTo(SectorCondition.Critical));
        }

        [Test]
        public void ReportingFromTowerRaisesOneIncidentChangedEvent()
        {
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(new PatrolRoster(), sectors);
            var eventCount = 0;
            coordinator.IncidentChanged += _ => eventCount++;

            coordinator.ReportFromTower(
                TowerId.North,
                new Incident("fire-01", "sector-north", IncidentType.Fire)
            );

            Assert.That(eventCount, Is.EqualTo(1));
        }

        [Test]
        public void AvailableUnitCanBeAssignedAndReleasedWhenIncidentIsResolved()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));

            coordinator.AssignUnit("fire-01", "north-ranger-01");

            Assert.That(
                coordinator.GetIncident("fire-01").Status,
                Is.EqualTo(IncidentStatus.Assigned)
            );
            Assert.That(
                roster.Get("north-ranger-01").Status,
                Is.EqualTo(PatrolUnitStatus.Dispatched)
            );

            coordinator.Resolve("fire-01");

            Assert.That(
                coordinator.GetIncident("fire-01").Status,
                Is.EqualTo(IncidentStatus.Resolved)
            );
            Assert.That(
                roster.Get("north-ranger-01").Status,
                Is.EqualTo(PatrolUnitStatus.Available)
            );
        }

        [Test]
        public void BusyUnitCannotBeAssignedToAnotherIncident()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            coordinator.Report(new Incident("lost-01", "sector-east", IncidentType.LostTourist));
            coordinator.AssignUnit("fire-01", "north-ranger-01");

            Assert.That(
                () => coordinator.AssignUnit("lost-01", "north-ranger-01"),
                Throws.InvalidOperationException
            );
        }

        [Test]
        public void ReassigningIncidentDoesNotPartiallyMutateState()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            coordinator.AssignUnit("fire-01", "north-ranger-01");

            Assert.That(
                () => coordinator.AssignUnit("fire-01", "north-ranger-01"),
                Throws.InvalidOperationException
            );
            Assert.That(
                coordinator.GetIncident("fire-01").Status,
                Is.EqualTo(IncidentStatus.Assigned)
            );
            Assert.That(
                roster.Get("north-ranger-01").AssignmentId,
                Is.EqualTo("fire-01")
            );
        }
    }
}
