using System;
using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    internal static class OperationsUi
    {
        internal static readonly Color Surface = new Color32(19, 28, 35, 255);
        internal static readonly Color Ink = new Color32(231, 239, 242, 255);
        internal static readonly Color Muted = new Color32(159, 179, 193, 255);
        internal static readonly Color Accent = new Color32(126, 214, 195, 255);
        internal static readonly Color Warning = new Color32(237, 171, 130, 255);
        private static readonly Color ButtonFill = new Color32(32, 47, 58, 255);

        /// <summary>
        /// Localized sector names by stable sector ID: full form for CCTV and panels,
        /// short form for the map markers on tower A's left monitor.
        /// </summary>
        /// <summary>Localized incident type name.</summary>
        internal static string IncidentTypeName(IncidentType type) => type switch
        {
            IncidentType.LostTourist => "⟦operationsUi.lost_hiker⟧",
            IncidentType.Fire => "⟦operationsUi.fire⟧",
            IncidentType.FenceBreach => "⟦operationsUi.fence_damage⟧",
            IncidentType.InjuredAnimal => "⟦operationsUi.injured_animal⟧",
            IncidentType.EquipmentFailure => "⟦operationsUi.equipment_failure⟧",
            IncidentType.Trespass => "⟦operationsUi.trespasser⟧",
            IncidentType.Poaching => "⟦operationsUi.poaching⟧",
            _ => type.ToString()
        };

        /// <summary>Localized priority name; the same words as tower B's priority buttons.</summary>
        internal static string PriorityName(IncidentPriority priority) => priority switch
        {
            IncidentPriority.Low => "⟦operationsConsole.low⟧",
            IncidentPriority.Normal => "⟦operationsConsole.normal⟧",
            IncidentPriority.High => "⟦operationsConsole.high⟧",
            _ => "⟦operationsConsole.critical⟧"
        };

        /// <summary>Localized incident status for the maps; an unpublished incident is a raw signal that only tower B sees.</summary>
        internal static string IncidentStatusName(Incident incident) => incident.Status switch
        {
            IncidentStatus.Reported => incident.IsPublished ? "⟦operationsUi.awaiting_team⟧" : "⟦operationsUi.signal_unpublished⟧",
            IncidentStatus.Escalated => "⟦operationsUi.escalated_awaiting_team⟧",
            IncidentStatus.Assigned => "⟦operationsUi.team_assigned⟧",
            _ => "⟦operationsUi.closed⟧"
        };

        internal static readonly Dictionary<string, (string Full, string Short)> SectorNames = new()
        {
            [ReserveSectors.NorthernWetlands] = ("⟦operationsUi.north_marshes⟧", "⟦operationsUi.marshes⟧"),
            [ReserveSectors.SouthernForest] = ("⟦operationsUi.south_forest⟧", "⟦operationsUi.south_forest⟧"),
            [ReserveSectors.SharedBorder] = ("⟦operationsUi.shared_boundary⟧", "⟦operationsUi.boundary⟧"),
            [ReserveSectors.EastCampground] = ("⟦operationsUi.east_campground⟧", "⟦operationsUi.e_camp⟧"),
            [ReserveSectors.WestAccessRoad] = ("⟦operationsUi.west_road⟧", "⟦operationsUi.w_road⟧"),
            [ReserveSectors.RangerBase] = ("⟦operationsUi.ranger_base⟧", "⟦operationsUi.ranger_base⟧"),
            [ReserveSectors.FireStation] = ("⟦operationsUi.fire_station⟧", "⟦operationsUi.fire_station⟧"),
            [ReserveSectors.ForestLake] = ("⟦operationsUi.forest_lake⟧", "⟦operationsUi.forest_lake⟧"),
            [ReserveSectors.RiverValley] = ("⟦operationsUi.river_valley⟧", "⟦operationsUi.river_valley⟧")
        };

        internal static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var node = new GameObject(LocalizationManager.HierarchyName(name), typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
            node.anchorMin = node.anchorMax = node.pivot = anchor;
            node.anchoredPosition = position;
            node.sizeDelta = size;
            return node;
        }

        internal static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        internal static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var surface = rect.gameObject.AddComponent<Image>();
            surface.color = Surface;
            surface.raycastTarget = false;
            var line = Rect(rect, "Top rule", Vector2.up, Vector2.zero, new Vector2(0, 1));
            line.anchorMax = Vector2.one;
            line.gameObject.AddComponent<Image>().color = new Color32(63, 87, 101, 255);
            line.GetComponent<Image>().raycastTarget = false;
            return rect;
        }

        internal static Text Label(Transform parent, string content, Rect bounds, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = Rect(parent, "Label", Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.SetLocalized(content);
            return label;
        }

        internal static Button Button(Transform parent, string caption, Rect bounds, Action click, bool primary = false)
        {
            var rect = Rect(parent, caption, Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Style(button, primary);
            var label = Label(rect, caption, new Rect(7, 2, bounds.width - 14, bounds.height - 4),
                16, Ink, TextAnchor.MiddleCenter);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 11;
            label.resizeTextMaxSize = 16;
            button.onClick.AddListener(() => click());
            return button;
        }

        internal static void Style(Button button, bool primary = false)
        {
            if (!button.image) return;
            button.image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = primary ? new Color32(32, 95, 89, 255) : ButtonFill;
            colors.highlightedColor = new Color32(45, 70, 84, 255);
            colors.selectedColor = new Color32(39, 97, 98, 255);
            colors.pressedColor = new Color32(58, 120, 118, 255);
            colors.disabledColor = new Color32(32, 39, 39, 175);
            colors.fadeDuration = .14f;
            button.colors = colors;
            button.image.canvasRenderer.SetColor(button.interactable ? colors.normalColor : colors.disabledColor);
        }

        internal static void Caption(Button button, string value) => button.GetComponentInChildren<Text>().SetLocalized(value);
    }
}
