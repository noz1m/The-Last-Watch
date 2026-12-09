using System;
using System.Collections;
using UnityEngine;

using TheLastWatch.Core.Domain;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class IncidentSimulationController : MonoBehaviour
    {
        public static readonly TimeSpan DefaultIncidentDeadline = TimeSpan.FromSeconds(30);
        [SerializeField, Min(0.1f)] private float tickSeconds = 1f;
        [SerializeField, Min(1f)] private float escalationThresholdSeconds = (float)DefaultIncidentDeadline.TotalSeconds;

        public TimeSpan IncidentDeadline => TimeSpan.FromSeconds(escalationThresholdSeconds);

        private GameCompositionRoot root;
        private Coroutine simulationRoutine;

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
        }

        private void OnEnable()
        {
            simulationRoutine = StartCoroutine(RunSimulation());
        }

        private void OnDisable()
        {
            if (simulationRoutine != null)
            {
                StopCoroutine(simulationRoutine);
                simulationRoutine = null;
            }
        }

        private IEnumerator RunSimulation()
        {
            while (true)
            {
                yield return new WaitForSeconds(tickSeconds);
                if (root == null || root.SessionService.State != GameSessionState.Running)
                {
                    continue;
                }

                root.IncidentService.Advance(
                    TimeSpan.FromSeconds(tickSeconds),
                    IncidentDeadline
                );
            }
        }
    }
}
