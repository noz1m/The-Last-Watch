using UnityEngine;
using UnityEngine.UI;

using TheLastWatch.Core.Application;
using TheLastWatch.Core.Domain;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class ObservationPanelController : MonoBehaviour
    {
        [SerializeField] private Button northButton;
        [SerializeField] private Button southButton;
        [SerializeField] private Button eastButton;
        [SerializeField] private Button westButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button finishButton;
        [SerializeField] private Text directionLabel;
        [SerializeField] private Text sessionLabel;
        [SerializeField] private Text transitionLabel;
        [SerializeField] private bool compactShiftControls;

        private ObservationCameraController cameraController;
        private SessionApplicationService sessionService;
        private bool restarting;
        private ReserveCoopSession coop;

        private T InOwnScene<T>() where T : Component
        {
            foreach (var top in gameObject.scene.GetRootGameObjects())
            {
                var found = top.GetComponentInChildren<T>(true);
                if (found) return found;
            }
            return null;
        }

        private void Awake()
        {
            // Bind to this scene's services: during a reload (or with a scene an earlier test left behind)
            // two copies are loaded, and a global search could start the other copy's shift.
            cameraController = InOwnScene<ObservationCameraController>();
            var root = InOwnScene<GameCompositionRoot>();
            coop = root == null ? null : root.GetComponent<ReserveCoopSession>();
            sessionService = root == null ? null : root.SessionService;
            BindButtons();
            if (cameraController != null)
            {
                cameraController.DirectionChanged += UpdateDirectionLabel;
                cameraController.TransitionProgressChanged += UpdateTransitionLabel;
                UpdateDirectionLabel(cameraController.CurrentDirection);
                UpdateTransitionLabel(cameraController.TransitionProgress);
            }

            if (sessionService != null)
            {
                sessionService.StateChanged += UpdateSessionLabel;
                UpdateSessionLabel(sessionService.State);
            }
        }

        private void OnDestroy()
        {
            if (northButton != null) northButton.onClick.RemoveListener(SelectNorth);
            if (southButton != null) southButton.onClick.RemoveListener(SelectSouth);
            if (eastButton != null) eastButton.onClick.RemoveListener(SelectEast);
            if (westButton != null) westButton.onClick.RemoveListener(SelectWest);
            if (startButton != null) startButton.onClick.RemoveListener(StartSession);
            if (finishButton != null) finishButton.onClick.RemoveListener(FinishSession);
            if (cameraController != null) cameraController.DirectionChanged -= UpdateDirectionLabel;
            if (cameraController != null) cameraController.TransitionProgressChanged -= UpdateTransitionLabel;
            if (sessionService != null) sessionService.StateChanged -= UpdateSessionLabel;
        }

        private void BindButtons()
        {
            if (northButton != null) northButton.onClick.AddListener(SelectNorth);
            if (southButton != null) southButton.onClick.AddListener(SelectSouth);
            if (eastButton != null) eastButton.onClick.AddListener(SelectEast);
            if (westButton != null) westButton.onClick.AddListener(SelectWest);
            if (startButton != null) startButton.onClick.AddListener(StartSession);
            if (finishButton != null) finishButton.onClick.AddListener(FinishSession);
        }

        private void SelectNorth() => cameraController?.SelectNorth();
        private void SelectSouth() => cameraController?.SelectSouth();
        private void SelectEast() => cameraController?.SelectEast();
        private void SelectWest() => cameraController?.SelectWest();

        private void UpdateDirectionLabel(ObservationDirection direction)
        {
            if (directionLabel != null)
            {
                directionLabel.SetLocalized(direction switch { ObservationDirection.North => "⟦observationPanelController.north⟧", ObservationDirection.South => "⟦observationPanelController.south⟧", ObservationDirection.East => "⟦observationPanelController.east⟧", _ => "⟦observationPanelController.west⟧" });
            }
        }

        private void UpdateTransitionLabel(float progress)
        {
            var canSwitch = progress >= 1f;
            if (northButton != null) northButton.interactable = canSwitch;
            if (southButton != null) southButton.interactable = canSwitch;
            if (eastButton != null) eastButton.interactable = canSwitch;
            if (westButton != null) westButton.interactable = canSwitch;
            if (transitionLabel == null) return;
            transitionLabel.enabled = progress < 1f;
            transitionLabel.SetLocalized("⟦observationPanelController.camera⟧" + Mathf.RoundToInt(progress * 100f) + "%");
        }

        private void UpdateSessionLabel(
            object sender,
            GameSessionStateChangedEventArgs args
        )
        {
            UpdateSessionLabel(args.CurrentState);
        }

        private void UpdateSessionLabel(GameSessionState state)
        {
            if (sessionLabel != null)
            {
                sessionLabel.SetLocalized(state switch
                {
                    GameSessionState.NotStarted => "⟦observationPanelController.ready⟧",
                    GameSessionState.Running => "⟦observationPanelController.on_duty⟧",
                    _ => "⟦observationPanelController.shift_over⟧"
                });
            }

            if (compactShiftControls)
            {
                if (startButton != null) startButton.gameObject.SetActive(state != GameSessionState.Running);
                if (finishButton != null) finishButton.gameObject.SetActive(state == GameSessionState.Running && (!coop || !coop.GetComponent<GameCompositionRoot>().Flood.Active));
            }
            if (startButton != null)
            {
                var canRestart = gameObject.scene.buildIndex >= 0;
                startButton.interactable = state == GameSessionState.NotStarted ||
                    (state == GameSessionState.Finished && canRestart);
                var caption = startButton.GetComponentInChildren<Text>();
                if (caption != null)
                {
                    caption.SetLocalized(state == GameSessionState.Finished ? "⟦observationPanelController.new_shift⟧" : "⟦observationPanelController.start_shift⟧");
                }
            }
            if (finishButton != null) finishButton.interactable = state == GameSessionState.Running;
        }

        private void StartSession()
        {
            if (sessionService == null || restarting)
            {
                return;
            }

            if (coop != null && coop.Relay(CoopAction.StartShift)) return;

            if (sessionService.State == GameSessionState.NotStarted)
            {
                sessionService.Start();
            }
            else if (sessionService.State == GameSessionState.Finished && gameObject.scene.buildIndex >= 0)
            {
                if (coop != null && coop.PlayingOnline) coop.Stop();
                restarting = true;
                startButton.interactable = false;
                WorldAutoLoadController.ReloadFresh(gameObject.scene);
            }
        }

        private void FinishSession()
        {
            if (coop && coop.GetComponent<GameCompositionRoot>().Flood.Active) return;
            if (coop == null || !coop.Relay(CoopAction.EndShift)) sessionService?.Finish();
        }
    }
}
