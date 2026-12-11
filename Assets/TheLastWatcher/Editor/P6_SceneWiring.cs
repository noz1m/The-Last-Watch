using UnityEditor;
using UnityEngine;
using TheLastWatch.Networking.Bootstrap;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Closes the three manual wiring tasks left by P1 and P3:
    ///   1. ReserveNightVolume  — added to the DayNight object, nightVolume linked.
    ///   2. ReserveWindDriver   — added to the WindZone object in the scene.
    ///   3. ReserveWeather      — added to Weather System root, rainParticles + weatherVolume linked.
    /// Safe to re-run: skips components that are already present.
    /// </summary>
    public static class P6_SceneWiring
    {
        [MenuItem("Tools/The Last Watch/P6 — Wire Scene Components")]
        public static void Apply()
        {
            WireNightVolume();
            WireWindDriver();
            WireWeather();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());

            Debug.Log("[P6] Scene wiring complete: NightVolume, WindDriver, Weather all linked.");
        }

        // ── 1. ReserveNightVolume ──────────────────────────────────────────────────

        private static void WireNightVolume()
        {
            var dayNight = Object.FindFirstObjectByType<ReserveDayNight>();
            if (dayNight == null)
            {
                Debug.LogWarning("[P6] ReserveDayNight not found — skipping NightVolume wiring.");
                return;
            }

            if (!dayNight.TryGetComponent<ReserveNightVolume>(out var nv))
                nv = Undo.AddComponent<ReserveNightVolume>(dayNight.gameObject);

            // Find the "Night Color Volume" created by P1_NightColorGrading.
            var nightVolumeGo = GameObject.Find("Night Color Volume");
            if (nightVolumeGo == null)
            {
                Debug.LogWarning("[P6] 'Night Color Volume' not in scene — run P1 first.");
                return;
            }

            var nightVolumeComp = nightVolumeGo.GetComponent<UnityEngine.Rendering.Volume>();
            if (nightVolumeComp == null)
            {
                Debug.LogWarning("[P6] 'Night Color Volume' has no Volume component.");
                return;
            }

            var so = new SerializedObject(nv);
            var prop = so.FindProperty("nightVolume");
            if (prop != null)
            {
                prop.objectReferenceValue = nightVolumeComp;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(nv);
                Debug.Log("[P6] ✓ ReserveNightVolume → nightVolume wired.");
            }
        }

        // ── 2. ReserveWindDriver ───────────────────────────────────────────────────

        private static void WireWindDriver()
        {
            var windZone = Object.FindFirstObjectByType<WindZone>();
            if (windZone == null)
            {
                Debug.LogWarning("[P6] No WindZone in scene — skipping WindDriver.");
                return;
            }

            if (!windZone.TryGetComponent<ReserveWindDriver>(out _))
            {
                Undo.AddComponent<ReserveWindDriver>(windZone.gameObject);
                Debug.Log("[P6] ✓ ReserveWindDriver added to WindZone.");
            }
            else
            {
                Debug.Log("[P6] ReserveWindDriver already on WindZone.");
            }
        }

        // ── 3. ReserveWeather ──────────────────────────────────────────────────────

        private static void WireWeather()
        {
            const string weatherRootName = "Weather System";
            const string rainParticlesName = "Rain Particles";
            const string overcastVolumeName = "Overcast Volume";

            var weatherRoot = GameObject.Find(weatherRootName);
            if (weatherRoot == null)
            {
                Debug.LogWarning("[P6] 'Weather System' not found — run P3 first.");
                return;
            }

            if (!weatherRoot.TryGetComponent<ReserveWeather>(out var weather))
                weather = Undo.AddComponent<ReserveWeather>(weatherRoot);

            var so = new SerializedObject(weather);

            // rainParticles — child Rain Particles
            var rainGo = weatherRoot.transform.Find(rainParticlesName);
            if (rainGo != null)
            {
                var ps = rainGo.GetComponent<ParticleSystem>();
                if (ps != null) Set(so, "rainParticles", ps);
            }

            // weatherVolume — child Overcast Volume
            var overcastGo = weatherRoot.transform.Find(overcastVolumeName);
            if (overcastGo != null)
            {
                var vol = overcastGo.GetComponent<UnityEngine.Rendering.Volume>();
                if (vol != null) Set(so, "weatherVolume", vol);
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(weather);
            Debug.Log("[P6] ✓ ReserveWeather wired: rainParticles + weatherVolume linked.");
        }

        private static void Set(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = value;
        }
    }
}
