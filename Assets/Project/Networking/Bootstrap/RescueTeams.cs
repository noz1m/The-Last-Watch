using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Dispatch stays authoritative. A field assignment follows its incident ID across snapshots.</summary>
    [DisallowMultipleComponent]
    public sealed class RescueTeams : MonoBehaviour
    {
        private readonly Dictionary<string, RescueCrew> active = new();
        private readonly List<string> stale = new();
        private readonly List<string> finished = new();
        private GameCompositionRoot root;
        private ReserveWildlifeHabitat habitat;
        private readonly List<RescueCrew> returning = new();
        private float nextVisibilityCheck;
        private IncidentEffects effects;
        private ReserveCoopSession coop;
        private Material fabric;
        private Texture2D palette;

        private void Start()
        {
            habitat = FindAnyObjectByType<ReserveWildlifeHabitat>();
            root = GetComponent<GameCompositionRoot>();
            effects = GetComponent<IncidentEffects>();
            coop = GetComponent<ReserveCoopSession>();
        }

        internal bool Busy(string id) => id != null && active.ContainsKey(id);
        internal bool Moving(string id) => active.TryGetValue(id, out var crew) &&
            crew.State is RescueCrew.Phase.Standby or RescueCrew.Phase.Approach or RescueCrew.Phase.Return;
        internal string Status(string id) =>
            id != null && active.TryGetValue(id, out var crew) ? crew.Caption : null;

#if UNITY_EDITOR
        [ContextMenu("Dispatch at East Camp/Fire")]
        private void FireDrill() => Dispatch(IncidentType.Fire, "north-fire-01");
        [ContextMenu("Dispatch at East Camp/Equipment")]
        private void RepairDrill() => Dispatch(IncidentType.EquipmentFailure, "north-maintenance-01");
        [ContextMenu("Dispatch at East Camp/Search")]
        private void MedicalDrill() => Dispatch(IncidentType.LostTourist, "north-search-01");

        private void Dispatch(IncidentType type, string unit)
        {
            if (!root || root.Session.State != GameSessionState.Running || root.Flood.Active ||
                (coop && coop.PlayingOnline) || root.Patrols.Get(unit).Status != PatrolUnitStatus.Available)
            {
                Debug.LogWarning(LocalizationManager.T("rescueTeams.start_a_solo_quick_game"));
                return;
            }
            var id = "drill-" + System.Guid.NewGuid().ToString("N");
            root.IncidentService.ReportFromTower(TowerId.North, id, ReserveSectors.EastCampground, type);
            root.IncidentService.AssignUnit(TowerId.North, id, unit);
        }
#endif

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f);
            if (dt <= 0) return;
            bool check = Time.time >= nextVisibilityCheck;
            if (check) nextVisibilityCheck = Time.time + .5f;
            for (int i = returning.Count - 1; i >= 0; i--)
            {
                var crew = returning[i];
                crew.StandDown(dt);
                if (!check || (habitat && !crew.CanRemove(habitat))) continue;
                crew.Dispose();
                returning.RemoveAt(i);
            }
            finished.Clear();
            stale.Clear();
            foreach (var key in active.Keys) stale.Add(key);
            if (root.Session.State == GameSessionState.Running)
            {
                foreach (var call in root.Incidents.Incidents)
                {
                    if (call.Status != IncidentStatus.Assigned ||
                        !call.HasFieldResponse) continue;
                    var unit = root.Patrols.Get(call.AssignedUnitId);
                    if (!active.TryGetValue(call.Id, out var crew))
                    {
                        Vector3 point;
                        if (call.Type == IncidentType.LostTourist)
                        {
                            if (!IncidentEffects.TryLocate(call, out point)) continue;
                        }
                        else if (!effects.TryGetHazard(call.Id, out point, out _)) continue;
                        if (!fabric) fabric = TouristRig.CreateMaterial(out palette);
                        int lane = 0;
                        foreach (var other in active.Values)
                            if (other.Sector == call.SectorId) lane++;
                        crew = new RescueCrew(transform, call, point, fabric, lane);
                        active.Add(call.Id, crew);
                    }
                    if (crew.Unit != unit.Id || crew.Sector != call.SectorId) continue;
                    stale.Remove(call.Id);
                    if (crew.State != RescueCrew.Phase.Home)
                        crew.Advance(dt, call, (float)unit.TravelRemaining.TotalSeconds, effects);
                    if (crew.State == RescueCrew.Phase.Home && unit.HasArrived && !(coop && coop.IsGuest))
                        finished.Add(call.Id);
                }
            }
            foreach (string id in stale) Remove(id);
            // Resolve after iterating, so observers may refresh the roster safely.
            foreach (string id in finished)
            {
                Remove(id);
                root.IncidentService.Resolve(id);
            }
        }

        private void Remove(string id)
        {
            var crew = active[id];
            if (habitat && !crew.CanRemove(habitat)) returning.Add(crew);
            else crew.Dispose();
            active.Remove(id);
        }

        private void OnDestroy()
        {
            foreach (var crew in returning) crew.Dispose();
            foreach (var crew in active.Values) crew.Dispose();
            if (fabric) Destroy(fabric);
            if (palette) Destroy(palette);
        }
    }
}
