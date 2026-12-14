using UnityEngine;

using TheLastWatch.Core.Domain;
using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class WorldAutoSaveController : MonoBehaviour
    {
        [SerializeField] private bool saveOnFinish = true;
        [SerializeField] private string slotName = "autosave";

        private GameCompositionRoot root;
        private SaveSlotService saveSlots;

        private void Awake()
        {
            root = GetComponent<GameCompositionRoot>();
            saveSlots = new SaveSlotService(
                Application.persistentDataPath,
                new AtomicFileStore(),
                new WorldSnapshotBinarySerializer()
            );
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

        private void HandleSessionStateChanged(
            object sender,
            GameSessionStateChangedEventArgs args
        )
        {
            if (root.Flood.Active || !saveOnFinish || args.CurrentState != GameSessionState.Finished)
            {
                return;
            }

            try
            {
                saveSlots.Save(slotName, root.WorldSnapshots.Capture());
                Debug.Log("The Last Watch autosave completed: " + slotName);
            }
            catch (System.Exception exception)
            {
                Debug.LogError("The Last Watch autosave failed: " + exception.Message);
            }
        }
    }
}
