using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Story 005, pass 2 (workstations): dresses the two tower desks after the references
    /// («Референсы Заповедника/pic-2.jpg» for tower A, «pic1.jpg» for tower B). Implements acceptance criteria 5, 6 and 7 of
    /// production/epics/the-last-watch/story-005-forest-and-workstations.md (design/game-brief.md, "Look and references").
    /// <para>
    /// Tower A (observer, "Prototype-Tower-Room"): wooden desk with two drawer pedestals, two monitors on real stands,
    /// mobile radio with a coiled cord and hand microphone, a paper topographic map, an articulated desk lamp, thermos,
    /// mug, binoculars, shift journal, clipboard with paper and a pen holder. Lamp, thermos and pen holder are procedural;
    /// binoculars and clipboard are Poly Haven models (Assets/Downloaded/Poly Haven Desk Props).
    /// Tower B (coordinator, "South watchtower"): the same desk and two monitors (story 003: two working monitors, not
    /// three), a dense physical sensor console with green/amber/red indicators, a dark night chart, a warmer desk lamp.
    /// </para>
    /// <para>
    /// Preserves the worktop, monitors, cameras and interaction points. Older parts have
    /// their MeshRenderer disabled (colliders stay). Everything new lives under "Watch-Terminal/Workstation dressing",
    /// baked into one mesh per material. Re-running rebuilds that child, so the pass is idempotent.
    /// </para>
    /// Run: Unity -batchmode -projectPath . -executeMethod TheLastWatcher.MapGen.WorkstationDressing.Apply -quit
    /// </summary>
    public static class WorkstationDressing
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Props = "Assets/Downloaded/Poly Haven Desk Props/";
        private const string Wood = "Assets/Downloaded/Poly Haven Reserve Materials/wood_floor_worn/";
        private const string BevelPath = "Assets/Settings/LastWatch/Console-BeveledCase.asset";
        private const string RootName = "Workstation dressing";

        // Worktop surface height in Watch-Terminal space (Worktop centre 1.32 + half of its 0.10 thickness).
        private const float Top = 1.37f;
        private const float DeskDrop = .60f;
        private const float PedestalScale = (Top - DeskDrop - .10f) / (Top - .10f);

        private static Mesh cube, cylinder, sphere, quad, bevel;

        /// <summary>Dresses both tower desks and saves the scene.</summary>
        [MenuItem("The Last Watch/Workstations: dress tower desks (story 005)")]
        public static void Apply()
        {
            AssetDatabase.Refresh();
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LoadPrimitives();
            var palette = new Palette();
            Dress(GameObject.Find("Prototype-Tower-Room").transform, false, palette);
            Dress(GameObject.Find("South watchtower").transform, true, palette);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the workstation pass.");
            AssetDatabase.SaveAssets();
        }

        private static void LoadPrimitives()
        {
            Mesh Take(PrimitiveType type)
            {
                var go = GameObject.CreatePrimitive(type);
                var mesh = go.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(go);
                return mesh;
            }
            cube = Take(PrimitiveType.Cube);
            cylinder = Take(PrimitiveType.Cylinder);
            sphere = Take(PrimitiveType.Sphere);
            quad = Take(PrimitiveType.Quad);
            bevel = AssetDatabase.LoadAssetAtPath<Mesh>(BevelPath) ?? cube;
        }

        // ------------------------------------------------------------------ tower

        private static void Dress(Transform room, bool coordinator, Palette p)
        {
            var terminal = room.Find("Watch-Terminal");
            if (!terminal) throw new InvalidOperationException("Missing Watch-Terminal in " + room.name);
            var equipment = terminal.Find("Night desk equipment");
            if (Mathf.Approximately(terminal.localPosition.y, 0f))
            {
                terminal.localPosition += Vector3.down * DeskDrop;
                foreach (Transform part in terminal)
                    if (part.GetComponent<TheLastWatch.Networking.Bootstrap.TowerInteractionZone>())
                        part.localPosition += Vector3.up * DeskDrop;

                ResizeSupport(terminal.Find("Desk base"));
                if (equipment)
                    foreach (Transform part in equipment)
                        if (part.name is "Drawer cabinet" or "Drawer face" or "Drawer pull" or "Desk trestle")
                            ResizeSupport(part);

                var chair = room.Find("Dispatch furnishings/Dispatch chair");
                if (chair)
                    chair.localScale = new Vector3(chair.localScale.x, chair.localScale.y * .82f, chair.localScale.z);
            }
            var old = terminal.Find(RootName);
            if (old) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(terminal, false);

            // Crude older parts: hide the mesh only, keep any collider and the object itself.
            var hiddenTerminal = new[] { "Radio", "Radio display", "Lamp stem", "Desk lamp" };
            var hiddenEquipment = new[] { "Monitor pedestal", "Pedestal foot", "Radio knob", "Thermos", "Thermos lid",
                "Desk lamp shade", "Shift log", "Written line", "Pencil", "Desk trestle" };
            Hide(terminal, hiddenTerminal);
            if (equipment)
            {
                Hide(equipment, hiddenEquipment);
                foreach (Transform part in equipment)
                    if (part.name == "Display chassis") SetMaterial(part, p.MonitorPlastic);
            }
            var timber = p.DeskTimber;
            if (equipment && equipment.Find("Drawer cabinet"))
                timber = equipment.Find("Drawer cabinet").GetComponent<MeshRenderer>().sharedMaterial;
            SetMaterial(terminal.Find("Worktop"), p.DeskTop);

            var kit = new Kit();
            Desk(kit, p, timber);
            Monitors(kit, p);
            var tag = coordinator ? "B" : "A";
            if (coordinator)
            {
                SensorConsole(kit, p, new Vector3(-1.14f, Top, .06f));
                var jack = Radio(kit, p, new Vector3(-1.12f, Top, -.30f), 4f);
                Microphone(kit, p, jack, new Vector3(-.84f, Top, -.33f), -15f);
                Mug(kit, p, new Vector3(-.62f, Top, -.44f));
                Map(kit, p.NightChart, new Vector3(-.05f, Top + .0008f, -.33f), .62f, .30f, -1.5f);
            }
            else
            {
                var jack = Radio(kit, p, new Vector3(-1.08f, Top, -.16f), 6f);
                Microphone(kit, p, jack, new Vector3(-.86f, Top, -.27f), -20f);
                Mug(kit, p, new Vector3(-.70f, Top, -.42f));
                Map(kit, p.PaperMap, new Vector3(-.12f, Top + .0008f, -.33f), .64f, .30f, 2f);
                Pen(kit, p, new Vector3(-.36f, Top + .0055f, -.23f), 35f);
            }
            Journal(kit, p, new Vector3(.97f, Top, -.33f), -6f);
            Thermos(kit, p, coordinator ? new Vector3(-.80f, Top, .24f) : new Vector3(-1.30f, Top, .20f));
            PenHolder(kit, p, new Vector3(1.06f, Top, .24f));
            var shade = Lamp(kit, p, new Vector3(1.30f, Top, .17f), new Vector3(-.3f, 0f, -1f));
            kit.Bake(root, tag);

            // Flat Poly Haven props only: the thinnest bounds axis is laid vertical (see Model).
            var props = new GameObject("Poly Haven props").transform;
            props.SetParent(root, false);
            Model(props, "binoculars", .19f, new Vector3(.67f, Top, -.40f), 25f, .35f, .2f);
            Model(props, "clipboard", .30f, new Vector3(1.25f, Top, -.31f), -4f, .3f, 0f);

            StationFurniture.FitTerminal(terminal, coordinator);
            var light = terminal.Find("Desk practical light")?.GetComponent<Light>();
            if (light)
            {
                light.transform.localPosition = shade - Vector3.up * .05f;
                light.color = coordinator ? new Color(1f, .68f, .40f) : new Color(1f, .80f, .58f);
                light.range = Mathf.Max(light.range, 2.2f);
                EditorUtility.SetDirty(light);
            }
        }

        private static void Hide(Transform parent, string[] names)
        {
            foreach (Transform child in parent)
                if (names.Contains(child.name))
                    foreach (var renderer in child.GetComponents<MeshRenderer>()) renderer.enabled = false;
        }

        private static void SetMaterial(Transform part, Material material)
        {
            if (!part) return;
            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer) renderer.sharedMaterial = material;
        }

        // ------------------------------------------------------------------ desk, monitors

        private static void ResizeSupport(Transform part)
        {
            if (!part) return;
            var position = part.localPosition;
            position.y = DeskDrop + position.y * PedestalScale;
            part.localPosition = position;
            var scale = part.localScale;
            scale.y *= PedestalScale;
            part.localScale = scale;
        }

        private static void Desk(Kit k, Palette p, Material timber)
        {
            k.Frame = Matrix4x4.identity;
            void Support(Material material, Vector3 center, Vector3 size)
            {
                center.y = DeskDrop + center.y * PedestalScale;
                size.y *= PedestalScale;
                k.Box(material, center, size);
            }

            Support(timber, new Vector3(-1.10f, .66f, .02f), new Vector3(.62f, 1.27f, .68f));
            foreach (var x in new[] { -1.10f, .98f })
            foreach (var y in new[] { .37f, .68f, .99f })
            {
                Support(p.DrawerFront, new Vector3(x, y, -.325f), new Vector3(.58f, .29f, .012f));
                if (x < 0) Support(p.BrushedSteel, new Vector3(x, y, -.341f), new Vector3(.17f, .035f, .025f));
            }
            Support(timber, new Vector3(-.06f, .80f, .33f), new Vector3(1.44f, .86f, .02f));
        }

        private static void Monitors(Kit k, Palette p)
        {
            k.Frame = Matrix4x4.identity;
            foreach (var x in new[] { -.53f, .53f })
            {
                k.Round(p.MonitorPlastic, new Vector3(x, 1.84f, .03f), new Vector3(.66f, .38f, .06f));
                k.Box(p.StandMetal, new Vector3(x, 1.80f, .012f), new Vector3(.12f, .12f, .02f));
                k.Box(p.StandMetal, new Vector3(x, 1.56f, .035f), new Vector3(.07f, .36f, .03f));
                k.Round(p.StandMetal, new Vector3(x, Top + .009f, -.02f), new Vector3(.30f, .018f, .21f));
                k.Box(p.Cable, new Vector3(x + .05f, 1.48f, .07f), new Vector3(.012f, .22f, .012f));
            }
        }

        // ------------------------------------------------------------------ radio

        /// <summary>Mobile VHF transceiver on a mounting bracket. Returns the microphone jack in terminal space.</summary>
        private static Vector3 Radio(Kit k, Palette p, Vector3 position, float yaw)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
            k.Round(p.RadioBody, new Vector3(0, .0395f, 0), new Vector3(.26f, .075f, .22f));
            k.Box(p.RadioFace, new Vector3(0, .0395f, -.111f), new Vector3(.25f, .066f, .006f));
            k.Box(p.RadioFace, new Vector3(-.055f, .052f, -.1142f), new Vector3(.096f, .034f, .001f));
            k.Box(p.AmberLcd, new Vector3(-.055f, .052f, -.1150f), new Vector3(.086f, .025f, .001f));
            var forward = Quaternion.Euler(90, 0, 0);
            k.Cyl(p.Rubber, new Vector3(.085f, .050f, -.120f), .014f, .016f, forward);
            k.Cyl(p.Rubber, new Vector3(.050f, .050f, -.119f), .011f, .014f, forward);
            k.Box(p.PrintWhite, new Vector3(.085f, .061f, -.1285f), new Vector3(.002f, .008f, .001f));
            for (var i = 0; i < 4; i++)
                k.Box(p.Rubber, new Vector3(-.090f + i * .022f, .022f, -.1155f), new Vector3(.014f, .008f, .005f));
            k.Cyl(p.BrushedSteel, new Vector3(.105f, .022f, -.116f), .006f, .006f, forward);
            for (var i = 0; i < 6; i++)
                k.Box(p.RadioFace, new Vector3(-.045f + i * .018f, .0775f, .03f), new Vector3(.010f, .001f, .10f));
            for (var i = 0; i < 9; i++)
                k.Box(p.Heatsink, new Vector3(-.10f + i * .025f, .0395f, .118f), new Vector3(.004f, .066f, .02f));
            foreach (var side in new[] { -1f, 1f })
            {
                k.Box(p.Heatsink, new Vector3(side * .137f, .03f, 0), new Vector3(.006f, .06f, .15f));
                k.Cyl(p.BrushedSteel, new Vector3(side * .143f, .045f, 0), .009f, .012f, Quaternion.Euler(0, 0, 90));
            }
            return k.Frame.MultiplyPoint3x4(new Vector3(.105f, .022f, -.12f));
        }

        private static void Microphone(Kit k, Palette p, Vector3 jack, Vector3 position, float yaw)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
            k.Round(p.RadioBody, new Vector3(0, .016f, 0), new Vector3(.055f, .03f, .09f));
            k.Box(p.RadioFace, new Vector3(0, .0315f, -.015f), new Vector3(.036f, .001f, .04f));
            k.Box(p.Rubber, new Vector3(.028f, .016f, .005f), new Vector3(.004f, .016f, .035f));
            var end = k.Frame.MultiplyPoint3x4(new Vector3(0, .012f, .047f));
            k.Frame = Matrix4x4.identity;
            k.Temporary(CoiledCord(jack, end, .016f), p.Rubber);
        }

        private static Mesh CoiledCord(Vector3 a, Vector3 b, float sag)
        {
            var control = (a + b) * .5f + Vector3.down * sag;
            var length = Vector3.Distance(a, control) + Vector3.Distance(control, b);
            var coils = Mathf.Max(6, Mathf.RoundToInt(length / .009f));
            var steps = coils * 10;
            const int sides = 5;
            const float helix = .006f, wire = .0016f;
            var centers = new Vector3[steps + 1];
            for (var i = 0; i <= steps; i++)
            {
                var t = i / (float)steps;
                var point = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
                var tangent = (2 * (1 - t) * (control - a) + 2 * t * (b - control)).normalized;
                var side = Vector3.Cross(tangent, Vector3.up);
                side = side.sqrMagnitude < 1e-6f ? Vector3.right : side.normalized;
                var lift = Vector3.Cross(side, tangent);
                var angle = t * coils * Mathf.PI * 2f;
                centers[i] = point + (side * Mathf.Cos(angle) + lift * Mathf.Sin(angle)) * helix;
            }
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i <= steps; i++)
            {
                var direction = (centers[Mathf.Min(i + 1, steps)] - centers[Mathf.Max(i - 1, 0)]).normalized;
                var n1 = Vector3.Cross(direction, Vector3.up);
                n1 = n1.sqrMagnitude < 1e-6f ? Vector3.right : n1.normalized;
                var n2 = Vector3.Cross(direction, n1);
                for (var s = 0; s < sides; s++)
                {
                    var angle = s * Mathf.PI * 2f / sides;
                    vertices.Add(centers[i] + (n1 * Mathf.Cos(angle) + n2 * Mathf.Sin(angle)) * wire);
                }
                if (i == 0) continue;
                for (var s = 0; s < sides; s++)
                {
                    var p0 = (i - 1) * sides + s;
                    var p1 = (i - 1) * sides + (s + 1) % sides;
                    triangles.AddRange(new[] { p0, p0 + sides, p1, p1, p0 + sides, p1 + sides });
                }
            }
            var mesh = new Mesh { name = "Coiled cord" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // ------------------------------------------------------------------ paper and small props

        private static void Map(Kit k, Material material, Vector3 center, float width, float depth, float yaw)
        {
            k.Frame = Matrix4x4.identity;
            k.Add(quad, material, center, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0), new Vector3(width, depth, 1f));
        }

        private static void Pen(Kit k, Palette p, Vector3 position, float yaw)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
            var lying = Quaternion.Euler(90, 0, 0);
            k.Cyl(p.PenBlue, Vector3.zero, .0045f, .14f, lying);
            k.Cyl(p.BrushedSteel, new Vector3(0, 0, .072f), .0035f, .006f, lying);
            k.Box(p.BrushedSteel, new Vector3(0, .005f, .045f), new Vector3(.0018f, .001f, .04f));
        }

        private static void Mug(Kit k, Palette p, Vector3 position)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, 30f, 0), Vector3.one);
            k.Cyl(p.Ceramic, new Vector3(0, .0475f, 0), .042f, .095f);
            k.Cyl(p.Coffee, new Vector3(0, .083f, 0), .038f, .002f);
            k.Box(p.Ceramic, new Vector3(.052f, .074f, 0), new Vector3(.024f, .010f, .012f));
            k.Box(p.Ceramic, new Vector3(.052f, .026f, 0), new Vector3(.024f, .010f, .012f));
            k.Box(p.Ceramic, new Vector3(.062f, .050f, 0), new Vector3(.010f, .056f, .012f));
        }

        /// <summary>Spiral-bound shift journal: kraft cover, page block, rings on the left, label with ruled lines.</summary>
        private static void Journal(Kit k, Palette p, Vector3 position, float yaw)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, yaw, 0), Vector3.one);
            k.Box(p.KraftCover, new Vector3(0, .003f, 0), new Vector3(.21f, .006f, .28f));
            k.Box(p.Pages, new Vector3(.003f, .009f, 0), new Vector3(.202f, .006f, .272f));
            k.Box(p.KraftCover, new Vector3(0, .0135f, 0), new Vector3(.21f, .003f, .28f));
            k.Box(p.LabelTape, new Vector3(.01f, .0152f, .04f), new Vector3(.13f, .0006f, .055f));
            for (var i = 0; i < 2; i++)
                k.Box(p.Ink, new Vector3(.01f, .0157f, .05f - i * .018f), new Vector3(.10f, .0004f, .003f));
            for (var i = 0; i < 14; i++)
                k.Cyl(p.BrushedSteel, new Vector3(-.103f, .009f, -.125f + i * .0192f), .0065f, .003f, Quaternion.Euler(0, 0, 90));
        }

        // ------------------------------------------------------------------ tower B sensor console

        /// <summary>
        /// Sloped desktop sensor console (pic1: "Датчики и обнаружение" as a physical panel, not a third monitor):
        /// 7×12 indicator grid with label tapes, toggle row, red segment readout and a red alarm beacon.
        /// </summary>
        private static void SensorConsole(Kit k, Palette p, Vector3 position)
        {
            const float width = .50f, depth = .38f, height = .17f, front = .30f;
            k.Frame = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
            k.Temporary(Wedge(front), p.ConsoleBody, Vector3.zero, new Vector3(width, height, depth));
            k.Box(p.LabelTape, new Vector3(-.17f, front * height * .5f, -depth * .5f - .0006f), new Vector3(.09f, .014f, .001f));
            for (var i = 0; i < 3; i++)
                k.Cyl(p.BrushedSteel, new Vector3(.08f + i * .045f, front * height * .5f, -depth * .5f - .003f), .007f, .006f,
                    Quaternion.Euler(90, 0, 0));

            var rise = height * (1 - front);
            var angle = Mathf.Atan2(rise, depth) * Mathf.Rad2Deg;
            var slopeMid = new Vector3(0, height * (1 + front) * .5f, 0);
            var normal = Quaternion.Euler(-angle, 0, 0) * Vector3.up;
            k.Frame = Matrix4x4.TRS(position + slopeMid + normal * .0015f, Quaternion.Euler(-angle, 0, 0), Vector3.one);
            k.Box(p.ConsoleFace, Vector3.zero, new Vector3(width - .02f, .003f, Mathf.Sqrt(depth * depth + rise * rise) - .02f));

            var random = new System.Random(20521);
            var forcedRed = new HashSet<(int, int)> { (1, 3), (4, 9), (5, 2), (2, 10) };
            for (var row = 0; row < 7; row++)
            {
                var z = -.13f + row * .042f;
                k.Box(p.LabelTape, new Vector3(-.20f, .0018f, z), new Vector3(.075f, .001f, .014f));
                k.Box(p.Ink, new Vector3(-.205f, .0024f, z), new Vector3(.05f, .0004f, .003f));
                for (var column = 0; column < 12; column++)
                {
                    var x = -.13f + column * .026f;
                    var roll = random.NextDouble();
                    var led = forcedRed.Contains((row, column)) ? p.LedRed
                        : roll < .05 ? p.LedRed : roll < .17 ? p.LedAmber : roll < .30 ? p.LedOff : p.LedGreen;
                    k.Box(p.Rubber, new Vector3(x, .0022f, z), new Vector3(.013f, .0014f, .013f));
                    k.Cyl(led, new Vector3(x, .0040f, z), .0045f, .0035f);
                }
            }
            for (var i = 0; i < 6; i++)
            {
                var z = -.14f + i * .05f;
                k.Cyl(p.Chrome, new Vector3(.21f, .003f, z), .006f, .003f);
                k.Cyl(p.Chrome, new Vector3(.21f, .013f, z + .005f), .0022f, .022f, Quaternion.Euler(25, 0, 0));
            }
            k.Box(p.Rubber, new Vector3(0, .0022f, .165f), new Vector3(.13f, .0014f, .038f));
            k.Box(p.RedSegment, new Vector3(0, .0034f, .165f), new Vector3(.12f, .001f, .028f));

            k.Frame = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
            k.Cyl(p.Rubber, new Vector3(-.20f, height + .006f, .16f), .022f, .012f);
            k.Cyl(p.LedRed, new Vector3(-.20f, height + .028f, .16f), .018f, .034f);
            k.Box(p.Cable, new Vector3(0, .02f, depth * .5f + .05f), new Vector3(.06f, .02f, .10f));
        }

        /// <summary>Unit wedge: x and z in -0.5..0.5, y from 0 to <paramref name="front"/> at the front (-z) and 1 at the back.</summary>
        private static Mesh Wedge(float front)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var center = new Vector3(0, .35f, 0);
            Vector3 P(float x, float z, float y) => new Vector3(x, y, z);
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var start = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                var outward = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + c) * .5f - center) > 0;
                triangles.AddRange(outward
                    ? new[] { start, start + 1, start + 2, start, start + 2, start + 3 }
                    : new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
            foreach (var x in new[] { -.5f, .5f })
                Quad(P(x, -.5f, 0), P(x, .5f, 0), P(x, .5f, 1), P(x, -.5f, front));
            Quad(P(-.5f, -.5f, 0), P(-.5f, .5f, 0), P(.5f, .5f, 0), P(.5f, -.5f, 0));
            Quad(P(-.5f, .5f, 0), P(-.5f, .5f, 1), P(.5f, .5f, 1), P(.5f, .5f, 0));
            Quad(P(-.5f, .5f, 1), P(-.5f, -.5f, front), P(.5f, -.5f, front), P(.5f, .5f, 1));
            Quad(P(-.5f, -.5f, front), P(-.5f, -.5f, 0), P(.5f, -.5f, 0), P(.5f, -.5f, front));
            var mesh = new Mesh { name = "Console wedge" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // ------------------------------------------------------------------ Poly Haven models

        private static Mesh PropMesh(string id)
        {
            var path = Props + id + "/" + id + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!importer)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                importer = AssetImporter.GetAtPath(path) as ModelImporter;
            }
            if (!importer) throw new InvalidOperationException("Missing " + path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.bakeAxisConversion = true;
            importer.isReadable = true;
            importer.globalScale = 1f;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (!mesh) throw new InvalidOperationException("No mesh in " + path);
            return mesh;
        }

        private static Material PropMaterial(string id, float smoothness, float metallic)
        {
            var material = LWAssets.Mat("WS_PH_" + id, Color.white, smoothness, metallic);
            Textured(material, Props + id + "/" + id + "_diff_1k.jpg", Props + id + "/" + id + "_nor_gl_1k.jpg", 1f);
            return material;
        }

        /// <summary>
        /// Places a flat Poly Haven prop (binoculars, clipboard). The FBX axis convention after Blender is not trusted:
        /// the mesh's thinnest bounds axis is turned to vertical, then the largest horizontal extent is fitted to
        /// <paramref name="size"/> and the prop is set with its lowest point on <paramref name="basePoint"/>.
        /// </summary>
        private static Transform Model(Transform parent, string id, float size, Vector3 basePoint, float yaw,
            float smoothness, float metallic)
        {
            var mesh = PropMesh(id);
            var bounds = mesh.bounds;
            var extent = bounds.size;
            var upright = extent.z <= extent.x && extent.z <= extent.y ? Quaternion.Euler(-90f, 0, 0)
                : extent.x <= extent.y && extent.x <= extent.z ? Quaternion.Euler(0, 0, 90f) : Quaternion.identity;
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            for (var corner = 0; corner < 8; corner++)
            {
                var point = upright * new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
            var scale = size / Mathf.Max(max.x - min.x, max.z - min.z);
            var rotation = Quaternion.Euler(0, yaw, 0) * upright;
            var anchor = Quaternion.Euler(0, yaw, 0) * (new Vector3((min.x + max.x) * .5f, min.y, (min.z + max.z) * .5f) * scale);
            return Place(parent, id, mesh, PropMaterial(id, smoothness, metallic), basePoint - anchor, rotation, scale);
        }

        private static Transform Place(Transform parent, string name, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, float scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        /// <summary>
        /// Procedural articulated desk lamp (pic-2 / pic1): weighted base, two arm sections with spring rods,
        /// stepped conical shade tilted toward the desk and a warm bulb. Returns the shade centre in terminal space.
        /// </summary>
        private static Vector3 Lamp(Kit k, Palette p, Vector3 basePoint, Vector3 reach)
        {
            k.Frame = Matrix4x4.identity;
            var direction = new Vector3(reach.x, 0, reach.z).normalized;
            var side = Vector3.Cross(Vector3.up, direction).normalized;
            k.Cyl(p.LampMetal, basePoint + Vector3.up * .012f, .075f, .024f);
            k.Cyl(p.LampMetal, basePoint + Vector3.up * .035f, .018f, .03f);
            var shoulder = basePoint + Vector3.up * .05f;
            var elbow = basePoint + Vector3.up * .40f + direction * .10f;
            var head = basePoint + Vector3.up * .50f + direction * .38f;
            k.Beam(p.LampMetal, shoulder, elbow, .016f);
            k.Beam(p.LampMetal, elbow, head, .014f);
            k.Beam(p.BrushedSteel, shoulder + side * .02f + Vector3.up * .05f, elbow + side * .02f - Vector3.up * .03f, .004f);
            k.Beam(p.BrushedSteel, elbow + side * .02f + direction * .03f, head + side * .02f - direction * .04f, .004f);
            foreach (var joint in new[] { shoulder, elbow, head })
                k.Cyl(p.LampMetal, joint, .016f, .05f, Quaternion.FromToRotation(Vector3.up, side));
            var axis = (Vector3.up + direction * .45f).normalized;
            var tilt = Quaternion.FromToRotation(Vector3.up, axis);
            var shade = head + direction * .05f - axis * .06f;
            k.Cyl(p.LampMetal, shade + axis * .045f, .03f, .04f, tilt);
            k.Cyl(p.LampMetal, shade + axis * .01f, .055f, .04f, tilt);
            k.Cyl(p.LampMetal, shade - axis * .03f, .08f, .05f, tilt);
            k.Cyl(p.LampInner, shade - axis * .056f, .074f, .002f, tilt);
            k.Add(sphere, p.LampBulb, shade - axis * .03f, Quaternion.identity, Vector3.one * .05f);
            return shade - axis * .06f;
        }

        /// <summary>Steel vacuum flask: painted body, steel cup-lid, rubber top and a side handle.</summary>
        private static void Thermos(Kit k, Palette p, Vector3 position)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.Euler(0, 35f, 0), Vector3.one);
            k.Cyl(p.ThermosPaint, new Vector3(0, .115f, 0), .045f, .23f);
            k.Cyl(p.BrushedSteel, new Vector3(0, .006f, 0), .046f, .012f);
            k.Cyl(p.BrushedSteel, new Vector3(0, .238f, 0), .040f, .016f);
            k.Cyl(p.BrushedSteel, new Vector3(0, .278f, 0), .047f, .065f);
            k.Cyl(p.Rubber, new Vector3(0, .312f, 0), .043f, .004f);
            k.Box(p.Rubber, new Vector3(.055f, .12f, 0), new Vector3(.012f, .13f, .024f));
            k.Box(p.Rubber, new Vector3(.047f, .19f, 0), new Vector3(.02f, .014f, .024f));
            k.Box(p.Rubber, new Vector3(.047f, .05f, 0), new Vector3(.02f, .014f, .024f));
        }

        /// <summary>Metal mesh pen holder with pencils and pens.</summary>
        private static void PenHolder(Kit k, Palette p, Vector3 position)
        {
            k.Frame = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
            k.Cyl(p.ConsoleBody, new Vector3(0, .05f, 0), .038f, .10f);
            k.Cyl(p.Rubber, new Vector3(0, .099f, 0), .035f, .002f);
            var tilts = new[] { (-8f, 4f, p.Pencil), (6f, -5f, p.Pencil), (3f, 9f, p.PenBlue), (-5f, -8f, p.Ink), (10f, 2f, p.Pencil) };
            for (var i = 0; i < tilts.Length; i++)
            {
                var (x, z, material) = tilts[i];
                var rotation = Quaternion.Euler(x, i * 70f, z);
                var offset = new Vector3(Mathf.Cos(i * 1.3f), 0, Mathf.Sin(i * 1.3f)) * .016f;
                k.Cyl(material, offset + rotation * new Vector3(0, .11f, 0), .0038f, .17f, rotation);
                k.Cyl(p.PrintWhite, offset + rotation * new Vector3(0, .197f, 0), .0036f, .006f, rotation);
            }
        }

        // ------------------------------------------------------------------ materials and textures

        public static void RefreshTimber()
        {
            var top = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheLastWatcher/Generated/Materials/WS_DeskTop.mat");
            PrepareTimber(top);
            AssetDatabase.SaveAssets();
        }

        private static void PrepareTimber(Material top)
        {
            // Poly Haven ARM is linear AO / roughness / metal. URP Lit samples metal in
            // red, AO in green and smoothness in alpha. Share a single packed texture.
            var path = Wood + "arm.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.swizzleA != TextureImporterSwizzle.OneMinusG || importer.sRGBTexture)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.alphaIsTransparency = false;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 2048;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.swizzleR = TextureImporterSwizzle.B;
                importer.swizzleG = TextureImporterSwizzle.R;
                importer.swizzleA = TextureImporterSwizzle.OneMinusG;
                importer.SaveAndReimport();
            }
            Textured(top, Wood + "Diffuse.jpg", Wood + "nor_gl.jpg", .79f, new Vector2(1f, .293f));
            top.SetTextureOffset("_BaseMap", new Vector2(0, .33f));
            var packed = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            top.SetTexture("_MetallicGlossMap", packed);
            top.SetTexture("_OcclusionMap", packed);
            top.EnableKeyword("_METALLICSPECGLOSSMAP");
            top.EnableKeyword("_OCCLUSIONMAP");
            top.SetFloat("_Smoothness", .82f);
            top.SetFloat("_OcclusionStrength", .76f);
            top.SetColor("_BaseColor", new Color(.81f, .68f, .54f));
            EditorUtility.SetDirty(top);
            Debug.Log("Timber material ready: " + packed.format);
        }

        private static void Textured(Material material, string diffusePath, string normalPath, float bump, Vector2? tiling = null)
        {
            var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(diffusePath);
            if (diffuse)
            {
                material.SetTexture("_BaseMap", diffuse);
                material.SetTexture("_MainTex", diffuse);
                if (tiling.HasValue) material.SetTextureScale("_BaseMap", tiling.Value);
            }
            if (normalPath != null && AssetImporter.GetAtPath(normalPath) is TextureImporter importer)
            {
                if (importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
        }

        private static Texture2D Paint(string name, int width, int height, Func<float, float, Color> shade)
        {
            var path = LWAssets.TexDir + "/" + name + ".png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                pixels[y * width + x] = shade((x + .5f) / width, (y + .5f) / height);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static float Frac(float value) => value - Mathf.Floor(value);
        private static float Line(float value, float width) => Mathf.Clamp01(1f - Mathf.Abs(value) / width);

        /// <summary>Folded paper topographic map: forest tint, contours, lakes, red road, dashed trail, blue grid, creases.</summary>
        private static Color PaperMap(float u, float v)
        {
            var paper = new Color(.88f, .85f, .75f);
            if (u < .03f || u > .97f || v < .045f || v > .955f)
                return Line(Mathf.Min(Mathf.Abs(u - .03f), Mathf.Abs(u - .97f), Mathf.Abs(v - .045f), Mathf.Abs(v - .955f)), .0025f) > 0
                    ? new Color(.2f, .2f, .2f) : paper;
            var e = Mathf.PerlinNoise(u * 4.2f + 3f, v * 2.6f + 7f) * .7f + Mathf.PerlinNoise(u * 11f + 1f, v * 7f + 2f) * .3f;
            var color = paper;
            if (Mathf.PerlinNoise(u * 6f + 20f, v * 4f + 9f) > .45f) color = Color.Lerp(paper, new Color(.66f, .74f, .55f), .8f);
            if (e < .28f) color = e > .265f ? new Color(.35f, .50f, .62f) : new Color(.60f, .74f, .80f);
            else
            {
                var band = Frac(e * 14f);
                var index = Mathf.RoundToInt(e * 14f) % 5 == 0;
                if (Mathf.Min(band, 1f - band) < (index ? .07f : .04f)) color = Color.Lerp(color, new Color(.62f, .45f, .30f), .7f);
            }
            var road = v - (.35f + .12f * Mathf.Sin(u * 7.5f) + .04f * Mathf.Sin(u * 19f));
            if (Mathf.Abs(road) < .007f) color = Mathf.Abs(road) < .0045f ? new Color(.80f, .30f, .18f) : new Color(.25f, .18f, .14f);
            var trail = u - (.62f + .08f * Mathf.Sin(v * 9f));
            if (Mathf.Abs(trail) < .0025f && Frac(v * 60f) < .6f) color = new Color(.35f, .25f, .18f);
            if (Frac(u * 8f) < .0035f || Frac(v * 5f) < .0045f) color = Color.Lerp(color, new Color(.35f, .45f, .65f), .5f);
            var crease = 1f - .08f * (Mathf.Exp(-Mathf.Pow((u - 1f / 3f) / .004f, 2)) + Mathf.Exp(-Mathf.Pow((u - 2f / 3f) / .004f, 2)) +
                                      Mathf.Exp(-Mathf.Pow((v - .5f) / .006f, 2)));
            var age = .95f + .07f * Mathf.PerlinNoise(u * 30f, v * 22f);
            return color * crease * age;
        }

        /// <summary>Dark night chart for tower B: dim relief, cyan-edged water, dull roads, 3×3 sectors, one red alert sector.</summary>
        private static Color NightChart(float u, float v)
        {
            var e = Mathf.PerlinNoise(u * 4.2f + 13f, v * 2.6f + 5f) * .7f + Mathf.PerlinNoise(u * 11f + 6f, v * 7f + 8f) * .3f;
            var color = Mathf.PerlinNoise(u * 6f + 4f, v * 4f + 1f) > .45f ? new Color(.05f, .085f, .065f) : new Color(.035f, .05f, .05f);
            if (e < .28f) color = e > .265f ? new Color(.10f, .30f, .35f) : new Color(.04f, .09f, .12f);
            else
            {
                var band = Frac(e * 14f);
                if (Mathf.Min(band, 1f - band) < .04f) color = new Color(.10f, .16f, .13f);
            }
            var road = v - (.42f + .14f * Mathf.Sin(u * 6.5f + 1f));
            if (Mathf.Abs(road) < .004f) color = new Color(.45f, .35f, .22f);
            if (Frac(u * 3f) < .004f || Frac(v * 3f) < .006f) color = new Color(.18f, .26f, .25f);
            // Alert sector: middle row, left-centre cell, outlined in red (pic1 "Сектор B2").
            var inside = u > 1f / 3f && u < 2f / 3f && v > 1f / 3f && v < 2f / 3f;
            var edge = Mathf.Min(Mathf.Abs(u - 1f / 3f), Mathf.Abs(u - 2f / 3f), Mathf.Abs(v - 1f / 3f) * 1.6f, Mathf.Abs(v - 2f / 3f) * 1.6f);
            if (inside && edge < .006f || !inside && edge < .003f && u > .33f && u < .67f && v > .33f && v < .67f)
                color = new Color(.85f, .12f, .08f);
            else if (inside) color += new Color(.05f, .0f, .0f);
            return color;
        }

        private sealed class Palette
        {
            public readonly Material DeskTop, DeskTimber, DrawerFront, BrushedSteel, MonitorPlastic, StandMetal, Cable,
                RadioBody, RadioFace, Heatsink, Rubber, AmberLcd, PrintWhite, PaperMap, NightChart, Ceramic, Coffee,
                KraftCover, Pages, LabelTape, Ink, PenBlue, ConsoleBody, ConsoleFace, LedGreen, LedAmber, LedRed, LedOff,
                RedSegment, Chrome, LampBulb, LampMetal, LampInner, ThermosPaint, Pencil;

            public Palette()
            {
                DeskTop = LWAssets.Mat("WS_DeskTop", new Color(.81f, .68f, .54f), .82f);
                PrepareTimber(DeskTop);
                DeskTimber = LWAssets.Mat("WS_DeskTimber", new Color(.36f, .25f, .17f), .26f);
                DrawerFront = LWAssets.Mat("WS_DrawerFront", new Color(.30f, .21f, .14f), .28f);
                BrushedSteel = LWAssets.Mat("WS_BrushedSteel", new Color(.55f, .56f, .57f), .60f, .85f);
                MonitorPlastic = LWAssets.Mat("WS_MonitorPlastic", new Color(.045f, .047f, .05f), .38f);
                StandMetal = LWAssets.Mat("WS_StandAluminium", new Color(.30f, .31f, .32f), .55f, .80f);
                Cable = LWAssets.Mat("WS_Cable", new Color(.02f, .02f, .02f), .25f);
                RadioBody = LWAssets.Mat("WS_RadioBody", new Color(.075f, .08f, .082f), .32f, .20f);
                RadioFace = LWAssets.Mat("WS_RadioFace", new Color(.035f, .037f, .04f), .40f);
                Heatsink = LWAssets.Mat("WS_Heatsink", new Color(.16f, .17f, .18f), .45f, .70f);
                Rubber = LWAssets.Mat("WS_Rubber", new Color(.025f, .025f, .025f), .20f);
                AmberLcd = LWAssets.Emissive("WS_AmberLcd", new Color(1f, .55f, .12f), 1.8f);
                PrintWhite = LWAssets.Mat("WS_PrintWhite", new Color(.85f, .85f, .82f), .30f);
                PaperMap = LWAssets.Mat("WS_PaperMap", Color.white, .08f);
                PaperMap.SetTexture("_BaseMap", Paint("WS_PaperMap", 1024, 480, WorkstationDressing.PaperMap));
                NightChart = LWAssets.Mat("WS_NightChart", Color.white, .22f);
                NightChart.SetTexture("_BaseMap", Paint("WS_NightChart", 1024, 496, WorkstationDressing.NightChart));
                Ceramic = LWAssets.Mat("WS_Ceramic", new Color(.86f, .84f, .79f), .72f);
                Coffee = LWAssets.Mat("WS_Coffee", new Color(.09f, .05f, .025f), .90f);
                KraftCover = LWAssets.Mat("WS_KraftCover", new Color(.52f, .39f, .25f), .12f);
                Pages = LWAssets.Mat("WS_Pages", new Color(.90f, .88f, .82f), .05f);
                LabelTape = LWAssets.Mat("WS_LabelTape", new Color(.86f, .82f, .70f), .20f);
                Ink = LWAssets.Mat("WS_Ink", new Color(.08f, .09f, .12f), .20f);
                PenBlue = LWAssets.Mat("WS_PenBlue", new Color(.06f, .10f, .22f), .60f);
                ConsoleBody = LWAssets.Mat("WS_ConsoleBody", new Color(.12f, .13f, .13f), .35f, .35f);
                ConsoleFace = LWAssets.Mat("WS_ConsoleFace", new Color(.05f, .055f, .06f), .30f);
                LedGreen = LWAssets.Emissive("WS_LedGreen", new Color(.20f, 1f, .40f), 2.2f);
                LedAmber = LWAssets.Emissive("WS_LedAmber", new Color(1f, .60f, .10f), 2.2f);
                LedRed = LWAssets.Emissive("WS_LedRed", new Color(1f, .07f, .04f), 2.6f);
                LedOff = LWAssets.Mat("WS_LedOff", new Color(.12f, .04f, .03f), .60f);
                RedSegment = LWAssets.Emissive("WS_RedSegment", new Color(1f, .10f, .05f), 1.4f);
                Chrome = LWAssets.Mat("WS_Chrome", new Color(.75f, .76f, .78f), .85f, 1f);
                LampBulb = LWAssets.Emissive("WS_LampBulb", new Color(1f, .86f, .62f), 3f);
                LampMetal = LWAssets.Mat("WS_LampEnamel", new Color(.10f, .12f, .11f), .55f, .55f);
                LampInner = LWAssets.Emissive("WS_LampReflector", new Color(1f, .82f, .58f), .8f);
                ThermosPaint = LWAssets.Mat("WS_ThermosPaint", new Color(.13f, .22f, .16f), .45f, .30f);
                Pencil = LWAssets.Mat("WS_PencilYellow", new Color(.85f, .62f, .14f), .40f);
                EditorUtility.SetDirty(PaperMap);
                EditorUtility.SetDirty(NightChart);
            }
        }

        // ------------------------------------------------------------------ mesh baking

        private sealed class Kit
        {
            private readonly Dictionary<Material, List<CombineInstance>> parts = new();
            private readonly List<Mesh> temporary = new();

            /// <summary>Local frame (in Watch-Terminal space) applied to every part added after it is set.</summary>
            public Matrix4x4 Frame = Matrix4x4.identity;

            public void Add(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
            {
                if (!parts.TryGetValue(material, out var group)) parts[material] = group = new List<CombineInstance>();
                group.Add(new CombineInstance { mesh = mesh, transform = Frame * Matrix4x4.TRS(position, rotation, scale) });
            }

            public void Box(Material material, Vector3 center, Vector3 size, Quaternion? rotation = null) =>
                Add(cube, material, center, rotation ?? Quaternion.identity, size);

            public void Round(Material material, Vector3 center, Vector3 size, Quaternion? rotation = null) =>
                Add(bevel, material, center, rotation ?? Quaternion.identity, size);

            /// <summary>Cylinder by radius and full height (Unity's primitive is 2 units tall, 1 unit wide).</summary>
            public void Cyl(Material material, Vector3 center, float radius, float height, Quaternion? rotation = null) =>
                Add(cylinder, material, center, rotation ?? Quaternion.identity, new Vector3(radius * 2f, height * .5f, radius * 2f));

            /// <summary>Square rod of <paramref name="thickness"/> between two points.</summary>
            public void Beam(Material material, Vector3 a, Vector3 b, float thickness) =>
                Add(cube, material, (a + b) * .5f, Quaternion.LookRotation(b - a, Vector3.up),
                    new Vector3(thickness, thickness, Vector3.Distance(a, b)));

            public void Temporary(Mesh mesh, Material material) => Temporary(mesh, material, Vector3.zero, Vector3.one);

            public void Temporary(Mesh mesh, Material material, Vector3 position, Vector3 scale)
            {
                temporary.Add(mesh);
                Add(mesh, material, position, Quaternion.identity, scale);
            }

            public void Bake(Transform parent, string tag)
            {
                var group = new GameObject("Baked").transform;
                group.SetParent(parent, false);
                foreach (var (material, components) in parts)
                {
                    var mesh = LWAssets.MeshAsset("WS_" + tag + "_" + material.name);
                    var vertexCount = components.Sum(part => (long)part.mesh.vertexCount);
                    mesh.indexFormat = vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.CombineMeshes(components.ToArray(), true, true);
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var part = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(group, false);
                    part.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = part.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    var glowing = material.IsKeywordEnabled("_EMISSION");
                    renderer.shadowCastingMode = glowing ? ShadowCastingMode.Off : ShadowCastingMode.On;
                }
                foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
                temporary.Clear();
                parts.Clear();
            }
        }
    }
}
