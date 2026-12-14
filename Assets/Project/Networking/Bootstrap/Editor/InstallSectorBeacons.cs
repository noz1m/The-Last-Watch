using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    /// <summary>
    /// Adds a beacon set to the scene's <see cref="ReserveIncidentSignals"/> for every sector of
    /// the reserve sector catalogue that has none yet, placed above the sector's map landmark.
    /// Run from the menu or with <c>-executeMethod ...InstallSectorBeacons.Run</c>.
    /// </summary>
    internal static class InstallSectorBeacons
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const float BeaconHeight = 6.6f;

        // Sector ID -> scene landmark. Mirrors ReserveSectors IDs and Sectors anchors;
        // the editor assembly references neither, so the table is repeated here.
        private static readonly (string Id, string Anchor)[] Sectors =
        {
            ("east-camp", "Camp_LakesideCamp"), ("west-road", "Reserve West Gate"),
            ("ranger-base", "Park Ranger SUV"), ("fire-station", "01 Emergency Services Base"),
            ("forest-lake", "Camp_ForestLakeCamp"), ("river-valley", "Camp_RiverValleyCamp")
        };

        [MenuItem("Tools/The Last Watch/Install Sector Beacons")]
        internal static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var signals = UnityEngine.Object.FindFirstObjectByType<ReserveIncidentSignals>();
            if (signals == null) throw new InvalidOperationException("ReserveIncidentSignals is missing from the scene.");

            var setup = new SerializedObject(signals);
            var array = setup.FindProperty("signals");
            var parent = GameObject.Find("Reserve-Signals");
            if (parent == null) parent = new GameObject("Reserve-Signals");

            var added = 0;
            foreach (var sector in Sectors)
            {
                if (Has(array, sector.Id)) continue;
                var landmark = GameObject.Find(sector.Anchor);
                if (landmark == null)
                {
                    Debug.LogError($"Beacon skipped: anchor '{sector.Anchor}' for {sector.Id} not found.");
                    continue;
                }

                var p = landmark.transform.position;
                var direction = Mathf.Abs(p.x) > Mathf.Abs(p.z)
                    ? p.x > 0 ? ObservationDirection.East : ObservationDirection.West
                    : p.z > 0 ? ObservationDirection.North : ObservationDirection.South;
                array.arraySize++;
                PrototypePresentation.WriteSignal(array.GetArrayElementAtIndex(array.arraySize - 1), sector.Id,
                    direction, new Vector3(p.x, p.y + BeaconHeight, p.z), parent.transform);
                added++;
            }

            setup.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"InstallSectorBeacons: added {added}, total {array.arraySize}.");
        }

        private static bool Has(SerializedProperty array, string sectorId)
        {
            for (var i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).FindPropertyRelative("SectorId").stringValue == sectorId) return true;
            }

            return false;
        }
    }
}
