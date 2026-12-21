using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class TowerPlayerController
    {
        internal WatchTerminal Terminal;
        internal bool Flying { get; private set; }
        private bool wasEnabled;
        private Vector3 takeoff;

        internal void SetFlight(bool active)
        {
            if (Flying == active || !motor) return;
            if (active)
            {
                takeoff = transform.position;
                wasEnabled = motor.enabled;
                motor.enabled = false;
            }
            else
            {
                if (!ClearAt(transform.position)) transform.position = takeoff;
                motor.enabled = wasEnabled;
            }
            ResetVerticalMotion();
            Flying = active;
        }

        private bool ClearAt(Vector3 point)
        {
            if (map && !map.Contains(point)) return false;
            Vector3 center = point + transform.rotation * motor.center;
            Vector3 span = Vector3.up * Mathf.Max(0, motor.height / 2 - motor.radius);
            return !Physics.CheckCapsule(center - span, center + span, motor.radius * .9f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal bool TryWarp(Vector3 destination)
        {
            bool restore = motor.enabled;
            motor.enabled = false;
            try
            {
                if (!Flying && !ClearAt(destination)) return false;
                transform.position = destination;
                ResetVerticalMotion();
                return true;
            }
            finally { motor.enabled = restore; }
        }

        private void Fly()
        {
            if (Mouse.current != null)
            {
                var delta = Look(Mouse.current.delta.ReadValue());
                yaw += delta.x * .11f;
                pitch = Mathf.Clamp(pitch - delta.y * .11f, -89, 89);
                transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
            var axes = WatchKeys.Movement;
            float y = (WatchKeys.Held(Bind.Jump) ? 1 : 0) - (WatchKeys.Held(Bind.Descend) ? 1 : 0);
            Vector3 direction = Quaternion.Euler(pitch, yaw, 0) * new Vector3(axes.x, 0, axes.y) + Vector3.up * y;
            transform.position += direction.normalized * ((WatchKeys.Held(Bind.Run) ? 28 : 7) * Time.unscaledDeltaTime);
        }
    }
}
