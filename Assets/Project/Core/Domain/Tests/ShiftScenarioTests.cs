using System;
using NUnit.Framework;

namespace TheLastWatch.Core.Domain.Tests
{
    public sealed class ShiftScenarioTests
    {
        [Test]
        public void CompleteShiftScenarioMaintainsWorldConsequences()
        {
            var session = new GameSession();
            var sectors = new SectorRegistry();
            sectors.Add(new Sector("sector-north", "Northern wetlands", new[] { TowerId.North }));

            var roster = new PatrolRoster();
            roster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
            var incidents = new IncidentCoordinator(roster, sectors);

            session.Start();
            incidents.ReportFromTower(
                TowerId.North,
                new Incident("fire-01", "sector-north", IncidentType.Fire)
            );
            incidents.ReportFromTower(
                TowerId.North,
                new Incident("lost-01", "sector-north", IncidentType.LostTourist)
            );

            incidents.Advance(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
            Assert.That(incidents.GetIncident("fire-01").Status, Is.EqualTo(IncidentStatus.Escalated));
            Assert.That(incidents.GetIncident("lost-01").Status, Is.EqualTo(IncidentStatus.Escalated));

            incidents.AssignUnit("fire-01", "north-ranger-01");
            incidents.Resolve("fire-01");
            Assert.That(sectors.Get("sector-north").Condition, Is.Not.EqualTo(SectorCondition.Stable));

            incidents.AssignUnit("lost-01", "north-ranger-01");
            incidents.Resolve("lost-01");
            Assert.That(sectors.Get("sector-north").Condition, Is.EqualTo(SectorCondition.Stable));

            session.Finish();
            Assert.That(session.State, Is.EqualTo(GameSessionState.Finished));
            Assert.That(roster.Get("north-ranger-01").Status, Is.EqualTo(PatrolUnitStatus.Available));
        }
    }
}
