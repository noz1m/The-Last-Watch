using System;
using System.Linq;
using TheLastWatch.Core.Domain;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatcher.MapGen
{
    public static partial class ExpandPlayableReserve
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string MapName = "TheLastWatcher_Map";
        private const float OriginalRise = 7.2f;
        private const float StairStretch = 1.25f;
        private const float ZoneRadius = 120f;

        // This migration is run against the original prototype scene. The
        // generated terrain remains editable in the regular Unity terrain tools.
        public static void Build()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Require(GameObject.Find(MapName) == null, "The expanded reserve is already in this scene.");
            var north = Find("Prototype-Tower-Room");
            var south = Find("South watchtower");
            var northStairs = Find("Tower approach");
            var southStairs = Find("South tower stairs");
            var game = UnityEngine.Object.FindAnyObjectByType<GameCompositionRoot>();
            var player = UnityEngine.Object.FindAnyObjectByType<TowerPlayerController>();
            Require(game && player, "The playable prototype bindings are missing.");

            var layout = LastWatcherMapWindow.Run(new LWSettings { treeDensity = .83f }, false, true);
            var map = Find(MapName);
            var terrain = map.GetComponentInChildren<Terrain>();
            Require(terrain && terrain.GetComponent<TerrainCollider>(), "The generated terrain has no collider.");
            var northPad = Ground(terrain, layout.northTower);
            var southPad = Ground(terrain, layout.southTower);
            MoveStation(north, northStairs, northPad);
            MoveStation(south, southStairs, southPad);
            var desk = north.Find("Desk interaction point");
            player.transform.SetPositionAndRotation(desk.position, desk.rotation);
            var camera = Find("Prototype-Camera").GetComponent<Camera>();
            var viewpoint = north.Find("Viewpoint-North");
            camera.transform.SetPositionAndRotation(viewpoint.position, viewpoint.rotation);
            camera.farClipPlane = 5000f;
            RenderSettings.fogDensity = .00065f;
            Find("Reserve-Landscape").gameObject.SetActive(false);
            var oldSites = GameObject.Find("Surveillance-Sites");
            if (oldSites)
            {
                var originalShack = new Vector3(1f, 0f, -26f);
                var shackSite = AtGround(terrain, northPad + new Vector3(1f, 0f, -31f));
                foreach (var piece in oldSites.transform.Cast<Transform>().Where(p => p.name.StartsWith("Ranger shack", StringComparison.Ordinal) ||
                             p.name == "Ranger window").ToArray())
                {
                    var offset = piece.position - originalShack;
                    piece.SetParent(map, true);
                    piece.position = shackSite + offset + Vector3.up * 1.6f;
                }
                oldSites.SetActive(false);
            }
            // Map props supply scenery; keep the existing four working gameplay cameras.
            foreach (var extra in map.GetComponentsInChildren<Camera>(true))
                extra.enabled = false;
            foreach (var audio in map.GetComponentsInChildren<AudioListener>(true))
                audio.enabled = false;

            var northZone = CreateZone(map, terrain, northPad, TowerId.North, "sector-north");
            var southZone = CreateZone(map, terrain, southPad, TowerId.South, "sector-south");
            AddTowerPoi(north, TowerId.North);
            AddTowerPoi(south, TowerId.South);

            var area = game.gameObject.AddComponent<ReserveMapArea>();
            var areaSetup = new SerializedObject(area);
            areaSetup.FindProperty("terrain").objectReferenceValue = terrain;
            var zones = areaSetup.FindProperty("zones");
            zones.arraySize = 2;
            zones.GetArrayElementAtIndex(0).objectReferenceValue = northZone;
            zones.GetArrayElementAtIndex(1).objectReferenceValue = southZone;
            areaSetup.ApplyModifiedPropertiesWithoutUndo();
            var playerSetup = new SerializedObject(player);
            playerSetup.FindProperty("map").objectReferenceValue = area;
            playerSetup.ApplyModifiedPropertiesWithoutUndo();

            var border = Ground(terrain, LWLayout.Hub);
            var signals = Find("Reserve-Signals");
            signals.Find("sector-north").position = AtGround(terrain, northPad + new Vector3(7, 0, -27)) + Vector3.up * 2f;
            signals.Find("sector-south").position = AtGround(terrain, southPad + new Vector3(-11, 0, 25)) + Vector3.up * 2f;
            signals.Find("sector-border").position = AtGround(terrain, border + new Vector3(28, 0, -57)) + Vector3.up * 3f;
            RelocateFeeds(map, terrain, north, southPad);
            UpdateCharts(terrain, north, south, layout);
            // SampleScene is the empty template and has no start menu.
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .OrderByDescending(entry => entry.path == ScenePath).ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            Require(EditorSceneManager.SaveScene(scene), "Unity could not save the playable scene.");
            AssetDatabase.SaveAssets();
            Validate();
        }

        private static void MoveStation(Transform cabin, Transform approach, Vector3 pad)
        {
            var oldCabin = cabin.position;
            var oldBase = oldCabin.y - OriginalRise;
            var parts = approach.GetComponentsInChildren<Transform>(true).Where(part => part != approach)
                .Select(part => (part, part.position, part.rotation, part.localScale)).ToArray();
            cabin.position = pad + Vector3.up * (2f * OriginalRise);
            approach.position = pad;
            foreach (var (part, position, rotation, scale) in parts)
            {
                var structure = part.name == "Tower leg" || part.name == "Side brace";
                var stretch = new Vector3(1f, 2f, structure ? 1f : StairStretch);
                var oldZ = position.z - oldCabin.z;
                var z = structure ? oldZ : -5f + (oldZ + 5f) * StairStretch;
                var forward = Vector3.Scale(rotation * Vector3.forward, stretch);
                var up = Vector3.Scale(rotation * Vector3.up, stretch);
                var newRotation = Quaternion.LookRotation(forward, up);
                var right = Vector3.Scale(rotation * Vector3.right, stretch);
                part.SetPositionAndRotation(pad + new Vector3(position.x - oldCabin.x,
                    (position.y - oldBase) * 2f, z), newRotation);
                // Unity BoxColliders cannot shear under a non-uniformly scaled parent.
                part.localScale = Vector3.Scale(scale, new Vector3(
                    Vector3.Dot(right, newRotation * Vector3.right),
                    Vector3.Dot(up, newRotation * Vector3.up), forward.magnitude));
            }
        }

        private static ReserveControlZone CreateZone(Transform parent, Terrain terrain, Vector3 position,
            TowerId tower, string sector)
        {
            var zone = new GameObject(tower + " control zone").AddComponent<ReserveControlZone>();
            zone.transform.SetParent(parent);
            zone.transform.position = position;
            var data = new SerializedObject(zone);
            data.FindProperty("tower").enumValueIndex = (int)tower;
            data.FindProperty("sectorId").stringValue = sector;
            data.FindProperty("radius").floatValue = ZoneRadius;
            data.ApplyModifiedPropertiesWithoutUndo();
            var timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Dock-Timber.mat");
            var paint = LWAssets.Mat("Reserve_BoundaryReflector", new Color(.86f, .67f, .31f));
            for (var i = 0; i < 12; i++)
            {
                var angle = i * Mathf.PI / 6f;
                var delta = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ZoneRadius;
                NorthDockShore.CreateBoundaryStake(zone.transform, AtGround(terrain, position + delta),
                    tower.ToString(), timber, paint);
            }
            return zone;
        }

        private static void AddTowerPoi(Transform tower, TowerId id)
        {
            var poi = tower.gameObject.AddComponent<TheLastWatcher.MapPOI>();
            poi.type = TheLastWatcher.MapPOIType.LookoutTower;
            poi.nameRu = id == TowerId.North ? "Вышка «Север»" : "Вышка «Юг»";
            poi.nameEn = id + " tower";
            poi.territory = id == TowerId.North ? "A" : "B";
        }

        private static void RelocateFeeds(Transform map, Terrain terrain, Transform north, Vector3 southPad)
        {
            var monitor = north.GetComponentInChildren<SurveillanceMonitor>();
            Require(monitor, "Missing observation desk feed monitor.");
            var setup = new SerializedObject(monitor);
            var channels = setup.FindProperty("channels");
            var dock = Ground(terrain, LWLayout.Lakes[0].c + new Vector2(-.045f, -.032f));
            var eastCamp = Ground(terrain, LWLayout.Camps[1].c);
            var road = Ground(terrain, new Vector2(.124f, .49f));
            Vector3[] sites = { dock, southPad + Vector3.back * 10f, eastCamp, road };
            for (var i = 0; i < channels.arraySize; i++)
            {
                var mount = (Transform)channels.GetArrayElementAtIndex(i).FindPropertyRelative("mount").objectReferenceValue;
                Require(mount, "A surveillance channel has a missing camera mount.");
                mount.SetParent(map, true);
                var target = AtGround(terrain, sites[i]) + Vector3.up * (i == 1 ? 11f : 1.3f);
                var eye = AtGround(terrain, sites[i] + new Vector3(12f, 0f, -17f)) + Vector3.up * (i == 1 ? 17f : 8f);
                mount.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            }
            var feed = (Camera)setup.FindProperty("feedCamera").objectReferenceValue;
            Require(feed, "Missing the gameplay CCTV camera.");
            feed.transform.SetParent(map, true);
            feed.farClipPlane = 1000f;
        }

        private static void UpdateCharts(Terrain terrain, Transform north, Transform south, LWTerrain layout)
        {
            const int pixels = 256;
            var texture = new Texture2D(pixels, pixels, TextureFormat.RGB24, false) { name = "Northern Valleys site plan" };
            texture.wrapMode = TextureWrapMode.Clamp;
            var colors = new Color[pixels * pixels];
            var data = terrain.terrainData;
            var map = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            var palette = new[] { new Color(.27f,.38f,.21f), new Color(.15f,.26f,.15f),
                new Color(.42f,.43f,.42f), new Color(.77f,.80f,.80f), new Color(.52f,.49f,.30f),
                new Color(.55f,.42f,.25f), new Color(.55f,.55f,.49f) };
            for (var y = 0; y < pixels; y++)
                for (var x = 0; x < pixels; x++)
                {
                    var uv = new Vector2((float)x / (pixels - 1), (float)y / (pixels - 1));
                    var mi = Mathf.Min(data.alphamapWidth - 1, x * data.alphamapWidth / pixels);
                    var mj = Mathf.Min(data.alphamapHeight - 1, y * data.alphamapHeight / pixels);
                    var value = Color.black;
                    for (var l = 0; l < palette.Length; l++) value += palette[l] * map[mj, mi, l];
                    value *= .80f + .30f * Vector3.Dot(data.GetInterpolatedNormal(uv.x, uv.y), new Vector3(-.4f,.82f,.4f));
                    if (uv.x < LWLayout.CoastX(uv.y) - .006f ||
                        Enumerable.Range(0, LWLayout.Lakes.Length).Any(i => LWLayout.LakeF(i, uv) < .96f))
                        value = new Color(.11f,.29f,.40f);
                    var a = Vector2.Distance(uv, layout.northTower) * data.size.x;
                    var b = Vector2.Distance(uv, layout.southTower) * data.size.x;
                    if (a < 20f || Mathf.Abs(a - ZoneRadius) < 9f) value = Color.cyan;
                    if (b < 20f || Mathf.Abs(b - ZoneRadius) < 9f) value = new Color(1f,.56f,.20f);
                    colors[y * pixels + x] = value;
                }
            texture.SetPixels(colors);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, LWAssets.TexDir + "/NorthernValleys_SitePlan.asset");
            foreach (var tower in new[] { north, south })
            {
                var chart = tower.Find("Watch-Terminal/Reserve chart/Reserve terrain");
                Require(chart, "A tower is missing its site plan.");
                foreach (Transform label in chart) label.gameObject.SetActive(false);
                chart.GetComponent<RawImage>().texture = texture;
            }
        }

        public static void ValidateSavedScene()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Validate();
        }

        public static void Validate()
        {
            Physics.SyncTransforms();
            var terrain = Find(MapName).GetComponentInChildren<Terrain>();
            var map = UnityEngine.Object.FindAnyObjectByType<ReserveMapArea>();
            var north = Find("Prototype-Tower-Room");
            var south = Find("South watchtower");
            var zones = UnityEngine.Object.FindObjectsByType<ReserveControlZone>();
            var size = terrain.terrainData.size.x;
            Require((size == 4096f || size == 2048f) && terrain.terrainData.size.z == size, "Invalid reserve size.");
            Require(terrain.terrainData.treeInstanceCount > (size == 2048f ? 5000 : 10000), "Expected widespread forest coverage.");
            Require(Vector2.Distance(new Vector2(north.position.x, north.position.z), new Vector2(south.position.x, south.position.z)) > (size == 2048f ? 650f : 2500f), "Tower separation too small.");
            Require(zones.Length == 2 && zones.Any(z => z.SectorId == "sector-north") && zones.Any(z => z.SectorId == "sector-south"), "Missing control zones.");
            Require(map.Contains(north.position) && map.Contains(south.position) &&
                    !map.Contains(new Vector3(10000, 0, 0)) && !map.Contains(new Vector3(float.NaN, 0, 0)),
                "Invalid expanded-world pose bounds.");
            foreach (var tower in new[] { north, south })
            {
                var ground = AtGround(terrain, tower.position);
                Require(Mathf.Abs(tower.position.y - ground.y - 2 * OriginalRise) < .25f, "Tower deck height is incorrect.");
                var approach = Find(tower == north ? "Tower approach" : "South tower stairs");
                var lower = approach.Find("Lower landing").GetComponent<Collider>();
                var upper = approach.Find("Upper landing").GetComponent<Collider>();
                var flights = approach.Find("Stair route")
                    ? Enumerable.Range(1, 4).Select(number => approach.Find($"Flight {number}").GetComponent<Collider>()).ToArray()
                    : new[] { approach.Find("Continuous stair collision").GetComponent<Collider>() };
                Require(lower && upper && flights.All(flight => flight), "A tower stair collider is missing.");
                var groundAtLanding = AtGround(terrain, lower.bounds.center);
                Require(Mathf.Abs(lower.bounds.max.y - groundAtLanding.y) < .45f, $"{tower.name}: stair landing {lower.bounds.max.y:F2} m, ground {groundAtLanding.y:F2} m.");
                Require(Mathf.Abs(upper.bounds.max.y - tower.position.y) < .4f, "Stairs are disconnected from the deck.");
                Require(map.ZoneAt(tower.position)?.Tower == (tower == north ? TowerId.North : TowerId.South), "Wrong tower control zone.");
                Physics.SyncTransforms();
                foreach (var ramp in flights)
                    Require(ramp.Raycast(new Ray(ramp.bounds.center + Vector3.up * 2f, Vector3.down), out var hit, 5f) &&
                            Vector3.Angle(hit.normal, Vector3.up) < 48f, "Stair ramp is not walkable.");
                Debug.Log($"Expanded reserve: {tower.name} at {tower.position:F1}; deck rise {tower.position.y - ground.y:F1} m, {flights.Length} stair flights.");
            }
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(component.gameObject) == 0,
                    "Missing component script: " + component.name);
            Require(Find("Reserve-CCTV-Camera").GetComponent<Camera>(), "Gameplay CCTV camera was disabled with legacy scenery.");
            var prototypes = terrain.terrainData.treePrototypes;
            var trees = terrain.terrainData.treeInstances.Count(tree =>
                prototypes[tree.prototypeIndex].prefab.name.StartsWith("Tree_", StringComparison.Ordinal));
            var separation = Vector2.Distance(new Vector2(north.position.x, north.position.z),
                new Vector2(south.position.x, south.position.z));
            Debug.Log($"Expanded reserve verified: {trees:n0} trees, {terrain.terrainData.treeInstanceCount - trees:n0} boulders, {zones.Length} control zones; towers {separation:F0} m apart.");
        }

        private static Vector3 Ground(Terrain terrain, Vector2 uv) => AtGround(terrain,
            terrain.GetPosition() + new Vector3(uv.x * terrain.terrainData.size.x, 0f, uv.y * terrain.terrainData.size.z));

        private static Vector3 AtGround(Terrain terrain, Vector3 point)
        {
            point.y = terrain.GetPosition().y + terrain.SampleHeight(point);
            return point;
        }

        private static Transform Find(string name)
        {
            var item = GameObject.Find(name);
            Require(item, "Missing scene object: " + name);
            return item.transform;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
