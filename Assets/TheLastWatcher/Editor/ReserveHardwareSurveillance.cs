using System;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        private static void AuditSurveillance(Transform[] towers, Terrain terrain)
        {
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var settings = new SerializedObject(monitor);
            var channels = settings.FindProperty("channels");
            var towerViews = settings.FindProperty("towerPoleViews");
            if (channels.arraySize != 10 || towerViews.arraySize != 4)
                throw new InvalidOperationException("Review the changed list of reserve CCTV inputs.");

            var materials = new[]
            {
                PaintedMetal("Hardware_CctvAlloy", new Color(.67f, .66f, .58f), .37f, .27f),
                LWAssets.Mat("Hardware_CctvGasket", new Color(.08f, .091f, .084f), .24f),
                LWAssets.Mat("Hardware_CctvLens", new Color(.036f, .086f, .105f), .92f, .44f),
                LWAssets.Mat("Hardware_CctvFasteners", new Color(.60f, .63f, .62f), .48f, .73f)
            };
            var model = BuildCctvMesh();
            var allPosts = Find("Reserve security cameras");
            var allHeads = allPosts.Cast<Transform>().Select(post => post.Find("Camera head")).Where(head => head).ToArray();
            foreach (var head in allHeads)
            {
                foreach (var renderer in head.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
                InstallMesh(head, "Weatherproof CCTV housing", model, materials);
                StylePost(head.parent, head, materials);
                var oldLight = head.parent.Find("Sector spotlight housing");
                if (oldLight) oldLight.gameObject.SetActive(false);
                foreach (var lamp in head.parent.GetComponentsInChildren<Light>(true).Where(light => light.name == "Sector spotlight"))
                    lamp.gameObject.SetActive(false);
            }

            var hall = Find("Emergency apparatus hall with three bays");
            var motel = Find("Three motel wings");
            var parking = Find("Park Ranger SUV");
            var cruiser = Find("Police cruiser");
            var dock = Find("North Dock");
            Vector3 Camp(string name) => Find(name).Find("Campfire").position + Vector3.up * .58f;
            var targets = new[]
            {
                dock.TransformPoint(new Vector3(0, .65f, 2.8f)), Vector3.zero,
                Camp("Camp_LakesideCamp"), Vector3.zero,
                (parking.position + cruiser.position) * .5f + Vector3.up * .85f,
                hall.TransformPoint(new Vector3(0, 3.65f, 13.6f)),
                motel.TransformPoint(new Vector3(-1f, 2.1f, -29f)),
                Camp("Camp_ForestLakeCamp"),
                Camp("Camp_RiverValleyCamp"),
                Vector3.zero
            };
            var fieldsOfView = new[] { 44f, 43f, 54f, 44f, 43f, 52f, 56f, 52f, 55f, 49f };
            var towerSubjects = new Vector3[2];
            for (int i = 0; i < towerViews.arraySize; i++)
            {
                var tower = towers[i / 2];
                var center = tower.position;
                var baseHeight = Ground(terrain, center).y;
                var focus = new Vector3(center.x, (baseHeight + center.y + 5.55f) * .5f, center.z);
                towerSubjects[i / 2] = focus;
                var mount = (Transform)towerViews.GetArrayElementAtIndex(i).objectReferenceValue;
                Aim(mount, focus);
                FrameCheck(mount, focus, 48, .8f, $"Tower {i / 2 + 1}, camera {i % 2 + 1}");
                FrameCheck(mount, new Vector3(center.x, center.y + 5.5f, center.z), 48, .8f, "Tower roof");
                FrameCheck(mount, new Vector3(center.x, baseHeight, center.z), 48, .8f, "Tower approach");
            }
            targets[1] = towerSubjects[1];

            var north = towers[0];
            var hub = Find("CentralHub").position;
            var forward = Vector3.ProjectOnPlane(hub - north.position, Vector3.up).normalized;
            // Mount the overview unit to the tower roof. The ground post remains inward-facing.
            var local = north.InverseTransformDirection(forward);
            var faceDistance = 4.72f / Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.z));
            Recreate(north, "Reserve overview camera bracket", out var overlook);
            var anchor = local * faceDistance;
            anchor.y = RoofSurfaceAt(north, anchor) - .035f;
            overlook.localPosition = anchor;
            overlook.rotation = Quaternion.LookRotation(forward);
            var bracket = new MeshBuilder(1);
            Box(bracket, 0, new Vector3(0, .045f, 0), new Vector3(.33f, .094f, .46f));
            Box(bracket, 0, new Vector3(0, .39f, .10f), new Vector3(.092f, .72f, .14f));
            Beam(bracket, 0, new Vector3(0, .67f, .10f), new Vector3(0, .69f, .34f), .093f, .08f);
            InstallMesh(overlook, "Bolted roof bracket", SaveMesh(bracket, "ReserveHardware_OverlookBracket"), materials[3]);
            var overviewHead = AddNode(overlook, "Camera head", new Vector3(0, .83f, .34f));
            InstallMesh(overviewHead, "Weatherproof CCTV housing", model, materials);
            var overviewMount = AddNode(overviewHead, "Feed mount");
            targets[9] = Ground(terrain, overviewHead.position + forward * 175f) + Vector3.up * 3.5f;

            var hillRoad = new SampledPath();
            var road = LWLayout.BuildRoads(terrain.terrainData.size.x).Single(path => path.name == "Road_Main");
            var sampler = new LWTerrain(new LWSettings
            {
                size = (int)terrain.terrainData.size.x, height = terrain.terrainData.size.y,
                heightmapResolution = terrain.terrainData.heightmapResolution, compactReserve = true
            });
            sampler.SamplePath(road, hillRoad, 2f);
            var westPost = Find("CAM 04 - WEST ACCESS ROAD");
            var roadLine = hillRoad.p.Select(uv => terrain.GetPosition() +
                new Vector3(uv.x * terrain.terrainData.size.x, 0f, uv.y * terrain.terrainData.size.z)).ToArray();
            var oldRoadFocus = westPost.position + new Vector3(-13f, 0, 12f);
            oldRoadFocus.y = 0;
            var closestRoad = roadLine.OrderBy(point => (point - oldRoadFocus).sqrMagnitude).First();
            var roadDelta = Vector3.ProjectOnPlane(closestRoad - westPost.position, Vector3.up);
            targets[3] = Ground(terrain, roadDelta.sqrMagnitude < 28f * 28f ? closestRoad : oldRoadFocus) + Vector3.up * .95f;

            for (int i = 0; i < channels.arraySize; i++)
            {
                var channel = channels.GetArrayElementAtIndex(i);
                var mountProperty = channel.FindPropertyRelative("mount");
                if (i == 9) mountProperty.objectReferenceValue = overviewMount;
                var mount = (Transform)mountProperty.objectReferenceValue;
                if (i == 5)
                    mount.parent.parent.position = Ground(terrain, hall.TransformPoint(new Vector3(-2.8f, 0, 55.5f)));
                if (i == 6)
                    mount.parent.parent.position = Ground(terrain, motel.TransformPoint(new Vector3(-6f, 0, 14.1f)));
                Aim(mount, targets[i]);
                channel.FindPropertyRelative("fieldOfView").floatValue = fieldsOfView[i];
                channel.FindPropertyRelative("farClip").floatValue = i == 9 ? 470f : 0f;
                var label = channel.FindPropertyRelative("label").stringValue;
                FrameCheck(mount, targets[i], fieldsOfView[i], 16f / 9f, label);
                if (i == 5)
                    foreach (float x in new[] { -27f, 27f })
                        FrameCheck(mount, hall.TransformPoint(new Vector3(x, 5f, 13.8f)), fieldsOfView[i], 16f / 9f, "Fire station frontage");
            }
            settings.ApplyModifiedPropertiesWithoutUndo();

            foreach (var camera in Find("Campsites").GetComponentsInChildren<Transform>(true).Where(node => node.name == "CCTV_Camera"))
            {
                var head = camera.Find("Head");
                var campfire = camera.parent.Find("Campfire");
                if (!head || !campfire) continue;
                foreach (var renderer in head.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled = false;
                head.rotation = Quaternion.LookRotation(campfire.position - head.position);
                InstallMesh(head, "Weatherproof CCTV housing", model, materials);
            }
        }

        private static void Aim(Transform mount, Vector3 target)
        {
            var head = mount.parent;
            head.rotation = Quaternion.LookRotation(target - head.position);
            mount.SetLocalPositionAndRotation(new Vector3(0, 0, .55f), Quaternion.identity);
        }

        private static void FrameCheck(Transform mount, Vector3 target, float field, float aspect, string name)
        {
            var point = mount.InverseTransformPoint(target);
            var halfHeight = point.z * Mathf.Tan(field * .5f * Mathf.Deg2Rad);
            if (point.z < 2f || Mathf.Abs(point.y) >= halfHeight * .97f || Mathf.Abs(point.x) >= halfHeight * aspect * .97f)
                throw new InvalidOperationException($"CCTV framing excludes {name} (camera space {point:F2}).");
            Debug.Log($"CCTV framing · {name} · {point.z:F1} m · vertical FOV {field:F0}°");
        }

        private static Vector3 Ground(Terrain terrain, Vector3 point)
        {
            point.y = terrain.SampleHeight(point) + terrain.GetPosition().y;
            return point;
        }

        private static float RoofSurfaceAt(Transform tower, Vector3 position)
        {
            var mesh = tower.Find("Steel exterior/Watchtower_Steel").GetComponent<MeshFilter>();
            var meshToTower = tower.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
            var vertices = mesh.sharedMesh.vertices;
            var triangles = mesh.sharedMesh.triangles;
            var highest = float.NegativeInfinity;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = meshToTower.MultiplyPoint3x4(vertices[triangles[i]]);
                var b = meshToTower.MultiplyPoint3x4(vertices[triangles[i + 1]]) - a;
                var c = meshToTower.MultiplyPoint3x4(vertices[triangles[i + 2]]) - a;
                var area = b.x * c.z - b.z * c.x;
                if (Mathf.Abs(area) < .001f) continue;
                var offset = position - a;
                var u = (offset.x * c.z - offset.z * c.x) / area;
                var v = (b.x * offset.z - b.z * offset.x) / area;
                if (u >= -.001f && v >= -.001f && u + v <= 1.001f)
                    highest = Mathf.Max(highest, a.y + u * b.y + v * c.y);
            }
            if (highest < 4f) throw new InvalidOperationException("The overview bracket must sit on the tower roof.");
            return highest;
        }

        private static void StylePost(Transform post, Transform head, Material[] materials)
        {
            var pole = post.Find("Camera pole");
            if (!pole) return;
            var band = post.Find("Identification band");
            if (band)
            {
                band.GetComponent<MeshRenderer>().sharedMaterial = materials[3];
                band.localScale *= band.localScale.x > .42f ? .83f : 1f;
            }
            Recreate(post, "Camera junction box and cable", out var details);
            var mesh = new MeshBuilder(4);
            var height = head.localPosition.y;
            Box(mesh, 0, new Vector3(.18f, height - .91f, -.03f), new Vector3(.165f, .29f, .22f), bevel: .019f);
            Box(mesh, 3, new Vector3(.127f, height - .57f, 0), new Vector3(.29f, .04f, .053f));
            Box(mesh, 3, new Vector3(.127f, height - 1.2f, 0), new Vector3(.29f, .039f, .053f));
            Cable(mesh, 1, .013f, new Vector3(.185f, height - 1.055f, -.01f), new Vector3(.197f, height - 1.23f, -.006f),
                new Vector3(.162f, height - 1.36f, 0), new Vector3(.13f, height - 1.39f, .06f), new Vector3(.115f, height - 1.47f, .09f));
            Box(mesh, 3, Vector3.up * .37f, new Vector3(.39f, .072f, .39f), bevel: .014f);
            foreach (float x in new[] { -.141f, .141f })
                foreach (float z in new[] { -.141f, .141f })
                    Bolt(mesh, 3, new Vector3(x, .41f, z), Vector3.up, .025f);
            InstallMesh(details, "Galvanized mounting hardware", SaveMesh(mesh, $"ReserveHardware_Post_{post.name.Substring(4, 2)}"),
                materials[0], materials[1], materials[2], materials[3]);
        }

        private static Mesh BuildCctvMesh()
        {
            var mesh = new MeshBuilder(4);
            // Recess the lens behind the leading edge of the rolled metal hood.
            Box(mesh, 0, new Vector3(0, .012f, .024f), new Vector3(.44f, .30f, .69f), bevel: .042f);
            Box(mesh, 3, new Vector3(0, .155f, .105f), new Vector3(.49f, .075f, .81f), bevel: .024f);
            Box(mesh, 0, new Vector3(0, .135f, .443f), new Vector3(.482f, .062f, .15f),
                Quaternion.Euler(10f, 0, 0), .024f);
            Box(mesh, 1, new Vector3(0, .001f, .368f), new Vector3(.37f, .229f, .043f), bevel: .016f);
            Lathe(mesh, 3, new Vector3(-.023f, .004f, .39f), Vector3.forward, 24,
                (0f, .087f), (.015f, .087f), (.025f, .076f), (.025f, .06f), (.012f, .058f));
            Lathe(mesh, 2, new Vector3(-.023f, .004f, .40f), Vector3.forward, 24,
                (0, .06f), (.006f, .05f), (.011f, 0));
            foreach (var x in new[] { -.15f, .14f })
                foreach (var y in new[] { -.077f, .076f })
                    Bolt(mesh, 3, new Vector3(x, y, .39f), Vector3.forward, .013f);
            foreach (var side in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    Box(mesh, 0, new Vector3(side * .219f, -.08f, -.18f + i * .082f),
                        new Vector3(.029f, .055f, .028f), bevel: .007f);
            Box(mesh, 3, new Vector3(0, -.152f, -.062f), new Vector3(.22f, .073f, .30f), bevel: .019f);
            Lathe(mesh, 3, new Vector3(0, -.31f, -.046f), Vector3.up, 16,
                (0, .107f), (.065f, .107f), (.12f, .072f), (.155f, .071f));
            Cable(mesh, 1, .015f, new Vector3(.102f, -.084f, -.315f), new Vector3(.103f, -.184f, -.351f),
                new Vector3(.086f, -.25f, -.339f), new Vector3(.058f, -.29f, -.27f), new Vector3(.067f, -.29f, -.1f));
            return SaveMesh(mesh, "ReserveHardware_Cctv");
        }
    }
}
