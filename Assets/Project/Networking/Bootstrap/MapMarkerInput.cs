using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLastWatch.Networking.Bootstrap
{
    // Keep the grabbed object stable even if a periodic sensor refresh reorders pooled buttons.
    internal sealed class MapMarkerInput : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal SecurityMapGraphic Chart;
        internal MapMarkers.Marker Item;
        internal System.Action<bool> Hover;
        internal System.Action<MapMarkers.Marker> Moved;
        private MapMarkers.Marker grabbed;
        private Vector2 offset;
        public void OnPointerEnter(PointerEventData e) => Hover(true);
        public void OnPointerExit(PointerEventData e) => Hover(false);

        public void OnBeginDrag(PointerEventData e)
        {
            Chart.OnBeginDrag(e);
            if (Item == null || !Item.Draggable || e.button != PointerEventData.InputButton.Left) return;
            if (!Chart.Local(e.pressPosition,
                e.pressEventCamera, out var start)) return;
            grabbed = Item;
            offset = Chart.Project(Chart.ToUV(Item.Point)) - start;
        }

        public void OnDrag(PointerEventData e)
        {
            if (grabbed == null) { Chart.OnDrag(e); return; }
            if (!Chart.Local(e.position,
                e.pressEventCamera, out var local)) return;
            grabbed.Move(Chart.ReadPoint(local + offset));
            Moved(grabbed);
        }

        public void OnEndDrag(PointerEventData e)
        {
            grabbed = null;
            Chart.OnEndDrag(e);
        }

        private void OnDisable() => grabbed = null;
    }
}
