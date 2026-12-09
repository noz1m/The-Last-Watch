using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class TowerTraversalSetup
    {
        private const float DeckHeight = 5.6f;
        private const float GroundHeight = -1.6f;
        private const float StairX = 3.2f;
        private const float UpperZ = -8f;
        private const float LowerZ = -22.4f;

        internal static void Apply(Transform room, Camera camera, Canvas dispatchCanvas, ObservationCameraController observation)
        {
            room.position = new Vector3(0f, DeckHeight, 0f);
            OpenSouthDoor(room);
            AddColliders(room);
            if (GameObject.Find("Tower approach") == null) CreateApproach(room);
            if (GameObject.Find("Tower Explorer") == null) CreatePlayer(room, camera, dispatchCanvas, observation);
            var explorer = new SerializedObject(GameObject.Find("Tower Explorer").GetComponent<TowerPlayerController>());
            explorer.FindProperty("surveillance").objectReferenceValue = room.GetComponentInChildren<SurveillanceMonitor>();
            explorer.ApplyModifiedPropertiesWithoutUndo();
            camera.nearClipPlane = 0.07f;
        }

        private static void OpenSouthDoor(Transform room)
        {
            // Cut the doorway out of the existing right-hand wall without touching the window.
            var outer = room.Find("South-Wall-Right");
            outer.localPosition = new Vector3(4.475f, 2f, -5f);
            outer.localScale = new Vector3(1.05f, 4f, 0.2f);
            var geometry = room.Find("South exit frame");
            if (geometry == null)
            {
                geometry = new GameObject("South exit frame").transform;
                geometry.SetParent(room, false);
                var wood = outer.GetComponent<MeshRenderer>().sharedMaterial;
                Block(geometry, "Inner jamb", new Vector3(2.325f, 2f, -5f), new Vector3(0.25f, 4f, 0.2f), wood);
                Block(geometry, "Door header", new Vector3(StairX, 3.15f, -5f),
                    new Vector3(1.5f, 1.7f, 0.2f), wood);
            }
        }

        private static void AddColliders(Transform room)
        {
            var reserve = GameObject.Find("Reserve-Landscape").transform;
            EnsureBox(reserve.Find("Meadow"));
            foreach (Transform part in reserve)
            {
                if (part.name == "Trunk" && part.GetComponent<CapsuleCollider>() == null)
                {
                    part.gameObject.AddComponent<CapsuleCollider>();
                }
            }
            var sites = GameObject.Find("Surveillance-Sites").transform;
            foreach (Transform part in sites)
            {
                if (part.name == "Ranger shack" || part.name == "Dock board" || part.name == "Dock pile")
                {
                    EnsureBox(part);
                }
            }
            foreach (Transform pane in room.Find("Wet window glass"))
            {
                var box = EnsureBox(pane);
                box.size = new Vector3(1f, 1f, 0.045f);
            }
            var terminal = room.Find("Watch-Terminal");
            EnsureBox(terminal.Find("Desk base"));
            EnsureBox(terminal.Find("Worktop"));
        }

        private static BoxCollider EnsureBox(Transform part)
        {
            var collider = part.GetComponent<BoxCollider>();
            return collider != null ? collider : part.gameObject.AddComponent<BoxCollider>();
        }

        private static void CreateApproach(Transform room)
        {
            var approach = new GameObject("Tower approach").transform;
            var wood = room.Find("Floor").GetComponent<MeshRenderer>().sharedMaterial;
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Console-Graphite.mat");
            var upper = new Vector3(StairX, DeckHeight, UpperZ);
            var lower = new Vector3(StairX, GroundHeight, LowerZ);
            Block(approach, "Upper landing", new Vector3(StairX, DeckHeight - 0.13f, -6.5f),
                new Vector3(2.0f, 0.26f, 3.05f), wood);
            Block(approach, "Lower landing", new Vector3(StairX, GroundHeight - 0.11f, -23.15f),
                new Vector3(2.0f, 0.22f, 1.52f), wood);

            const int steps = 40;
            var run = Mathf.Abs(UpperZ - LowerZ) / steps;
            for (var index = 0; index < steps; index++)
            {
                var point = Vector3.Lerp(lower, upper, (index + 0.5f) / steps);
                Block(approach, "Stair tread " + (index + 1), point - Vector3.up * 0.075f,
                    new Vector3(1.94f, 0.15f, run + 0.025f), wood, solid: false);
            }

            var ramp = Beam(approach, "Continuous stair collision", lower, upper, 1.96f, 0.20f, wood);
            ramp.position -= ramp.up * 0.10f;
            ramp.GetComponent<MeshRenderer>().enabled = false;

            foreach (var side in new[] { -1f, 1f })
            {
                var offset = Vector3.right * side * 0.98f;
                // Invisible full-length barriers close both the under-rail gap and the landing edges.
                var guard = Beam(approach, "Stair side barrier", lower + offset + Vector3.up * 0.52f,
                    upper + offset + Vector3.up * 0.52f, 0.11f, 1.15f, steel);
                guard.GetComponent<MeshRenderer>().enabled = false;
                Beam(approach, "Stair handrail", lower + offset + Vector3.up * 1.04f,
                    upper + offset + Vector3.up * 1.04f, 0.11f, 0.10f, steel, solid: false);
                var landingGuard = Block(approach, "Landing guard", upper + offset + new Vector3(0f, 0.50f, 1.50f),
                    new Vector3(0.11f, 1.12f, 3.08f), steel);
                landingGuard.GetComponent<MeshRenderer>().enabled = false;
                Block(approach, "Landing handrail", upper + offset + new Vector3(0f, 1.04f, 1.50f),
                    new Vector3(0.11f, 0.10f, 3.08f), steel, solid: false);

                for (var post = 0; post <= 8; post++)
                {
                    var point = Vector3.Lerp(lower, upper, post / 8f) + offset + Vector3.up * 0.51f;
                    Block(approach, "Stair rail post", point, new Vector3(0.09f, 1.02f, 0.09f), steel, solid: false);
                }
                Beam(approach, "Steel stair stringer", lower + offset - Vector3.up * 0.16f,
                    upper + offset - Vector3.up * 0.16f, 0.14f, 0.23f, steel, solid: false);
            }

            foreach (var x in new[] { -4.5f, 4.5f })
            foreach (var z in new[] { -4.5f, 4.5f })
            {
                var top = new Vector3(x, DeckHeight - 0.15f, z);
                Beam(approach, "Tower leg", new Vector3(x * 1.13f, GroundHeight, z * 1.13f),
                    top, 0.31f, 0.31f, steel);
            }

            Beam(approach, "Side brace", new Vector3(-4.65f, GroundHeight + 0.2f, -4.7f),
                new Vector3(-4.53f, DeckHeight - 0.5f, 4.5f), 0.15f, 0.15f, steel);
            Beam(approach, "Side brace", new Vector3(4.65f, GroundHeight + 0.2f, 4.7f),
                new Vector3(4.53f, DeckHeight - 0.5f, -4.5f), 0.15f, 0.15f, steel);
        }

        private static void CreatePlayer(Transform room, Camera camera, Canvas dispatchCanvas, ObservationCameraController observation)
        {
            var desk = new GameObject("Desk interaction point").transform;
            desk.SetParent(room, false);
            desk.localPosition = new Vector3(1.05f, 0.04f, 2.65f);

            var player = new GameObject("Tower Explorer", typeof(CharacterController));
            player.layer = LayerMask.NameToLayer("Ignore Raycast");
            player.transform.SetPositionAndRotation(desk.position, desk.rotation);
            var motor = player.GetComponent<CharacterController>();
            motor.height = 1.8f;
            motor.radius = 0.32f;
            motor.center = new Vector3(0f, 0.9f, 0f);
            motor.slopeLimit = 48f;
            motor.stepOffset = 0.24f;
            motor.skinWidth = 0.035f;
            motor.minMoveDistance = 0f;

            var body = new GameObject("Explorer model");
            body.transform.SetParent(player.transform, false);
            var uniform = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Reserve-Evergreen.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Console-Graphite.mat");
            var head = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Tower-Trim.mat");
            Block(body.transform, "Ranger coat", new Vector3(0f, 1.19f, 0f),
                new Vector3(0.51f, 0.69f, 0.33f), uniform, solid: false);
            Block(body.transform, "Hood", new Vector3(0f, 1.66f, 0.018f),
                new Vector3(0.28f, 0.30f, 0.27f), head, solid: false, shape: PrimitiveType.Sphere);
            Block(body.transform, "Field pack", new Vector3(0f, 1.25f, -0.22f),
                new Vector3(0.38f, 0.43f, 0.17f), dark, solid: false);
            foreach (var side in new[] { -1f, 1f })
            {
                Block(body.transform, "Trouser leg", new Vector3(side * 0.13f, 0.46f, 0f),
                    new Vector3(0.20f, 0.86f, 0.22f), dark, solid: false);
                Block(body.transform, "Coat sleeve", new Vector3(side * 0.29f, 1.17f, 0f),
                    new Vector3(0.13f, 0.56f, 0.16f), uniform, solid: false);
            }

            var walkUi = new GameObject("Traversal UI", typeof(Canvas), typeof(CanvasScaler));
            var canvas = walkUi.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = walkUi.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var hint = MakeLabel(walkUi.transform, "Movement instructions", new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(660f, 32f));
            var shadow = hint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(1f, -1f);

            var buttonObject = new GameObject("Leave Desk-Button", typeof(RectTransform), typeof(Image), typeof(Button));
            Place((RectTransform)buttonObject.transform, dispatchCanvas.transform,
                Vector2.one, new Vector2(-150f, -18f), new Vector2(132f, 34f));
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.image.color = new Color(0.20f, 0.31f, 0.32f);
            MakeLabel(button.transform, "Label", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(128f, 32f)).text = "Leave Desk  [E]";

            var setup = new SerializedObject(player.AddComponent<TowerPlayerController>());
            setup.FindProperty("playerCamera").objectReferenceValue = camera;
            setup.FindProperty("observation").objectReferenceValue = observation;
            setup.FindProperty("deskPosition").objectReferenceValue = desk;
            setup.FindProperty("explorerBody").objectReferenceValue = body;
            setup.FindProperty("dispatchCanvas").objectReferenceValue = dispatchCanvas.gameObject;
            setup.FindProperty("movementHint").objectReferenceValue = hint;
            setup.FindProperty("leaveDeskButton").objectReferenceValue = button;
            setup.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Text MakeLabel(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            Place(label.rectTransform, parent, anchor, offset, size);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 14;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.88f, 0.93f, 0.92f);
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        private static Transform Beam(Transform parent, string name, Vector3 from, Vector3 to,
            float width, float height, Material material, bool solid = true)
        {
            var offset = to - from;
            var beam = Block(parent, name, (from + to) * 0.5f, new Vector3(width, height, offset.magnitude), material, solid);
            beam.rotation = Quaternion.LookRotation(offset, Vector3.up);
            return beam;
        }

        private static Transform Block(Transform parent, string name, Vector3 position, Vector3 scale,
            Material material, bool solid = true, PrimitiveType shape = PrimitiveType.Cube)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            return part.transform;
        }
    }
}
