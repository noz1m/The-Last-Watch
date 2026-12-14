using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    // Pin the title to the top edge. Only crop the foreground on widescreen displays.
    internal static class ReserveBackdrop
    {
        internal static void Add(Transform parent)
        {
            var image = OperationsUi.Rect(parent, "Sunset", new Vector2(.5f, 1), Vector2.zero, Vector2.zero)
                .gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("ReserveSunset");
            image.raycastTarget = false;
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)image.texture.width / image.texture.height;
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }
    }
}
