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
    /// <summary>Main menu flow (UI task 2): the chosen post is visible, switchable, and one button starts the shift.</summary>
    public sealed class LobbyPlayTests
    {
        [UnityTest]
        public IEnumerator SelectingPost_OutlinesItAndStartButtonRunsShift()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            // Search only this scene: a failed earlier test can leave its own copy of the scene loaded.
            T[] InScene<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            Button Find(string key) => InScene<Button>()
                .First(b => b.GetComponentInChildren<Text>(true)?.SourceText() == "⟦" + key + "⟧");
            Color Border(Button card) => card.transform.Find("Border").GetComponent<Image>().color;
            try
            {
                yield return null;
                // Arrange: solo play. A failed co-op test can leave a session behind, which locks the post choice.
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                var towerA = Find("lobby.tower_a");
                var towerB = Find("lobby.tower_b");
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                Assert.AreEqual(OperationsUi.Accent, Border(towerA), "selected post is outlined");
                Assert.AreNotEqual(OperationsUi.Accent, Border(towerB));
                Assert.IsTrue(towerA.interactable, "the selected post stays clickable, not greyed out");

                towerB.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.3f);
                Assert.AreEqual(TowerId.South, stations.ActiveTower);
                Assert.AreEqual(OperationsUi.Accent, Border(towerB));
                Assert.AreNotEqual(OperationsUi.Accent, Border(towerA));

                var start = Find("lobby.start_shift");
                Assert.IsTrue(start.interactable);
                start.onClick.Invoke();
                yield return null;
                Assert.That(InScene<GameCompositionRoot>().Single().Session.State,
                    Is.EqualTo(GameSessionState.Running));
                Assert.IsFalse(InScene<RectTransform>().Single(r => r.name == "Main menu").gameObject.activeInHierarchy,
                    "menu closes after start");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
