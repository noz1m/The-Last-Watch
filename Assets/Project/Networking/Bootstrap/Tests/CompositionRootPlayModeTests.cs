using System.Linq;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TheLastWatch.Core.Application;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class CompositionRootPlayModeTests
    {
#if UNITY_EDITOR
        // The scene's parked vehicles have no motor. Exercise the real terrain and deck
        // colliders with a suspended 1.5 t test car, including the transitions at both ends.
        static void DriveAcross(Transform span, Vector3 start, Vector3 dir, float half)
        {
            var car = new GameObject("Bridge suspension test");
            var mode = Physics.simulationMode;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                car.transform.SetPositionAndRotation(start + Vector3.up * .55f, Quaternion.LookRotation(dir));
                var body = car.AddComponent<Rigidbody>();
                body.mass = 1500;
                var box = car.AddComponent<BoxCollider>();
                box.size = new Vector3(2, 1.3f, 4.5f);
                box.center = Vector3.up * .48f;
                body.centerOfMass = Vector3.zero;
                var wheels = new WheelCollider[4];
                for (int i = 0; i < wheels.Length; i++)
                {
                    var axle = new GameObject("Wheel").transform;
                    axle.SetParent(car.transform, false);
                    axle.localPosition = new Vector3(i % 2 == 0 ? -.85f : .85f, 0, i < 2 ? 1.4f : -1.4f);
                    var wheel = wheels[i] = axle.gameObject.AddComponent<WheelCollider>();
                    wheel.radius = .36f;
                    wheel.suspensionDistance = .32f;
                    wheel.mass = 25;
                }
                Physics.SyncTransforms();
                for (int i = 0; i < 600; i++)
                {
                    float lateral = Vector3.Dot(body.position - span.position, car.transform.right);
                    float heading = Vector3.SignedAngle(car.transform.forward, dir, Vector3.up);
                    wheels[0].steerAngle = wheels[1].steerAngle = Mathf.Clamp(heading - 4 * lateral, -10, 10);
                    foreach (var wheel in wheels)
                        wheel.motorTorque = i < 25 ? 0 : Mathf.Clamp((8 - body.linearVelocity.magnitude) * 140, 0, 480);
                    Physics.Simulate(.02f);
                    if (Vector3.Dot(body.position - span.position, dir) > half + 4)
                    {
                        Assert.IsTrue(wheels.Any(wheel => wheel.isGrounded), span.name);
                        return;
                    }
                }
                Assert.Fail(span.name + " test car stopped at " + body.position);
            }
            finally
            {
                Physics.simulationMode = mode;
                Object.DestroyImmediate(car);
            }
        }

        [UnityTest]
        public IEnumerator WalkReserveBridges()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload;
            try
            {
                yield return null;
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                player.BeginWalking();
                var terrain = Terrain.activeTerrain;
                int crossed = 0;
                foreach (Transform span in GameObject.Find("Bridges").transform)
                {
                    if (!span.name.StartsWith("Footbridge_") && !span.name.StartsWith("Bridge_")) continue;
                    float half = span.Find("Deck").localScale.z * .5f;
                    foreach (int sign in new[] { -1, 1 })
                    {
                        var dir = span.forward * sign;
                        var start = span.position - dir * (half + 6);
                        start.y = terrain.SampleHeight(start) + terrain.GetPosition().y + .1f;
                        player.Teleport(start, Quaternion.LookRotation(dir).eulerAngles.y, 0);
                        for (int i = 0; i < 1200; i++)
                        {
                            player.Move(Vector2.up, .02f);
                            if (Vector3.Dot(player.transform.position - span.position, dir) >= half + 5) break;
                            Assert.Greater(player.transform.position.y, span.position.y - 2, span.name);
                            Assert.Less(i, 1199, span.name + " blocked at " + player.transform.position);
                        }
                        player.Teleport(start - dir * 5, 0, 0);
                        DriveAcross(span, start, dir, half);
                        crossed++;
                    }
                }
                Assert.AreEqual(10, crossed);
            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator LakePostsCoverRelocatedClearingBehindForest()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload;
            try
            {
                yield return null;
                var terrain = Object.FindAnyObjectByType<Terrain>();
                var camp = GameObject.Find("Camp_ForestLakeCamp").transform;
                var tower = GameObject.Find("South watchtower").transform;
                var forest = terrain.GetComponent<ReserveForestRenderer>();
                var data = terrain.terrainData;
                var previous = new Vector3(236, 31, -464);
                float Distance(Vector3 point) => Vector3.ProjectOnPlane(point - tower.position, Vector3.up).magnitude;
                Assert.That(Distance(camp.position), Is.EqualTo(4 * Distance(previous)).Within(.01f));
                var rock = System.Array.FindIndex(data.treePrototypes, t => t.prefab.name == "Rock_Boulder");
                var stems = data.treeInstances.Where(t => t.prototypeIndex != rock)
                    .Select(t => terrain.GetPosition() + Vector3.Scale(t.position, data.size)).ToArray();
                Assert.AreEqual(stems.Length, forest.AdultTreeCount);
                Assert.Greater(stems.Count(p => Mathf.Abs(p.x - 236) < 45 && Mathf.Abs(p.z + 386) < 32), 70);
                for (int x = 190; x <= 286; x += 2)
                for (int z = -422; z <= -350; z += 2)
                    Assert.Less(terrain.SampleHeight(new Vector3(x, 0, z)), 36f);
                var habitat = Object.FindAnyObjectByType<ReserveWildlifeHabitat>();
                Assert.IsTrue(habitat.IsWalkable(camp.position));
                Assert.IsTrue(habitat.IsWalkable(new Vector3(236, 0, -386)));
                Assert.AreEqual(166, forest.Grove.Count);
                var recorder = new UnityEditor.SerializedObject(Object.FindAnyObjectByType<SurveillanceMonitor>());
                var channels = recorder.FindProperty("channels");
                var lenses = new System.Collections.Generic.List<(Transform mount, float tangent)>();
                for (int i = 0; i < channels.arraySize; i++)
                {
                    var ch = channels.GetArrayElementAtIndex(i);
                    if (ch.FindPropertyRelative("zoneId").stringValue != ReserveSectors.ForestLake) continue;
                    var mount = (Transform)ch.FindPropertyRelative("mount").objectReferenceValue;
                    float angle = ch.FindPropertyRelative("fieldOfView").floatValue;
                    lenses.Add((mount, Mathf.Tan(angle * Mathf.Deg2Rad * .5f)));
                }
                Assert.AreEqual(4, lenses.Count);
                // Include the perimeter beyond the 78.56 m wide tent and parking area.
                var footprint = new Bounds(camp.position, new Vector3(84, 0, 50));
                var playerView = GameObject.Find("Prototype-Camera").GetComponent<Camera>();
                var feed = (Camera)recorder.FindProperty("feedCamera").objectReferenceValue;
                var layer = LayerMask.NameToLayer("LakeCCTV");
                Assert.GreaterOrEqual(layer, 0);
                Assert.NotZero(playerView.cullingMask & (1 << layer));
                Assert.AreNotEqual(0, feed.cullingMask & (1 << layer));
                foreach (var part in camp.GetComponentsInChildren<Renderer>(true))
                    Assert.AreEqual(layer, part.gameObject.layer, part.name);
                foreach (var lens in lenses)
                {
                    Assert.AreEqual(layer, lens.mount.gameObject.layer);
                    Assert.Less(Vector3.Distance(camp.position, lens.mount.position), 50);
                }
                for (float x = footprint.min.x; x <= footprint.max.x; x += .5f)
                for (float z = footprint.min.z; z <= footprint.max.z; z += .5f)
                {
                    var point = new Vector3(x, 0, z);
                    point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                    bool covered = false;
                    foreach (var lens in lenses)
                    {
                        var local = lens.mount.InverseTransformPoint(point);
                        float limit = local.z * lens.tangent;
                        if (Mathf.Abs(local.x) > limit * 16 / 9 || Mathf.Abs(local.y) > limit) continue;
                        var person = point + Vector3.up * 1.7f;
                        if (Physics.Linecast(person, lens.mount.position,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        covered = true;
                        break;
                    }
                    if (!covered) Assert.Fail($"No view of {point}");
                }
            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }
#endif

        /// <summary>
        /// Puts the seated player on one monitor's home screen, as Q does (UI task 5: sitting down opens the
        /// first monitor directly, there is no "choose a monitor" step). <paramref name="stayOnMap"/> opens the
        /// tactical map on the first monitor instead of its home screen.
        /// </summary>
        internal static void FocusDeskMonitor(bool secondary, bool stayOnMap = false)
        {
            var console = Object.FindAnyObjectByType<OperationsConsole>();
            typeof(OperationsConsole).GetMethod("FocusMonitor", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(console, new object[] { secondary, stayOnMap });
            if (secondary || !stayOnMap) return;
            var map = GameObject.Find("Desk operations screen").transform.Find("Left tactical display");
            Assert.IsTrue(map.gameObject.activeInHierarchy);
        }

        /// <summary>Opens the pause menu the way Esc does at a monitor's home screen.</summary>
        internal static void OpenPause() =>
            typeof(OperationsConsole).GetMethod("TogglePause", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Object.FindAnyObjectByType<OperationsConsole>(), null);

        [UnityTest]
        public IEnumerator ReserveBlendsAmbientLayersAndTogglesFogWithM()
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
            var updateMode = settings.updateMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
#if UNITY_EDITOR
            var editorInputBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            AsyncOperation unload;
            try
            {
                yield return null;
                var weather = Object.FindAnyObjectByType<ReserveWeather>();
                var lighting = Object.FindAnyObjectByType<ReserveDayNight>();
                var ambience = weather.GetComponent<ReserveAmbience>();
                var fog = weather.GetComponent<ReserveFog>();
                var camera = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera;
                var clearDistance = camera.farClipPlane;
                typeof(ReserveFog).GetField("transitionSeconds", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(fog, .6f);
                typeof(ReserveAmbience).GetField("fadeSeconds", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(ambience, .6f);

                GameObject.Find("Начать смену").GetComponent<Button>().onClick.Invoke();
                Assert.That(Object.FindAnyObjectByType<GameCompositionRoot>().Session.State, Is.EqualTo(GameSessionState.Running));
                lighting.SetNight(false);
                var daylightFill = RenderSettings.ambientSkyColor;
                var daylightReflection = RenderSettings.reflectionIntensity;
                var birds = ambience.transform.Find("Daytime birds").GetComponent<AudioSource>();
                var insects = ambience.transform.Find("Night insects").GetComponent<AudioSource>();
                var rain = ambience.transform.Find("Rain on leaves").GetComponent<AudioSource>();
                Assert.That(birds.clip.channels, Is.EqualTo(2));
                Assert.That(insects.clip, Is.Not.Null);
                Assert.That(rain.clip, Is.Not.Null);
                Assert.That(ambience.transform.Find("Wildlife voice 1").GetComponent<AudioSource>().spatialBlend,
                    Is.EqualTo(1f));
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.That(birds.volume, Is.GreaterThan(.06f));
                Assert.That(insects.volume, Is.LessThan(.01f));

                weather.SetRaining(true);
                Assert.That(birds.volume, Is.GreaterThan(.06f), "Rain must fade the birds.");
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.That(birds.volume, Is.LessThan(.02f));
                Assert.That(rain.volume, Is.GreaterThan(.08f));
                weather.SetRaining(false);
                lighting.SetNight(true);
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(UnityEngine.Rendering.AmbientMode.Trilight));
                Assert.That(RenderSettings.ambientSkyColor, Is.Not.EqualTo(RenderSettings.ambientGroundColor));
                Assert.That(RenderSettings.reflectionIntensity, Is.LessThan(daylightReflection));
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.That(rain.volume, Is.LessThan(.01f));
                Assert.That(insects.volume, Is.GreaterThan(.08f));

                Assert.That(RenderSettings.fog, Is.False);
                Assert.That(fog.Strength, Is.Zero);
                weather.SetRaining(true);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
                InputSystem.Update();
                Assert.That(keyboard.mKey.isPressed, Is.True, "M must reach the simulated keyboard.");
                Assert.That(fog.IsFogRequested, Is.True);
                Assert.That(fog.Strength, Is.LessThan(1f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                yield return new WaitForSecondsRealtime(.9f);
                Assert.That(fog.Strength, Is.EqualTo(1f));
                Assert.That(weather.IsRaining, Is.True);
                Assert.That(camera.farClipPlane, Is.EqualTo(clearDistance), "Fog must not shorten the camera frustum.");
                weather.SetRaining(false);
                Assert.That(fog.IsFogRequested, Is.True);
                weather.SetRaining(true);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.M));
                InputSystem.Update();
                yield return new WaitForSecondsRealtime(.9f);
                Assert.That(fog.IsFogRequested, Is.False);
                Assert.That(fog.Strength, Is.Zero);
                Assert.That(weather.IsRaining, Is.True);
                Assert.That(camera.farClipPlane, Is.EqualTo(clearDistance));
                lighting.SetNight(false);
                Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(daylightFill));
                Assert.That(RenderSettings.reflectionIntensity, Is.EqualTo(daylightReflection));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = backgroundBehavior;
                settings.updateMode = updateMode;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorInputBehavior;
#endif
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator OperationsMenuStartsShiftAndExposesRoleAndCameraControls()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            AsyncOperation unload = null;
            try
            {
                yield return null;
                GameObject.Find("Начать смену").GetComponent<Button>().onClick.Invoke();
                Assert.That(Object.FindAnyObjectByType<GameCompositionRoot>().Session.State, Is.EqualTo(GameSessionState.Running));
                Assert.That(GameObject.Find("Главное меню"), Is.Null);
                Assert.That(GameObject.Find("Инструменты А"), Is.Null);
                Assert.That(Object.FindAnyObjectByType<TowerPlayerController>().TryUseDesk(), Is.True);
                yield return null;
                // Sitting down opens the first monitor's home screen at once: no monitor choice, no session bar.
                Assert.That(GameObject.Find("Инструменты А"), Is.Not.Null);
                Assert.That(GameObject.Find("Управление сеансом"), Is.Null);
                Assert.That(GameObject.Find("Monitor keys"), Is.Not.Null);
                Assert.That(GameObject.Find("Камеры"), Is.Null);
                Assert.That(GameObject.Find("Бинокль"), Is.Null);
                OpenPause();
                GameObject.Find("Сменить пост").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Меню паузы"), Is.Null, "switching posts closes the pause menu");
                yield return null;
                FocusDeskMonitor(false);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(GameObject.Find("Инструменты В"), Is.Not.Null);
                Assert.That(GameObject.Find("Инструменты А"), Is.Null);
                GameObject.Find("Мониторинг").GetComponent<Button>().onClick.Invoke();
                var deskScreen = GameObject.Find("Coordinator security monitor");
                Assert.That(deskScreen.GetComponent<Canvas>().rootCanvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                var deskDashboard = deskScreen.transform.Find("Панель безопасности · монитор");
                Assert.That(deskDashboard.gameObject.activeInHierarchy, Is.True);
                Canvas.ForceUpdateCanvases();
                var bounds = new Vector3[4];
                ((RectTransform)deskDashboard).GetWorldCorners(bounds);
                var viewport = deskScreen.GetComponent<Canvas>().rootCanvas.pixelRect;
                Assert.That(Vector2.Distance(bounds[0], viewport.min), Is.LessThan(1f));
                Assert.That(Vector2.Distance(bounds[2], viewport.max), Is.LessThan(1f));
                Assert.That(deskScreen.GetComponent<GraphicRaycaster>().enabled, Is.True);
                Assert.That(GameObject.Find("Панель безопасности"), Is.Null);
                var chart = deskDashboard.Find("Рабочая область/Тактическая карта/Область карты/Карта заповедника")
                    .GetComponent<RawImage>();
                Assert.That(chart.texture, Is.Not.Null);
                var originalWidth = chart.rectTransform.sizeDelta.x;
                deskDashboard.Find("Рабочая область/Тактическая карта/Масштаб/+").GetComponent<Button>().onClick.Invoke();
                // Zoom samples a smaller region without drawing a quad outside the viewport.
                Assert.That(chart.rectTransform.sizeDelta.x, Is.EqualTo(originalWidth));
                Assert.That(chart.uvRect.width, Is.EqualTo(.8f).Within(.0001f));
                Assert.That(chart.uvRect.center, Is.EqualTo(Vector2.one * .5f));
                deskDashboard.Find("Рабочая область/Навигация/!   SOS").GetComponent<Button>().onClick.Invoke();
                deskDashboard.Find("Рабочая область/Заголовок/Диспетчер").GetComponent<Button>().onClick.Invoke();
                var gate = GameObject.Find("Reserve North Gate").transform.Find("Gate arm");
                GameObject.Find("Ворота Север").GetComponent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.3f);
                Assert.That(Quaternion.Angle(gate.localRotation, Quaternion.identity), Is.GreaterThan(1f));
                OpenPause();
                yield return new WaitForSecondsRealtime(.05f);
                Assert.That(GameObject.Find("Меню паузы"), Is.Not.Null);
                GameObject.Find("Продолжить").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("Меню паузы"), Is.Null);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator MainRoadConnectsAllThreeRoadsideComplexes()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload = null;
            try
            {
                var corridor = GameObject.Find("American roadside corridor").transform;
                var depot = corridor.GetChild(0);
                var fuel = corridor.GetChild(1);
                var motel = corridor.GetChild(2);
                Assert.That(depot.position.x, Is.LessThan(fuel.position.x));
                Assert.That(fuel.position.x, Is.LessThan(motel.position.x));
                Assert.That(depot.Find("Emergency access").GetComponent<MeshRenderer>(), Is.Not.Null);
                Assert.That(depot.Find("Emergency apparatus hall with three bays/Rooftop helipad/Helicopter"), Is.Not.Null);
                Assert.That(depot.Find("Emergency apparatus hall with three bays/Rooftop helipad/Folded Bambi Bucket"), Is.Not.Null);
                Assert.That(fuel.Find("Fuel entry").position.x,
                    Is.LessThan(fuel.Find("Fuel exit").position.x));
                var balcony = motel.Find("Three motel wings/Continuous U-shaped second-floor balcony");
                Assert.That(balcony.Find("Rear balcony slab").GetComponent<Collider>(), Is.Not.Null);
                var stairs = 0;
                foreach (Transform child in balcony)
                    if (child.name == "Exterior staircase to courtyard") stairs++;
                Assert.That(stairs, Is.EqualTo(2));
                Assert.That(GameObject.Find("Room 101 courtyard entrance"), Is.Not.Null);
                Assert.That(GameObject.Find("Room 201 courtyard entrance"), Is.Not.Null);
            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator ObserverHasTwentyTwoChannelsAndSouthHasTracking()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload = null;
            try
            {
                var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
                var stations = Object.FindAnyObjectByType<DispatcherStations>();
                GameObject.Find("Start Shift-Button").GetComponent<Button>().onClick.Invoke();
                yield return null;
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                Assert.That(GameObject.Find("Walking hints"), Is.Not.Null, "the controls reminder shows when the shift starts");
                Assert.That(player.TryUseDesk(), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Walking hints"), Is.Null);
                player.BeginWalking();
                yield return null;
                var perspective = player.IsThirdPerson;
                player.TogglePerspective();
                Assert.That(player.IsThirdPerson, Is.Not.EqualTo(perspective));
                player.TogglePerspective();
                player.ToggleFlashlight();
                yield return null; // The walking update activates the flashlight model after the toggle.
                Assert.That(GameObject.Find("Personal flashlight"), Is.Not.Null);
                Assert.That(player.TryUseDesk(), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Walking hints"), Is.Null);
                Assert.That(GameObject.Find("Personal flashlight"), Is.Null);
                FocusDeskMonitor(true);
                yield return null;
                Assert.That(GameObject.Find("Камера 1 · 180°"), Is.Null);
                Assert.That(monitor.IsOpen, Is.True);
                Assert.That(GameObject.Find("Разделы видеонаблюдения"), Is.Null);
                Assert.That(GameObject.Find("Recorder header"), Is.Null);
                // Monitor A2 opens on an even wall: every channel the same 16:9 size, a click opens one full screen.
                var recorder = GameObject.Find("CCTV-Panel").transform;
                Assert.That(monitor.ShowsWall, Is.True);
                var wall = recorder.Find("Camera wall");
                var tileSize = ((RectTransform)wall.Find("Camera tile 01")).rect.size;
                Assert.That(tileSize.x / tileSize.y, Is.EqualTo(16f / 9f).Within(.01f));
                for (var channel = 1; channel <= monitor.ChannelCount; channel++)
                    Assert.That(((RectTransform)wall.Find($"Camera tile {channel:00}")).rect.size, Is.EqualTo(tileSize));
                wall.Find("Camera tile 03").GetComponent<Button>().onClick.Invoke();
                Assert.That(monitor.ActiveChannel, Is.EqualTo(2));
                Assert.That(monitor.ShowsWall, Is.False);
                var panorama = GameObject.Find("Close CCTV-Button").GetComponent<Button>();
                panorama.onClick.Invoke();
                yield return null;
                GameObject.Find("Камера 2 · 180°").GetComponent<Button>().onClick.Invoke();
                var panoramaStatus = GameObject.Find("Tower panorama").transform.Find("Panorama status").GetComponent<Text>();
                Assert.That(panoramaStatus.text, Does.Contain(LocalizationManager.Resolve("⟦ui.camera¦2¦⟦ui.southwest_side⟧⟧").Trim()));
                GameObject.Find("Камеры заповедника").GetComponent<Button>().onClick.Invoke();
                var posts = GameObject.Find("Reserve security cameras").transform;
                var feed = GameObject.Find("Reserve-CCTV-Camera").GetComponent<Camera>();
                Assert.That(monitor.ChannelCount, Is.EqualTo(24));
                Assert.That(Object.FindAnyObjectByType<GameCompositionRoot>().Sectors.Sectors, Has.Count.EqualTo(9));
                Assert.That(posts.childCount, Is.EqualTo(26));
                foreach (Transform post in posts)
                {
                    Assert.That(post.Find("Camera pole").GetComponent<MeshRenderer>(), Is.Not.Null);
                    Assert.That(post.Find("Camera head/Camera body").GetComponent<MeshRenderer>(), Is.Not.Null);
                }
                var tracking = posts.GetComponent<TowerTrackingNetwork>();
                Assert.That(tracking, Is.Not.Null);
                Assert.That(tracking.TryGetSensor("south-tower-ne", out var sensor), Is.True);
                Assert.That(tracking.TryGetSensor("north-tower-sw", out _), Is.True);
                Assert.That(tracking.CanRead, Is.False);
                Assert.That(stations.ActiveTower, Is.EqualTo(TowerId.North));
                Assert.That(monitor.HasCameraAccess, Is.True);
                monitor.PreviewChannel(0);
                var next = GameObject.Find("Next Camera-Button").GetComponent<Button>();
                var caption = GameObject.Find("CCTV-Caption").GetComponent<Text>();
                var labels = new System.Collections.Generic.HashSet<string>();
                for (var channel = 0; channel < monitor.ChannelCount; channel++)
                {
                    Assert.That(labels.Add(caption.text), Is.True);
                    next.onClick.Invoke();
                }
                Assert.That(labels, Has.Count.EqualTo(monitor.ChannelCount));
                Assert.That(GameObject.Find("Tower Cameras-Button"), Is.Null);
                Assert.That(stations.TrySwitch(TowerId.South), Is.True);
                Assert.That(monitor.HasCameraAccess, Is.True);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.IsFalse(monitor.IsOpen);
                FocusDeskMonitor(true);
                yield return null;
                Assert.IsTrue(monitor.IsOpen);
                Assert.IsTrue(panorama.gameObject.activeInHierarchy);
                var probe = new GameObject("Tracking test target");
                SceneManager.MoveGameObjectToScene(probe, scene);
                probe.transform.position = sensor.Position + Vector3.up;
                Assert.That(tracking.RegisterTarget("test-probe", probe.transform), Is.True);
                var buffer = new System.Collections.Generic.List<TowerTrackingNetwork.Contact>();
                var entries = 0;
                var exits = 0;
                tracking.ContactChanged += contact =>
                {
                    if (contact.SensorId != sensor.Id || contact.TargetId != "test-probe") return;
                    if (contact.Phase == TowerTrackingNetwork.ContactPhase.Entered) entries++;
                    if (contact.Phase == TowerTrackingNetwork.ContactPhase.Exited) exits++;
                };
                yield return new WaitForSecondsRealtime(.25f);
                tracking.CopyContacts(buffer, sensor.Id);
                Assert.That(buffer.Exists(contact => contact.TargetId == "test-probe"), Is.True);
                Assert.That(entries, Is.EqualTo(1));
                Assert.That(tracking.UnregisterTarget("test-probe"), Is.True);
                yield return new WaitForSecondsRealtime(.25f);
                Assert.That(exits, Is.EqualTo(1));
                Assert.That(stations.TrySwitch(TowerId.North), Is.True);
                Assert.That(tracking.CopyContacts(buffer), Is.Zero);

            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator OpposingTowerWindowsAndIndependentWeatherAndDayNight()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previousScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            var settings = InputSystem.settings;
            var backgroundBehavior = settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInputBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            AsyncOperation unload = null;
            try
            {
                var north = GameObject.Find("Prototype-Tower-Room").transform;
                var south = GameObject.Find("South watchtower").transform;
                var direction = north.position - south.position;
                direction.y = 0;
                Assert.That(Vector3.Dot(direction.normalized, south.forward), Is.GreaterThan(.999f));
                Assert.That(Vector3.Dot(-direction.normalized, -north.forward), Is.GreaterThan(.999f));

                var northPanes = north.Find("Wet window glass").GetComponentsInChildren<MeshRenderer>();
                var southPanes = south.Find("Wet window glass").GetComponentsInChildren<MeshRenderer>();
                Assert.That(northPanes, Has.Length.EqualTo(4));
                Assert.That(southPanes, Has.Length.EqualTo(4));
                var weather = Object.FindAnyObjectByType<ReserveWeather>();
                var rain = weather.GetComponent<MeshRenderer>();

                void CheckWeather(bool expected)
                {
                    Assert.That(weather.IsRaining, Is.EqualTo(expected));
                    Assert.That(rain.enabled, Is.EqualTo(expected));
                    foreach (var pane in northPanes) CheckPane(pane, expected);
                    foreach (var pane in southPanes) CheckPane(pane, expected);
                }

                CheckWeather(false);
                var lighting = Object.FindAnyObjectByType<ReserveDayNight>();
                var station = Object.FindAnyObjectByType<DispatcherStations>();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.O, Key.P, Key.L));
                yield return null;
                yield return null;
                CheckWeather(false);
                Assert.That(lighting.IsNight, Is.False);
                Assert.That(station.ActiveTower, Is.EqualTo(TowerId.North));

                GameObject.Find("Start Shift-Button").GetComponent<Button>().onClick.Invoke();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.U));
                yield return null;
                yield return null;
                var personalLight = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera.transform
                    .Find("Personal flashlight").gameObject;
                Assert.That(personalLight.activeSelf, Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.That(Object.FindAnyObjectByType<TowerPlayerController>().TryUseDesk(), Is.True);
                yield return null;
                FocusDeskMonitor(false);
                yield return null;
                var chair = north.Find("Dispatch furnishings/Dispatch chair");
                Assert.That(chair.GetComponentInChildren<Animator>().GetBool("Seated"), Is.True);
                var flashlight = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera.transform
                    .Find("Personal flashlight").gameObject;
                var spotlights = north.Find("Tower corner floodlights");
                var southFixtures = south.Find("Tower corner floodlights");
                var cameras = GameObject.Find("Reserve security cameras");
                Assert.That(spotlights.childCount, Is.EqualTo(4));
                Assert.That(southFixtures.childCount, Is.EqualTo(4));
                Assert.That(cameras.GetComponentsInChildren<Light>().Any(light => light.name == "Sector spotlight"), Is.False);
                var lights = spotlights.GetComponentsInChildren<Light>();
                var southLights = southFixtures.GetComponentsInChildren<Light>();
                // Story 003: tower A hides the header button and opens spotlights from its left menu.
                Assert.That(GameObject.Find("Прожекторы   [K]"), Is.Null);
                GameObject.Find("Прожектора").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("Северо-запад").GetComponent<Button>().onClick.Invoke();
                Assert.That(lights.Select(light => light.enabled), Is.EqualTo(new[] { true, false, false, false }));
                GameObject.Find("Юго-восток").GetComponent<Button>().onClick.Invoke();
                Assert.That(lights.Select(light => light.enabled), Is.EqualTo(new[] { true, false, true, false }));
                Assert.That(southLights.Any(light => light.enabled), Is.False);
                Assert.That(flashlight.activeSelf, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
                yield return null;
                yield return null;
                Assert.That(lights.Any(light => light.enabled), Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
                yield return null;
                yield return null;
                Assert.That(lights.All(light => light.enabled), Is.True);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                var workspace = GameObject.Find("Рабочее место диспетчера").GetComponent<CanvasGroup>();
                Assert.That(workspace.blocksRaycasts, Is.True);
                Assert.That(workspace.GetComponent<RectTransform>().rect.size,
                    Is.EqualTo(workspace.GetComponentInParent<Canvas>().GetComponent<RectTransform>().rect.size));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.That(workspace.blocksRaycasts, Is.False);
                Assert.That(GameObject.Find("Меню паузы"), Is.Null);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                var nightIntensity = lighting.GetComponent<Light>().intensity;
                // Day/night and rain are world state, not desk controls, since UI task 5: drive them directly.
                Object.FindAnyObjectByType<ReserveWeather>().SetRaining(true);
                CheckWeather(true);
                Assert.That(lighting.IsNight, Is.True, "A new shift starts at night.");
                lighting.SetNight(!lighting.IsNight);
                var key = lighting.GetComponent<Light>();
                var daySky = RenderSettings.skybox;
                var dayIntensity = key.intensity;
                var shaft = GameObject.Find("CentralHub sunlight").GetComponent<MeshRenderer>();
                var lake = GameObject.Find("Lake_ForestLake").GetComponent<MeshRenderer>();
                var dayWater = lake.sharedMaterial;
                var northLake = GameObject.Find("Lake_NorthLake").GetComponent<MeshRenderer>();
                var northDayWater = northLake.sharedMaterial;
                Assert.That(lighting.IsNight, Is.False);
                lighting.SetNight(!lighting.IsNight);
                Assert.That(lighting.IsNight, Is.True);
                Assert.That(RenderSettings.skybox, Is.Not.SameAs(daySky));
                Assert.That(key.intensity, Is.EqualTo(nightIntensity));
                Assert.That(shaft.enabled, Is.False);
                Assert.That(lake.sharedMaterial, Is.Not.SameAs(dayWater));
                Assert.That(northLake.sharedMaterial, Is.Not.SameAs(northDayWater));
                Assert.That(northLake.sharedMaterial, Is.SameAs(lake.sharedMaterial));
                Assert.That(northLake.sharedMaterial.GetFloat("_GlintStrength"), Is.LessThan(.03f));
                CheckWeather(true);
                Object.FindAnyObjectByType<ReserveWeather>().SetRaining(false);
                CheckWeather(false);
                Assert.That(lighting.IsNight, Is.True);
                lighting.SetNight(!lighting.IsNight);
                Assert.That(lighting.IsNight, Is.False);
                Assert.That(RenderSettings.skybox, Is.SameAs(daySky));
                Assert.That(key.intensity, Is.EqualTo(dayIntensity));
                Assert.That(shaft.enabled, Is.True);
                Assert.That(lake.sharedMaterial, Is.SameAs(dayWater));
                Assert.That(northLake.sharedMaterial, Is.SameAs(northDayWater));
                CheckWeather(false);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = backgroundBehavior;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorInputBehavior;
#endif
                SceneManager.SetActiveScene(previousScene);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator StationFurnitureBlocksWalkingAndSupportsObjects()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            AsyncOperation unload;
            try
            {
                yield return null;
                GameObject.Find("Начать смену").GetComponent<Button>().onClick.Invoke();
                var motor = Object.FindAnyObjectByType<TowerPlayerController>().GetComponent<CharacterController>();
                foreach (var name in new[] {"Prototype-Tower-Room", "South watchtower"})
                {
                    var room = GameObject.Find(name).transform;
                    var cabinet = room.Find("Dispatch furnishings/Radio sideboard").GetComponent<BoxCollider>();
                    var receiver = room.Find("Dispatch furnishings/Receiver and power supply").GetComponent<BoxCollider>();
                    var terminal = room.Find("Watch-Terminal");
                    var top = terminal.Find("Worktop").GetComponent<BoxCollider>();
                    Assert.That(receiver.bounds.min.y, Is.EqualTo(cabinet.bounds.max.y).Within(.001f));
                    Assert.That(top.bounds.max.y - room.position.y, Is.EqualTo(.75f).Within(.025f));
                    Assert.That(terminal.Find("Workstation dressing/Desk transceiver").GetComponent<BoxCollider>().isTrigger, Is.False);
                    Assert.That(terminal.Find("Radio patch panel/Console enclosure").GetComponent<BoxCollider>().enabled, Is.True);
                    var writing = room.Find("Modeled dispatch interior/Writing desk right");
                    Assert.That(writing.GetComponentsInChildren<BoxCollider>().Length, Is.EqualTo(5));
                    Assert.That(writing.GetComponent<BoxCollider>().bounds.size.y, Is.LessThan(.1f));

                    motor.enabled = false;
                    motor.transform.position = room.TransformPoint(-2.62f,.02f,2.35f);
                    motor.enabled = true;
                    Physics.SyncTransforms();
                    var flags = motor.Move(-room.right * 1.3f);
                    Assert.That(flags & CollisionFlags.Sides, Is.EqualTo(CollisionFlags.Sides),name);
                    Assert.That(room.InverseTransformPoint(motor.transform.position).x, Is.GreaterThan(-3.2f));
                    Assert.That(Physics.Raycast(room.TransformPoint(-2.6f,.90f,2.35f), -room.right,
                        out var hit, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.collider, Is.EqualTo(receiver));

                    var probe = new GameObject("Desk contact probe",typeof(BoxCollider),typeof(Rigidbody));
                    probe.transform.localScale = Vector3.one*.06f;
                    probe.transform.position = terminal.TransformPoint(0,1.55f,.2f);
                    var body = probe.GetComponent<Rigidbody>();
                    for (int step=0; step<40; step++) yield return new WaitForFixedUpdate();
                    Assert.That(probe.GetComponent<BoxCollider>().bounds.min.y, Is.EqualTo(top.bounds.max.y).Within(.005f));
                    Assert.That(body.linearVelocity.magnitude, Is.LessThan(.03f));
                    Object.Destroy(probe);
                }
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator WalkingInteractionsRequireProximityAndPauseBlocksInput()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            var previousScene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            var previousStep = Time.captureDeltaTime;
            var settings = InputSystem.settings;
            var backgroundBehavior = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var editorInputBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            AsyncOperation unload;
            try
            {
                yield return null;
                GameObject.Find("Start Shift-Button").GetComponent<Button>().onClick.Invoke();
                yield return null;
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                var radio = Object.FindAnyObjectByType<DispatcherRadio>();
                var tower = GameObject.Find("Prototype-Tower-Room");
                var fixtures = tower.transform.Find("Tower corner floodlights");
                var lamps = fixtures.GetComponentsInChildren<Light>();
                foreach (var mount in Object.FindObjectsByType<TowerBinocularMount>())
                {
                    Assert.That(mount.transform.Find("Cast binocular housing and optics/Binocular E keycap"), Is.Null);
                }
                var zones = tower.GetComponentsInChildren<TowerInteractionZone>();
                var motor = player.GetComponent<CharacterController>();

                void StandIn(string name)
                {
                    var zone = zones.Single(candidate => candidate.name == name);
                    motor.enabled = false;
                    player.transform.position = zone.GetComponent<BoxCollider>().bounds.center - player.transform.TransformVector(motor.center);
                    motor.enabled = true;
                }

                IEnumerator Press(Key key)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                }

                var settleDeadline = Time.unscaledTime + 2f;
                while (!player.IsGrounded && Time.unscaledTime < settleDeadline) yield return null;
                Assert.That(player.IsGrounded, Is.True);
                player.TogglePerspective();
                var character = player.GetComponentInChildren<Animator>();
                // Keep a slow editor frame from skipping the jump apex.
                Time.captureDeltaTime = 1f / 60f;
                var startY = player.transform.position.y;
                var highest = startY;
                var sawJumpAnimation = false;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                var jumpDeadline = Time.unscaledTime + 2f;
                do
                {
                    yield return null;
                    highest = Mathf.Max(highest, player.transform.position.y);
                    sawJumpAnimation |= character.GetCurrentAnimatorStateInfo(0).IsName("Jump");
                } while ((highest == startY || !player.IsGrounded) && Time.unscaledTime < jumpDeadline);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Time.captureDeltaTime = previousStep;
                Assert.That(highest - startY, Is.GreaterThan(.5f));
                Assert.That(player.IsGrounded, Is.True);
                Assert.That(sawJumpAnimation, Is.True);

                yield return Press(Key.U);
                yield return new WaitForSecondsRealtime(.24f);
                var light = GameObject.Find("Personal flashlight").transform;
                var hand = character.GetBoneTransform(HumanBodyBones.RightHand);
                Assert.That(Vector3.Distance(light.position, hand.position), Is.LessThan(.16f));
                Assert.That(GameObject.Find("First-person flashlight and hand"), Is.Null);
                player.TogglePerspective();
                yield return new WaitForSecondsRealtime(.24f);
                Assert.That(GameObject.Find("First-person flashlight and hand"), Is.Not.Null);
                yield return Press(Key.U);
                yield return new WaitForSecondsRealtime(.24f);
                Assert.That(light.gameObject.activeSelf, Is.False);

                Assert.That(tower.transform.Find("Dispatch living area/Linen cupboard"), Is.Not.Null);
                var nightFixtures = tower.transform.Find("Night station fixtures");
                var firstPendant = nightFixtures.Find("Pendant warm pool").GetComponent<Light>();
                var secondPendant = nightFixtures.Find("Second pendant/Pendant warm pool").GetComponent<Light>();
                Assert.That(Vector3.Distance(firstPendant.transform.position, secondPendant.transform.position), Is.EqualTo(3.92f).Within(.01f));
                foreach (var lamp in new[] { firstPendant, secondPendant })
                {
                    Assert.IsTrue(lamp.isActiveAndEnabled && lamp.intensity > 0);
                    var glass = lamp.transform.parent.Find("Pendant diffuser").GetComponent<Renderer>();
                    Assert.That(Vector3.Dot(lamp.transform.forward, Vector3.down), Is.GreaterThan(.999f));
                    Assert.Less(Vector3.Distance(lamp.transform.position, glass.transform.position), .06f);
                    Assert.AreEqual(LightShadows.None, lamp.shadows);
                    Assert.IsTrue(glass.enabled && glass.sharedMaterial.IsKeywordEnabled("_EMISSION"));
                }

                Assert.That(GameObject.Find("Подсказка устройства"), Is.Null);
                yield return Press(Key.K);
                Assert.That(lamps.Any(lamp => lamp.enabled), Is.False);
                StandIn("Floodlight control interaction (North-west)");
                yield return null;
                Assert.That(GameObject.Find("Подсказка устройства"), Is.Not.Null);

                var scale = Time.timeScale;
                yield return Press(Key.Escape);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(GameObject.Find("Меню паузы").GetComponentInParent<Canvas>().renderMode,
                    Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(GameObject.Find("Подсказка устройства"), Is.Null);
                yield return Press(Key.K);
                Assert.That(lamps.Any(lamp => lamp.enabled), Is.False);
                yield return Press(Key.Escape);
                Assert.That(Time.timeScale, Is.EqualTo(scale));
                foreach (Transform fixture in fixtures)
                {
                    StandIn($"Floodlight control interaction ({fixture.name})");
                    var lamp = fixture.GetComponentInChildren<Light>();
                    yield return Press(Key.K);
                    Assert.That(lamps.Where(candidate => candidate.enabled), Is.EqualTo(new[] { lamp }));
                    yield return Press(Key.K);
                    Assert.That(lamps.Any(candidate => candidate.enabled), Is.False);
                }

                StandIn("Radio interaction");
                yield return Press(Key.R);
                Assert.That(radio.LatestMessage, Does.Contain("⟦dispatcherRadio.copy_loud_and_clear⟧"));
                StandIn("Receiver interaction");
                yield return Press(Key.T);
                Assert.That(GameObject.Find("Сообщение рации").transform.Find("Body").GetComponent<Text>().SourceText(),
                    Is.EqualTo(radio.LatestBody));

                StandIn("Radio patch panel interaction");
                yield return Press(Key.R);
                Assert.That(radio.LatestMessage, Does.Not.Contain("⟦dispatcherRadio.post_online_"));
                yield return Press(Key.Y);
                Assert.That(radio.LatestMessage, Does.Contain("⟦dispatcherRadio.post_online_"));

                StandIn("Binocular interaction");
                yield return null;
                var prompt = GameObject.Find("Подсказка устройства");
                Assert.That(prompt.GetComponentsInChildren<Text>().Any(label => label.text == "E"), Is.True);
                yield return Press(Key.E);
                Assert.That(player.IsUsingBinoculars, Is.True);
                yield return Press(Key.E);
                Assert.That(player.IsUsingBinoculars, Is.False);

                motor.enabled = false;
                player.transform.position = tower.transform.Find("Desk interaction point").position;
                motor.enabled = true;
                yield return null;
                Assert.That(GameObject.Find("Подсказка устройства"), Is.Null);
                Assert.That(player.TryUseDesk(), Is.True);
                yield return null;
                Assert.That(GameObject.Find("Подсказка устройства"), Is.Null);
                Assert.That(GameObject.Find("Desk operations screen").transform.Find("Desk operations/Статус/Открыть рацию"), Is.Null);
                Assert.That(GameObject.Find("Desk surveillance controls").transform.Find("Координация бригад/Радиосвязь"), Is.Null);
                yield return Press(Key.Escape);
                Assert.That(Time.timeScale, Is.Zero);
                GameObject.Find("Продолжить").GetComponent<Button>().onClick.Invoke();
                Assert.That(Time.timeScale, Is.EqualTo(scale));
                Assert.That(player.IsInterfaceOpen, Is.False);
            }
            finally
            {
                Time.captureDeltaTime = previousStep;
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = backgroundBehavior;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorInputBehavior;
#endif
                SceneManager.SetActiveScene(previousScene);
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        private static void CheckPane(MeshRenderer pane, bool visible)
        {
            Assert.That(pane.transform.localScale.x, Is.EqualTo(6f));
            Assert.That(pane.enabled, Is.EqualTo(visible));
            Assert.That(pane.GetComponent<BoxCollider>().enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator BothDispatchersCanUseMountedBinoculars()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload = null;
            try
            {
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                var camera = GameObject.Find("Prototype-Camera").GetComponent<Camera>();
                var stations = Object.FindAnyObjectByType<DispatcherStations>();
                player.BeginWalking();
                Assert.That(player.TryUseBinoculars(), Is.False);
                var ordinaryField = camera.fieldOfView;
                var forest = Object.FindAnyObjectByType<ReserveForestRenderer>();
                var ground = forest.GetComponent<Terrain>();
                var models = ground.terrainData.treePrototypes.Select(t =>
                    ReserveForestRenderer.PrefabTreeBounds(t.prefab)).ToArray();
                foreach (var tower in new[] { "Prototype-Tower-Room", "South watchtower" })
                {
                    var mounts = GameObject.Find(tower).GetComponentsInChildren<TowerBinocularMount>();
                    Assert.That(mounts.Length, Is.EqualTo(1));
                    var cabin = GameObject.Find(tower).transform;
                    var stems = forest.Grove.Where(t => Vector3.Distance(t.Root, cabin.position) < 55).ToArray();
                    var above = 0;
                    for (var i = 0; i < stems.Length; i++)
                    {
                        var t = stems[i];
                        var bottom = t.Root.y + models[t.Kind].min.y * t.Scale.y;
                        float top = t.Root.y + models[t.Kind].max.y * t.Scale.y - cabin.position.y;
                        Assert.That(ground.SampleHeight(t.Root) + ground.GetPosition().y - bottom, Is.InRange(.30f, .54f));
                        Assert.That(top, Is.InRange(-2.81f, 2.41f));
                        if (top > 0) above++;
                        for (int j = 0; j < i; j++)
                            Assert.Greater(Vector3.ProjectOnPlane(t.Root - stems[j].Root, Vector3.up).magnitude,
                                ReserveForestRenderer.MinimumTrunkSpacing);
                    }
                    Debug.Log($"GROVE TEST {tower} {stems.Length} total, {above} above");
                    Assert.GreaterOrEqual(stems.Length, 16);
                    Assert.That(above, Is.InRange(2, stems.Length - 2));
                    var mountPosition = cabin.InverseTransformPoint(mounts[0].transform.position);
                    Assert.That(mountPosition.y, Is.EqualTo(.9725f).Within(.01f));
                    Assert.That(mountPosition.z, Is.EqualTo(tower == "Prototype-Tower-Room" ? -8.3f : 6.45f).Within(.01f));
                    var motor = player.GetComponent<CharacterController>();
                    motor.enabled = false;
                    player.transform.position = mounts[0].transform.position - .48f * mounts[0].transform.forward;
                    motor.enabled = true;
                    Assert.That(player.TryUseBinoculars(), Is.True);
                    yield return new WaitForSecondsRealtime(.22f);
                    Assert.That(camera.fieldOfView, Is.EqualTo(TowerPlayerController.LookoutFov).Within(.01f));
                    var opposite = stations.GetTower(stations.ActiveTower == TowerId.North ? TowerId.South : TowerId.North);
                    Vector2 center = camera.WorldToViewportPoint(opposite.position + 2 * Vector3.up);
                    Assert.Less(Vector2.Distance(center, Vector2.one * .5f), .03f);
                    Assert.That(camera.transform.position, Is.EqualTo(mounts[0].View.position));
                    var position = player.transform.position;
                    player.Move(Vector2.up, .2f);
                    Assert.That(player.transform.position, Is.EqualTo(position));
                    if (stations.ActiveTower == TowerId.North)
                        Assert.That(stations.TrySwitch(TowerId.South), Is.True);
                    else
                        player.ExitBinoculars();
                    Assert.That(player.IsUsingBinoculars, Is.False);
                    Assert.That(camera.fieldOfView, Is.EqualTo(ordinaryField));
                }
            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator ExplorerWalksDownAndBackUpTheTowerStairs()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController)
                .GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, scenePath);
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(scenePath);
            AsyncOperation unload = null;
            try
            {
                var controller = Object.FindAnyObjectByType<TowerPlayerController>();
                var tower = GameObject.Find("Prototype-Tower-Room").transform;
                var approaches = GameObject.Find("Tower approach").transform;
                var lower = approaches.Find("Lower landing").GetComponent<Collider>().bounds;
                var terrain = Object.FindAnyObjectByType<Terrain>();
                var deck = controller.transform.position.y;
                Assert.That(controller.CurrentControlZone?.Tower, Is.EqualTo(TowerId.North));
                var deskButton = GameObject.Find("Leave Desk-Button").GetComponent<Button>();
                deskButton.onClick.Invoke();
                Assert.That(controller.IsWalking, Is.True);
                controller.TogglePerspective();
                Assert.That(controller.IsThirdPerson, Is.True);
                controller.TogglePerspective();
                Assert.That(controller.IsThirdPerson, Is.False);

                Drive(controller, Vector2.left, 35);
                Drive(controller, Vector2.up, 52);
                Assert.That(tower.InverseTransformPoint(controller.transform.position).z, Is.InRange(4.35f, 4.94f), "The window must block movement.");
                var route = approaches.Find("Stair route");
                Assert.That(route.childCount, Is.EqualTo(14));
                void Walk(float x, float z) => DriveTo(controller, tower.TransformPoint(x, 0, z));
                Walk(0, 2.1f);
                Walk(3.20f, 2.1f);
                Walk(3.20f, -6f);
                Walk(5.72f, -6f);
                Walk(5.72f, 5.72f);
                Walk(-5.72f, 5.72f);
                Assert.That(controller.transform.position.y, Is.EqualTo(deck).Within(.17f));
                Drive(controller, Vector2.up, 35);
                Assert.That(tower.InverseTransformPoint(controller.transform.position).z, Is.LessThan(6.45f),
                    "The balcony rail must block movement.");
                Walk(-5.72f, -7.6f);
                Walk(4.35f, -7.6f);
                Walk(4.35f, -6f);
                for (var index = route.childCount - 1; index >= 0; index--)
                {
                    var point = route.GetChild(index).position;
                    DriveTo(controller, point);
                    Assert.That(controller.transform.position.y, Is.EqualTo(point.y).Within(.28f), $"Descending at waypoint {index + 1}");
                }
                DriveTo(controller, lower.center + tower.right * .90f);
                Assert.That(controller.transform.position.y, Is.EqualTo(terrain.SampleHeight(controller.transform.position) + terrain.GetPosition().y).Within(.15f));
                Assert.That(controller.IsGrounded, Is.True);
                Assert.That(controller.TryUseDesk(), Is.False);

                foreach (Transform waypoint in route)
                {
                    DriveTo(controller, waypoint.position);
                    Assert.That(controller.transform.position.y, Is.EqualTo(waypoint.position.y).Within(.28f), $"Ascending at {waypoint.name}");
                }
                Walk(3.20f, -6f);
                Walk(3.20f, 1.8f);
                Walk(1.07f, 2.4f);
                Assert.That(controller.TryUseDesk(), Is.True);
                Assert.That(GameObject.Find("Observation-Panel"), Is.Not.Null);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }

            yield return unload;
        }

        private static void DriveTo(TowerPlayerController player, Vector3 point)
        {
            for (var step = 0; step < 375; step++)
            {
                var offset = point - player.transform.position;
                offset.y = 0;
                if (offset.sqrMagnitude < .0036f) return;
                var local = player.transform.InverseTransformDirection(offset.normalized);
                player.Move(new Vector2(local.x, local.z), .0125f);
            }
            var surroundings = Physics.OverlapCapsule(player.transform.position + Vector3.up * .32f,
                player.transform.position + Vector3.up * 1.48f, .38f);
            Assert.Fail($"Could not reach {point:F2} from {player.transform.position:F2}. Nearby colliders: " +
                string.Join(", ", System.Array.ConvertAll(surroundings, collider => collider.name)));
        }

        private static void Drive(TowerPlayerController player, Vector2 direction, int steps)
        {
            for (var index = 0; index < steps; index++)
            {
                player.Move(direction, 0.02f);
            }
        }

        [UnityTest]
        public IEnumerator SelectingTheTouristRoutesHelpAndDispatchToItBeforeTheFire()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController)
                .GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, scenePath);
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(scenePath);
            AsyncOperation unload = null;
            try
            {
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var start = GameObject.Find("Start Shift-Button").GetComponent<Button>();
                var select = GameObject.Find("Next Call-Button").GetComponent<Button>();
                var hint = GameObject.Find("Action-Hint-Label").GetComponent<Text>();
                var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

                Assert.That(select.interactable, Is.False);
                yield return null;
                ExecuteEvents.Execute(GameObject.Find("Начать смену"), click, ExecuteEvents.pointerClickHandler);
                root.IncidentService.Publish(TowerId.South, "demo-lost-tourist");
                root.IncidentService.Publish(TowerId.South, "demo-fire"); // game sources create unpublished signals
                Assert.That(hint.text, Does.Contain("Выбрано · Пожар / Южный лес"));
                Assert.That(Object.FindAnyObjectByType<TowerPlayerController>().TryUseDesk(), Is.True);
                yield return null;
                FocusDeskMonitor(false);
                yield return null;
                GameObject.Find("Журнал").GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.That(select.interactable, Is.True);
                ExecuteEvents.Execute(select.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(hint.text, Does.Contain("Выбрано · Потерявшийся турист / Северные болота"));

                root.IncidentService.Advance(System.TimeSpan.FromSeconds(1), System.TimeSpan.FromSeconds(30));
                Assert.That(hint.text, Does.Contain("Выбрано · Потерявшийся турист / Северные болота"));
                ExecuteEvents.Execute(GameObject.Find("Radio tab"), click, ExecuteEvents.pointerClickHandler);
                ExecuteEvents.Execute(GameObject.Find("Request Help-Button"), click, ExecuteEvents.pointerClickHandler);
                var requested = root.AssistanceService.GetPendingFor(TowerId.South);
                Assert.That(requested.IncidentId, Is.EqualTo("demo-lost-tourist"));

                ExecuteEvents.Execute(GameObject.Find("Dispatch Next-Button"), click, ExecuteEvents.pointerClickHandler);
                Assert.That(root.Incidents.GetIncident("demo-lost-tourist").Status, Is.EqualTo(IncidentStatus.Assigned));
                Assert.That(root.Incidents.GetIncident("demo-fire").Status, Is.EqualTo(IncidentStatus.Reported));
                Assert.That(requested.Status, Is.EqualTo(AssistanceRequestStatus.Cancelled));
                Assert.That(hint.text, Does.Contain("Выбрано · Пожар / Южный лес"));
                Assert.That(select.interactable, Is.False);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }

            yield return unload;
        }

        [UnityTest]
        public IEnumerator PrototypeSceneBindsInputAndStartsShiftThroughItsButton()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController)
                .GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, scenePath);
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(scenePath);
            AsyncOperation unload = null;
            try
            {
                var root = Object.FindAnyObjectByType<GameCompositionRoot>();
                var start = GameObject.Find("Start Shift-Button").GetComponent<Button>();
                // The test drives the incident clock explicitly after exercising the real camera transition.
                root.GetComponent<IncidentSimulationController>().enabled = false;
                root.GetComponent<IncidentWaveController>().enabled = false;
                Assert.That(root.Session.State, Is.EqualTo(GameSessionState.NotStarted));

                var eventSystem = EventSystem.current;
                Assert.That(eventSystem, Is.Not.Null);
                var input = eventSystem.GetComponent<InputSystemUIInputModule>();
                Assert.That(input, Is.Not.Null);
                Assert.That(input.point.action.enabled, Is.True);
                Assert.That(input.leftClick.action.enabled, Is.True);
                Assert.That(start.GetComponentInParent<GraphicRaycaster>(), Is.Not.Null);
                var click = new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Left };
                yield return null;
                Assert.That(ExecuteEvents.Execute(GameObject.Find("Начать смену"), click, ExecuteEvents.pointerClickHandler), Is.True);
                Assert.That(root.Session.State, Is.EqualTo(GameSessionState.Running));
                root.IncidentService.Publish(TowerId.South, "demo-lost-tourist");
                root.IncidentService.Publish(TowerId.South, "demo-fire"); // game sources create unpublished signals
                yield return null;
                Assert.That(Object.FindAnyObjectByType<TowerPlayerController>().TryUseDesk(), Is.True);
                yield return null;
                FocusDeskMonitor(false);
                yield return null;
                GameObject.Find("Развернуть карту").GetComponent<Button>().onClick.Invoke();
                yield return null;
                var fullMap = GameObject.Find("Панель безопасности").transform;
                Assert.That(fullMap.GetComponentInParent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                var map = (RectTransform)fullMap.Find("Рабочая область/Тактическая карта/Область карты/Сетка и периметр");
                fullMap.Find("Рабочая область/Заголовок/Новая метка").GetComponent<Button>().onClick.Invoke();
                var pinClick = new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left,
                    position = RectTransformUtility.WorldToScreenPoint(null, map.position)
                };
                Assert.That(ExecuteEvents.Execute(map.gameObject, pinClick, ExecuteEvents.pointerClickHandler), Is.True);
                var remove = fullMap.Find("Рабочая область/Заголовок/Удалить метку").GetComponent<Button>();
                Assert.That(remove.interactable, Is.True);
                remove.onClick.Invoke();
                Assert.That(remove.interactable, Is.False);
                fullMap.Find("Рабочая область/Заголовок/Закрыть").GetComponent<Button>().onClick.Invoke();
                // Story 003: «Журнал и вызовы» is tower B only; tower A opens the log from its menu item «Журнал».
                (GameObject.Find("Диспетчерская") ?? GameObject.Find("Журнал")).GetComponent<Button>().onClick.Invoke();
                yield return null;
                var dispatchGroup = GameObject.Find("Observation-Panel").GetComponent<CanvasGroup>();
                Assert.That(dispatchGroup.GetComponentInParent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(dispatchGroup.interactable, Is.True);
                ExecuteEvents.Execute(GameObject.Find("Teams tab"), click, ExecuteEvents.pointerClickHandler);
                var secondFireTeam = GameObject.Find("Team row 2").GetComponent<Button>();
                Assert.That(secondFireTeam.GetComponentInChildren<Text>().text, Does.Contain("Пожарные 02"));
                ExecuteEvents.Execute(secondFireTeam.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(secondFireTeam.GetComponentInChildren<Text>().text, Does.Contain("✓"));
                var southSignal = GameObject.Find("Reserve-Signals").transform.Find("sector-south");
                Assert.That(southSignal.Find("Urgent").gameObject.activeInHierarchy, Is.True);
                var locate = GameObject.Find("Locate Incident-Button").GetComponent<Button>();
                Assert.That(locate.interactable, Is.True);
                Assert.That(ExecuteEvents.Execute(locate.gameObject, click, ExecuteEvents.pointerClickHandler), Is.True);
                var camera = root.GetComponent<ObservationCameraController>();
                Assert.That(camera.IsTransitioning, Is.True, "Locate Incident did not start the camera rotation.");
                var deadline = Time.realtimeSinceStartupAsDouble + 3.0;
                while (camera.IsTransitioning && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                }
                Assert.That(camera.CurrentDirection, Is.EqualTo(ObservationDirection.South));

                ExecuteEvents.Execute(GameObject.Find("Calls tab"), click, ExecuteEvents.pointerClickHandler);
                var board = GameObject.Find("Incidents-Label").GetComponent<Text>();
                root.IncidentService.Advance(System.TimeSpan.FromSeconds(17), System.TimeSpan.FromSeconds(30));
                Assert.That(board.text, Does.Contain("Осталось 13 с"));
                var radioTab = GameObject.Find("Radio tab");
                ExecuteEvents.Execute(radioTab, click, ExecuteEvents.pointerClickHandler);
                Assert.That(GameObject.Find("Dispatch calls"), Is.Null);
                var requestHelp = GameObject.Find("Request Help-Button").GetComponent<Button>();
                ExecuteEvents.Execute(requestHelp.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(radioTab.GetComponentInChildren<Text>().text, Is.EqualTo("Связь (1)"));
                Assert.That(requestHelp.interactable, Is.False);
                var dispatch = GameObject.Find("Dispatch Next-Button").GetComponent<Button>();
                ExecuteEvents.Execute(dispatch.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(root.Incidents.GetIncident("demo-fire").AssignedUnitId, Is.EqualTo("north-fire-02"));
                Assert.That(southSignal.Find("Urgent").gameObject.activeInHierarchy, Is.False);
                Assert.That(southSignal.Find("Dispatched").gameObject.activeInHierarchy, Is.True);
                Assert.That(requestHelp.interactable, Is.True, "A local dispatch must clear the obsolete request.");
                var southTower = GameObject.Find("South Tower-Button").GetComponent<Button>();
                ExecuteEvents.Execute(southTower.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(GameObject.Find("Accept Help-Button").GetComponent<Button>().interactable, Is.False);
                var northTower = GameObject.Find("North Tower-Button").GetComponent<Button>();
                ExecuteEvents.Execute(northTower.gameObject, click, ExecuteEvents.pointerClickHandler);
                var complete = GameObject.Find("Complete Patrol-Button").GetComponent<Button>();
                Assert.That(complete.interactable, Is.False);
                ExecuteEvents.Execute(complete.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(southSignal.Find("Dispatched").gameObject.activeInHierarchy, Is.True);
                root.IncidentService.Advance(System.TimeSpan.FromSeconds(13), System.TimeSpan.FromSeconds(30));
                Assert.That(complete.interactable, Is.False);
                Assert.That(board.text, Does.Contain("Через 1 с"));
                Assert.That(board.text, Does.Contain("ПРОСРОЧЕН"));
                root.IncidentService.Advance(System.TimeSpan.FromSeconds(1), System.TimeSpan.FromSeconds(30));
                Assert.That(complete.interactable, Is.True);
                ExecuteEvents.Execute(complete.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(southSignal.Find("Dispatched").gameObject.activeInHierarchy, Is.False);

                root.GetComponent<WorldAutoSaveController>().enabled = false;
                var finish = GameObject.Find("Finish Shift-Button").GetComponent<Button>();
                Assert.That(finish.interactable, Is.True);
                ExecuteEvents.Execute(finish.gameObject, click, ExecuteEvents.pointerClickHandler);
                Assert.That(root.Session.State, Is.EqualTo(GameSessionState.Finished));
                Assert.That(GameObject.Find("Outcome-Label").GetComponent<Text>().text, Does.Contain("Late: 2"));
                Assert.That(start.GetComponentInChildren<Text>().text, Is.EqualTo("Новая смена"));
                Assert.That(start.interactable, Is.True);
            }
            finally
            {
                unload = SceneManager.UnloadSceneAsync(scene);
            }

            yield return unload;
        }

        [UnityTest]
        public IEnumerator CompletePatrolOnlyResolvesDirectAssignmentsForSelectedTower()
        {
            var runtimeObject = new GameObject("PatrolRuntime-Test");
            var panelObject = new GameObject("PatrolPanel-Test", typeof(RectTransform));
            panelObject.SetActive(false);
            try
            {
                var root = runtimeObject.AddComponent<GameCompositionRoot>();
                var panel = panelObject.AddComponent<SituationPanelController>();
                var completePatrol = AddPanelControl<Button>(panel, "completePatrolButton");
                var completeHelp = AddPanelControl<Button>(panel, "completeHelpButton");
                var selectNorth = AddPanelControl<Button>(panel, "northTowerButton");
                selectNorth.targetGraphic = selectNorth.gameObject.AddComponent<Image>();
                var selectSouth = AddPanelControl<Button>(panel, "southTowerButton");
                selectSouth.targetGraphic = selectSouth.gameObject.AddComponent<Image>();
                var situation = AddPanelControl<Text>(panel, "situationLabel");
                panelObject.SetActive(true);

                Assert.That(completePatrol.interactable, Is.False);
                root.SessionService.Start();
                root.IncidentService.ReportFromTower(TowerId.North, "direct", "sector-north", IncidentType.LostTourist);
                root.IncidentService.AssignNextAvailableUnit(TowerId.North, "north-search-01");
                root.IncidentService.ReportFromTower(TowerId.South, "assisted", "sector-south", IncidentType.Fire);
                root.AssistanceService.Request("help", TowerId.North, TowerId.South, "assisted");
                root.AssistanceService.Accept("help", "south-fire-01");

                selectSouth.onClick.Invoke();
                Assert.That(completePatrol.interactable, Is.False);
                Assert.That(completeHelp.interactable, Is.False);
                completeHelp.onClick.Invoke();
                completePatrol.onClick.Invoke();
                Assert.That(root.Incidents.GetIncident("direct").Status, Is.EqualTo(IncidentStatus.Assigned));
                Assert.That(root.Incidents.GetIncident("assisted").Status, Is.EqualTo(IncidentStatus.Assigned));
                root.IncidentService.Advance(System.TimeSpan.FromSeconds(8), System.TimeSpan.FromSeconds(30));

                selectNorth.onClick.Invoke();
                Assert.That(completePatrol.interactable, Is.True);
                completePatrol.onClick.Invoke();
                Assert.That(root.Incidents.GetIncident("direct").Status, Is.EqualTo(IncidentStatus.Resolved));
                Assert.That(root.Patrols.Get("north-search-01").Status, Is.EqualTo(PatrolUnitStatus.Available));
                Assert.That(situation.text, Does.Contain("Свободно бригад · 8"));
                Assert.That(situation.text, Does.Contain("Северные болота: <color=#7BE495>Спокойно</color>"));
                Assert.That(completePatrol.interactable, Is.False);

                selectSouth.onClick.Invoke();
                Assert.That(completeHelp.interactable, Is.True);
                completeHelp.onClick.Invoke();
                Assert.That(root.Incidents.GetIncident("assisted").Status, Is.EqualTo(IncidentStatus.Resolved));

                yield return null;
            }
            finally
            {
                Object.Destroy(panelObject);
                Object.Destroy(runtimeObject);
            }
        }

        private static T AddPanelControl<T>(SituationPanelController panel, string fieldName) where T : Component
        {
            var controlObject = new GameObject(fieldName, typeof(RectTransform));
            controlObject.transform.SetParent(panel.transform, false);
            var control = controlObject.AddComponent<T>();
            typeof(SituationPanelController)
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(panel, control);
            return control;
        }

        [UnityTest]
        public IEnumerator StartingShiftAfterRestoreKeepsExistingDemoIncidentAndSeedsMissingOne()
        {
            var runtimeObject = new GameObject("RestoredShift-Test");
            try
            {
                var root = runtimeObject.AddComponent<GameCompositionRoot>();
                // Older saves could contain a ranger assigned to a fire before the specialist roster existed.
                var legacyRoster = new PatrolRoster();
                legacyRoster.Add(new PatrolUnit("south-ranger-01", TowerId.South, PatrolUnitType.Ranger));
                legacyRoster.Add(new PatrolUnit("north-ranger-01", TowerId.North, PatrolUnitType.Ranger));
                legacyRoster.Add(new PatrolUnit("north-maintenance-01", TowerId.North, PatrolUnitType.Maintenance));
                var legacySectors = new SectorRegistry();
                legacySectors.Add(root.Sectors.Get("sector-north"));
                legacySectors.Add(root.Sectors.Get("sector-south"));
                legacySectors.Add(root.Sectors.Get("sector-border"));
                var legacyIncidents = new IncidentCoordinator(legacyRoster, legacySectors);
                var legacyFire = new Incident("demo-fire", "sector-south", IncidentType.Fire);
                legacyIncidents.ReportFromTower(TowerId.South, legacyFire);
                legacyIncidents.AssignUnit(legacyFire.Id, "south-ranger-01");
                legacySectors.Get("sector-south").RestoreCondition(SectorCondition.Critical);
                root.RestoreWorld(new WorldSnapshotService(legacySectors, legacyIncidents, legacyRoster).Capture());
                Assert.That(root.Sectors.Sectors, Has.Count.EqualTo(9));
                Assert.That(root.Sectors.Get("sector-south").Condition, Is.EqualTo(SectorCondition.Critical));
                Assert.That(root.Sectors.Get("east-camp").Condition, Is.EqualTo(SectorCondition.Stable));
                runtimeObject.AddComponent<PrototypeScenarioSeeder>();

                root.SessionService.Start();
                yield return null;

                Assert.That(root.Session.State, Is.EqualTo(GameSessionState.Running));
                Assert.That(root.IncidentService.Incidents, Has.Count.EqualTo(2));
                Assert.That(root.Incidents.GetIncident(legacyFire.Id).AssignedUnitId, Is.EqualTo("south-ranger-01"));
                Assert.That(root.Patrols.Get("south-fire-01").Status, Is.EqualTo(PatrolUnitStatus.Available));
                Assert.That(root.Incidents.GetIncident("demo-lost-tourist").Status, Is.EqualTo(IncidentStatus.Reported));
            }
            finally
            {
                Object.Destroy(runtimeObject);
            }
        }

        [UnityTest]
        public IEnumerator CompositionRootBuildsRuntimeServices()
        {
            var gameObject = new GameObject("CompositionRoot-Test");
            var root = gameObject.AddComponent<GameCompositionRoot>();
            gameObject.AddComponent<IncidentSimulationController>();
            gameObject.AddComponent<WorldAutoSaveController>();

            yield return null;

            Assert.That(root.Session, Is.Not.Null);
            Assert.That(root.Sectors, Is.Not.Null);
            Assert.That(root.Patrols, Is.Not.Null);
            Assert.That(root.Incidents, Is.Not.Null);
            Assert.That(root.IncidentService, Is.Not.Null);
            Assert.That(root.Assistance, Is.Not.Null);
            Assert.That(root.AssistanceService, Is.Not.Null);
            Assert.That(root.Commands, Is.Not.Null);
            Assert.That(root.CommandGateway, Is.Not.Null);
            Assert.That(root.CommandAudit, Is.Not.Null);
            Assert.That(root.CommandTransport, Is.Not.Null);
            Assert.That(root.CommandRateLimiter, Is.Not.Null);
            Assert.That(root.CommandSequences, Is.Not.Null);
            Assert.That(root.CommandFactory, Is.Not.Null);
            Assert.That(root.Commands, Is.Not.Null);
            Assert.That(root.SessionService, Is.Not.Null);
            Assert.That(root.SessionSnapshots, Is.Not.Null);
            Assert.That(root.WorldSnapshots, Is.Not.Null);
            Assert.That(root.ObservationService, Is.Not.Null);
            Assert.That(gameObject.GetComponent<ObservationCameraController>(), Is.Not.Null);
            Assert.That(gameObject.GetComponent<IncidentSimulationController>(), Is.Not.Null);
            Assert.That(gameObject.GetComponent<WorldAutoSaveController>(), Is.Not.Null);

            Object.Destroy(gameObject);
        }
    }
}
