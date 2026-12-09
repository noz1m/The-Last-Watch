using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    public static class CompositionRootSmokeCheck
    {
        [MenuItem("The Last Watch/Validate Composition Root")]
        public static void Validate()
        {
            var rootType = typeof(GameCompositionRoot);
            var sessionControllerType = typeof(SessionController);
            var simulationControllerType = typeof(IncidentSimulationController);

            if (!typeof(MonoBehaviour).IsAssignableFrom(rootType))
            {
                Debug.LogError("GameCompositionRoot must inherit MonoBehaviour.");
                return;
            }

            if (!typeof(MonoBehaviour).IsAssignableFrom(sessionControllerType))
            {
                Debug.LogError("SessionController must inherit MonoBehaviour.");
                return;
            }

            if (!typeof(MonoBehaviour).IsAssignableFrom(simulationControllerType))
            {
                Debug.LogError("IncidentSimulationController must inherit MonoBehaviour.");
                return;
            }

            Debug.Log(
                "The Last Watch Composition Root smoke check passed. " +
                "Runtime services are created by GameCompositionRoot.Awake()."
            );
        }

        [MenuItem("The Last Watch/Create Bootstrap Object")]
        public static void CreateBootstrapObject()
        {
            var existingRoot = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>();
            if (existingRoot != null)
            {
                Selection.activeGameObject = existingRoot.gameObject;
                Debug.Log("The Last Watch bootstrap object already exists.");
                return;
            }

            var gameObject = new GameObject("TheLastWatch-Bootstrap");
            Undo.RegisterCreatedObjectUndo(gameObject, "Create The Last Watch Bootstrap");
            gameObject.AddComponent<GameCompositionRoot>();
            gameObject.AddComponent<SessionController>();
            gameObject.AddComponent<IncidentSimulationController>();
            gameObject.AddComponent<ObservationCameraController>();
            Selection.activeGameObject = gameObject;

            Debug.Log("The Last Watch bootstrap object was created in the active scene.");
        }

        [MenuItem("The Last Watch/Create Prototype Scene")]
        public static void CreatePrototypeScene()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );

            var bootstrap = new GameObject("TheLastWatch-Bootstrap");
            Undo.RegisterCreatedObjectUndo(bootstrap, "Create The Last Watch Bootstrap");
            bootstrap.AddComponent<GameCompositionRoot>();
            bootstrap.AddComponent<SessionController>();
            bootstrap.AddComponent<IncidentSimulationController>();
            bootstrap.AddComponent<PrototypeScenarioSeeder>();
            bootstrap.AddComponent<WorldAutoSaveController>();
            bootstrap.AddComponent<WorldAutoLoadController>();
            bootstrap.AddComponent<IncidentWaveController>();
            bootstrap.AddComponent<ObservationCameraController>();

            var cameraObject = new GameObject("Prototype-Camera");
            cameraObject.transform.position = new Vector3(0f, 2f, -8f);
            cameraObject.transform.rotation = Quaternion.identity;
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();

            var lightObject = new GameObject("Prototype-Key-Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;

            var room = CreateTowerRoomGeometry();
            CreateObservationPanel();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            PrototypePresentation.Apply(cameraObject.GetComponent<Camera>(), room,
                GameObject.Find("Observation-Panel").GetComponent<Image>());
            PrototypePresentation.ConfigureSurveillance(room);
            ConfigureIncidentPresentation(room);
            WatchtowerArtPass.Apply(cameraObject.GetComponent<Camera>(), room,
                GameObject.Find("Observation-Panel").GetComponent<Image>());
            TowerTraversalSetup.Apply(room, cameraObject.GetComponent<Camera>(),
                GameObject.Find("Observation-Canvas").GetComponent<Canvas>(),
                bootstrap.GetComponent<ObservationCameraController>());
            NightWatchStation.Apply(room, GameObject.Find("Observation-Canvas").GetComponent<Canvas>());
            CoopTowerSetup.Apply(bootstrap.GetComponent<GameCompositionRoot>(), room);

            ValidatePrototypeSceneObjects();
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AddPrototypeSceneToBuildSettings();
            Selection.activeGameObject = bootstrap;
            Debug.Log("The Last Watch prototype scene was created at " + scenePath + ".");
        }

        [MenuItem("The Last Watch/Validate Active Prototype Scene")]
        public static void ValidateActivePrototypeScene()
        {
            ValidatePrototypeSceneObjects();
            Debug.Log("The Last Watch prototype scene validation passed.");
        }

        [MenuItem("The Last Watch/Validate Prototype Scene Asset")]
        public static void ValidatePrototypeSceneAsset()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                throw new InvalidOperationException(
                    "Prototype scene asset was not found: " + scenePath
                );
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            ValidatePrototypeSceneObjects();
            Debug.Log("The Last Watch prototype scene asset validation passed.");
        }

        public static void UpdatePrototypePresentationAndBuild()
        {
            UpdatePrototypePresentation();
            BuildMacDemo();
        }

        public static void UpdatePrototypePresentation()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var room = GameObject.Find("Prototype-Tower-Room").transform;
            var panel = GameObject.Find("Observation-Panel").GetComponent<Image>();
            PrototypePresentation.Apply(GameObject.Find("Prototype-Camera").GetComponent<Camera>(), room, panel);
            PrototypePresentation.ConfigureSurveillance(room);
            ConfigureIncidentPresentation(room);
            WatchtowerArtPass.Apply(GameObject.Find("Prototype-Camera").GetComponent<Camera>(), room, panel);
            TowerTraversalSetup.Apply(room, GameObject.Find("Prototype-Camera").GetComponent<Camera>(),
                panel.GetComponentInParent<Canvas>(),
                UnityEngine.Object.FindAnyObjectByType<ObservationCameraController>());
            NightWatchStation.Apply(room, panel.GetComponentInParent<Canvas>());
            CoopTowerSetup.Apply(UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>(), room);
            ValidatePrototypeSceneObjects();
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new IOException("Could not save the updated prototype scene.");
            }
        }

        private static void ConfigureIncidentPresentation(Transform room)
        {
            var root = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>();
            PrototypePresentation.ConfigureSignals(root);
            var camera = new SerializedObject(root.GetComponent<ObservationCameraController>());
            camera.FindProperty("sceneCamera").objectReferenceValue = GameObject.Find("Prototype-Camera").GetComponent<Camera>();
            camera.FindProperty("northViewpoint").objectReferenceValue = room.Find("Viewpoint-North");
            camera.FindProperty("southViewpoint").objectReferenceValue = room.Find("Viewpoint-South");
            camera.FindProperty("eastViewpoint").objectReferenceValue = room.Find("Viewpoint-East");
            camera.FindProperty("westViewpoint").objectReferenceValue = room.Find("Viewpoint-West");
            camera.ApplyModifiedPropertiesWithoutUndo();
            var panel = UnityEngine.Object.FindAnyObjectByType<SituationPanelController>();
            var setup = new SerializedObject(panel);
            var locate = setup.FindProperty("locateIncidentButton");
            if (locate.objectReferenceValue == null)
            {
                var button = CreateSessionButton(panel.transform, "Locate Incident", 12f);
                var rect = button.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(12f, 205f);
                rect.sizeDelta = new Vector2(148f, 28f);
                var colors = button.colors;
                colors.normalColor = new Color(0.39f, 0.75f, 0.72f);
                colors.highlightedColor = new Color(0.57f, 0.87f, 0.81f);
                button.colors = colors;
                locate.objectReferenceValue = button;
            }

            var nextCall = setup.FindProperty("nextCallButton");
            if (nextCall.objectReferenceValue == null)
            {
                var button = CreateSessionButton(panel.transform, "Next Call", 172f);
                var rect = button.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(172f, 205f);
                rect.sizeDelta = new Vector2(112f, 28f);
                nextCall.objectReferenceValue = button;
            }

            var dispatch = (Button)setup.FindProperty("dispatchNextButton").objectReferenceValue;
            dispatch.GetComponentInChildren<Text>().text = "Dispatch";
            var transition = (RectTransform)panel.transform.Find("Transition-Label");
            transition.anchorMin = transition.anchorMax = transition.pivot = Vector2.zero;
            transition.anchoredPosition = new Vector2(296f, 205f);
            transition.sizeDelta = new Vector2(112f, 28f);
            var shiftLabel = (RectTransform)panel.transform.Find("Session-Label");
            shiftLabel.anchoredPosition = new Vector2(12f, -25f);
            setup.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("The Last Watch/Build macOS Demo")]
        public static void BuildMacDemo() =>
            BuildDesktop(BuildTarget.StandaloneOSX, "macOS", "The Last Watch Demo.app");

        public static void BuildMacProfiler()
        {
            var frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                BuildDesktop(BuildTarget.StandaloneOSX, "macOS Profile", "The Last Watch Profile.app", BuildOptions.Development);
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = frameTiming;
            }
        }

        [MenuItem("The Last Watch/Build macOS App To Desktop")]
        public static void BuildMacToDesktop()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX))
                throw new InvalidOperationException("Install Unity macOS Build Support for this editor.");

            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            var outputPath = Path.Combine(desktop, "The Last Watch.app");
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, true);
            else if (File.Exists(outputPath)) File.Delete(outputPath);

            ValidatePrototypeSceneAsset();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ReserveStartup.unity", scenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"macOS Desktop build result: {report.summary.result}");
            Debug.Log($"macOS Desktop build succeeded: {outputPath}");
        }

        /// <summary>
        /// Development macOS player for recording GPU pipeline-state traces (<c>-record-pso</c>); tracing is
        /// available in development players only. Output path: env RESERVE_PSO_BUILD or Builds/macOS-pso.
        /// </summary>
        public static void BuildMacPsoRecorder()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            var outputPath = Environment.GetEnvironmentVariable("RESERVE_PSO_BUILD");
            if (string.IsNullOrEmpty(outputPath)) outputPath = Path.Combine("Builds", "macOS-pso", "The Last Watch PSO.app");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ReserveStartup.unity", scenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"macOS PSO recorder build result: {report.summary.result}");
            Debug.Log($"macOS PSO recorder build succeeded: {outputPath}");
        }

        /// <summary>
        /// Release macOS player rendered at full Retina resolution, for measurement only: Retina support is switched
        /// on for this build and restored afterwards. Output path: env RESERVE_RETINA_BUILD.
        /// </summary>
        public static void BuildMacRetinaTest()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            var outputPath = Environment.GetEnvironmentVariable("RESERVE_RETINA_BUILD");
            if (string.IsNullOrEmpty(outputPath)) outputPath = Path.Combine("Builds", "macOS-retina", "The Last Watch Retina.app");
            var previous = PlayerSettings.macRetinaSupport;
            try
            {
                PlayerSettings.macRetinaSupport = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/ReserveStartup.unity", scenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.StrictMode
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"macOS Retina test build result: {report.summary.result}");
                Debug.Log($"macOS Retina test build succeeded: {outputPath}");
            }
            finally
            {
                PlayerSettings.macRetinaSupport = previous;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("The Last Watch/Build Windows (x64)")]
        public static void BuildWindowsDemo() =>
            BuildDesktop(BuildTarget.StandaloneWindows64, "Windows", "The Last Watch.exe");

        [MenuItem("The Last Watch/Build Linux (x64)")]
        public static void BuildLinuxDemo() =>
            BuildDesktop(BuildTarget.StandaloneLinux64, "Linux", "The Last Watch.x86_64");

        private static void BuildDesktop(BuildTarget target, string platform, string executable, BuildOptions extra = BuildOptions.None)
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"Install Unity {platform} Build Support for this editor.");
            var outputDirectory = Path.Combine("Builds", platform);
            var outputPath = Path.Combine(outputDirectory, executable);
            if (Directory.Exists(outputPath) || File.Exists(outputPath))
            {
                outputDirectory = Path.Combine(outputDirectory, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
                outputPath = Path.Combine(outputDirectory, executable);
            }

            ValidatePrototypeSceneAsset();
            Directory.CreateDirectory(outputDirectory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/ReserveStartup.unity", scenePath },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.StrictMode | extra
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{platform} demo build result: {report.summary.result}");
            Debug.Log($"{platform} demo build succeeded: {outputPath}");
        }

        [MenuItem("The Last Watch/Add Prototype Scene To Build Settings")]
        public static void AddPrototypeSceneToBuildSettings()
        {
            const string scenePath = "Assets/Scenes/LastWatchPrototype.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                Debug.LogError(
                    "Prototype scene was not found. Create it before adding it to Build Settings."
                );
                return;
            }

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var existing = scenes.Find(scene => scene.path == scenePath);

            if (existing == null)
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log("The Last Watch prototype scene was added to Build Settings.");
                return;
            }

            existing.enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("The Last Watch prototype scene is enabled in Build Settings.");
        }

        [MenuItem("The Last Watch/Validate Project Structure")]
        public static void ValidateProjectStructure()
        {
            var requiredAssets = new[]
            {
                "Assets/Project/Core/Domain/TheLastWatch.Core.Domain.asmdef",
                "Assets/Project/Core/Application/TheLastWatch.Core.Application.asmdef",
                "Assets/Project/Networking/Bootstrap/TheLastWatch.Bootstrap.asmdef",
                "Assets/Project/Networking/Bootstrap/GameCompositionRoot.cs",
                "Assets/Project/Networking/Bootstrap/SessionController.cs",
                "Assets/Project/Networking/Bootstrap/IncidentSimulationController.cs",
                "Assets/Project/Networking/Bootstrap/PrototypeScenarioSeeder.cs",
                "Assets/Project/Networking/Bootstrap/WorldAutoSaveController.cs",
                "Assets/Project/Networking/Bootstrap/WorldAutoLoadController.cs",
                "Assets/Project/Networking/Bootstrap/IncidentWaveController.cs"
            };

            foreach (var assetPath in requiredAssets)
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) == null)
                {
                    Debug.LogError("Required project asset is missing: " + assetPath);
                    return;
                }
            }

            Debug.Log("The Last Watch project structure validation passed.");
        }

        [MenuItem("The Last Watch/Run All Bootstrap Checks")]
        public static void RunAllBootstrapChecks()
        {
            ValidateProjectStructure();
            Validate();
            ValidatePrototypeSceneAsset();
            Debug.Log("The Last Watch bootstrap checks completed successfully.");
        }

        private static void ValidatePrototypeSceneObjects()
        {
            var root = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>();
            var sessionController = UnityEngine.Object.FindAnyObjectByType<SessionController>();
            var simulationController = UnityEngine.Object.FindAnyObjectByType<IncidentSimulationController>();
            var scenarioSeeder = UnityEngine.Object.FindAnyObjectByType<PrototypeScenarioSeeder>();
            var autoSaveController = UnityEngine.Object.FindAnyObjectByType<WorldAutoSaveController>();
            var autoLoadController = UnityEngine.Object.FindAnyObjectByType<WorldAutoLoadController>();
            var waveController = UnityEngine.Object.FindAnyObjectByType<IncidentWaveController>();
            var observationPanel = UnityEngine.Object.FindAnyObjectByType<ObservationPanelController>();
            var situationPanel = UnityEngine.Object.FindAnyObjectByType<SituationPanelController>();
            var camera = UnityEngine.Object.FindAnyObjectByType<Camera>();
            var light = UnityEngine.Object.FindAnyObjectByType<Light>();
            var inputModule = UnityEngine.Object.FindAnyObjectByType<InputSystemUIInputModule>();

            if (root == null || sessionController == null || simulationController == null ||
                scenarioSeeder == null || autoSaveController == null || autoLoadController == null ||
                waveController == null ||
                observationPanel == null || situationPanel == null ||
                camera == null || light == null || inputModule == null ||
                root.GetComponent<ReserveIncidentSignals>() == null ||
                UnityEngine.Object.FindAnyObjectByType<SurveillanceMonitor>() == null ||
                UnityEngine.Object.FindAnyObjectByType<TowerPlayerController>() == null)
            {
                throw new InvalidOperationException(
                    "Prototype scene requires bootstrap, simulation, UI input, camera and light."
                );
            }

            var completePatrolButton = new SerializedObject(situationPanel)
                .FindProperty("completePatrolButton").objectReferenceValue as Button;
            if (completePatrolButton == null || !completePatrolButton.transform.IsChildOf(situationPanel.transform))
            {
                throw new InvalidOperationException("Prototype scene requires a Complete Patrol button on the situation panel.");
            }

            if (new SerializedObject(situationPanel).FindProperty("locateIncidentButton").objectReferenceValue == null)
            {
                throw new InvalidOperationException("Prototype scene requires a Locate Incident button.");
            }

            if (new SerializedObject(situationPanel).FindProperty("nextCallButton").objectReferenceValue == null)
            {
                throw new InvalidOperationException("Prototype scene requires a Next Call button.");
            }

            foreach (var sceneRoot in situationPanel.gameObject.scene.GetRootGameObjects())
            {
                foreach (var node in sceneRoot.GetComponentsInChildren<Transform>(true))
                {
                    foreach (var component in node.GetComponents<Component>())
                    {
                        if (component == null)
                        {
                            throw new InvalidOperationException("Missing component on " + node.name);
                        }

                        var property = new SerializedObject(component).GetIterator();
                        while (property.Next(true))
                        {
                            if (property.propertyType == SerializedPropertyType.ObjectReference &&
                                property.objectReferenceEntityIdValue != EntityId.None &&
                                property.objectReferenceValue == null)
                            {
                                throw new InvalidOperationException(
                                    "Broken scene reference on " + node.name + "." + property.propertyPath);
                            }
                        }
                    }
                }
            }
        }

        private static Transform CreateTowerRoomGeometry()
        {
            var room = new GameObject("Prototype-Tower-Room");
            Undo.RegisterCreatedObjectUndo(room, "Create Prototype Tower Room");

            CreateBlock("Floor", room.transform, new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 10f));
            CreateBlock("Ceiling", room.transform, new Vector3(0f, 4f, 0f), new Vector3(10f, 0.2f, 10f));
            CreateWallWithWindow("North-Wall", room.transform, true, 5f);
            CreateWallWithWindow("South-Wall", room.transform, true, -5f);
            CreateWallWithWindow("East-Wall", room.transform, false, 5f);
            CreateWallWithWindow("West-Wall", room.transform, false, -5f);
            CreateWindowViewpoints(room.transform);
            CreateBlock("Dispatcher-Desk", room.transform, new Vector3(0f, 1f, -1f), new Vector3(3f, 0.2f, 1.2f));
            return room.transform;
        }

        private static void CreateBlock(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale
        )
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            Undo.RegisterCreatedObjectUndo(block, "Create " + name);
        }

        private static void CreateWallWithWindow(
            string name,
            Transform parent,
            bool horizontal,
            float wallCoordinate
        )
        {
            var wallLength = 10f;
            var wallHeight = 4f;
            var wallThickness = 0.2f;
            var windowLength = 3f;
            var windowBottom = 1f;
            var windowTop = 3f;
            var sideLength = (wallLength - windowLength) * 0.5f;

            if (horizontal)
            {
                CreateBlock(name + "-Left", parent, new Vector3(-3.5f, 2f, wallCoordinate), new Vector3(sideLength, wallHeight, wallThickness));
                CreateBlock(name + "-Right", parent, new Vector3(3.5f, 2f, wallCoordinate), new Vector3(sideLength, wallHeight, wallThickness));
                CreateBlock(name + "-Bottom", parent, new Vector3(0f, 0.5f, wallCoordinate), new Vector3(windowLength, windowBottom, wallThickness));
                CreateBlock(name + "-Top", parent, new Vector3(0f, 3.5f, wallCoordinate), new Vector3(windowLength, wallHeight - windowTop, wallThickness));
            }
            else
            {
                CreateBlock(name + "-Left", parent, new Vector3(wallCoordinate, 2f, -3.5f), new Vector3(wallThickness, wallHeight, sideLength));
                CreateBlock(name + "-Right", parent, new Vector3(wallCoordinate, 2f, 3.5f), new Vector3(wallThickness, wallHeight, sideLength));
                CreateBlock(name + "-Bottom", parent, new Vector3(wallCoordinate, 0.5f, 0f), new Vector3(wallThickness, windowBottom, windowLength));
                CreateBlock(name + "-Top", parent, new Vector3(wallCoordinate, 3.5f, 0f), new Vector3(wallThickness, wallHeight - windowTop, windowLength));
            }

            CreateBlock(name + "-Window-Sill", parent, horizontal
                ? new Vector3(0f, windowBottom, wallCoordinate - 0.12f)
                : new Vector3(wallCoordinate - 0.12f, windowBottom, 0f), horizontal
                ? new Vector3(windowLength, 0.1f, 0.25f)
                : new Vector3(0.25f, 0.1f, windowLength));
        }

        private static void CreateWindowViewpoints(Transform parent)
        {
            CreateViewpoint("Viewpoint-North", parent, new Vector3(0f, 2f, 1.8f), Quaternion.identity);
            CreateViewpoint("Viewpoint-South", parent, new Vector3(0f, 2f, -1.8f), Quaternion.Euler(0f, 180f, 0f));
            CreateViewpoint("Viewpoint-East", parent, new Vector3(1.8f, 2f, 0f), Quaternion.Euler(0f, 90f, 0f));
            CreateViewpoint("Viewpoint-West", parent, new Vector3(-1.8f, 2f, 0f), Quaternion.Euler(0f, -90f, 0f));
        }

        private static void CreateViewpoint(
            string name,
            Transform parent,
            Vector3 position,
            Quaternion rotation
        )
        {
            var viewpoint = new GameObject(name);
            viewpoint.transform.SetParent(parent);
            viewpoint.transform.localPosition = position;
            viewpoint.transform.localRotation = rotation;
            Undo.RegisterCreatedObjectUndo(viewpoint, "Create " + name);
        }

        private static void CreateObservationPanel()
        {
            var canvasObject = new GameObject(
                "Observation-Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Observation Canvas");
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var panelObject = new GameObject("Observation-Panel", typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(canvasObject.transform, false);
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 0f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.anchoredPosition = new Vector2(24f, 24f);
            panelRect.sizeDelta = new Vector2(740f, 280f);
            panelObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
            var controller = panelObject.AddComponent<ObservationPanelController>();
            var directionLabel = CreateDirectionLabel(panelObject.transform);
            var sessionLabel = CreateSessionLabel(panelObject.transform);
            var transitionLabel = CreateTransitionLabel(panelObject.transform);
            var startButton = CreateSessionButton(panelObject.transform, "Start Shift", 12f);
            var finishButton = CreateSessionButton(panelObject.transform, "Finish Shift", 112f);
            var situationLabel = CreateSituationLabel(panelObject.transform);
            var incidentsLabel = CreateIncidentsLabel(panelObject.transform);
            var assistanceLabel = CreateAssistanceLabel(panelObject.transform);
            var situationController = panelObject.AddComponent<SituationPanelController>();
            var notificationSource = panelObject.AddComponent<AudioSource>();
            var notificationLabel = CreateNotificationLabel(canvasObject.transform);
            var actionHintLabel = CreateActionHintLabel(panelObject.transform);
            var outcomeLabel = CreateOutcomeLabel(panelObject.transform);
            var dispatchNextButton = CreateSessionButton(panelObject.transform, "Dispatch Next", 212f);
            var completePatrolButton = CreateSessionButton(panelObject.transform, "Complete Patrol", 282f);
            var completePatrolRect = completePatrolButton.GetComponent<RectTransform>();
            completePatrolRect.anchoredPosition = new Vector2(282f, 146f);
            completePatrolRect.sizeDelta = new Vector2(126f, 28f);
            completePatrolButton.GetComponentInChildren<Text>().color = new Color(0.12f, 0.16f, 0.18f);
            var requestHelpButton = CreateSessionButton(panelObject.transform, "Request Help", 312f);
            var acceptHelpButton = CreateSessionButton(panelObject.transform, "Accept Help", 12f);
            var completeHelpButton = CreateSessionButton(panelObject.transform, "Complete Help", 112f);
            acceptHelpButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(12f, 100f);
            completeHelpButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(112f, 100f);
            var northTowerButton = CreateSessionButton(panelObject.transform, "North Tower", 212f);
            var southTowerButton = CreateSessionButton(panelObject.transform, "South Tower", 312f);
            northTowerButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(212f, 100f);
            southTowerButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(312f, 100f);

            var buttons = new Button[4];
            buttons[0] = CreateObservationButton(panelObject.transform, "North", 0);
            buttons[1] = CreateObservationButton(panelObject.transform, "South", 1);
            buttons[2] = CreateObservationButton(panelObject.transform, "East", 2);
            buttons[3] = CreateObservationButton(panelObject.transform, "West", 3);
            AssignButtonFields(controller, buttons, directionLabel, sessionLabel, transitionLabel, startButton, finishButton);
            AssignSituationField(situationController, situationLabel, incidentsLabel, assistanceLabel, dispatchNextButton, completePatrolButton, requestHelpButton, acceptHelpButton, completeHelpButton, northTowerButton, southTowerButton, notificationSource, notificationLabel, actionHintLabel, outcomeLabel);
        }

        private static Button CreateObservationButton(Transform parent, string label, int index)
        {
            var buttonObject = new GameObject(label + "-Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(12f + index * 100f, 16f);
            rect.sizeDelta = new Vector2(88f, 40f);

            var textObject = new GameObject(label + "-Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            var text = textObject.GetComponent<Text>();
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.12f, 0.16f, 0.18f);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return buttonObject.GetComponent<Button>();
        }

        private static void AssignButtonFields(
            ObservationPanelController controller,
            Button[] buttons,
            Text directionLabel,
            Text sessionLabel,
            Text transitionLabel,
            Button startButton,
            Button finishButton
        )
        {
            var serializedObject = new SerializedObject(controller);
            serializedObject.FindProperty("northButton").objectReferenceValue = buttons[0];
            serializedObject.FindProperty("southButton").objectReferenceValue = buttons[1];
            serializedObject.FindProperty("eastButton").objectReferenceValue = buttons[2];
            serializedObject.FindProperty("westButton").objectReferenceValue = buttons[3];
            serializedObject.FindProperty("directionLabel").objectReferenceValue = directionLabel;
            serializedObject.FindProperty("sessionLabel").objectReferenceValue = sessionLabel;
            serializedObject.FindProperty("transitionLabel").objectReferenceValue = transitionLabel;
            serializedObject.FindProperty("startButton").objectReferenceValue = startButton;
            serializedObject.FindProperty("finishButton").objectReferenceValue = finishButton;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text CreateDirectionLabel(Transform parent)
        {
            var labelObject = new GameObject("Direction-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.text = "Viewing: North";
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -8f);
            rect.sizeDelta = new Vector2(396f, 24f);
            return label;
        }

        private static Text CreateSessionLabel(Transform parent)
        {
            var labelObject = new GameObject("Session-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.text = "Shift: NotStarted";
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -32f);
            rect.sizeDelta = new Vector2(396f, 24f);
            return label;
        }

        private static Text CreateTransitionLabel(Transform parent)
        {
            var labelObject = new GameObject("Transition-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.enabled = false;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -56f);
            rect.sizeDelta = new Vector2(396f, 24f);
            return label;
        }

        private static Button CreateSessionButton(Transform parent, string label, float x)
        {
            var button = CreateObservationButton(parent, label, 0);
            var rect = button.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(x, 58f);
            return button;
        }

        private static Text CreateSituationLabel(Transform parent)
        {
            var labelObject = new GameObject("Situation-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.UpperLeft;
            label.color = Color.white;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -24f);
            rect.sizeDelta = new Vector2(300f, 80f);
            return label;
        }

        private static Text CreateIncidentsLabel(Transform parent)
        {
            var labelObject = new GameObject("Incidents-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.UpperLeft;
            label.color = Color.white;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -112f);
            rect.sizeDelta = new Vector2(300f, 96f);
            return label;
        }

        private static Text CreateAssistanceLabel(Transform parent)
        {
            var labelObject = new GameObject("Assistance-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.UpperLeft;
            label.color = Color.white;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -212f);
            rect.sizeDelta = new Vector2(300f, 48f);
            return label;
        }

        private static Text CreateNotificationLabel(Transform parent)
        {
            var labelObject = new GameObject("Notification-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.35f, 0.25f);
            label.fontSize = 24;
            label.enabled = false;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(600f, 40f);
            return label;
        }

        private static Text CreateActionHintLabel(Transform parent)
        {
            var labelObject = new GameObject("Action-Hint-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleLeft;
            label.color = new Color(0.75f, 0.85f, 0.9f);
            label.fontSize = 12;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(12f, 150f);
            rect.sizeDelta = new Vector2(260f, 24f);
            return label;
        }

        private static Text CreateOutcomeLabel(Transform parent)
        {
            var labelObject = new GameObject("Outcome-Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var label = labelObject.GetComponent<Text>();
            label.alignment = TextAnchor.MiddleLeft;
            label.color = new Color(1f, 0.85f, 0.35f);
            label.fontSize = 13;
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(12f, 174f);
            rect.sizeDelta = new Vector2(390f, 24f);
            return label;
        }

        private static void AssignSituationField(
            SituationPanelController controller,
            Text situationLabel,
            Text incidentsLabel,
            Text assistanceLabel,
            Button dispatchNextButton,
            Button completePatrolButton,
            Button requestHelpButton,
            Button acceptHelpButton,
            Button completeHelpButton,
            Button northTowerButton,
            Button southTowerButton,
            AudioSource notificationSource,
            Text notificationLabel,
            Text actionHintLabel,
            Text outcomeLabel
        )
        {
            var serializedObject = new SerializedObject(controller);
            serializedObject.FindProperty("situationLabel").objectReferenceValue = situationLabel;
            serializedObject.FindProperty("incidentsLabel").objectReferenceValue = incidentsLabel;
            serializedObject.FindProperty("assistanceLabel").objectReferenceValue = assistanceLabel;
            serializedObject.FindProperty("dispatchNextButton").objectReferenceValue = dispatchNextButton;
            serializedObject.FindProperty("completePatrolButton").objectReferenceValue = completePatrolButton;
            serializedObject.FindProperty("requestHelpButton").objectReferenceValue = requestHelpButton;
            serializedObject.FindProperty("acceptHelpButton").objectReferenceValue = acceptHelpButton;
            serializedObject.FindProperty("completeHelpButton").objectReferenceValue = completeHelpButton;
            serializedObject.FindProperty("northTowerButton").objectReferenceValue = northTowerButton;
            serializedObject.FindProperty("southTowerButton").objectReferenceValue = southTowerButton;
            serializedObject.FindProperty("notificationSource").objectReferenceValue = notificationSource;
            serializedObject.FindProperty("notificationLabel").objectReferenceValue = notificationLabel;
            serializedObject.FindProperty("actionHintLabel").objectReferenceValue = actionHintLabel;
            serializedObject.FindProperty("outcomeLabel").objectReferenceValue = outcomeLabel;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
