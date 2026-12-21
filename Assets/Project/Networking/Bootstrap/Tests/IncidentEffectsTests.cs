#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class IncidentEffectsTests
    {
        [UnityTest]
        public IEnumerator FireSpreadsOffBeaconAndStopsAfterWork()
        {
            var beacon = new GameObject("sector-south");
            var host = new GameObject("Spread test");
            try
            {
                var root = host.AddComponent<GameCompositionRoot>();
                var fx = host.GetComponent<IncidentEffects>();
                root.Session.Start();
                var fire = new Incident("front", ReserveSectors.SouthernForest, IncidentType.Fire);
                root.Incidents.Report(fire);
                yield return new WaitForSeconds(.6f);
                Assert.IsTrue(fx.TryGetHazard("front", out var point, out _));
                Assert.Greater(Vector3.Distance(point, beacon.transform.position), 6);
                Assert.AreEqual(1, fx.BurningPoints(fire.SectorId));
                fire.Advance(System.TimeSpan.FromSeconds(31), System.TimeSpan.FromSeconds(30));
                yield return new WaitForSeconds(.6f);
                Assert.AreEqual(2, fx.BurningPoints(fire.SectorId));
                StringAssert.Contains("C2", SecurityDashboard.HeatReadout(new[] { fire }, _ => "C2", fx));
                StringAssert.Contains("×2", SecurityDashboard.HeatReadout(new[] { fire }, _ => "C2", fx));
                Assert.IsEmpty(beacon.GetComponentsInChildren<ParticleSystem>());
                Assert.AreEqual(6, host.GetComponentsInChildren<ParticleSystem>().Length);
                Assert.IsTrue(fx.ApplyWork("front", 1));
                fire.Advance(System.TimeSpan.FromSeconds(60), System.TimeSpan.FromSeconds(30));
                yield return new WaitForSeconds(2);
                Assert.AreEqual(0, fx.BurningPoints(fire.SectorId));
                StringAssert.DoesNotContain("C2", SecurityDashboard.HeatReadout(new[] { fire }, _ => "C2", fx));
                foreach (var ps in host.GetComponentsInChildren<ParticleSystem>())
                    Assert.Zero(ps.emission.rateOverTime.constant);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(beacon);
            }
        }

        [UnityTest]
        public IEnumerator FireAndSteamTrackIndependentWorkAndResolution()
        {
            var site = new GameObject("Camp_LakesideCamp");
            var host = new GameObject("Effects test");
            try
            {
                var root = host.AddComponent<GameCompositionRoot>();
                var fx = host.GetComponent<IncidentEffects>();
                root.Session.Start();
                var fire = new Incident("fire", ReserveSectors.EastCampground, IncidentType.Fire);
                var steam = new Incident("steam", ReserveSectors.EastCampground, IncidentType.EquipmentFailure);
                root.Incidents.Report(fire);
                root.Incidents.Report(steam);
                yield return new WaitForSeconds(.35f);
                Assert.AreEqual(4, host.GetComponentsInChildren<ParticleSystem>().Length);
                Assert.AreEqual(2, host.GetComponentsInChildren<AudioSource>().Length);
                Assert.IsTrue(fx.TryGetHazard("fire", out _, out float remaining));
                Assert.AreEqual(1, remaining);
                Assert.IsFalse(fx.ApplyWork("fire", float.NaN));
                Assert.IsFalse(fx.ApplyWork("fire", -.5f));
                Assert.IsTrue(fx.ApplyWork("fire", .25f));
                Assert.IsTrue(fx.TryGetHazard("fire", out _, out remaining));
                Assert.AreEqual(.75f, remaining);
                Assert.IsTrue(fx.TryGetHazard("steam", out _, out remaining));
                Assert.AreEqual(1, remaining);
                Assert.IsTrue(fx.ApplyWork("fire", 2));
                Assert.IsTrue(fx.TryGetHazard("fire", out _, out remaining));
                Assert.AreEqual(0, remaining);
                Assert.AreEqual(IncidentStatus.Reported, fire.Status);
                steam.Assign("crew");
                steam.Resolve();
                Assert.IsFalse(fx.TryGetHazard("steam", out _, out _));
                yield return new WaitForSeconds(.65f);
                foreach (var light in host.GetComponentsInChildren<Light>()) Assert.AreEqual(0, light.intensity);
                foreach (var layer in host.GetComponentsInChildren<ParticleSystem>())
                    Assert.AreEqual(0, layer.emission.rateOverTime.constant);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(site);
            }
        }

        [UnityTest]
        public IEnumerator EastCampPreviewInReserve()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            var previous = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            SceneManager.SetActiveScene(scene);
            AsyncOperation unload;
            try
            {
                yield return null;
                var fx = Object.FindAnyObjectByType<IncidentEffects>();
                Object.FindAnyObjectByType<ReserveDayNight>().SetNight(false);
                foreach (string kind in new[] { "Fire", "Steam" })
                {
                    fx.SendMessage("Preview" + kind);
                    yield return new WaitForSeconds(4);
                    Assert.IsTrue(fx.TryGetHazard("preview-local", out var point, out _));
                    var layer = fx.transform.Find(kind == "Fire" ? "Wildfire/Plume" : "Steam vent/Plume");
                    Assert.Greater(layer.GetComponent<ParticleSystem>().particleCount, 0);
                    Assert.IsTrue(layer.GetComponent<Renderer>().sharedMaterial.shader.isSupported);
                    if (System.Environment.GetEnvironmentVariable("RESERVE_CAPTURE_EFFECTS") == "1")
                        yield return Capture(point, kind);
                    fx.SendMessage("ClearPreview");
                    yield return new WaitForSeconds(8);
                    Assert.IsTrue(!layer);
                }
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        internal static IEnumerator Capture(Vector3 point, string kind, bool crew = false)
        {
            Object.FindAnyObjectByType<TowerPlayerController>().enabled = false;
            var camera = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera;
            camera.fieldOfView = 56;
            camera.transform.position = point + (crew ? new Vector3(-4, 3, -7) : new Vector3(-9, 4, -11));
            camera.transform.LookAt(point + Vector3.up * (crew ? 1.3f : 3));
            var target = RenderTexture.GetTemporary(960, 600, 24);
            var original = camera.targetTexture;
            var previous = RenderTexture.active;
            var pixels = new Texture2D(960, 600, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                yield return new WaitForSecondsRealtime(1.2f);
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,960,600),0,0);
                string folder = crew ? "test-results/RescueTeams" : "test-results/IncidentEffects";
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, kind + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = original;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
            }
        }
    }
}
#endif
