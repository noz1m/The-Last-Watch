using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class PatrolUnitTests
    {
        [Test]
        public void RosterSelectsAvailableUnitByStableIdentifier()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-02", TowerId.North, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));

            Assert.That(
                roster.GetAvailable(TowerId.North).Id,
                Is.EqualTo("north-ranger-01")
            );
        }

        [Test]
        public void UnitStartsAvailableAndBelongsToOneTower()
        {
            var unit = new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger);

            Assert.That(unit.Status, Is.EqualTo(PatrolUnitStatus.Available));
            Assert.That(unit.Owner, Is.EqualTo(TowerId.North));
        }

        [Test]
        public void AvailableUnitCanBeDispatchedAndCompleted()
        {
            var unit = new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger);

            unit.Dispatch("incident-17");
            Assert.That(unit.Status, Is.EqualTo(PatrolUnitStatus.Dispatched));
            Assert.That(unit.AssignmentId, Is.EqualTo("incident-17"));

            unit.CompleteAssignment();
            Assert.That(unit.Status, Is.EqualTo(PatrolUnitStatus.Available));
            Assert.That(unit.AssignmentId, Is.Empty);
        }

        [Test]
        public void DispatchedUnitCannotReceiveSecondAssignment()
        {
            var unit = new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger);
            unit.Dispatch("incident-17");

            Assert.That(
                () => unit.Dispatch("incident-18"),
                Throws.InvalidOperationException
            );
        }
    }
}
