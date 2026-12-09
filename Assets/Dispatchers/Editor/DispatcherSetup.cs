using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

internal sealed class DispatcherSetup : AssetPostprocessor
{
    private const string Root = "Assets/Dispatchers";
    private static readonly string[] Characters = { "DispatcherWoman", "DispatcherMan" };
    private static readonly string[] Motions =
        { "Idle", "Walk", "Run", "Jump", "SitAtDesk", "SitDown", "StandUp" };

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "/Models/") && !assetPath.StartsWith(Root + "/Animations/"))
            return;

        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = assetPath.StartsWith(Root + "/Animations/");
        importer.importCameras = false;
        importer.importLights = false;
    }

    [MenuItem("Tools/Dispatchers/Build or update prefabs")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Root + "/Materials");
        AssetDatabase.Refresh();
        foreach (var character in Characters)
        {
            var modelPath = $"{Root}/Models/{character}.fbx";
            BindFaceMaterial(character, modelPath);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().Single();
            if (!model || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException($"{character}: invalid Humanoid Avatar.");
            var clips = Motions.Select(name => ImportClip(character, name)).ToArray();

            var folder = $"{Root}/Prefabs";
            var controllerPath = $"{folder}/{character}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions)
                machine.RemoveAnyStateTransition(transition);
            foreach (var state in machine.states)
                machine.RemoveState(state.state);
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter
                { name = "Grounded", type = AnimatorControllerParameterType.Bool, defaultBool = true });
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            var states = clips.Select((clip, i) =>
            {
                var state = machine.AddState(Motions[i], new Vector3(230 + (i % 3) * 220, 50 + (i / 3) * 110));
                state.motion = clip;
                state.writeDefaultValues = false;
                return state;
            }).ToArray();
            machine.defaultState = states[0];
            for (var i = 0; i < 3; i++)
            {
                var sitting = Connect(states[i], states[5]);
                sitting.AddCondition(AnimatorConditionMode.If, 0, "Seated");
                var jumping = Connect(states[i], states[3]);
                jumping.AddCondition(AnimatorConditionMode.IfNot, 0, "Seated");
                jumping.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            }

            Speed(states[0], states[2], AnimatorConditionMode.Greater, 2.2f);
            Speed(states[0], states[1], AnimatorConditionMode.Greater, 0.12f);
            Speed(states[1], states[2], AnimatorConditionMode.Greater, 2.2f);
            Speed(states[1], states[0], AnimatorConditionMode.Less, 0.08f);
            Speed(states[2], states[0], AnimatorConditionMode.Less, 0.08f);
            Speed(states[2], states[1], AnimatorConditionMode.Less, 1.9f);
            states[3].speed = 1.33f;
            Connect(states[3], states[0], true).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Connect(states[5], states[4], true);
            Connect(states[4], states[6]).AddCondition(AnimatorConditionMode.IfNot, 0, "Seated");
            Connect(states[6], states[0], true);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var animator = instance.GetComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                var renderer = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (!renderer || renderer.sharedMesh.vertexCount == 0 || renderer.bones.Length < 15)
                    throw new InvalidOperationException($"{character}: missing skinned geometry.");
                if (!animator.GetBoneTransform(HumanBodyBones.Hips) || !animator.GetBoneTransform(HumanBodyBones.LeftFoot))
                    throw new InvalidOperationException($"{character}: incomplete humanoid mapping.");
                if (!renderer.sharedMaterials.Any(material => material && material.name == character + "Face" && material.mainTexture))
                    throw new InvalidOperationException($"{character}: face atlas is missing from the skinned mesh.");
                renderer.updateWhenOffscreen = true;
                PrefabUtility.SaveAsPrefabAsset(instance, $"{folder}/{character}.prefab", out var saved);
                if (!saved)
                    throw new InvalidOperationException($"{character}: prefab could not be saved.");
                VerifyPlayback(animator, controller, character);
                Debug.Log($"Dispatcher verified: {character}, {renderer.sharedMesh.vertexCount} vertices, {renderer.bones.Length} bones, {clips.Length} Humanoid clips.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static void BindFaceMaterial(string character, string modelPath)
    {
        var faceName = character + "Face";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{faceName}.png");
        if (!texture)
            throw new InvalidOperationException($"{character}: face texture could not be imported.");
        var materialPath = $"{Root}/Materials/{faceName}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            var pipelineMaterial = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.defaultMaterial;
            var shader = pipelineMaterial ? pipelineMaterial.shader : Shader.Find("Standard");
            material = new Material(shader) { name = faceName };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.color = Color.white;
        material.mainTexture = texture;
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.13f);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.13f);
        EditorUtility.SetDirty(material);
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), faceName), material);
        importer.SaveAndReimport();
    }

    private static void VerifyPlayback(Animator animator, AnimatorController controller, string character)
    {
        var graph = PlayableGraph.Create(character + " verification");
        try
        {
            var player = AnimatorControllerPlayable.Create(graph, controller);
            AnimationPlayableOutput.Create(graph, "Character", animator).SetSourcePlayable(player);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            void Evaluate(float duration)
            {
                for (var i = 0; i < Mathf.RoundToInt(duration * 60); i++)
                    graph.Evaluate(1f / 60f);
            }

            void Expect(string state)
            {
                if (!player.GetCurrentAnimatorStateInfo(0).IsName(state))
                    throw new InvalidOperationException($"{character}: expected Animator state {state}.");
            }

            graph.Play();
            Evaluate(0.3f);
            Expect("Idle");
            var standingHeight = hips.position.y;
            var restingReach = Vector3.Dot(leftHand.position - hips.position, animator.transform.forward);
            player.SetFloat("Speed", 1.4f);
            Evaluate(0.3f);
            Expect("Walk");
            var footBefore = foot.position;
            Evaluate(0.24f);
            if (Vector3.Distance(footBefore, foot.position) < 0.02f)
                throw new InvalidOperationException($"{character}: Walk did not move the foot.");
            player.SetFloat("Speed", 3f);
            Evaluate(0.3f);
            Expect("Run");
            player.SetFloat("Speed", 0f);
            player.SetTrigger("Jump");
            Evaluate(0.47f);
            Expect("Jump");
            if (hips.position.y < standingHeight + 0.1f)
                throw new InvalidOperationException($"{character}: Jump did not lift the hips.");
            Evaluate(0.9f);
            Expect("Idle");
            player.SetBool("Seated", true);
            Evaluate(0.35f);
            Expect("SitDown");
            Evaluate(1.2f);
            Expect("SitAtDesk");
            var seatedReach = Vector3.Dot(leftHand.position - hips.position, animator.transform.forward);
            if (hips.position.y > standingHeight - 0.2f || seatedReach < restingReach + 0.10f)
                throw new InvalidOperationException($"{character}: seated pose did not lower hips and move hands forward ({hips.position.y}, {seatedReach}, {restingReach}).");
            player.SetBool("Seated", false);
            Evaluate(0.3f);
            Expect("StandUp");
            Evaluate(1.25f);
            Expect("Idle");
            if (Mathf.Abs(hips.position.y - standingHeight) > 0.05f)
                throw new InvalidOperationException($"{character}: StandUp did not restore the standing height.");
            Debug.Log($"Dispatcher playback verified: {character}, all seven states.");
        }
        finally
        {
            graph.Destroy();
        }
    }

    private static AnimationClip ImportClip(string character, string motion)
    {
        var path = $"{Root}/Animations/{character}/{motion}.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        var settings = importer.defaultClipAnimations.Single();
        settings.name = motion;
        settings.loopTime = motion == "Idle" || motion == "Walk" || motion == "Run" || motion == "SitAtDesk";
        settings.loopPose = settings.loopTime;
        settings.lockRootRotation = true;
        settings.lockRootHeightY = true;
        settings.lockRootPositionXZ = true;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionY = true;
        settings.keepOriginalPositionXZ = true;
        importer.clipAnimations = new[] { settings };
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c => c.name == motion);
        if (!clip.humanMotion || clip.length < 0.1f || AnimationUtility.GetCurveBindings(clip).Length == 0)
            throw new InvalidOperationException($"{character}/{motion}: invalid Humanoid motion.");
        return clip;
    }

    private static AnimatorStateTransition Connect(AnimatorState from, AnimatorState to, bool finish = false)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = finish;
        transition.exitTime = 0.95f;
        transition.hasFixedDuration = true;
        transition.duration = finish ? 0.08f : 0.13f;
        return transition;
    }

    private static void Speed(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float speed)
    {
        Connect(from, to).AddCondition(mode, speed, "Speed");
    }
}
