using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    /// <summary>The moving and glowing parts of a built panel, for <see cref="EmergencyPowerPanel"/>.</summary>
    internal sealed class PowerPanelParts
    {
        internal Transform Root, Lever, Needle, ArcPoint;
        internal Renderer MainLamp, FaultLamp, ReserveLamp;
        internal Material MainLampMaterial, FaultLampMaterial, ReserveLampMaterial, ArcMaterial;
        internal PowerPanelModel.Kit Kit;
        internal Renderer[] ArcGlow;
        internal readonly List<Object> Owned = new();
    }

    /// <summary>
    /// Builds the emergency power panel from primitives and generated cable meshes. Panel space: origin on the wall
    /// face at floor level, +z out of the wall into the room, +x to the left of a viewer facing the panel.
    /// </summary>
    internal static class PowerPanelModel
    {
        // Housing.
        internal const float Width = .60f, Height = .94f, Depth = .22f, Bottom = .86f, Shell = .014f;
        internal const float Top = Bottom + Height;
        /// <summary>Everything below is built in body space, raised by this much in panel space (grip at chest height).</summary>
        internal const float Lift = .16f;
        // Knife switch: hinge axis, blade length, crossbar, handle stem and T-grip (lever space: y along the blades).
        internal static readonly Vector3 Pivot = new(0f, 1.04f, .085f);
        internal const float BladeLength = .26f, CrossbarAt = .20f, GripForward = .175f, GripRadius = .017f, GripLength = .20f;
        /// <summary>Where the left hand closes on the T-grip, in lever space: beside the stem, not on it.</summary>
        internal static readonly Vector3 GripPoint = new(.052f, CrossbarAt, GripForward);
        internal static readonly float[] PoleX = { -.075f, 0f, .075f };

        private static readonly Color Paint = new(.47f, .50f, .49f), PaintDark = new(.29f, .31f, .31f);
        private static readonly Color Zinc = new(.62f, .64f, .63f), Copper = new(.80f, .44f, .25f);
        private static readonly Color Bakelite = new(.20f, .12f, .08f), Porcelain = new(.86f, .84f, .78f);
        private static readonly Color Breaker = new(.88f, .87f, .83f), Rubber = new(.08f, .08f, .08f);
        private static readonly Color HandleRed = new(.62f, .06f, .04f), Duct = new(.55f, .56f, .55f);
        private static readonly Color[] WireColors =
        {
            new(.36f, .20f, .10f), new(.06f, .06f, .06f), new(.45f, .45f, .45f), new(.08f, .22f, .62f), new(.62f, .62f, .10f)
        };

        internal static PowerPanelParts Build(Transform parent, Material template)
        {
            var parts = new PowerPanelParts { Root = parent };
            var kit = new Kit(template, parts.Owned);
            parts.Kit = kit;
            parent = Group(parent, "Panel body");
            parent.localPosition = new Vector3(0f, Lift, 0f);
            var paint = kit.Lit(Paint, .32f, .15f);
            var paintDark = kit.Lit(PaintDark, .25f, .1f);
            var zinc = kit.Lit(Zinc, .55f, .8f);
            var copper = kit.Lit(Copper, .62f, 1f);
            var bakelite = kit.Lit(Bakelite, .55f);
            var porcelain = kit.Lit(Porcelain, .7f);
            var breaker = kit.Lit(Breaker, .35f);
            var rubber = kit.Lit(Rubber, .2f);
            var red = kit.Lit(HandleRed, .35f);
            var duct = kit.Lit(Duct, .25f);
            var steel = kit.Lit(new Color(.42f, .43f, .44f), .5f, .9f);

            var housing = Group(parent, "Housing");
            var midY = Bottom + Height * .5f;
            Box(housing, "Back", new Vector3(0, midY, Shell * .5f), new Vector3(Width, Height, Shell), paint);
            foreach (var side in new[] { -1f, 1f })
                Box(housing, "Side", new Vector3(side * (Width - Shell) * .5f, midY, Depth * .5f), new Vector3(Shell, Height, Depth), paint);
            Box(housing, "Top", new Vector3(0, Top - Shell * .5f, Depth * .5f), new Vector3(Width, Shell, Depth), paint);
            Box(housing, "Bottom", new Vector3(0, Bottom + Shell * .5f, Depth * .5f), new Vector3(Width, Shell, Depth), paint);
            // Folded front lip and the rubber seal behind it.
            const float lip = .022f;
            foreach (var side in new[] { -1f, 1f })
            {
                Box(housing, "Front lip", new Vector3(side * (Width - lip) * .5f, midY, Depth - .004f), new Vector3(lip, Height, .008f), paint);
                Box(housing, "Front lip", new Vector3(0, midY + side * (Height - lip) * .5f, Depth - .004f), new Vector3(Width, lip, .008f), paint);
                Box(housing, "Door seal", new Vector3(side * (Width * .5f - lip - .003f), midY, Depth - .012f), new Vector3(.006f, Height - lip * 2, .008f), rubber);
            }
            for (var i = 0; i < 2; i++)
            {
                Cylinder(housing, "Wall bracket bolt", new Vector3(i == 0 ? -.25f : .25f, Top - .045f, Shell + .002f), .007f, .006f, Vector3.forward, zinc);
                Cylinder(housing, "Wall bracket bolt", new Vector3(i == 0 ? -.25f : .25f, Bottom + .045f, Shell + .002f), .007f, .006f, Vector3.forward, zinc);
            }
            var solid = housing.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0, midY, Depth * .5f);
            solid.size = new Vector3(Width, Height, Depth);

            Box(parent, "Mounting plate", new Vector3(0, midY, Shell + .003f), new Vector3(Width - .08f, Height - .08f, .006f), zinc);
            const float plate = Shell + .006f;

            BuildDoor(parent, kit, paint, paintDark, zinc, rubber, parts);
            BuildBreakers(parent, breaker, rubber, red, zinc, plate);
            BuildDistribution(parent, kit, copper, porcelain, duct, zinc, plate);
            BuildSwitch(parent, kit, parts, copper, bakelite, porcelain, red, rubber, zinc, plate);
            BuildInstruments(parent, kit, parts, paintDark, porcelain, rubber, plate);
            BuildCables(parent, kit, steel, zinc, rubber, plate);
            return parts;
        }

        private static void BuildDoor(Transform parent, Kit kit, Material paint, Material paintDark, Material zinc, Material rubber,
            PowerPanelParts parts)
        {
            // Hinged on the viewer's right and swung 170° back toward the wall, clear of where the player stands.
            var hinge = Group(parent, "Door hinge");
            hinge.localPosition = new Vector3(-Width * .5f, 0, Depth + .002f);
            hinge.localRotation = Quaternion.Euler(0, -170f, 0);
            var midY = Bottom + Height * .5f;
            Box(hinge, "Door leaf", new Vector3(Width * .5f, midY, .008f), new Vector3(Width, Height, .016f), paint);
            Box(hinge, "Door stiffener", new Vector3(Width * .5f, midY, -.006f), new Vector3(Width - .1f, Height - .1f, .012f), paintDark);
            // Inside of the door (faces the room when open): wiring diagram in a sleeve and the hazard sign.
            Quad(hinge, "Wiring diagram", new Vector3(Width * .5f, midY - .1f, -.0125f), new Vector2(.30f, .40f),
                kit.Textured(DiagramTexture(parts.Owned)));
            Quad(hinge, "High voltage sign", new Vector3(Width * .5f, midY + .25f, -.0125f), new Vector2(.15f, .13f),
                kit.Textured(HazardTexture(parts.Owned)));
            Box(hinge, "Latch", new Vector3(Width - .04f, midY, .03f), new Vector3(.028f, .085f, .02f), rubber);
            Box(hinge, "Latch key slot", new Vector3(Width - .04f, midY - .02f, .041f), new Vector3(.006f, .02f, .003f), zinc);
            foreach (var y in new[] { Bottom + .14f, Top - .14f })
                Cylinder(parent, "Hinge knuckle", new Vector3(-Width * .5f - .004f, y, Depth + .004f), .009f, .07f, Vector3.up, zinc);
            var leaf = hinge.gameObject.AddComponent<BoxCollider>();
            leaf.center = new Vector3(Width * .5f, midY, .004f);
            leaf.size = new Vector3(Width, Height, .03f);
        }

        private static void BuildBreakers(Transform parent, Material breaker, Material rubber, Material red, Material zinc, float plate)
        {
            var group = Group(parent, "Lighting breakers");
            const float railY = 1.60f;
            Box(group, "DIN rail", new Vector3(0, railY, plate + .004f), new Vector3(.46f, .035f, .008f), zinc);
            // A three-pole main and eight single-pole lighting circuits, 18 mm modules.
            var widths = new List<float> { .054f };
            for (var i = 0; i < 8; i++) widths.Add(.018f);
            var total = 0f;
            foreach (var w in widths) total += w + .002f;
            var x = total * .5f;
            for (var i = 0; i < widths.Count; i++)
            {
                var w = widths[i];
                x -= w * .5f + .001f;
                Box(group, i == 0 ? "Main breaker" : "Circuit breaker", new Vector3(x, railY, plate + .04f), new Vector3(w, .088f, .064f), breaker);
                Box(group, "Breaker face", new Vector3(x, railY, plate + .0725f), new Vector3(w - .004f, .046f, .002f), breaker);
                var lever = Box(group, "Breaker toggle", new Vector3(x, railY + .006f, plate + .079f), new Vector3(w * .55f, .016f, .016f),
                    i == 0 ? red : rubber);
                lever.localRotation = Quaternion.Euler(-18f, 0, 0);
                Box(group, "Circuit label", new Vector3(x, railY + .058f, plate + .02f), new Vector3(w - .003f, .018f, .002f), breaker);
                Box(group, "Terminal screw", new Vector3(x, railY + .038f, plate + .068f), new Vector3(.006f, .006f, .003f), zinc);
                Box(group, "Terminal screw", new Vector3(x, railY - .038f, plate + .068f), new Vector3(.006f, .006f, .003f), zinc);
                x -= w * .5f + .001f;
            }
        }

        private static void BuildDistribution(Transform parent, Kit kit, Material copper, Material porcelain, Material duct, Material zinc,
            float plate)
        {
            var group = Group(parent, "Busbar and terminals");
            Box(group, "Busbar", new Vector3(0, 1.50f, plate + .03f), new Vector3(.40f, .02f, .006f), copper);
            foreach (var x in new[] { -.17f, .17f })
                Cylinder(group, "Busbar insulator", new Vector3(x, 1.50f, plate + .013f), .011f, .024f, Vector3.forward, porcelain);
            for (var i = 0; i < 12; i++)
            {
                var colour = i % 4 == 3 ? new Color(.16f, .35f, .72f) : i % 4 == 2 ? new Color(.5f, .62f, .16f) : new Color(.55f, .56f, .55f);
                Box(group, "Terminal block", new Vector3(-.11f + i * .02f, 1.43f, plate + .02f), new Vector3(.016f, .042f, .034f),
                    kit.Lit(colour, .3f));
                Box(group, "Terminal screw", new Vector3(-.11f + i * .02f, 1.443f, plate + .038f), new Vector3(.006f, .006f, .003f), zinc);
            }
            // Slotted trunking down the viewer's right side.
            Box(group, "Cable duct", new Vector3(-.225f, 1.29f, plate + .021f), new Vector3(.042f, .76f, .042f), duct);
            for (var i = 0; i < 18; i++)
                Box(group, "Duct slot", new Vector3(-.205f, .945f + i * .04f, plate + .021f), new Vector3(.003f, .022f, .036f),
                    kit.Lit(new Color(.2f, .2f, .2f), .2f));
        }

        private static void BuildSwitch(Transform parent, Kit kit, PowerPanelParts parts, Material copper, Material bakelite,
            Material porcelain, Material red, Material rubber, Material zinc, float plate)
        {
            var group = Group(parent, "Emergency knife switch");
            Box(group, "Insulating base", new Vector3(0, 1.185f, plate + .013f), new Vector3(.30f, .42f, .026f), porcelain);
            foreach (var x in new[] { -.13f, .13f })
            foreach (var y in new[] { .995f, 1.375f })
                Cylinder(group, "Base screw", new Vector3(x, y, plate + .027f), .007f, .004f, Vector3.forward, zinc);
            for (var i = 0; i < PoleX.Length; i++)
            {
                var x = PoleX[i];
                // Hinge clips at the bottom, contact jaws at the top, cable lugs behind both.
                foreach (var side in new[] { -1f, 1f })
                {
                    Box(group, "Hinge clip", new Vector3(x + side * .0085f, Pivot.y, Pivot.z - .012f), new Vector3(.005f, .046f, .058f), copper);
                    Box(group, "Contact jaw", new Vector3(x + side * .0085f, Pivot.y + BladeLength - .012f, Pivot.z - .012f),
                        new Vector3(.005f, .05f, .05f), copper);
                }
                Box(group, "Jaw spring", new Vector3(x, Pivot.y + BladeLength + .018f, Pivot.z - .03f), new Vector3(.03f, .008f, .012f), zinc);
                Box(group, "Line lug", new Vector3(x, Pivot.y + BladeLength + .045f, plate + .036f), new Vector3(.024f, .03f, .02f), copper);
                Box(group, "Load lug", new Vector3(x, Pivot.y - .045f, plate + .036f), new Vector3(.024f, .03f, .02f), copper);
                Cylinder(group, "Hinge pin", new Vector3(x, Pivot.y, Pivot.z), .005f, .03f, Vector3.right, zinc);
                if (i < PoleX.Length - 1)
                    Box(group, "Arc barrier", new Vector3(x + .0375f, Pivot.y + .13f, plate + .0325f), new Vector3(.004f, .30f, .025f), bakelite);
            }

            // The lever: three copper blades, a bakelite crossbar, the stem and the rubber T-grip, all on one hinge.
            var lever = Group(parent, "Knife switch lever");
            lever.localPosition = Pivot;
            foreach (var x in PoleX)
            {
                Box(lever, "Blade", new Vector3(x, BladeLength * .5f, 0), new Vector3(.008f, BladeLength + .012f, .026f), copper);
                Cylinder(lever, "Blade rivet", new Vector3(x, CrossbarAt, 0), .006f, .02f, Vector3.right, zinc);
            }
            Box(lever, "Crossbar", new Vector3(0, CrossbarAt, 0), new Vector3(.22f, .03f, .03f), bakelite);
            Cylinder(lever, "Handle stem", new Vector3(0, CrossbarAt, GripForward * .5f + .008f), .011f, GripForward - .016f, Vector3.forward, bakelite);
            Cylinder(lever, "Handle ferrule", new Vector3(0, CrossbarAt, .03f), .015f, .02f, Vector3.forward, zinc);
            Cylinder(lever, "T-grip", new Vector3(0, CrossbarAt, GripForward), GripRadius, GripLength, Vector3.right, red);
            foreach (var side in new[] { -1f, 1f })
                Cylinder(lever, "Grip end cap", new Vector3(side * (GripLength * .5f + .004f), CrossbarAt, GripForward), GripRadius + .002f, .01f,
                    Vector3.right, rubber);
            parts.Lever = lever;

            // Contact flash: a glow at each jaw when the blades make or break under load.
            parts.ArcMaterial = kit.Glow(new Color(.55f, .75f, 1f), 0f);
            parts.ArcGlow = new Renderer[PoleX.Length];
            for (var i = 0; i < PoleX.Length; i++)
            {
                var glow = Sphere(group, "Arc glow", new Vector3(PoleX[i], Pivot.y + BladeLength - .022f, Pivot.z + .016f), .022f, parts.ArcMaterial);
                parts.ArcGlow[i] = glow.GetComponent<Renderer>();
                parts.ArcGlow[i].enabled = false;
            }
            parts.ArcPoint = Group(group, "Arc point");
            parts.ArcPoint.localPosition = new Vector3(0, Pivot.y + BladeLength, Pivot.z + .05f);
        }

        private static void BuildInstruments(Transform parent, Kit kit, PowerPanelParts parts, Material paintDark, Material porcelain,
            Material rubber, float plate)
        {
            var group = Group(parent, "Instruments");
            // Panel voltmeter: the needle reads the supply (mains or emergency) and drops to zero in an outage.
            var meter = new Vector3(-.13f, 1.715f, plate);
            Box(group, "Voltmeter case", meter + new Vector3(0, 0, .02f), new Vector3(.075f, .075f, .04f), paintDark);
            Box(group, "Voltmeter dial", meter + new Vector3(0, 0, .0405f), new Vector3(.062f, .062f, .002f), porcelain);
            for (var i = 0; i <= 6; i++)
            {
                var tick = Box(group, "Dial tick", Vector3.zero, new Vector3(.0015f, .007f, .001f), rubber);
                var angle = Mathf.Lerp(-50f, 50f, i / 6f);
                tick.localRotation = Quaternion.Euler(0, 0, -angle);
                tick.localPosition = meter + new Vector3(0, -.018f, .0418f) + tick.localRotation * new Vector3(0, .038f, 0);
            }
            var needle = Group(group, "Voltmeter needle");
            needle.localPosition = meter + new Vector3(0, -.018f, .043f);
            Box(needle, "Needle", new Vector3(0, .019f, 0), new Vector3(.0016f, .038f, .001f), kit.Lit(new Color(.7f, .05f, .03f), .3f));
            parts.Needle = needle;

            // Pilot lamps: mains (green), fault (red, blinking in an outage), emergency supply (amber).
            Renderer Lamp(float x, Color colour, out Material material)
            {
                Cylinder(group, "Lamp bezel", new Vector3(x, 1.715f, plate + .012f), .016f, .024f, Vector3.forward, paintDark);
                material = kit.Glow(colour, 0f);
                return Cylinder(group, "Pilot lamp", new Vector3(x, 1.715f, plate + .026f), .011f, .006f, Vector3.forward, material)
                    .GetComponent<Renderer>();
            }
            parts.MainLamp = Lamp(.08f, new Color(.25f, 1f, .35f), out parts.MainLampMaterial);
            parts.FaultLamp = Lamp(.125f, new Color(1f, .12f, .06f), out parts.FaultLampMaterial);
            parts.ReserveLamp = Lamp(.17f, new Color(1f, .55f, .1f), out parts.ReserveLampMaterial);
        }

        private static void BuildCables(Transform parent, Kit kit, Material steel, Material zinc, Material rubber, float plate)
        {
            var group = Group(parent, "Wiring");
            var wires = new Material[WireColors.Length];
            for (var i = 0; i < wires.Length; i++) wires[i] = kit.Lit(WireColors[i], .45f);

            // Glands through the top and bottom of the housing.
            var topGlands = new[] { .12f, .04f, -.04f };
            foreach (var x in topGlands)
                Cylinder(group, "Cable gland", new Vector3(x, Top + .01f, .08f), .014f, .022f, Vector3.up, rubber);
            foreach (var x in new[] { -.075f, .075f })
                Cylinder(group, "Cable gland", new Vector3(x, Bottom - .01f, .09f), .016f, .022f, Vector3.up, rubber);

            // Feed from the breakers up through the top glands.
            for (var i = 0; i < 6; i++)
            {
                var x = .10f - i * .036f;
                var gland = topGlands[i % topGlands.Length];
                Tube(group, kit, "Feeder wire", new Vector3(x, 1.645f, plate + .045f), new Vector3(x, 1.70f, plate + .05f),
                    new Vector3(gland + (i - 2.5f) * .004f, 1.72f, .08f), new Vector3(gland + (i - 2.5f) * .004f, Top, .08f), .0034f,
                    wires[i % 3]);
            }
            // Breakers down to the terminal row.
            for (var i = 0; i < 8; i++)
            {
                var x = .08f - i * .025f;
                var t = -.11f + (i + 2) * .02f;
                Tube(group, kit, "Circuit wire", new Vector3(x, 1.555f, plate + .045f), new Vector3(x, 1.52f, plate + .055f),
                    new Vector3(t, 1.48f, plate + .05f), new Vector3(t, 1.452f, plate + .03f), .003f, wires[i % 4 == 3 ? 3 : i % 3]);
            }
            // Terminal row into the duct, and the knife switch line side up to the terminals.
            for (var i = 0; i < 4; i++)
            {
                var y = 1.43f + (i - 1.5f) * .006f;
                Tube(group, kit, "Duct wire", new Vector3(-.12f, y, plate + .02f), new Vector3(-.16f, y, plate + .022f),
                    new Vector3(-.185f, y - .01f, plate + .022f), new Vector3(-.205f, y - .03f, plate + .02f), .0032f, wires[i % wires.Length]);
            }
            for (var i = 0; i < PoleX.Length; i++)
            {
                var x = PoleX[i];
                var t = -.07f + i * .02f;
                Tube(group, kit, "Line cable", new Vector3(x, Pivot.y + BladeLength + .058f, plate + .036f),
                    new Vector3(x, 1.38f, plate + .045f), new Vector3(t, 1.39f, plate + .045f), new Vector3(t, 1.409f, plate + .022f),
                    .0045f, wires[i]);
                // Load side: heavy cables out of the bottom glands.
                var gland = x < 0 ? -.075f : .075f;
                Tube(group, kit, "Load cable", new Vector3(x, Pivot.y - .058f, plate + .036f), new Vector3(x, .96f, plate + .05f),
                    new Vector3(gland + (i - 1) * .006f, .93f, .09f), new Vector3(gland + (i - 1) * .006f, Bottom, .09f), .0055f, wires[i]);
            }
            Tube(group, kit, "Earth wire", new Vector3(.2f, Bottom + .02f, plate + .006f), new Vector3(.2f, 1.0f, plate + .01f),
                new Vector3(.15f, 1.02f, plate + .012f), new Vector3(.12f, 1.0f, plate + .02f), .0032f, wires[4]);

            // Steel conduit from the top gland to the ceiling, and the supply cable down into the floor.
            const float ceiling = 3.9f - Lift, floor = -Lift;
            Cylinder(group, "Conduit", new Vector3(.12f, (Top + ceiling) * .5f, .08f), .016f, ceiling - Top, Vector3.up, steel);
            for (var y = Top + .35f; y < ceiling; y += .55f)
            {
                Box(group, "Conduit saddle", new Vector3(.12f, y, .05f), new Vector3(.05f, .022f, .07f), zinc);
                Box(group, "Conduit saddle", new Vector3(.12f, y, .006f), new Vector3(.09f, .022f, .012f), zinc);
            }
            Tube(group, kit, "Supply cable", new Vector3(-.075f, Bottom - .02f, .09f), new Vector3(-.075f, .45f - Lift, .09f),
                new Vector3(-.075f, floor + .12f, .05f), new Vector3(-.075f, floor, .03f), .011f, wires[1]);
            Tube(group, kit, "Supply cable", new Vector3(.075f, Bottom - .02f, .09f), new Vector3(.075f, .45f - Lift, .09f),
                new Vector3(.09f, floor + .12f, .05f), new Vector3(.10f, floor, .03f), .011f, wires[1]);
        }

        // ---------- emergency light fixture ----------

        /// <summary>A caged bulkhead lamp; the returned renderer is the lens that glows when the light is on.</summary>
        internal static Renderer BuildEmergencyFixture(Transform parent, Kit kit, Material lens)
        {
            var housing = kit.Lit(new Color(.18f, .19f, .19f), .3f, .2f);
            Box(parent, "Fixture base", new Vector3(0, 0, .02f), new Vector3(.17f, .11f, .04f), housing);
            var glass = Sphere(parent, "Fixture lens", new Vector3(0, 0, .045f), 1f, lens);
            glass.localScale = new Vector3(.13f, .075f, .07f);
            foreach (var x in new[] { -.035f, 0f, .035f })
                Box(parent, "Cage bar", new Vector3(x, 0, .082f), new Vector3(.006f, .095f, .006f), housing);
            Box(parent, "Cage ring", new Vector3(0, 0, .07f), new Vector3(.15f, .006f, .006f), housing);
            Box(parent, "Fixture conduit", new Vector3(0, .3f, .018f), new Vector3(.024f, .5f, .024f), housing);
            return glass.GetComponent<Renderer>();
        }

        // ---------- textures ----------

        private static Texture2D HazardTexture(List<Object> owned)
        {
            const int size = 128;
            var texture = NewTexture("High voltage sign", size, owned);
            var pixels = new Color32[size * size];
            Vector2 a = new(64, 118), b = new(8, 14), c = new(120, 14);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                Color32 colour = new(236, 233, 222, 255);
                var edge = TriangleEdge(p, a, b, c);
                if (edge > 0) colour = edge < 9 ? new Color32(18, 18, 18, 255) : new Color32(245, 196, 18, 255);
                if (edge > 9 && InBolt(p)) colour = new Color32(18, 18, 18, 255);
                pixels[y * size + x] = colour;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static float TriangleEdge(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            static float Side(Vector2 p, Vector2 from, Vector2 to)
            {
                var d = (to - from).normalized;
                return (p.x - from.x) * -d.y + (p.y - from.y) * d.x;
            }
            return Mathf.Min(Side(p, a, b), Mathf.Min(Side(p, b, c), Side(p, c, a)));
        }

        private static bool InBolt(Vector2 p)
        {
            // Zig-zag lightning bolt as three parallelograms.
            bool Band(float y0, float y1, float x0, float x1, float slant) =>
                p.y >= y0 && p.y <= y1 && p.x >= x0 + (p.y - y0) * slant && p.x <= x1 + (p.y - y0) * slant;
            return Band(62, 92, 58, 70, .35f) || Band(52, 64, 50, 82, 0f) || Band(24, 54, 52, 64, .35f) ||
                   (p.y >= 18 && p.y < 28 && Mathf.Abs(p.x - 52 - (p.y - 18) * .6f) < 7 - (28 - p.y) * .5f);
        }

        private static Texture2D DiagramTexture(List<Object> owned)
        {
            const int width = 96, height = 128;
            var texture = NewTexture("Wiring diagram", width, owned, height);
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(214, 208, 188, 255);
            void Line(int x0, int y0, int x1, int y1)
            {
                for (var x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                for (var y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                    pixels[y * width + x] = new Color32(40, 44, 52, 255);
            }
            Line(8, 118, 88, 118);
            Line(8, 112, 60, 112);
            Line(48, 112, 48, 92);
            for (var i = 0; i < 6; i++)
            {
                var x = 14 + i * 13;
                Line(x, 92, x, 70);
                Line(x - 3, 82, x + 3, 86);
                Line(x - 4, 70, x + 4, 70);
            }
            Line(14, 92, 79, 92);
            Line(30, 58, 30, 26);
            Line(24, 46, 36, 52);
            Line(30, 26, 66, 26);
            Line(66, 26, 66, 44);
            for (var row = 0; row < 3; row++) Line(10, 12 + row * 4, 86 - row * 18, 12 + row * 4);
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D NewTexture(string name, int width, List<Object> owned, int height = 0)
        {
            var texture = new Texture2D(width, height > 0 ? height : width, TextureFormat.RGBA32, true)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            owned.Add(texture);
            return texture;
        }

        // ---------- primitives ----------

        internal static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        internal static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            Primitive(parent, PrimitiveType.Cube, name, position, size, Quaternion.identity, material);

        internal static Transform Sphere(Transform parent, string name, Vector3 position, float diameter, Material material) =>
            Primitive(parent, PrimitiveType.Sphere, name, position, Vector3.one * diameter, Quaternion.identity, material);

        /// <summary>A cylinder of the given radius and length along <paramref name="axis"/>.</summary>
        internal static Transform Cylinder(Transform parent, string name, Vector3 position, float radius, float length, Vector3 axis,
            Material material) =>
            Primitive(parent, PrimitiveType.Cylinder, name, position, new Vector3(radius * 2, length * .5f, radius * 2),
                Quaternion.FromToRotation(Vector3.up, axis), material);

        private static Transform Quad(Transform parent, string name, Vector3 position, Vector2 size, Material material)
        {
            // Unity's quad faces -z; the door's inside face is its -z side, so no flip is needed.
            return Primitive(parent, PrimitiveType.Quad, name, position, new Vector3(size.x, size.y, 1), Quaternion.identity, material);
        }

        private static Transform Primitive(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale,
            Quaternion rotation, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Object.Destroy(collider);
            else Object.DestroyImmediate(collider);
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = scale.magnitude < .03f
                ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            return part.transform;
        }

        /// <summary>A round cable along a cubic Bézier, as one generated mesh.</summary>
        internal static Transform Tube(Transform parent, Kit kit, string name, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float radius,
            Material material, int segments = 14, int sides = 7)
        {
            var vertices = new Vector3[(segments + 1) * (sides + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[segments * sides * 6];
            var previousNormal = Vector3.zero;
            for (var s = 0; s <= segments; s++)
            {
                var t = s / (float)segments;
                var u = 1 - t;
                var point = u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3;
                var tangent = (3 * u * u * (p1 - p0) + 6 * u * t * (p2 - p1) + 3 * t * t * (p3 - p2)).normalized;
                if (tangent == Vector3.zero) tangent = (p3 - p0).normalized;
                // Parallel transport keeps the rings from twisting along the cable.
                var normal = s == 0 ? Vector3.Cross(tangent, Mathf.Abs(tangent.y) < .9f ? Vector3.up : Vector3.right).normalized
                    : Vector3.ProjectOnPlane(previousNormal, tangent).normalized;
                previousNormal = normal;
                var binormal = Vector3.Cross(tangent, normal);
                for (var k = 0; k <= sides; k++)
                {
                    var angle = k / (float)sides * Mathf.PI * 2;
                    var direction = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                    var index = s * (sides + 1) + k;
                    vertices[index] = point + direction * radius;
                    normals[index] = direction;
                }
            }
            var tri = 0;
            for (var s = 0; s < segments; s++)
            for (var k = 0; k < sides; k++)
            {
                var a = s * (sides + 1) + k;
                var b = a + sides + 1;
                triangles[tri++] = a; triangles[tri++] = a + 1; triangles[tri++] = b;
                triangles[tri++] = b; triangles[tri++] = a + 1; triangles[tri++] = b + 1;
            }
            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            kit.Owned.Add(mesh);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = radius > .008f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>
        /// Runtime materials cloned from a URP Lit material already in the scene, so a player build carries every
        /// shader variant they need; all clones are owned by the panel and destroyed with it.
        /// </summary>
        internal sealed class Kit
        {
            private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseMap");
            private static readonly int Smoothness = Shader.PropertyToID("_Smoothness"), Metallic = Shader.PropertyToID("_Metallic");
            private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
            private readonly Material template;
            private readonly Dictionary<(Color, float, float), Material> lit = new();
            internal readonly List<Object> Owned;

            internal Kit(Material template, List<Object> owned)
            {
                this.template = template;
                Owned = owned;
            }

            private Material Clone(string name)
            {
                var material = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.name = name;
                material.SetTexture(BaseMap, null);
                Owned.Add(material);
                return material;
            }

            internal Material Lit(Color colour, float smoothness, float metallic = 0f)
            {
                if (lit.TryGetValue((colour, smoothness, metallic), out var cached)) return cached;
                var material = Clone("Panel finish");
                material.SetColor(BaseColor, colour);
                material.SetFloat(Smoothness, smoothness);
                material.SetFloat(Metallic, metallic);
                material.SetColor(Emission, Color.black);
                material.DisableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                lit[(colour, smoothness, metallic)] = material;
                return material;
            }

            internal Material Textured(Texture texture)
            {
                var material = Lit(Color.white, .15f);
                material = new Material(material) { name = "Panel print" };
                Owned.Add(material);
                material.SetTexture(BaseMap, texture);
                return material;
            }

            /// <summary>A material whose emission <see cref="SetGlow"/> drives; starts at <paramref name="level"/>.</summary>
            internal Material Glow(Color colour, float level)
            {
                var material = Clone("Panel lamp");
                material.SetColor(BaseColor, Color.Lerp(colour, Color.gray, .6f) * .5f);
                material.SetFloat(Smoothness, .85f);
                material.SetFloat(Metallic, 0f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                SetGlow(material, colour, level);
                return material;
            }

            internal static void SetGlow(Material material, Color colour, float level) =>
                material.SetColor(Emission, colour * Mathf.Max(0f, level));
        }
    }
}
