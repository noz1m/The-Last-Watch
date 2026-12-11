using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Core.Domain;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>
    /// Head-to-chest portraits for the brigade cards (story-003, AC-4). Clones the two scene dispatcher
    /// models once, tints the uniform per profession through MaterialPropertyBlock (clones only), renders
    /// each clone into its own RenderTexture with a dedicated camera, then switches the rig off.
    /// </summary>
    public sealed class BrigadePortraits : IDisposable
    {
        private const int PortraitLayer = 31;
        private const int Width = 180, Height = 240;
        private static readonly Vector3 RigOrigin = new(0f, -2000f, 0f);
        private const float Spacing = 25f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColor = Shader.PropertyToID("_Color");

        // Figure per profession: true = male dispatcher model, false = female. Proposal, awaiting user sign-off.
        private static readonly Dictionary<PatrolUnitType, (bool Male, Color Uniform)> Looks = new()
        {
            [PatrolUnitType.FireCrew] = (true, new Color(.72f, .16f, .10f)),
            [PatrolUnitType.Ranger] = (false, new Color(.42f, .40f, .24f)),
            [PatrolUnitType.Maintenance] = (true, new Color(.30f, .38f, .48f)),
            [PatrolUnitType.SearchAndRescue] = (false, new Color(.92f, .45f, .08f)),
            [PatrolUnitType.WildlifeSpecialist] = (true, new Color(.20f, .42f, .22f)),
            [PatrolUnitType.Hunter] = (true, new Color(.28f, .32f, .19f)),
        };

        private readonly Dictionary<PatrolUnitType, RawImage> slots = new();
        private readonly List<RenderTexture> textures = new();
        private GameObject rig;
        private bool started;

        /// <summary>Registers the card image that receives the portrait for <paramref name="role"/>.</summary>
        public void Bind(PatrolUnitType role, RawImage image) => slots[role] = image;

        /// <summary>Starts the one-time render on first call; later calls do nothing.</summary>
        public void RenderOnce(MonoBehaviour host)
        {
            if (started || !host) return;
            started = true;
            host.StartCoroutine(Render());
        }

        private IEnumerator Render()
        {
            var female = FindDispatcher("North dispatcher");
            var male = FindDispatcher("South dispatcher");
            if (!female && !male) yield break;

            // Clones are created under an inactive root, so none of their scripts wake up.
            rig = new GameObject("Brigade portrait rig");
            rig.SetActive(false);
            var figures = new List<(PatrolUnitType Role, GameObject Figure)>();
            var index = 0;
            foreach (var pair in Looks)
            {
                var source = pair.Value.Male ? male ?? female : female ?? male;
                var figure = UnityEngine.Object.Instantiate(source, rig.transform);
                figure.name = "Portrait " + pair.Key;
                figure.transform.SetPositionAndRotation(RigOrigin + Vector3.right * (Spacing * index++), Quaternion.Euler(0f, 180f, 0f));
                Strip(figure);
                Tint(figure, pair.Value.Uniform);
                figures.Add((pair.Key, figure));
            }

            foreach (var (_, figure) in figures) SetLayer(figure.transform);
            yield return null; // let the stripped components finish destroying
            rig.SetActive(true);

            // All five render in the same frame: one camera + one lamp per figure. Figures stand 25 m apart and
            // each camera's ortho frame (< 1 m) and far clip (10 m) see only its own figure.
            var cameras = new List<Camera>();
            foreach (var (role, figure) in figures)
            {
                var (center, height) = Frame(figure);
                var target = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Brigade portrait " + role,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                textures.Add(target);
                var camera = new GameObject("Portrait camera " + role, typeof(Camera)).GetComponent<Camera>();
                camera.transform.SetParent(rig.transform, false);
                camera.enabled = false;
                camera.orthographic = true;
                camera.cullingMask = 1 << PortraitLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(28, 38, 44, 255);
                camera.nearClipPlane = .05f;
                camera.farClipPlane = 10f;
                camera.depth = -100;
                var urp = camera.GetUniversalAdditionalCameraData();
                urp.renderShadows = false;
                urp.renderPostProcessing = false;
                urp.antialiasing = AntialiasingMode.None;
                // Figures face -Z; the camera stands in front of them looking +Z.
                camera.transform.SetPositionAndRotation(center + Vector3.back * 3f, Quaternion.identity);
                camera.orthographicSize = height * .5f;
                camera.aspect = Width / (float)Height;
                camera.targetTexture = target;
                cameras.Add(camera);
                var lamp = new GameObject("Portrait light " + role, typeof(Light)).GetComponent<Light>();
                lamp.transform.SetParent(rig.transform, false);
                lamp.type = LightType.Point;
                lamp.range = 6f;
                lamp.intensity = 4f;
                lamp.shadows = LightShadows.None;
                lamp.transform.position = center + new Vector3(-.8f, .6f, -1.6f);
            }

            foreach (var camera in cameras) camera.enabled = true;
            yield return new WaitForEndOfFrame();
            foreach (var camera in cameras)
            {
                camera.enabled = false;
                camera.targetTexture = null;
            }
            rig.SetActive(false);
            for (var i = 0; i < figures.Count; i++)
            {
                if (!slots.TryGetValue(figures[i].Role, out var image) || !image) continue;
                image.texture = textures[i];
                image.color = Color.white;
            }
        }

        private static GameObject FindDispatcher(string name) =>
            UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Include)
                .FirstOrDefault(animator => animator.gameObject.name == name)?.gameObject;

        private static void Strip(GameObject figure)
        {
            foreach (var animator in figure.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            foreach (var behaviour in figure.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.Destroy(behaviour);
            foreach (var collider in figure.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(collider);
            foreach (var audio in figure.GetComponentsInChildren<AudioSource>(true)) UnityEngine.Object.Destroy(audio);
            foreach (var light in figure.GetComponentsInChildren<Light>(true)) UnityEngine.Object.Destroy(light);
            foreach (var camera in figure.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.Destroy(camera);
            foreach (var body in figure.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
            foreach (var skinned in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skinned.updateWhenOffscreen = true;
        }

        // Recolours only the uniform sub-meshes (Navy = jacket, Trim = darker accents) of this clone.
        private static void Tint(GameObject figure, Color uniform)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in figure.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (!materials[i]) continue;
                    var name = materials[i].name;
                    var trim = name.Contains("Trim");
                    if (!trim && !name.Contains("Navy")) continue;
                    var color = trim ? uniform * .55f : uniform;
                    color.a = 1f;
                    renderer.GetPropertyBlock(block, i);
                    block.SetColor(BaseColor, color);
                    block.SetColor(LegacyColor, color);
                    renderer.SetPropertyBlock(block, i);
                    block.Clear();
                }
            }
        }

        private static void SetLayer(Transform node)
        {
            node.gameObject.layer = PortraitLayer;
            foreach (Transform child in node) SetLayer(child);
        }

        // Head-to-chest frame: humanoid bones first, then avatar bone names, then renderer bounds.
        private static (Vector3 Center, float Height) Frame(GameObject figure)
        {
            var animator = figure.GetComponent<Animator>();
            var head = Bone(animator, HumanBodyBones.Head, "Head");
            var chest = Bone(animator, HumanBodyBones.UpperChest, "UpperChest") ?? Bone(animator, HumanBodyBones.Chest, "Chest");
            if (head && chest && head.position.y > chest.position.y)
            {
                var span = head.position.y - chest.position.y;
                var bottom = chest.position.y - span * .35f;
                var top = head.position.y + span * .95f;
                return (new Vector3(head.position.x, (bottom + top) * .5f, head.position.z), top - bottom);
            }

            var renderers = figure.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return (figure.transform.position + Vector3.up * 1.4f, .7f);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var height = bounds.size.y * .38f;
            return (new Vector3(bounds.center.x, bounds.max.y - height * .5f, bounds.center.z), height);
        }

        private static Transform Bone(Animator animator, HumanBodyBones bone, string humanName)
        {
            if (!animator || !animator.avatar || !animator.avatar.isHuman) return null;
            var found = animator.GetBoneTransform(bone);
            if (found) return found;
            var mapped = animator.avatar.humanDescription.human.FirstOrDefault(entry => entry.humanName == humanName).boneName;
            return string.IsNullOrEmpty(mapped) ? null : Find(animator.transform, mapped);
        }

        private static Transform Find(Transform node, string name)
        {
            if (node.name == name) return node;
            foreach (Transform child in node)
            {
                var found = Find(child, name);
                if (found) return found;
            }
            return null;
        }

        /// <summary>Releases the render textures and destroys the cloned rig.</summary>
        public void Dispose()
        {
            foreach (var texture in textures)
            {
                if (!texture) continue;
                texture.Release();
                UnityEngine.Object.Destroy(texture);
            }
            textures.Clear();
            if (rig) UnityEngine.Object.Destroy(rig);
            rig = null;
        }
    }
}
