using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(CanvasRenderer))]

    internal sealed class SecurityMapGraphic : MaskableGraphic, IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerMoveHandler, IPointerExitHandler, IPointerDownHandler
    {
        private Material chartMaterial;
        internal void BindChart(RawImage chart)
        {
            var shader = Resources.Load<Shader>("ReserveChart");
            if (shader && shader.isSupported) chart.material = chartMaterial = new Material(shader);
        }

        protected override void OnDestroy()
        {
            if (chartMaterial) Destroy(chartMaterial);
            base.OnDestroy();
        }

        internal float Zoom { get; private set; } = 1;
        internal Vector2 Pan { get; private set; }
        private bool grid = true, perimeter = true;
        internal bool ShowGrid
        {
            get => grid;
            set { if (grid != value) { grid = value; SetVerticesDirty(); } }
        }
        internal float WorldWidth;
        internal float ScaleMeters => Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(165f * WorldWidth / (MapSize.x * Zoom))));
        internal bool ShowPerimeter
        {
            get => perimeter;
            set { if (perimeter != value) { perimeter = value; SetVerticesDirty(); } }
        }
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

        internal Vector2 Extent;
        internal System.Action<Vector2?> CursorMoved;
        private Vector2 velocity, focus, cursor;
        private float targetZoom = 1;
        private bool hovering;
        private const float MaxZoom = 8;

        // The lower-left corner is (0, 0). Snap only at the input boundary, never during projection.
        internal Vector2 ToMeters(Vector2 uv) => Vector2.Scale(uv, Extent);
        internal Vector2 ToUV(Vector2 meters) => new(meters.x / Extent.x, meters.y / Extent.y);
        internal Vector2 Unproject(Vector2 local)
        {
            var d = (local - Pan) / Zoom;
            return new Vector2(d.x / MapSize.x + .5f, d.y / MapSize.y + .5f);
        }

        internal Vector2 ReadPoint(Vector2 local)
        {
            var m = ToMeters(Unproject(local));
            return new Vector2(Mathf.Clamp(Mathf.Round(m.x * 100) * .01f, 0, Extent.x),
                Mathf.Clamp(Mathf.Round(m.y * 100) * .01f, 0, Extent.y));
        }

        internal void SetZoom(float value)
        {
            StopMotion();
            targetZoom = Mathf.Clamp(value, 1, MaxZoom);
            ZoomAround(targetZoom, Vector2.zero);
        }

        internal void ZoomAround(float scale, Vector2 point)
        {
            var next = Mathf.Clamp(scale, 1, MaxZoom);
            Pan = point + (Pan - point) * (next / Zoom);
            Zoom = next;
            ClampPan();
            Changed();
        }

        internal void ResetView() => SetZoom(1);

        internal void PanBy(Vector2 delta)
        {
            Pan += delta;
            ClampPan();
            Changed();
        }

        public void OnScroll(PointerEventData e)
        {
            if (!Local(e.position, e.enterEventCamera, out focus)) return;
            velocity = Vector2.zero;
            targetZoom = Mathf.Clamp(targetZoom * Mathf.Pow(1.22f, Mathf.Clamp(e.scrollDelta.y, -1, 1)), 1, MaxZoom);
        }

        internal bool Local(Vector2 screen, Camera camera, out Vector2 point)
        {
            if (!camera)
                return RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, null, out point);

            // A desk unit is only 0.742 mm. Intersect in coordinates relative to the screen
            // centre, avoiding a float world hit hundreds of metres from the origin.
            var center = camera.WorldToScreenPoint(rectTransform.position);
            var viewport = camera.pixelRect;
            var ndc = (screen - viewport.center) * 2;
            ndc = new Vector2(ndc.x / viewport.width, ndc.y / viewport.height);
            var projection = camera.projectionMatrix;
            var view = camera.worldToCameraMatrix;
            Vector2 Axis(Vector3 axis)
            {
                Vector4 d = view.MultiplyVector(rectTransform.TransformVector(axis));
                var clip = projection * d;
                return new Vector2(clip.x, clip.y) - ndc * clip.w;
            }
            var x = Axis(Vector3.right);
            var y = Axis(Vector3.up);
            var det = x.x * y.y - x.y * y.x;
            point = default;
            if (center.z <= 0 || Mathf.Abs(det) < 1e-14f) return false;
            var rhs = screen - (Vector2)center;
            rhs = new Vector2(rhs.x / viewport.width, rhs.y / viewport.height) * (2 * (camera.orthographic ? 1 : center.z));
            point = new Vector2(rhs.x * y.y - rhs.y * y.x, x.x * rhs.y - x.y * rhs.x) / det;
            return true;
        }

        public void OnPointerMove(PointerEventData e)
        {
            hovering = Local(e.position, e.enterEventCamera, out cursor);
            if (hovering) CursorMoved?.Invoke(ReadPoint(cursor));
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovering = false;
            CursorMoved?.Invoke(null);
        }

        internal void StopMotion()
        {
            velocity = Vector2.zero;
            dragging = false;
            targetZoom = Zoom;
        }

        protected override void OnDisable()
        {
            StopMotion();
            hovering = false;
            CursorMoved?.Invoke(null);
            base.OnDisable();
        }

        public void OnPointerDown(PointerEventData e) => StopMotion();
        public void OnBeginDrag(PointerEventData e)
        {
            e.eligibleForClick = false;
            StopMotion();
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left ||
                !Local(e.position, e.pressEventCamera, out var current) ||
                !Local(e.position - e.delta, e.pressEventCamera, out var previous)) return;
            var delta = current - previous;
            velocity = Vector2.ClampMagnitude(delta / Mathf.Max(Time.unscaledDeltaTime, .004f), 2200);
            PanBy(delta);
            dragging = true;
            lastDrag = Time.unscaledTime;
        }

        private bool dragging;
        private float lastDrag;
        public void OnEndDrag(PointerEventData e)
        {
            dragging = false;
            if (Time.unscaledTime - lastDrag > .08f) velocity = Vector2.zero;
        }

        private void Update()
        {
            if (dragging) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (Zoom != targetZoom)
            {
                float next = Mathf.Lerp(Zoom, targetZoom, 1 - Mathf.Exp(-18 * dt));
                ZoomAround(Mathf.Abs(next - targetZoom) < .001f ? targetZoom : next, focus);
            }
            else if (velocity.sqrMagnitude > 1)
            {
                var before = Pan;
                float friction = Mathf.Exp(-8 * dt);
                PanBy(velocity * ((1 - friction) / 8));
                velocity = before == Pan ? Vector2.zero : velocity * friction;
            }
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.dragging || e.button != PointerEventData.InputButton.Left ||
                !Local(e.position, e.pressEventCamera, out var local) || !rectTransform.rect.Contains(local)) return;
            MapClicked?.Invoke(ReadPoint(local));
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
            if (hovering) CursorMoved?.Invoke(ReadPoint(cursor));
        }

        internal Vector2 Project(Vector2 normalized) =>
            Vector2.Scale(normalized - Vector2.one * .5f, MapSize * Zoom) + Pan;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (ShowGrid)
            {
                var grid = new Color32(210, 230, 192, 62);
                for (var i = 1; i < 12; i++)
                {
                    float axis = i / 12f;
                    if (i % 4 != 0)
                    {
                        Line(new Vector2(axis, 0), new Vector2(axis, 1), .65f, grid);
                        Line(new Vector2(0, axis), new Vector2(1, axis), .65f, grid);
                        continue;
                    }
                    // Fine, pale contours separate the nine operational sectors.
                    var boundary = new Color32(220, 236, 177, 165);
                    Vector2 last = new Vector2(0, axis);
                    for (int step = 1; step <= 96; step++)
                    {
                        float x = step / 96f;
                        float offset = Mathf.Sin(x * 22 + i) * .016f + Mathf.Sin(x * 59 + i) * .005f;
                        var next = new Vector2(x, axis + offset);
                        Line(last, next, 1.3f, boundary);
                        Line(new Vector2(last.y, last.x), new Vector2(next.y, next.x), 1.3f, boundary);
                        last = next;
                    }
                }
            }
            if (ShowPerimeter)
            {
                var edge = new Color32(251, 238, 196, 234);
                for (var i = 1; i < Perimeter.Length; i++)
                {
                    var a = Project(Perimeter[i - 1]);
                    var b = Project(Perimeter[i]);
                    var segments = Mathf.CeilToInt(Vector2.Distance(a, b) / 12f);
                    for (var j = 0; j < segments; j++)
                    {
                        var p = Vector2.Lerp(a, b, j / (float)segments);
                        Stroke(p, Vector2.Lerp(a, b, (j + .69f) / segments), 1.65f, edge);
                        if (j % 4 != 0) continue;
                        var slash = new Vector2(3.5f, 3.5f);
                        Stroke(p - slash, p + slash, 1.35f, edge);
                        slash.x *= -1;
                        Stroke(p - slash, p + slash, 1.35f, edge);
                    }
                }
            }
            if (WorldWidth > 0)
            {
                var ink = new Color32(243, 243, 225, 245);
                var center = MapSize * .5f - new Vector2(38, 39);
                for (int i = 0; i < 4; i++)
                {
                    var axis = Quaternion.Euler(0, 0, i * 90) * Vector2.up;
                    var tip = center + (Vector2)axis * (i == 0 ? 23 : 16);
                    var side = Vector2.Perpendicular(axis) * 4;
                    Stroke(center - side, tip, 1.7f, ink);
                    Stroke(center + side, tip, 1.7f, ink);
                    if (i == 0) Stroke(center, tip, 3, ink);
                }
                var right = new Vector2(MapSize.x * .5f - 18, -MapSize.y * .5f + 14);
                var left = right - Vector2.right * (MapSize.x * Zoom * ScaleMeters / WorldWidth);
                Stroke(left, right, 2, ink);
                for (int j = 0; j <= 4; j++)
                {
                    var pos = Vector2.Lerp(left, right, j / 4f);
                    Stroke(pos, pos + Vector2.up * (j % 2 == 0 ? 8 : 4), 1.6f, ink);
                }
            }

            void Line(Vector2 start, Vector2 end, float width, Color32 tint)
            {
                Stroke(Project(start), Project(end), width, tint);
            }

            void Stroke(Vector2 a, Vector2 b, float width, Color32 tint)
            {
                var clip = MapSize * .5f + Vector2.one * 4;
                if (Mathf.Min(a.x, b.x) > clip.x || Mathf.Max(a.x, b.x) < -clip.x ||
                    Mathf.Min(a.y, b.y) > clip.y || Mathf.Max(a.y, b.y) < -clip.y) return;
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
