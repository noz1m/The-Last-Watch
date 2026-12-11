using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TheLastWatch.Networking.Bootstrap;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P3 — создаёт систему дождя в сцене: Rain Particle System + Overcast Volume + ReserveWeather.
    /// Запустить один раз; повторный запуск найдёт существующий объект и пересоздавать не будет.
    /// После запуска добавь ReserveWeather на любой GameManager-объект и привяжи ссылки.
    /// </summary>
    public static class P3_WeatherSetup
    {
        private const string RainRootName    = "Weather System";
        private const string OvercastProfile = "Assets/Settings/LastWatch/Reserve-Overcast.asset";

        [MenuItem("Tools/The Last Watch/P3 — Weather Setup")]
        public static void Apply()
        {
            var root = CreateRainSystem();
            CreateOvercastVolume(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[P3] Weather System создан. " +
                "Добавь ReserveWeather на GameManager, привяжи rainParticles и weatherVolume.");
        }

        private static GameObject CreateRainSystem()
        {
            var existing = GameObject.Find(RainRootName);
            if (existing != null) { Debug.Log("[P3] Rain system уже существует."); return existing; }

            var root = new GameObject(RainRootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Weather System");

            // Rain particle system: высоко над сценой, частицы летят вниз.
            var rainGO = new GameObject("Rain Particles");
            rainGO.transform.SetParent(root.transform);
            rainGO.transform.localPosition = new Vector3(0, 60, 0);

            var ps = rainGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime      = 2.5f;
            main.startSpeed         = new ParticleSystem.MinMaxCurve(22f, 30f);
            main.startSize          = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor         = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.85f, 0.95f, 0.55f));
            main.gravityModifier    = 1f;
            main.maxParticles       = 8000;
            main.simulationSpace    = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled       = false; // ReserveWeather включает при дожде
            emission.rateOverTime  = 0;

            var shape = ps.shape;
            shape.enabled     = true;
            shape.shapeType   = ParticleSystemShapeType.Box;
            shape.scale       = new Vector3(220f, 1f, 220f);

            // Rotate streaks to look like falling rain.
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale   = 1.6f;
            renderer.material      = new Material(Shader.Find("Particles/Standard Unlit"))
            {
                color = new Color(0.75f, 0.85f, 0.95f, 0.5f)
            };

            // Follow the main camera at runtime (component from runtime assembly).
            rainGO.AddComponent<FollowMainCamera>();

            EditorUtility.SetDirty(root);
            return root;
        }

        private static void CreateOvercastVolume(GameObject root)
        {
            var volGO = new GameObject("Overcast Volume");
            volGO.transform.SetParent(root.transform);

            var vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 5;
            vol.weight   = 0f;

            // Create or load overcast profile.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(OvercastProfile);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, OvercastProfile);
            }

            // Overcast: desaturated, slightly darker, grey tint.
            var ca = profile.TryGet<ColorAdjustments>(out var c) ? c : profile.Add<ColorAdjustments>();
            ca.active = true;
            ca.postExposure.overrideState = true;
            ca.postExposure.value = -0.22f;
            ca.saturation.overrideState = true;
            ca.saturation.value = -18f;
            ca.colorFilter.overrideState = true;
            ca.colorFilter.value = new Color(0.88f, 0.90f, 0.95f);

            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(volGO);
        }
    }

}
