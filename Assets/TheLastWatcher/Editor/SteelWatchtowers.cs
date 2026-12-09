using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class SteelWatchtowers
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const float Left = -3.25f;
        private const float Right = 3.2f;
        private const float UpperLane = -6f;
        private const float HalfStair = .78f;
        private const float Edge = 6.45f;
        private const float BackEdge = -8.3f;

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LWAssets.Begin();
            var steel = LWAssets.Mat("Watchtower_Steel", new Color(.25f, .29f, .31f), .29f, .20f);
            var trim = LWAssets.Mat("Watchtower_Graphite", new Color(.17f, .21f, .23f), .32f, .22f);
            var deck = LWAssets.Mat("Watchtower_Deck", new Color(.34f, .37f, .38f), .24f, .15f);
            var footing = LWAssets.Mat("Watchtower_Concrete", new Color(.44f, .43f, .40f), .14f);
            var cladding = LWAssets.Mat("Watchtower_Cladding", new Color(.37f, .42f, .46f), .25f, .12f);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var unitCube = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            foreach (var pair in new[] { ("Prototype-Tower-Room", "Tower approach"), ("South watchtower", "South tower stairs") })
            {
                var room = GameObject.Find(pair.Item1).transform;
                var approach = GameObject.Find(pair.Item2).transform;
                var rise = room.position.y - approach.position.y;
                var roof = room.Find("Tower roof and fixtures");
                var roofBounds = roof.GetComponentsInChildren<MeshRenderer>().Select(renderer => renderer.bounds).ToArray();
                var roofHeight = roofBounds.Max(bounds => bounds.max.y) - room.position.y;
                var formerRoofWidth = (roofBounds.Max(bounds => bounds.max.x) - roofBounds.Min(bounds => bounds.min.x)) * .5f;
                var formerRoofDepth = (roofBounds.Max(bounds => bounds.max.z) - roofBounds.Min(bounds => bounds.min.z)) * .5f;
                if (Mathf.Abs(rise - 14.4f) > .02f || room.Find("Steel exterior"))
                    throw new InvalidOperationException("Expected an unmodified 14.4 m tower.");
                var meshes = new Exterior(approach, unitCube);
                var legs = approach.Cast<Transform>().Where(part => part.name == "Tower leg").ToArray();
                if (legs.Length != 4) throw new InvalidOperationException("Expected four tower legs.");
                foreach (var child in approach.Cast<Transform>().Where(part => part.name != "Tower leg" && part.name != "Access lighting").ToArray())
                    Object.DestroyImmediate(child.gameObject);
                foreach (var leg in legs)
                {
                    leg.GetComponent<MeshRenderer>().enabled = false;
                    meshes.Add(leg.localPosition, leg.localScale, trim, leg.localRotation);
                }
                var lighting = approach.Find("Access lighting");
                if (lighting)
                {
                    lighting.Find("Lower landing post").position = approach.TransformPoint(new Vector3(4.4f, -1.55f, -.92f));
                    lighting.Find("Lower landing lens").position = approach.TransformPoint(new Vector3(4.4f, .90f, -.98f));
                    lighting.Find("Path pool").position = approach.TransformPoint(new Vector3(4.4f, .79f, -1.05f));
                }
                AddFrame(meshes, rise, terrain, steel, footing);
                AddStairs(meshes, rise, deck, steel, trim);
                AddBalcony(meshes, rise, steel, deck, trim);
                meshes.Bake(room.name == "Prototype-Tower-Room" ? "North" : "South");

                foreach (var child in roof.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                var facade = new Exterior(room, unitCube);
                AddCabin(facade, roofHeight, formerRoofWidth, formerRoofDepth, cladding, trim, steel);
                facade.Bake(room.name == "Prototype-Tower-Room" ? "NorthCabin" : "SouthCabin");
                Debug.Log($"Steel tower {room.name}: original deck rise {rise:F3} m; original maximum height {rise + roofHeight:F3} m.");
            }

            terrain.treeDistance = 420f;
            terrain.treeBillboardDistance = 78f;
            terrain.treeMaximumFullLODCount = 52;
            terrain.heightmapPixelError = 8f;
            var pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(
                "Assets/Settings/UniversalRP.asset");
            pipeline.renderScale = .88f;
            EditorUtility.SetDirty(pipeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save steel towers.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
        }

        private static void AddFrame(Exterior mesh, float rise, Terrain terrain, Material steel, Material footing)
        {
            var corners = new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) };
            Vector3 Point(int corner, float y)
            {
                var span = Mathf.Lerp(5.08f, 4.5f, y / rise);
                return new Vector3(corners[corner].x * span, y, corners[corner].y * span);
            }
            for (var corner = 0; corner < corners.Length; corner++)
            {
                var basePoint = Point(corner, 0);
                var world = mesh.Root.TransformPoint(basePoint);
                basePoint.y = terrain.SampleHeight(world) + terrain.GetPosition().y - mesh.Root.position.y;
                mesh.Add(basePoint + Vector3.up * .035f, new Vector3(.62f, .26f, .62f), footing);
                var next = (corner + 1) % corners.Length;
                for (var bay = 0; bay < 4; bay++)
                {
                    var low = .28f + bay * (rise - .64f) / 4f;
                    var high = .28f + (bay + 1) * (rise - .64f) / 4f;
                    if (corner == 2 && bay == 0) continue;
                    mesh.Beam(Point(corner, low), Point(next, low), .16f, .20f, steel);
                    // Leave the access opening through the rear upper bay.
                    if (corner == 3 && bay >= 2) continue;
                    mesh.Beam(Point(corner, low), Point(next, high), .13f, .13f, steel);
                    mesh.Beam(Point(next, low), Point(corner, high), .13f, .13f, steel);
                }
                mesh.Beam(Point(corner, rise - .36f), Point(next, rise - .36f), .19f, .23f, steel);
            }
        }

        private static void AddStairs(Exterior mesh, float rise, Material deck, Material steel, Material trim)
        {
            var lanes = new[] { -1.85f, -3.8f, -1.85f, UpperLane };
            var routes = Child("Stair route", mesh.Root);
            for (var i = 0; i < lanes.Length; i++)
            {
                var a = new Vector3(i % 2 == 0 ? Right : Left, rise * i / 4f, lanes[i]);
                var b = new Vector3(i % 2 == 0 ? Left : Right, rise * (i + 1) / 4f, lanes[i]);
                Waypoint(routes, a);
                Waypoint(routes, b);
                const int steps = 19;
                for (var step = 0; step < steps; step++)
                {
                    var p = Vector3.Lerp(a, b, (step + .5f) / steps);
                    mesh.Add(p - Vector3.up * .052f, new Vector3(Mathf.Abs(b.x - a.x) / steps + .014f, .104f, HalfStair * 2f), deck);
                    mesh.Add(p + Vector3.right * (Mathf.Sign(b.x - a.x) * .14f) - Vector3.up * .008f,
                        new Vector3(.036f, .024f, HalfStair * 2f), trim);
                }
                mesh.Beam(a, b, HalfStair * 2f, .16f, null, $"Flight {i + 1}", below: true);
                foreach (var side in new[] { -1f, 1f })
                {
                    var offset = Vector3.forward * (side * HalfStair);
                    mesh.Beam(a + offset - Vector3.up * .19f, b + offset - Vector3.up * .19f, .115f, .24f, trim);
                    mesh.Rail(a + offset, (i == 3 ? Vector3.Lerp(b, a, .072f) : b) + offset, steel, true);
                }
                if (i == 3) continue;
                var sideX = i % 2 == 0 ? -1f : 1f;
                var turnX = b.x + sideX * .68f;
                var next = lanes[i + 1];
                var min = Mathf.Min(b.z, next) - HalfStair;
                var max = Mathf.Max(b.z, next) + HalfStair;
                mesh.Platform($"Turning landing {i + 1}", turnX, b.y, min, max, 1.40f, deck);
                Waypoint(routes, new Vector3(turnX, b.y, b.z));
                Waypoint(routes, new Vector3(turnX, b.y, next));
                var outer = turnX + sideX * .70f;
                mesh.Rail(new Vector3(outer, b.y, min), new Vector3(outer, b.y, max), steel, true);
                mesh.Rail(new Vector3(b.x, b.y, min), new Vector3(outer, b.y, min), steel, true);
                mesh.Rail(new Vector3(b.x, b.y, max), new Vector3(outer, b.y, max), steel, true);
                mesh.Rail(new Vector3(b.x, b.y, min + 2f * HalfStair),
                    new Vector3(b.x, b.y, max - 2f * HalfStair), steel, true);
            }
            mesh.Platform("Lower landing", Right + .66f, 0f, lanes[0] - HalfStair, lanes[0] + HalfStair, 1.32f, deck);
        }

        private static void AddBalcony(Exterior mesh, float y, Material steel, Material deck, Material trim)
        {
            const float cabin = 5.0f;
            void Platform(string name, float left, float right, float back, float front) =>
                mesh.Platform(name, (left + right) / 2f, y, back, front, right - left, deck);
            Platform("Front balcony", -Edge, Edge, cabin, Edge);
            Platform("West balcony", -Edge, -cabin, BackEdge, cabin);
            Platform("East balcony", cabin, Edge, BackEdge, cabin);
            Platform("Rear balcony", -cabin, cabin, BackEdge, UpperLane - HalfStair);
            Platform("Upper landing", Right, cabin, UpperLane - HalfStair, -cabin);
            Platform("Door threshold", Right - .70f, Right, -5.22f, -cabin);
            Platform("Rear west landing", -cabin, Left - .8f, UpperLane - HalfStair, -cabin);
            void Rail(float ax, float az, float bx, float bz) =>
                mesh.Rail(new Vector3(ax, y, az), new Vector3(bx, y, bz), steel, true);
            Rail(-Edge, Edge, Edge, Edge);
            Rail(-Edge, BackEdge, -Edge, Edge);
            Rail(Edge, BackEdge, Edge, Edge);
            Rail(-Edge, BackEdge, Edge, BackEdge);
            Rail(Left - .8f, UpperLane - HalfStair, Right - .6f, UpperLane - HalfStair);
            Rail(Left - .8f, UpperLane - HalfStair, Left - .8f, -cabin);
            Rail(Left - .8f, -cabin, Right - .6f, -cabin);
            foreach (var size in new[] { new Vector3(2 * Edge, .29f, .16f), new Vector3(.16f, .29f, Edge - BackEdge) })
            {
                var transverse = size.x > size.z;
                foreach (var side in new[] { -1f, 1f })
                    mesh.Add(transverse ? new Vector3(0, y - .14f, side == -1 ? BackEdge : Edge) :
                        new Vector3(side * Edge, y - .14f, (Edge + BackEdge) / 2f), size, trim);
            }
        }

        private static void AddCabin(Exterior mesh, float top, float width, float depth, Material cladding, Material trim, Material steel)
        {
            // Dark framing over the existing facade keeps the interior and the original windows intact.
            for (var face = 0; face < 4; face++)
            {
                var rotation = Quaternion.Euler(0, 90f * face, 0);
                void Panel(float x, float y, float w, float h, Material material, float z = 5.14f) =>
                    mesh.Add(rotation * new Vector3(x, y, z), new Vector3(w, h, .075f), material, rotation);
                bool rear = face == 2;
                Panel(rear ? 1.34f : 0, .40f, rear ? 7.30f : 9.98f, .76f, cladding);
                if (rear) Panel(-4.45f, .40f, 1.04f, .76f, cladding);
                Panel(0, 3.67f, 9.98f, .58f, cladding);
                foreach (var x in new[] { -4.92f, -2.20f, 0f, 2.20f, 4.92f })
                    Panel(x, 2.05f, x == 0 ? .10f : .16f, 2.52f, trim);
                foreach (var x in new[] { -3.57f, 3.57f })
                {
                    if (rear && x < 0) continue;
                    Panel(x, 2.05f, 2.56f, 2.34f, steel);
                    Panel(x, 3.22f, 2.56f, .09f, trim, 5.19f);
                    Panel(x, .88f, 2.56f, .09f, trim, 5.19f);
                }
                if (rear)
                {
                    Panel(-2.44f, 1.13f, .10f, 2.26f, trim);
                    Panel(-3.99f, 1.13f, .10f, 2.26f, trim);
                    Panel(-3.21f, 2.24f, 1.66f, .12f, trim);
                }
            }
            const float eave = 4.03f;
            var roofCorners = new[] { new Vector3(-width, eave, -depth), new Vector3(-width, eave, depth),
                new Vector3(width, eave, depth), new Vector3(width, eave, -depth) };
            var ridge = new[] { new Vector3(0, top, -1.10f), new Vector3(0, top, 1.10f) };
            mesh.Face(roofCorners[0], roofCorners[1], ridge[1], ridge[0], steel);
            mesh.Face(roofCorners[2], roofCorners[3], ridge[0], ridge[1], steel);
            mesh.Face(roofCorners[1], roofCorners[2], ridge[1], ridge[1], steel);
            mesh.Face(roofCorners[3], roofCorners[0], ridge[0], ridge[0], steel);
            for (var i = 0; i < 4; i++)
            {
                Vector3 Inset(Vector3 corner) => corner -
                    new Vector3(Mathf.Sign(corner.x) * .075f, .085f, Mathf.Sign(corner.z) * .075f);
                mesh.Beam(Inset(roofCorners[i]), Inset(roofCorners[(i + 1) % 4]), .15f, .17f, trim);
            }
            // The mast tips stay under the original ridge height.
            foreach (var (x, z, aerial) in new[] { (-2.2f, 1.3f, false), (1.9f, -1.6f, true), (3.2f, 1.75f, false) })
            {
                var start = new Vector3(x, Mathf.Lerp(top, eave, Mathf.Abs(x) / width) - .08f, z);
                var end = new Vector3(x, top - .045f, z);
                mesh.Beam(start, end, .045f, .045f, trim);
                if (!aerial) continue;
                mesh.Beam(end - Vector3.up * .15f - Vector3.right * .28f,
                    end - Vector3.up * .15f + Vector3.right * .28f, .035f, .035f, trim);
                foreach (var direction in new[] { -1f, 1f })
                    mesh.Beam(end + Vector3.right * (.28f * direction) - Vector3.up * .29f,
                        end + Vector3.right * (.28f * direction), .035f, .035f, trim);
            }
        }

        private static void Waypoint(Transform parent, Vector3 position)
        {
            var point = new GameObject($"Waypoint {parent.childCount + 1}").transform;
            point.SetParent(parent, false);
            point.localPosition = position;
        }

        private static Transform Child(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private sealed class Exterior
        {
            public Transform Root { get; }
            private readonly Mesh cube;
            private readonly Dictionary<Material, List<CombineInstance>> parts = new();
            private readonly List<Mesh> temporaryMeshes = new();

            public Exterior(Transform root, Mesh unitCube) { Root = root; cube = unitCube; }

            public void Add(Vector3 center, Vector3 size, Material material, Quaternion rotation = default, string collider = null)
            {
                if (rotation == default) rotation = Quaternion.identity;
                if (material) Queue(material, cube, Matrix4x4.TRS(center, rotation, size));
                if (collider == null) return;
                var part = new GameObject(collider, typeof(BoxCollider));
                part.transform.SetParent(Root, false);
                part.transform.SetLocalPositionAndRotation(center, rotation);
                part.GetComponent<BoxCollider>().size = size;
            }

            public void Beam(Vector3 a, Vector3 b, float width, float height, Material material,
                string collider = null, bool below = false)
            {
                if ((b - a).sqrMagnitude < .001f) return;
                var rotation = Quaternion.LookRotation(b - a, Vector3.up);
                var center = (a + b) * .5f;
                if (below) center -= rotation * Vector3.up * (height * .5f);
                Add(center, new Vector3(width, height, Vector3.Distance(a, b)), material, rotation, collider);
            }

            public void Platform(string name, float x, float y, float back, float front, float width, Material material) =>
                Add(new Vector3(x, y - .11f, (front + back) * .5f), new Vector3(width, .22f, front - back), material, collider: name);

            public void Rail(Vector3 a, Vector3 b, Material material, bool solid)
            {
                foreach (var level in new[] { .18f, .60f, 1.05f })
                    Beam(a + Vector3.up * level, b + Vector3.up * level, .065f, .065f, material);
                var segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.55f));
                for (var i = 0; i <= segments; i++)
                    Add(Vector3.Lerp(a, b, i / (float)segments) + Vector3.up * .53f,
                        new Vector3(.074f, 1.08f, .074f), material);
                if (!solid || (b - a).sqrMagnitude < .001f) return;
                var direction = b - a;
                var rotation = Quaternion.LookRotation(direction, Vector3.up);
                Add((a + b) / 2f + Vector3.up * .54f, new Vector3(.065f, 1.18f, direction.magnitude),
                    null, rotation, "Guardrail collision");
            }

            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material material)
            {
                var face = new Mesh { vertices = new[] { a, b, c, d }, triangles = c == d ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 0, 2, 3 } };
                face.RecalculateNormals();
                temporaryMeshes.Add(face);
                Queue(material, face, Matrix4x4.identity);
            }

            private void Queue(Material material, Mesh geometry, Matrix4x4 matrix)
            {
                if (!parts.TryGetValue(material, out var group)) parts[material] = group = new List<CombineInstance>();
                group.Add(new CombineInstance { mesh = geometry, transform = matrix });
            }

            public void Bake(string suffix)
            {
                var group = Child("Steel exterior", Root);
                foreach (var (material, components) in parts)
                {
                    var mesh = LWAssets.MeshAsset("SteelWatchtower_" + suffix + "_" + material.name);
                    mesh.Clear();
                    mesh.CombineMeshes(components.ToArray());
                    EditorUtility.SetDirty(mesh);
                    var part = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(group, false);
                    part.GetComponent<MeshFilter>().sharedMesh = mesh;
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                    part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                foreach (var mesh in temporaryMeshes) Object.DestroyImmediate(mesh);
            }
        }
    }
}
