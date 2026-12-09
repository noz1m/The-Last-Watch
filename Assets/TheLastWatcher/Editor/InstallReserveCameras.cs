using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class InstallReserveCameras
    {
        private const string Path = "Assets/Scenes/LastWatchPrototype.unity";

        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(Path);
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var stations = Object.FindAnyObjectByType<DispatcherStations>();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var south = GameObject.Find("South watchtower").transform;
            var setup = new SerializedObject(monitor);
            var channels = setup.FindProperty("channels");
            if (channels.arraySize != 4) throw new InvalidOperationException("Expected four legacy camera feeds.");
            var mounts = new Transform[4];
            for (var i = 0; i < mounts.Length; i++)
                mounts[i] = (Transform)channels.GetArrayElementAtIndex(i).FindPropertyRelative("mount").objectReferenceValue;
            var map = mounts[0].parent;
            var posts = new GameObject("Reserve security cameras").transform;
            posts.SetParent(map, false);

            var toggle = (Button)setup.FindProperty("toggleButton").objectReferenceValue;
            var power = Object.Instantiate(toggle.gameObject, toggle.transform.parent, false).GetComponent<Button>();
            power.name = "Camera power-Button";
            ((RectTransform)power.transform).sizeDelta = new Vector2(146f, 34f);
            power.transform.SetSiblingIndex(toggle.transform.GetSiblingIndex() + 1);
            power.gameObject.SetActive(false);
            var southDesk = south.Find("Watch-Terminal/Desk feeds");
            if (southDesk) southDesk.gameObject.SetActive(false);
            Set(setup, "southDesk", southDesk ? southDesk.gameObject : null);
            Set(setup, "stations", stations);
            Set(setup, "powerButton", power);
            Set(setup, "powerLabel", power.GetComponentInChildren<Text>(true));
            var panel = (GameObject)setup.FindProperty("feedPanel").objectReferenceValue;
            panel.transform.Find("Recorder controls/Instructions").GetComponent<Text>().text =
                "Select a feed   [1–9, 0 for CAM 10]";
            Vector3 MapPoint(Vector2 uv) => terrain.GetPosition() +
                new Vector3(uv.x * terrain.terrainData.size.x, 0, uv.y * terrain.terrainData.size.z);
            Vector3 At(string name) => GameObject.Find(name).transform.position;
            var sites = new[] {
                ("north-dock", "NORTH DOCK", MapPoint(LWLayout.Lakes[0].c + new Vector2(-.045f, -.032f)), new Vector2(-12, -17), 1.5f),
                ("south-post", "SOUTH POST", south.position + new Vector3(4, 0, -10), new Vector2(10, -14), 9f),
                ("east-camp", "EAST CAMPGROUND", MapPoint(LWLayout.Camps[1].c), new Vector2(13, -17), 1.5f),
                ("west-road", "WEST ACCESS ROAD", MapPoint(new Vector2(.124f, .49f)), new Vector2(14, -12), 1.5f),
                ("north-tower", "NORTH TOWER APPROACH", north.position + new Vector3(3, 0, -3), new Vector2(-10, -16), 8f),
                ("ranger-base", "RANGER BASE", At("RangerBase") + Vector3.back * 19f, new Vector2(-15, -20), 1.6f),
                ("fire-station", "FIRE STATION GARAGES", At("FireStation") + Vector3.back * 18f, new Vector2(23, -19), 2f),
                ("motel", "SEVER MOTEL PARKING", At("MotelParking"), new Vector2(19, -18), 1.5f),
                ("forest-lake", "FOREST LAKE CAMPGROUND", MapPoint(LWLayout.Camps[4].c), new Vector2(-16, -17), 1.5f),
                ("river-valley", "RIVER VALLEY CAMPGROUND", MapPoint(LWLayout.Camps[3].c), new Vector2(13, -17), 1.5f)
            };
            LWAssets.Begin();
            var steel = LWAssets.Mat("SecurityCamera_Pole", new Color(.23f, .28f, .30f), .32f, .2f);
            var housing = LWAssets.Mat("SecurityCamera_Housing", new Color(.73f, .79f, .80f), .23f);
            var lens = LWAssets.Mat("SecurityCamera_Lens", new Color(.05f, .12f, .16f), .65f);
            var marker = LWAssets.Mat("SecurityCamera_Marker", new Color(.94f, .62f, .13f), .2f);
            var clearings = new List<(Vector3 position, Vector3 target)>();
            channels.arraySize = sites.Length;
            for (var index = 0; index < sites.Length; index++)
            {
                var (id, title, site, offset, aimHeight) = sites[index];
                var ground = Ground(terrain, site + new Vector3(offset.x, 0, offset.y));
                var target = Ground(terrain, site) + Vector3.up * aimHeight;
                var post = new GameObject($"CAM {index + 1:00} - {title}").transform;
                post.SetParent(posts, false);
                post.position = ground;
                var height = Mathf.Max(9.2f, target.y - ground.y + 4.8f);
                Part(post, "Concrete foot", new Vector3(0, .18f, 0), new Vector3(1.25f, .4f, 1.25f), steel);
                Part(post, "Camera pole", Vector3.up * height / 2f, new Vector3(.36f, height, .36f), steel, PrimitiveType.Cylinder);
                Part(post, "Identification band", Vector3.up * (height - 1.15f), new Vector3(.39f, .33f, .39f), marker);
                var head = new GameObject("Camera head").transform;
                head.SetParent(post, false);
                head.localPosition = Vector3.up * (height + .37f);
                head.rotation = Quaternion.LookRotation(target - head.position);
                Part(head, "Camera body", Vector3.zero, new Vector3(.82f, .62f, 1.18f), housing);
                Part(head, "Weather hood", new Vector3(0, .35f, .12f), new Vector3(.99f, .13f, 1.37f), housing);
                Part(head, "Front plate", new Vector3(0, 0, .603f), new Vector3(.68f, .49f, .07f), lens);
                Part(head, "Optical lens", new Vector3(0, 0, .665f), new Vector3(.39f, .35f, .07f), lens);
                Part(head, "Channel marking", new Vector3(-.35f, 0, .635f), new Vector3(.10f, .43f, .045f), marker);
                var mount = index < mounts.Length ? mounts[index] : new GameObject("Feed mount").transform;
                mount.SetParent(head, false);
                mount.SetLocalPositionAndRotation(new Vector3(0, 0, .75f), Quaternion.identity);
                var channel = channels.GetArrayElementAtIndex(index);
                channel.FindPropertyRelative("zoneId").stringValue = id;
                channel.FindPropertyRelative("label").stringValue = title;
                channel.FindPropertyRelative("mount").objectReferenceValue = mount;
                if (index >= mounts.Length) channel.FindPropertyRelative("deskImage").objectReferenceValue = null;
                clearings.Add((ground, target));
            }
            setup.ApplyModifiedPropertiesWithoutUndo();

            // Move trunks away from poles and the short line of sight to each monitored site.
            var trees = terrain.terrainData.treeInstances;
            var origin = terrain.GetPosition();
            var size = terrain.terrainData.size;
            var prototypes = terrain.terrainData.treePrototypes;
            var boulder = Array.FindIndex(prototypes, prototype => prototype.prefab.name == "Rock_Boulder");
            var moved = 0;
            foreach (ref var tree in trees.AsSpan())
            {
                if (tree.prototypeIndex == boulder) continue;
                var xz = new Vector2(origin.x + tree.position.x * size.x, origin.z + tree.position.z * size.z);
                foreach (var sight in clearings)
                {
                    var a = new Vector2(sight.position.x, sight.position.z);
                    var b = new Vector2(sight.target.x, sight.target.z);
                    if ((xz - a).sqrMagnitude > 42f * 42f) continue;
                    var baseline = b - a;
                    var t = Mathf.Clamp01(Vector2.Dot(xz - a, baseline) / baseline.sqrMagnitude);
                    var nearest = a + t * baseline;
                    var side = new Vector2(-baseline.y, baseline.x).normalized;
                    var lateral = Vector2.Dot(side, xz - nearest);
                    if ((xz - nearest).sqrMagnitude >= 4.1f * 4.1f) continue;
                    var shift = Mathf.Sign(lateral) * (4.8f + Mathf.Abs(Mathf.Sin(tree.rotation))) - lateral;
                    xz += side * shift;
                    moved++;
                }
                tree.position = new Vector3((xz.x - origin.x) / size.x, tree.position.y, (xz.y - origin.z) / size.z);
            }
            terrain.terrainData.SetTreeInstances(trees, true);
            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save camera network.");
            ExpandPlayableReserve.Validate();
            Debug.Log($"RESERVE CAMERAS: {posts.childCount} distinct zones, {moved} vegetation adjustments.");
        }

        private static void Set(SerializedObject binding, string field, Object value) =>
            binding.FindProperty(field).objectReferenceValue = value;

        private static Vector3 Ground(Terrain terrain, Vector3 point)
        {
            point.y = terrain.GetPosition().y + terrain.SampleHeight(point);
            return point;
        }

        private static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            PrimitiveType shape = PrimitiveType.Cube)
        {
            var piece = GameObject.CreatePrimitive(shape);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = shape == PrimitiveType.Cylinder ? new Vector3(scale.x, scale.y / 2f, scale.z) : scale;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(piece.GetComponent<Collider>());
        }
    }
}
