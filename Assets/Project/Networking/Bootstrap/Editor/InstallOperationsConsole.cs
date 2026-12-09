using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    public static class InstallOperationsConsole
    {
        [MenuItem("The Last Watch/Install Operations Console")]
        public static void Install()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var root = Object.FindAnyObjectByType<GameCompositionRoot>();
            if (!root.TryGetComponent<OperationsConsole>(out var console))
                console = root.gameObject.AddComponent<OperationsConsole>();
            var fields = new SerializedObject(console);
            Set("root", root);
            Set("player", Object.FindAnyObjectByType<TowerPlayerController>());
            Set("startShift", GameObject.Find("Start Shift-Button").GetComponent<Button>());
            Set("shareCrew", System.Array.Find(Object.FindObjectsByType<Button>(FindObjectsInactive.Include),
                button => button.name == "Request Help-Button"));
            Set("surveillance", Object.FindAnyObjectByType<SurveillanceMonitor>());
            Set("drawer", Object.FindAnyObjectByType<DispatchDrawer>());
            Set("tracking", Object.FindAnyObjectByType<TowerTrackingNetwork>());
            Set("lighting", Object.FindAnyObjectByType<ReserveDayNight>());
            Set("weather", Object.FindAnyObjectByType<ReserveWeather>());
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var stations = Object.FindAnyObjectByType<DispatcherStations>();
            var coop = root.GetComponent<ReserveCoopSession>();
            Set("terrain", terrain);
            Set("infrastructure", InstallGates(root, terrain, stations, coop));
            Set("securityMonitorSurface", InstallSecurityMonitor());
            Set("reserveChart", AssetDatabase.LoadAssetAtPath<Texture>(
                "Assets/TheLastWatcher/Generated/Textures/NorthernValleys_SitePlan.asset"));
            Set("stations", Object.FindAnyObjectByType<DispatcherStations>());
            Set("observation", Object.FindAnyObjectByType<ObservationCameraController>());
            Set("coop", root.GetComponent<ReserveCoopSession>());
            Set("radio", root.GetComponent<DispatcherRadio>());
            fields.ApplyModifiedPropertiesWithoutUndo();
            foreach (var name in new[] { "Co-op button", "Dispatch visibility-Button", "Leave Desk-Button",
                "Camera power-Button", "CCTV-Button" })
            {
                var legacy = System.Array.Find(Object.FindObjectsByType<Button>(FindObjectsInactive.Include),
                    button => button.name == name);
                if (!legacy) continue;
                if (!legacy.TryGetComponent<CanvasGroup>(out var hidden)) hidden = legacy.gameObject.AddComponent<CanvasGroup>();
                hidden.alpha = 0;
                hidden.blocksRaycasts = false;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            void Set(string name, Object value)
            {
                if (!value) throw new System.InvalidOperationException($"Missing binding: {name}");
                fields.FindProperty(name).objectReferenceValue = value;
            }
        }
        private static RectTransform InstallSecurityMonitor()
        {
            var desk = GameObject.Find("South watchtower").transform.Find("Watch-Terminal");
            const string monitorName = "Coordinator security monitor";
            var existing = desk.Find(monitorName);
            if (existing) return (RectTransform)existing;
            var screen = new GameObject(monitorName, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var surface = screen.GetComponent<RectTransform>();
            surface.SetParent(desk, false);
            surface.localPosition = new Vector3(.53f, 1.84f, -.132f);
            surface.localScale = Vector3.one * .000742f;
            surface.sizeDelta = new Vector2(1280, 720);
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            return surface;
        }

        private static ReserveInfrastructure InstallGates(GameCompositionRoot root, Terrain terrain,
            DispatcherStations stations, ReserveCoopSession coop)
        {
            if (!root.TryGetComponent<ReserveInfrastructure>(out var infrastructure))
                infrastructure = root.gameObject.AddComponent<ReserveInfrastructure>();
            var fields = new SerializedObject(infrastructure);
            fields.FindProperty("stations").objectReferenceValue = stations;
            fields.FindProperty("coop").objectReferenceValue = coop;
            var arms = fields.FindProperty("arms");
            arms.arraySize = 2;

            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheLastWatcher/Generated/Materials/Paint_Orange.mat");
            var metal = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheLastWatcher/Generated/Materials/Watchtower_Graphite.mat");
            var sites = new[] { new Vector2(.87f,.84f), new Vector2(.14f,.68f) };
            for (var i = 0; i < sites.Length; i++)
            {
                var name = i == 0 ? "Reserve North Gate" : "Reserve West Gate";
                var gate = terrain.transform.parent.Find(name);
                if (!gate)
                {
                    gate = new GameObject(name).transform;
                    gate.SetParent(terrain.transform.parent, false);
                    var origin = terrain.GetPosition();
                    var size = terrain.terrainData.size;
                    var position = origin + new Vector3(sites[i].x * size.x, 0, sites[i].y * size.z);
                    position.y = origin.y + terrain.SampleHeight(position);
                    gate.position = position;
                    Part(gate, "Post left", new Vector3(-5.55f, .65f, 0), new Vector3(.35f, 1.4f, .35f), metal);
                    Part(gate, "Post right", new Vector3(5.55f, .65f, 0), new Vector3(.35f, 1.4f, .35f), metal);
                    var pivot = new GameObject("Gate arm").transform;
                    pivot.SetParent(gate, false);
                    pivot.localPosition = new Vector3(-5.4f, 1.2f, 0);
                    Part(pivot, "Barrier", new Vector3(5.4f, 0, 0), new Vector3(10.8f, .24f, .19f), paint);
                    for (var stripe = 1; stripe < 10; stripe += 2)
                    {
                        var marker = Part(pivot, "Stripe", new Vector3(stripe, 0, 0), new Vector3(.46f, .245f, .198f), metal);
                        Object.DestroyImmediate(marker.GetComponent<BoxCollider>());
                    }
                }
                arms.GetArrayElementAtIndex(i).objectReferenceValue = gate.Find("Gate arm");
            }
            fields.ApplyModifiedPropertiesWithoutUndo();
            return infrastructure;
        }

        private static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }
    }
}
