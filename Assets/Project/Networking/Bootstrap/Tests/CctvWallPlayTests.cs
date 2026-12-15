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
    /// Monitor A2 (UI task 7): an even wall of all channels; a tile opens one channel at exactly 16:9 with no bars and
    /// an on-screen camera label; Esc steps back to the wall first and only then opens the menu.
    /// </summary>
    public sealed class CctvWallPlayTests
    {
        [UnityTest]
        public IEnumerator Tile_OpensFullFrameChannelAndEscReturnsToWall()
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
            try
            {
                yield return null;
                // Arrange: a solo shift in tower A, seated, on the right monitor.
                var coop = InScene<ReserveCoopSession>().Single();
                if (coop.PlayingOnline || coop.HasConnectionAttempt) coop.Stop();
                yield return new WaitForSecondsRealtime(.3f);
                var stations = InScene<DispatcherStations>().Single();
                if (stations.ActiveTower != TowerId.North) Assert.IsTrue(stations.TrySwitch(TowerId.North));
                yield return new WaitForSecondsRealtime(.3f);
                ByCaption("⟦lobby.start_shift⟧").onClick.Invoke();
                yield return null;
                Assert.IsTrue(InScene<TowerPlayerController>().Single().TryUseDesk());
                yield return null;
                yield return Press(Key.Q);
                var monitor = InScene<SurveillanceMonitor>().Single();
                Assert.IsTrue(monitor.ShowsWall, "monitor A2 opens on the wall of all channels");
                var wall = InScene<RectTransform>().Single(r => r.name == "Camera wall" && r.gameObject.activeInHierarchy);
                var tiles = wall.GetComponentsInChildren<Button>().Where(b => b.name.StartsWith("Camera tile")).ToArray();
                Assert.AreEqual(monitor.ChannelCount, tiles.Length, "one tile per channel");
                Assert.That(tiles.Select(t => ((RectTransform)t.transform).rect.size).Distinct().Count(), Is.EqualTo(1), "every tile is the same size");

                // Act: open channel 03.
                tiles.Single(t => t.name == "Camera tile 03").onClick.Invoke();
                yield return new WaitForSecondsRealtime(.3f);

                // Assert: the picture fills an exact 16:9 frame, with the camera and sector on screen.
                Assert.IsFalse(monitor.ShowsWall);
                Assert.AreEqual(2, monitor.ActiveChannel);
                var image = InScene<RawImage>().Single(i => i.name == "CCTV-Image" && i.gameObject.activeInHierarchy);
                var frame = InScene<RectTransform>().Single(r => r.name == "Selected feed" && r.gameObject.activeInHierarchy);
                Assert.That(frame.rect.width / frame.rect.height, Is.EqualTo(16f / 9f).Within(.01f), "the frame is 16:9");
                Assert.That(image.rectTransform.rect.size, Is.EqualTo(frame.rect.size), "no pillarbox: the picture fills the frame");
                var caption = InScene<Text>().Single(t => t.name == "CCTV-Caption" && t.gameObject.activeInHierarchy);
                StringAssert.StartsWith("⟦surveillanceMonitor.osd_cam¦03⟧", caption.SourceText());
                Assert.IsTrue(InScene<Text>().Any(t => t.name == "Signal state" && t.gameObject.activeInHierarchy));

                // Esc: back to the wall without pausing; the next Esc opens the menu.
                yield return Press(Key.Escape);
                Assert.IsTrue(monitor.ShowsWall, "Esc returns to the wall");
                Assert.AreNotEqual(0f, Time.timeScale, "the same Esc must not also pause");
                yield return Press(Key.Escape);
                Assert.AreEqual(0f, Time.timeScale, "Esc at the wall opens the menu");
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
