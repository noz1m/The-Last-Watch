using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class WatchTerminalTests
    {
        [UnityTest]
        public IEnumerator MixerBindingsAndFlightSurvivePause()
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
            var mouse = InputSystem.AddDevice<Mouse>();
            string[] prefs = { "Watch.Key.Console", "ReserveTerminal", "ReserveAmbientVolumeMuted" };
            var previousPrefs = prefs.ToDictionary(p => p, p => PlayerPrefs.GetInt(p, -99));
            var previousVolume = PlayerPrefs.GetFloat("ReserveAmbientVolume", -1);
            try
            {
                yield return null;
                var audio = InScene<WatchAudio>().Single();
                var mixer = Resources.Load<UnityEngine.Audio.AudioMixer>("Watch");
                foreach (var name in WatchAudio.Names) Assert.IsTrue(mixer.GetFloat(name, out _), name);
                audio.Set((int)Bus.Ambient, .5f, false);
                yield return new WaitForSecondsRealtime(.3f);
                Assert.IsTrue(mixer.GetFloat("Ambient", out float db));
                Assert.AreEqual(-6.02f, db, .1f);
                ByCaption("⟦operationsConsole.settings⟧").onClick.Invoke();
                ByCaption("⟦settings.tab_sound⟧").onClick.Invoke();
                var sliders = InScene<Slider>().Where(s => s.gameObject.activeInHierarchy && s.name == "Volume").ToArray();
                Assert.AreEqual(5, sliders.Length);
                Assert.IsTrue(sliders.All(s => s.GetComponent<Image>().raycastTarget));
                sliders[2].value = .25f;
                var track = (RectTransform)sliders[2].transform.Find("Track");
                Assert.AreEqual(.25f, ((RectTransform)track.Find("Fill")).rect.width / track.rect.width, .01f);
                ByCaption("⟦settings.tab_controls⟧").onClick.Invoke();
                ByCaption("⟦controls.tools⟧").onClick.Invoke();
                var terminal = InScene<WatchTerminal>().Single();
                var ui = InScene<OperationsConsole>().Single();
                var key = ByCaption(WatchKeys.Label(Bind.Console));
                key.onClick.Invoke();
                yield return Press(Key.Escape);
                Assert.IsFalse(ui.Capturing);
                key.onClick.Invoke();
                yield return Press(Key.W);
                Assert.IsTrue(ui.Capturing);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Middle));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                WatchKeys.Load();
                Assert.AreEqual("Mouse 3", WatchKeys.Label(Bind.Console));
                key.onClick.Invoke();
                yield return Press(Key.F6);
                Assert.AreEqual("F6", WatchKeys.Label(Bind.Console));
                yield return Press(Key.Escape);
                ByCaption("⟦lobby.start_shift⟧").onClick.Invoke();
                yield return null;
                var actor = InScene<TowerPlayerController>().Single();
                var motor = actor.GetComponent<CharacterController>();
                yield return Press(Key.F6);
                Assert.IsTrue(terminal.Open);
                terminal.Execute("noclip");
                Assert.IsFalse(actor.Flying);
                foreach (char c in "sv_") InputSystem.QueueTextEvent(keyboard, c);
                yield return null;
                yield return Press(Key.Tab);
                InputSystem.QueueTextEvent(keyboard, '1');
                yield return null;
                yield return Press(Key.Enter);
                terminal.Execute("sv_cheats 0");
                yield return Press(Key.UpArrow);
                yield return Press(Key.Enter);
                terminal.Execute("noclip");
                Assert.IsTrue(actor.Flying);
                Assert.IsFalse(motor.enabled);
                var before = actor.transform.position;
                yield return Press(Key.W);
                Assert.AreEqual(before, actor.transform.position);
                yield return Press(Key.Escape);
                Assert.IsFalse(terminal.Open);
                yield return Press(Key.Space);
                Assert.Greater(actor.transform.position.y, before.y);
                yield return Press(Key.Escape);
                Assert.AreEqual(0, Time.timeScale);
                audio.Set((int)Bus.Ambient, .5f, true);
                yield return new WaitForSecondsRealtime(.3f);
                Assert.IsTrue(mixer.GetFloat("Ambient", out db));
                Assert.AreEqual(-80, db, .1f);
                yield return Press(Key.F6);
                Assert.IsTrue(terminal.Open);
                terminal.Execute("sv_cheats 0");
                Assert.IsTrue(motor.enabled);
                Assert.IsFalse(actor.Flying);
                yield return Press(Key.F6);
                Assert.AreEqual(0, Time.timeScale);
                yield return Press(Key.Escape);
                Assert.AreEqual(1, Time.timeScale);
            }
            finally
            {
                foreach (var pair in previousPrefs)
                    if (pair.Value == -99) PlayerPrefs.DeleteKey(pair.Key);
                    else PlayerPrefs.SetInt(pair.Key, pair.Value);
                if (previousVolume < 0) PlayerPrefs.DeleteKey("ReserveAmbientVolume");
                else PlayerPrefs.SetFloat("ReserveAmbientVolume", previousVolume);
                WatchKeys.Load();
                PlayerPrefs.Save();
                InputSystem.RemoveDevice(mouse);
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
