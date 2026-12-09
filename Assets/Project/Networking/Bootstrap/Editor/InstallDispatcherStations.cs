using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    public static class InstallDispatcherStations
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string ModelPath = "Assets/Dispatchers";
        private const string GameMaterials = ModelPath + "/GameMaterials";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var game = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>();
            if (game.GetComponent<DispatcherStations>())
                throw new InvalidOperationException("The dispatchers are already installed.");
            var player = UnityEngine.Object.FindAnyObjectByType<TowerPlayerController>();
            var situation = UnityEngine.Object.FindAnyObjectByType<SituationPanelController>();
            var coop = game.GetComponent<ReserveCoopSession>();
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var south = GameObject.Find("South watchtower").transform;
            var partner = (GameObject)new SerializedObject(coop).FindProperty("partnerModel").objectReferenceValue;
            foreach (var renderer in partner.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;

            Directory.CreateDirectory(GameMaterials);
            AssetDatabase.Refresh();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("Missing URP Lit shader.");
            var northStand = CreateStand(north);
            var southStand = CreateStand(south);
            var woman = Place("DispatcherWoman", "North dispatcher", northStand, shader);
            var man = Place("DispatcherMan", "South dispatcher", southStand, shader);

            var stations = game.gameObject.AddComponent<DispatcherStations>();
            Bind(stations, "northTower", north, "southTower", south, "northStand", northStand,
                "southStand", southStand, "northModel", woman, "southModel", man, "player", player,
                "situation", situation, "coop", coop, "partnerAnchor", partner.transform);
            var radio = game.gameObject.AddComponent<DispatcherRadio>();
            Bind(radio, "stations", stations, "coop", coop);
            Bind(player, "dispatchers", stations);
            Bind(situation, "dispatchers", stations);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dispatcher scene.");
            AssetDatabase.SaveAssets();
            ValidateSaved();
        }

        public static void ValidateSaved()
        {
            EditorSceneManager.OpenScene(ScenePath);
            foreach (var name in new[] { "North dispatcher", "South dispatcher" })
            {
                var model = GameObject.Find(name);
                var animator = model.GetComponent<Animator>();
                var materials = model.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray();
                if (!animator.avatar || !animator.avatar.isHuman || !animator.avatar.isValid ||
                    animator.runtimeAnimatorController.animationClips.Select(c => c.name).Distinct().Count() != 7 ||
                    materials.Length == 0 || materials.Any(m => !m || m.shader.name != "Universal Render Pipeline/Lit") ||
                    !materials.Any(m => m.name.EndsWith("Face") && m.GetTexture("_BaseMap")))
                    throw new InvalidOperationException("Invalid model, animation or materials: " + name);
                if (!model.transform.IsChildOf(GameObject.Find(name.StartsWith("North") ? "Prototype-Tower-Room" : "South watchtower").transform))
                    throw new InvalidOperationException("Dispatcher is outside the expected tower: " + name);
            }
            Debug.Log("DISPATCHER SCENE VERIFIED: both models, face maps, URP materials and seven animation clips each.");
        }

        private static Transform CreateStand(Transform tower)
        {
            var desk = tower.Find("Desk interaction point");
            var point = new GameObject("Dispatcher station point").transform;
            point.SetParent(tower, false);
            point.localPosition = desk.localPosition + new Vector3(-1.45f, .02f, -.78f);
            point.localRotation = Quaternion.Euler(0f, 28f, 0f);
            return point;
        }

        private static Animator Place(string assetName, string displayName, Transform stand, Shader shader)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelPath}/Prefabs/{assetName}.prefab");
            if (!prefab) throw new InvalidOperationException("Missing dispatcher prefab: " + assetName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stand);
            instance.name = displayName;
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = instance.GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var converted = new Dictionary<Material, Material>();
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (var index = 0; index < materials.Length; index++)
                {
                    var source = materials[index];
                    if (!source) throw new InvalidOperationException("Missing material on " + assetName);
                    if (!converted.TryGetValue(source, out var target))
                    {
                        target = new Material(shader) { name = source.name, enableInstancing = true };
                        target.SetColor("_BaseColor", source.color);
                        target.SetTexture("_BaseMap", source.mainTexture);
                        target.SetFloat("_Smoothness", source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .25f);
                        AssetDatabase.CreateAsset(target, AssetDatabase.GenerateUniqueAssetPath($"{GameMaterials}/{assetName}-{source.name}.mat"));
                        converted.Add(source, target);
                    }
                    materials[index] = target;
                }
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            return animator;
        }

        private static void Bind(UnityEngine.Object component, params object[] assignments)
        {
            var serialized = new SerializedObject(component);
            for (var i = 0; i < assignments.Length; i += 2)
                serialized.FindProperty((string)assignments[i]).objectReferenceValue = (UnityEngine.Object)assignments[i + 1];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
