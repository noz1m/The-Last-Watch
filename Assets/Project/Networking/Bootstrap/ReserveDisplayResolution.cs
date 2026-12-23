using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Keeps the render resolution at the size the window system actually presents.
    /// With Retina enabled the surface is measured in physical pixels.
    /// Cap oversized launch requests to the actual display, including external UHD displays.
    /// </summary>
    public static class ReserveDisplayResolution
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void MatchPresentedSurface()
        {
            if (Application.platform != RuntimePlatform.OSXPlayer &&
                Application.platform != RuntimePlatform.WindowsPlayer) return;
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
