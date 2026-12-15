using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using TheLastWatch.Core.Application;
using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Networking.Bootstrap
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameCompositionRoot : MonoBehaviour
    {
        public GameSession Session { get; private set; }
        public SectorRegistry Sectors { get; private set; }
        public PatrolRoster Patrols { get; private set; }
        public IncidentCoordinator Incidents { get; private set; }
        public AssistanceCoordinator Assistance { get; private set; }
        public AssistanceApplicationService AssistanceService { get; private set; }
        public DispatchCommandProcessor Commands { get; private set; }
        public DispatchCommandGateway CommandGateway { get; private set; }
        public CommandAuditLog CommandAudit { get; private set; }
        public ICommandTransport CommandTransport { get; private set; }
        public CommandRateLimiter CommandRateLimiter { get; private set; }
        public CommandSequenceGenerator CommandSequences { get; private set; }
        public DispatchCommandFactory CommandFactory { get; private set; }
        public IncidentApplicationService IncidentService { get; private set; }
        public SessionApplicationService SessionService { get; private set; }
        public SessionSnapshotService SessionSnapshots { get; private set; }
        public ObservationApplicationService ObservationService { get; private set; }
        public WorldSnapshotService WorldSnapshots { get; private set; }

        internal RescueTeams Teams { get; private set; }
        internal FloodDirector Flood { get; private set; }

        private void Update() => Flood?.Advance(Time.deltaTime);
        private void OnApplicationQuit() => Flood?.Save();

        private void Awake()
        {
            BuildComposition();
            Flood = new FloodDirector(this, Application.persistentDataPath);
        }

        private void BuildComposition()
        {
            // The composition root owns the runtime camera adapter so a scene
            // containing only this root is still a valid playable bootstrap.
            EnsureComponent<ObservationCameraController>();
            EnsureComponent<CampTourists>();
            EnsureComponent<IncidentEffects>();
            EnsureComponent<EmergencyPower>();
            Teams = EnsureComponent<RescueTeams>();
            Session = new GameSession();
            SessionService = new SessionApplicationService(Session);
            SessionSnapshots = new SessionSnapshotService(Session);
            Sectors = new SectorRegistry();
            ReserveSectors.AddMissingTo(Sectors);
            Patrols = CreatePatrols();
            ObservationService = new ObservationApplicationService(Sectors, Patrols);
            Incidents = new IncidentCoordinator(Patrols, Sectors, CalculateTravelTime, requireSpecialist: true);
            IncidentService = new IncidentApplicationService(Incidents);
            WorldSnapshots = new WorldSnapshotService(Sectors, Incidents, Patrols, CalculateTravelTime, requireSpecialist: true);
            Assistance = new AssistanceCoordinator(Patrols, Incidents);
            AssistanceService = new AssistanceApplicationService(Assistance);
            Commands = new DispatchCommandProcessor(IncidentService, Assistance);
            CommandGateway = new DispatchCommandGateway(Commands);
            CommandAudit = new CommandAuditLog();
            CommandRateLimiter = new CommandRateLimiter(30, System.TimeSpan.FromSeconds(1));
            CommandSequences = new CommandSequenceGenerator();
            CommandFactory = new DispatchCommandFactory(CommandSequences);
            CommandTransport = new AuditedCommandTransport(
                new LocalCommandTransport(CommandGateway),
                CommandAudit
            );
        }

        private T EnsureComponent<T>() where T : Component
        {
            var existing = GetComponent<T>();
            return existing != null ? existing : gameObject.AddComponent<T>();
        }

        public void RestoreWorld(WorldSnapshot snapshot)
        {
            var restored = WorldSnapshots.Restore(snapshot, Patrols);
            Sectors = restored.Sectors;
            ReserveSectors.AddMissingTo(Sectors);
            Incidents = restored.Incidents;
            ObservationService = new ObservationApplicationService(Sectors, Patrols);
            IncidentService = new IncidentApplicationService(Incidents);
            WorldSnapshots = new WorldSnapshotService(Sectors, Incidents, Patrols, CalculateTravelTime, requireSpecialist: true);
            Assistance = new AssistanceCoordinator(Patrols, Incidents);
            AssistanceService = new AssistanceApplicationService(Assistance);
            Commands = new DispatchCommandProcessor(IncidentService, Assistance);
            CommandGateway = new DispatchCommandGateway(Commands);
            CommandTransport = new AuditedCommandTransport(
                new LocalCommandTransport(CommandGateway),
                CommandAudit
            );
        }

        internal TimeSpan CalculateTravelTime(PatrolUnit unit, Incident incident)
        {
            var sector = Sectors.Get(incident.SectorId);
            if (sector.ObservingTowers.Count > 1) return TimeSpan.FromSeconds(10);

            return TimeSpan.FromSeconds(sector.CanBeObservedBy(unit.Owner) ? 8 : 14);
        }

        private static PatrolRoster CreatePatrols()
        {
            var patrols = new PatrolRoster();
            AddTowerUnits(patrols, TowerId.North, "north");
            AddTowerUnits(patrols, TowerId.South, "south");
            return patrols;
        }

        private static void AddTowerUnits(PatrolRoster roster, TowerId tower, string prefix)
        {
            roster.Add(new PatrolUnit(prefix + "-fire-01", tower, PatrolUnitType.FireCrew));
            roster.Add(new PatrolUnit(prefix + "-fire-02", tower, PatrolUnitType.FireCrew));
            roster.Add(new PatrolUnit(prefix + "-ranger-01", tower, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit(prefix + "-ranger-02", tower, PatrolUnitType.Ranger));
            roster.Add(new PatrolUnit(prefix + "-maintenance-01", tower, PatrolUnitType.Maintenance));
            roster.Add(new PatrolUnit(prefix + "-search-01", tower, PatrolUnitType.SearchAndRescue));
            roster.Add(new PatrolUnit(prefix + "-wildlife-01", tower, PatrolUnitType.WildlifeSpecialist));
            roster.Add(new PatrolUnit(prefix + "-hunter-01", tower, PatrolUnitType.Hunter));
        }
    }
}
