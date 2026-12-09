using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class PrototypePresentation
    {
        private const string AssetFolder = "Assets/Settings/LastWatch";
        private const string VistaName = "Reserve-Landscape";
        private const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        private const string RendererTemplate =
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset";

        internal static void Apply(Camera camera, Transform room, Image panel)
        {
            if (!AssetDatabase.IsValidFolder(AssetFolder))
            {
                AssetDatabase.CreateFolder("Assets/Settings", "LastWatch");
            }

            ConfigureCamera(camera);
            panel.color = new Color(0.035f, 0.065f, 0.09f, 0.96f);
            panel.GetComponentInParent<CanvasScaler>().referenceResolution = new Vector2(1280f, 720f);

            var timber = Palette("Tower-Walls", 0x645042);
            var ceiling = Palette("Tower-Ceiling", 0x343137);
            var floor = Palette("Tower-Floor", 0x413a37);
            var trim = Palette("Tower-Trim", 0x9a7046);
            foreach (Transform part in room)
            {
                var renderer = part.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                renderer.sharedMaterial = renderer.name switch
                {
                    "Ceiling" => ceiling,
                    "Floor" => floor,
                    "Dispatcher-Desk" => trim,
                    _ => renderer.name.EndsWith("-Window-Sill", StringComparison.Ordinal) ? trim : timber
                };
            }

            if (GameObject.Find(VistaName) == null)
            {
                CreateLandscape();
            }
            ApplyDuskPalette();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.fogColor = ColorFromHex(0x344958);

            AssetDatabase.SaveAssets();
        }

        internal static void ConfigureSignals(GameCompositionRoot root)
        {
            if (root.GetComponent<ReserveIncidentSignals>() != null)
            {
                return;
            }

            var parent = new GameObject("Reserve-Signals").transform;
            var setup = new SerializedObject(root.gameObject.AddComponent<ReserveIncidentSignals>());
            var signals = setup.FindProperty("signals");
            signals.arraySize = 3;
            WriteSignal(signals.GetArrayElementAtIndex(0), "sector-north", ObservationDirection.North,
                new Vector3(0f, 6.6f, 22f), parent);
            WriteSignal(signals.GetArrayElementAtIndex(1), "sector-south", ObservationDirection.South,
                new Vector3(0f, 6.6f, -22f), parent);
            WriteSignal(signals.GetArrayElementAtIndex(2), "sector-border", ObservationDirection.East,
                new Vector3(22f, 6.6f, 0f), parent);
            setup.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        internal static void WriteSignal(SerializedProperty signal, string sector, ObservationDirection direction,
            Vector3 position, Transform parent)
        {
            var site = new GameObject(sector).transform;
            site.SetParent(parent, false);
            site.localPosition = position;
            signal.FindPropertyRelative("SectorId").stringValue = sector;
            signal.FindPropertyRelative("Direction").enumValueIndex = (int)direction;
            AddBeacon(signal, "Pending", site, Palette("Signal-Amber", 0xffc75c));
            AddBeacon(signal, "Urgent", site, Palette("Signal-Red", 0xff613e));
            AddBeacon(signal, "Dispatched", site, Palette("Signal-Blue", 0x58dbed));
        }

        private static void AddBeacon(SerializedProperty signal, string state, Transform site, Material material)
        {
            var beacon = new GameObject(state);
            beacon.transform.SetParent(site, false);
            Shape(PrimitiveType.Cube, "Lens", beacon.transform, Vector3.up * 0.55f, Vector3.one * 0.9f, material)
                .Rotate(0f, 45f, 45f);
            Shape(PrimitiveType.Cylinder, "Signal trace", beacon.transform, Vector3.down * 0.9f,
                new Vector3(0.17f, 0.85f, 0.17f), material);
            beacon.SetActive(false);
            signal.FindPropertyRelative(state).objectReferenceValue = beacon;
        }

        private static void ConfigureCamera(Camera camera)
        {
            var rendererPath = AssetFolder + "/ReserveForwardRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                var template = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererTemplate);
                if (template == null)
                {
                    throw new InvalidOperationException("The URP forward renderer template is missing.");
                }

                renderer = UnityEngine.Object.Instantiate(template);
                renderer.postProcessData = null;
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            var pipelineSettings = new SerializedObject(pipeline);
            var renderers = pipelineSettings.FindProperty("m_RendererDataList");
            var index = 0;
            while (index < renderers.arraySize &&
                   renderers.GetArrayElementAtIndex(index).objectReferenceValue != renderer)
            {
                index++;
            }

            if (index == renderers.arraySize)
            {
                renderers.InsertArrayElementAtIndex(index);
                renderers.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
                pipelineSettings.ApplyModifiedPropertiesWithoutUndo();
            }

            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.SetRenderer(index);
            cameraData.renderPostProcessing = false;
            cameraData.renderShadows = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ColorFromHex(0x344958);
            camera.farClipPlane = 175f;
        }

        private static void ApplyDuskPalette()
        {
            Palette("Reserve-Meadow", 0x263b39);
            Palette("Reserve-Water", 0x304854);
            Palette("Reserve-Ridge", 0x3a5058);
            Palette("Reserve-Bark", 0x38332d);
            Palette("Reserve-Evergreen", 0x233832);
            Palette("Reserve-Pine", 0x29423a);
        }

        internal static void ConfigureSurveillance(Transform room)
        {
            var terminalPosition = new Vector3(0.95f, 0f, 3.75f);
            var existingMonitor = room.GetComponentInChildren<SurveillanceMonitor>(true);
            if (existingMonitor != null)
            {
                existingMonitor.transform.localPosition = terminalPosition;
                return;
            }

            var terminal = new GameObject("Watch-Terminal").transform;
            terminal.SetParent(room, false);
            terminal.localPosition = terminalPosition;
            var cabinet = Palette("Console-Cabinet", 0x302e2a);
            var housing = Palette("Console-Housing", 0x47413b);
            var brass = Palette("Console-Lamp", 0xf2bb73);
            Shape(PrimitiveType.Cube, "Worktop", terminal, new Vector3(0f, 1.32f, 0f),
                new Vector3(1.35f, 0.11f, 0.62f), Palette("Console-Worktop", 0x9a7046, "Lit"));
            Shape(PrimitiveType.Cube, "Desk base", terminal, new Vector3(0f, 0.66f, 0.13f),
                new Vector3(1.08f, 1.28f, 0.32f), cabinet);
            Shape(PrimitiveType.Cube, "CRT housing", terminal, new Vector3(0f, 1.81f, 0f),
                new Vector3(0.96f, 0.68f, 0.42f), housing);
            Shape(PrimitiveType.Cube, "CRT bezel", terminal, new Vector3(0f, 1.81f, -0.235f),
                new Vector3(0.84f, 0.52f, 0.08f), cabinet);
            Shape(PrimitiveType.Quad, "Live CRT", terminal, new Vector3(0f, 1.81f, -0.279f),
                new Vector3(0.73f, 0.41f, 1f), housing);
            Shape(PrimitiveType.Cube, "Radio", terminal, new Vector3(0.63f, 1.51f, 0.03f),
                new Vector3(0.28f, 0.25f, 0.31f), cabinet);
            Shape(PrimitiveType.Cube, "Radio display", terminal, new Vector3(0.63f, 1.55f, -0.13f),
                new Vector3(0.13f, 0.032f, 0.012f), brass);
            Shape(PrimitiveType.Cylinder, "Lamp stem", terminal, new Vector3(-0.62f, 1.71f, 0.13f),
                new Vector3(0.04f, 0.35f, 0.04f), cabinet);
            Shape(PrimitiveType.Sphere, "Desk lamp", terminal, new Vector3(-0.62f, 2.09f, 0.13f),
                new Vector3(0.26f, 0.15f, 0.23f), brass);
            var lamp = new GameObject("Desk practical light", typeof(Light));
            lamp.transform.SetParent(terminal, false);
            lamp.transform.localPosition = new Vector3(-0.62f, 2.02f, -0.05f);
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = ColorFromHex(0xffbf73);
            light.range = 3.5f;
            light.intensity = 3f;

            var fixtures = new GameObject("Surveillance-Sites").transform;
            CreateSurveillanceSites(fixtures, brass);
            CreateFeedView(fixtures, "Dock mount", new Vector3(1.8f, 2f, 24f), new Vector3(0f, -0.45f, 35f));
            CreateFeedView(fixtures, "Post mount", new Vector3(-4f, 3.5f, -17f), new Vector3(1f, 0.1f, -26f));
            var feedCamera = new GameObject("Reserve-CCTV-Camera", typeof(Camera)).GetComponent<Camera>();
            feedCamera.transform.SetParent(fixtures, false);
            ConfigureCamera(feedCamera);
            feedCamera.enabled = false;
            feedCamera.fieldOfView = 56f;
            feedCamera.allowHDR = false;
            feedCamera.GetUniversalAdditionalCameraData().allowXRRendering = false;

            terminal.gameObject.AddComponent<SurveillanceMonitor>();
        }

        private static Transform CreateFeedView(Transform parent, string name, Vector3 position, Vector3 lookAt)
        {
            var viewpoint = new GameObject(name).transform;
            viewpoint.SetParent(parent, false);
            viewpoint.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position));
            return viewpoint;
        }

        private static void CreateSurveillanceSites(Transform root, Material brass)
        {
            var timber = Palette("Dock-Timber", 0x57473d);
            var lightMetal = Palette("Post-Paint", 0x495953);
            for (var i = 0; i < 27; i++)
            {
                var z = 24f + i * 0.46f;
                Shape(PrimitiveType.Cube, "Dock board", root, new Vector3(0f, -1.05f, z),
                    new Vector3(2.7f, 0.13f, 0.43f), timber);
            }
            for (var z = 24; z <= 36; z += 3)
            {
                foreach (var x in new[] { -1.19f, 1.19f })
                {
                    Shape(PrimitiveType.Cube, "Dock pile", root, new Vector3(x, -0.9f, z),
                        new Vector3(0.17f, 1.35f, 0.17f), timber);
                }
            }
            Shape(PrimitiveType.Cylinder, "Dock lamp pole", root, new Vector3(-1.25f, 0.25f, 33f),
                new Vector3(0.09f, 1.3f, 0.09f), timber);
            Shape(PrimitiveType.Cube, "Dock lamp lens", root, new Vector3(-1.03f, 1.61f, 33f),
                new Vector3(0.48f, 0.12f, 0.3f), brass);
            Shape(PrimitiveType.Cube, "Ranger shack", root, new Vector3(1f, 0f, -26f),
                new Vector3(3.6f, 3.2f, 2.8f), lightMetal);
            Shape(PrimitiveType.Cube, "Ranger shack roof", root, new Vector3(1f, 1.72f, -26f),
                new Vector3(4.05f, 0.22f, 3.2f), timber);
            Shape(PrimitiveType.Cube, "Ranger window", root, new Vector3(1f, 0.62f, -24.58f),
                new Vector3(1.4f, 0.83f, 0.04f), brass);
        }

        private static void CreateLandscape()
        {
            var landscape = new GameObject(VistaName).transform;
            var meadow = Palette("Reserve-Meadow", 0x3b5745);
            var water = Palette("Reserve-Water", 0x4b7280);
            var distantRidge = Palette("Reserve-Ridge", 0x52686c);
            var bark = Palette("Reserve-Bark", 0x4e4638);
            var evergreen = Palette("Reserve-Evergreen", 0x254538);
            var pine = Palette("Reserve-Pine", 0x335541);

            Shape(PrimitiveType.Cube, "Meadow", landscape, new Vector3(0f, -2f, 0f),
                new Vector3(240f, 0.8f, 240f), meadow);
            Shape(PrimitiveType.Cube, "Wetlands", landscape, new Vector3(-15f, -1.56f, 39f),
                new Vector3(51f, 0.1f, 18f), water).Rotate(0f, -15f, 0f);

            var random = new System.Random(637);
            for (var index = 0; index < 48; index++)
            {
                var angle = (index + (float)random.NextDouble()) * Mathf.PI * 2f / 48f;
                var distance = 9f + (float)random.NextDouble() * 30f;
                var height = 3.4f + (float)random.NextDouble() * 4.2f;
                var basePosition = new Vector3(Mathf.Cos(angle) * distance, -1.6f, Mathf.Sin(angle) * distance);
                Shape(PrimitiveType.Cylinder, "Trunk", landscape, basePosition + Vector3.up * height * 0.28f,
                    new Vector3(0.35f, height * 0.28f, 0.35f), bark);
                Shape(PrimitiveType.Sphere, "Canopy", landscape, basePosition + Vector3.up * height * 0.67f,
                    new Vector3(height * 0.43f, height * 0.67f, height * 0.43f), index % 2 == 0 ? evergreen : pine);
            }

            for (var index = 0; index < 14; index++)
            {
                var angle = index * Mathf.PI * 2f / 14f;
                Shape(PrimitiveType.Sphere, "Distant ridge", landscape,
                    new Vector3(Mathf.Cos(angle) * 78f, -5f, Mathf.Sin(angle) * 78f),
                    new Vector3(45f, 19f + (index % 4) * 5f, 38f), distantRidge);
            }
        }

        private static Transform Shape(PrimitiveType kind, string name, Transform parent,
            Vector3 position, Vector3 scale, Material material)
        {
            var shape = GameObject.CreatePrimitive(kind);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape.transform;
        }

        private static Material Palette(string name, int rgb, string shaderName = "Unlit")
        {
            var path = AssetFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/" + shaderName);
                if (shader == null)
                {
                    throw new InvalidOperationException("The URP " + shaderName + " shader is missing.");
                }

                material = new Material(shader) { name = name };
                material.SetColor("_BaseColor", ColorFromHex(rgb));
                AssetDatabase.CreateAsset(material, path);
            }

            var color = ColorFromHex(rgb);
            if (material.GetColor("_BaseColor") != color)
            {
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        private static Color ColorFromHex(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }
}
