using TheLastWatch.Core.Domain;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class DispatcherStations : MonoBehaviour
    {
        [SerializeField] private Transform northTower;
        [SerializeField] private Transform southTower;
        [SerializeField] private Transform northStand;
        [SerializeField] private Transform southStand;
        [SerializeField] private Animator northModel;
        [SerializeField] private Animator southModel;
        [SerializeField] private TowerPlayerController player;
        [SerializeField] private SituationPanelController situation;
        [SerializeField] private ReserveCoopSession coop;
        [SerializeField] private Transform partnerAnchor;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Jump = Animator.StringToHash("Jump");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private DispatcherFlashlightPose northFlashlight, southFlashlight;
        private DispatcherSwitchPose northSwitch, southSwitch;
        private static readonly int Seated = Animator.StringToHash("Seated");
        private bool partnerWasActive;
        private Vector3 lastPartnerPosition;
        public TowerId ActiveTower { get; private set; } = TowerId.North;

        public Transform ActiveTowerTransform => GetTower(ActiveTower);
        internal Transform GetTower(TowerId tower) => tower == TowerId.North ? northTower : southTower;

        private Animator ActiveModel => ActiveTower == TowerId.North ? northModel : southModel;
        private Animator OtherModel => ActiveTower == TowerId.North ? southModel : northModel;

        private void Start()
        {
            northFlashlight = northModel.gameObject.AddComponent<DispatcherFlashlightPose>();
            southFlashlight = southModel.gameObject.AddComponent<DispatcherFlashlightPose>();
            northSwitch = northModel.gameObject.AddComponent<DispatcherSwitchPose>();
            southSwitch = southModel.gameObject.AddComponent<DispatcherSwitchPose>();
            RefreshModels();
        }

        internal void AnimateJump()
        {
            if (ActiveModel.isActiveAndEnabled) ActiveModel.SetTrigger(Jump);
        }

        internal Transform UpdateFlashlightPose(bool holding, Vector3 aim, float elapsed)
        {
            var pose = ActiveTower == TowerId.North ? northFlashlight : southFlashlight;
            if (!pose) return null;
            pose.UpdateHold(holding, aim, elapsed);
            return pose.LightOrigin;
        }

        /// <summary>Pins the walking dispatcher's left hand to the emergency switch grip (third person).</summary>
        internal void UpdateSwitchPose(float weight, Vector3 grip, Vector3 barAxis, Vector3 lookAt)
        {
            var pose = ActiveTower == TowerId.North ? northSwitch : southSwitch;
            if (pose) pose.Set(weight, grip, barAxis, lookAt);
        }

        internal DispatcherSwitchPose ActiveSwitchPose => ActiveTower == TowerId.North ? northSwitch : southSwitch;

        private void LateUpdate()
        {
            var partnerActive = partnerAnchor.gameObject.activeSelf;
            if (partnerActive != partnerWasActive) RefreshModels();
            if (!partnerActive) return;

            var position = partnerAnchor.position;
            var step = position - lastPartnerPosition;
            step.y = 0f;
            var speed = step.magnitude / Mathf.Max(Time.unscaledDeltaTime, .001f);
            if (step.magnitude < 1.5f)
                Animate(OtherModel, step, speed > 3.65f, Time.unscaledDeltaTime);
            else
                Animate(OtherModel, Vector3.zero, false, Time.unscaledDeltaTime);
            lastPartnerPosition = position;
        }

        public bool TrySwitch(TowerId tower)
        {
            if (coop.PlayingOnline || coop.HasConnectionAttempt || tower == ActiveTower) return false;
            SelectTower(tower, player.IsWalking);
            return true;
        }

        internal void ReturnHostToNorth()
        {
            if (ActiveTower != TowerId.North) SelectTower(TowerId.North, false);
        }

        private void SelectTower(TowerId tower, bool keepWalking)
        {
            situation.AssignTower(tower);
            player.MoveToTower(tower == TowerId.North ? northTower : southTower, keepWalking);
        }

        internal void UseTower(Transform tower)
        {
            ActiveTower = tower == southTower ? TowerId.South : TowerId.North;
            RefreshModels();
        }

        internal void RefreshModels()
        {
            partnerWasActive = partnerAnchor.gameObject.activeSelf;
            lastPartnerPosition = partnerAnchor.position;
            Attach(OtherModel, partnerWasActive ? partnerAnchor : ActiveTower == TowerId.North ? southStand : northStand);
            OtherModel.SetBool(Seated, false);
            northFlashlight?.ResetHold();
            southFlashlight?.ResetHold();
            northSwitch?.ResetHold();
            southSwitch?.ResetHold();
            var activeStand = ActiveTower == TowerId.North ? northStand : southStand;
            var chair = ActiveTowerTransform.Find("Dispatch furnishings/Dispatch chair");
            Attach(ActiveModel, player.IsWalking ? player.transform : chair ? chair : activeStand);
            ActiveModel.SetBool(Seated, !player.IsWalking && chair);
            ActiveModel.gameObject.SetActive(!player.IsWalking || player.IsThirdPerson);
            if (ActiveModel.isActiveAndEnabled)
            {
                ActiveModel.SetFloat(Speed, 0f);
                if (player.IsWalking && player.IsJumping) ActiveModel.SetTrigger(Jump);
            }
        }

        internal void UpdateLocalMotion(Vector3 planarMovement, bool sprint, float elapsed)
        {
            if (!ActiveModel.isActiveAndEnabled) return;
            ActiveModel.SetBool(Grounded, player.IsGrounded);
            Animate(ActiveModel, planarMovement, sprint, elapsed, player.FlashlightOn || player.IsOperatingSwitch ? player.transform.forward : null);
        }

        private static void Attach(Animator model, Transform anchor)
        {
            model.transform.SetParent(anchor, false);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.gameObject.SetActive(true);
            model.SetFloat(Speed, 0f);
            model.SetBool(Grounded, true);
        }

        private static void Animate(Animator model, Vector3 planarMovement, bool sprint, float elapsed, Vector3? look = null)
        {
            if (!model.isActiveAndEnabled) return;
            var speed = planarMovement.magnitude / Mathf.Max(elapsed, .001f);
            if (look.HasValue || speed >= .13f)
            {
                var heading = Quaternion.LookRotation(look ?? planarMovement);
                model.transform.rotation = Quaternion.RotateTowards(model.transform.rotation, heading, elapsed * 720f);
            }
            var gait = speed < .13f ? 0f : sprint && speed > 3.15f ? 3.2f : Mathf.Min(1.65f, speed * .52f);
            model.SetFloat(Speed, gait, .12f, elapsed);
        }
    }
}
