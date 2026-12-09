using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

using TheLastWatch.Core.Infrastructure;

namespace TheLastWatch.Networking.Bootstrap
{
    [DefaultExecutionOrder(-900)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameCompositionRoot))]
    public sealed class WorldAutoLoadController : MonoBehaviour
    {
        private static string freshScenePath;

        [SerializeField] private bool loadOnStartup = true;
        [SerializeField] private string slotName = "autosave";

        private GameCompositionRoot root;
        private SaveSlotService saveSlots;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFreshStart()
        {
            freshScenePath = null;
        }

        internal static void ReloadFresh(Scene scene)
        {
            freshScenePath = scene.path;
            try
            {
                SceneManager.LoadScene(scene.buildIndex);
            }
            catch
            {
                ResetFreshStart();
                throw;
            }
        }

        private void Awake()
        {
            if (freshScenePath == gameObject.scene.path)
            {
                ResetFreshStart();
                return;
            }

            root = GetComponent<GameCompositionRoot>();
            if (!loadOnStartup)
            {
                return;
            }

            try
            {
                var savePath = Application.persistentDataPath;
                saveSlots = CreateSaveSlots(savePath);
                if (!saveSlots.HasSnapshot(slotName))
                {
                    saveSlots = FindLegacySlots(savePath);
                    if (saveSlots == null) return;
                    Debug.Log("The Last Watch found an autosave from the previous product name.");
                }

                var snapshot = saveSlots.LoadOrBackup(slotName);
                root.RestoreWorld(new WorldSnapshotMigrator().Migrate(snapshot));
                Debug.Log("The Last Watch autosave loaded: " + slotName);
            }
            catch (System.IO.FileNotFoundException)
            {
                // First launch: no autosave is expected.
            }
            catch (Exception exception)
            {
                Debug.LogWarning("The Last Watch autosave was not loaded: " + exception.Message);
            }
        }

        private SaveSlotService FindLegacySlots(string currentPath)
        {
            var parent = Path.GetDirectoryName(currentPath);
            if (!string.IsNullOrEmpty(parent))
            {
                var previousProduct = CreateSaveSlots(Path.Combine(parent, "My project (1)"));
                if (previousProduct.HasSnapshot(slotName)) return previousProduct;
            }

            if (Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.OSXEditor)
            {
                var userDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (!string.IsNullOrEmpty(userDirectory))
                {
                    var applicationSupport = Path.Combine(userDirectory, "Library", "Application Support");
                    var previousBundle = CreateSaveSlots(Path.Combine(applicationSupport, "com.DefaultCompany.2D-URP"));
                    if (previousBundle.HasSnapshot(slotName)) return previousBundle;
                }
            }

            return null;
        }

        private static SaveSlotService CreateSaveSlots(string directory)
        {
            return new SaveSlotService(directory, new AtomicFileStore(), new WorldSnapshotBinarySerializer());
        }
    }
}
