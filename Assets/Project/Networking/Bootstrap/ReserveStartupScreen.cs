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
            var background = OperationsUi.Rect(transform, "Loading background", Vector2.zero, Vector2.zero, Vector2.zero);
            OperationsUi.Fill(background);
            background.gameObject.AddComponent<Image>().color = new Color32(12, 20, 25, 255);
            var text = OperationsUi.Rect(background, "Loading message", Vector2.one * .5f, Vector2.zero, new Vector2(460, 116));
            OperationsUi.Label(text, "THE LAST WATCH", new Rect(0, 0, 460, 62), 40, OperationsUi.Ink, TextAnchor.MiddleCenter);
            OperationsUi.Label(text, "Загрузка заповедника…", new Rect(0, 67, 460, 39), 20, OperationsUi.Accent, TextAnchor.MiddleCenter);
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
