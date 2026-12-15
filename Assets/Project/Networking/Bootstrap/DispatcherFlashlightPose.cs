using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    [RequireComponent(typeof(Animator))]
    internal sealed class DispatcherFlashlightPose : MonoBehaviour
    {
        private Animator animator;
        private Transform shoulder, hand;
        private Vector3 aim;
        private float weight;
        internal Transform LightOrigin => weight > .035f ? hand : null;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            if (!animator.isHuman) return;
            shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        internal void UpdateHold(bool holding, Vector3 direction, float elapsed)
        {
            aim = direction;
            weight = Mathf.MoveTowards(weight, holding ? 1 : 0, elapsed * 5f);
        }

        internal void ResetHold() => weight = 0f;

        private void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !shoulder || !hand) return;
            var blend = Mathf.SmoothStep(0f, 1f, weight);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, blend);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, blend);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, blend);
            if (blend <= 0f) return;
            var body = transform;
            var reach = Vector3.Distance(shoulder.position, hand.position);
            reach = Mathf.Clamp(reach, .32f, .52f);
            animator.SetIKPosition(AvatarIKGoal.RightHand,
                shoulder.position + (body.forward * .72f + body.right * .11f - body.up * .33f) * reach);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow,
                shoulder.position + body.right * .29f - body.up * .35f);
            animator.SetIKRotation(AvatarIKGoal.RightHand, Quaternion.LookRotation(aim, Vector3.up) * Quaternion.Euler(0, 90, 0));
        }
    }

    internal static class FlashlightModel
    {
        internal static Transform BuildView(Transform camera)
        {
            var root = new GameObject("First-person flashlight and hand").transform;
            root.SetParent(camera, false);
            var skin = new Color(.56f, .37f, .28f);
            Piece(root, PrimitiveType.Capsule, "Jacket sleeve", new Vector3(.045f, -.045f, -.17f), new Vector3(.093f, .145f, .084f), new Color(.21f, .26f, .22f), true);
            Piece(root, PrimitiveType.Sphere, "Grip palm", new Vector3(.023f, -.014f, -.018f), new Vector3(.059f, .052f, .076f), skin);
            for (var i = 0; i < 4; i++)
                Piece(root, PrimitiveType.Capsule, "Grip finger", new Vector3(-.005f, -.022f, -.046f + i * .017f),
                    new Vector3(.015f, .026f, .015f), skin).localRotation = Quaternion.Euler(0, 0, 72);
            Piece(root, PrimitiveType.Capsule, "Thumb", new Vector3(.015f, .019f, .013f), new Vector3(.019f, .029f, .018f), skin, true);
            return root;
        }

        internal static Transform Piece(Transform parent, PrimitiveType shape, string name, Vector3 position,
            Vector3 scale, Color color, bool longitudinal = false)
        {
            var piece = GameObject.CreatePrimitive(shape);
            piece.name = name;
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            piece.transform.SetParent(parent, false);
            piece.transform.SetLocalPositionAndRotation(position, longitudinal ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline && pipeline.defaultMaterial) renderer.sharedMaterial = pipeline.defaultMaterial;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(properties);
            return piece.transform;
        }
    }
}
