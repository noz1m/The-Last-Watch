using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public sealed class ReserveDayNight : MonoBehaviour
    {
        [SerializeField] private Material nightSky;
        [SerializeField] private Renderer[] sunshafts;
        [SerializeField] private Renderer[] lakes;
        [SerializeField] private Renderer[] rivers;
        [SerializeField] private Material nightLake;
        [SerializeField] private Material nightRiver;
        [SerializeField] private Renderer northDockLake;
        [SerializeField] private Material northDockNightWater;

        private Light keyLight;
        private Material daySky;
        private Material[] dayLakes;
        private Material[] dayRivers;
        private Quaternion dayLightRotation;
        private Color dayLightColor;
        private float dayLightIntensity;
        private Color dayFogColor;
        private float dayFogDensity;
        private FogMode dayFogMode;
        private AmbientMode dayAmbientMode;
        private Color dayAmbientFlat;
        private Color dayAmbientSky;
        private Color dayAmbientEquator;
        private Color dayAmbientGround;
        private float dayShadowStrength;
        private float dayReflectionIntensity;

        public bool IsNight { get; private set; }

        public void SetNight(bool night)
        {
            if (night == IsNight || gameObject.scene != SceneManager.GetActiveScene()) return;
            if (night)
            {
                CaptureDay();
                RenderSettings.skybox = nightSky;
                RenderSettings.fogColor = new Color(.10f, .136f, .174f);
                RenderSettings.fogDensity = .00165f;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                // Keep sky fill and ground bounce separate so shaded shapes retain direction.
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.33f, .38f, .47f);
                RenderSettings.ambientEquatorColor = new Color(.24f, .28f, .34f);
                RenderSettings.ambientGroundColor = new Color(.16f, .17f, .20f);
                keyLight.transform.rotation = Quaternion.Euler(25f, -142f, 0f);
                keyLight.color = new Color32(191, 208, 237, 255);
                keyLight.intensity = .28f;
                keyLight.shadowStrength = .65f;
                RenderSettings.reflectionIntensity = dayReflectionIntensity * .26f;
                foreach (var lake in lakes)
                    lake.sharedMaterial = lake == northDockLake && northDockNightWater ? northDockNightWater : nightLake;
                foreach (var river in rivers) river.sharedMaterial = nightRiver;
            }
            else
            {
                RenderSettings.skybox = daySky;
                RenderSettings.fogColor = dayFogColor;
                RenderSettings.fogDensity = dayFogDensity;
                RenderSettings.fogMode = dayFogMode;
                RenderSettings.ambientMode = dayAmbientMode;
                if (dayAmbientMode == AmbientMode.Flat) RenderSettings.ambientLight = dayAmbientFlat;
                RenderSettings.ambientSkyColor = dayAmbientSky;
                RenderSettings.ambientEquatorColor = dayAmbientEquator;
                RenderSettings.ambientGroundColor = dayAmbientGround;
                keyLight.transform.rotation = dayLightRotation;
                keyLight.color = dayLightColor;
                keyLight.intensity = dayLightIntensity;
                keyLight.shadowStrength = dayShadowStrength;
                RenderSettings.reflectionIntensity = dayReflectionIntensity;
                RestoreMaterials(lakes, dayLakes);
                RestoreMaterials(rivers, dayRivers);
            }

            foreach (var shaft in sunshafts) shaft.enabled = !night;
            IsNight = night;
        }

        private void CaptureDay()
        {
            keyLight = GetComponent<Light>();
            daySky = RenderSettings.skybox;
            dayFogColor = RenderSettings.fogColor;
            dayFogDensity = RenderSettings.fogDensity;
            dayFogMode = RenderSettings.fogMode;
            dayAmbientMode = RenderSettings.ambientMode;
            dayAmbientFlat = RenderSettings.ambientLight;
            dayAmbientSky = RenderSettings.ambientSkyColor;
            dayAmbientEquator = RenderSettings.ambientEquatorColor;
            dayAmbientGround = RenderSettings.ambientGroundColor;
            dayLightRotation = keyLight.transform.rotation;
            dayLightColor = keyLight.color;
            dayLightIntensity = keyLight.intensity;
            dayShadowStrength = keyLight.shadowStrength;
            dayReflectionIntensity = RenderSettings.reflectionIntensity;
            dayLakes = CaptureMaterials(lakes, dayLakes);
            dayRivers = CaptureMaterials(rivers, dayRivers);
        }

        private static Material[] CaptureMaterials(Renderer[] renderers, Material[] materials)
        {
            materials ??= new Material[renderers.Length];
            for (var index = 0; index < renderers.Length; index++) materials[index] = renderers[index].sharedMaterial;
            return materials;
        }

        private static void RestoreMaterials(Renderer[] renderers, Material[] materials)
        {
            for (var index = 0; index < renderers.Length; index++) renderers[index].sharedMaterial = materials[index];
        }
    }
}
