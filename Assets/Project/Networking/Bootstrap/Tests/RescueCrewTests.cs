#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class RescueCrewTests
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator DispatchWorkAndReturnAtEastCamp()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            var previous = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            SceneManager.SetActiveScene(scene);
            float scale = Time.timeScale;
            AsyncOperation unload;
            try
            {
                yield return null;
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var effects = root.GetComponent<IncidentEffects>();
                var waves = Object.FindAnyObjectByType<IncidentWaveController>();
                if (waves) waves.StopAllCoroutines();
                var seeder = Object.FindAnyObjectByType<PrototypeScenarioSeeder>();
                if (seeder) seeder.enabled = false;
                root.SessionService.Start();
                Object.FindAnyObjectByType<ReserveDayNight>().SetNight(false);
                foreach (string drill in new[] { "FireDrill", "RepairDrill", "MedicalDrill" })
                {
                    root.Teams.SendMessage(drill);
                    var call = root.Incidents.Incidents.Single(c => c.Id.StartsWith("drill-") && c.Status == IncidentStatus.Assigned);
                    var unit = root.Patrols.Get(call.AssignedUnitId);
                    Assert.IsTrue(IncidentEffects.TryLocate(call, out var point));
                    Time.timeScale = 3;
                    yield return new WaitForSeconds(2);
                    Assert.IsTrue(root.Teams.Busy(call.Id));
                    Assert.IsFalse(unit.HasArrived);
                    if (call.Type != IncidentType.LostTourist)
                    {
                        Assert.IsTrue(effects.TryGetHazard(call.Id, out _, out float initial));
                        Assert.AreEqual(1, initial);
                    }
                    bool worked = false, returned = false;
                    float timeout = Time.realtimeSinceStartup + 48;
                    while (call.Status != IncidentStatus.Resolved && Time.realtimeSinceStartup < timeout)
                    {
                        string status = LocalizationManager.Resolve(root.Teams.Status(call.Id));
                        if (!worked && status != null && status.StartsWith("Работа") && status != "Работа 0%")
                        {
                            worked = true;
                            Assert.IsTrue(unit.HasArrived);
                            if (call.Type != IncidentType.LostTourist)
                            {
                                Assert.IsTrue(effects.TryGetHazard(call.Id, out _, out float current));
                                Assert.That(current, Is.InRange(.001f,.999f));
                            }
                            if (System.Environment.GetEnvironmentVariable("RESERVE_CAPTURE_CREWS") == "1")
                            {
                                Time.timeScale = 1;
                                if (drill != "FireDrill") Object.FindAnyObjectByType<ReserveDayNight>().SetNight(false);
                                yield return IncidentEffectsTests.Capture(point, drill, true);
                                Time.timeScale = 3;
                            }
                        }
                        if (status == "Возвращаются")
                        {
                            returned = true;
                            Assert.AreEqual(PatrolUnitStatus.Dispatched, unit.Status);
                            if (call.Type != IncidentType.LostTourist)
                            {
                                Assert.IsTrue(effects.TryGetHazard(call.Id, out _, out float left));
                                Assert.AreEqual(0, left);
                                Assert.IsTrue(effects.Cleared(call));
                            }
                        }
                        yield return null;
                    }
                    Assert.IsTrue(worked && returned, drill + " " + root.Teams.Status(call.Id));
                    Assert.AreEqual(IncidentStatus.Resolved, call.Status);
                    Assert.IsFalse(call.WasEscalated);
                    Assert.AreEqual(PatrolUnitStatus.Available, unit.Status);
                    Assert.IsFalse(root.Teams.Busy(call.Id));
                    yield return new WaitForSeconds(6);
                }
            }
            finally
            {
                Time.timeScale = scale;
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }
    }
}
#endif
