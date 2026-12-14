using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        private const string ModelScene = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/Bake vehicles and built environment")]
        public static void BakeBuiltEnvironmentAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(ModelScene);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("Reserve terrain is missing.");
            LWAssets.Begin();

            var timber = new ReserveQualityUpgrade.Surface("wood_floor_worn");
            var canvas = new ReserveQualityUpgrade.Surface("rough_linen");
            var grit = new ReserveQualityUpgrade.Surface("rocky_trail");
            var painted = new ReserveQualityUpgrade.Surface("painted_metal_shutter");
            var vehicles = BakeTransport(terrain, grit, out var trim);

            var campsiteRoot = Find("Campsites");
            var tents = campsiteRoot.GetComponentsInChildren<Transform>().Where(item => item.name == "Tent").ToArray();
            var flyMaterials = new[]
            {
                LitSurface("OliveCanvas", new Color(.47f,.51f,.32f), .18f, canvas, .45f),
                LitSurface("OchreCanvas", new Color(.64f,.47f,.28f), .18f, canvas, .45f),
                LitSurface("SlateCanvas", new Color(.39f,.49f,.54f), .18f, canvas, .45f),
            };
            var seam = LitSurface("CanvasSeams", new Color(.23f,.24f,.18f), .14f, canvas, .29f);
            var mesh = BakeTent(false);
            var distant = BakeTent(true);
            for (var i = 0; i < tents.Length; i++)
                PlaceTent(tents[i], terrain, mesh, distant, flyMaterials[i % flyMaterials.Length], seam, trim);

            var deck = LitSurface("BridgeBoards", new Color(.83f,.76f,.62f), .26f, timber, .61f);
            var concrete = LitSurface("ConcreteFooting", new Color(.63f,.61f,.55f), .23f, grit, .43f);
            var zinc = LitSurface("GalvanizedFittings", new Color(.62f,.65f,.64f), .38f, painted, .27f, false);
            var bridges = Find("Bridges").Cast<Transform>().Where(site =>
                site.Find("Deck") is Transform part && part.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled).ToArray();
            foreach (var bridge in bridges)
                RefineBridge(bridge, terrain, deck, zinc);

            var roadside = Find("American roadside corridor");
            var towerNames = new[] { "Prototype-Tower-Room", "South watchtower", "Tower approach", "South tower stairs" };
            var towers = towerNames.Select(Find).ToArray();
            var scope = towers.Append(roadside).Append(campsiteRoot).Append(Find("Bridges")).Append(ModelNode("Surveillance-Sites"))
                .SelectMany(root => root.GetComponentsInChildren<MeshFilter>(true))
                .Distinct().ToArray();
            var bevels = RefineRectangularParts(scope, vehicles, tents);
            var foundations = RefineFoundations(towers.Skip(2).ToArray(), terrain, concrete);
            var buildings = RefineBuildingEnvelope(timber, painted, zinc, concrete);
            var fires = RefineFireRings(campsiteRoot, terrain, grit, trim);
            var clearCells = ClearGroundCoverUnderModels(terrain, vehicles, tents);
            Debug.Log($"BUILT GROUND CONTACT: {clearCells} detail cells checked under model footprints and across paved lots.");
            if (vehicles.Length == 0 || tents.Length == 0 || bridges.Length == 0 || bevels == 0)
                throw new InvalidOperationException("Built-environment bake did not find all required asset groups.");

            Debug.Log($"BUILT ENVIRONMENT: {vehicles.Length} vehicles, {tents.Length} tents, {fires} campfires, " +
                $"{bridges.Length} decks, {buildings} buildings, {bevels} beveled parts and {foundations} exposed tower supports treated.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save built environment.");
            AutonomousBuildMac.BuildStaging();
        }

        [MenuItem("Tools/The Last Watch/Bake transport and build")]
        public static void BakeTransportAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(ModelScene);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("Reserve terrain is missing.");
            LWAssets.Begin();
            var vehicles = BakeTransport(terrain, new ReserveQualityUpgrade.Surface("rocky_trail"), out _);
            if (vehicles.Length == 0) throw new InvalidOperationException("No vehicles found.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save transport.");
            AutonomousBuildMac.BuildStaging();
        }

        private static Transform[] BakeTransport(Terrain terrain, ReserveQualityUpgrade.Surface grit, out Material trim)
        {
            trim = LitSurface("Chassis", new Color(.18f, .181f, .17f), .28f, grit, .17f, false);
            var rubber = LitSurface("Tire", new Color(.12f, .116f, .105f), .18f, grit, .24f, false);
            var steel = LWAssets.Mat("Built_WeatheredAlloy", new Color(.38f,.40f,.39f), .50f, .63f);
            var lens = LWAssets.Mat("Built_HeadlightLens", new Color(.75f,.78f,.73f), .84f, .05f);
            var tail = LWAssets.Mat("Built_TailLens", new Color(.59f,.103f,.054f), .73f, .03f);
            var glass = LWAssets.MatEx("Built_AutomotiveGlass", new Color(.19f,.26f,.29f,.49f),
                .88f, 0, Color.black, true);
            var shadeGlass = LWAssets.Mat("Built_DistantAutomotiveGlass", new Color(.19f,.24f,.26f), .72f, .11f);
            var vehicles = Object.FindObjectsByType<Transform>()
                .Where(node => node.Find("Wheel") && node.Find("Body"))
                .OrderBy(node => node.position.x).ThenBy(node => node.position.z).ToArray();
            var wear = LWAssets.NoiseTexture("Built_AutomotiveDust", new Color(.83f,.80f,.74f),
                new Color(.99f,.98f,.95f), new Color(.62f,.57f,.47f), .028f, 11, 815);
            var pavement = new[] { "Emergency asphalt apron", "Fuel and retail asphalt", "Motel driveway and courtyard paving" }
                .Select(ModelNode).Select(node => node.GetComponent<MeshRenderer>().bounds).ToArray();
            for (var i = 0; i < vehicles.Length; i++)
                RemodelVehicle(vehicles[i], terrain, i, wear, trim, rubber, steel, lens, tail, glass, shadeGlass, pavement);

            var counts = new int[2];
            foreach (var vehicle in vehicles)
            for (int i = 0; i < 2; i++)
                foreach (var visual in vehicle.GetComponent<LODGroup>().GetLODs()[i].renderers)
                    counts[i] += visual.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            Debug.Log($"RESERVE TRANSPORT: {vehicles.Length} vehicles, {counts[0]} close triangles, {counts[1]} distance triangles.");
            return vehicles;
        }

        private static Transform ModelNode(string name) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(node => node.name == name)
            ?? throw new InvalidOperationException("Required model group is missing: " + name);

        private static Material LitSurface(string name, Color tint, float smoothness,
            ReserveQualityUpgrade.Surface surface, float normal, bool albedo = true)
        {
            var material = LWAssets.Mat("Built_" + name, tint, smoothness);
            ReserveQualityUpgrade.ApplySurface(material, surface, normal, albedo, tint: tint);
            material.SetFloat("_Smoothness", smoothness);
            if (!albedo)
            {
                // The source metal or gravel should not determine the metallic value of rubber or paint.
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic", 0f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void DetailLods(Transform root, MeshRenderer near, MeshRenderer far, MeshRenderer glazing = null)
        {
            if (!root.TryGetComponent<LODGroup>(out var group)) group = root.gameObject.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[]
            {
                new LOD(.055f, glazing ? new Renderer[] { near, glazing } : new Renderer[] { near }),
                new LOD(.0015f, new Renderer[] { far }),
            });
            group.RecalculateBounds();
        }

        private static float TerrainHeight(Terrain terrain, Vector3 world) =>
            terrain.GetPosition().y + terrain.SampleHeight(world);

        private static void GroundOnSupports(Transform root, Terrain terrain, Vector3[] points, bool paved, Bounds[] pavement = null)
        {
            var heights = new float[points.Length];
            var world = points.Select(root.TransformPoint).ToArray();
            if (paved) Physics.SyncTransforms();
            for (int i = 0; i < world.Length; i++)
            {
                var point = world[i];
                var ground = TerrainHeight(terrain, point);
                if (paved)
                {
                    foreach (var slab in pavement ?? Array.Empty<Bounds>())
                        if (point.x >= slab.min.x && point.x <= slab.max.x && point.z >= slab.min.z && point.z <= slab.max.z)
                            ground = Mathf.Max(ground, slab.max.y);
                    var origin = new Vector3(point.x, Mathf.Max(point.y + 1f, ground + 1f), point.z);
                    foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.transform.IsChildOf(root) || hit.normal.y < .65f) continue;
                        ground = Mathf.Max(ground, hit.point.y);
                    }
                }
                heights[i] = ground;
            }
            var direction = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            var left = (world[0] + world[2]) * .5f;
            var right = (world[1] + world[3]) * .5f;
            var front = (world[0] + world[1]) * .5f;
            var rear = (world[2] + world[3]) * .5f;
            left.y = (heights[0] + heights[2]) * .5f;
            right.y = (heights[1] + heights[3]) * .5f;
            front.y = (heights[0] + heights[1]) * .5f;
            rear.y = (heights[2] + heights[3]) * .5f;
            var normal = Vector3.Cross(front - rear, right - left).normalized;
            if (normal.y < 0) normal = -normal;
            normal = Vector3.RotateTowards(Vector3.up, normal, (paved ? 8f : 17f) * Mathf.Deg2Rad, 0);
            root.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(direction, normal), normal);
            var delta = points.Select((point, index) => heights[index] - root.TransformPoint(point).y).Average();
            root.position += Vector3.up * (delta - (paved ? .011f : .055f));
        }

        private static void RemodelVehicle(Transform root, Terrain terrain, int id, Texture2D wear, Material trim, Material rubber,
            Material steel, Material lens, Material tail, Material glass, Material distantGlass, Bounds[] pavement)
        {
            var body = root.Find("Body");
            var sourcePaint = body.GetComponent<MeshRenderer>().sharedMaterial;
            var color = sourcePaint.color;
            var paint = LWAssets.Mat("Built_AutomotivePaint_" + ColorUtility.ToHtmlStringRGB(color), color, .72f, .18f);
            paint.mainTexture = wear;
            paint.mainTextureScale = Vector2.one * .62f;
            EditorUtility.SetDirty(paint);

            var wheels = root.Cast<Transform>().Where(part => part.name == "Wheel").ToArray();
            var wheelTracks = wheels.Select(wheel => wheel.localPosition).ToArray();
            var front = wheelTracks.Max(point => point.z);
            var rear = wheelTracks.Min(point => point.z);
            var halfWidth = body.localScale.x * .5f;
            var engine = root.Find("Cab");
            var utility = root.Find("Hood");
            var tall = engine || utility;
            var nose = engine ? 4.12f : utility ? 2.99f : 2.24f;
            var back = engine ? -3.83f : utility ? -2.73f : -2.22f;
            var shoulder = engine ? 1.64f : utility ? 1.27f : 1.08f;
            var chassisBase = tall ? .48f : .36f;
            var cabFront = engine ? 4.08f : utility ? 2.10f : .89f;
            var cabBack = engine ? 2.02f : utility ? -.86f : -1.42f;
            var cabHeight = engine ? 2.91f : utility ? 2.62f : 1.73f;

            var oldDetails = root.Cast<Transform>().Where(part => part.name.StartsWith("Utility fittings", StringComparison.Ordinal) ||
                part.name.StartsWith("Wheel hub ", StringComparison.Ordinal)).SelectMany(part => part.GetComponentsInChildren<MeshRenderer>());
            foreach (var renderer in oldDetails) renderer.enabled = false;
            foreach (var part in root.Cast<Transform>())
            {
                if (!part.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.sharedMaterial) continue;
                if (part.name is "Two-tone door markings" or "Police lightbar red" or "Police lightbar blue" or
                    "LightBar" or "LightBarR" or "LightBarB") continue;
                if (!part.name.StartsWith("Modeled vehicle", StringComparison.Ordinal)) renderer.enabled = false;
            }

            foreach (var low in new[] {false, true})
            {
                var model = new MeshBuilder(6);
                var panes = new MeshBuilder(1);
                var width = halfWidth;
                var underside = chassisBase;
                var wheelRadius = wheelTracks[0].y;
                var axles = wheelTracks.Select(p => p.z).Distinct().OrderBy(z => z).ToArray();
                var stations = new SortedSet<float> { back, back + .13f, nose - .14f, nose };
                foreach (var axle in axles)
                    for (var step = -(low ? 2 : 5); step <= (low ? 2 : 5); step++)
                        stations.Add(axle + (wheelRadius + .065f) * step / (low ? 2 : 5));

                Vector3[] Ring(float z)
                {
                    var end = Mathf.Min(z - back, nose - z);
                    var edge = width - .065f * (1 - Mathf.Clamp01(end / .22f));
                    var arch = underside;
                    foreach (var axle in axles)
                    {
                        var d = Mathf.Abs(z - axle);
                        var radius = wheelRadius + .062f;
                        if (d < radius) arch = Mathf.Max(arch, wheelRadius + Mathf.Sqrt(radius * radius - d * d));
                    }
                    var lip = shoulder - .075f * (1 - Mathf.Clamp01(end / .45f));
                    var crown = .065f * Mathf.Clamp01(end / .55f);
                    return new[]
                    {
                        new Vector3(-edge + .07f, arch, z), new Vector3(-edge, arch + .027f, z),
                        new Vector3(-edge, lip - .12f, z), new Vector3(-edge + .055f, lip, z),
                        new Vector3(0, lip + crown, z),
                        new Vector3(edge - .055f, lip, z), new Vector3(edge, lip - .12f, z),
                        new Vector3(edge, arch + .027f, z), new Vector3(edge - .07f, arch, z),
                    };
                }
                var levels = stations.Where(z => z >= back && z <= nose).Select(Ring).ToArray();
                for (var section = 1; section < levels.Length; section++)
                    for (var j = 0; j < levels[section].Length; j++)
                    {
                        int next = (j + 1) % levels[section].Length;
                        var a = levels[section - 1][j];
                        var b = levels[section][j];
                        var c = levels[section][next];
                        var d = levels[section - 1][next];
                        var undersideFace = next == 0;
                        var hoodFace = j is 3 or 4;
                        VehiclePatch(model, undersideFace ? 1 : 0, a, b, c, d,
                            new Vector3((a.x + d.x) * .5f, undersideFace ? -1f : hoodFace ? 1f : .05f, 0));
                    }
                for (var end = 0; end <= 1; end++)
                {
                    var rim = levels[end == 0 ? 0 : levels.Length - 1];
                    for (var j = 1; j < rim.Length - 1; j++)
                        model.TriFacing(0, rim[0], rim[j], rim[j + 1], end == 0 ? Vector3.back : Vector3.forward);
                }

                Box(model, 1, new Vector3(0, underside - .078f, (nose + back) * .5f),
                    new Vector3(width * 1.38f,.15f,(nose-back)*.87f));
                if (engine || utility)
                {
                    var cargoEnd = engine ? 1.97f : -.87f;
                    var cargoTop = engine ? 3.08f : root.name.Contains("Ambulance", StringComparison.Ordinal) ? 2.66f : 2.33f;
                    Box(model, 0, new Vector3(0,(shoulder+cargoTop)*.5f,(back+cargoEnd)*.5f),
                        new Vector3(width*1.92f,cargoTop-shoulder+.022f,cargoEnd-back-.028f), bevel: .050f);
                    foreach (float side in new[] {-1f,1f})
                    {
                        var cargoZ = (back+cargoEnd)*.5f;
                        Box(model, engine ? 3 : 1, new Vector3(side*width*.971f,(shoulder+cargoTop)*.5f+.18f,cargoZ),
                            new Vector3(.028f,engine ? .92f : .63f,(cargoEnd-back)*.72f), bevel: .011f);
                        if (!low && engine)
                        {
                            // Split the roller shutter into framed equipment bays.
                            for (int divider = -2; divider <= 2; divider++)
                            {
                                var z = cargoZ + divider * (cargoEnd-back)*.18f;
                                Box(model, 0, new Vector3(side*width*.992f,(shoulder+cargoTop)*.5f+.18f,z),
                                    new Vector3(.034f,.96f,.052f));
                                if (divider == 2) continue;
                                Box(model, 3, new Vector3(side*width*.998f,shoulder+.49f,z+(cargoEnd-back)*.09f),
                                    new Vector3(.036f,.035f,.25f));
                            }
                            for (int slat = 0; slat < 11; slat++)
                                Box(model, 1, new Vector3(side*width*.985f,(shoulder+cargoTop)*.5f-.25f+slat*.083f,cargoZ),
                                    new Vector3(.016f,.017f,(cargoEnd-back)*.70f));
                        }
                    }
                }
                BuildVehicleCab(model, panes, low, width, shoulder, cabHeight, cabFront, cabBack);
                if (!low)
                    BuildBodyDetails(model, width, shoulder, underside, cabFront, cabBack, nose, back, tall, engine);
                var pieces = low ? 14 : 32;
                foreach (var at in wheelTracks)
                {
                    var side = Mathf.Sign(at.x);
                    var radius = at.y;
                    var hubWidth = radius * .33f;
                    var axis = Vector3.right * side;
                    Lathe(model, 2, at, axis, pieces, (-hubWidth,0),(-hubWidth,radius*.83f),
                        (-hubWidth*.80f,radius*.96f),(-hubWidth*.48f,radius),
                        (hubWidth*.50f,radius),(hubWidth*.86f,radius*.965f),
                        (hubWidth,radius*.86f),(hubWidth,radius*.55f));
                    Lathe(model, 3, at, axis, pieces, (hubWidth*.81f,radius*.57f),(hubWidth*1.04f,radius*.54f),
                        (hubWidth*1.04f,radius*.47f),(hubWidth*.89f,radius*.42f),(hubWidth*.89f,0));
                    if (!low)
                    {
                        // Recessed dark centre behind the alloy spokes.
                        Lathe(model, 1, at, axis, 20, (hubWidth*.90f,radius*.405f),(hubWidth*.90f,0));
                        Lathe(model, 3, at, axis, 16, (hubWidth*.89f,radius*.25f),
                            (hubWidth*.96f,radius*.24f),(hubWidth*.96f,0));
                        for (int lug = 0; lug < 5; lug++)
                        {
                            var angle = lug * Mathf.PI * 2f / 5f;
                            var radial = new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle));
                            var origin = at + axis * (hubWidth*.935f);
                            Beam(model,3,origin + radial*radius*.235f,origin + radial*radius*.435f,
                                radius*.092f,radius*.092f);
                            Bolt(model, 3, at + axis * (hubWidth*.96f) +
                                new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle))*radius*.19f, axis, radius*.057f);
                        }
                        AddTireTread(model, at, side, radius, hubWidth);
                    }
                }
                Box(model, 1, new Vector3(0, underside+.18f, nose+.025f), new Vector3(width*1.84f,.17f,.17f), bevel: .035f);
                Box(model, 1, new Vector3(0, underside+.16f, back-.020f), new Vector3(width*1.82f,.155f,.15f), bevel: .031f);
                Box(model, 1, new Vector3(0, shoulder-.175f, nose-.010f), new Vector3(width*.99f,.20f,.083f), bevel: .022f);
                for (int j = 0; !low && j < 4; j++)
                    Box(model, 3, new Vector3(0, shoulder-.251f+j*.047f,nose+.036f), new Vector3(width*.93f,.011f,.015f));
                foreach (var side in new[] {-1f,1f})
                {
                    var lampX = side * width * .73f;
                    var lampY = shoulder - .145f;
                    Box(model, low ? 4 : 1, new Vector3(lampX,lampY,nose+.012f),
                        new Vector3(width*.42f,.151f,.08f), bevel: low ? 0 : .022f);
                    Box(model, 5, new Vector3(side*width*.78f,shoulder-.135f,back-.035f),
                        new Vector3(width*.26f,.19f,.082f), bevel: low ? 0 : .025f);
                    if (low) continue;
                    var lensZ = nose + .058f;
                    for (int lamp = 0; lamp < 2; lamp++)
                    {
                        var centre = new Vector3(lampX+(lamp-.5f)*width*.18f,lampY,lensZ);
                        Lathe(model,3,centre,Vector3.forward,16,(-.012f,.071f),(.007f,.067f),(.007f,.055f));
                        Lathe(model,4,centre,Vector3.forward,16,(0,.056f),(.014f,.048f),(.022f,0));
                    }
                    Box(model,4,new Vector3(side*width*.78f,shoulder-.17f,back-.079f),
                        new Vector3(width*.22f,.035f,.012f));
                    Box(model, 1, new Vector3(side*width*1.035f,shoulder+.13f,cabFront-.13f),
                        new Vector3(.25f,.135f,.21f), bevel: .026f);
                    Box(model, 3, new Vector3(side*width*1.055f,shoulder+.13f,cabFront-.24f),
                        new Vector3(.155f,.083f,.014f), bevel: .004f);
                    Beam(model,1,new Vector3(side*width*.85f,shoulder+.09f,cabFront-.15f),
                        new Vector3(side*width,shoulder+.13f,cabFront-.13f),.044f,.048f);
                }
                if (!low)
                {
                    Box(model, 3, new Vector3(0, underside+.20f,back-.107f), new Vector3(.26f,.108f,.022f), bevel: .004f);
                    Box(model, 3, new Vector3(0, underside+.20f,nose+.117f), new Vector3(.26f,.108f,.022f), bevel: .004f);
                }

                var label = "Built_Vehicle" + id + (low ? "_Distance" : "_Close");
                var renderer = InstallMesh(root, low ? "Modeled vehicle distance" : "Modeled vehicle close",
                    SaveMesh(model, label), paint, trim, rubber, steel, lens, tail);
                var window = InstallMesh(root, low ? "Modeled vehicle distance glazing" : "Modeled vehicle glazing",
                    SaveMesh(panes, label + "_Glazing"), low ? distantGlass : glass);
                window.shadowCastingMode = ShadowCastingMode.Off;
                if (!low) continue;
                var close = root.Find("Modeled vehicle close").GetComponent<MeshRenderer>();
                var closeGlass = root.Find("Modeled vehicle glazing").GetComponent<MeshRenderer>();
                DetailLods(root, close, renderer, closeGlass);
                var group = root.GetComponent<LODGroup>();
                var levelsLod = group.GetLODs();
                levelsLod[1].renderers = new Renderer[] { renderer, window };
                group.SetLODs(levelsLod);
                group.RecalculateBounds();
            }

            var track = wheelTracks.Max(point => Mathf.Abs(point.x));
            GroundOnSupports(root, terrain, new[] {new Vector3(-track,0,front), new Vector3(track,0,front),
                new Vector3(-track,0,rear), new Vector3(track,0,rear)}, root.name != "Car", pavement);
        }

        private static void BuildBodyDetails(MeshBuilder model, float w, float sill, float bottom,
            float front, float rear, float nose, float back, bool tall, bool engine)
        {
            // Stay inside the straight panels between the arches on passenger cars.
            float split = Mathf.Lerp(rear, front, .5f);
            float doorBack = tall ? rear + .09f : -.94f;
            float doorFront = tall ? front - .15f : front;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (w + .002f);
                float lower = bottom + .08f;
                float upper = sill - .124f;
                foreach (float z in new[] { doorBack, split, doorFront })
                {
                    if (tall && z == split) continue;
                    float start = tall ? upper - .19f : lower;
                    Box(model,1,new Vector3(x,(start+upper)*.5f,z),new Vector3(.008f,upper-start,.009f));
                    Beam(model,1,new Vector3(x,upper,z),new Vector3(side*(w-.055f),sill,z),.009f,.009f);
                    if (z == doorFront) continue;
                    float handle = z + .19f;
                    Box(model,1,new Vector3(x,sill-.17f,handle),new Vector3(.016f,.056f,.185f));
                    Box(model,3,new Vector3(x+side*.017f,sill-.164f,handle),new Vector3(.025f,.021f,.151f));
                }
                if (!tall)
                    Box(model,1,new Vector3(x,lower,0),new Vector3(.036f,.054f,1.91f));
                else
                    Box(model,4,new Vector3(x,sill-.30f,(nose+back)*.5f),
                        new Vector3(.012f,.087f,nose-back-.49f));
            }
            float intakeY = (bottom+.27f+sill-.29f)*.5f;
            float height = sill-bottom-.59f;
            Box(model,1,new Vector3(0,intakeY,nose+.012f),new Vector3(w*1.08f,height,.044f));
            int slats = engine ? 9 : tall ? 4 : 2;
            for (int i = 0; i < slats; i++)
                Box(model,3,new Vector3(0,intakeY+height*((i+.5f)/slats-.5f),nose+.037f),
                    new Vector3(w*1.02f,.012f,.014f));
            foreach (float side in new[] { -1f, 1f })
            {
                var lamp = new Vector3(side*w*.72f,intakeY,nose+.021f);
                Box(model,1,lamp,new Vector3(.23f,.12f,.058f));
                Box(model,4,lamp+Vector3.forward*.034f,new Vector3(.165f,.069f,.017f));
            }
        }

        private static void AddTireTread(MeshBuilder model, Vector3 at, float side, float radius, float halfWidth)
        {
            const int count = 36;
            const float step = 2f * Mathf.PI / count;
            for (int index = 0; index < count; index++)
            for (int row = -1; row <= 1; row++)
            {
                var angle = index * step + (row == 0 ? step*.5f : 0f);
                var shoulderOffset = Mathf.Abs(row)*step*.24f;
                var left = (row-.43f)*halfWidth*.48f;
                var right = (row+.43f)*halfWidth*.48f;
                Vector3 Point(float x, float around) => at + new Vector3(side*x,Mathf.Cos(around)*radius*1.013f,
                    Mathf.Sin(around)*radius*1.013f);
                VehiclePatch(model,2,Point(left,angle-shoulderOffset),Point(left,angle-shoulderOffset+step*.66f),
                    Point(right,angle+shoulderOffset+step*.66f),Point(right,angle+shoulderOffset),
                    new Vector3(0,Mathf.Cos(angle),Mathf.Sin(angle)));
            }
        }

        private static void VehiclePatch(MeshBuilder mesh, int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            Vector2 Uv(Vector3 point) => Mathf.Abs(normal.z) > .65f ? (Vector2)point :
                new Vector2(point.z, Mathf.Abs(normal.y) > .72f ? point.x : point.y);
            mesh.AddUVTri(mat, a,b,c,Uv(a),Uv(b),Uv(c),normal);
            mesh.AddUVTri(mat, a,c,d,Uv(a),Uv(c),Uv(d),normal);
        }

        private static void BuildVehicleCab(MeshBuilder model, MeshBuilder glass, bool low, float w,
            float baseY, float roof, float nose, float rear)
        {
            var lower = new[]
            {
                new Vector3(-w*.88f,baseY,nose),new Vector3(w*.88f,baseY,nose),
                new Vector3(w*.88f,baseY,rear),new Vector3(-w*.88f,baseY,rear),
            };
            var upper = new[]
            {
                new Vector3(-w*.72f,roof,nose-.35f),new Vector3(w*.72f,roof,nose-.35f),
                new Vector3(w*.74f,roof,rear+.17f),new Vector3(-w*.74f,roof,rear+.17f),
            };
            var outward = new[] {Vector3.forward,Vector3.right,Vector3.back,Vector3.left};
            var roofFront = upper[0].z;
            var roofBack = upper[3].z;
            Box(model,0,new Vector3(0,roof+.027f,(roofFront+roofBack)*.5f),
                new Vector3(w*1.54f,.109f,roofFront-roofBack+.079f),bevel:.045f);
            for (int side = 0; side < 4; side++)
            {
                var next = (side+1)%4;
                var a = lower[side];
                var b = lower[next];
                var c = upper[next];
                var d = upper[side];
                var n = outward[side];
                var insetA = Vector3.Lerp(Vector3.Lerp(a,b,.055f),Vector3.Lerp(d,c,.055f),.12f);
                var insetB = Vector3.Lerp(Vector3.Lerp(a,b,.945f),Vector3.Lerp(d,c,.945f),.12f);
                var insetC = Vector3.Lerp(Vector3.Lerp(a,b,.945f),Vector3.Lerp(d,c,.945f),.92f);
                var insetD = Vector3.Lerp(Vector3.Lerp(a,b,.055f),Vector3.Lerp(d,c,.055f),.92f);
                VehiclePatch(model,0,a,b,insetB,insetA,n);
                VehiclePatch(model,0,b,c,insetC,insetB,n);
                VehiclePatch(model,0,c,d,insetD,insetC,n);
                VehiclePatch(model,0,d,a,insetA,insetD,n);
                var normal = Vector3.Cross(insetB-insetA,insetD-insetA).normalized;
                if (Vector3.Dot(normal,n) < 0) normal = -normal;
                var centre = (insetA+insetB+insetC+insetD)*.25f;
                var paneA = Vector3.Lerp(insetA,centre,.047f);
                var paneB = Vector3.Lerp(insetB,centre,.047f);
                var paneC = Vector3.Lerp(insetC,centre,.047f);
                var paneD = Vector3.Lerp(insetD,centre,.047f);
                if (!low)
                {
                    VehiclePatch(model,1,insetA,insetB,paneB,paneA,n);
                    VehiclePatch(model,1,insetB,insetC,paneC,paneB,n);
                    VehiclePatch(model,1,insetC,insetD,paneD,paneC,n);
                    VehiclePatch(model,1,insetD,insetA,paneA,paneD,n);
                    if (side == 0)
                        for (var blade = 0; blade < 2; blade++)
                        {
                            var pivot = Vector3.Lerp(paneA,paneB,.27f+blade*.47f);
                            var tip = Vector3.Lerp(Vector3.Lerp(paneA,paneB,.43f+blade*.47f),
                                Vector3.Lerp(paneD,paneC,.43f+blade*.47f),.135f);
                            Beam(model,1,pivot+normal*.013f,tip+normal*.013f,.018f,.012f);
                        }
                }
                var depth = low ? Vector3.zero : normal*.003f;
                VehiclePatch(glass,0,(low ? insetA : paneA)-depth,(low ? insetB : paneB)-depth,
                    (low ? insetC : paneC)-depth,(low ? insetD : paneD)-depth,n);
                if (side % 2 == 1)
                    Beam(model,1,Vector3.Lerp(insetA,insetB,.50f)+n*.005f,
                        Vector3.Lerp(insetD,insetC,.50f)+n*.005f,.045f,.042f);
            }
            if (low) return;
            var mid = Mathf.Lerp(rear,nose,.44f);
            foreach (var side in new[] {-1f,1f})
            {
                Box(model,1,new Vector3(side*w*.40f,baseY+.055f,mid+.04f),new Vector3(w*.61f,.115f,.39f),bevel:.035f);
                Box(model,1,new Vector3(side*w*.40f,baseY+.24f,mid-.15f),new Vector3(w*.61f,.46f,.108f),
                    Quaternion.Euler(-12,0,0),bevel:.037f);
                Box(model,1,new Vector3(side*w*.40f,baseY+.53f,mid-.19f),new Vector3(.215f,.139f,.10f),bevel:.024f);
            }
            Box(model,1,new Vector3(0,baseY+.11f,nose-.34f),new Vector3(w*1.50f,.22f,.29f),bevel:.035f);
            var hub = new Vector3(-w*.43f,baseY+.307f,nose-.56f);
            var axis = new Vector3(0,.38f,-.93f).normalized;
            Beam(model,1,new Vector3(hub.x,baseY+.15f,nose-.39f),hub,.064f,.064f);
            Lathe(model,1,hub,axis,12,(-.028f,.065f),(.04f,.055f),(.04f,0));
            var spokeCentre = hub + axis*.018f;
            foreach (var dir in new[] {Vector3.left,Vector3.right,Vector3.Cross(Vector3.right,axis).normalized * -1f})
                Beam(model,1,spokeCentre,spokeCentre+dir*.148f,.034f,.025f);
            Box(model,1,new Vector3(0,baseY+.085f,mid+.22f),new Vector3(.21f,.162f,.68f),bevel:.019f);
            var mirror = new Vector3(0,roof-.123f,nose-.41f);
            Beam(model,1,mirror,mirror+new Vector3(0,.11f,.081f),.022f,.022f);
            Box(model,1,mirror,new Vector3(.228f,.073f,.033f));
            Box(model,3,mirror-Vector3.forward*.018f,new Vector3(.209f,.057f,.006f));
            Lathe(model,1,hub,axis,18,
                (0,.164f),(.027f,.17f),(.036f,.157f),(.036f,.134f),(.007f,.133f),(0,.164f));
        }

        private static Mesh BakeTent(bool low)
        {
            var tent = new MeshBuilder(3);
            var rings = low ? new[] { -1.71f, 0f, 1.71f } : new[] {-1.74f,-1.54f,-.92f,0f,.92f,1.54f,1.74f};
            var segments = low ? 6 : 14;
            Vector3 Arc(float z, float t, float expansion = 0)
            {
                var angle = t * Mathf.PI;
                var fullness = 1f - .13f * Mathf.Pow(Mathf.Abs(z)/1.74f, 2.6f);
                var seam = .017f * Mathf.Cos(z * 7f) * Mathf.Sin(angle * 5f);
                return new Vector3(Mathf.Cos(angle) * (1.36f * fullness + expansion),
                    -.10f + Mathf.Pow(Mathf.Max(0f,Mathf.Sin(angle)),.82f) * (1.87f * fullness + expansion) + seam,
                    z);
            }
            void Panel(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal,
                Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                tent.AddUVTri(mat,a,b,c,ua,ub,uc,normal);
                tent.AddUVTri(mat,a,c,d,ua,uc,ud,normal);
            }

            for (int row = 1; row < rings.Length; row++)
            for (int segment = 0; segment < segments; segment++)
            {
                var u = segment/(float)segments;
                var next = (segment+1f)/segments;
                var za = rings[row-1];
                var zb = rings[row];
                var a = Arc(za,u);
                var b = Arc(zb,u);
                var c = Arc(zb,next);
                var d = Arc(za,next);
                bool skirt = segment == 0 || segment == segments-1;
                Panel(skirt ? 2 : 0,a,b,c,d,new Vector3((a.x+d.x)*.5f,(a.y+d.y)*.5f+.15f,0),
                    new Vector2(za,u*4f),new Vector2(zb,u*4f),new Vector2(zb,next*4f),new Vector2(za,next*4f));
            }

            foreach (var end in new[] {-1f,1f})
            {
                var z = end * rings[^1];
                for (int segment = 0; segment < segments; segment++)
                {
                    var a = Arc(z,segment/(float)segments);
                    var b = Arc(z,(segment+1f)/segments);
                    var bottomA = new Vector3(a.x,-.11f,z);
                    var bottomB = new Vector3(b.x,-.11f,z);
                    const int material = 0;
                    if ((a-bottomA).sqrMagnitude > .0002f)
                        tent.AddUVTri(material,a,b,bottomA,(Vector2)a,(Vector2)b,(Vector2)bottomA,Vector3.forward*end);
                    if ((b-bottomB).sqrMagnitude > .0002f)
                        tent.AddUVTri(material,b,bottomB,bottomA,(Vector2)b,(Vector2)bottomB,(Vector2)bottomA,Vector3.forward*end);
                }
                if (low) continue;
                if (end > 0) AddTentEntrance(tent, z);
                var border = Enumerable.Range(0,15).Select(j => Arc(z + end*.009f,j/14f,.012f)).ToArray();
                Cable(tent,1,.016f,border);
            }
            if (!low)
            {
                foreach (var side in new[] {-1f,1f})
                foreach (var end in new[] {-1f,1f})
                {
                    float t = side > 0 ? .18f : .82f;
                    var upper = Arc(end*1.54f,t,.026f);
                    var outside = Vector3.right*side;
                    var left = Arc(end*1.54f,t-.043f,.018f);
                    var right = Arc(end*1.54f,t+.043f,.018f);
                    Panel(1,Arc(end*1.72f,t,.018f),left,Arc(end*1.27f,t,.018f),right,
                        outside,Vector2.left*.21f,Vector2.up*.19f,Vector2.right*.21f,Vector2.down*.19f);
                    Cable(tent,2,.019f,upper-Vector3.forward*.05f,upper+Vector3.forward*.05f);
                    var peg = new Vector3(side*1.85f,.01f,end*2.18f);
                    Cable(tent,1,.008f,upper,peg+Vector3.up*.105f);
                    Box(tent,2,peg,new Vector3(.031f,.25f,.034f),Quaternion.Euler(17f,end*30f,side*17f),bevel:.006f);
                }
                // A tensioned rain flap above each mesh vent, following the canopy rings.
                foreach (float side in new[] {-1f,1f})
                {
                    Vector3 Skin(float z,float t,float lift) => Arc(z,side > 0 ? t : 1f-t,lift);
                    for (int section = -1; section < 1; section++)
                    {
                        float a = section*.74f, b = a+.74f;
                        void Strip(int mat, float u, float v, float lower, float upper)
                        {
                            Panel(mat,Skin(a,u,lower),Skin(b,u,lower),Skin(b,v,upper),Skin(a,v,upper),
                                Vector3.right*side,new Vector2(a,0),new Vector2(b,0),
                                new Vector2(b,.34f),new Vector2(a,.34f));
                        }
                        Strip(2,.145f,.212f,.022f,.023f);
                        Strip(1,.184f,.241f,.136f,.009f);
                    }
                    foreach (float z in new[] {-.74f,.74f})
                    {
                        var tip = Skin(z,.184f,.136f);
                        tent.AddUVTri(1,tip,Skin(z,.184f,.012f),Skin(z,.241f,.009f),
                            Vector2.zero,Vector2.right*.136f,Vector2.up*.32f,Vector3.forward*z);
                    }
                }
                foreach (var at in new[] {-1.52f,.92f})
                {
                    var strip = Enumerable.Range(0,15).Select(j => Arc(at,j/14f,.019f)).ToArray();
                    Cable(tent,1,.013f,strip);
                }
            }
            Box(tent,2,new Vector3(0,-.105f,0),new Vector3(2.33f,.033f,3.42f));
            var mesh = SaveMesh(tent,low ? "Built_Tent_Distance" : "Built_Tent_Close");
            var points = mesh.vertices;
            var normals = mesh.normals;
            foreach (var index in mesh.GetIndices(0))
            {
                if (Mathf.Abs(normals[index].z) > .75f) continue;
                var point = points[index];
                normals[index] = new Vector3(point.x/1.85f,(point.y+.10f)/3.50f,point.z*.063f).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            return mesh;
        }

        private static void PlaceTent(Transform tent, Terrain terrain, Mesh close, Mesh distant,
            Material canvas, Material seam, Material trim)
        {
            foreach (var name in new[] {"Body","Entrance","Rainfly ridge tape"})
                if (tent.Find(name) is Transform part && part.TryGetComponent<MeshRenderer>(out var old)) old.enabled = false;
            var detail = InstallMesh(tent,"Modeled canvas close",close,canvas,seam,trim);
            var far = InstallMesh(tent,"Modeled canvas distance",distant,canvas,seam,trim);
            DetailLods(tent,detail,far);
            GroundOnSupports(tent,terrain,new[] {new Vector3(-1.13f,0,1.50f),new Vector3(1.13f,0,1.50f),
                new Vector3(-1.13f,0,-1.50f),new Vector3(1.13f,0,-1.50f)},false);
        }

        private static void RefineBridge(Transform bridge, Terrain terrain, Material timber, Material hardware)
        {
            var deck = bridge.Find("Deck");
            if (!deck || !deck.TryGetComponent<MeshRenderer>(out var deckRenderer)) return;
            var position = deck.localPosition;
            var size = deck.localScale;
            if (Mathf.Min(size.x,size.y,size.z) <= 0f) return;
            var boards = new MeshBuilder(2);
            var thickness = Mathf.Min(.072f,size.y*.30f);
            var top = position.y + size.y*.5f;
            var count = Mathf.CeilToInt(size.z/.31f);
            var pitch = size.z/count;
            for (int plank = 0; plank < count; plank++)
            {
                var z = position.z - size.z*.5f + pitch*(plank+.5f);
                var offset = .004f * Mathf.Sin(plank*1.73f);
                Box(boards,0,new Vector3(position.x+offset,top-thickness*.5f,z),
                    new Vector3(size.x-.012f,thickness,pitch-.012f),bevel:.006f,uvScale:.70f);
                if (plank%3 != 0) continue;
                foreach (var side in new[] {-1f,1f})
                    Bolt(boards,1,new Vector3(position.x+side*size.x*.43f,top-.004f,z),Vector3.up,.012f);
            }
            Box(boards,0,position-Vector3.up*(thickness*.5f),
                new Vector3(size.x-.022f,size.y-thickness,size.z-.018f),uvScale:.70f);
            foreach (var post in bridge.Cast<Transform>().Where(part => part.name == "Post"))
            {
                var foot = post.localPosition - Vector3.up*post.localScale.y*.48f;
                Box(boards,1,foot+Vector3.up*.065f,new Vector3(.23f,.12f,.22f),bevel:.008f);
                Bolt(boards,1,post.localPosition+Vector3.right*Mathf.Sign(post.localPosition.x)*.098f,
                    Vector3.right*Mathf.Sign(post.localPosition.x),.027f);
            }
            foreach (var pier in bridge.Cast<Transform>().Where(part => part.name == "Pier"))
            {
                var center = pier.position;
                var ground = TerrainHeight(terrain, center);
                var bottom = center.y - Mathf.Abs(pier.lossyScale.y);
                var extension = bottom-ground;
                if (extension <= .04f || extension > 10f) continue;
                var foot = bridge.InverseTransformPoint(new Vector3(center.x,ground-.09f,center.z));
                Lathe(boards,1,foot,Vector3.up,10,(0,0),(0,.35f),(extension+.16f,.35f),(extension+.16f,0));
            }

            var original = deckRenderer.sharedMaterial;
            var near = InstallMesh(bridge,"Modeled bridge deck",SaveMesh(boards,"Built_Deck_"+bridge.name),timber,hardware);
            if (!bridge.TryGetComponent<LODGroup>(out var group))
            {
                group = bridge.gameObject.AddComponent<LODGroup>();
                var fixedParts = bridge.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer != near &&
                    renderer != deckRenderer && renderer.enabled).Cast<Renderer>().ToArray();
                group.SetLODs(new[] {new LOD(.09f,fixedParts.Append(near).ToArray()),
                    new LOD(.001f,fixedParts.Append(deckRenderer).ToArray())});
            }
            else
            {
                var lods = group.GetLODs();
                lods[0].renderers = lods[0].renderers.Where(renderer => renderer && renderer != deckRenderer && renderer != near)
                    .Append(near).ToArray();
                group.SetLODs(lods);
            }
            deckRenderer.sharedMaterial = timber ? timber : original;
            group.RecalculateBounds();
        }

        private static int ClearGroundCoverUnderModels(Terrain terrain, Transform[] vehicles, Transform[] tents)
        {
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            var grid = new Vector2(data.size.x/data.detailWidth, data.size.z/data.detailHeight);
            var cells = new HashSet<Vector2Int>();
            void AddFootprint(Transform node, MeshRenderer model, bool tent)
            {
                var bounds = model.bounds;
                var shape = model.GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector2Int Cell(Vector3 point) =>
                    new Vector2Int(Mathf.FloorToInt((point.x-origin.x)/grid.x), Mathf.FloorToInt((point.z-origin.z)/grid.y));
                var minimum = Cell(bounds.min);
                var maximum = Cell(bounds.max);
                for (var z = Mathf.Max(minimum.y,0); z <= Mathf.Min(maximum.y,data.detailHeight-1); z++)
                for (var x = Mathf.Max(minimum.x,0); x <= Mathf.Min(maximum.x,data.detailWidth-1); x++)
                {
                    var position = new Vector3(origin.x+(x+.5f)*grid.x,node.position.y,origin.z+(z+.5f)*grid.y);
                    var local = node.InverseTransformPoint(position);
                    var margin = Mathf.Min(grid.x,grid.y)*.35f;
                    var width = tent ? 1.24f : Mathf.Min(1.26f,shape.extents.x);
                    var length = tent ? 1.65f : shape.extents.z*.95f;
                    if (Mathf.Abs(local.x-shape.center.x) <= width+margin &&
                        Mathf.Abs(local.z-shape.center.z) <= length+margin)
                        cells.Add(new Vector2Int(x,z));
                }
            }
            foreach (var model in vehicles)
                AddFootprint(model,model.Find("Modeled vehicle close").GetComponent<MeshRenderer>(),false);
            foreach (var model in tents)
                AddFootprint(model,model.Find("Modeled canvas close").GetComponent<MeshRenderer>(),true);
            var paved = new[] {"Emergency asphalt apron", "Fuel and retail asphalt", "Motel driveway and courtyard paving"}
                .Select(ModelNode).Select(part => part.GetComponent<MeshRenderer>().bounds).ToArray();
            foreach (var lot in paved)
            {
                var x0 = Mathf.Max(0,Mathf.CeilToInt((lot.min.x-origin.x)/grid.x));
                var z0 = Mathf.Max(0,Mathf.CeilToInt((lot.min.z-origin.z)/grid.y));
                var x1 = Mathf.Min(data.detailWidth,Mathf.FloorToInt((lot.max.x-origin.x)/grid.x));
                var z1 = Mathf.Min(data.detailHeight,Mathf.FloorToInt((lot.max.z-origin.z)/grid.y));
                for (var z = z0; z < z1; z++)
                for (var x = x0; x < x1; x++)
                    cells.Add(new Vector2Int(x,z));
            }
            var rocks = Array.FindIndex(data.treePrototypes, prototype => prototype.prefab.name == "Rock_Boulder");
            if (rocks >= 0)
            {
                var instances = data.treeInstances;
                var kept = instances.Where(instance =>
                {
                    if (instance.prototypeIndex != rocks) return true;
                    var world = origin + Vector3.Scale(instance.position,data.size);
                    return !paved.Any(lot => world.x > lot.min.x && world.x < lot.max.x &&
                        world.z > lot.min.z && world.z < lot.max.z);
                }).ToArray();
                if (instances.Length != kept.Length) data.SetTreeInstances(kept,false);
                Debug.Log($"BUILT PAVEMENT: {instances.Length-kept.Length} terrain boulders cleared from three paved lots.");
            }
            for (var layer = 0; layer < data.detailPrototypes.Length; layer++)
            {
                var map = data.GetDetailLayer(0,0,data.detailWidth,data.detailHeight,layer);
                var changed = false;
                foreach (var cell in cells)
                {
                    if (map[cell.y,cell.x] == 0) continue;
                    map[cell.y,cell.x] = 0;
                    changed = true;
                }
                if (changed) data.SetDetailLayer(0,0,layer,map);
            }
            EditorUtility.SetDirty(data);
            return cells.Count;
        }

        private static int RefineRectangularParts(MeshFilter[] scope, Transform[] vehicles, Transform[] tents)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var primitive = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            var cache = new Dictionary<Vector3Int, Mesh>();
            int count = 0;
            foreach (var filter in scope)
            {
                if (filter.sharedMesh && filter.sharedMesh.name.StartsWith("Built_Edges_", StringComparison.Ordinal))
                {
                    count++;
                    continue;
                }
                if (filter.sharedMesh != primitive || !filter.TryGetComponent<MeshRenderer>(out var renderer) ||
                    !renderer.enabled || !renderer.sharedMaterial || renderer.sharedMaterial.renderQueue >= (int)RenderQueue.Transparent)
                    continue;
                var part = filter.transform;
                if (vehicles.Any(part.IsChildOf) || tents.Any(part.IsChildOf)) continue;
                var name = part.name.ToLowerInvariant();
                if (!(name.Contains("frame") || name.Contains("sill") || name.Contains("threshold") ||
                    name.Contains("rail") || name.Contains("fascia") || name.Contains("crate") ||
                    name.Contains("barricade") || name.Contains("supply case") || name.Contains("reinforced lid") ||
                    name.Contains("case latch") || name.Contains("stringer") || name.Contains("footing") ||
                    name.Contains("gable") || name.Contains("shutter") || name.Contains("jamb") ||
                    name.Contains("soffit") || name is "post" or "top" or "bencha" or "benchb" or "board")) continue;
                if (name.Contains("grass") || name.Contains("terrain") || name.Contains("trail") ||
                    name.Contains("glazing") || name.Contains("glass") || name.Contains("portal") ||
                    name.Contains("window view") || name.Contains("screen")) continue;
                var size = part.lossyScale;
                size = new Vector3(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));
                if (Mathf.Min(size.x,size.y,size.z) < .025f) continue;
                var key = Vector3Int.Max(Vector3Int.one, Vector3Int.RoundToInt(size*20f));
                if (!cache.TryGetValue(key,out var mesh))
                {
                    var dimensions = (Vector3)key/20f;
                    var model = new MeshBuilder(1);
                    var radius = Mathf.Min(.023f,Mathf.Min(dimensions.x,dimensions.y,dimensions.z)*.135f);
                    Box(model,0,Vector3.zero,dimensions,bevel:radius,uvScale:1f);
                    mesh = model.Fill(LWAssets.MeshAsset($"Built_Edges_{key.x}_{key.y}_{key.z}"));
                    var vertices = mesh.vertices;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var v = vertices[i];
                        vertices[i] = new Vector3(v.x/dimensions.x,v.y/dimensions.y,v.z/dimensions.z);
                    }
                    mesh.vertices = vertices;
                    // Preserve the source cube's UV frequency for painted and repeating trim.
                    var uv = mesh.uv;
                    var normals = mesh.normals;
                    for (int i = 0; i < uv.Length; i++)
                    {
                        var normal = normals[i];
                        var width = Mathf.Abs(normal.z) > .75f ? dimensions.x :
                            Mathf.Abs(normal.x) > .75f ? dimensions.z : Mathf.Max(dimensions.x,dimensions.z);
                        var height = Mathf.Abs(normal.y) > .75f ? dimensions.z : dimensions.y;
                        uv[i] = new Vector2(uv[i].x/width,uv[i].y/height);
                    }
                    mesh.uv = uv;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    mesh.RecalculateTangents();
                    cache.Add(key,mesh);
                }
                filter.sharedMesh = mesh;
                count++;
            }
            return count;
        }

        private static int RefineFoundations(Transform[] approaches, Terrain terrain, Material stone)
        {
            var count = 0;
            for (var index = 0; index < approaches.Length; index++)
            {
                var approach = approaches[index];
                var supports = new MeshBuilder(1);
                var root = approach;
                var positions = new List<Vector3>();
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (part.name == "Watchtower_Concrete")
                        part.sharedMaterial = stone;
                    var n = part.name.ToLowerInvariant();
                    if (!part.enabled || !(n.Contains("footing") || n.Contains("pedestal") ||
                        n.Contains("concrete pad") || n.Contains("foundation") || n.Contains("tower leg"))) continue;
                    var bounds = part.bounds;
                    if (Mathf.Max(bounds.size.x,bounds.size.z) > 3f) continue;
                    var center = bounds.center;
                    var y = TerrainHeight(terrain,center);
                    var bottom = bounds.min.y;
                    if (bottom < y-.2f || bottom > y+3f ||
                        positions.Any(point => (new Vector2(point.x-center.x,point.z-center.z)).sqrMagnitude < .18f)) continue;
                    positions.Add(center);
                    var width = new Vector2(Mathf.Clamp(bounds.size.x+.16f,.52f,2.3f),
                        Mathf.Clamp(bounds.size.z+.16f,.52f,2.3f));
                    var min = y;
                    foreach (var x in new[] {-1f,1f})
                    foreach (var z in new[] {-1f,1f})
                        min = Mathf.Min(min,TerrainHeight(terrain,center+new Vector3(x*width.x*.5f,0,z*width.y*.5f)));
                    var height = Mathf.Max(.18f,bottom-min+.13f);
                    var footing = new Vector3(center.x,bottom-height*.5f+.022f,center.z);
                    var local = approach.InverseTransformPoint(footing);
                    var localYaw = Quaternion.Inverse(approach.rotation);
                    Box(supports,0,local,new Vector3(width.x,height,width.y),localYaw,bevel:.028f,uvScale:1.4f);
                    count++;
                }
                if (positions.Count == 0) continue;
                InstallMesh(approach,"Terrain seated plinths",SaveMesh(supports,"Built_TowerPlinths_"+index),stone);
            }
            return count;
        }

        private static int RefineBuildingEnvelope(ReserveQualityUpgrade.Surface timber,
            ReserveQualityUpgrade.Surface metal, Material zinc, Material concrete)
        {
            var shells = new[]
            {
                (Root: "Emergency apparatus hall with three bays", Surface: "Roof slab", Parapet: true),
                (Root: "Convenience store", Surface: "Retail shell", Parapet: true),
                (Root: "Fuel canopy and two pump islands", Surface: "Flat steel canopy", Parapet: false),
            };
            foreach (var shell in shells)
            {
                var house = ModelNode(shell.Root);
                var roof = house.Find(shell.Surface);
                var finish = roof.GetComponent<MeshRenderer>();
                var dimensions = roof.localScale;
                var center = roof.localPosition;
                var width = dimensions.x;
                var length = dimensions.z;
                var top = center.y + dimensions.y * .5f;
                var edges = new MeshBuilder(2);
                foreach (float side in new[] {-1f,1f})
                {
                    var x = center.x + side * (width * .5f - .05f);
                    var z = center.z + side * (length * .5f - .05f);
                    var edgeHeight = top + (shell.Parapet ? .108f : .029f);
                    Box(edges,0,new Vector3(x,edgeHeight,center.z),new Vector3(.17f,.087f,length-.14f),bevel:.013f);
                    Box(edges,0,new Vector3(center.x,edgeHeight,z),new Vector3(width,.087f,.17f),bevel:.013f);
                    if (!shell.Parapet) continue;
                    // Place the rear downspouts outside the facade and leave the access bays clear.
                    var down = center.z - length * .5f - .063f;
                    var downX = center.x + side * (width*.5f-.38f);
                    var bottom = Mathf.Max(.35f, center.y - dimensions.y*.5f + .42f);
                    if (shell.Surface == "Roof slab") bottom = .43f;
                    if (edgeHeight - bottom < 1.2f) continue;
                    Cable(edges,0,.061f,new Vector3(downX,edgeHeight-.08f,down+.075f),
                        new Vector3(downX,edgeHeight-.31f,down-.065f),
                        new Vector3(downX,bottom+.16f,down-.065f),
                        new Vector3(downX,bottom,down-.23f));
                    for (var y = bottom+.45f; y < edgeHeight-.45f; y += 1.55f)
                        Box(edges,0,new Vector3(downX,y,down-.028f),new Vector3(.17f,.045f,.15f),bevel:.009f);
                    Box(edges,1,new Vector3(downX,.145f,down-.21f),new Vector3(.35f,.20f,.49f),bevel:.024f);
                }

                var original = finish.sharedMaterial;
                var name = "Envelope_" + shell.Surface.Replace(" ","");
                var surfaceMaterial = LitSurface(name,original.color,.35f,metal,.31f,false);
                if (original.mainTexture)
                {
                    surfaceMaterial.mainTexture=original.mainTexture;
                    surfaceMaterial.mainTextureScale=original.mainTextureScale;
                }
                finish.sharedMaterial=surfaceMaterial;
                AddBuildingDetailLevel(house,"Roof drainage and flashing",edges,"Built_"+name,zinc,concrete);
            }

            var motel = ModelNode("Three motel wings");
            var motelDetails = motel.Find("Roadside architectural details");
            if (motelDetails && motelDetails.TryGetComponent<MeshRenderer>(out var facade) && facade.sharedMaterials.Length > 0)
            {
                var materials = facade.sharedMaterials;
                var oldTimber = materials[0];
                var facadeTimber = LitSurface("MotelWeatheredCedar",oldTimber.color,.24f,timber,.52f);
                facadeTimber.mainTextureScale = new Vector2(.93f,1.18f);
                materials[0] = facadeTimber;
                facade.sharedMaterials = materials;
            }
            var cladding = new Dictionary<Material, Material>();
            foreach (var renderer in motel.GetComponentsInChildren<MeshRenderer>())
            {
                var name = renderer.name.ToLowerInvariant();
                if (!renderer.enabled || !(name.Contains("siding") || name.Contains("cladding") ||
                    name.Contains("wall") || name.Contains("soffit")) || !renderer.sharedMaterial) continue;
                var original = renderer.sharedMaterial;
                if (!cladding.TryGetValue(original,out var color))
                {
                    color=LitSurface("MotelCladding_"+original.name,original.color,.26f,timber,.46f,!original.mainTexture);
                    if (original.mainTexture)
                    {
                        color.mainTexture = original.mainTexture;
                        color.mainTextureScale = original.mainTextureScale;
                    }
                    cladding.Add(original,color);
                }
                renderer.sharedMaterial=color;
            }
            return shells.Length + (motelDetails || cladding.Count > 0 ? 1 : 0);
        }

        private static void AddBuildingDetailLevel(Transform root, string label, MeshBuilder model, string asset,
            params Material[] materials)
        {
            var renderer = InstallMesh(root,label,SaveMesh(model,asset),materials);
            if (!root.TryGetComponent<LODGroup>(out var group)) return;
            var levels = group.GetLODs();
            levels[0].renderers = levels[0].renderers.Where(item => item && item != renderer).Append(renderer).ToArray();
            group.SetLODs(levels);
            group.RecalculateBounds();
        }

        private static int RefineFireRings(Transform camps, Terrain terrain,
            ReserveQualityUpgrade.Surface gravel, Material charcoal)
        {
            var ash = LitSurface("FireAsh",new Color(.26f,.242f,.219f),.17f,gravel,.48f);
            var stone = LitSurface("FireRingStone",new Color(.57f,.54f,.48f),.22f,gravel,.64f);
            var fires = camps.GetComponentsInChildren<Transform>().Where(part => part.name == "Campfire").ToArray();
            var sample = new MeshBuilder(3);
            Lathe(sample,0,Vector3.zero,Vector3.up,16,(-.04f,0),(-.04f,.64f),(.022f,.63f),(.036f,0));
            for (int i = 0; i < 10; i++)
            {
                var a = i*Mathf.PI*2f/10f;
                var offset = .024f*Mathf.Sin(i*2.3f);
                var point = new Vector3(Mathf.Cos(a)*(.63f+offset),.083f,Mathf.Sin(a)*(.63f+offset));
                Box(sample,1,point,new Vector3(.30f+.065f*Mathf.Cos(i*1.3f),.19f+offset,.255f),
                    Quaternion.Euler(13f*Mathf.Sin(i),i*47.7f,9f*Mathf.Cos(i)),bevel:.061f,uvScale:1.2f);
            }
            for (var i = 0; i < 4; i++)
            {
                var axis = Quaternion.Euler(2f,i*49f,0)*Vector3.forward;
                var center = new Vector3(.04f*i-.08f,.08f+i*.037f,-.065f*i);
                Lathe(sample,2,center-axis*.285f,axis,8,(0,0),(0,.066f),(.052f,.083f),
                    (.47f,.078f),(.57f,.058f),(.57f,0));
            }
            var mesh = SaveMesh(sample,"Built_FirePit");
            foreach (var fire in fires)
            {
                foreach (var child in fire.Cast<Transform>().Where(child => child.name is "Stone" or "Log"))
                    if (child.TryGetComponent<MeshRenderer>(out var old)) old.enabled = false;
                var p = fire.position;
                p.y = TerrainHeight(terrain,p);
                fire.position = p;
                InstallMesh(fire,"Fieldstone and ash hearth",mesh,ash,stone,charcoal);
            }
            return fires.Length;
        }
    }
}
