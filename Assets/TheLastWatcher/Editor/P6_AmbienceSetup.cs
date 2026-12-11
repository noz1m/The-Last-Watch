using UnityEditor;
using UnityEngine;
using TheLastWatch.Networking.Bootstrap;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Wires CC0 audio clips from Assets/Downloaded/Reserve Nature CC0/ into the
    /// ReserveAmbience component that lives on the Weather System GameObject.
    /// Run after P3_ApplyAll has created the Weather System root.
    /// </summary>
    public static class P6_AmbienceSetup
    {
        private const string WeatherRoot   = "Weather System";
        private const string AudioRoot     = "Assets/Downloaded/Reserve Nature CC0";

        [MenuItem("Tools/The Last Watch/P6 — Wire Ambient Audio")]
        public static void Apply()
        {
            var weatherGo = GameObject.Find(WeatherRoot);
            if (weatherGo == null)
            {
                Debug.LogError("[P6] Weather System not found — run P3 first (Tools → The Last Watch → P3 — Apply ALL).");
                return;
            }

            // ReserveAmbience requires ReserveWeather on the same GameObject.
            if (!weatherGo.TryGetComponent<ReserveAmbience>(out var ambience))
                ambience = Undo.AddComponent<ReserveAmbience>(weatherGo);

            // Locate the main terrain and AudioListener for the inspector slots.
            var terrain  = Object.FindFirstObjectByType<Terrain>();
            var listener = Object.FindFirstObjectByType<AudioListener>();

            var so  = new SerializedObject(ambience);

            // Stereo beds
            SetClip(so, "windAndLeaves",  Load("WindAndLeaves.ogg"));
            SetClip(so, "daytimeBirds",   Load("ForestDay.ogg"));
            SetClip(so, "nightInsects",   Load("ForestNight.ogg"));
            SetClip(so, "rainOnLeaves",   Load("RainOnLeaves.ogg"));

            // 3D point-source arrays
            SetClipArray(so, "birdCalls",   new[]
            {
                Load("BirdDawn.wav"),
                Load("BirdForest.wav"),
            });
            SetClipArray(so, "nightCalls",  new[] { Load("Owl.wav") });
            SetClipArray(so, "animalCalls", new[]
            {
                Load("FrogNear.wav"),
                Load("FrogFar.wav"),
            });

            // Scene object references
            if (terrain)
            {
                var terrainProp = so.FindProperty("terrain");
                if (terrainProp != null)
                    terrainProp.objectReferenceValue = terrain;
            }

            var lightingGo = GameObject.Find("Reserve Day Night");
            if (lightingGo && lightingGo.TryGetComponent<ReserveDayNight>(out var dn))
            {
                var lightingProp = so.FindProperty("lighting");
                if (lightingProp != null)
                    lightingProp.objectReferenceValue = dn;
            }

            if (listener)
            {
                var listenerProp = so.FindProperty("listener");
                if (listenerProp != null)
                    listenerProp.objectReferenceValue = listener;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ambience);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(weatherGo.scene);
            Debug.Log("[P6] ReserveAmbience wired: 4 stereo beds + 5 point-source clips assigned.");
        }

        private static AudioClip Load(string filename)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{filename}");
            if (clip == null)
                Debug.LogWarning($"[P6] Audio clip not found: {AudioRoot}/{filename}");
            return clip;
        }

        private static void SetClip(SerializedObject so, string field, AudioClip clip)
        {
            if (clip == null) return;
            var prop = so.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = clip;
        }

        private static void SetClipArray(SerializedObject so, string field, AudioClip[] clips)
        {
            var prop = so.FindProperty(field);
            if (prop == null) return;
            prop.arraySize = clips.Length;
            for (var i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }
        }
    }
}
