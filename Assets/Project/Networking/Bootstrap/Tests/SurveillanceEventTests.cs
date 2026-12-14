#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class SurveillanceEventTests
    {
        private const string Folder = "test-results/Surveillance";
        private static bool Recording => System.Environment.GetEnvironmentVariable("RESERVE_CCTV_REVIEW") == "1";

        [UnityTest, Timeout(120000)]
        public IEnumerator PublishedIncidentsInActualRecorder()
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
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var desk = Object.FindAnyObjectByType<OperationsConsole>();
                var light = Object.FindAnyObjectByType<ReserveDayNight>();
                var seeder = Object.FindAnyObjectByType<PrototypeScenarioSeeder>();
                if (seeder) seeder.enabled = false;
                var waves = Object.FindAnyObjectByType<IncidentWaveController>();
                if (waves) waves.StopAllCoroutines();
                desk.CaptureStartShift();
                yield return new WaitForSecondsRealtime(.5f);
                var monitor = desk.CaptureSecurityScreen();
                monitor.PreviewChannel(2);
                light.SetNight(false);
                yield return new WaitForSecondsRealtime(.6f);
                Assert.IsTrue(monitor.IsOpen);
                var image = GameObject.Find("CCTV-Image").GetComponent<RawImage>();
                var label = GameObject.Find("CCTV-Caption").GetComponent<Text>();
                var camera = GameObject.Find("Reserve-CCTV-Camera").GetComponent<Camera>();
                Assert.AreEqual(1280, image.texture.width);
                monitor.ResetFrameCost();
                foreach (int index in new[] { 2, 7, 8 })
                {
                    monitor.PreviewChannel(index);
                    yield return new WaitForSecondsRealtime(.45f);
                    Capture(image,"calm-" + (index+1));
                }
                monitor.PreviewChannel(2);
                root.IncidentService.ReportFromTower(TowerId.North,"east",ReserveSectors.EastCampground,IncidentType.Fire,true);
                yield return new WaitForSecondsRealtime(.5f);
                StringAssert.DoesNotContain("ПОЖАР",label.text);
                Assert.IsNull(GameObject.Find("CCTV incident focus"));
                root.IncidentService.Publish(TowerId.South,"east");
                root.IncidentService.ReportFromTower(TowerId.South,"lake",ReserveSectors.ForestLake,IncidentType.EquipmentFailure);
                root.IncidentService.ReportFromTower(TowerId.South,"river",ReserveSectors.RiverValley,IncidentType.LostTourist);
                yield return new WaitForSecondsRealtime(1);
                Assert.AreEqual(2,monitor.ActiveChannel);
                StringAssert.Contains("ПОЖАР",label.text);
                var toggle = GameObject.Find("CCTV incident focus").GetComponent<Button>();
                toggle.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.8f);
                Assert.AreEqual("К событию",toggle.GetComponentInChildren<Text>().text);
                toggle.onClick.Invoke();
                root.IncidentService.AssignUnit(TowerId.North,"east","north-fire-01");
                root.IncidentService.AssignUnit(TowerId.South,"lake","south-maintenance-01");
                root.IncidentService.AssignUnit(TowerId.South,"river","south-search-01");
                light.SetNight(true);
                yield return new WaitForSeconds(10.6f);
                foreach (var item in new[] { (2,"east","ПОЖАР"), (7,"lake","УТЕЧКА"), (8,"river","ПОИСК") })
                {
                    monitor.PreviewChannel(item.Item1);
                    yield return new WaitForSecondsRealtime(.55f);
                    StringAssert.Contains(item.Item3,label.text);
                    Assert.IsTrue(root.Teams.Busy(item.Item2));
                    Capture(image,item.Item2);
                    if (item.Item1 == 2)
                    {
                        if (Recording) yield return CaptureScreen();
                        light.SetNight(false);
                    }
                }
                foreach (var site in SecurityDashboard.Sectors)
                {
                    int index = SurveillanceMonitor.ChannelForSector(site.Id);
                    if (index == 2 || index == 7 || index == 8) continue;
                    var call = new Incident("review-" + index, site.Id, IncidentType.Fire);
                    root.Incidents.Report(call);
                    Assert.IsTrue(IncidentEffects.TryLocate(call, out var point));
                    monitor.PreviewChannel(index);
                    yield return new WaitForSecondsRealtime(1.25f);
                    StringAssert.Contains("ПОЖАР",label.text);
                    Capture(image,"site-" + (index+1));
                    // Wait until the shared camera is drawing the selected feed, not a tile.
                    for (int i = 0; i < 30 && camera.targetTexture != image.texture; i++) yield return null;
                    Assert.AreSame(image.texture,camera.targetTexture);
                    var centre = camera.WorldToViewportPoint(point+Vector3.up*1.55f);
                    Assert.That(centre.z,Is.GreaterThan(0));
                    Assert.That(centre.x,Is.InRange(.46f,.54f));
                    Assert.That(centre.y,Is.InRange(.46f,.54f));
                }
                // Two calls in the same sector must be inspectable without losing the wide shot.
                monitor.PreviewChannel(3);
                root.Incidents.Report(new Incident("gate-steam", ReserveSectors.WestAccessRoad, IncidentType.EquipmentFailure));
                yield return new WaitForSecondsRealtime(.4f);
                StringAssert.Contains("ПОЖАР +1",label.text);
                toggle.onClick.Invoke();
                StringAssert.Contains("УТЕЧКА +1",label.text);
                toggle.onClick.Invoke();
                Assert.AreEqual("К событию",toggle.GetComponentInChildren<Text>().text);
                monitor.PreviewChannel(9);
                yield return new WaitForSecondsRealtime(.4f);
                Assert.IsNull(GameObject.Find("CCTV incident focus"));
                monitor.ToggleDeskPower();
                Assert.IsNull(image.texture);
                monitor.ToggleDeskPower();
                monitor.PreviewChannel(2);
                float deadline = Time.realtimeSinceStartup+25;
                while (root.Incidents.GetIncident("east").Status != IncidentStatus.Resolved &&
                    Time.realtimeSinceStartup < deadline) yield return null;
                yield return new WaitForSecondsRealtime(.45f);
                Assert.AreEqual(IncidentStatus.Resolved,root.Incidents.GetIncident("east").Status);
                StringAssert.DoesNotContain("ПОЖАР",label.text);
                Assert.IsNull(GameObject.Find("CCTV incident focus"));
                if (Recording) File.WriteAllText(Path.Combine(Folder,"cost.txt"),monitor.FrameCostReport());
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        private static void Capture(RawImage image, string name)
        {
            if (!Recording) return;
            var target = (RenderTexture)image.texture;
            Assert.AreEqual("Selected CCTV HD",target.name);
            Save(target,name);
        }

        private static IEnumerator CaptureScreen()
        {
            var camera = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera;
            var target = RenderTexture.GetTemporary(1440,900,24);
            var before = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                yield return new WaitForSecondsRealtime(.3f);
                camera.Render();
                Save(target,"monitor");
            }
            finally
            {
                camera.targetTexture = before;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Save(RenderTexture target, string name)
        {
            Directory.CreateDirectory(Folder);
            var before = RenderTexture.active;
            var pixels = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                File.WriteAllBytes(Path.Combine(Folder,name+".png"),pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = before;
                Object.Destroy(pixels);
            }
        }
    }
}
#endif
