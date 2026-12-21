using System;
using System.Collections;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastWatch.Networking.Bootstrap.Tests
{
    public sealed class ReservePerformancePlayModeTests
    {
        // Render only this actor, so terrain and other residents cannot satisfy the assertion.
        private static void CheckCloseUp(Transform actor, float height)
        {
            const int layer = 30;
            var parts = actor.GetComponentsInChildren<Renderer>();
            int rootLayer = actor.gameObject.layer;
            var layers = parts.Select(p => p.gameObject.layer).ToArray();
            // Use the scene camera. Newly created cameras default to the project's 2D renderer.
            var camera = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera;
            var original = camera.targetTexture;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            int mask = camera.cullingMask;
            float fov = camera.fieldOfView;
            var target = RenderTexture.GetTemporary(128, 128, 24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(128, 128, TextureFormat.RGB24, false);
            try
            {
                camera.fieldOfView = 60;
                camera.targetTexture = target;
                var center = actor.position + Vector3.up * height;
                camera.transform.position = center + actor.forward * 1.5f;
                camera.transform.LookAt(center);
                foreach (var part in parts) part.gameObject.layer = layer;
                actor.gameObject.layer = layer;
                Color32[] Capture(int layers)
                {
                    camera.cullingMask = layers;
                    camera.Render();
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                    return pixels.GetPixels32();
                }
                var empty = Capture(0);
                var rendered = Capture(1 << layer);
                int drawn = 0;
                for (int i = 0; i < rendered.Length; i++)
                {
                    var a = empty[i];
                    var b = rendered[i];
                    if (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 30) drawn++;
                }
                Debug.Log($"Close-up {actor.name}: {drawn} pixels");
                Assert.Greater(drawn, 100, actor.name);
            }
            finally
            {
                actor.gameObject.layer = rootLayer;
                for (int i = 0; i < parts.Length; i++) parts[i].gameObject.layer = layers[i];
                camera.targetTexture = original;
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.cullingMask = mask;
                camera.fieldOfView = fov;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
            }
        }

        [UnityTest]
        public IEnumerator ApproachingResidentsKeepsModelsAndTriggersRetreat()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var probe = new GameObject("Approach probe");
            float scale = Time.timeScale;
            AsyncOperation unload;
            try
            {
                yield return null;
                var area = Object.FindAnyObjectByType<ReserveWildlifeHabitat>();
                typeof(ReserveWildlifeHabitat).GetField("observer", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(area, probe.transform);
                Time.timeScale = 1;
                var tourists = Object.FindAnyObjectByType<CampTourists>();
                var visitor = tourists.transform.Find("Tourists east-camp").GetChild(0);
                CheckCloseUp(visitor, 1);
                Vector3 start = visitor.position;
                probe.transform.position = start - Vector3.forward * 5;
                yield return new WaitForSeconds(4);
                Assert.IsTrue(visitor.GetComponent<SkinnedMeshRenderer>().enabled);
                Assert.Greater(Vector3.Distance(visitor.position, probe.transform.position), 5.5f);
                foreach (var kind in new[] { ReserveWildlife.Species.Deer, ReserveWildlife.Species.Watcher })
                {
                    var actor = area.GetComponentsInChildren<ReserveWildlife>().First(a => a.Kind == kind);
                    CheckCloseUp(actor.transform, 1.1f);
                    start = actor.transform.position;
                    probe.transform.position = start - Vector3.forward * 2;
                    var last = start;
                    float end = Time.time + 4;
                    while (Time.time < end)
                    {
                        yield return null;
                        Assert.IsTrue(actor.isActiveAndEnabled);
                        Assert.IsTrue(actor.Parts.All(r => r.enabled && !r.forceRenderingOff &&
                            !r.allowOcclusionWhenDynamic && r.GetComponent<MeshFilter>().sharedMesh));
                        Assert.LessOrEqual(Vector3.Distance(last, actor.transform.position), 8 * Time.deltaTime + .05f);
                        last = actor.transform.position;
                    }
                    Assert.Greater(Vector3.Distance(last, probe.transform.position), 3, kind.ToString());
                }
            }
            finally
            {
                Time.timeScale = scale;
                Object.Destroy(probe);
                unload = SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(path));
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator WildlifeRoamsWithinReserveAndGroundAnimalsStayOnDryLand()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            float originalTimeScale = Time.timeScale;
            AsyncOperation unload = null;
            try
            {
                var habitat = Object.FindAnyObjectByType<ReserveWildlifeHabitat>();
                Assert.That(habitat, Is.Not.Null);
                var wildlife = habitat.GetComponentsInChildren<ReserveWildlife>();
                Assert.That(wildlife.Length, Is.EqualTo(102));
                Assert.That(wildlife.Count(a => a.Kind == ReserveWildlife.Species.Deer), Is.EqualTo(18));
                Assert.That(wildlife.Count(a => a.Kind == ReserveWildlife.Species.Moose), Is.EqualTo(6));
                var bird = wildlife.First(a => a.Kind == ReserveWildlife.Species.Crow);
                habitat.ReportNoise(bird.transform.position,30);
                var airborne = wildlife.Where(a => a.Airborne).ToArray();
                bool landed = false, launched = false;
                var starts = wildlife.Select(animal => animal.transform.position).ToArray();
                var traveled = new float[wildlife.Length];
                var terrain = Object.FindAnyObjectByType<Terrain>();
                var outside = terrain.GetPosition() - Vector3.one;
                Assert.That(habitat.IsInside(outside), Is.False);
                var lake = GameObject.Find("Lake_ForestLake").transform.position;
                Assert.That(habitat.IsWalkable(lake), Is.False);
                Assert.That(habitat.IsFlyable(lake), Is.True);
                Assert.That(habitat.IsFlyable(outside), Is.False);
                Time.timeScale = 4f;
                var finish = Time.time + 32f;
                do
                {
                    yield return new WaitForSeconds(.35f);
                    launched |= bird.Airborne;
                    landed |= airborne.Any(a => !a.Airborne);
                    for (int i = 0; i < wildlife.Length; i++)
                    {
                        var animal = wildlife[i];
                        var position = animal.transform.position;
                        Assert.That(habitat.IsInside(position), Is.True, animal.name);
                        if (!animal.Airborne)
                            Assert.That(habitat.IsWalkable(position), Is.True, animal.name);
                        else Assert.That(habitat.IsFlyable(position), Is.True, animal.name);
                        var displacement = Vector3.ProjectOnPlane(position - starts[i], Vector3.up).magnitude;
                        traveled[i] = Mathf.Max(displacement, traveled[i]);
                    }
                } while (Time.time < finish);
                Assert.IsTrue(launched, "Crow stayed grounded");
                Assert.IsTrue(landed, "No landings");
                Assert.That(traveled.Count(distance => distance > 1.5f), Is.GreaterThanOrEqualTo(40));
                foreach (var kind in new[] { ReserveWildlife.Species.Deer, ReserveWildlife.Species.Moose })
                {
                    var animal = wildlife.First(a => a.Kind == kind && habitat.RouteClear(
                        a.transform.position,a.transform.position + Vector3.forward*6,.92f));
                    var start = animal.transform.position;
                    habitat.ReportNoise(start-Vector3.forward*2,24);
                    yield return new WaitForSeconds(4);
                    Assert.That(animal.transform.position.z-start.z, Is.GreaterThan(1), kind.ToString());
                    Assert.That(animal.transform.position.y, Is.EqualTo(habitat.Height(animal.transform.position)).Within(.02f));
                }
                Assert.That(habitat.RouteClear(starts[0], outside, .24f), Is.False);
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                unload = SceneManager.UnloadSceneAsync(scene);
            }
            yield return unload;
        }

        [UnityTest]
        public IEnumerator CompactReserveProfilesDeskAndOutdoorTraversal()
        {
            const string path = "Assets/Scenes/LastWatchPrototype.unity";
            typeof(WorldAutoLoadController).GetField("freshScenePath", BindingFlags.Static | BindingFlags.NonPublic)
                .SetValue(null, path);
            yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByPath(path);
            AsyncOperation unload = null;
            try
            {
                var terrain = Object.FindAnyObjectByType<Terrain>();
                Assert.That(terrain.terrainData.size.x, Is.EqualTo(2048));
                VerifyRiverChannel(terrain);
                var horizon = GameObject.Find("Distant landscape");
                Assert.That(horizon.GetComponent<Collider>(), Is.Null);
                Assert.That(horizon.GetComponent<MeshRenderer>().enabled, Is.True);
                GameObject.Find("Start Shift-Button").GetComponent<Button>().onClick.Invoke();
                var player = Object.FindAnyObjectByType<TowerPlayerController>();
                yield return null;
                Assert.That(player.CanUseDesk, Is.True);
                Assert.That(GameObject.Find("Desk operations"), Is.Null, "The monitor must stay idle until approached and activated.");
                Assert.That(player.TryUseDesk(), Is.True);
                yield return null;
                CompositionRootPlayModeTests.FocusDeskMonitor(false);
                yield return null;
                var focusDeadline = Time.realtimeSinceStartup + 2f;
                while (GameObject.Find("Desk interaction prompt") && Time.realtimeSinceStartup < focusDeadline)
                    yield return null;
                var panel = GameObject.Find("Desk operations");
                Assert.That(GameObject.Find("Desk interaction prompt"), Is.Null, "a focused monitor has its own stand-up control");
                var screen = (RectTransform)panel.GetComponentInParent<Canvas>().transform;
                var corners = new Vector3[4];
                screen.GetWorldCorners(corners);
                var camera = Object.FindAnyObjectByType<ObservationCameraController>().TargetCamera;
                var lowerLeft = camera.WorldToViewportPoint(corners[0]);
                var upperRight = camera.WorldToViewportPoint(corners[2]);
                Assert.That(lowerLeft.x, Is.InRange(0f, .12f));
                Assert.That(upperRight.x, Is.InRange(.88f, 1f));
                Assert.That(upperRight.y - lowerLeft.y, Is.GreaterThan(.65f));
                Assert.That(panel.GetComponentInParent<Canvas>().renderMode, Is.EqualTo(RenderMode.WorldSpace));
                Assert.That(panel.transform.GetComponentInParent<Canvas>().transform.parent.name, Is.EqualTo("Watch-Terminal"));
                var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
                Assert.That(monitor.ChannelCount, Is.EqualTo(24));
                var previewLabel = GameObject.Find("Desk feeds").transform.Find("SOUTH POST/Channel strip/Channel").GetComponent<Text>();
                Assert.That(previewLabel.text, Does.Contain("05").And.Contain(LocalizationManager.T("operationsUi.ranger_base")));
                var legacyCanvas = GameObject.Find("Observation-Canvas").GetComponent<Canvas>();
                Assert.That(legacyCanvas.enabled, Is.False);
                CompositionRootPlayModeTests.FocusDeskMonitor(true);
                Assert.That(monitor.IsOpen, Is.True);
                monitor.PreviewChannel(0);
                yield return null;
                var feed = GameObject.Find("CCTV-Image").GetComponent<RawImage>();
                Assert.That(feed.GetComponentInParent<Canvas>().renderMode, Is.EqualTo(RenderMode.WorldSpace));
                // A cached preview stays visible until the selected channel renders its first HD frame.
                var deadline = Time.realtimeSinceStartup + 3f;
                while (feed.texture.width != 1280 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That((feed.texture.width, feed.texture.height), Is.EqualTo((1280, 720)));
                Assert.That(GameObject.Find("CCTV-Caption").GetComponent<Text>().text, Does.Contain("01").And.Contain(LocalizationManager.T("operationsUi.north_marshes")));
                GameObject.Find("Next Camera-Button").GetComponent<Button>().onClick.Invoke();
                Assert.That(GameObject.Find("CCTV-Caption").GetComponent<Text>().text, Does.Contain("02").And.Contain(LocalizationManager.T("operationsUi.south_forest")));
                yield return Measure("desk CCTV");
                monitor.Close();
                player.BeginWalking();
                Assert.That(player.IsWalking, Is.True);
                var motor = player.GetComponent<CharacterController>();
                motor.enabled = false;
                var stair = GameObject.Find("Tower approach").transform.position;
                var ground = stair + Vector3.right * 14f;
                ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y + .12f;
                player.transform.position = ground;
                motor.enabled = true;
                yield return Measure("outdoors");
                var forest = terrain.GetComponent<ReserveForestRenderer>();
                Assert.That(forest, Is.Not.Null);
                if (SystemInfo.supportsInstancing)
                {
                    Assert.That(terrain.treeDistance, Is.Zero);
                    Assert.That(forest.AdultTreeCount, Is.GreaterThan(20000));
                    Assert.That(terrain.drawTreesAndFoliage, Is.True);
                    // Story 005 pass 1 added the Poly Haven understory (Understory_*) on top of the 7 original layers.
                    var details = terrain.terrainData.detailPrototypes;
                    Assert.That(details.Length, Is.GreaterThanOrEqualTo(7));
                    Assert.That(details.Any(detail => detail.prototype &&
                        detail.prototype.name.StartsWith("Understory_", StringComparison.Ordinal)), Is.True,
                        "The forest understory details from story 005 are missing.");
                    Assert.That(terrain.detailObjectDistance, Is.EqualTo(36f));
                    Assert.That(terrain.detailObjectDensity, Is.EqualTo(.64f).Within(.001f));
                    Assert.That(forest.SubmittedTriangles, Is.GreaterThan(0));
                    Assert.That(forest.SubmittedBatches, Is.InRange(1, 450));
                }

                var prototypes = terrain.terrainData.treePrototypes;
                Assert.That(prototypes.Select(prototype => prototype.prefab.name), Is.EquivalentTo(new[] {
                    "Tree_DemoSpruce", "Rock_Boulder", "Tree_Pine", "Tree_Oak", "Tree_Birch", "Tree_OldGrowth"
                }));
                var instances = terrain.terrainData.treeInstances;
                var trees = instances.Where(tree => prototypes[tree.prototypeIndex].prefab.name != "Rock_Boulder").ToArray();
                Assert.That(trees.Length, Is.GreaterThan(20000));
                var dimensions = prototypes.Select(type => ReserveForestRenderer.PrefabTreeBounds(type.prefab)).ToArray();
                foreach (var tree in trees)
                {
                    var bounds = dimensions[tree.prototypeIndex];
                    var groundHeight = terrain.terrainData.GetInterpolatedHeight(tree.position.x, tree.position.z);
                    var bottom = tree.position.y * terrain.terrainData.size.y + bounds.min.y * tree.heightScale;
                    Assert.That(groundHeight - bottom, Is.InRange(.2f, .7f), "Embed each trunk in the ground.");
                    Assert.That(bottom + bounds.size.y * tree.heightScale - groundHeight,
                        Is.GreaterThanOrEqualTo(ReserveForestRenderer.MinimumAdultHeight));
                }
                if (SystemInfo.supportsInstancing)
                    Assert.That(forest.AdultTreeCount, Is.EqualTo(trees.Length));
                Assert.That(trees.All(tree =>
                    terrain.terrainData.GetInterpolatedHeight(tree.position.x, tree.position.z) <= ReserveForestRenderer.TreeLineHeight &&
                    terrain.terrainData.GetSteepness(tree.position.x, tree.position.z) <= ReserveForestRenderer.TreeSlopeLimit),
                    Is.True, "Legacy trees and terrain colliders must stay below the new tree line.");
                foreach (var prototype in prototypes)
                {
                    var lods = prototype.prefab.GetComponent<LODGroup>().GetLODs();
                    Assert.That(lods, Has.Length.EqualTo(3), prototype.prefab.name);
                    if (prototype.prefab.name != "Rock_Boulder")
                    {
                        var original = ((MeshRenderer)lods[0].renderers[0]).sharedMaterials;
                        Assert.That(original, Has.Length.EqualTo(2), prototype.prefab.name);
                        foreach (var lod in lods.Skip(1))
                        {
                            var renderer = (MeshRenderer)lod.renderers[0];
                            Assert.That(renderer.sharedMaterials, Is.EqualTo(original), prototype.prefab.name);
                            Assert.That(renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount, Is.EqualTo(original.Length));
                        }
                    }
                    long Count(LOD lod) => lod.renderers.Select(r => r.GetComponent<MeshFilter>().sharedMesh)
                        .Sum(mesh => Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i) / 3));
                    Assert.That(Count(lods[0]), Is.LessThanOrEqualTo(prototype.prefab.name == "Rock_Boulder" ? 800 : 2500), prototype.prefab.name);
                    Assert.That(Count(lods[2]), Is.LessThanOrEqualTo(300), prototype.prefab.name);
                }
                Assert.That(trees.Select(tree => tree.prototypeIndex).Distinct().Count(), Is.EqualTo(5));
                var origin = terrain.GetPosition();
                foreach (var approach in new[] { "Tower approach", "South tower stairs" })
                {
                    var center = GameObject.Find(approach).transform.position;
                    var distances = trees.Select(tree => origin + Vector3.Scale(tree.position, terrain.terrainData.size))
                        .Select(point => new Vector2(point.x - center.x, point.z - center.z).sqrMagnitude).ToArray();
                    Assert.That(distances.All(distance => distance >= 13.79f * 13.79f), Is.True,
                        $"{approach}: keep the tower access space clear.");
                    // Protected camera sightlines can open the foreground. Check the surrounding forest farther out.
                    Assert.That(distances.Count(distance => distance <= 120f * 120f), Is.GreaterThan(15),
                        $"{approach}: retain woodland beyond the cleared approaches.");
                }
                foreach (Transform camp in GameObject.Find("Campsites").transform)
                {
                    foreach (var name in new[] { "Campfire", "PicnicTable" })
                    {
                        var prop = camp.Find(name);
                        var clearance = prop.position.y - (terrain.SampleHeight(prop.position) + origin.y);
                        Assert.That(clearance, Is.InRange(-.01f, .08f), camp.name + "/" + name);
                    }

                    var car = camp.Find("Parking/Car");
                    var wheels = car.Cast<Transform>().Where(part => part.name == "Wheel").ToArray();
                    Assert.That(wheels, Has.Length.EqualTo(4), camp.name);
                    var contacts = wheels.Select(wheel =>
                    {
                        var pivot = wheel.localPosition;
                        var support = car.TransformPoint(new Vector3(pivot.x, 0f, pivot.z));
                        return support.y - (terrain.SampleHeight(support) + origin.y);
                    }).ToArray();
                    Assert.That(contacts.Average(), Is.InRange(-.065f, -.045f), camp.name + "/Parking/Car");
                    Assert.That(contacts.Max(), Is.LessThan(.12f), camp.name + "/Parking/Car floating tire");
                }
                const int bins = 48;
                var dense = trees.Select(tree => tree.position)
                    .GroupBy(position => new Vector2Int(Mathf.FloorToInt(position.x * bins), Mathf.FloorToInt(position.z * bins)))
                    .Where(tile => tile.Key.x > 8 && tile.Key.x < 38 && tile.Key.y > 8 && tile.Key.y < 39)
                    .OrderByDescending(tile => tile.Count()).First();
                Assert.That(dense.Count(), Is.GreaterThanOrEqualTo(20), "The dense test site must contain a stand of spaced adult trees.");
                var uv = (new Vector2(dense.Key.x, dense.Key.y) + Vector2.one * .5f) / bins;
                ground = terrain.GetPosition() + new Vector3(uv.x * terrain.terrainData.size.x, 0, uv.y * terrain.terrainData.size.z);
                ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y + .12f;
                motor.enabled = false;
                player.transform.position = ground;
                motor.enabled = true;
                yield return Measure("dense woodland");

                if (SystemInfo.supportsInstancing)
                {
                    var eye = camera.transform;
                    var forward = eye.rotation;
                    var reverse = Quaternion.Euler(0f, 180f, 0f) * forward;
                    player.enabled = false;
                    yield return null;
                    var forwardTrees = forest.VisibleHighDetailInstances;
                    var forwardTriangles = forest.SubmittedTriangles;
                    eye.rotation = reverse;
                    yield return null;
                    Assert.That(forest.VisibleHighDetailInstances, Is.GreaterThan(0),
                        "The direction behind the player needs its high-detail trees on the first frame.");
                    var reverseTriangles = forest.SubmittedTriangles;
                    eye.rotation = forward;
                    yield return null;
                    Assert.That(forest.VisibleHighDetailInstances, Is.EqualTo(forwardTrees));
                    Assert.That(forest.SubmittedTriangles, Is.EqualTo(forwardTriangles));
                    eye.rotation = reverse;
                    yield return null;
                    Assert.That(forest.SubmittedTriangles, Is.EqualTo(reverseTriangles));
                    Assert.That(forest.TestedForestCells, Is.LessThan(forest.ForestCellCount / 2));
                    eye.rotation = forward;
                    player.enabled = true;
                }

                var fire = GameObject.Find("American roadside corridor").transform.GetChild(0).position;
                ground = fire + Vector3.back * 20f;
                ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y + .12f;
                motor.enabled = false;
                player.transform.position = ground;
                motor.enabled = true;
                yield return Measure("central hub");
                yield return VerifyWorldDetails(terrain, player, camera);

            }
            finally { unload = SceneManager.UnloadSceneAsync(scene); }
            yield return unload;
        }

        private static IEnumerator VerifyWorldDetails(Terrain terrain, TowerPlayerController player, Camera camera)
        {
            var approach = GameObject.Find("Tower approach").transform;
            var sign = Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)
                .Where(text => text.name == "Sector boundary label")
                .OrderBy(text => (text.transform.position - approach.position).sqrMagnitude).First();
            var renderer = sign.GetComponent<MeshRenderer>();
            var motor = player.GetComponent<CharacterController>();
            var originalPosition = player.transform.position;
            var originalView = camera.transform.position;
            var originalRotation = camera.transform.rotation;
            var originalField = camera.fieldOfView;
            var review = Environment.GetEnvironmentVariable("LAST_WATCH_WORLD_REVIEW");
            var properties = new MaterialPropertyBlock();
            var nearPoint = sign.transform.position;
            var front = -sign.transform.forward;
            player.enabled = motor.enabled = false;
            try
            {
                foreach (var distance in new[] { 5f, 3f, 1.5f })
                {
                    var eye = nearPoint + front * distance;
                    player.transform.position = eye - Vector3.up * 1.63f;
                    camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(nearPoint - eye));
                    yield return null;
                    yield return null;
                    Assert.That(renderer.enabled, Is.EqualTo(distance < 4f));
                    if (!renderer.enabled) continue;
                    Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("The Last Watch/Painted Sign"));
                    Assert.That(renderer.sharedMaterial.mainTexture, Is.Not.Null);
                    renderer.GetPropertyBlock(properties);
                    Assert.That(properties.GetFloat("_Proximity"), Is.EqualTo(distance > 2f ? .5f : 1f).Within(.003f));
                    if (distance < 2f && !string.IsNullOrEmpty(review))
                    {
                        ScreenCapture.CaptureScreenshot(review + "-sign.png");
                        yield return new WaitForSecondsRealtime(.3f);
                    }
                }

                foreach (var name in new[] { "North stair lantern", "South stair lantern" })
                {
                    var lantern = GameObject.Find(name).transform;
                    var ground = terrain.GetPosition().y + terrain.SampleHeight(lantern.position);
                    Assert.That(lantern.position.y, Is.EqualTo(ground).Within(.015f));
                    Assert.That(lantern.Find("Lower landing post").GetComponent<BoxCollider>(), Is.Not.Null);
                    var diffuser = lantern.Find("Lower landing lens");
                    var beam = lantern.Find("Path pool").GetComponent<Light>();
                    Assert.That(beam.type, Is.EqualTo(LightType.Spot));
                    Assert.That(beam.shadows, Is.EqualTo(LightShadows.Soft));
                    Assert.That(beam.transform.forward.y, Is.LessThan(-.8f));
                    Assert.That(beam.transform.position.y - ground, Is.InRange(2f, 2.4f));
                    Assert.That(diffuser.position.y - beam.transform.position.y, Is.InRange(.02f, .08f));
                    if (name == "North stair lantern" && !string.IsNullOrEmpty(review))
                    {
                        var eye = lantern.position - lantern.forward * 3.2f + lantern.right * 1.5f + Vector3.up * 1.45f;
                        var target = lantern.position + Vector3.up * 1.28f;
                        camera.fieldOfView = 53f;
                        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                        yield return new WaitForSecondsRealtime(.3f);
                        ScreenCapture.CaptureScreenshot(review + "-lantern.png");
                        yield return new WaitForSecondsRealtime(.3f);
                    }
                }
            }
            finally
            {
                player.transform.position = originalPosition;
                camera.transform.SetPositionAndRotation(originalView, originalRotation);
                camera.fieldOfView = originalField;
                motor.enabled = player.enabled = true;
            }
        }

        private static void VerifyRiverChannel(Terrain terrain)
        {
            var water = GameObject.Find("River_North").GetComponent<MeshFilter>();
            var mesh = water.sharedMesh;
            var uv = mesh.uv;
            var positions = mesh.vertices;
            var rows = Enumerable.Range(0, positions.Length).GroupBy(i => uv[i].y).OrderBy(row => row.Key)
                .Select(row =>
                {
                    var a = water.transform.TransformPoint(positions[row.First(i => uv[i].x < .5f)]);
                    var b = water.transform.TransformPoint(positions[row.First(i => uv[i].x > .5f)]);
                    return (Center: (a + b) * .5f, Width: Vector3.Distance(a, b));
                }).ToArray();
            Assert.That(rows.Length, Is.GreaterThan(300));
            Assert.That(rows[0].Width, Is.LessThan(5f));
            Assert.That(rows[60].Width, Is.InRange(10f, 12f));
            for (int i = 1; i < rows.Length; i++)
            {
                var center = rows[i].Center;
                var delta = rows[i - 1].Center - center;
                var distance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
                Assert.That(delta.y / distance, Is.InRange(-.0001f, .0221f));
                if (i < 3 || center.x < terrain.GetPosition().x || center.x > terrain.GetPosition().x + terrain.terrainData.size.x) continue;
                Assert.That(center.y - terrain.SampleHeight(center) - terrain.GetPosition().y,
                    Is.GreaterThan(.15f), $"River section {i} must have water above its bed.");
            }
        }

        private static IEnumerator Measure(string phase)
        {
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            long bytes = 0, changes = 0;
            using var draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1);
            using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", 1);
            using var cpu = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            for (var i = 0; i < 40; i++) yield return null;
            var lengths = new float[90];
            var draws = new long[90];
            var threads = new long[90];
            var counts = new long[90];
            var start = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < lengths.Length; i++)
            {
                yield return null;
                var now = Time.realtimeSinceStartupAsDouble;
                lengths[i] = (float)((now - start) * 1000.0);
                start = now;
                if (passes.Valid) changes += passes.LastValue;
                if (gc.Valid) bytes += gc.LastValue;
                if (draw.Valid) draws[i] = draw.LastValue;
                if (triangles.Valid) counts[i] = triangles.LastValue;
                if (cpu.Valid) threads[i] = cpu.LastValue;
            }
            Array.Sort(lengths);
            Array.Sort(draws);
            Array.Sort(threads);
            Array.Sort(counts);
            Debug.Log($"RESERVE PROFILE {phase} {Screen.width}x{Screen.height} Metal={SystemInfo.graphicsDeviceType}: " +
                $"frame median {lengths[44]:F1}ms, p95 {lengths[85]:F1}ms; draw calls median {draws[44]}, " +
                $"SetPass avg {changes/90}, GC bytes avg {bytes/90}, triangles median {counts[44]}, main thread median {threads[44] / 1_000_000d:F1}ms");
        }
    }
}
