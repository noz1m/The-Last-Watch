using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>Original articulated hiking outfit. One skinned mesh per visitor, one URP palette per group.</summary>
    internal enum Uniform { Visitor, Fire, Repair, Medical }

    internal sealed class TouristRig
    {
        private readonly Transform hips, chest, head;
        private readonly Transform[] thighs = new Transform[2], calves = new Transform[2],
            arms = new Transform[2], forearms = new Transform[2], boots = new Transform[2];
        private readonly Mesh mesh;
        private float stride, talk, fear, phone, gaze;
        public float Seated { get; private set; }

        public static Material CreateMaterial(out Texture2D texture)
        {
            string[] colors = { "D25A29","247778","C49B39","45659A","923F4A","60804C",
                "27333D","352720","D59A71","915E43","4F483E","181F26","DAD2B7","725034",
                "E43A18","E6F680","F4F2DD","137887","19314F","F0AB21","C72B30" };
            texture = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int i = 0; i < colors.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#" + colors[i], out var color);
                texture.SetPixel(i, 0, color);
            }
            texture.Apply(false, true);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", .12f);
            return material;
        }

        public TouristRig(Transform root, Material material, int seed, Uniform uniform = Uniform.Visitor)
        {
            int paletteWidth = material.GetTexture("_BaseMap").width;
            var bones = new List<Transform>();
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var uv = new List<Vector2>();
            var weights = new List<BoneWeight>();
            Transform Joint(Transform parent, string name, float x, float y, float z = 0)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                t.localPosition = new Vector3(x, y, z);
                bones.Add(t);
                return t;
            }

            // Tapered elliptical cross sections, ordered from bottom to top.
            void Part(Transform bone, int tint, float z, params (float y, float width, float depth)[] rings)
            {
                const int sides = 12;
                int first = vertices.Count;
                var center = root.InverseTransformPoint(bone.position) + Vector3.forward * z;
                int joint = bones.IndexOf(bone);
                for (int r = 0; r < rings.Length; r++)
                {
                    var ring = rings[r];
                    for (int j = 0; j < sides; j++)
                    {
                        float a = j * (Mathf.PI * 2 / sides);
                        vertices.Add(center + new Vector3(Mathf.Sin(a) * ring.width, ring.y, Mathf.Cos(a) * ring.depth));
                        uv.Add(new Vector2((tint + .5f) / paletteWidth, .5f));
                        weights.Add(new BoneWeight { boneIndex0 = joint, weight0 = 1 });
                        if (r == 0) continue;
                        int b = first + (r - 1) * sides, p = b + j, q = b + (j + 1) % sides;
                        indices.AddRange(new[] { p, q, p + sides, q, q + sides, p + sides });
                    }
                }
                int last = first + (rings.Length - 1) * sides;
                for (int j = 1; j < sides - 1; j++)
                    indices.AddRange(new[] { first, first + j + 1, first + j, last, last + j, last + j + 1 });
            }

            int coat = seed % 6, skin = 8 + seed % 2, pants = seed % 3 == 0 ? 10 : 6;
            bool responder = uniform != Uniform.Visitor;
            if (responder)
            {
                coat = uniform == Uniform.Fire ? 14 : uniform == Uniform.Medical ? 20 : 18;
                pants = 18;
            }
            hips = Joint(root, "Pelvis", 0, .92f);
            chest = Joint(hips, "Spine", 0, .06f);
            head = Joint(chest, "Neck", 0, .52f);
            Part(hips, pants, 0, (-.09f,.16f,.11f), (0,.19f,.135f), (.1f,.16f,.11f));
            Part(chest, coat, 0, (-.06f,.20f,.15f), (.12f,.175f,.13f), (.34f,.22f,.15f),
                (.425f,.235f,.125f), (.48f,.115f,.105f));
            Part(chest, 6, 0, (.44f,.135f,.13f), (.525f,.11f,.105f));
            Part(head, skin, .018f, (0,.068f,.08f), (.055f,.09f,.105f), (.15f,.105f,.112f), (.23f,.08f,.08f));
            Part(head, 7, -.03f, (.045f,.093f,.075f), (.17f,.11f,.114f), (.245f,.073f,.08f));
            Part(head, skin, .12f, (.078f,.021f,.022f), (.14f,.012f,.007f));
            if (responder)
            {
                int shell = uniform == Uniform.Medical ? 16 : 19;
                int stripe = uniform == Uniform.Medical ? 16 : 15;
                Part(head, shell, 0, (.136f,.15f,.16f), (.155f,.15f,.16f), (.16f,.126f,.14f),
                    (.245f,.108f,.12f), (.287f,.061f,.067f));
                // Helmet band, torch, belt, harness radio and aerial share the skinned palette.
                Part(head, 11, 0, (.171f,.129f,.144f), (.2f,.124f,.138f));
                Part(head, 11, .136f, (.163f,.042f,.02f), (.21f,.042f,.02f));
                Part(head, 16, .154f, (.17f,.025f,.01f), (.202f,.025f,.01f));
                Part(chest, 11, 0, (-.012f,.207f,.156f), (.036f,.205f,.153f));
                var radio = Joint(chest, "Shoulder radio", -.128f,.268f,.142f);
                Part(radio, 11, 0, (0,.041f,.027f), (.123f,.041f,.027f), (.13f,.034f,.021f));
                Part(radio, 11, 0, (.129f,.006f,.006f), (.214f,.004f,.004f));
                Part(radio, 12, .027f, (.074f,.026f,.004f), (.1f,.026f,.004f));
                Part(chest, stripe, 0, (.057f,.198f,.15f), (.105f,.19f,.144f));
                Part(chest, stripe, 0, (.298f,.225f,.152f), (.333f,.226f,.157f));
                Part(chest, coat, -.291f, (.095f,.128f,.052f), (.295f,.128f,.052f));
                if (uniform == Uniform.Fire)
                {
                    Part(chest, 19, -.345f, (.02f,.067f,.062f), (.055f,.103f,.094f),
                        (.39f,.103f,.094f), (.44f,.067f,.06f));
                    Part(chest, 11, -.345f, (.17f,.108f,.102f), (.214f,.108f,.102f));
                }
                if (uniform == Uniform.Medical)
                {
                    Part(chest, 16, -.343f, (.116f,.022f,.012f), (.272f,.022f,.012f));
                    Part(chest, 16, -.343f, (.173f,.082f,.012f), (.215f,.082f,.012f));
                }
            }
            else if (seed % 3 != 0)
            {
                Part(head, coat, 0, (.155f,.119f,.135f), (.23f,.109f,.12f), (.265f,.058f,.075f));
                Part(head, 11, .097f, (.15f,.107f,.116f), (.16f,.11f,.12f));
            }
            Part(chest, 10, -.18f, (.015f,.12f,.062f), (.08f,.18f,.11f), (.395f,.175f,.12f), (.47f,.12f,.085f));
            Part(chest, 13, -.27f, (.08f,.13f,.055f), (.245f,.13f,.06f));
            Part(chest, 12, -.255f, (.34f,.155f,.072f), (.38f,.155f,.072f));
            for (int i = 0; i < 2; i++)
            {
                float s = i * 2 - 1;
                var strap = Joint(chest, "Strap", s * .135f, 0);
                Part(strap, 10, .102f, (.05f,.02f,.022f), (.35f,.028f,.042f), (.45f,.023f,.033f));
                if (responder)
                {
                    Part(strap, 15, .143f, (.18f,.02f,.009f), (.28f,.021f,.009f));
                    var pouch = Joint(hips, "Utility pouch", s*.184f,.015f,.028f);
                    Part(pouch, 11, 0, (-.072f,.044f,.064f), (.054f,.048f,.068f));
                    Part(pouch, 10, 0, (.024f,.052f,.072f), (.065f,.052f,.072f));
                }
                thighs[i] = Joint(hips, "Thigh", s * .098f, 0);
                calves[i] = Joint(thighs[i], "Knee", 0, -.415f);
                boots[i] = Joint(calves[i], "Ankle", 0, -.415f);
                arms[i] = Joint(chest, "Shoulder", s * .218f, .398f);
                forearms[i] = Joint(arms[i], "Elbow", 0, -.303f);
                Part(thighs[i], pants, 0, (-.455f,.07f,.074f), (-.34f,.08f,.09f), (0,.098f,.116f));
                Part(calves[i], pants, 0, (-.39f,.064f,.069f), (-.16f,.077f,.083f), (.046f,.067f,.081f));
                Part(boots[i], 11, .047f, (-.09f,.079f,.151f), (-.034f,.079f,.151f), (.054f,.072f,.095f));
                Part(arms[i], coat, 0, (-.34f,.061f,.064f), (-.04f,.08f,.085f), (.047f,.05f,.058f));
                Part(forearms[i], coat, 0, (-.245f,.048f,.051f), (-.09f,.066f,.068f), (.04f,.054f,.058f));
                if (responder)
                {
                    Part(arms[i], 15, 0, (-.223f,.074f,.076f), (-.18f,.078f,.079f));
                    Part(calves[i], 15, 0, (-.29f,.075f,.083f), (-.24f,.079f,.087f));
                }
                Part(forearms[i], responder ? 11 : skin, 0, (-.375f,.03f,.04f), (-.31f,.044f,.057f), (-.229f,.037f,.039f));
            }

            if (uniform == Uniform.Fire && seed == 7)
            {
                Part(forearms[1], 11, 0, (-.54f,.041f,.041f), (-.49f,.055f,.055f), (-.33f,.043f,.043f));
                Part(forearms[1], 19, 0, (-.55f,.044f,.044f), (-.51f,.05f,.05f));
            }
            mesh = new Mesh { name = uniform.ToString() };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetUVs(0, uv);
            mesh.boneWeights = weights.ToArray();
            mesh.bindposes = bones.ConvertAll(t => t.worldToLocalMatrix * root.localToWorldMatrix).ToArray();
            mesh.RecalculateNormals();
            var renderer = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.allowOcclusionWhenDynamic = false;
            renderer.bones = bones.ToArray();
            renderer.rootBone = hips;
            renderer.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            // Include the full reach of seated visitors and working crews when the feed switches.
            renderer.localBounds = new Bounds(Vector3.zero, new Vector3(2.6f, 2.8f, 2.6f));
        }

        public void Pose(float dt, float time, float speed, bool sit, float drop, bool speaking,
            bool scared, bool calling, bool looking)
        {
            Seated = Mathf.MoveTowards(Seated, sit ? 1 : 0, dt * (scared ? 2.6f : 1.2f));
            float seat = Mathf.SmoothStep(0, 1, Seated);
            talk = Mathf.MoveTowards(talk, speaking ? 1 : 0, dt * 3);
            fear = Mathf.MoveTowards(fear, scared ? 1 : 0, dt * 5);
            phone = Mathf.MoveTowards(phone, calling ? 1 : 0, dt * 2);
            gaze = Mathf.MoveTowards(gaze, looking ? 1 : 0, dt);
            float run = Mathf.InverseLerp(1.5f, 3.6f, speed);
            float walk = Mathf.Clamp01(speed / 1.2f);
            stride += dt * speed * Mathf.Lerp(4.85f, 2.85f, run);
            float swing = Mathf.Sin(stride) * walk;
            float breath = Mathf.Sin(time * 2.25f);
            hips.localPosition = new Vector3(.022f * swing, .92f - drop * seat +
                .006f * breath + .034f * swing * swing, -.415f * seat);
            chest.localRotation = Quaternion.Euler(4 + 11 * run + 8 * seat + 15 * fear + breath,
                -8 * swing + gaze * 12 * Mathf.Sin(time), 0);
            head.localRotation = Quaternion.Euler(-5 - 9 * run + talk * 5 * Mathf.Sin(5 * time),
                (9 + 36 * gaze) * Mathf.Sin(time * .95f), 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i * 2 - 1;
                float bend = Mathf.Max(0, side * Mathf.Cos(stride)) * walk * (31 + 45 * run);
                float leg = Mathf.Lerp(-side * swing * (23 + 14 * run) - bend * .48f, -90, seat);
                float knee = Mathf.Lerp(bend, 90, seat);
                thighs[i].localRotation = Quaternion.Euler(leg, 0, 0);
                calves[i].localRotation = Quaternion.Euler(knee, 0, 0);
                boots[i].localRotation = Quaternion.Euler(-leg - knee, 0, 0);
                float gesture = i == 1 ? talk * (23 + 12 * Mathf.Sin(time * 4)) : 0;
                float call = i == 1 ? phone : 0;
                arms[i].localRotation = Quaternion.Euler(side * swing * (20 + 15 * run) - 22 * seat -
                    gesture - 48 * fear - 28 * call, 0, side * (6 + 24 * fear + 12 * call));
                forearms[i].localRotation = Quaternion.Euler(-12 - 54 * run - 39 * seat -
                    gesture - 88 * fear - 126 * call, 0, -side * 26 * call);
            }
        }

        public Vector3 Hand => forearms[1].TransformPoint(Vector3.down * .55f);

        public Vector3 Tank => chest.TransformPoint(new Vector3(.075f,.06f,-.345f));
        public Vector3 Grip => forearms[1].TransformPoint(Vector3.down * .31f);

        // Extend the legs when sitting on the ground rather than on a bench.
        public void SitOnGround()
        {
            for (int i = 0; i < 2; i++)
            {
                calves[i].localRotation = Quaternion.Euler(12*Seated,0,0);
                boots[i].localRotation = Quaternion.Euler(26*Seated,0,0);
            }
        }

        // Blend a braced two-handed stance or a low working pose onto the shared gait.
        public void WorkPose(float weight, float time, bool kneel)
        {
            float reach = Mathf.Sin(time * 4);
            hips.localPosition += Vector3.down * ((kneel ? .43f : .09f) * weight);
            void Blend(Transform joint, float angle, float roll = 0) =>
                joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(angle,0,roll), weight);
            Blend(chest, kneel ? 26 + 5 * reach : 12);
            Blend(head, kneel ? 12 : -9);
            for (int i = 0; i < 2; i++)
            {
                float side = i * 2 - 1;
                Blend(thighs[i], kneel ? (i == 0 ? -88 : -8) : -27, 9 * side);
                Blend(calves[i], kneel ? (i == 0 ? 88 : 100) : 54);
                Blend(boots[i], kneel ? (i == 0 ? 0 : -54) : -27);
                Blend(arms[i], kneel ? -46 + side * reach * 12 : -66 + reach * 3, -side * 12);
                Blend(forearms[i], kneel ? -35 : -41, -side * 8);
            }
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
