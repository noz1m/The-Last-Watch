using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class AssistanceCoordinatorTests
    {
        [Test]
        public void ResolvedIncidentCannotReceiveAssistanceRequest()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            var incident = new Incident("fire-01", "sector-border", IncidentType.Fire);
            incidents.Report(incident);
            incidents.AssignUnit("fire-01", "south-ranger-01");
            incidents.Resolve("fire-01");
            var assistance = new AssistanceCoordinator(roster, incidents);

            Assert.That(
                () => assistance.Request("help-01", TowerId.North, TowerId.South, "fire-01"),
                Throws.InvalidOperationException
            );
        }

        [Test]
        public void OtherTowerCanAcceptAndCompleteAssistanceRequest()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire-01", "sector-border", IncidentType.Fire));
            var assistance = new AssistanceCoordinator(roster, incidents);
            assistance.Request("help-01", TowerId.North, TowerId.South, "fire-01");

            assistance.Accept("help-01", "south-ranger-01");
            Assert.That(
                assistance.Get("help-01").Status,
                Is.EqualTo(AssistanceRequestStatus.Accepted)
            );

            assistance.Complete("help-01");

            Assert.That(
                assistance.Get("help-01").Status,
                Is.EqualTo(AssistanceRequestStatus.Completed)
            );
        }

        [Test]
        public void RequestCannotBeAcceptedByWrongTowerUnit()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire-01", "sector-border", IncidentType.Fire));
            var assistance = new AssistanceCoordinator(roster, incidents);
            assistance.Request("help-01", TowerId.North, TowerId.South, "fire-01");

            Assert.That(
                () => assistance.Accept("help-01", "north-ranger-01"),
                Throws.InvalidOperationException
            );
        }

        [Test]
        public void DuplicateActiveRequestForIncidentIsRejected()
        {
            var roster = new PatrolRoster();
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire-01", "sector-border", IncidentType.Fire));
            var assistance = new AssistanceCoordinator(roster, incidents);
            assistance.Request("help-01", TowerId.North, TowerId.South, "fire-01");

            Assert.That(
                () => assistance.Request("help-02", TowerId.North, TowerId.South, "fire-01"),
                Throws.InvalidOperationException
            );
        }

        [Test]
        public void LocalDispatchCancelsStaleHelpAndAllowsTheNextRequest()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger", TowerId.North, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit("south-ranger", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire", "border", IncidentType.Fire));
            incidents.Report(new Incident("tourist", "border", IncidentType.LostTourist));
            var assistance = new AssistanceCoordinator(roster, incidents);
            var obsolete = assistance.Request("help-fire", TowerId.North, TowerId.South, "fire");

            incidents.AssignUnit(TowerId.North, "fire", "north-ranger");

            Assert.That(obsolete.Status, Is.EqualTo(AssistanceRequestStatus.Cancelled));
            Assert.That(() => assistance.GetPendingFor(TowerId.South), Throws.InvalidOperationException);
            Assert.That(() => assistance.Accept(obsolete.Id, "south-ranger"), Throws.InvalidOperationException);
            Assert.That(roster.Get("south-ranger").Status, Is.EqualTo(PatrolUnitStatus.Available));
            Assert.That(() => assistance.Request("help-duplicate", TowerId.North, TowerId.South, "fire"),
                Throws.InvalidOperationException);

            var next = assistance.Request("help-tourist", TowerId.North, TowerId.South, "tourist");
            Assert.That(assistance.GetPendingFor(TowerId.South), Is.SameAs(next));
        }

        [Test]
        public void AcceptingOneRequestCancelsOnlyCompetingRequestsForThatIncident()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("south-ranger", TowerId.South, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster);
            incidents.Report(new Incident("fire", "border", IncidentType.Fire));
            incidents.Report(new Incident("tourist", "border", IncidentType.LostTourist));
            var assistance = new AssistanceCoordinator(roster, incidents);
            var accepted = assistance.Request("south-help", TowerId.North, TowerId.South, "fire");
            var competing = assistance.Request("north-help", TowerId.South, TowerId.North, "fire");
            var unrelated = assistance.Request("next-help", TowerId.South, TowerId.North, "tourist");

            assistance.Accept(accepted.Id, "south-ranger");

            Assert.That(accepted.Status, Is.EqualTo(AssistanceRequestStatus.Accepted));
            Assert.That(competing.Status, Is.EqualTo(AssistanceRequestStatus.Cancelled));
            Assert.That(unrelated.Status, Is.EqualTo(AssistanceRequestStatus.Requested));
            incidents.Resolve("fire");
            Assert.That(accepted.Status, Is.EqualTo(AssistanceRequestStatus.Completed));
        }
    }
}
