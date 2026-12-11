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
        /// Russian player-facing sector names by stable sector ID: full form for CCTV and panels,
        /// short form for the map markers on tower A's left monitor.
        /// </summary>
        /// <summary>Russian player-facing incident type name.</summary>
        internal static string IncidentTypeName(IncidentType type) => type switch
        {
            IncidentType.LostTourist => "Потерявшийся турист",
            IncidentType.Fire => "Пожар",
            IncidentType.FenceBreach => "Повреждение ограждения",
            IncidentType.InjuredAnimal => "Раненое животное",
            IncidentType.EquipmentFailure => "Отказ оборудования",
            IncidentType.Trespass => "Нарушитель",
            IncidentType.Poaching => "Браконьерство",
            _ => type.ToString()
        };

        /// <summary>Russian player-facing priority name; the same words as tower B's priority buttons.</summary>
        internal static string PriorityName(IncidentPriority priority) => priority switch
        {
            IncidentPriority.Low => "Низкий",
            IncidentPriority.Normal => "Обычный",
            IncidentPriority.High => "Высокий",
            _ => "Критический"
        };

        /// <summary>Russian player-facing incident status for the maps; an unpublished incident is a raw signal that only tower B sees.</summary>
        internal static string IncidentStatusName(Incident incident) => incident.Status switch
        {
            IncidentStatus.Reported => incident.IsPublished ? "Ожидает бригаду" : "СИГНАЛ · ожидает публикации",
            IncidentStatus.Escalated => "Эскалация · ожидает бригаду",
            IncidentStatus.Assigned => "Бригада назначена",
            _ => "Закрыто"
        };

        internal static readonly Dictionary<string, (string Full, string Short)> SectorNames = new()
        {
            [ReserveSectors.NorthernWetlands] = ("Северные болота", "Болота"),
            [ReserveSectors.SouthernForest] = ("Южный лес", "Южный лес"),
            [ReserveSectors.SharedBorder] = ("Общая граница", "Граница"),
            [ReserveSectors.EastCampground] = ("Восточный кемпинг", "Вост. кемпинг"),
            [ReserveSectors.WestAccessRoad] = ("Западная дорога", "Зап. дорога"),
            [ReserveSectors.RangerBase] = ("База егерей", "База егерей"),
            [ReserveSectors.FireStation] = ("Пожарная часть", "Пожарная часть"),
            [ReserveSectors.ForestLake] = ("Лесное озеро", "Лесное озеро"),
            [ReserveSectors.RiverValley] = ("Речная долина", "Речная долина")
        };

        internal static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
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
            label.text = content;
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

        internal static void Caption(Button button, string value) => button.GetComponentInChildren<Text>().text = value;
    }
}
