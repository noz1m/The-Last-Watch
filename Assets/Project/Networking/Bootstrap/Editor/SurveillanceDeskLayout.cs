using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class SurveillanceDeskLayout
    {
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Color Frame = new Color32(12, 16, 20, 255);
        private static readonly Color Edge = new Color32(53, 64, 72, 255);
        private static readonly Color Ink = new Color32(219, 226, 224, 255);
        private static readonly Color Accent = new Color32(147, 202, 197, 255);
        private const string AssetsFolder = "Assets/Settings/LastWatch/";

        internal static void Apply(Transform terminal, Transform dispatch, Camera camera, Transform[] mounts, string[] labels)
        {
            camera.cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
            camera.farClipPlane = 90f;
            camera.fieldOfView = 49f;

            Remove(dispatch, "CCTV-Button");
            Remove(dispatch, "CCTV-Panel");
            Remove(dispatch, "Dispatch visibility-Button");
            Remove(terminal, "Desk feeds");
            Remove(terminal, "Reserve chart");
            var toggle = FixedButton(dispatch, "CCTV", "Cameras  [C]", Vector2.one, new Vector2(-24f, -18f), new Vector2(112f, 34f));
            var dispatchButton = FixedButton(dispatch, "Dispatch visibility", "Hide HUD  [H]", Vector2.one,
                new Vector2(-296f, -18f), new Vector2(116f, 34f));
            var dispatchPanel = dispatch.Find("Observation-Panel").gameObject;
            if (!dispatchPanel.TryGetComponent<CanvasGroup>(out var dispatchGroup))
            {
                dispatchGroup = dispatchPanel.AddComponent<CanvasGroup>();
            }
            var shell = Paint(dispatch, "CCTV-Panel", Vector2.zero, Vector2.one, new Color32(6, 9, 13, 255));
            var rect = shell.rectTransform;
            var glass = GetScreenMaterial();
            var main = Paint(rect, "Selected feed", new Vector2(0.024f, 0.12f), new Vector2(0.759f, 0.879f), Edge);
            var mainImage = Video(main.transform, "CCTV-Image", glass);
            var mainCaption = OverlayCaption(main.transform, "CCTV-Caption", 17);
            var previews = new RawImage[mounts.Length - 1];
            var previewCaptions = new Text[previews.Length];
            var previewButtons = new Button[previews.Length];
            for (var index = 0; index < previews.Length; index++)
            {
                var top = 0.879f - index * 0.257f;
                var thumbnail = Paint(rect, $"Feed preview {index + 1}",
                    new Vector2(0.771f, top - 0.245f), new Vector2(0.976f, top), Edge);
                previews[index] = Video(thumbnail.transform, "Video", glass);
                previewCaptions[index] = OverlayCaption(thumbnail.transform, "Channel", 12);
                previewButtons[index] = MakeButton(thumbnail);
            }

            var footer = Paint(rect, "Recorder controls", new Vector2(0.024f, 0.036f), new Vector2(0.976f, 0.102f), Frame);
            Caption(footer.transform, "Instructions", "Select a feed to enlarge   [1–4]", 15,
                new Vector2(0.014f, 0), new Vector2(0.60f, 1), Accent);
            var next = FixedButton(footer.transform, "Next Camera", "Next Camera", Vector2.one, new Vector2(-142f, -6f), new Vector2(128f, 34f));
            var close = FixedButton(footer.transform, "Close CCTV", "Close  [Esc]", Vector2.one, new Vector2(-8f, -6f), new Vector2(128f, 34f));

            var desk = WorldScreen(terminal, "Desk feeds", new Vector3(0.53f, 1.84f, -0.13f));
            var deskImages = new RawImage[mounts.Length];
            for (var index = 0; index < mounts.Length; index++)
            {
                var left = 0.014f + (index % 2) * 0.49f;
                var bottom = 0.014f + (1 - index / 2) * 0.49f;
                var tile = Paint(desk, labels[index], new Vector2(left, bottom), new Vector2(left + 0.482f, bottom + 0.482f), Edge);
                deskImages[index] = Video(tile.transform, "Video", glass);
                OverlayCaption(tile.transform, "Channel", 23).text = $"{index + 1:00}  {labels[index]}";
            }
            MakeChart(WorldScreen(terminal, "Reserve chart", new Vector3(-0.53f, 1.84f, -0.13f)));

            var binding = new SerializedObject(terminal.GetComponent<SurveillanceMonitor>());
            Set(binding, "feedCamera", camera);
            Set(binding, "toggleButton", toggle);
            Set(binding, "nextButton", next);
            Set(binding, "closeButton", close);
            Set(binding, "dispatchButton", dispatchButton);
            Set(binding, "dispatchButtonLabel", dispatchButton.GetComponentInChildren<Text>());
            Set(binding, "dispatchPanel", dispatchGroup);
            Set(binding, "feedPanel", shell.gameObject);
            Set(binding, "mainImage", mainImage);
            Set(binding, "mainCaption", mainCaption);
            SetArray(binding, "previews", previews);
            SetArray(binding, "previewCaptions", previewCaptions);
            SetArray(binding, "previewButtons", previewButtons);
            var channels = binding.FindProperty("channels");
            channels.arraySize = mounts.Length;
            for (var index = 0; index < mounts.Length; index++)
            {
                var channel = channels.GetArrayElementAtIndex(index);
                channel.FindPropertyRelative("label").stringValue = labels[index];
                channel.FindPropertyRelative("mount").objectReferenceValue = mounts[index];
                channel.FindPropertyRelative("deskImage").objectReferenceValue = deskImages[index];
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
            shell.gameObject.SetActive(false);
        }

        private static Material GetScreenMaterial()
        {
            var path = AssetsFolder + "Console-RecorderScreen.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("The Last Watch/Recorder Screen"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static RectTransform WorldScreen(Transform parent, string name, Vector3 position)
        {
            var screen = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            screen.layer = LayerMask.NameToLayer("UI");
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)screen.transform;
            rect.SetParent(parent, false);
            rect.localPosition = position;
            rect.localScale = Vector3.one * 0.001f;
            rect.sizeDelta = new Vector2(960f, 540f);
            Paint(rect, "Black glass", Vector2.zero, Vector2.one, Frame);
            return rect;
        }

        private static void MakeChart(Transform root)
        {
            var chart = new GameObject("Reserve terrain", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(chart.rectTransform, root, new Vector2(0.014f, 0.018f), new Vector2(0.985f, 0.86f));
            chart.texture = ChartTexture();
            chart.raycastTarget = false;
            Caption(root, "Chart heading", "RESERVE  /  SITE PLAN", 30, new Vector2(0.031f, 0.87f), Vector2.one, Ink);
            Mark(chart.transform, "N", new Vector2(0.93f, 0.91f), Ink);
            Mark(chart.transform, "01  DOCK", new Vector2(0.51f, 0.81f), Accent);
            Mark(chart.transform, "02  POST", new Vector2(0.51f, 0.23f), Accent);
            Mark(chart.transform, "03  CAMP", new Vector2(0.74f, 0.61f), Accent);
            Mark(chart.transform, "04  ROAD", new Vector2(0.19f, 0.43f), Accent);
            Mark(chart.transform, "●  TOWER", new Vector2(0.51f, 0.49f), Ink);
        }

        private static Texture2D ChartTexture()
        {
            var path = AssetsFolder + "Reserve-SitePlan.asset";
            var chart = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (chart != null) return chart;
            const int width = 480;
            const int height = 226;
            chart = new Texture2D(width, height, TextureFormat.RGB24, false)
            {
                name = "Reserve Site Plan",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            var ground = new Color32(39, 52, 48, 255);
            var contour = new Color32(67, 82, 71, 255);
            var track = new Color32(108, 108, 82, 255);
            var water = new Color32(38, 57, 66, 255);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var u = (float)x / width;
                var v = (float)y / height;
                var elevation = Mathf.PerlinNoise(u * 5f + 1f, v * 4f) + 0.15f * Mathf.PerlinNoise(u * 12f, v * 9f);
                var band = Mathf.Repeat(elevation * 16f, 1f);
                var wetland = v > 0.79f + 0.057f * Mathf.Sin(u * 14f) && u < 0.54f;
                var road = Mathf.Abs(u - (0.22f + Mathf.Sin(v * 5.7f) * 0.065f)) < 0.005f;
                var eastTrail = u > 0.21f && u < 0.8f && Mathf.Abs(v - (u * 0.37f + 0.30f)) < 0.007f;
                var towerTrail = v > 0.18f && v < 0.86f && Mathf.Abs(u - (0.5f + Mathf.Sin(v * 18f) * 0.013f)) < 0.0035f;
                pixels[y * width + x] = road || eastTrail || towerTrail
                    ? track
                    : wetland ? water : Color32.Lerp(contour, ground, Mathf.Clamp01(band * 7f));
            }
            chart.SetPixels32(pixels);
            chart.Apply(false, true);
            AssetDatabase.CreateAsset(chart, path);
            return chart;
        }

        private static void Mark(Transform map, string label, Vector2 position, Color color)
        {
            var text = Caption(map, label, label, 23, position - new Vector2(0.088f, 0.058f),
                position + new Vector2(0.108f, 0.058f), color);
            text.alignment = TextAnchor.MiddleCenter;
        }

        private static Text OverlayCaption(Transform parent, string name, int size)
        {
            var backing = Paint(parent, "Channel strip", new Vector2(0.008f, 0.817f), new Vector2(0.992f, 0.991f),
                new Color32(8, 12, 15, 200));
            backing.raycastTarget = false;
            return Caption(backing.transform, name, "", size, new Vector2(0.025f, 0), new Vector2(0.98f, 1), Ink);
        }

        private static RawImage Video(Transform parent, string name, Material glass)
        {
            var matte = Paint(parent, "Video matte", new Vector2(0.005f, 0.008f), new Vector2(0.995f, 0.992f), Color.black);
            matte.raycastTarget = false;
            var image = new GameObject(name, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(image.rectTransform, matte.transform, Vector2.zero, Vector2.one);
            image.material = glass;
            image.raycastTarget = false;
            var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 16f / 9f;
            return image;
        }

        private static Image Paint(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Stretch(image.rectTransform, parent, min, max);
            image.color = color;
            return image;
        }

        private static Text Caption(Transform parent, string name, string caption, int size, Vector2 min, Vector2 max, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Stretch(text.rectTransform, parent, min, max);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = caption;
            text.fontSize = size;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(10, size);
            text.resizeTextMaxSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            return text;
        }

        private static Button FixedButton(Transform parent, string name, string label, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var background = Paint(parent, name + "-Button", anchor, anchor, new Color32(38, 60, 64, 255));
            background.rectTransform.pivot = anchor;
            background.rectTransform.anchoredPosition = offset;
            background.rectTransform.sizeDelta = size;
            var button = MakeButton(background);
            Caption(background.transform, "Label", label, 15, Vector2.zero, Vector2.one, Ink).alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private static Button MakeButton(Image background)
        {
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            return button;
        }

        private static void Stretch(RectTransform rect, Transform parent, Vector2 min, Vector2 max)
        {
            rect.SetParent(parent, false);
            rect.gameObject.layer = parent.gameObject.layer;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Set(SerializedObject data, string property, Object value)
            => data.FindProperty(property).objectReferenceValue = value;

        private static void SetArray(SerializedObject data, string property, Object[] values)
        {
            var array = data.FindProperty(property);
            array.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                array.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
        }

        private static void Remove(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }
    }
}
