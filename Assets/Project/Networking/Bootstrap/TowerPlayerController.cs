using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed partial class TowerPlayerController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private ObservationCameraController observation;
        [SerializeField] private Transform deskPosition;
        [SerializeField] private GameObject explorerBody;
        [SerializeField] private GameObject dispatchCanvas;
        [SerializeField] private SurveillanceMonitor surveillance;
        [SerializeField] private Text movementHint;
        [SerializeField] private Button leaveDeskButton;
        [SerializeField, Min(0.1f)] private float walkSpeed = 3.1f;
        [SerializeField, Min(0.1f)] private float sprintSpeed = 4.5f;
        [SerializeField, Min(0.1f)] private float gravity = 21f;

        [SerializeField] private GameObject personalFlashlight;

        private const float DeskReach = 2.1f;
        private const float EyeHeight = 1.63f;
        private const float BoomLength = 2.65f;
        private const float CameraRadius = 0.16f;

        [SerializeField] private ReserveMapArea map;
        [SerializeField] private DispatcherStations dispatchers;
        private CharacterController motor;
        private float yaw;
        private float pitch;
        private float verticalSpeed;
        private float jumpBuffer, groundedGrace, landingOffset, flashlightRaise;
        private bool jumping;
        private Transform flashlightView;
        private Light flashlightBeam;
        private bool flashlightOn;
        private Vector3 lampPosition;
        private Quaternion lampRotation;
        private const float JumpHeight = .87f;
        private float cameraDistance;
        private TowerInteractionZone[] interactionZones;
        private TowerBinocularMount activeBinoculars;
        private float previousFieldOfView;
        private float walkingFieldOfView, normalNearPlane, worldFarPlane;
        private float binocularZoom;
        private float binocularHeading;
        private float binocularTargetYaw;
        private float binocularTargetPitch;
        public bool CanUseDesk => IsWalking && !IsUsingBinoculars && IsNearDesk();
        public bool IsUsingBinoculars => activeBinoculars;

        public bool IsInterfaceOpen { get; set; }
        public bool IsWalking { get; private set; }
        internal event System.Action DeskEntered;
        internal bool HasLeftDesk { get; private set; }
        private bool hasUsedDesk;
        internal bool FlashlightOn => flashlightOn;
        public bool IsThirdPerson { get; private set; }
        internal bool IsJumping => jumping;
        public bool IsGrounded => motor.isGrounded;
        public ReserveControlZone CurrentControlZone => map != null ? map.ZoneAt(transform.position) : null;

        internal void MoveToTower(Transform tower, bool keepWalking = false)
        {
            CancelPowerSwitch();
            ExitBinoculars();
            deskPosition = tower.Find("Desk interaction point");
            CacheTowerInteractions(tower);
            motor.enabled = false;
            transform.SetPositionAndRotation(deskPosition.position, deskPosition.rotation);
            motor.enabled = true;
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            ResetVerticalMotion();
            cameraDistance = 0f;
            if (IsWalking && !keepWalking) TryUseDesk();
            observation.SetTowerViews(tower);
            dispatchers?.UseTower(tower);
            surveillance?.RefreshAccess();
            if (IsWalking)
            {
                PositionCamera(0f);
            }
        }

        private void CacheTowerInteractions(Transform tower)
        {
            interactionZones = tower.GetComponentsInChildren<TowerInteractionZone>(true);
        }

        /// <summary>Re-reads the current tower's interaction zones (after devices were added to it at runtime).</summary>
        internal void RefreshInteractions() => CacheTowerInteractions(deskPosition.parent);

        internal TowerInteractionZone NearbyInteraction()
        {
            if (!IsWalking || IsUsingBinoculars || IsInterfaceOpen || IsOperatingSwitch) return null;
            return FindNearbyInteraction();
        }

        private TowerInteractionZone FindNearbyInteraction()
        {
            if (!motor.enabled) return null;
            var point = transform.TransformPoint(motor.center);
            TowerInteractionZone nearest = null;
            var distance = float.PositiveInfinity;
            foreach (var zone in interactionZones)
            {
                if (!zone || !zone.Contains(point)) continue;
                var squared = (zone.Center - point).sqrMagnitude;
                if (squared >= distance) continue;
                distance = squared;
                nearest = zone;
            }
            return nearest;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (personalFlashlight)
            {
                flashlightBeam = personalFlashlight.GetComponentInChildren<Light>(true);
                lampPosition = personalFlashlight.transform.localPosition;
                lampRotation = personalFlashlight.transform.localRotation;
            }
            walkingFieldOfView = playerCamera.fieldOfView;
            normalNearPlane = playerCamera.nearClipPlane;
            CacheTowerInteractions(deskPosition.parent);
            leaveDeskButton.onClick.AddListener(BeginWalking);
            explorerBody.SetActive(false);
            movementHint.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            CancelPowerSwitch();
            ExitBinoculars();
            if (IsWalking) SetCursorCaptured(false);
        }

        private void OnDestroy()
        {
            if (leaveDeskButton != null) leaveDeskButton.onClick.RemoveListener(BeginWalking);
        }

        public void BeginWalking()
        {
            if (IsWalking) return;

            observation.enabled = false;
            RestoreWorldClipping();
            playerCamera.fieldOfView = walkingFieldOfView;
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            ResetVerticalMotion();
            cameraDistance = 0f;
            IsWalking = true;
            HasLeftDesk = hasUsedDesk;
            if (surveillance != null) surveillance.Close();
            dispatchCanvas.SetActive(false);
            if (dispatchers != null) dispatchers.RefreshModels();
            else explorerBody.SetActive(IsThirdPerson);
            SetCursorCaptured(true);
            PositionCamera(0f);
        }

        public bool TryUseDesk()
        {
            if (!IsWalking || IsUsingBinoculars || IsOperatingSwitch || !IsNearDesk()) return false;

            IsWalking = false;
            hasUsedDesk = true;
            HasLeftDesk = false;
            flashlightOn = false;
            flashlightRaise = 0f;
            if (personalFlashlight) personalFlashlight.SetActive(false);
            ResetVerticalMotion();
            motor.enabled = false;
            transform.SetPositionAndRotation(deskPosition.position, deskPosition.rotation);
            motor.enabled = true;
            explorerBody.SetActive(false);
            dispatchers?.RefreshModels();
            movementHint.gameObject.SetActive(false);
            SetCursorCaptured(false);
            observation.enabled = true;
            FocusDesk();
            dispatchCanvas.SetActive(true);
            DeskEntered?.Invoke();
            return true;
        }

        public void TogglePerspective()
        {
            if (!IsWalking || IsUsingBinoculars || IsOperatingSwitch) return;
            IsThirdPerson = !IsThirdPerson;
            cameraDistance = 0f;
            if (dispatchers != null) dispatchers.RefreshModels();
            else explorerBody.SetActive(IsThirdPerson);
        }

        internal void ToggleFlashlight()
        {
            if (!IsWalking || IsUsingBinoculars || IsInterfaceOpen || !personalFlashlight) return;
            flashlightOn = !flashlightOn;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (IsInterfaceOpen || keys?.escapeKey.wasPressedThisFrame == true) return;
            if (!IsWalking)
            {
                // E always stands up; Esc is "back" inside the monitors (OperationsConsole).
                if (keys?.eKey.wasPressedThisFrame == true) BeginWalking();
                return;
            }
            if (IsOperatingSwitch)
            {
                // The throw owns body, view and hands until the hand lets go; mouse and keys wait.
                AdvancePowerSwitch(Time.deltaTime);
                return;
            }

            if (IsUsingBinoculars)
            {
                if (keys?.eKey.wasPressedThisFrame == true)
                    ExitBinoculars();
                else AimBinoculars(Mouse.current);
                return;
            }
            if (keys != null && keys.eKey.wasPressedThisFrame && (TryUseBinoculars() || TryUseDesk())) return;
            if (keys?.spaceKey.wasPressedThisFrame == true) jumpBuffer = .13f;
            if (keys?.uKey.wasPressedThisFrame == true) ToggleFlashlight();
            if (keys?.vKey.wasPressedThisFrame == true) TogglePerspective();
            var mouse = Mouse.current;
            var captured = Cursor.lockState == CursorLockMode.Locked;
            if (!captured && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorCaptured(true);
                captured = true;
            }

            Vector2 movement = Vector2.zero;
            if (captured && mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                yaw += delta.x * 0.11f;
                pitch = Mathf.Clamp(pitch - delta.y * 0.11f, -78f, 78f);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            if (captured && keys != null)
            {
                movement.x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) -
                    (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
                movement.y = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) -
                    (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
            }

            Move(movement, Time.deltaTime, keys != null && keys.shiftKey.isPressed);
        }

        private void LateUpdate()
        {
            if (IsWalking && !IsInterfaceOpen) PositionCamera(Time.unscaledDeltaTime);
            UpdateFlashlightView(IsInterfaceOpen ? 0f : Time.deltaTime);
            UpdateSwitchHandView();
        }

        /// <summary>Turns the walking view as mouse look does (benchmark and capture driver).</summary>
        internal void BenchmarkLook(float yawDelta, float pitchDegrees)
        {
            if (!IsWalking || IsUsingBinoculars) return;
            yaw += yawDelta;
            pitch = Mathf.Clamp(pitchDegrees, -78f, 78f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void Move(Vector2 input, float elapsed, bool sprint = false)
        {
            if (!IsWalking || IsUsingBinoculars || elapsed <= 0f) return;

            input = Vector2.ClampMagnitude(input, 1f);
            var direction = transform.right * input.x + transform.forward * input.y;
            var wasGrounded = motor.isGrounded;
            groundedGrace = wasGrounded && !jumping ? .10f : Mathf.Max(0, groundedGrace - elapsed);
            if (jumpBuffer > 0 && groundedGrace > 0)
            {
                jumpBuffer = groundedGrace = 0f;
                jumping = true;
                verticalSpeed = Mathf.Sqrt(2f * gravity * JumpHeight);
                dispatchers?.AnimateJump();
            }
            else
            {
                jumpBuffer = Mathf.Max(0, jumpBuffer - elapsed);
                verticalSpeed = wasGrounded ? -3f : Mathf.Max(verticalSpeed - gravity * elapsed, -28f);
            }
            var velocity = direction * (sprint ? sprintSpeed : walkSpeed) + Vector3.up * verticalSpeed;
            var before = transform.position;
            var collision = motor.Move(velocity * elapsed);
            if ((collision & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(verticalSpeed, 0f);
            if ((collision & CollisionFlags.Below) != 0 && verticalSpeed <= 0f)
            {
                if (!wasGrounded)
                    landingOffset = Mathf.Clamp(-verticalSpeed * .007f, 0f, .10f);
                jumping = false;
                verticalSpeed = -3f;
            }
            landingOffset = Mathf.MoveTowards(landingOffset, 0f, elapsed * .55f);

            if (transform.position.y < -9f || (map != null && !map.Contains(transform.position)))
            {
                motor.enabled = false;
                transform.SetPositionAndRotation(deskPosition.position, deskPosition.rotation);
                motor.enabled = true;
                yaw = deskPosition.eulerAngles.y;
                ResetVerticalMotion();
                before = transform.position;
            }
            var displacement = transform.position - before;
            displacement.y = 0f;
            dispatchers?.UpdateLocalMotion(displacement, sprint, elapsed);
        }

        private void ResetVerticalMotion()
        {
            verticalSpeed = jumpBuffer = groundedGrace = landingOffset = 0f;
            jumping = false;
        }

        private void UpdateFlashlightView(float elapsed)
        {
            if (!personalFlashlight) return;
            var holding = IsWalking && !IsUsingBinoculars && FlashlightOn;
            var thirdPerson = holding && IsThirdPerson;
            var aim = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            var lightOrigin = dispatchers?.UpdateFlashlightPose(thirdPerson, aim, elapsed);

            flashlightRaise = Mathf.MoveTowards(flashlightRaise, holding && !IsThirdPerson ? 1f : 0f, elapsed * 5f);
            if (flashlightRaise > 0f && !flashlightView) flashlightView = FlashlightModel.BuildView(playerCamera.transform);
            if (flashlightView)
            {
                flashlightView.gameObject.SetActive(flashlightRaise > 0f && IsWalking && !IsThirdPerson && !IsUsingBinoculars);
                var lift = Mathf.SmoothStep(0, 1, flashlightRaise);
                flashlightView.SetLocalPositionAndRotation(
                    Vector3.Lerp(new Vector3(.30f, -.52f, .32f), new Vector3(.24f, -.21f, .39f), lift),
                    Quaternion.Euler(Mathf.Lerp(50f, 2f, lift), -6f, Mathf.Lerp(25f, -8f, lift)));
            }

            var lamp = personalFlashlight.transform;
            var showInHand = IsThirdPerson && lightOrigin && IsWalking && !IsUsingBinoculars;
            var showInView = flashlightView && flashlightView.gameObject.activeSelf;
            if (showInHand)
                lamp.SetPositionAndRotation(lightOrigin.position + aim * .035f,
                    Quaternion.LookRotation(aim) * Quaternion.Euler(90, 0, 0));
            else if (showInView)
                lamp.SetPositionAndRotation(flashlightView.position, flashlightView.rotation * Quaternion.Euler(90, 0, 0));
            else
                lamp.SetLocalPositionAndRotation(lampPosition, lampRotation);
            personalFlashlight.SetActive(showInHand || showInView);
            if (flashlightBeam) flashlightBeam.enabled = holding;
        }

        private void PositionCamera(float elapsed)
        {
            if (activeBinoculars)
            {
                var response = 1f - Mathf.Exp(-22f * elapsed);
                yaw = Mathf.LerpAngle(yaw, binocularTargetYaw, response);
                pitch = Mathf.Lerp(pitch, binocularTargetPitch, response);
                playerCamera.transform.SetPositionAndRotation(activeBinoculars.View.position, Quaternion.Euler(pitch, yaw, 0f));
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, binocularZoom, 1f - Mathf.Exp(-16f * elapsed));
                return;
            }
            var eye = transform.position + Vector3.up * (EyeHeight - landingOffset);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (!IsThirdPerson)
            {
                playerCamera.transform.SetPositionAndRotation(eye, rotation);
                return;
            }

            var backward = rotation * Vector3.back;
            var allowedDistance = BoomLength;
            if (Physics.SphereCast(eye, CameraRadius, backward, out var hit, BoomLength,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                allowedDistance = Mathf.Max(0f, hit.distance - 0.06f);
            }

            cameraDistance = Mathf.Min(allowedDistance, Mathf.MoveTowards(cameraDistance, allowedDistance, elapsed * 8f));
            playerCamera.transform.SetPositionAndRotation(eye + backward * cameraDistance, rotation);
        }

        internal const float LookoutFov = 6.8f;

        public bool TryUseBinoculars()
        {
            if (!IsWalking || IsUsingBinoculars) return false;
            var zone = FindNearbyInteraction();
            if (!zone || zone.Device != TowerInteractionZone.DeviceType.Binoculars) return false;
            var mount = zone.GetComponentInParent<TowerBinocularMount>();
            if (!mount) return false;
            activeBinoculars = mount;
            previousFieldOfView = playerCamera.fieldOfView;
            var aim = mount.View.rotation;
            if (dispatchers)
            {
                var other = dispatchers.GetTower(dispatchers.ActiveTower == Core.Domain.TowerId.North
                    ? Core.Domain.TowerId.South : Core.Domain.TowerId.North);
                if (other) aim = Quaternion.LookRotation(other.position + Vector3.up * 2 - mount.View.position);
            }
            binocularZoom = LookoutFov;
            playerCamera.fieldOfView = binocularZoom;
            binocularHeading = mount.View.eulerAngles.y;
            yaw = binocularTargetYaw = aim.eulerAngles.y;
            pitch = binocularTargetPitch = Mathf.DeltaAngle(0f, aim.eulerAngles.x);
            SetCursorCaptured(true);
            movementHint.SetLocalized("⟦common.binoculars_mouse_aim_wheel_zoom⟧");
            PositionCamera(0f);
            return true;
        }

        public void ExitBinoculars()
        {
            if (!IsUsingBinoculars) return;
            activeBinoculars = null;
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            if (playerCamera) playerCamera.fieldOfView = previousFieldOfView;
        }

        private void AimBinoculars(Mouse mouse)
        {
            if (mouse == null) return;
            var sensitivity = .085f * binocularZoom / 55f;
            var movement = mouse.delta.ReadValue();
            binocularTargetYaw = binocularHeading + Mathf.Clamp(
                Mathf.DeltaAngle(binocularHeading, binocularTargetYaw) + movement.x * sensitivity, -70f, 70f);
            binocularTargetPitch = Mathf.Clamp(binocularTargetPitch - movement.y * sensitivity, -28f, 42f);
            var scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > .01f) binocularZoom = Mathf.Clamp(binocularZoom - Mathf.Sign(scroll) * 1.8f, 6f, 24f);
        }

        private bool IsNearDesk()
        {
            var offset = deskPosition.position - transform.position;
            return Mathf.Abs(offset.y) < 1f && offset.sqrMagnitude <= DeskReach * DeskReach;
        }

        private void RestoreWorldClipping()
        {
            playerCamera.nearClipPlane = normalNearPlane;
            if (worldFarPlane > 0) playerCamera.farClipPlane = worldFarPlane;
            worldFarPlane = 0;
        }

        internal void FocusDesk(bool secondary = false)
        {
            var terminal = deskPosition.parent.Find("Watch-Terminal");
            if (!terminal) return;
            playerCamera.nearClipPlane = normalNearPlane;
            // Only the monitor and its bezel are visible in the close-up. CCTV uses its own camera.
            if (worldFarPlane == 0) worldFarPlane = playerCamera.farClipPlane;
            playerCamera.farClipPlane = 3f;
            var x = secondary ? .53f : -.53f;
            var focus = terminal.TransformPoint(new Vector3(x, 1.84f, -.142f));
            var eye = terminal.TransformPoint(new Vector3(x, 1.84f, -.91f));
            playerCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, terminal.up));
            // Fit the entire 16:9 screen without cutting off controls at narrower aspect ratios.
            var fit = Mathf.Max(1f, (16f / 9f) / playerCamera.aspect);
            var halfHeight = terminal.TransformVector(Vector3.up * (.000742f * 360f)).magnitude;
            playerCamera.fieldOfView = 2f * Mathf.Atan(1.015f * halfHeight * fit / Vector3.Distance(eye, focus)) * Mathf.Rad2Deg;
        }

        internal void FrameDeskPair()
        {
            var terminal = deskPosition.parent.Find("Watch-Terminal");
            if (!terminal) return;
            var focus = terminal.TransformPoint(new Vector3(0, 1.83f, -.142f));
            var eye = terminal.TransformPoint(new Vector3(0, 2.19f, -2.24f));
            playerCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, terminal.up));
            RestoreWorldClipping();
            // Keep the seated avatar and chair behind the near plane for the desk view.
            playerCamera.nearClipPlane = terminal.TransformVector(Vector3.forward * 1.56f).magnitude;
            var halfHeight = Mathf.Max(.69f, 1.42f / playerCamera.aspect);
            var worldHeight = terminal.TransformVector(Vector3.up * halfHeight).magnitude;
            playerCamera.fieldOfView = 2f * Mathf.Atan(worldHeight / Vector3.Distance(eye, focus)) * Mathf.Rad2Deg;
        }

        internal void RestoreWorldFieldOfView()
        {
            RestoreWorldClipping();
            playerCamera.fieldOfView = walkingFieldOfView;
        }

        private static void SetCursorCaptured(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }
    }
}
