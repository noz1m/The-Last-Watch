using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Keeps the render resolution at the size the window system actually presents.
    /// <para>
    /// The macOS player is built without Retina support, so the OS gives the game a surface in points
    /// (e.g. 1512x982 on a 3024x1964 panel). In full-screen mode Unity still picked the panel's pixel resolution,
    /// rendered four times the pixels and then downscaled them to that surface: full Retina GPU cost with none of
    /// its sharpness, which dropped the M3 from a steady 120 fps to 35–60 fps. Matching the surface removes that
    /// waste with no visible loss, since the extra pixels were thrown away anyway.
    /// </para>
    /// </summary>
    public static class ReserveDisplayResolution
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MatchPresentedSurface()
        {
            if (Application.isEditor || Application.platform != RuntimePlatform.OSXPlayer) return;
            var display = Display.main;
            int surfaceWidth = display.systemWidth, surfaceHeight = display.systemHeight;
            var oversized = surfaceWidth > 0 && surfaceHeight > 0 &&
                            (Screen.width > surfaceWidth || Screen.height > surfaceHeight);
            Debug.Log($"RESERVE DISPLAY render {Screen.width}x{Screen.height}, surface {surfaceWidth}x{surfaceHeight}, " +
                $"mode {Screen.fullScreenMode}{(oversized ? " → matched to surface" : string.Empty)}");
            if (oversized) Screen.SetResolution(surfaceWidth, surfaceHeight, Screen.fullScreenMode);
        }
    }
}
