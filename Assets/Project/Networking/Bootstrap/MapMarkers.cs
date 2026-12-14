using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Session annotations in terrain metres, shared by the desk and the expanded chart.</summary>
    internal sealed class MapMarkers
    {
        internal const string User = "user";
        internal sealed class Marker
        {
            internal Vector2 Point { get; private set; }
            internal readonly string Layer, Symbol, Tooltip;
            internal readonly Color Tint;
            internal readonly bool Draggable;
            internal event Action<Marker> Clicked, Moved;
            internal event Action<Marker, bool> Hovered;

            internal Marker(Vector2 point, string layer, string symbol, string tooltip, Color tint, bool draggable)
            {
                Point = point;
                Layer = layer;
                Symbol = symbol;
                Tooltip = tooltip;
                Tint = tint;
                Draggable = draggable;
            }

            internal void Click() => Clicked?.Invoke(this);
            internal void Hover(bool over) => Hovered?.Invoke(this, over);
            internal void Move(Vector2 point)
            {
                if (!Draggable || Point == point) return;
                Point = point;
                Moved?.Invoke(this);
            }
        }

        private readonly List<Marker> items = new();
        private readonly HashSet<string> hidden = new();
        internal IReadOnlyList<Marker> Items => items;
        internal bool Visible(string layer) => !hidden.Contains(layer);
        internal void SetVisible(string layer, bool visible)
        {
            if (visible) hidden.Remove(layer);
            else hidden.Add(layer);
        }

        internal Marker AddMarker(float x, float y, string layer = User, string symbol = "✦",
            string tooltip = null, Color? tint = null, bool draggable = true)
        {
            var item = new Marker(new Vector2(x, y), layer, symbol, tooltip,
                tint ?? new Color32(255, 196, 99, 255), draggable);
            items.Add(item);
            return item;
        }

        internal void Remove(Marker marker) => items.Remove(marker);
    }
}
