using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Working the emergency knife switch (Z at the panel). One timed move, read from <see cref="EmergencyPowerSettings"/>:
    /// the body steps to the panel while the view eases onto the lever, the left hand reaches and closes on the grip,
    /// throws the lever, holds, and lets go. The lever is moved first in Update; the first-person hand (LateUpdate) and
    /// the third-person IK hand (OnAnimatorIK) are both placed on the lever's grip afterwards, so they move as one.
    /// </summary>
    public sealed partial class TowerPlayerController
    {
        private EmergencyPowerPanel switchPanel;
        private float switchClock, switchHandWeight, switchGrip;
        private Vector3 switchStart;
        private float switchStartYaw, switchStartPitch;
        private SwitchHandModel switchHand;

        /// <summary>True from pressing Z at the panel until the hand has let go of the lever.</summary>
        public bool IsOperatingSwitch => switchPanel;

        /// <summary>The panel being worked, if any.</summary>
        internal EmergencyPowerPanel OperatedPanel => switchPanel;

        /// <summary>How far the hand is on the grip (0 resting, 1 holding).</summary>
        internal float SwitchHandWeight => switchHandWeight;

        /// <summary>The first-person hand model, once built.</summary>
        internal SwitchHandModel SwitchHand => switchHand;

        /// <summary>The walking view camera.</summary>
        internal Camera ViewCamera => playerCamera;

        /// <summary>Puts the walking player at <paramref name="position"/> looking along <paramref name="heading"/> (capture and tests).</summary>
        internal void Teleport(Vector3 position, float heading, float lookDown)
        {
            CancelPowerSwitch();
            motor.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, heading, 0f));
            motor.enabled = true;
            yaw = heading;
            pitch = lookDown;
            ResetVerticalMotion();
            if (IsWalking) PositionCamera(0f);
        }

        /// <summary>Starts throwing the switch of the panel the player stands at. False when there is none to work.</summary>
        internal bool TryOperatePowerSwitch()
        {
            if (!IsWalking || IsUsingBinoculars || IsInterfaceOpen || IsOperatingSwitch) return false;
            var zone = FindNearbyInteraction();
            if (!zone || zone.Device != TowerInteractionZone.DeviceType.PowerPanel) return false;
            var panel = zone.GetComponentInParent<EmergencyPowerPanel>();
            if (!panel || !panel.BeginThrow()) return false;
            switchPanel = panel;
            switchClock = switchHandWeight = switchGrip = 0f;
            switchStart = transform.position;
            switchStartYaw = yaw;
            switchStartPitch = pitch;
            jumpBuffer = 0f;
            return true;
        }

        /// <summary>Ends a throw at once (tower change, desk, shift end): the switch keeps the position it was thrown to.</summary>
        internal void CancelPowerSwitch()
        {
            if (!switchPanel) return;
            FinishPowerSwitch();
        }

        private void FinishPowerSwitch()
        {
            switchPanel.EndThrow();
            switchPanel = null;
            switchHandWeight = switchGrip = 0f;
            dispatchers?.UpdateSwitchPose(0f, Vector3.zero, Vector3.right, Vector3.zero);
            if (switchHand != null) switchHand.Hide();
        }

        private void AdvancePowerSwitch(float elapsed)
        {
            var tuning = switchPanel.Settings;
            switchClock += elapsed;
            var t = switchClock;

            // Body: ease onto the stand point; the controller's own collisions keep it out of the housing and door.
            var approach = Smooth(t / tuning.approachSeconds);
            var stand = switchPanel.StandPoint(motor.radius);
            var goal = Vector3.Lerp(switchStart, stand, approach);
            var before = transform.position;
            var step = goal - before;
            step.y = 0f;
            if (motor.enabled) motor.Move(step + Vector3.down * (2f * elapsed));
            var moved = transform.position - before;
            moved.y = 0f;

            // View: settle on the middle of the lever's arc, then lean slightly after the hand.
            var throwStart = tuning.ThrowStart;
            var eye = transform.position + Vector3.up * EyeHeight;
            var aim = t < throwStart ? switchPanel.FocusPoint : Vector3.Lerp(switchPanel.FocusPoint, switchPanel.GripPosition, .35f);
            var look = aim - eye;
            var lookYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            var lookPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(look.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, -78f, 78f);
            if (t < tuning.approachSeconds)
            {
                yaw = Mathf.LerpAngle(switchStartYaw, lookYaw, approach);
                pitch = Mathf.Lerp(switchStartPitch, lookPitch, approach);
            }
            else
            {
                var follow = 1f - Mathf.Exp(-7f * elapsed);
                yaw = Mathf.LerpAngle(yaw, lookYaw, follow);
                pitch = Mathf.Lerp(pitch, lookPitch, follow);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Hand: reach, close on the grip just before the throw, hold, open and withdraw.
            var releaseStart = throwStart + tuning.throwSeconds + tuning.holdSeconds;
            switchHandWeight = t < releaseStart
                ? Smooth((t - tuning.reachStartSeconds) / tuning.reachSeconds)
                : 1f - Smooth((t - releaseStart) / tuning.releaseSeconds);
            switchGrip = t < releaseStart
                ? Smooth((t - (throwStart - .14f)) / .14f)
                : 1f - Smooth((t - releaseStart) / (tuning.releaseSeconds * .45f));

            // Lever: driven by the clock, so the hand placed on it afterwards cannot lag behind.
            if (t >= throwStart) switchPanel.SetThrowProgress((t - throwStart) / tuning.throwSeconds);

            dispatchers?.UpdateSwitchPose(switchHandWeight, switchPanel.GripPosition, switchPanel.GripAxis, switchPanel.FocusPoint);
            dispatchers?.UpdateLocalMotion(moved, false, elapsed);
            if (t >= tuning.TotalSeconds) FinishPowerSwitch();
        }

        private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        /// <summary>Places the first-person hand on the grip; runs after the camera moved this frame.</summary>
        private void UpdateSwitchHandView()
        {
            var show = switchPanel && IsWalking && !IsThirdPerson && switchHandWeight > 0f;
            if (!show)
            {
                if (switchHand != null) switchHand.Hide();
                return;
            }
            switchHand ??= SwitchHandModel.Build(playerCamera.transform, switchPanel.Finish);
            var view = playerCamera.transform;
            var grip = switchPanel.GripPosition;
            var axis = switchPanel.GripAxis;
            var shoulder = view.TransformPoint(new Vector3(-.19f, -.33f, -.06f));
            var reach = Vector3.ProjectOnPlane(grip - shoulder, axis).normalized;
            var up = Vector3.Cross(reach, axis);
            if (up.y < 0f)
            {
                axis = -axis;
                up = -up;
            }
            var held = Quaternion.LookRotation(reach, up);
            var rest = view.TransformPoint(new Vector3(-.25f, -.55f, .30f));
            var restRotation = view.rotation * Quaternion.Euler(-35f, 12f, 0f);
            var weight = Mathf.SmoothStep(0f, 1f, switchHandWeight);
            var position = Vector3.Lerp(rest, grip, weight) + view.up * (Mathf.Sin(weight * Mathf.PI) * .045f);
            var rotation = Quaternion.Slerp(restRotation, held, weight);
            switchHand.Pose(position, rotation, switchGrip, view.TransformPoint(new Vector3(-.21f, -.42f, -.04f)));
        }
    }

    /// <summary>
    /// First-person left hand for the switch. Hand space: origin on the grip bar's axis, +x along the bar, +z away from
    /// the viewer, +y up. Fingers wrap the 17 mm bar on circles concentric with it, so they never cut into it.
    /// </summary>
    internal sealed class SwitchHandModel
    {
        private const float BarRadius = PowerPanelModel.GripRadius, FingerRadius = .0092f;
        private static readonly Color Skin = new(.56f, .37f, .28f), Sleeve = new(.21f, .26f, .22f), Cuff = new(.15f, .18f, .16f);
        private static readonly float[] FingerX = { .031f, .011f, -.009f, -.028f };
        private static readonly float[] FingerScale = { .96f, 1f, .95f, .82f };
        private static readonly float[] Closed = { 58f, 118f, 176f, 232f };

        internal Transform Root { get; }
        private readonly Transform[,] fingers = new Transform[4, 3];
        private readonly Transform[] thumb = new Transform[2];
        private readonly Transform forearm, sleeve, cuff;

        private SwitchHandModel(Transform camera, System.Func<Color, float, Material> finish)
        {
            Root = new GameObject("First-person switch hand").transform;
            Root.SetParent(camera, false);
            var palm = FlashlightModel.Piece(Root, PrimitiveType.Sphere, "Palm", new Vector3(0f, .013f, -.046f),
                new Vector3(.086f, .03f, .096f), Skin);
            palm.localRotation = Quaternion.Euler(-30f, 0f, 0f);
            FlashlightModel.Piece(Root, PrimitiveType.Sphere, "Heel of hand", new Vector3(.008f, -.004f, -.078f),
                new Vector3(.074f, .042f, .05f), Skin);
            FlashlightModel.Piece(Root, PrimitiveType.Sphere, "Wrist", new Vector3(0f, 0f, -.1f), new Vector3(.064f, .048f, .06f), Skin);
            for (var f = 0; f < 4; f++)
            for (var s = 0; s < 3; s++)
                fingers[f, s] = FlashlightModel.Piece(Root, PrimitiveType.Capsule, "Finger", Vector3.zero, Vector3.one * .01f, Skin);
            for (var s = 0; s < 2; s++)
                thumb[s] = FlashlightModel.Piece(Root, PrimitiveType.Capsule, "Thumb", Vector3.zero, Vector3.one * .01f, Skin);
            forearm = FlashlightModel.Piece(camera, PrimitiveType.Capsule, "Forearm", Vector3.zero, Vector3.one * .01f, Skin);
            sleeve = FlashlightModel.Piece(camera, PrimitiveType.Capsule, "Jacket sleeve", Vector3.zero, Vector3.one * .01f, Sleeve);
            cuff = FlashlightModel.Piece(camera, PrimitiveType.Capsule, "Sleeve cuff", Vector3.zero, Vector3.one * .01f, Cuff);
            // Materials cloned from the scene (the pipeline's default material has no shader in a player build).
            var skin = finish(Skin, .35f);
            foreach (var renderer in Root.GetComponentsInChildren<Renderer>(true)) Paint(renderer, skin);
            Paint(forearm.GetComponent<Renderer>(), skin);
            Paint(sleeve.GetComponent<Renderer>(), finish(Sleeve, .2f));
            Paint(cuff.GetComponent<Renderer>(), finish(Cuff, .2f));
        }

        private static void Paint(Renderer renderer, Material material)
        {
            renderer.SetPropertyBlock(null);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static SwitchHandModel Build(Transform camera, System.Func<Color, float, Material> finish) => new(camera, finish);

        internal bool Visible => Root.gameObject.activeSelf;

        internal void Hide()
        {
            if (!Root.gameObject.activeSelf) return;
            Root.gameObject.SetActive(false);
            forearm.gameObject.SetActive(false);
            sleeve.gameObject.SetActive(false);
            cuff.gameObject.SetActive(false);
        }

        /// <summary>Puts the hand at <paramref name="position"/>/<paramref name="rotation"/> (hand space) with fingers closed by <paramref name="close"/>.</summary>
        internal void Pose(Vector3 position, Quaternion rotation, float close, Vector3 elbow)
        {
            if (!Root.gameObject.activeSelf)
            {
                Root.gameObject.SetActive(true);
                forearm.gameObject.SetActive(true);
                sleeve.gameObject.SetActive(true);
                cuff.gameObject.SetActive(true);
            }
            Root.SetPositionAndRotation(position, rotation);
            close = Mathf.SmoothStep(0f, 1f, close);
            var ring = BarRadius + FingerRadius + .0006f;
            for (var f = 0; f < 4; f++)
            {
                var x = FingerX[f];
                var scale = FingerScale[f];
                // Closed: joints on the circle around the bar. Open: the same finger straightened out of the knuckle.
                var previous = Around(x, Closed[0], ring);
                var openDirection = new Vector3(0f, .18f, 1f).normalized;
                for (var s = 0; s < 3; s++)
                {
                    var from = Mathf.LerpUnclamped(Closed[0], Closed[s], scale);
                    var to = Mathf.LerpUnclamped(Closed[0], Closed[s + 1], scale);
                    var closedJoint = Around(x, to, ring);
                    var length = Vector3.Distance(Around(x, from, ring), closedJoint);
                    var openJoint = previous + openDirection * length;
                    // Blend, then keep the bone length so fingers neither stretch nor shrink while curling.
                    var joint = Vector3.Lerp(openJoint, closedJoint, close);
                    joint = previous + (joint - previous).normalized * length;
                    Segment(fingers[f, s], previous, joint, FingerRadius * (s == 2 ? .88f : 1f));
                    previous = joint;
                }
            }
            var thumbBase = new Vector3(.043f, -.004f, -.052f);
            var thumbMid = Vector3.Lerp(new Vector3(.062f, -.008f, -.026f), new Vector3(.04f, -.024f, -.03f), close);
            var thumbTip = Vector3.Lerp(new Vector3(.072f, -.01f, -.004f), new Vector3(.021f, -.031f, -.009f), close);
            Segment(thumb[0], thumbBase, thumbMid, .0108f);
            Segment(thumb[1], thumbMid, thumbTip, .0098f);

            // Forearm skin out of the wrist, then the jacket sleeve to an elbow below and behind the camera.
            var wrist = Root.TransformPoint(new Vector3(0f, 0f, -.105f));
            var along = (elbow - wrist).normalized;
            WorldSegment(forearm, wrist - along * .01f, wrist + along * .07f, .027f);
            WorldSegment(cuff, wrist + along * .06f, wrist + along * .085f, .041f);
            WorldSegment(sleeve, wrist + along * .07f, elbow, .046f);
        }

        /// <summary>A point on the circle of radius <paramref name="radius"/> around the bar; 0° nearest the viewer, 90° on top.</summary>
        private static Vector3 Around(float x, float degrees, float radius)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector3(x, Mathf.Sin(angle) * radius, -Mathf.Cos(angle) * radius);
        }

        private static void Segment(Transform piece, Vector3 from, Vector3 to, float radius)
        {
            var offset = to - from;
            piece.localPosition = (from + to) * .5f;
            piece.localRotation = Quaternion.FromToRotation(Vector3.up, offset.sqrMagnitude > 1e-8f ? offset : Vector3.up);
            piece.localScale = new Vector3(radius * 2f, (offset.magnitude + radius * 2f) * .5f, radius * 2f);
        }

        private static void WorldSegment(Transform piece, Vector3 from, Vector3 to, float radius)
        {
            var offset = to - from;
            piece.SetPositionAndRotation((from + to) * .5f,
                Quaternion.FromToRotation(Vector3.up, offset.sqrMagnitude > 1e-8f ? offset : Vector3.up));
            var parentScale = piece.parent ? piece.parent.lossyScale : Vector3.one;
            piece.localScale = new Vector3(radius * 2f / parentScale.x, (offset.magnitude + radius * 2f) * .5f / parentScale.y,
                radius * 2f / parentScale.z);
        }
    }
}
