using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed class ReserveInfrastructure : MonoBehaviour
    {
        [SerializeField] private Transform[] arms;
        [SerializeField] private DispatcherStations stations;
        [SerializeField] private ReserveCoopSession coop;
        private int openMask;

        internal int OpenMask => openMask;
        internal Vector3 GatePosition(int gate) => arms[gate].parent.position;
        internal int MovingCount { get; private set; }
        internal bool IsOpen(int gate) => (openMask & (1 << gate)) != 0;

        internal void RequestToggle(int gate)
        {
            if (stations.ActiveTower != TowerId.South || gate < 0 || gate >= arms.Length) return;
            if (!coop.Relay(gate == 0 ? CoopAction.ToggleNorthGate : CoopAction.ToggleWestGate))
                ApplyToggle(gate);
        }

        internal bool ApplyToggle(int gate)
        {
            if (gate < 0 || gate >= arms.Length) return false;
            openMask ^= 1 << gate;
            return true;
        }

        internal void ApplyMask(int mask) => openMask = mask & 3;

        private void Update()
        {
            MovingCount = 0;
            for (var i = 0; i < arms.Length; i++)
            {
                var target = Quaternion.Euler(0, 0, IsOpen(i) ? 83 : 0);
                if (Quaternion.Angle(arms[i].localRotation, target) < .1f) continue;
                MovingCount++;
                arms[i].localRotation = Quaternion.RotateTowards(arms[i].localRotation, target, 48f * Time.deltaTime);
            }
        }
    }
}
