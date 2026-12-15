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
    /// Regression: with two copies of the scene loaded (a reload, or a scene an earlier test left behind),
    /// "Start shift" must start the shift of its own scene, not of whichever copy a global search finds first.
    /// </summary>
    public sealed class SceneBindingPlayTests
    {
        [UnityTest]
        public IEnumerator StartShift_WithTwoSceneCopies_StartsItsOwnScene()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            var fresh = typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic);
            fresh.SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var first = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            fresh.SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var second = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(second);
            T[] In<T>(Scene scene) where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            try
            {
                yield return null;
                Assert.AreNotEqual(first.handle, second.handle, "two separate copies are loaded");
                foreach (var coop in In<ReserveCoopSession>(first).Concat(In<ReserveCoopSession>(second)))
                    if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);

                // Act: start the shift from the second copy's main menu.
                In<Button>(second).First(b => b.GetComponentInChildren<Text>(true)?.SourceText() == "⟦lobby.start_shift⟧")
                    .onClick.Invoke();
                yield return null;

                // Assert: only the second copy's shift runs.
                Assert.AreEqual(GameSessionState.Running, In<GameCompositionRoot>(second).Single().Session.State,
                    "the clicked scene starts its shift");
                Assert.AreEqual(GameSessionState.NotStarted, In<GameCompositionRoot>(first).Single().Session.State,
                    "the other copy is untouched");
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(second);
                SceneManager.UnloadSceneAsync(first);
            }
        }
    }
}
