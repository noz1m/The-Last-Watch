using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static TheLastWatch.Networking.Bootstrap.Editor.NightWatchStation;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class CoopTowerSetup
    {
        private static readonly Vector3 SouthOffset = new Vector3(30f, 0f, -29f);
        private static readonly Color Surface = new Color32(15, 23, 28, 247);
        private static readonly Color Ink = new Color32(220, 235, 235, 255);
        private static readonly Color ButtonFill = new Color32(36, 58, 60, 255);

        internal static void Apply(GameCompositionRoot root, Transform north)
        {
            var world = ReplaceGroup(root.transform, "South station");
            var approach = GameObject.Find("Tower approach").transform;
            ImproveTower(north, approach);
            var south = Object.Instantiate(north, world);
            south.name = "South watchtower";
            south.position = north.position + SouthOffset;
            Object.DestroyImmediate(south.GetComponentInChildren<SurveillanceMonitor>());
            var stairs = Object.Instantiate(approach, world);
            stairs.name = "South tower stairs";
            stairs.position = approach.position + SouthOffset;

            var original = north.GetComponentInChildren<SurveillanceMonitor>();
            var southDesk = south.Find("Watch-Terminal/Desk feeds");
            var display = new SerializedObject(original);
            display.FindProperty("southDesk").objectReferenceValue = southDesk.gameObject;
            southDesk.gameObject.SetActive(false);
            display.ApplyModifiedPropertiesWithoutUndo();

            var local = Object.FindAnyObjectByType<TowerPlayerController>();
            var partner = Object.Instantiate(local.transform.Find("Explorer model").gameObject, world);
            partner.name = "Partner ranger";
            partner.SetActive(false);
            if (!root.TryGetComponent<ReserveCoopSession>(out var session)) session = root.gameObject.AddComponent<ReserveCoopSession>();
            var setup = new SerializedObject(session);
            Bind(setup, "southTower", south);
            Bind(setup, "player", local);
            Bind(setup, "partnerModel", partner);
            Bind(setup, "controller", Object.FindAnyObjectByType<SituationPanelController>());
            setup.ApplyModifiedPropertiesWithoutUndo();
            BuildMenu(GameObject.Find("Observation-Canvas").transform, session);
            ImproveGround();
            AssetDatabase.SaveAssets();
        }

        private static void ImproveTower(Transform tower, Transform approach)
        {
            var exterior = ReplaceGroup(tower, "Tower roof and fixtures");
            var roof = Finish("Tower-SeamedRoof", new Color32(49, 54, 55, 255), 0.58f);
            var beam = Finish("Tower-ExteriorIron", new Color32(49, 53, 50, 255), 0.29f);
            var light = Finish("Tower-PathGlass", new Color32(237, 188, 123, 255), 0.3f, new Color(1.15f, 0.60f, 0.24f));
            foreach (var side in new[] { -1f, 1f })
            {
                var section = Part(exterior, "Standing seam roof", new Vector3(side * 2.81f, 4.57f, 0f),
                    new Vector3(5.94f, 0.16f, 11.45f), roof);
                section.localRotation = Quaternion.Euler(0f, 0f, -side * 17f);
                for (var index = 1; index <= 8; index++)
                {
                    var x = side * index * 0.65f;
                    Part(exterior, "Raised roof seam", new Vector3(x, 5.51f - Mathf.Abs(x) * 0.306f, 0f),
                        new Vector3(0.027f, 0.034f, 11.38f), beam);
                }
                Part(exterior, "Eave gutter", new Vector3(side * 5.65f, 3.8f, 0f),
                    new Vector3(0.17f, 0.20f, 11.6f), beam);
            }
            Part(exterior, "Ridge cap", new Vector3(0f, 5.46f, 0f), new Vector3(0.26f, 0.12f, 11.51f), beam);
            var service = ReplaceGroup(approach, "Access lighting");
            Part(service, "Stair door sconce", new Vector3(4.18f, 7.83f, -5.19f),
                new Vector3(0.21f, 0.09f, 0.25f), light);
            LightAt(service, "Landing light", new Vector3(4.07f, 7.69f, -5.5f), new Color32(255, 190, 132, 255), 3.2f, 4.5f);
            Part(service, "Lower landing post", new Vector3(4.36f, -0.39f, -23.62f),
                new Vector3(0.13f, 2.42f, 0.13f), beam).gameObject.AddComponent<BoxCollider>();
            Part(service, "Lower landing lens", new Vector3(4.27f, 0.82f, -23.62f), new Vector3(0.31f, 0.09f, 0.19f), light);
            LightAt(service, "Path pool", new Vector3(4.22f, 0.61f, -23.62f), new Color32(255, 202, 143, 255), 5f, 7f);
        }

        private static void ImproveGround()
        {
            const string path = "Assets/Settings/LastWatch/Reserve-ForestFloorDetail.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                const int size = 256;
                texture = new Texture2D(size, size, TextureFormat.RGB24, true)
                {
                    name = "Reserve forest floor",
                    anisoLevel = 8,
                    wrapMode = TextureWrapMode.Repeat
                };
                var pixels = new Color32[size * size];
                var random = new System.Random(273);
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var patch = Mathf.PerlinNoise(x / 24f, y / 29f);
                    var litter = Mathf.PerlinNoise(12.15f + x * 0.31f, y * 0.46f);
                    var shade = 0.55f + patch * 0.26f + litter * 0.12f + (float)random.NextDouble() * 0.07f;
                    pixels[y * size + x] = new Color(shade, shade * 0.99f, shade * 0.89f);
                }
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                AssetDatabase.CreateAsset(texture, path);
            }
            var terrain = Finish("Reserve-ForestFloor", new Color32(102, 112, 96, 255), 0.34f);
            terrain.SetTexture("_BaseMap", texture);
            terrain.SetTextureScale("_BaseMap", new Vector2(29f, 29f));
            var reserve = GameObject.Find("Reserve-Landscape").transform;
            reserve.Find("Meadow").GetComponent<MeshRenderer>().sharedMaterial = terrain;
        }

        private static void BuildMenu(Transform canvas, ReserveCoopSession session)
        {
            var old = canvas.Find("Co-op UI");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Co-op UI", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var open = Button(root, "Co-op", 24, -18, 178, 34, out var caption);
            var card = Widget<Image>(root, "Co-op menu", 24, -62, 360, 204);
            card.color = Surface;
            Label(card.transform, "Title", "Two-tower co-op", 15, -9, 250, 28, 18, TextAnchor.MiddleLeft);
            var close = Button(card.transform, "Close", 289, -10, 55, 27, out _);
            var status = Label(card.transform, "Connection status", "", 15, -46, 329, 45, 14, TextAnchor.UpperLeft);
            var address = Input(card.transform, "Host IPv4 address", 15, -97, 207, InputField.ContentType.Standard, 15);
            var invite = Input(card.transform, "Invite code", 230, -97, 114, InputField.ContentType.IntegerNumber, 6);
            var host = Button(card.transform, "Host", 15, -148, 99, 34, out _);
            var join = Button(card.transform, "Join", 129, -148, 100, 34, out _);
            var leave = Button(card.transform, "Leave", 245, -148, 99, 34, out _);
            var setup = new SerializedObject(root.gameObject.AddComponent<CoopPanel>());
            Bind(setup, "session", session);
            Bind(setup, "menu", card.gameObject);
            Bind(setup, "open", open);
            Bind(setup, "close", close);
            Bind(setup, "host", host);
            Bind(setup, "join", join);
            Bind(setup, "leave", leave);
            Bind(setup, "address", address);
            Bind(setup, "invite", invite);
            Bind(setup, "status", status);
            Bind(setup, "caption", caption);
            setup.ApplyModifiedPropertiesWithoutUndo();
            card.gameObject.SetActive(false);
        }

        private static InputField Input(Transform parent, string name, int x, int y, int width,
            InputField.ContentType type, int limit)
        {
            var panel = Widget<Image>(parent, name, x, y, width, 34);
            panel.color = new Color32(36, 47, 53, 255);
            var input = panel.gameObject.AddComponent<InputField>();
            input.targetGraphic = panel;
            input.contentType = type;
            input.characterLimit = limit;
            input.textComponent = Label(panel.transform, "Input", "", 8, 0, width - 16, 34, 14, TextAnchor.MiddleLeft);
            var placeholder = Label(panel.transform, "Placeholder", name, 8, 0, width - 16, 34, 14, TextAnchor.MiddleLeft);
            placeholder.color = new Color32(151, 173, 180, 255);
            input.placeholder = placeholder;
            return input;
        }

        private static Button Button(Transform parent, string name, int x, int y, int width, int height, out Text caption)
        {
            var image = Widget<Image>(parent, name + " button", x, y, width, height);
            image.color = ButtonFill;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            caption = Label(image.transform, "Caption", name, 0, 0, width, height, 14, TextAnchor.MiddleCenter);
            return button;
        }

        private static Text Label(Transform parent, string name, string text, int x, int y, int width, int height,
            int size, TextAnchor anchor)
        {
            var label = Widget<Text>(parent, name, x, y, width, height);
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Ink;
            label.raycastTarget = false;
            return label;
        }

        private static T Widget<T>(Transform parent, string name, int x, int y, int width, int height) where T : Component
        {
            var widget = new GameObject(name, typeof(RectTransform), typeof(T));
            var rect = (RectTransform)widget.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return widget.GetComponent<T>();
        }

        private static void Bind(SerializedObject setup, string field, Object target) =>
            setup.FindProperty(field).objectReferenceValue = target;
    }
}
