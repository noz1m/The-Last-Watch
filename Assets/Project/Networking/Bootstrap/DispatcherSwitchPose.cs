using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Third-person body of the emergency switch: the left hand is pinned by IK to the lever's grip every frame, the
    /// elbow is kept out to the side and the head looks at the panel. The target is read in OnAnimatorIK, after the
    /// player moved the lever in Update, so the hand and the lever never part.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    internal sealed class DispatcherSwitchPose : MonoBehaviour
    {
        private Animator animator;
        private Transform shoulder;
        private float weight;
        private Vector3 grip, axis, look;

        /// <summary>Last hand goal sent to the animator (world), for tests and debugging.</summary>
        internal Vector3 HandGoal { get; private set; }
        internal float Weight => weight;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            if (animator.isHuman) shoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        }

        /// <summary>Hand on the grip with <paramref name="blend"/> (0..1); <paramref name="barAxis"/> is the grip bar's direction.</summary>
        internal void Set(float blend, Vector3 gripPoint, Vector3 barAxis, Vector3 lookAt)
        {
            weight = Mathf.Clamp01(blend);
            grip = gripPoint;
            axis = barAxis;
            look = lookAt;
        }

        internal void ResetHold() => weight = 0f;

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !shoulder) return;
            var blend = Mathf.SmoothStep(0f, 1f, weight);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, blend);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, blend * .75f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, blend);
            animator.SetLookAtWeight(blend * .8f, .15f, .65f, 1f, .5f);
            if (blend <= 0f) return;

            var body = transform;
            // Fingers point from the shoulder over the bar; the IK goal is the wrist, a palm's length short of the bar.
            var reach = Vector3.ProjectOnPlane(grip - shoulder.position, axis).normalized;
            if (reach == Vector3.zero) reach = body.forward;
            var up = Vector3.Cross(reach, axis).normalized;
            if (Vector3.Dot(up, Vector3.up) < 0f) up = -up;
            HandGoal = grip - reach * .075f + up * .028f;
            animator.SetIKPosition(AvatarIKGoal.LeftHand, HandGoal);
            // Humanoid left-hand goal: +x along the fingers, palm down onto the bar.
            animator.SetIKRotation(AvatarIKGoal.LeftHand, Quaternion.LookRotation(reach, up) * Quaternion.Euler(0f, -90f, 0f));
            animator.SetIKHintPosition(AvatarIKHint.LeftElbow, shoulder.position - body.right * .32f - body.up * .3f + body.forward * .05f);
            animator.SetLookAtPosition(look);
        }
    }
}
