using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(CanvasRenderer))]

    internal sealed class SecurityMapGraphic : MaskableGraphic, IScrollHandler, IDragHandler, IPointerClickHandler
    {
        internal float Zoom { get; private set; } = 1;
        internal Vector2 Pan { get; private set; }
        internal bool ShowGrid = true;
        internal bool ShowPerimeter = true;
        internal System.Action ViewChanged;
        internal System.Action<Vector2> MapClicked;
        internal Vector2 MapSize
        {
            get
            {
                var size = rectTransform.rect.size;
                return size;
            }
        }
        private static readonly Vector2[] Perimeter = {
            new(.14f,.67f), new(.11f,.83f), new(.22f,.94f), new(.56f,.94f),
            new(.87f,.84f), new(.92f,.6f), new(.9f,.24f), new(.73f,.09f),
            new(.32f,.10f), new(.16f,.18f), new(.15f,.43f), new(.14f,.67f)
        };

        internal void SetZoom(float value)
        {
            Zoom = Mathf.Clamp(value, 1, 3);
            ClampPan();
            Changed();
        }

        internal void ResetView()
        {
            Zoom = 1;
            Pan = Vector2.zero;
            Changed();
        }

        /// <summary>Moves the view by a pixel offset, clamped to the map edges like a drag.</summary>
        internal void PanBy(Vector2 delta)
        {
            Pan += delta;
            ClampPan();
            Changed();
        }

        public void OnScroll(PointerEventData eventData) => SetZoom(Zoom + .2f * Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f));

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position,
                    eventData.pressEventCamera, out var current) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position - eventData.delta,
                    eventData.pressEventCamera, out var previous)) return;
            Pan += current - previous;
            ClampPan();
            Changed();
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (data.dragging || data.button != PointerEventData.InputButton.Left ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position,
                    data.pressEventCamera, out var local)) return;
            var position = new Vector2((local.x - Pan.x) / (MapSize.x * Zoom), (local.y - Pan.y) / (MapSize.y * Zoom)) + Vector2.one * .5f;
            if (position.x >= 0 && position.x <= 1 && position.y >= 0 && position.y <= 1)
                MapClicked?.Invoke(position);
        }

        private void ClampPan()
        {
            var edge = Vector2.Max(Vector2.zero, (MapSize * Zoom - rectTransform.rect.size) * .5f);
            Pan = new Vector2(Mathf.Clamp(Pan.x, -edge.x, edge.x), Mathf.Clamp(Pan.y, -edge.y, edge.y));
        }

        private void Changed()
        {
            SetVerticesDirty();
            ViewChanged?.Invoke();
        }

        internal Vector2 Project(Vector2 normalized) =>
            Vector2.Scale(normalized - Vector2.one * .5f, MapSize * Zoom) + Pan;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (ShowGrid)
            {
                var grid = new Color32(124, 164, 149, 105);
                for (var i = 0; i <= 12; i++)
                {
                    var axis = i / 12f;
                    Line(new Vector2(axis, 0), new Vector2(axis, 1), i % 4 == 0 ? 1.8f : .65f, grid);
                    Line(new Vector2(0, axis), new Vector2(1, axis), i % 4 == 0 ? 1.8f : .65f, grid);
                }
            }
            if (ShowPerimeter)
            {
                var amber = new Color32(222, 170, 105, 210);
                for (var i = 1; i < Perimeter.Length; i++)
                {
                    var a = Perimeter[i - 1];
                    var b = Perimeter[i];
                    var segments = Mathf.CeilToInt(Vector2.Distance(a, b) * 54);
                    for (var j = 0; j < segments; j++)
                        Line(Vector2.Lerp(a, b, j / (float)segments), Vector2.Lerp(a, b, (j + .66f) / segments), 1.6f, amber);
                }
            }

            void Line(Vector2 start, Vector2 end, float width, Color32 tint)
            {
                var a = Project(start);
                var b = Project(end);
                var normal = Vector2.Perpendicular(b - a).normalized * (width * .5f);
                var index = mesh.currentVertCount;
                mesh.AddVert(a - normal, tint, Vector2.zero);
                mesh.AddVert(a + normal, tint, Vector2.zero);
                mesh.AddVert(b + normal, tint, Vector2.zero);
                mesh.AddVert(b - normal, tint, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
