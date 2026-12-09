using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class TowerSpotlights : MonoBehaviour
    {
        internal const int Count = 4;
        internal const int All = (1 << Count) - 1;
        internal const int ToggleAll = Count;

        [SerializeField] private Light[] lamps = new Light[Count];
        [SerializeField] private GameObject[] illuminatedLenses = new GameObject[Count];

        internal int Mask { get; private set; }
        internal bool IsOn(int index) => (Mask & (1 << index)) != 0;

        private void Awake() => ApplyMask(0);

        internal bool Toggle(int index)
        {
            if (index < 0 || index > ToggleAll) return false;
            ApplyMask(index == ToggleAll ? (Mask == 0 ? All : 0) : Mask ^ (1 << index));
            return true;
        }

        internal void ApplyMask(int mask)
        {
            Mask = mask & All;
            for (int index = 0; index < Count; index++)
            {
                var on = IsOn(index);
                if (lamps[index]) lamps[index].enabled = on;
                if (illuminatedLenses[index]) illuminatedLenses[index].SetActive(on);
            }
        }
    }
}
