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
    public static class ReserveCameraSightlines
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        internal sealed class View
        {
            public string Name;
            public Plane[] Foreground;
            public Plane[] Subject;
            public int Blockers;

            public bool Blocks(Bounds tree) =>
                GeometryUtility.TestPlanesAABB(Foreground, tree) || GeometryUtility.TestPlanesAABB(Subject, tree);
        }

        [MenuItem("Tools/The Last Watch/Clear Camera Sightlines")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("Missing reserve terrain.");
            var views = CollectViews(terrain);
            var data = terrain.terrainData;
            var trees = data.treeInstances;
            var prototypes = data.treePrototypes;
            var meshes = prototypes.Select(type => ReserveForestRenderer.PrefabTreeBounds(type.prefab)).ToArray();
            var origin = terrain.GetPosition();
            var retained = new List<TreeInstance>(trees.Length);
            var removed = 0;
            foreach (var tree in trees)
            {
                var kind = tree.prototypeIndex;
                if (prototypes[kind].prefab.name == "Rock_Boulder")
                {
                    retained.Add(tree);
                    continue;
                }
                var world = origin + Vector3.Scale(tree.position, data.size);
                var bounds = TreeEnvelope(world, meshes[kind], tree.widthScale, tree.heightScale);
                var blocked = false;
                foreach (var view in views)
                {
                    if (!view.Blocks(bounds)) continue;
                    view.Blockers++;
                    blocked = true;
                }
                if (blocked) removed++;
                else retained.Add(tree);
            }

            foreach (var group in views.GroupBy(view => view.Name))
                Debug.Log($"RESERVE CAMERA AUDIT: {group.Key}, {group.Count()} poses, " +
                    $"{group.Count(view => view.Blockers > 0)} with tree intersections before clearing.");
            foreach (var tree in retained)
            {
                var kind = tree.prototypeIndex;
                if (prototypes[kind].prefab.name == "Rock_Boulder") continue;
                var world = origin + Vector3.Scale(tree.position, data.size);
                var envelope = TreeEnvelope(world, meshes[kind], tree.widthScale, tree.heightScale);
                if (views.Any(view => view.Blocks(envelope)))
                    throw new InvalidOperationException("A tree remains inside a protected camera view.");
            }
            if (removed > 0)
            {
                data.SetTreeInstances(retained.ToArray(), false);
                terrain.Flush();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"RESERVE CAMERA VERIFIED: {views.Count} poses, {removed} obstructing trees removed, 0 remaining in protected views.");
        }

        public static void BakeAndBuild()
        {
            Bake();
            AutonomousBuildMac.BuildStaging();
        }

        internal static Bounds TreeEnvelope(Vector3 trunk, Bounds model, float width, float height)
        {
            var centerY = model.center.y * height;
            // The horizontal envelope includes arbitrary yaw, 2-degree planting lean and needle motion.
            var radius = Mathf.Sqrt(Mathf.Pow(Mathf.Max(Mathf.Abs(model.min.x), Mathf.Abs(model.max.x)), 2f) +
                Mathf.Pow(Mathf.Max(Mathf.Abs(model.min.z), Mathf.Abs(model.max.z)), 2f)) * width;
            radius += model.size.y * height * .05f + .45f;
            return new Bounds(trunk + Vector3.up * centerY, new Vector3(2f * radius, model.size.y * height + 1f, 2f * radius));
        }

        internal static List<View> CollectViews(Terrain terrain)
        {
            var monitor = Object.FindAnyObjectByType<SurveillanceMonitor>();
            if (!monitor) throw new InvalidOperationException("Missing reserve camera monitor.");
            var settings = new SerializedObject(monitor);
            var channels = settings.FindProperty("channels");
            var poles = settings.FindProperty("towerPoleViews");
            var towers = new[] { GameObject.Find("Prototype-Tower-Room").transform, GameObject.Find("South watchtower").transform };
            var views = new List<View>();

            Plane[] Frustum(Pose pose, float vertical, float aspect, float distance)
            {
                var camera = Matrix4x4.TRS(pose.position, pose.rotation, new Vector3(1f, 1f, -1f)).inverse;
                return GeometryUtility.CalculateFrustumPlanes(Matrix4x4.Perspective(vertical, aspect, .15f, distance) * camera);
            }

            void Add(string name, Pose pose, float field, float aspect, float depth, float targetFraction, float foreground = 10f)
            {
                views.Add(new View {
                    Name = name,
                    Foreground = Frustum(pose, field, aspect, foreground),
                    Subject = Frustum(pose, field * targetFraction, aspect, depth)
                });
            }

            for (var tower = 0; tower < towers.Length; tower++)
            {
                var room = towers[tower];
                var name = tower == 0 ? "North tower" : "South tower";
                for (var half = 0; half < 2; half++)
                for (var slice = 0; slice < 3; slice++)
                for (var offset = -30; offset <= 30; offset += 15)
                {
                    var index = tower * 2 + half;
                    var pole = index < poles.arraySize ? poles.GetArrayElementAtIndex(index).objectReferenceValue as Transform : null;
                    var pose = SurveillanceMonitor.TowerPanoramaPose(room, terrain, half, slice, offset, pole);
                    var depth = Vector3.Dot(room.position - pose.position, pose.forward) + 5f;
                    Add(name + " panorama", pose, 48f, .8f, Mathf.Max(18f, depth), .92f);
                }
                foreach (var mount in room.GetComponentsInChildren<TowerBinocularMount>(true))
                {
                    if (!mount.View) continue;
                    var eye = mount.View.position;
                    Add(name + " binoculars", new Pose(eye, mount.View.rotation), 44f, 16f / 9f, 65f, .66f);
                }
            }

            var targets = new[] {
                "North Dock", "South watchtower", "Camp_LakesideCamp", "", "Park Ranger SUV",
                "Emergency apparatus hall with three bays", "Three motel wings", "Camp_ForestLakeCamp",
                "Camp_RiverValleyCamp", ""
            };
            for (var channel = 0; channel < channels.arraySize; channel++)
            {
                var entry = channels.GetArrayElementAtIndex(channel);
                var mount = entry.FindPropertyRelative("mount").objectReferenceValue as Transform;
                if (!mount) continue;
                var field = Mathf.Max(35f, entry.FindPropertyRelative("fieldOfView").floatValue);
                var name = entry.FindPropertyRelative("label").stringValue;
                var target = channel < targets.Length && targets[channel].Length > 0 ? GameObject.Find(targets[channel]) : null;
                var depth = target ? Mathf.Clamp(Vector3.Dot(target.transform.position - mount.position, mount.forward) + 4f, 20f, 105f)
                    : channel == 9 ? 75f : 32f;
                Add($"CCTV {channel + 1} {name}", new Pose(mount.position, mount.rotation), field, 16f / 9f, depth,
                    channel == 1 ? .86f : .61f);
            }
            if (views.Count < 70) throw new InvalidOperationException("Unexpected camera coverage.");
            return views;
        }
    }
}
