using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    internal partial class LWProps
    {
        private Material roadsideCream, roadsideBlue, pumpRed;

        public static void InstallAmericanRoadside()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var eye = north.Find("Perimeter binoculars/South binoculars").GetComponent<TowerBinocularMount>().View.position;
            var hub = GameObject.Find("CentralHub").transform;
            var northRiver = GameObject.Find("River_North").transform;
            var southRiver = GameObject.Find("River_South").transform;
            if (hub.parent.Find("American roadside corridor")) throw new InvalidOperationException("Roadside corridor already installed.");
            var sampler = new LWTerrain(new LWSettings {
                size = (int)terrain.terrainData.size.x, height = terrain.terrainData.size.y,
                heightmapResolution = terrain.terrainData.heightmapResolution, compactReserve = true
            });
            var main = LWLayout.BuildRoads(sampler.S).Single(path => path.name == "Road_Main");
            var road = new SampledPath();
            sampler.SamplePath(main, road, 1f);
            var origin = terrain.GetPosition();
            Vector3 World(Vector2 uv) => origin + new Vector3(uv.x * sampler.S, 0, uv.y * sampler.S);
            var roadPoints = road.p.Select(World).ToArray();
            var roadCenter = origin + new Vector3(LWLayout.Hub.x * sampler.S, 0, LWLayout.Hub.y * sampler.S + LWLayout.HubRoadOffsetM);
            float Ground(Vector3 point) => terrain.SampleHeight(point) + origin.y;
            Vector3 AlongRoad(float x)
            {
                var point = roadPoints.OrderBy(p => Mathf.Abs(p.x - x)).First();
                return new Vector3(x, Ground(point), point.z);
            }
            var riverBounds = northRiver.GetComponent<Renderer>().bounds;
            riverBounds.Encapsulate(southRiver.GetComponent<Renderer>().bounds);
            Debug.Log($"ROADSIDE PLAN: main road {roadCenter:F1}; rivers around {riverBounds.center:F1}; North lookout {eye:F1}.");

            var props = new LWProps(terrain, sampler, 7402);
            Vector3[] lots = null;
            var best = float.NegativeInfinity;
            Physics.SyncTransforms();
            for (var offset = -283f; offset <= 15f; offset += 12f)
            {
                var row = new[] { AlongRoad(roadCenter.x + offset), AlongRoad(roadCenter.x + offset + 100f),
                    AlongRoad(roadCenter.x + offset + 203f) };
                var score = float.MaxValue;
                for (var i = 0; i < row.Length; i++)
                {
                    var lot = row[i];
                    var points = LotSightTargets(i).Select(mark => lot + mark);
                    var obstructionCount = 0;
                    foreach (var point in points)
                    {
                        score = Mathf.Min(score, TerrainClearance(terrain, eye, point));
                        if (Physics.Linecast(eye, point, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            && !(hit.collider is TerrainCollider)) obstructionCount++;
                    }
                    score -= obstructionCount * 1.7f;
                    score -= .28f * Mathf.Abs(Ground(lot + Vector3.back * 70f) - lot.y);
                }
                if (score <= best) continue;
                best = score;
                lots = row;
            }
            if (lots == null || best < -50f) throw new InvalidOperationException($"Could not locate a visible main road stretch: score {best:F2}.");
            Debug.Log($"ROADSIDE PLAN: west to east lot centers {string.Join(" / ", lots.Select(lot => lot.ToString("F1")))}.");
            GradeRoadside(terrain, lots);

            LWAssets.Begin();
            props.roadsideCream = LWAssets.Mat("Roadside_Stucco", new Color(.71f, .61f, .47f), .12f);
            props.roadsideBlue = LWAssets.Mat("Roadside_Navy", new Color(.075f, .22f, .30f), .36f);
            props.pumpRed = LWAssets.Mat("Roadside_Enamel", new Color(.69f, .18f, .12f), .43f);
            var section = new GameObject("American roadside corridor").transform;
            section.SetParent(hub.parent, false);
            var emergency = props.NodeAtWorld(section, "01 Emergency Services Base", lots[0], 0);
            var fuel = props.NodeAtWorld(section, "02 Gas Station and Convenience Store", lots[1], 0);
            var motel = props.NodeAtWorld(section, "03 Two-Story Motel", lots[2], 0);
            props.EmergencyLot(emergency);
            props.FuelLot(fuel);
            props.MotelLot(motel);
            foreach (Transform lot in section) lot.position = lots[lot.GetSiblingIndex()];
            var targets = lots.SelectMany((lot, index) => LotSightTargets(index).Select(mark => lot + mark)).ToArray();
            var moved = RemoveObstructions(terrain, eye, targets, lots);
            var keyTargets = new[] {
                emergency.TransformPoint(new Vector3(0, 11.2f, -42f)),
                fuel.TransformPoint(new Vector3(-7f, 1.7f, -20f)),
                fuel.TransformPoint(new Vector3(-22f, 2.5f, -44f)),
                motel.TransformPoint(new Vector3(0, 4f, -55f))
            };
            Physics.SyncTransforms();
            foreach (var target in keyTargets)
            {
                var clearance = TerrainClearance(terrain, eye, target);
                if (clearance < .04f) throw new InvalidOperationException($"Terrain hides a roadside feature at {target:F1}: {clearance:F2}.");
                if (Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    Debug.Log($"ROADSIDE VISIBILITY: target {target:F1} first meets {hit.collider.name} {Vector3.Distance(hit.point, target):F1} m before the target.");
            }
            MarkStatic(section.gameObject);
            EditorUtility.SetDirty(terrain.terrainData);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save roadside scene.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            Debug.Log($"ROADSIDE COMPLETE: four lookout targets verified, {moved:N0} trees shifted outside lots and viewing lanes.");
        }

        private static IEnumerable<Vector3> LotSightTargets(int lot)
        {
            if (lot == 0)
            {
                yield return new Vector3(0, 11.2f, -42f);
                for (var x = -30; x <= 30; x += 5)
                {
                    yield return new Vector3(x, 1.6f, -18f);
                    yield return new Vector3(x, 1.9f, -29f);
                }
            }
            else if (lot == 1)
            {
                for (var x = -32; x <= 32; x += 4)
                    yield return new Vector3(x, 1.65f, -18f);
                for (var x = -26; x <= 18; x += 4)
                    yield return new Vector3(x, 2.55f, -44f);
            }
            else
            {
                for (var x = -30; x <= 30; x += 5)
                {
                    yield return new Vector3(x, 1.1f, -20f);
                    if (Mathf.Abs(x) <= 25) yield return new Vector3(x, 2.4f, -54f);
                }
            }
        }

        private static float TerrainClearance(Terrain terrain, Vector3 eye, Vector3 target)
        {
            var clearance = float.MaxValue;
            var samples = Mathf.CeilToInt(Vector3.Distance(eye, target) / 2f);
            for (var i = 1; i < samples; i++)
            {
                var sample = Vector3.Lerp(eye, target, i / (float)samples);
                clearance = Mathf.Min(clearance, sample.y - terrain.GetPosition().y - terrain.SampleHeight(sample));
            }
            return clearance;
        }

        private static void GradeRoadside(Terrain terrain, Vector3[] lots)
        {
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            var resolution = data.heightmapResolution;
            var unit = data.size.x / (resolution - 1);
            var heights = data.GetHeights(0, 0, resolution, resolution);
            foreach (var lot in lots)
            {
                var xmin = Mathf.Max(0, Mathf.FloorToInt((lot.x - 54f - origin.x) / unit));
                var xmax = Mathf.Min(resolution - 1, Mathf.CeilToInt((lot.x + 54f - origin.x) / unit));
                var zmin = Mathf.Max(0, Mathf.FloorToInt((lot.z - 86f - origin.z) / unit));
                var zmax = Mathf.Min(resolution - 1, Mathf.CeilToInt((lot.z - 5.4f - origin.z) / unit));
                for (var z = zmin; z <= zmax; z++)
                for (var x = xmin; x <= xmax; x++)
                {
                    var sx = Mathf.Abs(origin.x + x * unit - lot.x);
                    var sz = lot.z - origin.z - z * unit;
                    var amount = (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(39f, 54f, sx))) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.4f, 12f, sz)) *
                        (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(69f, 86f, sz)));
                    heights[z, x] = Mathf.Lerp(heights[z, x], (lot.y - origin.y) / data.size.y, amount);
                }
            }
            data.SetHeights(0, 0, heights);
        }

        private static int RemoveObstructions(Terrain terrain, Vector3 eye, Vector3[] targets, Vector3[] lots)
        {
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            var mapSize = new Vector2(data.size.x, data.size.z);
            Vector2 XY(Vector3 point) => new Vector2(point.x, point.z);
            var view = XY(eye);
            var lines = targets.Select(target => (dir: XY(target) - view, height: target.y)).ToArray();
            bool ClearZone(Vector2 at, float treeHeight)
            {
                foreach (var lot in lots)
                    if (Mathf.Abs(at.x - lot.x) < 43f && at.y < lot.z + 7f && at.y > lot.z - 77f) return false;
                foreach (var line in lines)
                {
                    var offset = at - view;
                    var t = Vector2.Dot(offset, line.dir) / line.dir.sqrMagnitude;
                    if (t <= 0 || t >= 1 || (offset - t * line.dir).sqrMagnitude > 6.8f * 6.8f) continue;
                    var point = new Vector3(at.x, 0, at.y);
                    var altitude = terrain.SampleHeight(point) + origin.y;
                    if (altitude + treeHeight >= Mathf.Lerp(eye.y, line.height, t) - .5f) return false;
                }
                return true;
            }

            var mask = DenseWoodland.PreparePlantingLayout(2.9f);
            var replacements = mask.ScatterTrees(_ => { }).Where(tree => tree.prototypeIndex != 3).ToArray();
            var random = new System.Random(2381);
            var trees = data.treeInstances;
            var occupied = new HashSet<Vector2Int>();
            var pruned = new List<int>();
            Vector2Int Cell(Vector2 point) => Vector2Int.FloorToInt(point / 2f);
            for (var i = 0; i < trees.Length; i++)
            {
                var tree = trees[i];
                var at = new Vector2(origin.x, origin.z) + Vector2.Scale(XY(tree.position), mapSize);
                if (!ClearZone(at, tree.prototypeIndex == 1 ? 1.2f : 12.5f * tree.heightScale))
                    pruned.Add(i);
                else occupied.Add(Cell(at));
            }
            foreach (var index in pruned)
            {
                var found = false;
                for (var attempt = 0; attempt < 500; attempt++)
                {
                    var candidate = replacements[random.Next(replacements.Length)].position;
                    var at = new Vector2(origin.x, origin.z) + Vector2.Scale(XY(candidate), mapSize);
                    if (!ClearZone(at, 12.5f * trees[index].heightScale) || !occupied.Add(Cell(at))) continue;
                    trees[index].position = candidate;
                    found = true;
                    break;
                }
                if (!found) throw new InvalidOperationException("Could not relocate vegetation outside the new lots.");
            }
            data.SetTreeInstances(trees, true);
            return pruned.Count;
        }

        private void LotSurface(Transform root, string name, float width, float front, float rear)
        {
            Box(root, name, new Vector3(0, -.04f, (rear + front) / 2f),
                new Vector3(width, .18f, front - rear), mAsphalt, false);
        }

        private void Driveway(Transform root, string name, float x, float width)
        {
            var geometry = new MeshBuilder(1);
            Vector3 Edge(float side, float z)
            {
                var local = new Vector3(x + side * width / 2f, 0, z);
                var world = root.TransformPoint(local);
                return new Vector3(local.x - x, GroundY(world) - root.position.y + .07f, z);
            }
            for (var z = -15; z < -4; z++)
                geometry.QuadFacing(0, Edge(-1, z), Edge(1, z), Edge(1, z + 1), Edge(-1, z + 1), Vector3.up);
            MeshObj(root, name, geometry.Fill(LWAssets.MeshAsset("Roadside_" + name.Replace(" ", "_"))),
                Vector3.right * x, Vector3.one, mAsphalt, Vector3.zero);
        }

        // Door leaves are 9.1 m wide on centres 15.5 m apart. The roof spans 56 m.
        internal static Bounds BayPier(float side, bool outer)
        {
            float start = outer ? 15.5f + 4.55f : 4.55f;
            float end = outer ? 28f : 15.5f - 4.55f;
            return new Bounds(new Vector3(side*(start+end)*.5f, 2.875f, 13.75f),
                new Vector3(end-start, 5.75f, .6f));
        }

        private void EmergencyLot(Transform root)
        {
            LotSurface(root, "Emergency asphalt apron", 77, -10, -65);
            Driveway(root, "Emergency access", 0, 24);
            var hall = Node(root, "Emergency apparatus hall with three bays", new Vector3(0, 0, -44f));
            Box(hall, "Roof slab", new Vector3(0, 8.5f, 0), new Vector3(56, .45f, 28), mRoofDark);
            Box(hall, "Rear wall", new Vector3(0, 4.2f, -13.8f), new Vector3(56, 8.4f, .4f), mRedBrick);
            foreach (var side in new[] { -1f, 1f })
                Box(hall, "Side wall", new Vector3(side * 27.7f, 4.2f, 0), new Vector3(.46f, 8.4f, 28), mRedBrick);
            foreach (var side in new[] { -1f, 1f })
            foreach (var outer in new[] { false, true })
            {
                var pier = BayPier(side, outer);
                Box(hall, "Apparatus bay pier", pier.center, pier.size, mRedBrick);
            }
            Box(hall, "Bay header", new Vector3(0, 7f, 13.75f), new Vector3(56, 2.5f, .65f), mRedBrick);
            foreach (var x in new[] { -15.5f, 0f, 15.5f })
            {
                var open = x < 0;
                Box(hall, open ? "Raised door over open engine bay" : "Closed sectional garage door",
                    new Vector3(x, open ? 5.59f : 2.65f, 13.48f), new Vector3(9.1f, open ? .48f : 5.3f, .16f), mGarage, !open);
                if (!open)
                for (var seam = 1; seam < 7; seam++)
                    Box(hall, "Sectional panel seam", new Vector3(x, seam * .71f, 13.57f), new Vector3(9f, .028f, .02f), mWhite, false);
            }
            Sign(hall, "Emergency sign", "COUNTY FIRE  •  EMS  •  RESCUE", new Vector3(0, 7.15f, 14.12f), 34f, 1.35f);
            FireTruck(root, "Engine 01 emerging from open bay", new Vector3(-15.5f, .05f, -30.4f), 0);
            Van(root, "Ambulance at adjacent bay", new Vector3(0, .05f, -24.2f), 0, mWhite, mEmRed);
            Car(root, "Police cruiser", new Vector3(27, .06f, -25f), 90, new Color(.15f,.21f,.28f), 1.09f);
            var police = root.Find("Police cruiser");
            Box(police, "Two-tone door markings", new Vector3(0, .83f, -.10f), new Vector3(1.83f, .36f, 1.24f), mWhite, false);
            Box(police, "Police lightbar red", new Vector3(-.42f, 1.82f, .12f), new Vector3(.70f, .14f, .23f), mEmRed, false);
            Box(police, "Police lightbar blue", new Vector3(.42f, 1.82f, .12f), new Vector3(.70f, .14f, .23f), mEmBlue, false);
            Van(root, "Park Ranger SUV", new Vector3(28.5f, .05f, -18.5f), 90, mRoofGreen, mLineWhite);
            var ranger = root.Find("Park Ranger SUV");
            ranger.localScale = new Vector3(1.05f, .77f, 1.08f);
            Object.DestroyImmediate(ranger.Find("LightBar").gameObject);
            var pad = Node(hall, "Rooftop helipad", new Vector3(0, 8.76f, 0));
            Cyl(pad, "Circular landing area", Vector3.zero, 8.3f, .05f, mAsphalt, false);
            for (var side = -1; side <= 1; side += 2)
                Box(pad, "H marking", new Vector3(1.32f * side, .06f, 0), new Vector3(.52f, .02f, 4f), mLineWhite, false);
            Box(pad, "H cross marking", new Vector3(0, .06f, 0), new Vector3(2.7f, .02f, .49f), mLineWhite, false);
            for (var i = 0; i < 12; i++)
            {
                var a = i * 30f;
                var rim = Quaternion.Euler(0, a, 0) * (Vector3.forward * 8.61f);
                BoxR(pad, "Reflective deck-edge stripe", rim + Vector3.up * .05f, new Vector3(1.7f, .025f, .19f), mLineWhite, new Vector3(0,a,0), false);
            }
            Helicopter(pad, new Vector3(-.9f, .08f, 2f), 68f);
            var bucket = Node(pad, "Folded Bambi Bucket", new Vector3(5f, .08f, 2f), -13);
            for (var i = 0; i < 7; i++)
                BoxR(bucket, "Folded orange fabric pleat", new Vector3(i * .24f - .68f, .15f + .02f * (i % 2), 0),
                    new Vector3(.42f, .24f, 1.38f - .075f * Mathf.Abs(i - 3)), mOrange, new Vector3(0, i * 3f, i % 2 == 0 ? 12 : -10), false);
            foreach (var x in new[] { -.56f, .57f })
                Box(bucket, "Black carry strap", new Vector3(x, .31f, 0), new Vector3(.13f, .08f, 1.30f), mBlack, false);
            Beam(bucket, "Folded sling cable", new Vector3(.1f, .24f, .49f), new Vector3(1.8f, .04f, 1.05f), .04f, mChrome);
        }

        private void FuelLot(Transform root)
        {
            LotSurface(root, "Fuel and retail asphalt", 76, -10, -67);
            Driveway(root, "Fuel entry", -28f, 10f);
            Driveway(root, "Fuel exit", 28f, 10f);
            DirectionMark(root, "Entry arrow", new Vector3(-28f, .06f, -12f), 180);
            DirectionMark(root, "Exit arrow", new Vector3(28f, .06f, -12f), 0);
            foreach (var z in new[] { -17f, -29f })
                DirectionMark(root, "Through-lane arrow", new Vector3(22f, .06f, z), 90);

            var canopy = Node(root, "Fuel canopy and two pump islands", new Vector3(-3, .06f, -24), -5f);
            Box(canopy, "Flat steel canopy", new Vector3(0, 5.43f, 0), new Vector3(34f, .48f, 17f), mWhite);
            Box(canopy, "Red fascia", new Vector3(0, 5.36f, 8.57f), new Vector3(34.4f, .52f, .2f), pumpRed, false);
            Sign(canopy, "Fuel canopy sign", "PINE RIDGE FUEL", new Vector3(0, 5.34f, 8.73f), 20f, .55f);
            foreach (var row in new[] { -3.6f, 3.6f })
            {
                Box(canopy, "Raised concrete pump island", new Vector3(0, .10f, row), new Vector3(22f, .19f, 1.7f), mConcrete);
                foreach (var x in new[] { -10.4f, 10.4f })
                    Box(canopy, "Canopy column", new Vector3(x, 2.62f, row), new Vector3(.34f, 5.24f, .32f), roadsideBlue);
                foreach (var x in new[] { -6.1f, 6.1f })
                {
                    Box(canopy, "Fuel dispenser", new Vector3(x, .97f, row), new Vector3(.85f, 1.66f, .69f), pumpRed);
                    Box(canopy, "Digital price display", new Vector3(x, 1.31f, row + .353f), new Vector3(.59f, .31f, .026f), mGlass, false);
                    Box(canopy, "Pump top", new Vector3(x, 1.84f, row), new Vector3(.94f, .17f, .78f), mWhite, false);
                    Beam(canopy, "Fuel hose return", new Vector3(x + .45f, 1.64f, row + .26f),
                        new Vector3(x + .66f, .45f, row + .30f), .06f, mBlack);
                    Beam(canopy, "Fuel hose lower curve", new Vector3(x + .66f, .45f, row + .30f),
                        new Vector3(x + .48f, .84f, row + .38f), .06f, mBlack);
                    foreach (var side in new[] { -.91f, .91f })
                        Cyl(canopy, "Impact bollard", new Vector3(x + side, .16f, row), .085f, .86f, mOrange, false);
                }
            }
            // The car travels east. Its passenger-side filler faces the island directly south.
            Car(canopy, "Customer car at pump", new Vector3(-4.95f, .02f, -.55f), 90, new Color(.30f, .38f, .45f));
            var car = canopy.Find("Customer car at pump");
            Box(car, "Passenger-side fuel filler flap", new Vector3(.905f, .96f, -1.18f),
                new Vector3(.022f, .25f, .27f), mChrome, false);

            var shop = Node(root, "Convenience store", new Vector3(-5.5f, .03f, -52.8f), 5f);
            Box(shop, "Retail shell", new Vector3(0, 2.24f, 0), new Vector3(47f, 4.5f, 16f), roadsideCream);
            Box(shop, "Parapet cap", new Vector3(0, 4.5f, 0), new Vector3(48f, .29f, 16.6f), roadsideBlue);
            for (var column = -4; column <= 4; column++)
            {
                if (column == 0) continue;
                var x = column * 4.75f;
                Box(shop, "Storefront glazing", new Vector3(x, 1.92f, 8.05f), new Vector3(4.55f, 2.51f, .11f), mGlass, false);
                Box(shop, "Warm store interior", new Vector3(x - .96f, 2.91f, 8.12f), new Vector3(2.12f, .085f, .035f), mWinWarm, false);
                Box(shop, "Storefront sill", new Vector3(x, .63f, 8.12f), new Vector3(4.67f, .11f, .24f), mConcrete, false);
            }
            Box(shop, "Glazed double entrance", new Vector3(0, 1.43f, 8.075f), new Vector3(3.1f, 2.85f, .13f), roadsideBlue, false);
            foreach (var side in new[] { -1f, 1f })
                Box(shop, "Entrance door pane", new Vector3(side * .72f, 1.64f, 8.15f), new Vector3(1.29f, 2.09f, .035f), mGlass, false);
            Box(shop, "Entrance awning", new Vector3(0, 3.37f, 8.79f), new Vector3(5.6f, .27f, 1.8f), roadsideBlue, false);
            Sign(shop, "Storefront label", "PINE RIDGE MARKET", new Vector3(0, 3.90f, 8.19f), 19f, .83f);
            var xMarks = new[] { -19f, -15.5f, -12f, -8.5f, 7f, 10.5f, 14f, 17.5f };
            foreach (var x in xMarks)
                Box(shop, "Market parking stripe", new Vector3(x, .053f, 12.1f), new Vector3(.1f, .022f, 4.9f), mLineWhite, false);
            var pylon = Node(root, "Roadside fuel price pylon", new Vector3(16f, 0, -11f));
            Box(pylon, "Pylon steel post", new Vector3(0, 2f, 0), new Vector3(.40f, 4f, .40f), roadsideBlue);
            Box(pylon, "Pylon sign case", new Vector3(0, 5.1f, 0), new Vector3(4.3f, 3.6f, .5f), roadsideBlue);
            Sign(pylon, "Fuel price board", "FUEL\nREG   3.49\nDSL   3.89", new Vector3(0, 5.12f, .29f), 3.85f, 2.8f);
        }

        private static void DirectionMark(Transform root, string name, Vector3 position, float heading)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(root, false);
            joint.SetLocalPositionAndRotation(position, Quaternion.Euler(0, heading, 0));
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/TheLastWatcher/Generated/Materials/Paint_White.mat");
            Box(joint, "Arrow shaft", new Vector3(0, 0, -.38f), new Vector3(.24f, .035f, 1.9f), paint, false);
            foreach (var side in new[] { -1f, 1f })
                BoxR(joint, "Arrow head", new Vector3(side * .29f, 0, .57f), new Vector3(.24f, .035f, .98f), paint,
                    new Vector3(0, side * -43f, 0), false);
        }

        private void MotelLot(Transform root)
        {
            LotSurface(root, "Motel driveway and courtyard paving", 78, -10, -68);
            Driveway(root, "Motel driveway", 0f, 13f);
            var rooms = Node(root, "Three motel wings", new Vector3(0, 0, -20f));
            const float wingX = 30f;
            const float end = -42f;
            Box(rooms, "West two-story room wing", new Vector3(-wingX, 3.2f, -19.5f), new Vector3(10.6f, 6.4f, 45f), roadsideCream);
            Box(rooms, "East two-story room wing", new Vector3(wingX, 3.2f, -19.5f), new Vector3(10.6f, 6.4f, 45f), roadsideCream);
            Box(rooms, "Rear two-story room wing", new Vector3(0, 3.2f, end), new Vector3(70.6f, 6.4f, 10.6f), roadsideCream);
            Box(rooms, "West roof overhang", new Vector3(-wingX, 6.5f, -19.5f), new Vector3(11.5f, .38f, 45.8f), roadsideBlue);
            Box(rooms, "East roof overhang", new Vector3(wingX, 6.5f, -19.5f), new Vector3(11.5f, .38f, 45.8f), roadsideBlue);
            Box(rooms, "Rear roof overhang", new Vector3(0, 6.5f, end), new Vector3(71.2f, .38f, 11.3f), roadsideBlue);

            var number = 101;
            foreach (var storey in new[] { 0, 1 })
            {
                var height = storey * 3.25f;
                for (var x = -21f; x <= 21f; x += 6f)
                    RoomDoor(rooms, new Vector3(x, height, end + 5.36f), 0f, number++);
                foreach (var side in new[] { -1f, 1f })
                for (var z = -31.8f; z < -1.5f; z += 6f)
                    RoomDoor(rooms, new Vector3(side * (wingX - 5.36f), height, z), -90f * side, number++);
                number = 201;
            }

            const float deck = 3.25f;
            const float inner = 22.3f;
            var walk = Node(rooms, "Continuous U-shaped second-floor balcony", Vector3.zero);
            Box(walk, "Rear balcony slab", new Vector3(0, deck - .13f, -35.55f), new Vector3(49.65f, .26f, 2.55f), mConcrete);
            foreach (var side in new[] { -1f, 1f })
            {
                Box(walk, "Side balcony slab", new Vector3(side * 23.53f, deck - .13f, -16.1f), new Vector3(2.53f, .26f, 38.9f), mConcrete);
                BalconyRail(walk, new Vector3(side * inner, deck, -34.3f), new Vector3(side * inner, deck, 3.34f));
                Stair(walk, new Vector3(side * 23.54f, deck, 3.2f), new Vector3(side * 23.54f, 0, 9.05f));
            }
            BalconyRail(walk, new Vector3(-inner, deck, -34.3f), new Vector3(inner, deck, -34.3f));

            foreach (var side in new[] { -1f, 1f })
            for (var z = -47f; z <= -23f; z += 3.85f)
            {
                Box(root, "Courtyard parking stripe", new Vector3(side * 18.8f, .058f, z), new Vector3(5.15f, .025f, .105f), mLineWhite, false);
                Box(root, "Parking wheel stop", new Vector3(side * 21.18f, .09f, z + 1.54f), new Vector3(.55f,.17f,2.5f), mConcrete, false);
            }
            Car(root, "Guest car 1", new Vector3(-18.75f, .055f, -35.8f), -90f, new Color(.65f,.34f,.19f));
            Car(root, "Guest car 2", new Vector3(18.75f, .055f, -44.0f), 90f, new Color(.38f,.43f,.48f));
            Car(root, "Guest car 3", new Vector3(18.75f, .055f, -28.1f), 90f, new Color(.67f,.64f,.41f));
            var sign = Node(root, "Classic roadside motel sign", new Vector3(13.5f, 0, -10.9f), -7f);
            Box(sign, "Sign support", new Vector3(0, 3.0f, 0), new Vector3(.39f, 6f, .39f), roadsideBlue);
            Box(sign, "Motel blade", new Vector3(0, 6.13f, 0), new Vector3(8.25f, 3.1f, .59f), roadsideBlue);
            Box(sign, "Vacancy marquee", new Vector3(0, 4.5f, .03f), new Vector3(5.1f, .65f, .47f), pumpRed);
            Sign(sign, "Motel lettering", "EVERGREEN\nM O T E L", new Vector3(0, 6.14f, .35f), 7.4f, 2.55f);
            Sign(sign, "Vacancy lettering", "VACANCY", new Vector3(0, 4.49f, .29f), 4.5f, .47f);
        }

        private void RoomDoor(Transform parent, Vector3 position, float yaw, int number)
        {
            var bay = Node(parent, $"Room {number} courtyard entrance", position, yaw);
            Box(bay, "Individual room door", new Vector3(-1.06f, 1.01f, .027f), new Vector3(1.16f, 2.02f, .09f), roadsideBlue, false);
            Box(bay, "Room window", new Vector3(1.45f, 1.4f, .079f), new Vector3(2.7f, 1.22f, .11f), mGlass, false);
            Box(bay, "Window mullion", new Vector3(1.44f, 1.4f, .14f), new Vector3(.075f, 1.21f, .043f), mWhite, false);
            Box(bay, "Door number plaque", new Vector3(-1.04f, 2.22f, .12f), new Vector3(.38f, .22f, .08f), mWhite, false);
            Sign(bay, "Room number", number.ToString(), new Vector3(-1.04f, 2.22f, .18f), .32f, .15f);
            Box(bay, "Porch sconce lens", new Vector3(-2.13f, 2.12f, .13f), new Vector3(.29f, .22f, .18f), mWinWarm, false);
        }

        private void BalconyRail(Transform parent, Vector3 a, Vector3 b)
        {
            Beam(parent, "Guardrail", a + Vector3.up * 1.03f, b + Vector3.up * 1.03f, .095f, roadsideBlue);
            Beam(parent, "Mid rail", a + Vector3.up * .49f, b + Vector3.up * .49f, .069f, roadsideBlue);
            var posts = Mathf.CeilToInt((a - b).magnitude / 1.65f);
            for (var i = 0; i <= posts; i++)
                Box(parent, "Guard post", Vector3.Lerp(a, b, i / (float)posts) + Vector3.up * .52f,
                    new Vector3(.083f, 1.04f, .083f), roadsideBlue, false);
            var middle = (a + b) / 2 + Vector3.up * .51f;
            var collision = new GameObject("Guardrail collision", typeof(BoxCollider)).transform;
            collision.SetParent(parent, false);
            collision.SetLocalPositionAndRotation(middle, Quaternion.LookRotation(b - a));
            collision.GetComponent<BoxCollider>().size = new Vector3(.085f, 1.06f, Vector3.Distance(a, b));
        }

        private void Stair(Transform parent, Vector3 top, Vector3 bottom)
        {
            var staircase = Node(parent, "Exterior staircase to courtyard", Vector3.zero);
            const int steps = 19;
            var run = Mathf.Abs(top.z - bottom.z) / steps;
            for (var i = 0; i < steps; i++)
            {
                var tread = Vector3.Lerp(bottom, top, (i + 1f) / steps);
                tread.z += run * .5f;
                Box(staircase, "Steel tread", tread - Vector3.up * .068f, new Vector3(2.15f, .136f, run + .018f), mConcrete);
            }
            foreach (var side in new[] { -1.07f, 1.07f })
            {
                var offset = Vector3.right * side;
                BalconyRail(staircase, bottom + offset, top + offset);
            }
        }

        private void Sign(Transform parent, string name, string words, Vector3 position, float width, float height)
        {
            var label = Node(parent, name, position, 180).gameObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
            label.text = words;
            label.fontSize = 64;
            label.characterSize = Mathf.Min(width / 13.5f, height * .81f) * NorthDockShore.TownSignScale(name);
            label.lineSpacing = .9f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(.98f, .92f, .73f);
            var bounds = label.GetComponent<MeshRenderer>().bounds;
            var scale = Mathf.Min(1f, Mathf.Min(width / Mathf.Max(.1f, bounds.size.x), height / Mathf.Max(.1f, bounds.size.y)));
            label.transform.localScale = Vector3.one * scale;
        }
    }
}

namespace TheLastWatcher.MapGen
{
    public static class AmericanRoadside
    {
        public static void Run() => LWProps.InstallAmericanRoadside();

    }
}
