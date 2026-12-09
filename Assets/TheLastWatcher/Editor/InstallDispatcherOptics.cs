using System;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class InstallDispatcherOptics
    {
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var setup = new SerializedObject(monitor);
            var channels = setup.FindProperty("channels");
            var towerIndices = new[] { 4, 10, 1, 11 };
            ConfigurePanels(setup, channels, towerIndices);
            LWAssets.Begin();
            ConfigureNorthDock(terrain, channels.GetArrayElementAtIndex(0));
            setup.ApplyModifiedPropertiesWithoutUndo();

            var metal = LWAssets.Mat("Binocular_Metal", new Color(.23f, .30f, .29f), .32f, .24f);
            var caseMaterial = LWAssets.Mat("Binocular_Housing", new Color(.48f, .53f, .46f), .24f);
            var optics = LWAssets.Mat("Binocular_Lens", new Color(.06f, .13f, .17f), .62f);
            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower" })
            {
                var tower = GameObject.Find(name).transform;
                var row = new GameObject("Perimeter binoculars").transform;
                row.SetParent(tower, false);
                CreateBinocular(row, "North binoculars", new Vector3(0, 0, 5.73f), 0, metal, caseMaterial, optics);
                CreateBinocular(row, "East binoculars", new Vector3(5.73f, 0, .5f), 90, metal, caseMaterial, optics);
                CreateBinocular(row, "South binoculars", new Vector3(-.4f, 0, -7.68f), 180, metal, caseMaterial, optics);
                CreateBinocular(row, "West binoculars", new Vector3(-5.73f, 0, .5f), 270, metal, caseMaterial, optics);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save dispatcher optics.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            Debug.Log("DISPATCHER OPTICS: 4 dedicated tower channels, 8 binocular mounts, North Dock coverage verified.");
        }

        private static void ConfigurePanels(SerializedObject setup, SerializedProperty channels, int[] towerIndices)
        {
            var reservePanel = (GameObject)setup.FindProperty("feedPanel").objectReferenceValue;
            var reserveToggle = (Button)setup.FindProperty("toggleButton").objectReferenceValue;
            var toggle = Object.Instantiate(reserveToggle.gameObject, reserveToggle.transform.parent, false).GetComponent<Button>();
            toggle.name = "Tower Cameras-Button";
            var toggleRect = (RectTransform)toggle.transform;
            toggleRect.anchoredPosition += Vector2.down * 42f;
            toggleRect.sizeDelta = new Vector2(142f, 34f);
            toggle.GetComponentInChildren<Text>().text = "Tower cameras [T]";
            Set(setup, "towerToggle", toggle);

            var panel = Object.Instantiate(reservePanel, reservePanel.transform.parent, false);
            panel.name = "Tower Camera Panel";
            var shell = panel.transform;
            shell.Find("Recorder controls/Instructions").GetComponent<Text>().text =
                "Choose a tower view   [1–4]   •   PgUp / PgDn";
            foreach (var i in new[] { 1, 2, 3 })
                Object.DestroyImmediate(shell.Find($"Feed preview {i}").gameObject);
            var next = shell.Find("Recorder controls/Next Camera-Button").gameObject;
            var buttons = setup.FindProperty("towerButtons");
            var indices = setup.FindProperty("towerChannels");
            buttons.arraySize = towerIndices.Length;
            indices.arraySize = towerIndices.Length;
            for (var i = 0; i < towerIndices.Length; i++)
            {
                var index = towerIndices[i];
                var text = channels.GetArrayElementAtIndex(index).FindPropertyRelative("label").stringValue;
                var button = Object.Instantiate(next, shell, false).GetComponent<Button>();
                button.name = $"Tower Feed {i + 1}";
                button.GetComponentInChildren<Text>().text = $"{i + 1}   {text.Replace("SOUTH POST · ", "SOUTH ")}";
                var rect = (RectTransform)button.transform;
                rect.anchorMin = new Vector2(.775f, .742f - i * .152f);
                rect.anchorMax = new Vector2(.974f, .865f - i * .152f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                indices.GetArrayElementAtIndex(i).intValue = index;
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = button;
            }
            Object.DestroyImmediate(next);
            var close = shell.Find("Recorder controls/Close CCTV-Button").GetComponent<Button>();
            close.name = "Close Tower Cameras-Button";
            var image = shell.Find("Selected feed/Video matte/CCTV-Image").GetComponent<RawImage>();
            image.name = "Tower Camera Image";
            var caption = shell.Find("Selected feed/Channel strip/CCTV-Caption").GetComponent<Text>();
            caption.name = "Tower Camera Caption";
            Set(setup, "towerPanel", panel);
            Set(setup, "towerClose", close);
            Set(setup, "towerImage", image);
            Set(setup, "towerCaption", caption);
            panel.SetActive(false);

            reservePanel.transform.Find("Recorder controls/Instructions").GetComponent<Text>().text =
                "Reserve feeds   [1–8]   •   PgUp / PgDn";
            var oldSouth = channels.GetArrayElementAtIndex(1).FindPropertyRelative("deskImage");
            var tile = (RawImage)oldSouth.objectReferenceValue;
            oldSouth.objectReferenceValue = null;
            channels.GetArrayElementAtIndex(5).FindPropertyRelative("deskImage").objectReferenceValue = tile;
            tile.transform.parent.parent.Find("Channel strip/Channel").GetComponent<Text>().text = "06  RANGER BASE";
        }

        private static void ConfigureNorthDock(Terrain terrain, SerializedProperty channel)
        {
            var lake = GameObject.Find("Lake_NorthLake").transform;
            var original = GameObject.Find("Pier_ForestLake").transform;
            var dock = Object.Instantiate(original.gameObject, original.parent, false).transform;
            dock.name = "North Dock";
            var towardShore = new Vector3(-.94f, 0, -.34f).normalized;
            var inland = new Vector2(towardShore.x, towardShore.z);
            var nominal = LWLayout.LakeR(0, Mathf.Atan2(inland.y, inland.x)) * terrain.terrainData.size.x;
            var shore = lake.position + towardShore * nominal;
            for (var step = -16; step <= 27; step++)
            {
                var point = lake.position + towardShore * (nominal + step);
                if (Ground(terrain, point) < lake.position.y + .36f) continue;
                shore = point;
                break;
            }
            var waterward = -towardShore;
            dock.position = shore + waterward * 11f;
            dock.position = new Vector3(dock.position.x, Mathf.Max(lake.position.y + .85f, Ground(terrain, shore) + .56f), dock.position.z);
            var marker = LWAssets.Emissive("NorthDock_EdgeMarker", new Color(.87f, .63f, .38f), 1.3f);
            foreach (var distance in new[] { -10f, 1f, 12f })
                foreach (var side in new[] { -1.1f, 1.1f })
                    Part(dock, "Dock edge light", new Vector3(side, .04f, distance), new Vector3(.42f, .09f, .48f), marker);
            dock.rotation = Quaternion.LookRotation(waterward);

            var mount = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
            var head = mount.parent;
            var post = head.parent;
            var lateral = Vector3.Cross(Vector3.up, towardShore);
            var footing = shore;
            const float poleHeight = 7.0f;
            var best = float.NegativeInfinity;
            foreach (var side in new[] { -1f, 1f })
            for (var distance = 19f; distance < 38f; distance += 2f)
            for (var inshore = -14f; inshore < 21f; inshore += 2f)
            {
                var candidate = shore + towardShore * inshore + lateral * (side * distance);
                candidate.y = Ground(terrain, candidate);
                var heightFromWater = candidate.y - lake.position.y;
                if (heightFromWater < .3f || heightFromWater > 5f) continue;
                var eye = candidate + Vector3.up * poleHeight;
                var minimum = float.MaxValue;
                foreach (var mark in new[] { -10f, -4f, 5f, 14f })
                for (var step = 1; step < 18; step++)
                {
                    var point = Vector3.Lerp(eye, dock.position + waterward * mark, step / 18f);
                    minimum = Mathf.Min(minimum, point.y - Ground(terrain, point));
                }
                if (minimum < .12f) continue;
                var score = Mathf.Min(minimum, 2f) - .08f * Mathf.Abs(distance - 26f) - .12f * heightFromWater;
                if (score <= best) continue;
                best = score;
                footing = candidate;
            }
            if (float.IsNegativeInfinity(best)) throw new InvalidOperationException("No clear shoreline camera position.");
            post.position = footing;
            var pole = post.Find("Camera pole");
            pole.localScale = new Vector3(.36f, poleHeight / 2f, .36f);
            pole.localPosition = Vector3.up * poleHeight / 2f;
            post.Find("Identification band").localPosition = Vector3.up * (poleHeight - 1.15f);
            head.localPosition = Vector3.up * (poleHeight + .37f);
            var focus = dock.position + waterward * 1.6f;
            head.rotation = Quaternion.LookRotation(focus - head.position);
            const float field = 45f;
            channel.FindPropertyRelative("fieldOfView").floatValue = field;
            var tangent = Mathf.Tan(field * Mathf.Deg2Rad * .5f);
            foreach (var end in new[] { dock.position - waterward * 12f, dock.position + waterward * 15.5f })
            {
                var screen = mount.InverseTransformPoint(end);
                if (screen.z <= 0 || Mathf.Abs(screen.y) >= screen.z * tangent ||
                    Mathf.Abs(screen.x) >= screen.z * tangent * (16f / 9f))
                    throw new InvalidOperationException("North Dock endpoints are outside CAM 01.");
            }
            Debug.Log($"NORTH DOCK CAM: {head.eulerAngles.x:F1} degree tilt, {field:F0} degree vertical FOV.");
        }

        private static void CreateBinocular(Transform group, string name, Vector3 location, float angle,
            Material metal, Material caseMaterial, Material glass)
        {
            var root = new GameObject(name, typeof(TowerBinocularMount)).transform;
            root.SetParent(group, false);
            root.SetLocalPositionAndRotation(location, Quaternion.Euler(0, angle, 0));
            Part(root, "Pedestal base", new Vector3(0f, .055f, 0f), new Vector3(.31f, .11f, .31f), metal);
            Part(root, "Pedestal", Vector3.up * .58f, new Vector3(.135f, 1.16f, .135f), metal);
            Part(root, "Binocular case", new Vector3(0f, 1.25f, 0f), new Vector3(.38f, .22f, .34f), caseMaterial);
            foreach (var side in new[] { -.12f, .12f })
                Part(root, "Objective lens", new Vector3(side, 1.26f, .183f), new Vector3(.135f, .134f, .024f), glass);
            var view = new GameObject("Optical viewpoint").transform;
            view.SetParent(root, false);
            view.localPosition = new Vector3(0f, 1.49f, .39f);
            var binding = new SerializedObject(root.GetComponent<TowerBinocularMount>());
            Set(binding, "view", view);
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Part(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            var renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        private static float Ground(Terrain terrain, Vector3 point) => terrain.GetPosition().y + terrain.SampleHeight(point);
        private static void Set(SerializedObject objectSetup, string field, Object value) =>
            objectSetup.FindProperty(field).objectReferenceValue = value;
    }
}
