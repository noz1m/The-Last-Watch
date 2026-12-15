using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    /// <summary>
    /// Terminal shell (UI task 5): sitting down opens the first monitor at once, Q switches monitors,
    /// Esc goes back one level and opens the menu only at a home screen, E stands up from anywhere.
    /// </summary>
    public sealed class TerminalShellPlayTests
    {
        [UnityTest]
        public IEnumerator SeatedKeys_SwitchMonitorsAndStepBackOneLevelPerEsc()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            var settings = InputSystem.settings;
            var backgroundBehavior = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editorInputBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            // Search only this scene: a failed earlier test can leave its own copy of the scene loaded.
            T[] InScene<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            bool Shown(string name) => InScene<RectTransform>().Any(r => r.name == name && r.gameObject.activeInHierarchy);
            Button ByCaption(string key) => InScene<Button>()
                .First(b => b.gameObject.activeInHierarchy && b.GetComponentInChildren<Text>(true)?.SourceText() == key);
            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            var home = "Desk operations";
            var cameras = LocalizationManager.HierarchyName("⟦operationsConsole.camera_controls⟧");
            try
            {
                yield return null;
                // Arrange: a solo shift in tower A, seated at the desk.
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                ByCaption("⟦lobby.start_shift⟧").onClick.Invoke();
                yield return null;
                var player = InScene<TowerPlayerController>().Single();
                Assert.IsTrue(player.TryUseDesk());
                yield return null;

                // Sitting down lands on the first monitor's home screen, with the key legend instead of a session bar.
                Assert.IsTrue(Shown(home), "first monitor opens without a choice step");
                Assert.IsTrue(Shown("Monitor keys"));
                Assert.IsFalse(Shown("Управление сеансом"), "the session bar is gone");

                // Q: the other monitor, then back.
                yield return Press(Key.Q);
                Assert.IsTrue(Shown(cameras), "Q opens the second monitor");
                Assert.IsFalse(Shown(home));
                yield return Press(Key.Q);
                Assert.IsTrue(Shown(home), "Q returns to the first monitor");

                // Esc steps back one level: an open page closes first, and only then the menu opens.
                var workspace = InScene<CanvasGroup>().Single(g => g.name == "Рабочее место диспетчера");
                ByCaption("⟦operationsConsole.expand_map⟧").onClick.Invoke();
                yield return null;
                Assert.IsTrue(workspace.blocksRaycasts, "the expanded map opens over the home screen");
                yield return Press(Key.Escape);
                Assert.IsFalse(workspace.blocksRaycasts, "Esc closes the page");
                Assert.IsTrue(Shown(home));
                Assert.AreNotEqual(0f, Time.timeScale, "the same Esc must not also pause");
                yield return Press(Key.Escape);
                Assert.AreEqual(0f, Time.timeScale, "Esc at the home screen opens the menu");
                yield return Press(Key.Escape);
                Assert.AreNotEqual(0f, Time.timeScale, "Esc closes the menu again");

                // E stands up from the desk.
                yield return Press(Key.E);
                Assert.IsTrue(player.IsWalking);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = backgroundBehavior;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorInputBehavior;
#endif
                Time.timeScale = 1;
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
