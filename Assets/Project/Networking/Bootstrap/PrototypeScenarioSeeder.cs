using UnityEngine;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class PrototypeScenarioSeeder : MonoBehaviour
    {
        [SerializeField] private bool seedOnSessionStart = true;

        private GameCompositionRoot root;
        private bool seeded;

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
        }

        private void OnEnable()
        {
            if (root != null)
            {
                root.SessionService.StateChanged += HandleSessionStateChanged;
            }
        }

        private void OnDisable()
        {
            if (root != null)
            {
                root.SessionService.StateChanged -= HandleSessionStateChanged;
            }
        }

        private void HandleSessionStateChanged(object sender, GameSessionStateChangedEventArgs args)
        {
            if (root.Flood.Active || !seedOnSessionStart || seeded || args.CurrentState != GameSessionState.Running)
            {
                return;
            }

            seeded = true;
            SeedIfMissing(
                TowerId.North,
                "demo-lost-tourist",
                ReserveSectors.NorthernWetlands,
                IncidentType.LostTourist
            );
            SeedIfMissing(
                TowerId.South,
                "demo-fire",
                ReserveSectors.SouthernForest,
                IncidentType.Fire
            );
        }

        private void SeedIfMissing(TowerId tower, string id, string sectorId, IncidentType type)
        {
            foreach (var incident in root.IncidentService.Incidents)
            {
                if (incident.Id == id)
                {
                    return;
                }
            }

            root.IncidentService.ReportFromTower(tower, id, sectorId, type, asSignal: true);
        }
    }
}
