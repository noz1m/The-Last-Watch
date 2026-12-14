using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    internal sealed class ReserveStartupScreen : MonoBehaviour
    {
        private const string StartupScene = "ReserveStartup";
        private const string ReserveScene = "LastWatchPrototype";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Show()
        {
            if (SceneManager.GetActiveScene().name != StartupScene) return;
            new GameObject("Reserve startup screen", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(ReserveStartupScreen));
        }

        private IEnumerator Start()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            DontDestroyOnLoad(gameObject);
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            ReserveBackdrop.Add(transform);
            var text = OperationsUi.Panel(transform, "Loading message", Vector2.zero, new Vector2(36, 36), new Vector2(350, 54));
            OperationsUi.Label(text, "⟦reserveStartupScreen.loading_reserve⟧", new Rect(16, 4, 318, 46), 20, OperationsUi.Ink);
            yield return null;
            yield return null;
            Debug.Log($"Reserve startup screen ready at {Time.realtimeSinceStartupAsDouble:F2} s");
            yield return ReservePipelineWarmup.WarmBeforeReserve();
            yield return SceneManager.LoadSceneAsync(ReserveScene, LoadSceneMode.Single);
            yield return null;
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-forest-no-warmup") < 0 &&
                System.Array.IndexOf(args, "-forest-warmup") < 0)
            {
                var forest = FindAnyObjectByType<ReserveForestRenderer>();
                if (forest) forest.WarmupForest();
            }
            Destroy(gameObject);
        }
    }
}
