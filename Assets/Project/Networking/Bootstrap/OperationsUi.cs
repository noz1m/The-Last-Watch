using System;
using System.Collections.Generic;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    internal enum FontRole
    {
        Regular,
        Medium,
        SemiBold,
        Bold,
        Mono,
        MonoMedium,
        MonoBold
    }

    internal enum ButtonVariant
    {
        Secondary,
        Primary,
        Danger,
        Ghost
    }

    /// <summary>
    /// Type scale of the design system, in reference pixels of a 1280×720 canvas.
    /// Every label snaps to one of these steps so screens share one rhythm.
    /// </summary>
    internal static class TypeScale
    {
        /// <summary>Overlines, map tags, OSD captions. The smallest allowed size.</summary>
        internal const int Caption = 12;
        /// <summary>Body text and dense lists.</summary>
        internal const int Body = 14;
        /// <summary>Buttons, list rows read from the chair, emphasized body.</summary>
        internal const int BodyLarge = 16;
        /// <summary>Panel and card titles.</summary>
        internal const int Title = 20;
        /// <summary>Section headings.</summary>
        internal const int Heading = 24;
        /// <summary>Screen titles.</summary>
        internal const int ScreenTitle = 28;
        /// <summary>Large screen headings and counters.</summary>
        internal const int Display = 36;
        /// <summary>Hero metrics.</summary>
        internal const int Hero = 48;

        private static readonly int[] Steps = { Caption, Body, BodyLarge, Title, Heading, ScreenTitle, Display, Hero, 72 };

        /// <summary>Returns the nearest scale step; ties round up so text never shrinks below its intent.</summary>
        internal static int Snap(int size)
        {
            var best = Steps[0];
            foreach (var step in Steps)
                if (Mathf.Abs(step - size) <= Mathf.Abs(best - size)) best = step;
            return best;
        }
    }

    /// <summary>8-point spacing grid and corner radii of the design system.</summary>
    internal static class Spacing
    {
        internal const int Xs = 4;
        internal const int S = 8;
        internal const int M = 12;
        internal const int L = 16;
        internal const int Xl = 24;
        internal const int Xxl = 32;

        /// <summary>Corner radius of in-world monitor elements.</summary>
        internal const int RadiusMonitor = 4;
        /// <summary>Corner radius of menu windows and cards.</summary>
        internal const int RadiusMenu = 6;
        /// <summary>Default control height.</summary>
        internal const int ControlHeight = 40;
    }

    internal static class OperationsUi
    {
        // Design System Palette — "Night Watchtower / Tactical Terminal"
        internal static readonly Color CanvasBg        = new Color32(10, 16, 20, 255);    // #0A1014
        internal static readonly Color Surface         = new Color32(17, 27, 34, 255);    // #111B22
        internal static readonly Color SurfaceElevated = new Color32(24, 38, 48, 255);    // #182630
        internal static readonly Color SurfaceInset    = new Color32(13, 21, 27, 255);    // #0D151B
        internal static readonly Color BorderSubtle    = new Color32(37, 56, 69, 255);    // #253845
        internal static readonly Color BorderFocus     = new Color32(59, 90, 110, 255);   // #3B5A6E

        internal static readonly Color Ink             = new Color32(232, 240, 242, 255); // #E8F0F2
        internal static readonly Color Muted           = new Color32(143, 166, 181, 255); // #8FA6B5
        internal static readonly Color DisabledInk     = new Color32(82, 103, 117, 255);  // #526775

        internal static readonly Color Primary         = new Color32(41, 138, 104, 255);  // #298A68
        internal static readonly Color PrimaryHover    = new Color32(51, 163, 123, 255);  // #33A37B
        internal static readonly Color PrimaryPressed  = new Color32(31, 110, 82, 255);   // #1F6E52
        internal static readonly Color Success         = new Color32(56, 201, 148, 255);  // #38C994

        internal static readonly Color Accent          = new Color32(82, 184, 196, 255);  // #52B8C4
        internal static readonly Color Warning         = new Color32(230, 169, 76, 255);  // #E6A94C
        internal static readonly Color Danger          = new Color32(217, 72, 72, 255);   // #D94848
        internal static readonly Color DangerHover     = new Color32(232, 93, 93, 255);   // #E85D5D
        internal static readonly Color DangerPressed   = new Color32(181, 54, 54, 255);   // #B53636

        internal static readonly Color ButtonFill      = new Color32(27, 42, 52, 255);    // #1B2A34
        internal static readonly Color ButtonHover     = new Color32(37, 58, 72, 255);    // #253A48
        internal static readonly Color ButtonSelected  = new Color32(32, 68, 79, 255);    // #20444F
        internal static readonly Color ButtonPressed   = new Color32(45, 77, 94, 255);    // #2D4D5E
        internal static readonly Color ButtonDisabled  = new Color32(21, 30, 36, 185);

        private static readonly Dictionary<FontRole, Font> FontCache = new();
        private static readonly Dictionary<int, Sprite> FillSpriteCache = new();
        private static readonly Dictionary<int, Sprite> BorderSpriteCache = new();
        private static Sprite circleSprite;
        private static Font fallbackFont;

        internal static Font GetFont(FontRole role = FontRole.Regular)
        {
            if (FontCache.TryGetValue(role, out var cached) && cached) return cached;
            var path = role switch
            {
                FontRole.Medium     => "Fonts/Inter-Medium",
                FontRole.SemiBold   => "Fonts/Inter-SemiBold",
                FontRole.Bold       => "Fonts/Inter-Bold",
                FontRole.Mono       => "Fonts/JetBrainsMono-Regular",
                FontRole.MonoMedium => "Fonts/JetBrainsMono-Medium",
                FontRole.MonoBold   => "Fonts/JetBrainsMono-Bold",
                _                   => "Fonts/Inter-Regular"
            };
            var loaded = Resources.Load<Font>(path);
            if (!loaded)
            {
                if (!fallbackFont) fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return fallbackFont;
            }
            FontCache[role] = loaded;
            return loaded;
        }

        /// <summary>
        /// Moves a Text onto the design-system fonts: built-in fonts become Inter, and a synthesized
        /// bold style becomes the real SemiBold face, since faux bold smears Inter's strokes.
        /// </summary>
        internal static void ApplyDefaultFont(Text target)
        {
            if (!target) return;
            var bold = target.fontStyle is FontStyle.Bold or FontStyle.BoldAndItalic;
            var font = target.font;
            var builtIn = !font || font.name is "LegacyRuntime" or "Arial";
            if (builtIn)
            {
                target.font = GetFont(bold ? FontRole.SemiBold : FontRole.Regular);
            }
            else if (bold && IsDesignFont(font))
            {
                target.font = GetFont(font.name.StartsWith("JetBrainsMono", StringComparison.Ordinal)
                    ? FontRole.MonoBold : FontRole.SemiBold);
            }
            else return;
            if (bold) target.fontStyle = target.fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
        }

        /// <summary>Sets the face of a label by role, clearing any synthesized style.</summary>
        internal static void SetRole(Text target, FontRole role)
        {
            if (!target) return;
            target.font = GetFont(role);
            target.fontStyle = FontStyle.Normal;
        }

        private static bool IsDesignFont(Font font) =>
            font.name.StartsWith("Inter", StringComparison.Ordinal) ||
            font.name.StartsWith("JetBrainsMono", StringComparison.Ordinal);

        internal static Sprite RoundedFillSprite(int radius = 6)
        {
            if (FillSpriteCache.TryGetValue(radius, out var cached) && cached) return cached;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UI_RoundedFill_R{radius}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var r = Mathf.Clamp(radius, 1, size / 2 - 2);
            var half = (size - 1) * 0.5f;
            var inner = half - r;
            for (var y = 0; y < size; y++)
            {
                var dy = Mathf.Max(0f, Mathf.Abs(y - half) - inner);
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(0f, Mathf.Abs(x - half) - inner);
                    var dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    var alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var pad = r + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            FillSpriteCache[radius] = sprite;
            return sprite;
        }

        internal static Sprite RoundedBorderSprite(int radius = 6, int thickness = 1)
        {
            var key = radius * 16 + thickness;
            if (BorderSpriteCache.TryGetValue(key, out var cached) && cached) return cached;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UI_RoundedBorder_R{radius}_T{thickness}",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var r = Mathf.Clamp(radius, 1, size / 2 - 2);
            var t = Mathf.Clamp(thickness, 1, 4);
            var half = (size - 1) * 0.5f;
            var inner = half - r;
            for (var y = 0; y < size; y++)
            {
                var dy = Mathf.Max(0f, Mathf.Abs(y - half) - inner);
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(0f, Mathf.Abs(x - half) - inner);
                    var dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    var outerAlpha = Mathf.Clamp01(0.5f - dist);
                    var innerAlpha = Mathf.Clamp01(0.5f - (dist + t));
                    var alpha = Mathf.Clamp01(outerAlpha - innerAlpha);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var pad = r + t + 2;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
            BorderSpriteCache[key] = sprite;
            return sprite;
        }

        private static Sprite menuWashSprite;

        /// <summary>
        /// A white wash for a left-aligned menu column over artwork: opaque on the left half, eased out
        /// to clear on the right, and clear across the top band so a logo baked into the art stays bright.
        /// </summary>
        internal static Sprite MenuWashSprite()
        {
            if (menuWashSprite) return menuWashSprite;
            const int width = 128, height = 64;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "UI_MenuWash",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                // v = 0 at the bottom edge; the logo occupies roughly the top 30 % of the screen.
                var v = y / (height - 1f);
                var vertical = 1f - Ease((v - .64f) / .08f);
                for (var x = 0; x < width; x++)
                {
                    var horizontal = 1f - Ease((x / (width - 1f) - .5f) / .5f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(horizontal * vertical * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            menuWashSprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0, .5f), 100f);
            return menuWashSprite;
        }

        internal static Sprite CircleSprite()
        {
            if (circleSprite) return circleSprite;
            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "UI_Circle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = center - 1f;
            for (var y = 0; y < size; y++)
            {
                var dy = y - center;
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    var alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return circleSprite;
        }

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

        internal static Color PriorityColor(IncidentPriority priority) => priority switch
        {
            IncidentPriority.Low => Muted,
            IncidentPriority.Normal => Accent,
            IncidentPriority.High => Warning,
            _ => Danger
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

        internal static Image AddBorder(Transform parent, Color color, int radius = 6, int thickness = 1)
        {
            var rect = Rect(parent, "Border", Vector2.zero, Vector2.zero, Vector2.zero);
            Fill(rect);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = RoundedBorderSprite(radius, thickness);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            return Card(parent, name, anchor, position, size, Surface, BorderSubtle, 6);
        }

        internal static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            Color? fill = null, Color? border = null, int radius = 6)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var surface = rect.gameObject.AddComponent<Image>();
            surface.sprite = RoundedFillSprite(radius);
            surface.type = Image.Type.Sliced;
            surface.color = fill ?? SurfaceElevated;
            surface.raycastTarget = false;
            AddBorder(rect, border ?? BorderSubtle, radius, 1);
            return rect;
        }

        internal static RectTransform Divider(Transform parent, Vector2 anchor, Vector2 position, float width, float height = 1f, Color? color = null)
        {
            var line = Rect(parent, "Divider", anchor, position, new Vector2(width, height));
            var img = line.gameObject.AddComponent<Image>();
            img.color = color ?? BorderSubtle;
            img.raycastTarget = false;
            return line;
        }

        internal static Image StatusDot(Transform parent, string name, Vector2 anchor, Vector2 position, float diameter, Color color)
        {
            var rect = Rect(parent, name, anchor, position, new Vector2(diameter, diameter));
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = CircleSprite();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static (RectTransform Track, Image Fill) ProgressBar(Transform parent, string name, Rect bounds,
            Color fillColor, Color? trackColor = null, int radius = 3)
        {
            var track = Rect(parent, name, Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.sprite = RoundedFillSprite(radius);
            trackImg.type = Image.Type.Sliced;
            trackImg.color = trackColor ?? SurfaceInset;
            trackImg.raycastTarget = false;

            var fillRect = Rect(track, "Fill", Vector2.up, Vector2.zero, bounds.size);
            var fillImg = fillRect.gameObject.AddComponent<Image>();
            fillImg.sprite = RoundedFillSprite(radius);
            fillImg.type = Image.Type.Sliced;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;
            return (track, fillImg);
        }

        internal static Text Label(Transform parent, string content, Rect bounds, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, FontRole role = FontRole.Regular)
        {
            var label = Rect(parent, "Label", Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size).gameObject.AddComponent<Text>();
            label.font = GetFont(role);
            label.fontSize = TypeScale.Snap(size);
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.SetLocalized(content);
            return label;
        }

        internal static Text MonoLabel(Transform parent, string content, Rect bounds, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            return Label(parent, content, bounds, size, color, align, bold ? FontRole.MonoBold : FontRole.Mono);
        }

        internal const float KeyCapHeight = 28f;

        /// <summary>Legend on both desk monitors: the same three keys everywhere at the desk.</summary>
        internal static readonly (string Key, string Action)[] DeskKeys =
        {
            ("Q", "⟦hud.other_monitor⟧"), ("E", "⟦hud.stand_up⟧"), ("Esc", "⟦hud.back_or_menu⟧")
        };

        /// <summary>
        /// A legend of key caps, each followed by what the key does: "[Q] Other monitor   [E] Stand up".
        /// The row sizes itself to its content and grows from <paramref name="anchor"/>, which is also its pivot.
        /// </summary>
        internal static RectTransform KeyHints(Transform parent, string name, Vector2 anchor, Vector2 position,
            (string Key, string Action)[] items, Color actionColor, bool shadow = false, float gap = Spacing.Xl)
        {
            var row = Rect(parent, name, anchor, position, new Vector2(0, KeyCapHeight));
            var keys = new System.Collections.Generic.List<Text>();
            var actions = new System.Collections.Generic.List<Text>();
            foreach (var (keyText, actionText) in items)
            {
                var cap = Card(row, "Key " + keyText, Vector2.zero, Vector2.zero, new Vector2(KeyCapHeight, KeyCapHeight),
                    SurfaceElevated, BorderFocus, Spacing.RadiusMonitor);
                var key = MonoLabel(cap, keyText, new Rect(0, 0, KeyCapHeight, KeyCapHeight), TypeScale.Caption, Ink,
                    TextAnchor.MiddleCenter, true);
                key.resizeTextForBestFit = false;
                keys.Add(key);
                var label = Label(row, actionText, new Rect(0, 0, 10, KeyCapHeight), TypeScale.Body, actionColor);
                label.resizeTextForBestFit = false;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var labelRect = (RectTransform)label.transform;
                labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = Vector2.zero;
                actions.Add(label);
                if (shadow)
                {
                    var drop = label.gameObject.AddComponent<Shadow>();
                    drop.effectColor = new Color(0, 0, 0, .7f);
                    drop.effectDistance = new Vector2(1, -1);
                }
            }
            void Layout()
            {
                var x = 0f;
                for (int i = 0; i < items.Length; i++)
                {
                    var key = keys[i];
                    key.SetLocalized(WatchKeys.Hint(items[i].Key));
                    var cap = (RectTransform)key.transform.parent;
                    var capWidth = Mathf.Max(KeyCapHeight, Mathf.Ceil(key.preferredWidth) + Spacing.L);
                    cap.sizeDelta = new Vector2(capWidth, KeyCapHeight);
                    cap.anchoredPosition = new Vector2(x, 0);
                    key.rectTransform.sizeDelta = cap.sizeDelta;
                    var label = actions[i];
                    var width = Mathf.Ceil(label.preferredWidth);
                    label.rectTransform.anchoredPosition = new Vector2(x + capWidth + Spacing.S, 0);
                    label.rectTransform.sizeDelta = new Vector2(width, KeyCapHeight);
                    x += capWidth + Spacing.S + width + gap;
                }
                row.sizeDelta = new Vector2(Mathf.Max(0, x - gap), KeyCapHeight);
            }
            row.gameObject.AddComponent<KeyHintLayout>().Initialize(Layout);
            return row;
        }

        internal static (RectTransform Box, Text Text) Badge(Transform parent, string content, Rect bounds,
            Color background, Color foreground, FontRole role = FontRole.SemiBold, int fontSize = 12)
        {
            var box = Card(parent, "Badge", Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size,
                background, new Color(foreground.r, foreground.g, foreground.b, 0.35f), 4);
            var text = Label(box, content, new Rect(6, 0, bounds.width - 12, bounds.height),
                fontSize, foreground, TextAnchor.MiddleCenter, role);
            return (box, text);
        }

        internal static Button Button(Transform parent, string caption, Rect bounds, Action click, bool primary = false)
        {
            return Button(parent, caption, bounds, click, primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
        }

        internal static Button Button(Transform parent, string caption, Rect bounds, Action click, ButtonVariant variant)
        {
            var rect = Rect(parent, caption, Vector2.up, new Vector2(bounds.x, -bounds.y), bounds.size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = RoundedFillSprite(4);
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            AddBorder(rect, variant == ButtonVariant.Ghost ? Color.clear : BorderSubtle, 4, 1);
            Style(button, variant);
            var label = Label(rect, caption, new Rect(10, 2, bounds.width - 20, bounds.height - 4),
                TypeScale.BodyLarge, Ink, TextAnchor.MiddleCenter,
                variant == ButtonVariant.Primary ? FontRole.SemiBold : FontRole.Medium);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = TypeScale.Caption;
            label.resizeTextMaxSize = TypeScale.BodyLarge;
            button.onClick.AddListener(() => click());
            return button;
        }

        internal static void Style(Button button, bool primary = false)
        {
            Style(button, primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
        }

        internal static void Style(Button button, ButtonVariant variant)
        {
            if (!button || !button.image) return;
            if (!button.image.sprite)
            {
                button.image.sprite = RoundedFillSprite(4);
                button.image.type = Image.Type.Sliced;
            }
            button.image.color = Color.white;
            var colors = button.colors;
            switch (variant)
            {
                case ButtonVariant.Primary:
                    colors.normalColor = Primary;
                    colors.highlightedColor = PrimaryHover;
                    colors.selectedColor = PrimaryHover;
                    colors.pressedColor = PrimaryPressed;
                    colors.disabledColor = ButtonDisabled;
                    break;
                case ButtonVariant.Danger:
                    colors.normalColor = Danger;
                    colors.highlightedColor = DangerHover;
                    colors.selectedColor = DangerHover;
                    colors.pressedColor = DangerPressed;
                    colors.disabledColor = ButtonDisabled;
                    break;
                case ButtonVariant.Ghost:
                    colors.normalColor = new Color32(255, 255, 255, 0);
                    colors.highlightedColor = new Color32(37, 58, 72, 160);
                    colors.selectedColor = new Color32(37, 58, 72, 180);
                    colors.pressedColor = new Color32(45, 77, 94, 210);
                    colors.disabledColor = new Color32(255, 255, 255, 0);
                    break;
                default:
                    colors.normalColor = ButtonFill;
                    colors.highlightedColor = ButtonHover;
                    colors.selectedColor = ButtonSelected;
                    colors.pressedColor = ButtonPressed;
                    colors.disabledColor = ButtonDisabled;
                    break;
            }
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            button.image.canvasRenderer.SetColor(button.interactable ? colors.normalColor : colors.disabledColor);

            var border = button.transform.Find("Border")?.GetComponent<Image>();
            if (border)
            {
                border.color = variant switch
                {
                    ButtonVariant.Primary => new Color32(84, 198, 157, 140),
                    ButtonVariant.Danger  => new Color32(242, 128, 128, 150),
                    ButtonVariant.Ghost   => Color.clear,
                    _                     => BorderSubtle
                };
            }
        }

        /// <summary>
        /// Selection state for choice controls (segments, tabs, cards): accent outline and raised fill.
        /// Choice is never shown with the primary color, which is reserved for the one main action.
        /// </summary>
        internal static void SetSelected(Button button, bool selected)
        {
            if (!button) return;
            var colors = button.colors;
            colors.normalColor = selected ? ButtonSelected : ButtonFill;
            colors.highlightedColor = colors.selectedColor = selected ? ButtonSelected : ButtonHover;
            colors.pressedColor = ButtonPressed;
            colors.disabledColor = selected ? ButtonSelected : ButtonDisabled;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var border = button.transform.Find("Border")?.GetComponent<Image>();
            if (border) border.color = selected ? Accent : BorderSubtle;
        }

        /// <summary>A row of mutually exclusive options; returns the buttons in order for <see cref="SetSelected"/>.</summary>
        internal static Button[] Segmented(Transform parent, string[] captions, Rect bounds, Action<int> choose, float gap = 6f)
        {
            var buttons = new Button[captions.Length];
            var width = (bounds.width - gap * (captions.Length - 1)) / captions.Length;
            for (var i = 0; i < captions.Length; i++)
            {
                var index = i;
                buttons[i] = Button(parent, captions[i], new Rect(bounds.x + i * (width + gap), bounds.y, width, bounds.height),
                    () => choose(index));
            }
            return buttons;
        }

        internal static void Caption(Button button, string value)
        {
            var text = button ? button.GetComponentInChildren<Text>() : null;
            if (text) text.SetLocalized(value);
        }
    }
}
