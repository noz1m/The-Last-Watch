using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    /// <summary>
    /// Monitor A1 (UI task 6): a call in the list under the map opens «Бригады» with that call selected; only the matching
    /// crew can be sent, every other card and the dispatch bar say why; with no free crew left the bar says so.
    /// </summary>
    public sealed class BrigadesPlayTests
    {
        [UnityTest]
        public IEnumerator CallRow_OpensBrigadesAndExplainsWhyCrewsCannotGo()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            T[] InScene<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            Button ByCaption(string key) => InScene<Button>()
                .First(b => b.gameObject.activeInHierarchy && b.GetComponentInChildren<Text>(true)?.SourceText() == key);
            try
            {
                yield return null;
                // Arrange: a solo shift in tower A, seated; tower B publishes two fire calls in the southern forest.
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                ByCaption("⟦lobby.start_shift⟧").onClick.Invoke();
                yield return null;
                Assert.IsTrue(InScene<TowerPlayerController>().Single().TryUseDesk());
                var root = InScene<GameCompositionRoot>().Single();
                foreach (var id in new[] { "ui6-fire-1", "ui6-fire-2", "ui6-fire-3" })
                {
                    root.IncidentService.ReportFromTower(TowerId.South, id, ReserveSectors.SouthernForest, IncidentType.Fire, asSignal: true);
                    root.IncidentService.Publish(TowerId.South, id, IncidentPriority.Critical);
                }
                yield return new WaitForSecondsRealtime(.6f);

                // Act: click the first call row in the list under the map.
                var row = InScene<Button>().First(b => b.name == "Call row 1" && b.gameObject.activeInHierarchy && b.interactable);
                var rowSector = row.transform.GetComponentsInChildren<Text>().First(t => t.text.Length > 0).SourceText();
                row.onClick.Invoke();
                yield return null;

                // Assert: «Бригады» shows that call; only the matching profile can go, the others say why.
                var page = InScene<RectTransform>().Single(r => r.name == LocalizationManager.HierarchyName("⟦operationsConsole.team_cards⟧"));
                Assert.IsTrue(page.gameObject.activeInHierarchy, "a call row opens the brigades page");
                var console = InScene<OperationsConsole>().Single();
                var selectedField = typeof(OperationsConsole).GetField("brigadeIncidentId", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(selectedField.GetValue(console), "the clicked call is selected");
                StringAssert.StartsWith(rowSector, page.Find("Selected call/Title").GetComponent<Text>().SourceText());

                // Select one of this test's fire calls through the queue on the right.
                var pendingCalls = typeof(OperationsConsole).GetMethod("PendingBrigadeCalls", BindingFlags.Instance | BindingFlags.NonPublic);
                bool SelectOwnFire()
                {
                    var pending = (Incident[])pendingCalls.Invoke(console, null);
                    var own = InScene<Button>().FirstOrDefault(b => b.name.StartsWith("Queue row") && b.gameObject.activeInHierarchy &&
                        Index(b) < pending.Length && pending[Index(b)].Id.StartsWith("ui6-fire"));
                    own?.onClick.Invoke();
                    return own != null;
                }
                Assert.IsTrue(SelectOwnFire(), "the queue lists this test's fire calls");
                yield return null;
                var fire = page.Find(LocalizationManager.HierarchyName("⟦operationsConsole.firefighters⟧"));
                var rangers = page.Find(LocalizationManager.HierarchyName("⟦operationsConsole.rangers⟧"));
                Button Send(Transform card) => card.Find(LocalizationManager.HierarchyName("⟦operationsConsole.dispatch_405⟧")).GetComponent<Button>();
                string Reason(Transform card) => card.Find("Reason").GetComponent<Text>().SourceText();
                string Message() => page.Find("Dispatch/Message").GetComponent<Text>().SourceText();
                Assert.IsTrue(Send(fire).interactable, "firefighters can go to a fire");
                Assert.AreEqual("⟦brigades.ready⟧", Reason(fire));
                Assert.IsFalse(Send(rangers).interactable, "rangers are the wrong profile for a fire");
                Assert.AreEqual("⟦brigades.other_profile⟧", Reason(rangers));
                StringAssert.StartsWith("⟦brigades.bar_ready¦", Message());

                // Act: send firefighters until none are free.
                for (var guard = 0; guard < 4 && Send(fire).interactable; guard++)
                {
                    var sent = (string)selectedField.GetValue(console);
                    Send(fire).onClick.Invoke();
                    yield return null;
                    Assert.AreEqual(IncidentStatus.Assigned, root.Incidents.GetIncident(sent).Status, "Отправить assigns the selected call");
                    if (!SelectOwnFire()) break;
                    yield return null;
                }

                // Assert: with every fire crew out the card and the bar both explain it.
                Assert.IsFalse(Send(fire).interactable);
                var remaining = root.Incidents.Incidents.Count(call => call.Id.StartsWith("ui6-fire") && call.IsAwaitingDispatch);
                Assert.That(remaining, Is.GreaterThan(0), "three fires, two fire crews: one call must still wait");
                Assert.AreEqual("⟦brigades.all_out⟧", Reason(fire));
                StringAssert.StartsWith("⟦brigades.bar_none_free¦", Message());
            }
            finally
            {
                Time.timeScale = 1;
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static int Index(Button queueRow) => int.Parse(queueRow.name.Substring("Queue row ".Length)) - 1;
    }
}
