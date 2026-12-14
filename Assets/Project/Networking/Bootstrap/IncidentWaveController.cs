using System;
using System.Collections;
using System.Linq;
using UnityEngine;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class IncidentWaveController : MonoBehaviour
    {
        private static readonly IncidentType[] WaveTypes =
        {
            IncidentType.LostTourist, IncidentType.Fire, IncidentType.Trespass,
            IncidentType.InjuredAnimal, IncidentType.FenceBreach, IncidentType.EquipmentFailure,
            IncidentType.Poaching
        };
        // Each tower reports waves only in sectors it can observe, in the stable ReserveSectors order.
        private static readonly string[] NorthSectors = SectorsObservedBy(TowerId.North);
        private static readonly string[] SouthSectors = SectorsObservedBy(TowerId.South);
        [SerializeField] private bool generateDuringShift = true;
        [SerializeField, Min(5f)] private float intervalSeconds = 45f;
        [SerializeField, Min(1)] private int maxOpenIncidents = 4;

        private GameCompositionRoot root;
        private Coroutine waveRoutine;
        private int sequence;

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
        }

        private void OnEnable()
        {
            if (generateDuringShift)
            {
                waveRoutine = StartCoroutine(GenerateWaves());
            }
        }

        private void OnDisable()
        {
            if (waveRoutine != null)
            {
                StopCoroutine(waveRoutine);
                waveRoutine = null;
            }
        }

        private IEnumerator GenerateWaves()
        {
            while (true)
            {
                yield return new WaitForSeconds(intervalSeconds);
                if (root == null || root.Flood.Active || root.SessionService.State != GameSessionState.Running)
                {
                    continue;
                }

                var openCount = 0;
                foreach (var incident in root.IncidentService.Incidents)
                {
                    if (incident.Status != IncidentStatus.Resolved)
                    {
                        openCount++;
                    }
                }

                if (openCount >= maxOpenIncidents)
                {
                    continue;
                }

                var waveIndex = sequence % WaveTypes.Length;
                var round = sequence / WaveTypes.Length;
                var tower = (waveIndex + round) % 2 == 0 ? TowerId.North : TowerId.South;
                var towerSectors = tower == TowerId.North ? NorthSectors : SouthSectors;
                var sectorId = towerSectors[(sequence / 2) % towerSectors.Length];
                var incidentType = WaveTypes[waveIndex];
                var incidentId = "wave-" + sequence++ + "-" + Guid.NewGuid().ToString("N");
                root.IncidentService.ReportFromTower(tower, incidentId, sectorId, incidentType, asSignal: true);
            }
        }

        private static string[] SectorsObservedBy(TowerId tower) => ReserveSectors.All
            .Where(definition => definition.ObservingTowers.Contains(tower))
            .Select(definition => definition.Id)
            .ToArray();
    }
}
