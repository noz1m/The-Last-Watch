using System;
using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class GameEventLogTests
    {
        [Test]
        public void CoordinatorRecordsIncidentLifecycleInOrder()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));
            var log = new GameEventLog();
            var coordinator = new IncidentCoordinator(roster, sectors, log);
            var incident = new Incident("fire-01", "sector-north", IncidentType.Fire);

            coordinator.Report(incident);
            coordinator.AssignUnit("fire-01", "north-ranger-01");
            coordinator.Resolve("fire-01");

            Assert.That(log.Records, Has.Count.EqualTo(3));
            Assert.That(log.Records[0].Type, Is.EqualTo(GameEventType.IncidentReported));
            Assert.That(log.Records[1].Type, Is.EqualTo(GameEventType.UnitAssigned));
            Assert.That(log.Records[2].Type, Is.EqualTo(GameEventType.IncidentResolved));
            Assert.That(log.Records[2].Sequence, Is.EqualTo(3));
        }

        [Test]
        public void EscalationIsRecordedOnce()
        {
            var coordinator = new IncidentCoordinator(new PatrolRoster());
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));

            coordinator.Advance(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
            coordinator.Advance(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));

            Assert.That(logCount(coordinator.EventLog, GameEventType.IncidentEscalated), Is.EqualTo(1));
        }

        [Test]
        public void EventLogKeepsBoundedHistoryAndMonotonicSequence()
        {
            var log = new GameEventLog(2);
            log.Append(GameEventType.IncidentReported, "one", "sector");
            log.Append(GameEventType.IncidentReported, "two", "sector");
            log.Append(GameEventType.IncidentReported, "three", "sector");

            Assert.That(log.Records, Has.Count.EqualTo(2));
            Assert.That(log.Records[0].IncidentId, Is.EqualTo("two"));
            Assert.That(log.Records[0].Sequence, Is.EqualTo(2));
            Assert.That(log.Records[1].Sequence, Is.EqualTo(3));
        }

        private static int logCount(GameEventLog log, GameEventType type)
        {
            var count = 0;
            foreach (var record in log.Records)
            {
                if (record.Type == type)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
