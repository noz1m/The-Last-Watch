using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class DispatchHudLayout
    {
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Color Surface = new Color32(12, 19, 24, 241);
        private static readonly Color Ink = new Color32(227, 237, 239, 255);
        private static readonly Color Muted = new Color32(161, 184, 192, 255);
        private static readonly Color ButtonFill = new Color32(33, 47, 55, 255);
        private static readonly Color ActionFill = new Color32(43, 93, 89, 255);

        internal static void Apply(Image panel, SurveillanceMonitor surveillance)
        {
            var hud = panel.rectTransform;
            Pin(hud, Bottom, Bottom, new Vector2(0, 18), new Vector2(728, 82));
            panel.color = Surface;
            panel.raycastTarget = false;
            var accent = Child<Image>(hud, "Dispatch border");
            Pin(accent.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(728, 1));
            accent.color = new Color32(71, 106, 109, 235);
            accent.raycastTarget = false;

            PlaceText(Find<Text>(hud, "Session-Label"), hud, 12, 51, 100, 22, 13, Ink);
            PlaceText(Find<Text>(hud, "Direction-Label"), hud, 119, 51, 116, 22, 12, Muted);
            PlaceText(Find<Text>(hud, "Action-Hint-Label"), hud, 242, 51, 368, 22, 13, Ink);
            PlaceText(Find<Text>(hud, "Transition-Label"), hud, 615, 51, 101, 22, 12, Muted);
            var outcome = Find<Text>(hud, "Outcome-Label");
            PlaceText(outcome, hud, 8, 83, 371, 30, 12, new Color32(249, 219, 155, 255));
            var outline = outcome.GetComponent<Shadow>();
            if (outline == null) outline = outcome.gameObject.AddComponent<Shadow>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1f, -1f);

            var shift = new Rect(12, 10, 86, 31);
            PlaceButton(Find<Button>(hud, "Start Shift-Button"), hud, shift, "Start Shift", ButtonFill);
            PlaceButton(Find<Button>(hud, "Finish Shift-Button"), hud, shift, "End Shift", ButtonFill);
            PlaceButton(Find<Button>(hud, "Locate Incident-Button"), hud, new Rect(104, 10, 57, 31), "Locate", ButtonFill);
            PlaceButton(Find<Button>(hud, "Next Call-Button"), hud, new Rect(167, 10, 68, 31), "Next Call", ButtonFill);
            PlaceButton(Find<Button>(hud, "Dispatch Next-Button"), hud, new Rect(241, 10, 72, 31), "Dispatch", ActionFill);
            PlaceButton(Find<Button>(hud, "Complete Patrol-Button"), hud, new Rect(319, 10, 105, 31), "Complete Patrol", ButtonFill);

            var callsTab = Tab(hud, "Calls", 444, 66);
            var radioTab = Tab(hud, "Radio", 516, 64);
            var teamsTab = Tab(hud, "Teams", 586, 64);
            var viewsTab = Tab(hud, "Views", 656, 60);
            var calls = Page(hud, "Dispatch calls", 248);
            var radio = Page(hud, "Dispatch radio", 155);
            var teams = Page(hud, "Dispatch teams", 280);
            var views = Page(hud, "Dispatch views", 81);
            PlaceText(Child<Text>(calls, "Calls title"), calls, 12, 217, 312, 25, 15, Ink).text = "Incident board";
            PlaceText(Find<Text>(hud, "Situation-Label"), calls, 12, 157, 312, 56, 13, Muted).alignment = TextAnchor.UpperLeft;
            PlaceCallList(calls, Find<Text>(hud, "Incidents-Label"));
            PlaceText(Child<Text>(radio, "Radio title"), radio, 12, 124, 312, 23, 15, Ink).text = "Tower radio";
            PlaceButton(Find<Button>(hud, "Request Help-Button"), radio, new Rect(12, 11, 100, 31), "Request Help", ButtonFill);
            PlaceButton(Find<Button>(hud, "Accept Help-Button"), radio, new Rect(118, 11, 96, 31), "Accept Help", ButtonFill);
            PlaceButton(Find<Button>(hud, "Complete Help-Button"), radio, new Rect(220, 11, 104, 31), "Complete Help", ButtonFill);
            PlaceButton(Find<Button>(hud, "North Tower-Button"), radio, new Rect(12, 88, 148, 30), "North Tower", ButtonFill);
            PlaceButton(Find<Button>(hud, "South Tower-Button"), radio, new Rect(166, 88, 158, 30), "South Tower", ButtonFill);
            var assistance = Find<Text>(hud, "Assistance-Label");
            PlaceText(assistance, radio, 12, 46, 312, 39, 12, Muted).alignment = TextAnchor.UpperLeft;
            PlaceText(Child<Text>(views, "Views title"), views, 12, 49, 312, 24, 15, Ink).text = "Window views";
            var directions = new[] { "North", "South", "East", "West" };
            for (var index = 0; index < directions.Length; index++)
            {
                var direction = directions[index];
                PlaceButton(Find<Button>(hud, direction + "-Button"), views, new Rect(12 + index * 79, 10, 75, 31),
                    direction, ButtonFill);
            }
            var teamPicker = BuildTeamPicker(hud, teams);

            var observation = new SerializedObject(panel.GetComponent<ObservationPanelController>());
            observation.FindProperty("compactShiftControls").boolValue = true;
            observation.ApplyModifiedPropertiesWithoutUndo();
            var situation = new SerializedObject(panel.GetComponent<SituationPanelController>());
            situation.FindProperty("callsTabLabel").objectReferenceValue = callsTab.GetComponentInChildren<Text>();
            situation.FindProperty("radioTabLabel").objectReferenceValue = radioTab.GetComponentInChildren<Text>();
            situation.FindProperty("teamPicker").objectReferenceValue = teamPicker;
            situation.ApplyModifiedPropertiesWithoutUndo();
            if (!panel.TryGetComponent<DispatchDrawer>(out var drawer)) drawer = panel.gameObject.AddComponent<DispatchDrawer>();
            var state = new SerializedObject(drawer);
            SetArray(state.FindProperty("tabs"), new Object[] { callsTab, radioTab, teamsTab, viewsTab });
            SetArray(state.FindProperty("pages"), new Object[] { calls.gameObject, radio.gameObject, teams.gameObject, views.gameObject });
            state.FindProperty("hud").objectReferenceValue = panel.GetComponent<CanvasGroup>();
            state.FindProperty("surveillance").objectReferenceValue = surveillance;
            state.ApplyModifiedPropertiesWithoutUndo();
            calls.gameObject.SetActive(false);
            radio.gameObject.SetActive(false);
            teams.gameObject.SetActive(false);
            views.gameObject.SetActive(false);
        }

        private static PatrolTeamPicker BuildTeamPicker(RectTransform hud, RectTransform teams)
        {
            var heading = PlaceText(Child<Text>(teams, "Teams title"), teams, 12, 247, 312, 25, 15, Ink);
            PlaceText(Child<Text>(teams, "Teams hint"), teams, 12, 221, 312, 23, 12, Muted).text =
                "Pick a unit. ✓ marks the next unit for each role.";
            var rows = new Button[7];
            for (var index = 0; index < rows.Length; index++)
            {
                var image = Child<Image>(teams, $"Team row {index + 1}");
                if (!image.TryGetComponent<Button>(out var button)) button = image.gameObject.AddComponent<Button>();
                var caption = Child<Text>(image.rectTransform, "Caption");
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.anchorMax = Vector2.one;
                caption.rectTransform.offsetMin = new Vector2(10, 0);
                caption.rectTransform.offsetMax = new Vector2(-10, 0);
                PlaceButton(button, teams, new Rect(12, 194 - index * 30, 312, 25), "", ButtonFill);
                caption.alignment = TextAnchor.MiddleLeft;
                rows[index] = button;
            }
            if (!hud.TryGetComponent<PatrolTeamPicker>(out var picker)) picker = hud.gameObject.AddComponent<PatrolTeamPicker>();
            var setup = new SerializedObject(picker);
            setup.FindProperty("heading").objectReferenceValue = heading;
            SetArray(setup.FindProperty("rows"), rows);
            setup.ApplyModifiedPropertiesWithoutUndo();
            return picker;
        }

        private static void PlaceCallList(RectTransform page, Text calls)
        {
            var scroller = Child<ScrollRect>(page, "Scrollable incident list");
            Pin((RectTransform)scroller.transform, Vector2.zero, Vector2.zero, new Vector2(12, 12), new Vector2(312, 139));
            var viewport = Child<Image>(scroller.transform, "Incident list viewport");
            viewport.color = new Color32(20, 31, 38, 252);
            viewport.rectTransform.anchorMin = Vector2.zero;
            viewport.rectTransform.anchorMax = Vector2.one;
            viewport.rectTransform.offsetMin = viewport.rectTransform.offsetMax = Vector2.zero;
            if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
            PlaceText(calls, viewport.rectTransform, 8, 0, 296, 118, 13, Ink);
            Pin(calls.rectTransform, TopLeft, TopLeft, new Vector2(8, -7), new Vector2(296, 118));
            calls.alignment = TextAnchor.UpperLeft;
            if (!calls.TryGetComponent<ContentSizeFitter>(out var fit)) fit = calls.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroller.viewport = viewport.rectTransform;
            scroller.content = calls.rectTransform;
            scroller.horizontal = false;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            scroller.scrollSensitivity = 24f;
        }

        private static Button Tab(RectTransform parent, string label, float x, float width)
        {
            var background = Child<Image>(parent, label + " tab");
            if (!background.TryGetComponent<Button>(out var button)) button = background.gameObject.AddComponent<Button>();
            var text = Child<Text>(background.rectTransform, "Caption");
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(3, 0);
            text.rectTransform.offsetMax = new Vector2(-3, 0);
            PlaceButton(button, parent, new Rect(x, 10, width, 31), label, ButtonFill);
            return button;
        }

        private static RectTransform Page(RectTransform hud, string name, float height)
        {
            var background = Child<Image>(hud, name);
            Pin(background.rectTransform, Vector2.right, Vector2.right, new Vector2(0, 90), new Vector2(336, height));
            background.color = Surface;
            return background.rectTransform;
        }

        private static Text PlaceText(Text label, RectTransform parent, float x, float y, float width, float height, int size, Color color)
        {
            label.transform.SetParent(parent, false);
            Pin(label.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(width, height));
            StyleText(label, size, color, TextAnchor.MiddleLeft);
            return label;
        }

        private static void PlaceButton(Button button, RectTransform parent, Rect rect, string caption, Color fill)
        {
            button.transform.SetParent(parent, false);
            Pin((RectTransform)button.transform, Vector2.zero, Vector2.zero, rect.position, rect.size);
            button.targetGraphic = button.GetComponent<Image>();
            button.image.color = fill;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color32(213, 244, 242, 255);
            colors.pressedColor = new Color32(181, 221, 222, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color32(145, 158, 162, 133);
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>(true);
            StyleText(label, 13, Ink, TextAnchor.MiddleCenter);
            label.text = caption;
        }

        private static void StyleText(Text label, int size, Color color, TextAnchor alignment)
        {
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
        }

        private static T Child<T>(Transform parent, string name) where T : Component
        {
            var child = parent.Find(name);
            if (child != null) return child.GetComponent<T>();
            var widget = new GameObject(name, typeof(RectTransform), typeof(T));
            widget.transform.SetParent(parent, false);
            return widget.GetComponent<T>();
        }

        private static T Find<T>(RectTransform root, string name) where T : Component
        {
            foreach (var item in root.GetComponentsInChildren<T>(true))
            {
                if (item.name == name) return item;
            }
            throw new System.InvalidOperationException("Dispatch HUD is missing " + name);
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        private static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
        }
    }
}
