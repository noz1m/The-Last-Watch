using System;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(GameCompositionRoot))]
    [DisallowMultipleComponent]
    public sealed class ReserveIncidentSignals : MonoBehaviour
    {
        [Serializable]
        private sealed class Signal
        {
            public string SectorId;
            public ObservationDirection Direction;
            public GameObject Pending;
            public GameObject Urgent;
            public GameObject Dispatched;
        }

        [SerializeField] private Signal[] signals = Array.Empty<Signal>();
        private GameCompositionRoot root;
        private DispatcherStations stations;
        private TowerId shownFor = TowerId.North;

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
            // The recorder already excludes UI. Keep the original beacons in the player's view.
            int overlay = LayerMask.NameToLayer("UI");
            foreach (var signal in signals)
                foreach (var beacon in new[] { signal.Pending, signal.Urgent, signal.Dispatched })
                    if (beacon)
                        foreach (var part in beacon.GetComponentsInChildren<MeshRenderer>(true))
                            part.gameObject.layer = overlay;
        }

        private void OnEnable()
        {
            root.IncidentService.IncidentChanged += OnIncidentChanged;
            root.SessionService.StateChanged += OnSessionChanged;
            Refresh();
        }

        private void OnDisable()
        {
            root.IncidentService.IncidentChanged -= OnIncidentChanged;
            root.SessionService.StateChanged -= OnSessionChanged;
        }

        public bool TryLocate(string sectorId, out ObservationDirection direction, Vector3? origin = null)
        {
            foreach (var signal in signals)
            {
                if (signal.SectorId == sectorId)
                {
                    direction = signal.Direction;
                    if (origin.HasValue)
                    {
                        var delta = signal.Urgent.transform.position - origin.Value;
                        direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.z)
                            ? delta.x > 0 ? ObservationDirection.East : ObservationDirection.West
                            : delta.z > 0 ? ObservationDirection.North : ObservationDirection.South;
                    }
                    return true;
                }
            }

            direction = default;
            return false;
        }

        private TowerId LocalTower
        {
            get
            {
                if (!stations) stations = FindAnyObjectByType<DispatcherStations>();
                return stations ? stations.ActiveTower : TowerId.North;
            }
        }

        // The lamps follow the tower the player sits in: tower A never sees an unpublished signal.
        private void Update()
        {
            if (LocalTower != shownFor) Refresh();
        }

        private void OnIncidentChanged(Incident incident) => Refresh();
        private void OnSessionChanged(object sender, GameSessionStateChangedEventArgs args) => Refresh();

        internal void Refresh()
        {
            shownFor = LocalTower;
            foreach (var signal in signals)
            {
                bool urgent = false, pending = false, dispatched = false;
                // Lake incidents appear on the map and recorder only. A world beacon would reveal the clearing.
                if (signal.SectorId != ReserveSectors.ForestLake && root.Session.State == GameSessionState.Running)
                {
                    foreach (var incident in root.Incidents.VisibleTo(shownFor))
                    {
                        if (incident.SectorId != signal.SectorId) continue;
                        if (incident.Status == IncidentStatus.Assigned) dispatched = true;
                        if (incident.Status == IncidentStatus.Escalated ||
                            (incident.Status == IncidentStatus.Reported && incident.Priority == IncidentPriority.Critical))
                        {
                            urgent = true;
                        }
                        else if (incident.Status == IncidentStatus.Reported)
                        {
                            pending = true;
                        }
                    }
                }

                signal.Urgent.SetActive(urgent);
                signal.Pending.SetActive(!urgent && pending);
                signal.Dispatched.SetActive(!urgent && !pending && dispatched);
            }
        }
    }
}
