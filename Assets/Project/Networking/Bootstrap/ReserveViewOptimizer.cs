using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Switches off local realtime lights whose range cannot touch any active view (player or CCTV).
    /// <para>
    /// Geometry is deliberately NOT toggled here. Unity already frustum-culls every renderer per camera
    /// (and URP culls shadow casters against the light and the view) on job threads every frame. Doing it a
    /// second time from script only added main-thread churn on fast turns, and switching shadow casting off
    /// for objects behind the camera removed shadows that fall into the frame. The forest, which is the heavy
    /// part of the scene, is culled and LOD-selected by <see cref="ReserveForestRenderer"/>.
    /// </para>
    /// Runs after the camera pose is final for the frame and before URP renders, so a 180-degree snap sees
    /// every light it needs on that same frame: no prediction and nothing to "load in".
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(490)]
    public sealed class ReserveViewOptimizer : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Camera securityCamera;
        /// <summary>Lights this far beyond their range around the eye stay on regardless of view direction.</summary>
        [SerializeField, Min(0f)] private float nearLightMargin = 14f;

        private static readonly ProfilerMarker OptimizeMarker = new("Reserve ViewOptimizer.LateUpdate");

        private struct LightEntry
        {
            public Light Light;
            public Bounds Reach;
            public float Range;
            public bool Active;
        }

        private readonly Plane[] primaryPlanes = new Plane[6];
        private readonly Plane[] securityPlanes = new Plane[6];
        private LightEntry[] localLights = Array.Empty<LightEntry>();
        private bool initialized;

        /// <summary>Kept for benchmark output compatibility; geometry is culled natively by Unity.</summary>
        public int TotalManagedRenderers => 0;
        /// <summary>Always 0: renderers are no longer toggled from script.</summary>
        public int CulledOffscreenRenderers => 0;
        /// <summary>Always 0: shadow casting is no longer toggled from script.</summary>
        public int CulledShadowCasters => 0;
        /// <summary>Local lights currently enabled.</summary>
        public int ActiveLocalLights { get; private set; }
        /// <summary>Local lights currently switched off because no view can see their range.</summary>
        public int CulledLocalLights { get; private set; }
        /// <summary>Main-thread cost of the last update in milliseconds.</summary>
        public double LastUpdateMs { get; private set; }

        private void OnEnable()
        {
            if (!initialized) BuildIndex();
        }

        private void OnDisable() => RestoreAll();

        private void BuildIndex()
        {
            ResolveCameras();
            var scene = gameObject.scene;
            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var lightList = new List<LightEntry>(allLights.Length);
            foreach (var light in allLights)
            {
                if (!light || !light.enabled || light.gameObject.scene != scene) continue;
                if (light.type is not (LightType.Point or LightType.Spot)) continue;
                if (IsDynamicHierarchy(light.transform)) continue;
                var range = Mathf.Max(1f, light.range);
                lightList.Add(new LightEntry
                {
                    Light = light,
                    Reach = new Bounds(light.transform.position, Vector3.one * (range * 2f)),
                    Range = range,
                    Active = true
                });
            }
            localLights = lightList.ToArray();
            initialized = true;
        }

        private void ResolveCameras()
        {
            if (!playerCamera)
            {
                var main = GameObject.Find("Prototype-Camera");
                playerCamera = main ? main.GetComponent<Camera>() : Camera.main;
            }
            if (!securityCamera)
            {
                var cctv = GameObject.Find("Reserve-CCTV-Camera");
                if (cctv) securityCamera = cctv.GetComponent<Camera>();
            }
        }

        private static bool IsDynamicHierarchy(Transform t) =>
            t.GetComponentInParent<ReserveWildlife>() || t.GetComponentInParent<TowerPlayerController>() ||
            t.GetComponentInParent<ReserveWeather>() || t.GetComponentInParent<ReserveDayNight>() ||
            t.GetComponentInParent<Animator>();

        private void LateUpdate()
        {
            if (!initialized || !playerCamera || !playerCamera.isActiveAndEnabled) return;
            using var marker = OptimizeMarker.Auto();
            var startTime = Time.realtimeSinceStartupAsDouble;

            var eye = playerCamera.transform.position;
            GeometryUtility.CalculateFrustumPlanes(playerCamera, primaryPlanes);
            var hasSecurity = securityCamera && securityCamera.isActiveAndEnabled;
            if (hasSecurity) GeometryUtility.CalculateFrustumPlanes(securityCamera, securityPlanes);

            int active = 0, culled = 0;
            for (var i = 0; i < localLights.Length; i++)
            {
                ref var entry = ref localLights[i];
                if (!entry.Light) continue;
                var near = entry.Range + nearLightMargin;
                var shouldEnable = (entry.Reach.center - eye).sqrMagnitude <= near * near ||
                                   GeometryUtility.TestPlanesAABB(primaryPlanes, entry.Reach) ||
                                   (hasSecurity && GeometryUtility.TestPlanesAABB(securityPlanes, entry.Reach));
                if (entry.Active != shouldEnable)
                {
                    entry.Active = shouldEnable;
                    entry.Light.enabled = shouldEnable;
                }
                if (shouldEnable) active++;
                else culled++;
            }

            ActiveLocalLights = active;
            CulledLocalLights = culled;
            LastUpdateMs = (Time.realtimeSinceStartupAsDouble - startTime) * 1000d;
        }

        private void RestoreAll()
        {
            for (var i = 0; i < localLights.Length; i++)
            {
                ref var entry = ref localLights[i];
                if (!entry.Light || entry.Active) continue;
                entry.Active = true;
                entry.Light.enabled = true;
            }
        }
    }
}
