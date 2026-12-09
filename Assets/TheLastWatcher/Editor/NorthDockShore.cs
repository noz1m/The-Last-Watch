using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace TheLastWatcher.MapGen
{
    public static class NorthDockShore
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const float DeckHeight = .64f;

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var lake = GameObject.Find("Lake_NorthLake").transform;
            var dock = GameObject.Find("North Dock").transform;
            LWAssets.Begin();
            var shore = new Shoreline(terrain, lake.position, dock);
            GradeBank(shore);
            PaintBank(shore);
            DressBank(shore, dock);
            RefitDock(dock, lake.position.y);
            TuneWater(lake);
            FrameCamera(shore, dock);
            UpdateMarkers(terrain);
            CompactTownSigns();

            EditorUtility.SetDirty(terrain.terrainData);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the North Dock scene.");
            AssetDatabase.SaveAssets();
        }

        private sealed class Shoreline
        {
            public readonly Terrain Terrain;
            public readonly TerrainData Data;
            public readonly Vector3 Origin;
            public readonly Vector3 Lake;
            public readonly Vector3 Landing;
            private readonly Transform dock;

            public Shoreline(Terrain terrain, Vector3 lake, Transform dockTransform)
            {
                Terrain = terrain;
                Data = terrain.terrainData;
                Origin = terrain.GetPosition();
                Lake = lake;
                dock = dockTransform;
                Landing = dock.position - dock.forward * 12f;
            }

            public float Influence(Vector3 world)
            {
                var offset = world - Landing;
                return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(112f, 156f,
                    new Vector2(offset.x, offset.z).magnitude));
            }

            public float Inland(Vector3 world)
            {
                var delta = new Vector2(world.x - Lake.x, world.z - Lake.z);
                var radius = Radius(Mathf.Atan2(delta.y, delta.x));
                var variation = Mathf.PerlinNoise(world.x * .06f, world.z * .06f) - .5f;
                return delta.magnitude - radius + 1.3f + variation * 2f;
            }

            public float Radius(float angle) => LWLayout.LakeR(0, angle) * Data.size.x;

            public float Path(Vector3 world)
            {
                var point = dock.InverseTransformPoint(world);
                var length = Mathf.Max(0f, -point.z - 12f);
                var center = Mathf.Sin(length * .17f) * Mathf.Min(length * .28f, 3.2f);
                var edges = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.95f, 2.15f, Mathf.Abs(point.x - center)));
                return point.z <= -11.8f ? edges * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 36f, length))) : 0f;
            }

            public Vector3 World(float x, float z) =>
                Origin + new Vector3(x * Data.size.x, 0f, z * Data.size.z);

            public RectInt Region(int width, int height)
            {
                var x = (Landing.x - Origin.x) / Data.size.x * width;
                var z = (Landing.z - Origin.z) / Data.size.z * height;
                var dx = 158f / Data.size.x * width;
                var dz = 158f / Data.size.z * height;
                return new RectInt(Mathf.FloorToInt(x - dx), Mathf.FloorToInt(z - dz),
                    Mathf.CeilToInt(x + dx) - Mathf.FloorToInt(x - dx),
                    Mathf.CeilToInt(z + dz) - Mathf.FloorToInt(z - dz));
            }

            public float Ground(Vector3 point) => Origin.y + Terrain.SampleHeight(point);
        }

        private static void GradeBank(Shoreline shore)
        {
            var steps = shore.Data.heightmapResolution - 1;
            var region = shore.Region(steps, steps);
            var heights = shore.Data.GetHeights(region.x, region.y, region.width, region.height);
            for (var z = 0; z < region.height; z++)
            for (var x = 0; x < region.width; x++)
            {
                var world = shore.World((region.x + x) / (float)steps, (region.y + z) / (float)steps);
                var inland = shore.Inland(world);
                // Keep the deep lake bed and join the cut back into the surrounding hills.
                var weight = shore.Influence(world) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-19f, -9f, inland)) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 67f, inland)));
                var relief = (Mathf.PerlinNoise(world.x * .08f + 17f, world.z * .08f) - .5f) *
                    Mathf.InverseLerp(2f, 14f, inland) * (1f - shore.Path(world) * .8f);
                var bank = shore.Lake.y + inland * .245f + relief * 1.2f;
                heights[z, x] = Mathf.Lerp(heights[z, x], (bank - shore.Origin.y) / shore.Data.size.y, weight);
            }
            shore.Data.SetHeights(region.x, region.y, heights);
        }

        private static void PaintBank(Shoreline shore)
        {
            var data = shore.Data;
            var region = shore.Region(data.alphamapWidth, data.alphamapHeight);
            var alpha = data.GetAlphamaps(region.x, region.y, region.width, region.height);
            var layers = data.terrainLayers;
            int Layer(string name) => Array.FindIndex(layers, layer => layer.name == name);
            var rock = Layer("TL_Rock");
            var sand = Layer("TL_Sand");
            var dirt = Layer("TL_Dirt");
            var forest = Layer("TL_ForestFloor");
            var grass = Layer("TL_Grass");
            if (new[] { rock, sand, dirt, forest, grass }.Any(index => index < 0))
                throw new InvalidOperationException("Required North Dock terrain layers are missing.");

            for (var z = 0; z < region.height; z++)
            for (var x = 0; x < region.width; x++)
            {
                var world = shore.World((region.x + x + .5f) / data.alphamapWidth,
                    (region.y + z + .5f) / data.alphamapHeight);
                var inland = shore.Inland(world);
                var weight = shore.Influence(world) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 55f, inland)));
                var trail = shore.Path(world) * .91f;
                var noise = Mathf.PerlinNoise(world.x * .21f, world.z * .21f);
                var shingle = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.6f, 2.3f + noise * 3f, inland));
                var ledge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.37f, .73f, noise));
                for (var layer = 0; layer < layers.Length; layer++)
                    alpha[z, x, layer] *= 1f - weight;
                var vegetation = (1f - trail) * (1f - shingle);
                alpha[z, x, dirt] += weight * trail;
                alpha[z, x, sand] += weight * (1f - trail) * shingle * .46f;
                alpha[z, x, rock] += weight * ((1f - trail) * shingle * .54f + vegetation * ledge * .34f);
                alpha[z, x, forest] += weight * vegetation * (1f - ledge * .34f) * .67f;
                alpha[z, x, grass] += weight * vegetation * (1f - ledge * .34f) * .33f;
            }
            data.SetAlphamaps(region.x, region.y, alpha);
        }

        private static void DressBank(Shoreline shore, Transform dock)
        {
            var old = dock.parent.Find("North Dock shoreline");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = Node(dock.parent, "North Dock shoreline");
            var random = new Random(317);
            var data = shore.Data;
            var trees = new List<TreeInstance>();
            var priorTrees = data.treeInstances;
            foreach (var existing in priorTrees)
            {
                var tree = existing;
                var point = shore.World(tree.position.x, tree.position.z);
                if (shore.Influence(point) > .05f)
                {
                    var y = shore.Ground(point);
                    if (y < shore.Lake.y + .60f || shore.Path(point) > .35f) continue;
                    tree.position.y = (y - shore.Origin.y) / data.size.y;
                }
                trees.Add(tree);
            }
            data.SetTreeInstances(trees.ToArray(), false);

            var spruce = Asset<GameObject>(LWAssets.PrefabDir, "Tree_Spruce.prefab");
            var fern = Asset<GameObject>(LWAssets.PrefabDir, "Understory_fern_02.prefab");
            var shrub = Asset<GameObject>(LWAssets.PrefabDir, "Understory_shrub_02.prefab");
            var rock = Asset<Mesh>(LWAssets.MeshDir, "Reserve_ScannedMossRock_LOD0.asset");
            var rockMaterial = Asset<Material>(LWAssets.MatDir, "Reserve_ScannedMossRock.mat");
            PlantTreeLine(shore, dock, group, spruce, random);

            for (var i = 0; i < 460; i++)
            {
                var along = Range(random, -102f, 78f);
                var point = shore.Landing - dock.forward * Range(random, 0f, 39f) + dock.right * along;
                point.y = shore.Ground(point);
                var height = point.y - shore.Lake.y;
                if (height < .32f || shore.Influence(point) < .7f || shore.Path(point) > .38f)
                    continue;
                var rotation = Quaternion.Euler(0f, Range(random, 0f, 360f), 0f);
                if (i < 150)
                {
                    var width = Range(random, .52f, 2.25f);
                    var size = rock.bounds.size;
                    var rockNode = MeshPart(group, "Mossy shore rock", rock, rockMaterial);
                    rockNode.localScale = new Vector3(width / size.x, width * .49f / size.y, width * .81f / size.z);
                    rockNode.SetPositionAndRotation(point + Vector3.up * (width * .1f) -
                        rotation * Vector3.Scale(rock.bounds.center, rockNode.localScale), rotation);
                }
                else if (height > .42f)
                    AddPrefab(group, i % 5 == 0 ? shrub : fern, point, rotation, Range(random, .65f, 1.25f));
            }
        }

        private static void PlantTreeLine(Shoreline shore, Transform dock, Transform group, GameObject spruce, Random random)
        {
            var offset = shore.Landing - shore.Lake;
            var angle = Mathf.Atan2(offset.z, offset.x);
            for (var row = 0; row < 3; row++)
            for (var i = -18; i <= 31; i++)
            {
                var heading = angle + (i + row * .46f) * .038f + Range(random, -.01f, .01f);
                var radial = new Vector3(Mathf.Cos(heading), 0f, Mathf.Sin(heading));
                var point = shore.Lake + radial * (shore.Radius(heading) + 5.2f + row * 5.7f + Range(random, -1.1f, 1.7f));
                var relative = dock.InverseTransformPoint(point);
                if (shore.Path(point) > .18f || shore.Influence(point) < .18f ||
                    (relative.x > 7f && relative.x < 25f && relative.z > -29f && relative.z < -12f))
                    continue;
                point.y = shore.Ground(point);
                if (point.y < shore.Lake.y + .62f) continue;
                AddPrefab(group, spruce, point, Quaternion.Euler(0, Range(random, 0, 360), 0),
                    Range(random, .84f, 1.45f));
            }
        }

        private static void RefitDock(Transform dock, float level)
        {
            var timber = Asset<Material>("Assets/Settings/LastWatch", "Dock-Timber.mat");
            var rim = LWAssets.Mat("NorthDock_OiledWood", new Color(.34f, .24f, .13f), .28f);
            var hull = LWAssets.Mat("NorthDock_BoatGreen", new Color(.19f, .28f, .19f), .29f);
            var ring = LWAssets.Mat("NorthDock_LifeRing", new Color(.79f, .34f, .13f), .28f);
            var rope = LWAssets.Mat("NorthDock_Rope", new Color(.55f, .43f, .27f));
            var position = dock.position;
            position.y = level + DeckHeight;
            dock.position = position;
            var old = dock.Find("Dock details");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (var part in dock.Cast<Transform>().ToArray())
            {
                if (part.name == "Boat" || part.name == "Dock edge light")
                    Object.DestroyImmediate(part.gameObject);
                else if (part.name == "Pile")
                {
                    var bounds = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    part.localScale = new Vector3(.23f / bounds.size.x, 3.7f / bounds.size.y, .23f / bounds.size.z);
                    part.localPosition = new Vector3(part.localPosition.x, -1.52f, part.localPosition.z);
                    part.GetComponent<Renderer>().sharedMaterial = timber;
                }
                else if (part.name == "Deck" || part.name == "End")
                    part.GetComponent<Renderer>().enabled = false; // Original walkable colliders support the plank surface.
            }

            var detail = Node(dock, "Dock details");
            for (var i = 0; i < 60; i++)
                Part(detail, "Walkway plank", new Vector3(0f, -.07f, -11.8f + i * .4f),
                    new Vector3(2.6f, .14f, .387f), timber);
            for (var i = 0; i < 10; i++)
                Part(detail, "Landing plank", new Vector3(0f, -.07f, 11.7f + i * .4f),
                    new Vector3(7f, .14f, .387f), timber);
            foreach (var side in new[] { -1.08f, 1.08f })
                Part(detail, "Walkway beam", new Vector3(side, -.23f, -.2f), new Vector3(.2f, .22f, 23.6f), rim);

            var ringMesh = new MeshBuilder(1);
            for (var i = 0; i < 24; i++)
            {
                Vector3 Point(int index, float radius) =>
                    new Vector3(Mathf.Cos(index * Mathf.PI / 12f), Mathf.Sin(index * Mathf.PI / 12f), 0f) * radius;
                ringMesh.QuadFacing(0, Point(i, .32f), Point(i + 1, .32f),
                    Point(i + 1, .21f), Point(i, .21f), Vector3.forward);
                ringMesh.QuadFacing(0, Point(i, .32f), Point(i + 1, .32f),
                    Point(i + 1, .21f), Point(i, .21f), Vector3.back);
            }
            var mesh = ringMesh.Fill(LWAssets.MeshAsset("NorthDock_LifeRing"));
            foreach (var z in new[] { -8f, 4f })
            {
                var lifeRing = MeshPart(detail, "Lifebuoy", mesh, ring);
                lifeRing.SetLocalPositionAndRotation(new Vector3(1.33f, .02f, z), Quaternion.Euler(0f, 90f, 0f));
            }
            var boat = Node(detail, "Moored wooden rowboat");
            boat.SetLocalPositionAndRotation(new Vector3(3.95f, -DeckHeight, 6.1f), Quaternion.Euler(0f, 9f, 0f));
            BuildRowboat(boat, hull, rim);
            var anchor = new Vector3(1.22f, .23f, 7.1f);
            var bow = boat.localPosition + boat.localRotation * new Vector3(0f, .41f, 2.1f);
            var tether = Part(detail, "Mooring line", (anchor + bow) * .5f,
                new Vector3(.027f, .027f, Vector3.Distance(anchor, bow)), rope);
            tether.localRotation = Quaternion.LookRotation(bow - anchor);
            NorthDockArtPass.ReplaceGeometry(detail, dock, boat);
        }

        private static void BuildRowboat(Transform boat, Material hull, Material timber)
        {
            var mesh = new MeshBuilder(2);
            var lengths = new[] { -2.1f, -1.66f, -.84f, 0f, .93f, 1.65f, 2.12f };
            var widths = new[] { .48f, .68f, .82f, .85f, .70f, .39f, .045f };
            var heights = new[] { .42f, .32f, .30f, .30f, .33f, .40f, .56f };
            Vector3 Gunwale(int i, int side, bool inner) =>
                new Vector3(side * Mathf.Max(.009f, widths[i] - (inner ? .056f : 0f)), heights[i], lengths[i]);
            Vector3 Bilge(int i, int side, bool inner) =>
                new Vector3(side * widths[i] * .68f, Mathf.Lerp(-.23f, -.06f, Mathf.Abs(lengths[i]) / 2.12f)
                    + (inner ? .27f : 0f), lengths[i]);
            foreach (var side in new[] { -1, 1 })
            {
                var outward = Vector3.right * side;
                for (var i = 0; i < lengths.Length - 1; i++)
                {
                    mesh.QuadFacing(0, Bilge(i, side, false), Bilge(i + 1, side, false),
                        Gunwale(i + 1, side, false), Gunwale(i, side, false), outward);
                    mesh.QuadFacing(1, Bilge(i, side, true), Bilge(i + 1, side, true),
                        Gunwale(i + 1, side, true), Gunwale(i, side, true), -outward);
                    mesh.QuadFacing(1, Gunwale(i, side, false), Gunwale(i + 1, side, false),
                        Gunwale(i + 1, side, true), Gunwale(i, side, true), Vector3.up);
                }
            }
            for (var i = 0; i < lengths.Length - 1; i++)
            {
                mesh.QuadFacing(0, Bilge(i, -1, false), Bilge(i, 1, false),
                    Bilge(i + 1, 1, false), Bilge(i + 1, -1, false), Vector3.down);
                mesh.QuadFacing(1, Bilge(i, -1, true), Bilge(i, 1, true),
                    Bilge(i + 1, 1, true), Bilge(i + 1, -1, true), Vector3.up);
            }
            foreach (var i in new[] { 0, lengths.Length - 1 })
            {
                var end = i == 0 ? Vector3.back : Vector3.forward;
                mesh.QuadFacing(0, Bilge(i, -1, false), Bilge(i, 1, false),
                    Gunwale(i, 1, false), Gunwale(i, -1, false), end);
                mesh.QuadFacing(1, Bilge(i, -1, true), Bilge(i, 1, true),
                    Gunwale(i, 1, true), Gunwale(i, -1, true), -end);
            }
            MeshPart(boat, "Open hull", mesh.Fill(LWAssets.MeshAsset("NorthDock_Rowboat")), hull, timber);
            Part(boat, "Stern seat", new Vector3(0f, .19f, -1.36f), new Vector3(1.15f, .055f, .23f), timber);
            Part(boat, "Rowing seat", new Vector3(0f, .19f, -.17f), new Vector3(1.45f, .055f, .31f), timber);
            Part(boat, "Bow seat", new Vector3(0f, .20f, 1.12f), new Vector3(1.10f, .055f, .24f), timber);
            Part(boat, "Oar shaft", new Vector3(.32f, .245f, -.05f), new Vector3(.045f, .045f, 2.12f), timber);
            Part(boat, "Oar blade", new Vector3(.32f, .245f, .95f), new Vector3(.15f, .035f, .45f), timber);
        }

        private static void TuneWater(Transform lake)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/NorthDock_Water.mat");
            if (material == null)
            {
                var source = Asset<Material>(LWAssets.MatDir, "Forest_Freshwater.mat");
                material = new Material(source);
                AssetDatabase.CreateAsset(material, LWAssets.MatDir + "/NorthDock_Water.mat");
            }
            material.SetColor("_BaseColor", new Color(.17f, .29f, .30f));
            material.SetFloat("_GlintStrength", .13f);
            material.SetFloat("_RippleContrast", .18f);
            material.SetFloat("_RippleIrregularity", .9f);
            material.SetFloat("_ReflectionRoughness", .65f);
            material.SetFloat("_ReflectionStrength", .48f);
            EditorUtility.SetDirty(material);
            lake.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void FrameCamera(Shoreline shore, Transform dock)
        {
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var setup = new SerializedObject(monitor);
            var channel = setup.FindProperty("channels").GetArrayElementAtIndex(0);
            var mount = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
            var head = mount.parent;
            var post = head.parent;
            var footing = shore.Landing + dock.right * 14.5f - dock.forward * 9.5f;
            footing.y = shore.Ground(footing);
            post.position = footing;
            const float poleHeight = 4.5f;
            var pole = post.Find("Camera pole");
            pole.localScale = new Vector3(.36f, poleHeight / 2f, .36f);
            pole.localPosition = Vector3.up * poleHeight / 2f;
            post.Find("Identification band").localPosition = Vector3.up * (poleHeight - .75f);
            head.localPosition = Vector3.up * (poleHeight + .37f);
            var target = dock.position + dock.forward * .1f - dock.right * 3.4f;
            head.rotation = Quaternion.LookRotation(target - head.position);

            const float field = 47f;
            channel.FindPropertyRelative("fieldOfView").floatValue = field;
            setup.ApplyModifiedPropertiesWithoutUndo();
            var tangent = Mathf.Tan(field * Mathf.Deg2Rad / 2f);
            foreach (var point in new[] { shore.Landing, dock.TransformPoint(new Vector3(0f, 0f, 15.5f)),
                         dock.TransformPoint(new Vector3(3.95f, -DeckHeight, 6.1f)) })
            {
                var projected = mount.InverseTransformPoint(point);
                if (projected.z <= 0f || Mathf.Abs(projected.x) > projected.z * tangent * (16f / 9f) ||
                    Mathf.Abs(projected.y) > projected.z * tangent)
                    throw new InvalidOperationException("A main North Dock feature is outside CAM 01.");
            }
            Debug.Log($"North Dock terrain and CAM 01 verified. Dock elevation {dock.position.y:F2}, lake {shore.Lake.y:F2}.");
        }

        private static void UpdateMarkers(Terrain terrain)
        {
            var timber = Asset<Material>("Assets/Settings/LastWatch", "Dock-Timber.mat");
            var paint = LWAssets.Mat("Reserve_BoundaryReflector", new Color(.86f, .67f, .31f));
            var count = 0;
            foreach (var tower in new[] { "North", "South" })
            {
                var zone = GameObject.Find(tower + " control zone").transform;
                foreach (var old in zone.Cast<Transform>().Where(child => child.name == tower + " boundary post").ToArray())
                {
                    var position = old.position;
                    position.y = terrain.GetPosition().y + terrain.SampleHeight(position);
                    CreateBoundaryStake(zone, position, tower, timber, paint);
                    Object.DestroyImmediate(old.gameObject);
                    count++;
                }
            }
            Debug.Log($"Replaced {count} reserve boundary markers. Control zone components are still present.");
        }

        internal static void CreateBoundaryStake(Transform zone, Vector3 position, string tower, Material timber, Material paint)
        {
            var stake = Node(zone, tower + " sector boundary stake");
            var radial = position - zone.position;
            radial.y = 0f;
            stake.SetPositionAndRotation(position, Quaternion.LookRotation(radial));
            Part(stake, "Survey stake", new Vector3(0f, .34f, 0f), new Vector3(.095f, .75f, .095f), timber);
            Part(stake, "Reflective boundary band", new Vector3(0f, .62f, 0f), new Vector3(.101f, .05f, .101f), paint);
            var sign = Part(stake, "Sector plate", new Vector3(0f, .48f, .051f), new Vector3(.21f, .135f, .013f), timber);
            var label = Node(stake, "Sector boundary label");
            label.SetLocalPositionAndRotation(sign.localPosition + Vector3.forward * .008f, Quaternion.Euler(0f, 180f, 0f));
            var text = label.gameObject.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 52;
            text.characterSize = .030f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.text = tower == "North" ? "СЕКТОР А\nГРАНИЦА" : "СЕКТОР Б\nГРАНИЦА";
            text.color = new Color(.91f, .81f, .58f);
        }

        private static void CompactTownSigns()
        {
            var corridor = GameObject.Find("American roadside corridor").transform;
            foreach (var label in corridor.GetComponentsInChildren<TextMesh>(true))
            {
                if (label.name == "Ranger vehicle parking placard")
                    Object.DestroyImmediate(label.gameObject);
                else if (TownSignScale(label.name) < 1f)
                    label.characterSize = Mathf.Min(label.characterSize, TownSignSize(label.name));
            }
        }

        internal static float TownSignScale(string name) => name switch
        {
            "Emergency sign" => .61f,
            "Fuel canopy sign" or "Storefront label" => .70f,
            "Fuel price board" or "Motel lettering" or "Vacancy lettering" => .82f,
            _ => 1f
        };

        private static float TownSignSize(string name)
        {
            var originalHeight = name switch
            {
                "Emergency sign" => 1.35f,
                "Fuel canopy sign" => .55f,
                "Storefront label" => .83f,
                "Fuel price board" => 2.8f,
                "Motel lettering" => 2.55f,
                "Vacancy lettering" => .47f,
                _ => throw new ArgumentOutOfRangeException(nameof(name))
            };
            var originalWidth = name == "Fuel price board" ? 3.85f : name == "Motel lettering" ? 7.4f : 100f;
            return Mathf.Min(originalWidth / 13.5f, originalHeight * .81f) * TownSignScale(name);
        }

        private static T Asset<T>(string directory, string name) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>($"{directory}/{name}") ??
            throw new InvalidOperationException($"Missing asset {name}");

        private static float Range(Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private static Transform Node(Transform parent, string name)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        private static Transform MeshPart(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            var part = Node(parent, name);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return part;
        }

        private static Transform Part(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(part.GetComponent<BoxCollider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private static void AddPrefab(Transform group, GameObject prefab, Vector3 point, Quaternion rotation, float scale)
        {
            var instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, group)).transform;
            instance.SetPositionAndRotation(point, rotation);
            instance.localScale *= scale;
        }
    }
}
