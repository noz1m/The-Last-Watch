using System;
using System.Collections.Generic;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class InstallTowerCameraPairs
    {
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var stations = Object.FindAnyObjectByType<DispatcherStations>();
            var player = Object.FindAnyObjectByType<TowerPlayerController>();
            var posts = GameObject.Find("Reserve security cameras").transform;
            var settings = new SerializedObject(monitor);
            var channels = settings.FindProperty("channels");
            if (channels.arraySize != 10) throw new InvalidOperationException("Expected ten existing surveillance channels.");
            channels.arraySize = 12;
            var panel = (GameObject)settings.FindProperty("feedPanel").objectReferenceValue;
            panel.transform.Find("Recorder controls/Instructions").GetComponent<Text>().text =
                "Feeds [1–9, 0]   •   All 12 [PgUp / PgDn]";

            var tracking = posts.gameObject.AddComponent<TowerTrackingNetwork>();
            var trackingSettings = new SerializedObject(tracking);
            trackingSettings.FindProperty("stations").objectReferenceValue = stations;
            trackingSettings.FindProperty("localDispatcher").objectReferenceValue = player.transform;
            trackingSettings.FindProperty("remoteDispatcher").objectReferenceValue =
                new SerializedObject(stations).FindProperty("partnerAnchor").objectReferenceValue;
            var sensors = trackingSettings.FindProperty("sensors");
            sensors.arraySize = 4;
            var corridors = new List<(Vector2 eye, Vector2 tower)>();

            AddPair(0, 4, 10, "NORTH", "Tower approach", "Prototype-Tower-Room");
            AddPair(1, 1, 11, "SOUTH", "South tower stairs", "South watchtower");
            settings.ApplyModifiedPropertiesWithoutUndo();
            trackingSettings.ApplyModifiedPropertiesWithoutUndo();
            var adjusted = ClearSightlines(terrain, corridors);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save tower cameras.");
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            Debug.Log($"TOWER COVERAGE: four full-height views, four tracking sensors, {adjusted} trees moved.");

            void AddPair(int towerId, int firstChannel, int secondChannel, string name, string approachName, string roomName)
            {
                var foundation = GameObject.Find(approachName).transform.position;
                var room = GameObject.Find(roomName).transform.position;
                var first = channels.GetArrayElementAtIndex(firstChannel);
                var originalMount = (Transform)first.FindPropertyRelative("mount").objectReferenceValue;
                var original = originalMount.parent.parent;
                var duplicate = Object.Instantiate(original.gameObject, posts, false).transform;
                Place(firstChannel, original, originalMount, -1, 0);
                Place(secondChannel, duplicate, duplicate.Find("Camera head").GetChild(duplicate.Find("Camera head").childCount - 1), 1, 1);

                void Place(int channel, Transform post, Transform mount, int sign, int side)
                {
                    var footing = foundation + new Vector3(sign * 25f, 0, sign * 25f);
                    footing.y = terrain.GetPosition().y + terrain.SampleHeight(footing);
                    post.position = footing;
                    var head = post.Find("Camera head");
                    var height = Mathf.Max(12.8f, room.y - footing.y - 1f);
                    var pole = post.Find("Camera pole");
                    pole.localPosition = Vector3.up * (height * .5f);
                    pole.localScale = new Vector3(.36f, height * .5f, .36f);
                    post.Find("Identification band").localPosition = Vector3.up * (height - 1.15f);
                    head.localPosition = Vector3.up * (height + .37f);
                    var target = new Vector3(room.x, (foundation.y + room.y + 5.52f) * .5f, room.z);
                    head.rotation = Quaternion.LookRotation(target - head.position);
                    var heading = sign < 0 ? "SW" : "NE";
                    var title = towerId == 1 && side == 0 ? "SOUTH POST · TOWER SW" : $"{name} TOWER {heading}";
                    post.name = $"CAM {channel + 1:00} - {title}";
                    var binding = channels.GetArrayElementAtIndex(channel);
                    var zone = $"{name.ToLowerInvariant()}-tower-{heading.ToLowerInvariant()}";
                    binding.FindPropertyRelative("zoneId").stringValue = zone;
                    binding.FindPropertyRelative("label").stringValue = title;
                    binding.FindPropertyRelative("mount").objectReferenceValue = mount;
                    if (channel >= 10) binding.FindPropertyRelative("deskImage").objectReferenceValue = null;
                    else if (binding.FindPropertyRelative("deskImage").objectReferenceValue is RawImage desk)
                    {
                        var caption = desk.transform.parent.Find("Channel")?.GetComponent<Text>();
                        if (caption) caption.text = $"{channel + 1:00}  {title}";
                    }

                    var sensor = sensors.GetArrayElementAtIndex(towerId * 2 + side);
                    sensor.FindPropertyRelative("id").stringValue = zone;
                    sensor.FindPropertyRelative("tower").enumValueIndex = towerId;
                    sensor.FindPropertyRelative("origin").objectReferenceValue = post;
                    sensor.FindPropertyRelative("radius").floatValue = 45f;
                    var sensorBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sensorBody.name = "Tracking sensor";
                    sensorBody.transform.SetParent(post, false);
                    sensorBody.transform.SetLocalPositionAndRotation(Vector3.up * 3.2f, Quaternion.Euler(0, head.eulerAngles.y, 0));
                    sensorBody.transform.localScale = new Vector3(.42f, .36f, .44f);
                    sensorBody.GetComponent<MeshRenderer>().sharedMaterial = post.Find("Identification band").GetComponent<Renderer>().sharedMaterial;
                    Object.DestroyImmediate(sensorBody.GetComponent<Collider>());

                    ValidateFraming(mount, foundation, room);
                    corridors.Add((XZ(footing), XZ(foundation)));
                }
            }
        }

        private static Vector2 XZ(Vector3 point) => new Vector2(point.x, point.z);

        private static void ValidateFraming(Transform camera, Vector3 foundation, Vector3 room)
        {
            // Test a conservative box around the original tower, including the balcony and roof tip.
            var tangent = Mathf.Tan(49f * Mathf.Deg2Rad * .5f);
            foreach (var x in new[] { -6.6f, 6.6f })
            foreach (var z in new[] { -8.5f, 6.6f })
            foreach (var y in new[] { foundation.y - .3f, room.y + 5.55f })
            {
                var point = camera.InverseTransformPoint(new Vector3(room.x + x, y, room.z + z));
                if (point.z <= 0 || Mathf.Abs(point.y) >= point.z * tangent ||
                    Mathf.Abs(point.x) >= point.z * tangent * 16f / 9f)
                    throw new InvalidOperationException("Tower is outside the full-height camera frame.");
            }
        }

        private static int ClearSightlines(Terrain terrain, List<(Vector2 eye, Vector2 tower)> corridors)
        {
            var data = terrain.terrainData;
            var trees = data.treeInstances;
            var origin = XZ(terrain.GetPosition());
            var count = 0;
            for (var i = 0; i < trees.Length; i++)
            {
                if (trees[i].prototypeIndex != 0) continue;
                var start = trees[i].position;
                var position = origin + Vector2.Scale(new Vector2(start.x, start.z), new Vector2(data.size.x, data.size.z));
                foreach (var (eye, tower) in corridors)
                {
                    if ((position - tower).sqrMagnitude > 43f * 43f) continue;
                    var axis = tower - eye;
                    var t = Vector2.Dot(position - eye, axis) / axis.sqrMagnitude;
                    if (t < -.08f || t > 1f) continue;
                    var right = new Vector2(-axis.y, axis.x).normalized;
                    var lateral = Vector2.Dot(position - eye, right);
                    var clearance = Mathf.Lerp(4f, 9f, Mathf.Clamp01(t));
                    if (Mathf.Abs(lateral) >= clearance) continue;
                    position += right * (Mathf.Sign(lateral) * (clearance + 2f) - lateral);
                    trees[i].position = new Vector3((position.x - origin.x) / data.size.x, start.y,
                        (position.y - origin.y) / data.size.z);
                    count++;
                }
            }
            data.SetTreeInstances(trees, true);
            EditorUtility.SetDirty(data);
            return count;
        }
    }
}
