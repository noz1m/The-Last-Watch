using System;
using System.Linq;
using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class IncidentEscalationTests
    {
        [Test]
        public void UnassignedIncidentEscalatesAfterConfiguredThreshold()
        {
            var roster = new PatrolRoster();
            var coordinator = new IncidentCoordinator(roster);
            var incident = new Incident("fire-01", "sector-north", IncidentType.Fire);
            coordinator.Report(incident);

            coordinator.Advance(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1));
            Assert.That(incident.Status, Is.EqualTo(IncidentStatus.Reported));

            coordinator.Advance(TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1));
            Assert.That(incident.Status, Is.EqualTo(IncidentStatus.Escalated));
        }

        [Test]
        public void EscalatedIncidentCanStillBeAssigned()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var coordinator = new IncidentCoordinator(roster);
            coordinator.Report(new Incident("fire-01", "sector-north", IncidentType.Fire));
            coordinator.Advance(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1));

            coordinator.AssignUnit("fire-01", "north-ranger-01");

            Assert.That(
                coordinator.GetIncident("fire-01").Status,
                Is.EqualTo(IncidentStatus.Assigned)
            );
        }

        [TestCase(IncidentType.Fire, 8, false)]
        [TestCase(IncidentType.LostTourist, 8, false)]
        [TestCase(IncidentType.EquipmentFailure, 8, false)]
        [TestCase(IncidentType.Fire, 30, true)]
        [TestCase(IncidentType.Trespass, 8, true)]
        public void FieldResponseDeadlineIncludesTravelButExcludesWork(IncidentType type, int travel, bool late)
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("team", TowerId.North, PatrolSpecialization.RequiredFor(type)));
            var sectors = new SectorRegistry();
            ReserveSectors.AddMissingTo(sectors);
            var coordinator = new IncidentCoordinator(roster, sectors, (_, _) => TimeSpan.FromSeconds(travel));
            var call = new Incident("call", ReserveSectors.EastCampground, type);
            coordinator.ReportFromTower(TowerId.North,call);
            coordinator.AssignUnit(call.Id,"team");
            coordinator.Advance(TimeSpan.FromSeconds(35), TimeSpan.FromSeconds(30));
            coordinator.Advance(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30));
            Assert.AreEqual(late, call.WasEscalated);
            Assert.AreEqual(45, call.Age.TotalSeconds);
        }

        [Test]
        public void TravellingPatrolDoesNotStopDeadlineOrLoseItsAssignment()
        {
            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("ranger", TowerId.North, PatrolUnitType.Ranger));
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("north", "Wetlands", new[] { TowerId.North }));
            var coordinator = new IncidentCoordinator(roster, sectors, (_, _) => TimeSpan.FromSeconds(8));
            var incident = new Incident("fire", "north", IncidentType.Fire);
            coordinator.ReportFromTower(TowerId.North, incident);
            var deadline = TimeSpan.FromSeconds(30);
            coordinator.Advance(TimeSpan.FromSeconds(27), deadline);
            coordinator.AssignUnit(incident.Id, "ranger");

            coordinator.Advance(TimeSpan.FromSeconds(3), deadline);

            Assert.That(incident.Status, Is.EqualTo(IncidentStatus.Assigned));
            Assert.That(incident.WasEscalated, Is.True);
            Assert.That(roster.Get("ranger").HasArrived, Is.False);
            coordinator.Advance(TimeSpan.FromSeconds(5), deadline);
            coordinator.Resolve(incident.Id);
            Assert.That(incident.WasEscalated, Is.True);
            Assert.That(coordinator.EventLog.Records.Count(record => record.Type == GameEventType.IncidentEscalated),
                Is.EqualTo(1));
        }
    }
}
