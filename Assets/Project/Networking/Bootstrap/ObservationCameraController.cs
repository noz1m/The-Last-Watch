using UnityEngine;
using System;

namespace TheLastWatch.Networking.Bootstrap
{
    public enum ObservationDirection
    {
        North,
        South,
        East,
        West
    }

    [DisallowMultipleComponent]
    public sealed class ObservationCameraController : MonoBehaviour
    {
        public Camera TargetCamera { get; private set; }
        public ObservationDirection CurrentDirection { get; private set; }
        public bool IsTransitioning { get; private set; }
        public float TransitionProgress { get; private set; } = 1f;
        public event Action<float> TransitionProgressChanged = delegate { };
        public event Action<ObservationDirection> DirectionChanged;

        [SerializeField]
        private float transitionDuration = 0.35f;

        [SerializeField] private Camera sceneCamera;
        [SerializeField] private Transform northViewpoint;
        [SerializeField] private Transform southViewpoint;
        [SerializeField] private Transform eastViewpoint;
        [SerializeField] private Transform westViewpoint;
        private Coroutine transition;

        private void Awake()
        {
            TargetCamera = sceneCamera != null ? sceneCamera : Camera.main;
            if (TargetCamera == null)
            {
                TargetCamera = FindAnyObjectByType<Camera>();
            }

            if (northViewpoint == null) northViewpoint = FindViewpoint("Viewpoint-North");
            if (southViewpoint == null) southViewpoint = FindViewpoint("Viewpoint-South");
            if (eastViewpoint == null) eastViewpoint = FindViewpoint("Viewpoint-East");
            if (westViewpoint == null) westViewpoint = FindViewpoint("Viewpoint-West");
            CurrentDirection = ObservationDirection.North;
            SnapToCurrentView();
        }

        public void SnapToCurrentView()
        {
            var viewpoint = GetViewpoint(CurrentDirection);
            if (TargetCamera != null && viewpoint != null)
            {
                TargetCamera.transform.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);
            }
        }

        internal void SetTowerViews(Transform tower)
        {
            northViewpoint = tower.Find("Viewpoint-North");
            southViewpoint = tower.Find("Viewpoint-South");
            eastViewpoint = tower.Find("Viewpoint-East");
            westViewpoint = tower.Find("Viewpoint-West");
            if (transition != null) StopCoroutine(transition);
            transition = null;
            IsTransitioning = false;
            TransitionProgress = 1f;
            TransitionProgressChanged(1f);
            CurrentDirection = ObservationDirection.North;
            DirectionChanged?.Invoke(CurrentDirection);
            SnapToCurrentView();
        }

        private void OnDisable()
        {
            if (transition != null)
            {
                StopCoroutine(transition);
                transition = null;
            }
            IsTransitioning = false;
            TransitionProgress = 1f;
            TransitionProgressChanged(1f);
        }

        public void Select(ObservationDirection direction)
        {
            if (!isActiveAndEnabled) return;
            var viewpoint = GetViewpoint(direction);
            if (TargetCamera == null || viewpoint == null)
            {
                return;
            }

            if (transition != null)
            {
                StopCoroutine(transition);
                transition = null;
            }

            if (transitionDuration <= 0f)
            {
                TargetCamera.transform.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);
                CurrentDirection = direction;
                IsTransitioning = false;
                TransitionProgress = 1f;
                TransitionProgressChanged(1f);
                DirectionChanged?.Invoke(direction);
                return;
            }

            transition = StartCoroutine(TransitionTo(viewpoint, direction));
        }

        public void SelectNorth() => Select(ObservationDirection.North);
        public void SelectSouth() => Select(ObservationDirection.South);
        public void SelectEast() => Select(ObservationDirection.East);
        public void SelectWest() => Select(ObservationDirection.West);

        private static Transform FindViewpoint(string name)
        {
            var viewpoint = GameObject.Find(name);
            return viewpoint == null ? null : viewpoint.transform;
        }

        private Transform GetViewpoint(ObservationDirection direction)
        {
            switch (direction)
            {
                case ObservationDirection.North:
                    return northViewpoint;
                case ObservationDirection.South:
                    return southViewpoint;
                case ObservationDirection.East:
                    return eastViewpoint;
                case ObservationDirection.West:
                    return westViewpoint;
                default:
                    return null;
            }
        }

        private System.Collections.IEnumerator TransitionTo(
            Transform viewpoint,
            ObservationDirection direction
        )
        {
            var startPosition = TargetCamera.transform.position;
            var startRotation = TargetCamera.transform.rotation;
            var startedAt = Time.realtimeSinceStartupAsDouble;
            IsTransitioning = true;
            TransitionProgress = 0f;

            while (true)
            {
                var progress = Mathf.Clamp01((float)((Time.realtimeSinceStartupAsDouble - startedAt) / transitionDuration));
                if (progress >= 1f)
                {
                    break;
                }
                progress = progress * progress * (3f - 2f * progress);
                TransitionProgress = progress;
                TransitionProgressChanged(progress);
                TargetCamera.transform.position = Vector3.Lerp(
                    startPosition,
                    viewpoint.position,
                    progress
                );
                TargetCamera.transform.rotation = Quaternion.Slerp(
                    startRotation,
                    viewpoint.rotation,
                    progress
                );
                yield return null;
            }

            TargetCamera.transform.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);
            CurrentDirection = direction;
            IsTransitioning = false;
            TransitionProgress = 1f;
            TransitionProgressChanged(1f);
            DirectionChanged?.Invoke(direction);
            transition = null;
        }
    }
}
