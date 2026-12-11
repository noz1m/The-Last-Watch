using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    public static class AutonomousSceneAudit
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/Autonomous Scene Audit & Repair")]
        public static void Run()
        {
            Debug.Log("[Audit] Opening scene: " + ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            RepairWeatherWiring();
            EnsureP6Wiring();
            VerifyCoreSceneObjects();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Audit] Scene audit & repair COMPLETE.");
        }

        private static void RepairWeatherWiring()
        {
            var allWeathers = Object.FindObjectsByType<ReserveWeather>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Debug.Log($"[Audit] Found {allWeathers.Length} ReserveWeather component(s).");

            // Primary weather is the one co-located with ReserveAmbience or ReserveFog (original scene object).
            var primary = allWeathers.FirstOrDefault(w => w.GetComponent<ReserveAmbience>() != null || w.GetComponent<ReserveFog>() != null)
                       ?? allWeathers.FirstOrDefault();

            if (primary == null)
            {
                Debug.LogError("[Audit] No ReserveWeather found in scene!");
                return;
            }

            // Remove duplicate ReserveWeather components (e.g. added to "Weather System" by P6).
            foreach (var w in allWeathers)
            {
                if (w == primary) continue;
                Debug.Log($"[Audit] Removing duplicate ReserveWeather on '{w.gameObject.name}' (primary is '{primary.gameObject.name}').");
                Object.DestroyImmediate(w);
            }

            var so = new SerializedObject(primary);

            // Wire MeshRenderer rainfall
            var meshRenderer = primary.GetComponent<MeshRenderer>();
            SetObj(so, "rainfall", meshRenderer);

            // Wire north/south cabins
            var north = GameObject.Find("Prototype-Tower-Room");
            var south = GameObject.Find("South watchtower");
            if (north != null) SetObj(so, "northCabin", north.transform);
            if (south != null) SetObj(so, "southCabin", south.transform);

            // Wire wetPanes from both towers
            var panes = new List<Renderer>();
            if (north != null)
            {
                var northWet = north.transform.Find("Wet window glass");
                if (northWet != null) panes.AddRange(northWet.GetComponentsInChildren<MeshRenderer>(true));
            }
            if (south != null)
            {
                var southWet = south.transform.Find("Wet window glass");
                if (southWet != null) panes.AddRange(southWet.GetComponentsInChildren<MeshRenderer>(true));
            }
            var panesProp = so.FindProperty("wetPanes");
            if (panesProp != null && panes.Count > 0)
            {
                panesProp.arraySize = panes.Count;
                for (int i = 0; i < panes.Count; i++)
                    panesProp.GetArrayElementAtIndex(i).objectReferenceValue = panes[i];
            }

            // Default startsRaining = false (matches PlayMode tests & shift start)
            var startsProp = so.FindProperty("startsRaining");
            if (startsProp != null) startsProp.boolValue = false;

            // Wire ReserveFog
            var fog = primary.GetComponent<ReserveFog>() ?? Object.FindFirstObjectByType<ReserveFog>();
            SetObj(so, "_fog", fog);

            // Wire P3 Rain Particles & Overcast Volume if present
            var weatherSys = GameObject.Find("Weather System");
            if (weatherSys != null)
            {
                var rainGo = weatherSys.transform.Find("Rain Particles");
                if (rainGo != null) SetObj(so, "rainParticles", rainGo.GetComponent<ParticleSystem>());
                var overcastGo = weatherSys.transform.Find("Overcast Volume");
                if (overcastGo != null) SetObj(so, "weatherVolume", overcastGo.GetComponent<Volume>());
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(primary);

            // Ensure OperationsConsole points to primary ReserveWeather
            var console = Object.FindFirstObjectByType<OperationsConsole>();
            if (console != null)
            {
                var cso = new SerializedObject(console);
                SetObj(cso, "weather", primary);
                cso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(console);
            }

            Debug.Log($"[Audit] Primary ReserveWeather wired on '{primary.gameObject.name}': wetPanes={panes.Count}, fog={(fog != null)}, rainfall={(meshRenderer != null)}.");
        }

        private static void EnsureP6Wiring()
        {
            var dayNight = Object.FindFirstObjectByType<ReserveDayNight>();
            if (dayNight != null)
            {
                var nv = dayNight.GetComponent<ReserveNightVolume>() ?? dayNight.gameObject.AddComponent<ReserveNightVolume>();
                var nightVolGo = GameObject.Find("Night Color Volume");
                if (nightVolGo != null)
                {
                    var nso = new SerializedObject(nv);
                    SetObj(nso, "nightVolume", nightVolGo.GetComponent<Volume>());
                    nso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(nv);
                }
            }

            var windZone = Object.FindFirstObjectByType<WindZone>();
            if (windZone != null && windZone.GetComponent<ReserveWindDriver>() == null)
            {
                windZone.gameObject.AddComponent<ReserveWindDriver>();
                EditorUtility.SetDirty(windZone.gameObject);
            }
        }

        private static void VerifyCoreSceneObjects()
        {
            var root = Object.FindFirstObjectByType<GameCompositionRoot>();
            var atm = Object.FindFirstObjectByType<ReserveAtmosphere>();
            var fov = Object.FindFirstObjectByType<ReserveFoveatedRenderer>();
            var mon = Object.FindFirstObjectByType<SurveillanceMonitor>();
            var amb = Object.FindFirstObjectByType<ReserveAmbience>();
            Debug.Log($"[Audit] Core checks: Root={(root != null)}, Atmosphere={(atm != null)}, Foveated={(fov != null)}, CCTV={(mon != null)}, Ambience={(amb != null)}");
        }

        private static void SetObj(SerializedObject so, string propName, Object val)
        {
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = val;
        }
    }
}
