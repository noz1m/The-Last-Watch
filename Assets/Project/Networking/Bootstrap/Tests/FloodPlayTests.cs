#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class FloodPlayTests
    {
        [UnityTest]
        public IEnumerator PlayThroughAndRestore()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            var directory = Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"));
            yield return SceneManager.LoadSceneAsync(path,LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unloading = null;
            try
            {
                yield return null;
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var director = root.Flood;
                director.UseTestDirectory(directory);
                void Click(string name)
                {
                    var b = GameObject.Find(name)?.GetComponent<Button>();
                    Assert.IsTrue(b && b.interactable,name);
                    b.onClick.Invoke();
                }
                Click("СЮЖЕТ  ·  ВЫСОКАЯ ВОДА");
                yield return null;
                yield return null;
                Click("Принять");
                yield return null;
                Assert.AreEqual(GameSessionState.Running,root.Session.State);
                yield return null;
                Click("Принять");
                yield return null;
                Assert.AreEqual(1,director.Game.choice);
                yield return new WaitForSecondsRealtime(.3f);
                Assert.AreEqual(1,director.Game.issued, $"elapsed {director.Game.elapsed}, scale {Time.timeScale}");
                yield return null;
                Click("Карточка выезда 1");
                Click("Сменить пост");
                Click("Карточка выезда 1");
                var first = root.IncidentService.Incidents.Single();
                Assert.AreEqual(IncidentStatus.Assigned,first.Status);
                Assert.AreEqual("Сигнал с поста прерывается", director.Game.Detail(first));
                Assert.AreEqual(IncidentPriority.Normal, director.Game.TargetPriority(first));
                var radio = root.GetComponent<DispatcherRadio>();
                Assert.IsTrue(radio.SendCall(1));
                StringAssert.Contains("в пути 1",radio.LatestMessage);
                director.Save();
                var other = new GameObject("Restore test");
                try
                {
                    var copy = other.AddComponent<GameCompositionRoot>();
                    copy.Flood.UseTestDirectory(directory);
                    Assert.IsTrue(copy.Flood.Begin(true));
                    Assert.AreEqual(root.WorldSnapshots.Capture().Checksum,copy.WorldSnapshots.Capture().Checksum);
                    Assert.AreEqual(1,copy.Flood.Game.issued);
                }
                finally {Object.Destroy(other);}
                root.IncidentService.Advance(TimeSpan.FromSeconds(15),TimeSpan.FromSeconds(30));
                root.IncidentService.Resolve(first.Id);
                // Two simultaneous returns. Completing the second by ID must leave the first in place.
                var panel = Object.FindAnyObjectByType<SituationPanelController>();
                foreach (var number in new[]{"01","02"})
                {
                    root.IncidentService.ReportFromTower(TowerId.South,"extra-"+number,
                        ReserveSectors.SouthernForest,IncidentType.Fire);
                    root.IncidentService.AssignUnit(TowerId.South,"extra-"+number,"south-fire-"+number);
                }
                root.IncidentService.Advance(TimeSpan.FromSeconds(15),TimeSpan.FromSeconds(30));
                Assert.IsFalse(panel.ApplyRemoteAction(TowerId.North,CoopAction.CompletePatrol,"extra-02",null));
                Assert.IsTrue(panel.ApplyRemoteAction(TowerId.South,CoopAction.CompletePatrol,"extra-02",null));
                Assert.AreEqual(IncidentStatus.Assigned,root.Incidents.GetIncident("extra-01").Status);
                Assert.IsFalse(panel.ApplyRemoteAction(TowerId.South,CoopAction.CompletePatrol,"extra-02",null));
                Assert.IsTrue(panel.ApplyRemoteAction(TowerId.South,CoopAction.CompletePatrol,"extra-01",null));
                for (int i=1;i<252;i++)
                {
                    if (director.Game.Briefing) director.Choose(i%2+1);
                    director.Advance(48);
                    var call = root.IncidentService.Incidents.Single(x=>x.Status != IncidentStatus.Resolved);
                    if (i == 23)
                    {
                        Assert.IsTrue(director.Game.IsFollowUp(call));
                        Assert.IsFalse(call.IsPublished);
                        var restored = new GameObject("Morning checkpoint");
                        try
                        {
                            var copy = restored.AddComponent<GameCompositionRoot>();
                            copy.Flood.UseTestDirectory(directory);
                            Assert.IsTrue(copy.Flood.Begin(true));
                            Assert.AreEqual(director.Game.RadioMessage,copy.Flood.Game.RadioMessage);
                            Assert.IsTrue(copy.Flood.Game.IsFollowUp(copy.Incidents.GetIncident(call.Id)));
                            Assert.IsFalse(copy.Incidents.VisibleTo(TowerId.North).Any(c=>c.Id==call.Id));
                            copy.Flood.Replicate(JsonUtility.ToJson(director.Game));
                            Assert.AreEqual(director.Game.RadioMessage,copy.Flood.Game.RadioMessage);
                        }
                        finally { Object.Destroy(restored); }
                    }
                    root.IncidentService.Publish(TowerId.South,call.Id);
                    var unit = root.Patrols.Units.First(u=>u.Owner == TowerId.North && u.Type == PatrolSpecialization.RequiredFor(call.Type));
                    root.IncidentService.AssignUnit(TowerId.North,call.Id,unit.Id);
                    root.IncidentService.Advance(TimeSpan.FromSeconds(15),TimeSpan.FromSeconds(30));
                    root.IncidentService.Resolve(call.Id);
                    director.Advance(.01f);
                }
                Assert.IsTrue(director.Game.Finished);
                Assert.AreEqual(GameSessionState.Finished,root.Session.State);
                yield return null;
                Assert.IsTrue(GameObject.Find("Итоги смены").activeInHierarchy);
            }
            finally
            {
                unloading = SceneManager.UnloadSceneAsync(scene);
                if (Directory.Exists(directory)) Directory.Delete(directory,true);
            }
            yield return unloading;
        }
    }
}
#endif
