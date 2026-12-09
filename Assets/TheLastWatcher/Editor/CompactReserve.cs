using System;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static partial class ExpandPlayableReserve
    {
        public static void Compact()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var previous = Find(MapName);
            Require(previous.GetComponentInChildren<Terrain>().terrainData.size.x == 4096f, "Expected the original expanded map.");
            var north = Find("Prototype-Tower-Room");
            var south = Find("South watchtower");
            var stairs = Find("Tower approach");
            var southStairs = Find("South tower stairs");
            var monitor = new SerializedObject(north.GetComponentInChildren<SurveillanceMonitor>());
            var feed = (Camera)monitor.FindProperty("feedCamera").objectReferenceValue;
            feed.transform.SetParent(null, true);
            var channels = monitor.FindProperty("channels");
            for (var i = 0; i < channels.arraySize; i++)
                ((Transform)channels.GetArrayElementAtIndex(i).FindPropertyRelative("mount").objectReferenceValue).SetParent(null, true);
            var shack = previous.Cast<Transform>().Where(t => t.name.StartsWith("Ranger shack", StringComparison.Ordinal) ||
                t.name == "Ranger window").Select(t => (t, t.position - stairs.position)).ToArray();
            foreach (var (piece, _) in shack) piece.SetParent(null, true);
            var layout = LastWatcherMapWindow.Run(new LWSettings {
                size = 2048, height = 260, heightmapResolution = 1025, treeDensity = .53f, compactReserve = true
            }, false, true);
            var map = Find(MapName);
            var terrain = map.GetComponentInChildren<Terrain>();
            var northPad = Ground(terrain, layout.northTower);
            var southPad = Ground(terrain, layout.southTower);
            north.position += northPad - stairs.position;
            south.position += southPad - southStairs.position;
            stairs.position = northPad;
            southStairs.position = southPad;
            foreach (var (piece, offset) in shack)
            {
                piece.SetParent(map, true);
                piece.position = northPad + offset;
            }
            var player = UnityEngine.Object.FindAnyObjectByType<TowerPlayerController>();
            var desk = north.Find("Desk interaction point");
            player.transform.SetPositionAndRotation(desk.position, desk.rotation);
            var camera = Find("Prototype-Camera").GetComponent<Camera>();
            var view = north.Find("Viewpoint-North");
            camera.transform.SetPositionAndRotation(view.position, view.rotation);
            camera.farClipPlane = 6500f;
            RenderSettings.fogDensity = .00105f;
            var northZone = CreateZone(map, terrain, northPad, TheLastWatch.Core.Domain.TowerId.North, "sector-north");
            var southZone = CreateZone(map, terrain, southPad, TheLastWatch.Core.Domain.TowerId.South, "sector-south");
            var area = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<ReserveMapArea>());
            area.FindProperty("terrain").objectReferenceValue = terrain;
            var zones = area.FindProperty("zones");
            zones.GetArrayElementAtIndex(0).objectReferenceValue = northZone;
            zones.GetArrayElementAtIndex(1).objectReferenceValue = southZone;
            area.ApplyModifiedPropertiesWithoutUndo();
            var signals = Find("Reserve-Signals");
            PlaceSignal(terrain, signals.Find("sector-north"), northPad + new Vector3(7, 0, -27));
            PlaceSignal(terrain, signals.Find("sector-south"), southPad + new Vector3(-11, 0, 25));
            PlaceSignal(terrain, signals.Find("sector-border"), Ground(terrain, LWLayout.Hub) + new Vector3(28, 0, -57));
            foreach (var extra in map.GetComponentsInChildren<Camera>(true)) extra.enabled = false;
            RelocateFeeds(map, terrain, north, southPad);
            feed.farClipPlane = 600f;
            AddHorizon(map, terrain, layout);
            var chartPath = LWAssets.TexDir + "/NorthernValleys_SitePlan.asset";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(chartPath)) AssetDatabase.DeleteAsset(chartPath);
            UpdateCharts(terrain, north, south, layout);
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "Could not save compact map.");
            AssetDatabase.SaveAssets();
            Validate();
            Require(!map.Find("Distant landscape").GetComponent<Collider>(), "The horizon must remain non-playable.");
            Debug.Log($"Compact reserve: north and south hills at {northPad.y:F1} and {southPad.y:F1} m.");
        }

        private static void PlaceSignal(Terrain terrain, Transform signal, Vector3 point) =>
            signal.position = AtGround(terrain, point) + Vector3.up * 2f;

        private static void AddHorizon(Transform root, Terrain terrain, LWTerrain layout)
        {
            // One coarse, collider-free ring. Its inner edge takes the exact terrain samples.
            const int sideSteps = 48;
            const int count = sideSteps * 4;
            var distances = new[] { 0f, 100f, 300f, 650f, 1200f, 2200f, 3800f, 5500f };
            var vertices = new Vector3[count * distances.Length];
            var land = new System.Collections.Generic.List<int>();
            var sea = new System.Collections.Generic.List<int>();
            var size = terrain.terrainData.size.x;
            var half = size * .5f;
            for (var edge = 0; edge < count; edge++)
            {
                var u = (edge % sideSteps) / (float)sideSteps;
                var boundary = (edge / sideSteps) switch {
                    0 => new Vector3(Mathf.Lerp(-half, half, u), 0, -half),
                    1 => new Vector3(half, 0, Mathf.Lerp(-half, half, u)),
                    2 => new Vector3(Mathf.Lerp(half, -half, u), 0, half),
                    _ => new Vector3(-half, 0, Mathf.Lerp(half, -half, u))
                };
                var height = terrain.SampleHeight(boundary) + terrain.GetPosition().y;
                var wet = boundary.x < -half + .085f * size && height < layout.SeaN * layout.H + 1.5f;
                for (var band = 0; band < distances.Length; band++)
                {
                    var distance = distances[band];
                    var p = boundary * (1f + distance / half);
                    var wave = Mathf.PerlinNoise(p.x * .0016f + 11f, p.z * .0016f + 8f);
                    p.y = wet ? layout.SeaN * layout.H - .22f : Mathf.Lerp(height, 28f + 155f * wave * wave,
                        Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance / 700f)));
                    vertices[edge + count * band] = p;
                }
                for (var band = 0; band < distances.Length - 1; band++)
                {
                    var next = (edge + 1) % count;
                    var i = edge + band * count;
                    var j = next + band * count;
                    (wet ? sea : land).AddRange(new[] { i, j, i + count, j, j + count, i + count });
                }
            }
            var mesh = LWAssets.MeshAsset("NorthernValleys_DistantLandscape");
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(land, 0);
            mesh.SetTriangles(sea, 1);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            var o = new GameObject("Distant landscape", typeof(MeshFilter), typeof(MeshRenderer));
            o.transform.SetParent(root, false);
            o.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = o.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { LWAssets.Mat("Distant_Forest", new Color(.16f, .24f, .17f)),
                LWAssets.Mat("Distant_Sea", new Color(.08f, .20f, .28f)) };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            EditorUtility.SetDirty(mesh);
        }
    }
}
