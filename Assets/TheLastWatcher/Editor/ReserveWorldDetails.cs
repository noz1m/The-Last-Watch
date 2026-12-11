using System;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveWorldDetails
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/Apply World Detail Fixes")]
        public static void BakeAndBuild()
        {
            ReserveTreeLodMaterials.Bake();
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("The reserve scene is missing.");
            BakeSigns();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("The reserve terrain is missing.");
            var lamps = GameObject.Find("Reserve stair lanterns") ?? new GameObject("Reserve stair lanterns");
            BakeLantern(terrain, lamps.transform, "Tower approach", "North stair lantern");
            BakeLantern(terrain, lamps.transform, "South tower stairs", "South stair lantern");
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the reserve world details.");
            AutonomousBuildMac.BuildStaging();
        }

        private static void BakeSigns()
        {
            var owner = GameObject.Find("Reserve world signage") ?? new GameObject("Reserve world signage");
            if (!owner.TryGetComponent<ReserveWorldSigns>(out var controller))
                controller = owner.AddComponent<ReserveWorldSigns>();
            var player = Object.FindAnyObjectByType<TowerPlayerController>();
            var shader = Shader.Find("The Last Watch/Painted Sign");
            if (!player || !shader) throw new InvalidOperationException("The sign shader or player is missing.");
            const string path = "Assets/TheLastWatcher/Generated/Materials/Reserve_PaintedSign.mat";
            var ink = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!ink)
            {
                ink = new Material(shader);
                AssetDatabase.CreateAsset(ink, path);
            }

            var signs = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var sign in signs.Where(sign => sign.name == "Sector boundary label"))
            {
                var plate = sign.transform.parent.Find("Sector plate");
                if (!plate || !sign.font) continue;
                sign.font.RequestCharactersInTexture(sign.text, sign.fontSize, sign.fontStyle);
                var bounds = sign.GetComponent<MeshRenderer>().localBounds;
                var width = bounds.size.x * Mathf.Abs(sign.transform.lossyScale.x);
                var height = bounds.size.y * Mathf.Abs(sign.transform.lossyScale.y);
                if (width > .001f && height > .001f)
                {
                    var factor = Mathf.Min(1f, Mathf.Min(plate.lossyScale.x * .88f / width, plate.lossyScale.y * .78f / height));
                    sign.transform.localScale *= factor;
                }
                sign.transform.localPosition = plate.localPosition + Vector3.forward * (plate.localScale.z * .5f + .002f);
            }
            var binding = new SerializedObject(controller);
            binding.FindProperty("observer").objectReferenceValue = player.transform;
            binding.FindProperty("litInk").objectReferenceValue = ink;
            var entries = binding.FindProperty("signs");
            entries.arraySize = signs.Length;
            for (var i = 0; i < signs.Length; i++) entries.GetArrayElementAtIndex(i).objectReferenceValue = signs[i];
            binding.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"RESERVE SIGNAGE: {signs.Length} painted labels, fade 2–4 m.");
        }

        private static void BakeLantern(Terrain terrain, Transform root, string approachName, string fixtureName)
        {
            var approach = GameObject.Find(approachName)?.transform;
            var access = approach ? approach.Find("Access lighting") : null;
            if (!access) throw new InvalidOperationException($"Missing access lighting at {approachName}.");
            var fixture = root.Find(fixtureName);
            if (!fixture)
            {
                fixture = new GameObject(fixtureName).transform;
                fixture.SetParent(root, false);
            }
            var post = fixture.Find("Lower landing post") ?? access.Find("Lower landing post");
            var lens = fixture.Find("Lower landing lens") ?? access.Find("Lower landing lens");
            var pool = fixture.Find("Path pool") ?? access.Find("Path pool");
            if (!post || !lens || !pool || !pool.TryGetComponent<Light>(out var beam))
                throw new InvalidOperationException($"Incomplete staircase lantern at {approachName}.");

            var foot = post.position;
            foot.y = terrain.GetPosition().y + terrain.SampleHeight(foot);
            var toward = approach.position - foot;
            toward.y = 0f;
            toward.Normalize();
            fixture.SetPositionAndRotation(foot, Quaternion.LookRotation(toward));
            var enamel = LWAssets.Mat("Reserve_StairLanternEnamel", new Color(.098f, .112f, .119f), .31f, .54f);
            var glass = LWAssets.Mat("Reserve_StairLanternDiffuser", new Color(.72f, .61f, .42f), .28f);
            glass.EnableKeyword("_EMISSION");
            glass.SetColor("_EmissionColor", new Color(.68f, .44f, .21f));
            EditorUtility.SetDirty(glass);

            void Place(Transform part, Vector3 position, Vector3 dimensions, Material material)
            {
                part.SetParent(fixture, false);
                part.SetLocalPositionAndRotation(position, Quaternion.identity);
                part.localScale = dimensions;
                if (material) part.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            Transform Part(string name, Vector3 position, Vector3 dimensions)
            {
                var part = fixture.Find(name);
                if (!part)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = name;
                    part = go.transform;
                    Object.DestroyImmediate(go.GetComponent<BoxCollider>());
                }
                Place(part, position, dimensions, enamel);
                return part;
            }

            Place(post, new Vector3(0f, 1.16f, 0f), new Vector3(.115f, 2.38f, .115f), enamel);
            if (!post.GetComponent<BoxCollider>()) post.gameObject.AddComponent<BoxCollider>();
            Part("Anchor plate", new Vector3(0f, .024f, 0f), new Vector3(.24f, .071f, .24f));
            Part("Lantern arm", new Vector3(0f, 2.28f, .16f), new Vector3(.098f, .112f, .36f));
            Part("Shielded lantern housing", new Vector3(0f, 2.30f, .34f), new Vector3(.34f, .135f, .40f));
            Place(lens, new Vector3(0f, 2.215f, .34f), new Vector3(.258f, .046f, .301f), glass);
            lens.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Place(pool, new Vector3(0f, 2.17f, .35f), Vector3.one, null);
            pool.localRotation = Quaternion.LookRotation(new Vector3(0f, -1f, .49f));
            beam.type = LightType.Spot;
            beam.color = new Color32(255, 214, 172, 255);
            beam.intensity = 3.5f;
            beam.range = 6.2f;
            beam.spotAngle = 85f;
            beam.innerSpotAngle = 51f;
            beam.shadows = LightShadows.Soft;
            beam.shadowStrength = .79f;
            beam.shadowBias = .18f;
            beam.shadowNormalBias = .24f;
            beam.shadowNearPlane = .08f;
            Debug.Log($"RESERVE STAIR LANTERN: {fixtureName}, grounded base, 2.17 m light origin, {beam.range:F1} m shielded beam.");
        }
    }
}
