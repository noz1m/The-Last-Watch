using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class ShiftOutcomeTests
    {
        [Test]
        public void FinishedShiftWithAllIncidentsResolvedSucceeds()
        {
            var session = new GameSession();
            session.Start();
            session.Finish();
            var incident = new Incident("resolved", "sector", IncidentType.Fire);
            incident.Assign("unit");
            incident.Resolve();

            var outcome = ShiftOutcomeEvaluator.Evaluate(
                session,
                new[]
                {
                    incident
                }
            );

            Assert.That(outcome.Status, Is.EqualTo(ShiftOutcomeStatus.Success));
            Assert.That(outcome.Score, Is.EqualTo(100));
        }

        [Test]
        public void RunningShiftRemainsInProgress()
        {
            var session = new GameSession();
            session.Start();

            var outcome = ShiftOutcomeEvaluator.Evaluate(session, new Incident[0]);

            Assert.That(outcome.Status, Is.EqualTo(ShiftOutcomeStatus.InProgress));
        }

        [Test]
        public void FinishedShiftWithUnresolvedEscalatedIncidentFails()
        {
            var session = new GameSession();
            session.Start();
            var incident = new Incident("fire", "sector", IncidentType.Fire);
            incident.Advance(System.TimeSpan.FromMinutes(1), System.TimeSpan.FromSeconds(1));
            session.Finish();

            var outcome = ShiftOutcomeEvaluator.Evaluate(session, new[] { incident });

            Assert.That(outcome.Status, Is.EqualTo(ShiftOutcomeStatus.Failed));
            Assert.That(outcome.UnresolvedIncidents, Is.EqualTo(1));
            Assert.That(outcome.EscalatedIncidents, Is.EqualTo(1));
            Assert.That(outcome.Score, Is.EqualTo(0));
        }

        [Test]
        public void ClosingAnOverdueIncidentStillCostsTwentyFivePoints()
        {
            var session = new GameSession();
            session.Start();
            var fire = new Incident("fire", "north", IncidentType.Fire);
            fire.Assign("ranger");
            fire.Advance(System.TimeSpan.FromSeconds(30), System.TimeSpan.FromSeconds(30));
            fire.Resolve();
            session.Finish();

            var outcome = ShiftOutcomeEvaluator.Evaluate(session, new[] { fire });

            Assert.That(outcome.Status, Is.EqualTo(ShiftOutcomeStatus.Success));
            Assert.That(outcome.ResolvedIncidents, Is.EqualTo(1));
            Assert.That(outcome.EscalatedIncidents, Is.EqualTo(1));
            Assert.That(outcome.Score, Is.EqualTo(75));
        }
    }
}
