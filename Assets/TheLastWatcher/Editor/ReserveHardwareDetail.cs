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
    public static partial class ReserveHardwareDetail
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string PolyHaven = "Assets/Downloaded/Poly Haven Reserve Materials/";
        private const string FixtureGroup = "Tower corner floodlights";

        [MenuItem("The Last Watch/Upgrade tower equipment and roadside buildings")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LWAssets.Begin();
            var towers = new[] { Find("Prototype-Tower-Room"), Find("South watchtower") };
            BuildTowerHardware(towers);
            AuditSurveillance(towers, Object.FindAnyObjectByType<Terrain>());
            RefineRoadside();
            foreach (var tower in towers) ClearWindowPanes(tower);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the reserve scene.");
            AssetDatabase.SaveAssets();
        }

        private static void BuildTowerHardware(Transform[] towers)
        {
            var housing = PaintedMetal("Hardware_Gunmetal", new Color(.44f, .48f, .47f), .34f, .34f);
            var steel = PaintedMetal("Hardware_Galvanized", new Color(.61f, .63f, .61f), .47f, .68f);
            var rubber = LWAssets.Mat("Hardware_Rubber", new Color(.041f, .048f, .045f), .26f);
            var optics = LWAssets.Mat("Hardware_OpticalGlass", new Color(.035f, .083f, .102f), .94f, .49f);
            var ceramic = LWAssets.Mat("Hardware_Reflector", new Color(.66f, .67f, .58f), .66f, .39f);
            var glow = LWAssets.Emissive("Hardware_FloodlightOn", new Color(1f, .88f, .69f), 3.2f);
            var binocularMesh = BuildBinocularMesh();
            var (mountMesh, lampMesh, glowMesh) = BuildLampMeshes();
            foreach (var tower in towers)
            {
                var binoculars = tower.GetComponentInChildren<TowerBinocularMount>(true).transform;
                foreach (var renderer in binoculars.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
                InstallMesh(binoculars, "Cast binocular housing and optics", binocularMesh, housing, steel, rubber, optics);

                Recreate(tower, FixtureGroup, out var fixtures);
                var locations = new[] { new Vector2(-6.45f, 6.45f), new Vector2(6.45f, 6.45f),
                    new Vector2(6.45f, -8.3f), new Vector2(-6.45f, -8.3f) };
                var ordered = locations.OrderBy(corner =>
                {
                    var direction = tower.TransformDirection(new Vector3(Mathf.Sign(corner.x), 0, Mathf.Sign(corner.y)));
                    return direction.z > 0 ? (direction.x < 0 ? 0 : 1) : (direction.x > 0 ? 2 : 3);
                }).ToArray();
                var mountNames = new[] { "North-west", "North-east", "South-east", "South-west" };
                if (!tower.TryGetComponent<TowerSpotlights>(out var controller))
                    controller = tower.gameObject.AddComponent<TowerSpotlights>();
                var serialized = new SerializedObject(controller);
                var lamps = serialized.FindProperty("lamps");
                var lenses = serialized.FindProperty("illuminatedLenses");
                lamps.arraySize = lenses.arraySize = 4;

                for (int i = 0; i < ordered.Length; i++)
                {
                    var corner = ordered[i];
                    var direction = new Vector3(Mathf.Sign(corner.x), 0, Mathf.Sign(corner.y)).normalized;
                    var mount = AddNode(fixtures, mountNames[i], new Vector3(corner.x, 1.0825f, corner.y));
                    mount.localRotation = Quaternion.LookRotation(direction);
                    InstallMesh(mount, "Rail clamp and trunnion", mountMesh, housing, steel, rubber);
                    var head = AddNode(mount, "Floodlight assembly", new Vector3(0, .31f, .04f));
                    head.localRotation = Quaternion.Euler(27f, 0, 0);
                    InstallMesh(head, "Shaded housing and reflector", lampMesh, housing, steel, rubber, ceramic);
                    var illuminated = InstallMesh(head, "Illuminated diffuser", glowMesh, glow);
                    illuminated.gameObject.SetActive(false);
                    var light = AddNode(head, "Corner light", new Vector3(0, 0, .43f)).gameObject.AddComponent<Light>();
                    light.type = LightType.Spot;
                    light.range = 75f;
                    light.spotAngle = 66f;
                    light.innerSpotAngle = 38f;
                    light.intensity = 380f;
                    light.color = new Color(1f, .9f, .77f);
                    light.shadows = LightShadows.None;
                    light.renderMode = LightRenderMode.ForcePixel;
                    light.enabled = false;
                    lamps.GetArrayElementAtIndex(i).objectReferenceValue = light;
                    lenses.GetArrayElementAtIndex(i).objectReferenceValue = illuminated.gameObject;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Mesh BuildBinocularMesh()
        {
            var model = new MeshBuilder(4);
            Box(model, 1, new Vector3(0, .021f, 0), new Vector3(.324f, .047f, .255f), bevel: .021f);
            Box(model, 0, new Vector3(0, -.027f, 0), new Vector3(.20f, .106f, .104f));
            Lathe(model, 1, new Vector3(0, .045f, 0), Vector3.up, 20,
                (0, .12f), (.013f, .12f), (.023f, .093f), (.109f, .096f), (.125f, .065f));
            Box(model, 1, new Vector3(0, .17f, .03f), new Vector3(.50f, .067f, .115f), bevel: .025f);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * .242f;
                Beam(model, 1, new Vector3(x - side * .05f, .171f, .03f), new Vector3(x, .22f, .03f), .061f, .11f);
                Beam(model, 1, new Vector3(x, .202f, .03f), new Vector3(x + side * .02f, .367f, .035f), .059f, .11f);
                Lathe(model, 0, new Vector3(x, .375f, .04f), Vector3.right * side, 16,
                    (0, .063f), (.049f, .063f), (.061f, .049f), (.065f, 0));
                foreach (var z in new[] { -.081f, .081f })
                    Bolt(model, 1, new Vector3(.117f * side, .044f, z), Vector3.up, .019f);
                var sensorX = side * .105f;
                Lathe(model, 1, new Vector3(sensorX, .401f, -.221f), Vector3.back, 24,
                    (0, .062f), (.028f, .066f), (.036f, .061f), (.036f, .047f), (.021f, .045f));
                Lathe(model, 2, new Vector3(sensorX, .401f, -.25f), Vector3.back, 24,
                    (0, .057f), (.012f, .065f), (.022f, .06f), (.022f, .048f), (.011f, .047f));
                Lathe(model, 3, new Vector3(sensorX, .401f, -.245f), Vector3.back, 24,
                    (0, .048f), (.005f, .036f), (.009f, 0));
                Lathe(model, 2, new Vector3(sensorX, .399f, .263f), Vector3.forward, 24,
                    (0, .085f), (.030f, .084f), (.04f, .076f), (.04f, .065f), (.02f, .063f));
                Lathe(model, 3, new Vector3(sensorX, .399f, .282f), Vector3.forward, 24,
                    (0, .064f), (.007f, .052f), (.012f, 0));
            }
            Box(model, 0, new Vector3(0, .387f, .014f), new Vector3(.487f, .264f, .495f), bevel: .082f);
            Box(model, 1, new Vector3(0, .386f, -.104f), new Vector3(.490f, .267f, .022f), bevel: .01f);
            return SaveMesh(model, "ReserveHardware_Binocular");
        }

        private static (Mesh Mount, Mesh Lamp, Mesh Diffuser) BuildLampMeshes()
        {
            var mount = new MeshBuilder(3);
            Box(mount, 1, new Vector3(0, .023f, 0), new Vector3(.33f, .05f, .287f), bevel: .02f);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(mount, 0, new Vector3(side * .118f, -.047f, 0), new Vector3(.057f, .18f, .17f));
                Beam(mount, 1, new Vector3(side * .09f, .09f, .04f), new Vector3(side * .229f, .148f, .04f), .049f, .08f);
                Beam(mount, 1, new Vector3(side * .228f, .126f, .04f), new Vector3(side * .237f, .31f, .04f), .048f, .075f);
                Bolt(mount, 0, new Vector3(side * .256f, .31f, .04f), side * Vector3.right, .037f);
                Bolt(mount, 0, new Vector3(side * .117f, .051f, .082f), Vector3.up, .018f);
            }
            Lathe(mount, 0, new Vector3(0, .048f, .04f), Vector3.up, 16,
                (0, .092f), (.054f, .092f), (.065f, .073f), (.065f, 0));
            Cable(mount, 2, .013f, new Vector3(-.13f, .29f, -.265f), new Vector3(-.19f, .14f, -.269f),
                new Vector3(-.184f, .015f, -.223f), new Vector3(-.152f, -.044f, -.115f),
                new Vector3(-.136f, -.23f, -.093f));

            var body = new MeshBuilder(4);
            Lathe(body, 0, Vector3.zero, Vector3.forward, 32, (-.271f, 0), (-.269f, .145f),
                (-.235f, .195f), (.132f, .204f), (.175f, .181f));
            Lathe(body, 1, Vector3.zero, Vector3.forward, 32, (.13f, .208f), (.22f, .208f),
                (.25f, .196f), (.25f, .177f), (.19f, .173f));
            Lathe(body, 3, Vector3.zero, Vector3.forward, 32, (.18f, .176f), (.195f, .136f), (.199f, 0));
            for (int i = 0; i < 5; i++)
                Lathe(body, 0, Vector3.zero, Vector3.forward, 32, (-.22f + .035f * i, .199f),
                    (-.213f + .035f * i, .218f), (-.202f + .035f * i, .218f), (-.197f + .035f * i, .199f));
            Box(body, 0, new Vector3(0, .179f, .226f), new Vector3(.398f, .071f, .37f), bevel: .027f);
            var diffuser = new MeshBuilder(1);
            Lathe(diffuser, 0, Vector3.zero, Vector3.forward, 32, (.201f, .175f), (.213f, .145f), (.217f, 0));
            return (SaveMesh(mount, "ReserveHardware_FloodlightMount"),
                SaveMesh(body, "ReserveHardware_Floodlight"), SaveMesh(diffuser, "ReserveHardware_FloodlightDiffuser"));
        }

        private static Material PaintedMetal(string name, Color tint, float smoothness, float metal)
        {
            var material = LWAssets.Mat(name, tint, smoothness, metal);
            ApplySurface(material, PolyHaven + "painted_metal_shutter/Diffuse.jpg",
                PolyHaven + "painted_metal_shutter/nor_gl.jpg", .27f);
            return material;
        }

        private static void ApplySurface(Material material, string albedo, string normal, float strength)
        {
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            material.SetFloat("_BumpScale", strength);
            material.EnableKeyword("_NORMALMAP");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        private static Transform Find(string name) => GameObject.Find(name).transform;

        private static Transform AddNode(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        private static void Recreate(Transform parent, string name, out Transform node)
        {
            var existing = parent.Find(name);
            if (existing) Object.DestroyImmediate(existing.gameObject);
            node = AddNode(parent, name);
        }

        private static MeshRenderer InstallMesh(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            var existing = parent.Find(name);
            var part = existing ? existing : AddNode(parent, name);
            if (!part.TryGetComponent<MeshFilter>(out var filter)) filter = part.gameObject.AddComponent<MeshFilter>();
            if (!part.TryGetComponent<MeshRenderer>(out var renderer)) renderer = part.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            renderer.sharedMaterials = materials;
            renderer.enabled = true;
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return renderer;
        }

        private static Mesh SaveMesh(MeshBuilder model, string name)
        {
            var mesh = model.Fill(LWAssets.MeshAsset(name));
            mesh.RecalculateTangents();
            return mesh;
        }

        private static void Bolt(MeshBuilder mesh, int material, Vector3 center, Vector3 axis, float radius)
        {
            Lathe(mesh, material, center, axis, 6, (0, radius), (radius * .57f, radius),
                (radius * .73f, radius * .82f), (radius * .73f, 0));
        }

        private static void Cable(MeshBuilder mesh, int material, float radius, params Vector3[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var axis = points[i] - points[i - 1];
                Lathe(mesh, material, points[i - 1], axis.normalized, 8, (0, radius), (axis.magnitude + .003f, radius));
            }
        }

        private static void Lathe(MeshBuilder mesh, int material, Vector3 center, Vector3 axis, int sections,
            params (float Z, float Radius)[] profile)
        {
            var rotation = Quaternion.LookRotation(axis, Mathf.Abs(axis.y) > .99f ? Vector3.forward : Vector3.up);
            for (int ring = 1; ring < profile.Length; ring++)
            {
                var a = profile[ring - 1];
                var b = profile[ring];
                var front = b.Radius < a.Radius && b.Z >= a.Z ? Vector3.forward : -Vector3.forward;
                for (int side = 0; side < sections; side++)
                {
                    var u = side / (float)sections;
                    var v = (side + 1f) / sections;
                    var first = new Vector3(Mathf.Cos(u * Mathf.PI * 2), Mathf.Sin(u * Mathf.PI * 2), 0);
                    var second = new Vector3(Mathf.Cos(v * Mathf.PI * 2), Mathf.Sin(v * Mathf.PI * 2), 0);
                    var n = Mathf.Abs(a.Z - b.Z) < .0001f ? front : first + second;
                    var p = center + rotation * (a.Radius * first + Vector3.forward * a.Z);
                    var q = center + rotation * (a.Radius * second + Vector3.forward * a.Z);
                    var r = center + rotation * (b.Radius * second + Vector3.forward * b.Z);
                    var s = center + rotation * (b.Radius * first + Vector3.forward * b.Z);
                    var length = Mathf.Max(a.Radius, b.Radius) * Mathf.PI * 2f;
                    if (a.Radius > 0) mesh.AddUVTri(material, p, q, r, new Vector2(u * length, a.Z),
                        new Vector2(v * length, a.Z), new Vector2(v * length, b.Z), rotation * n);
                    if (b.Radius > 0) mesh.AddUVTri(material, p, r, s, new Vector2(u * length, a.Z),
                        new Vector2(v * length, b.Z), new Vector2(u * length, b.Z), rotation * n);
                }
            }
        }

        private static void Beam(MeshBuilder mesh, int material, Vector3 a, Vector3 b, float width, float depth)
        {
            var direction = b - a;
            Box(mesh, material, (a + b) / 2, new Vector3(width, depth, direction.magnitude + .02f),
                Quaternion.LookRotation(direction));
        }

        private static void Box(MeshBuilder mesh, int material, Vector3 center, Vector3 size,
            Quaternion rotation = default, float bevel = 0, float uvScale = 1)
        {
            if (rotation == default) rotation = Quaternion.identity;
            var h = size / 2f;
            var radius = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .9f);
            if (radius == 0)
            {
                Face(Vector3.forward, Vector3.right, Vector3.up, h.z, h.x, h.y);
                Face(Vector3.back, Vector3.left, Vector3.up, h.z, h.x, h.y);
                Face(Vector3.right, Vector3.back, Vector3.up, h.x, h.z, h.y);
                Face(Vector3.left, Vector3.forward, Vector3.up, h.x, h.z, h.y);
                Face(Vector3.up, Vector3.right, Vector3.back, h.y, h.x, h.z);
                Face(Vector3.down, Vector3.right, Vector3.forward, h.y, h.x, h.z);
                return;
            }

            Vector3 Rim(int index, bool flat, float z)
            {
                var corner = index / 4;
                var angle = (corner + (index % 4) / 3f) * Mathf.PI * .5f;
                var x = (corner is 0 or 3 ? 1 : -1) * (h.x - radius);
                var y = (corner < 2 ? 1 : -1) * (h.y - radius);
                var width = flat ? radius * .35f : radius;
                return new Vector3(x + width * Mathf.Cos(angle), y + width * Mathf.Sin(angle), z);
            }

            for (int i = 0; i < 16; i++)
            {
                var next = (i + 1) % 16;
                var a = Rim(i, false, h.z - radius);
                var b = Rim(next, false, h.z - radius);
                var c = Rim(next, false, radius - h.z);
                var d = Rim(i, false, radius - h.z);
                var frontA = Rim(i, true, h.z);
                var frontB = Rim(next, true, h.z);
                var backA = Rim(i, true, -h.z);
                var backB = Rim(next, true, -h.z);
                var facing = Vector3.Cross(b - a, d - a).normalized;
                var radial = new Vector3(a.x + b.x, a.y + b.y, 0);
                if (Vector3.Dot(facing, radial) < 0) facing = -facing;
                Patch(a, b, c, d, facing, (b - a).magnitude, size.z);
                Patch(a, b, frontB, frontA, facing + Vector3.forward, (b - a).magnitude, radius);
                Patch(d, c, backB, backA, facing + Vector3.back, (b - a).magnitude, radius);
                Cap(frontA, frontB, h.z);
                Cap(backA, backB, -h.z);
            }

            void Cap(Vector3 a, Vector3 b, float z) => mesh.AddUVTri(material,
                center + rotation * a, center + rotation * b, center + rotation * (Vector3.forward * z),
                new Vector2(a.x, a.y), new Vector2(b.x, b.y), Vector2.zero, rotation * (Vector3.forward * Mathf.Sign(z)));

            void Face(Vector3 n, Vector3 x, Vector3 y, float distance, float halfWidth, float halfHeight)
            {
                var origin = n * distance;
                x *= halfWidth;
                y *= halfHeight;
                Patch(origin - x - y, origin + x - y, origin + x + y, origin - x + y, n, halfWidth * 2, halfHeight * 2);
            }

            void Patch(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float width, float height)
            {
                var length = new Vector2(width, height) * uvScale;
                var offset = new Vector2(center.x + center.z, center.y) * uvScale;
                a = center + rotation * a;
                b = center + rotation * b;
                c = center + rotation * c;
                d = center + rotation * d;
                var endU = offset + new Vector2(length.x, 0);
                var endV = offset + new Vector2(0, length.y);
                mesh.AddUVTri(material, a, b, c, offset, endU, offset + length, rotation * normal);
                mesh.AddUVTri(material, a, c, d, offset, offset + length, endV, rotation * normal);
            }
        }
    }
}
