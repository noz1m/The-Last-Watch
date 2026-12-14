using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class LocalizationPlayTests
    {
        [UnityTest]
        public IEnumerator SettingsSwitchLiveAndSavePreference()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            const string pref = "Reserve.Language";
            var before = PlayerPrefs.GetString(pref);
            var language = LocalizationManager.Language ?? "en";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            Button Find(string key) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .First(b => b.GetComponentInChildren<Text>()?.SourceText() == "⟦" + key + "⟧");
            try
            {
                yield return null;
                var settings = Find("operationsConsole.settings");
                settings.onClick.Invoke();
                foreach (string code in new[] { "en", "ru", "en" })
                {
                    Find("language." + code).onClick.Invoke();
                    Assert.AreEqual(code, PlayerPrefs.GetString(pref));
                    Assert.AreEqual(code == "ru" ? "НАСТРОЙКИ" : "SETTINGS", settings.GetComponentInChildren<Text>().text);
                    Assert.AreEqual(code == "ru" ? "Вызовы (3)" : "Calls (3)",
                        LocalizationManager.Resolve("⟦situationPanelController.calls¦3⟧"));
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    foreach (var text in Find("language.ru").transform.parent.parent.GetComponentsInChildren<Text>())
                    {
                        Assert.False(text.text.Contains("⟦"), text.text);
                        Assert.GreaterOrEqual(text.cachedTextGenerator.characterCountVisible, text.text.Length, text.text);
                    }
                }
                Find("operationsConsole.close").onClick.Invoke();
                Find("operationsConsole.quick_play").onClick.Invoke();
                yield return null;
                Assert.That(Object.FindAnyObjectByType<GameCompositionRoot>().Session.State,
                    Is.EqualTo(Core.Domain.GameSessionState.Running));
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                Assert.True(player.TryUseDesk());
                yield return null;
                var surface = GameObject.Find("Desk operations screen").transform;
                var right = GameObject.Find("Desk surveillance controls").transform;
                var map = surface.Find("Left tactical display");
                var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
                Assert.IsTrue(map.gameObject.activeInHierarchy);
                Assert.IsFalse(monitor.IsOpen);
                Assert.IsNull(right.GetComponentInChildren<SecurityMapGraphic>(true));
                CompositionRootPlayModeTests.ClickDeskDisplay(false, stayOnMap: true);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.IsTrue(map.gameObject.activeInHierarchy);
                var graphic = map.GetComponentInChildren<SecurityMapGraphic>();
                var point = new Vector2(125.25f, 94.75f);
                var uv = graphic.ToUV(point);
                foreach (float zoom in new[] { 1f, 1.75f, 4f, 8f })
                {
                    graphic.SetZoom(zoom);
                    graphic.PanBy(-graphic.Project(uv));
                    Assert.AreEqual(point, graphic.ReadPoint(graphic.Project(uv)));
                }
                graphic.ResetView();
                var center = RectTransformUtility.WorldToScreenPoint(graphic.canvas.worldCamera, graphic.transform.position);
                foreach (var zoom in new[] { 1f, 2f, 4f, 8f })
                {
                    graphic.SetZoom(zoom);
                    graphic.PanBy(new Vector2(120, 60));
                    var anchor = graphic.Extent * .505f;
                    var local = graphic.Project(graphic.ToUV(anchor));
                    var direction = graphic.rectTransform.TransformVector(local);
                    var cameraView = graphic.canvas.worldCamera;
                    var depth = cameraView.WorldToScreenPoint(graphic.transform.position).z;
                    Vector2 delta = cameraView.worldToCameraMatrix.MultiplyVector(direction);
                    var pixel = center + delta * (cameraView.pixelHeight / (2 * depth * Mathf.Tan(cameraView.fieldOfView * Mathf.Deg2Rad * .5f)));
                    Assert.IsTrue(graphic.Local(pixel, cameraView, out var recovered));
                    Assert.AreEqual(graphic.ReadPoint(local), graphic.ReadPoint(recovered));
                }
                graphic.ResetView();
                var controls = map.GetComponentsInChildren<Button>();
                Button ByCaption(string key) => controls.First(b => b.GetComponentInChildren<Text>()?.SourceText() == key);
                ByCaption("+").onClick.Invoke();
                Assert.Greater(graphic.Zoom, 1);
                graphic.PanBy(new Vector2(10, 10));
                Assert.AreNotEqual(Vector2.zero, graphic.Pan);
                ByCaption("⟦securityDashboard.reset⟧").onClick.Invoke();
                Assert.AreEqual(1, graphic.Zoom);
                Assert.AreEqual(Vector2.zero, graphic.Pan);
                var pins = Object.FindAnyObjectByType<OperationsConsole>().Annotations;
                var camera = graphic.canvas.worldCamera;
                var click = new PointerEventData(EventSystem.current)
                {
                    position = RectTransformUtility.WorldToScreenPoint(camera, graphic.transform.position),
                    pointerPressRaycast = new RaycastResult { module = graphic.canvas.GetComponent<GraphicRaycaster>() }
                };
                ExecuteEvents.Execute(graphic.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, pins.Items.Count);
                var first = pins.Items[0];
                Assert.Less(Vector2.Distance(first.Point, graphic.Extent * .5f), .02f);
                pins.SetVisible(first.Layer, false);
                Assert.False(pins.Visible(first.Layer));
                pins.SetVisible(first.Layer, true);
                Assert.IsTrue(ByCaption("⟦securityDashboard.delete_pin⟧").interactable);
                ByCaption("⟦securityDashboard.delete_pin⟧").onClick.Invoke();
                Assert.AreEqual(0, pins.Items.Count);
                ByCaption("⟦map.console⟧").onClick.Invoke();
                Assert.IsFalse(map.gameObject.activeSelf);
                yield return null;
                Find("operationsConsole.monitor_selection").onClick.Invoke();
                yield return null;
                CompositionRootPlayModeTests.ClickDeskDisplay(true);
                yield return null;
                Assert.IsTrue(monitor.IsOpen);
                Assert.IsTrue(map.gameObject.activeInHierarchy);
                var stations = Object.FindAnyObjectByType<DispatcherStations>();
                Assert.IsTrue(stations.TrySwitch(Core.Domain.TowerId.South));
                yield return new WaitForSecondsRealtime(.25f);
                Assert.IsFalse(monitor.IsOpen);
                Assert.IsTrue(map.gameObject.activeInHierarchy);
                // Tower B also contains an inactive prefab grid. Only the shared live grid is visible.
                var wall = GameObject.Find("Desk feeds").transform;
                Assert.AreSame(right.parent, wall.parent);
                Assert.Greater(wall.localPosition.x, 0);
                Assert.Less(surface.localPosition.x, 0);
                Assert.AreEqual(4, wall.GetComponentsInChildren<RawImage>()
                    .Count(image => image.enabled && image.texture is RenderTexture));
                CompositionRootPlayModeTests.ClickDeskDisplay(true);
                yield return null;
                Assert.IsTrue(monitor.IsOpen);
            }
            finally
            {
                LocalizationManager.SetLanguage(language);
                if (before == "") PlayerPrefs.DeleteKey(pref);
                else PlayerPrefs.SetString(pref, before);
                PlayerPrefs.Save();
                SceneManager.SetActiveScene(previous);
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
