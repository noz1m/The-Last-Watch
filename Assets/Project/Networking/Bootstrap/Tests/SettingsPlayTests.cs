using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    /// <summary>Settings window (UI task 3): tabs, quality presets, and the how-to-play entry point.</summary>
    public sealed class SettingsPlayTests
    {
        [UnityTest]
        public IEnumerator TabsAndQualityPreset_ShowOnePageAndPersistScale()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            const string scalePref = "ReserveRenderScale";
            var hadScale = PlayerPrefs.HasKey(scalePref);
            var savedScale = PlayerPrefs.GetInt(scalePref, 100);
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
            bool Visible(string key) => InScene<Text>()
                .Any(t => t.SourceText() == "⟦" + key + "⟧" && t.gameObject.activeInHierarchy);
            // "Close" also exists in the co-op dialog: take the one inside the settings window.
            void CloseSettings() => InScene<Button>().First(b => b.GetComponentInParent<Image>(true) != null &&
                b.transform.parent.name == "Settings window" &&
                b.GetComponentInChildren<Text>(true).SourceText() == "⟦operationsConsole.close⟧").onClick.Invoke();
            Color Border(Button b) => b.transform.Find("Border").GetComponent<Image>().color;
            try
            {
                yield return null;
                // Arrange: open settings from the main menu.
                Find("operationsConsole.settings").onClick.Invoke();
                yield return null;

                // Assert: the first tab is selected and only its page is shown.
                Assert.AreEqual(OperationsUi.Accent, Border(Find("settings.tab_game")));
                Assert.IsTrue(Visible("settings.language"));
                Assert.IsFalse(Visible("settings.master_volume"));

                // Act: graphics tab, then the "Medium" preset.
                Find("settings.tab_graphics").onClick.Invoke();
                yield return null;
                Assert.IsFalse(Visible("settings.language"));
                var medium = Find("settings.medium");
                medium.onClick.Invoke();
                yield return null;
                var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
                Assert.AreEqual(.85f, pipeline.renderScale, .001f);
                Assert.AreEqual(85, PlayerPrefs.GetInt(scalePref));
                Assert.AreEqual(OperationsUi.Accent, Border(medium));
                Assert.AreNotEqual(OperationsUi.Accent, Border(Find("settings.high")));

                // Act: close, then "How to play" opens the same window on the controls tab.
                CloseSettings();
                yield return null;
                Assert.IsFalse(Visible("settings.tab_game"));
                Find("operationsConsole.guide").onClick.Invoke();
                yield return null;
                Assert.AreEqual(OperationsUi.Accent, Border(Find("settings.tab_controls")));
                Assert.IsTrue(Visible("controls.desk"));
                CloseSettings();
            }
            finally
            {
                if (hadScale) PlayerPrefs.SetInt(scalePref, savedScale);
                else PlayerPrefs.DeleteKey(scalePref);
                PlayerPrefs.Save();
                if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)
                    asset.renderScale = (hadScale ? savedScale : 100) / 100f;
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
