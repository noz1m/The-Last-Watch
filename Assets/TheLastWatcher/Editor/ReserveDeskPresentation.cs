using System;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveDeskPresentation
    {
        public static void Apply()
        {
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            for (var variant = 0; variant < 3; variant++)
            for (var lod = 0; lod < 3; lod++)
                ReserveCanopy.Spruce($"Reserve_ReferenceSpruce_{variant}_{lod}", variant, lod);
            ReserveCanopy.Spruce("Reserve_ReferenceSpruce_Horizon", 0, 2);

            var terrain = Object.FindAnyObjectByType<Terrain>();
            AuditFeeds(terrain);
            ImproveGroundLighting(terrain);
            FinishCabin(GameObject.Find("Prototype-Tower-Room").transform);
            FinishCabin(GameObject.Find("South watchtower").transform);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            pipeline.renderScale = 1f;
            EditorUtility.SetDirty(pipeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the dispatch scene.");
            AssetDatabase.SaveAssets();
        }

        private static void ImproveGroundLighting(Terrain terrain)
        {
            var soft = NormalMap("Reserve_LoamMicrorelief", .12f, 395);
            var hard = NormalMap("Reserve_StoneMicrorelief", .20f, 436);
            foreach (var layer in terrain.terrainData.terrainLayers)
            {
                var stone = layer.name == "TL_Rock" || layer.name == "TL_Gravel";
                layer.normalMapTexture = stone ? hard : soft;
                layer.normalScale = stone ? .55f : .34f;
                layer.smoothness = layer.name == "TL_Snow" ? .20f : .08f;
                EditorUtility.SetDirty(layer);
            }
            var observation = new SerializedObject(Object.FindAnyObjectByType<ObservationCameraController>());
            var camera = (Camera)observation.FindProperty("sceneCamera").objectReferenceValue;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.stopNaN = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.Medium;

            const string assetPath = "Assets/Settings/LastWatch/Reserve-NaturalColor.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, assetPath);
                var tone = profile.Add<Tonemapping>();
                tone.mode.Override(TonemappingMode.Neutral);
                var color = profile.Add<ColorAdjustments>();
                color.contrast.Override(4f);
                color.saturation.Override(-5f);
                AssetDatabase.AddObjectToAsset(tone, profile);
                AssetDatabase.AddObjectToAsset(color, profile);
            }
            var grade = GameObject.Find("Reserve natural color");
            if (!grade) grade = new GameObject("Reserve natural color", typeof(Volume));
            var volume = grade.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            EditorUtility.SetDirty(profile);
        }

        private static Texture2D NormalMap(string name, float relief, int seed, bool grain = false)
        {
            var texture = LWAssets.NoiseTexture(name, new Color(.38f,.38f,.38f), new Color(.66f,.66f,.66f),
                new Color(.23f,.23f,.23f), .019f, 11, seed, grain);
            var path = AssetDatabase.GetAssetPath(texture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.NormalMap;
            importer.convertToNormalmap = true;
            importer.heightmapScale = relief;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void AuditFeeds(Terrain terrain)
        {
            var surveillance = Object.FindAnyObjectByType<SurveillanceMonitor>();
            var data = new SerializedObject(surveillance);
            var channels = data.FindProperty("channels");
            var camera = (Camera)data.FindProperty("feedCamera").objectReferenceValue;
            camera.nearClipPlane = .22f;
            camera.farClipPlane = 300f;
            camera.allowMSAA = true;
            camera.cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
            var dock = GameObject.Find("North Dock").transform;
            var south = GameObject.Find("South watchtower").transform;
            var hall = GameObject.Find("Emergency apparatus hall with three bays").transform;
            var station = hall.parent;
            var motel = GameObject.Find("03 Two-Story Motel").transform;
            var ranger = GameObject.Find("Park Ranger SUV").transform;
            var north = GameObject.Find("Prototype-Tower-Room").transform;
            var sites = new[]
            {
                ("NORTH DOCK", dock.position + dock.forward * 1.6f, Vector3.zero, 46f),
                ("SOUTH POST · WATCHTOWER", south.position + Vector3.up * .6f, new Vector3(23,0,-28), 48f),
                ("EAST CAMPGROUND", Ground(terrain, At("Camp_LakesideCamp")) + Vector3.up, new Vector3(6,0,-13), 53f),
                ("WEST ACCESS ROAD", Ground(terrain, At("CAM 04 - WEST ACCESS ROAD") + new Vector3(-13,0,12)), Vector3.zero, 51f),
                ("RANGER VEHICLE PARKING", ranger.position + Vector3.up * .9f, new Vector3(-12,0,15), 46f),
                ("FIRE STATION GARAGES", hall.TransformPoint(new Vector3(0,3.7f,14.2f)), station.forward * 33f, 50f),
                ("MOTEL COURTYARD", motel.TransformPoint(new Vector3(0,2,-46)), motel.forward * 31f, 51f),
                ("FOREST LAKE CAMPGROUND", Ground(terrain, At("Camp_ForestLakeCamp")) + Vector3.up, new Vector3(7,0,12), 53f),
                ("RIVER VALLEY CAMPGROUND", Ground(terrain, At("Camp_RiverValleyCamp")) + Vector3.up, new Vector3(-7,0,-14), 53f),
                ("RESERVE OVERVIEW", Ground(terrain, north.TransformPoint(new Vector3(15, 0, 140))), Vector3.zero, 57f)
            };
            if (channels.arraySize != sites.Length) throw new InvalidOperationException("Review the complete CCTV channel list.");
            for (var index = 0; index < sites.Length; index++)
            {
                var (label, target, offset, field) = sites[index];
                var channel = channels.GetArrayElementAtIndex(index);
                var mount = (Transform)channel.FindPropertyRelative("mount").objectReferenceValue;
                var head = mount.parent;
                var post = head.parent;
                if (index == 9)
                {
                    post.position = north.TransformPoint(new Vector3(.2f, 6.5f, 5.8f));
                    head.localPosition = Vector3.zero;
                    foreach (var part in new[] { "Camera pole", "Concrete foot", "Identification band" })
                        post.Find(part).gameObject.SetActive(false);
                }
                else if (offset != Vector3.zero)
                {
                    post.position = Ground(terrain, target + offset);
                    var height = index switch
                    {
                        1 => Mathf.Max(12f, target.y - post.position.y + 3f),
                        9 => offset.y,
                        5 => 8.2f,
                        _ => 7.2f
                    };
                    var pole = post.Find("Camera pole");
                    pole.localPosition = Vector3.up * height * .5f;
                    pole.localScale = new Vector3(.36f, height * .5f, .36f);
                    post.Find("Identification band").localPosition = Vector3.up * (height - 1.05f);
                    head.localPosition = Vector3.up * (height + .36f);
                }
                head.rotation = Quaternion.LookRotation(target - head.position);
                mount.SetLocalPositionAndRotation(new Vector3(0, 0, 1.02f), Quaternion.identity);
                channel.FindPropertyRelative("label").stringValue = label;
                channel.FindPropertyRelative("fieldOfView").floatValue = field;
                var point = mount.InverseTransformPoint(target);
                if (point.z < camera.nearClipPlane || point.z > camera.farClipPlane ||
                    new Vector2(point.x, point.y).magnitude > .1f)
                    throw new InvalidOperationException($"CCTV channel {index + 1} misses {label}.");
                Debug.Log($"CCTV {index + 1:00} {label}: {point.z:F1} m to target, {field:F0}° vertical.");
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            static Vector3 At(string name) => GameObject.Find(name).transform.position;
        }

        private static Vector3 Ground(Terrain terrain, Vector3 point)
        {
            point.y = terrain.GetPosition().y + terrain.SampleHeight(point);
            return point;
        }

        private static void FinishCabin(Transform cabin)
        {
            var console = cabin.Find("Watch-Terminal");
            var trim = LWAssets.Mat("Desk_BrushedFasteners", new Color(.34f,.36f,.37f), .52f, .65f);
            var cap = LWAssets.Mat("Desk_RubberGasket", new Color(.078f,.09f,.087f), .23f);
            var led = LWAssets.Emissive("Desk_StandbyGreen", new Color(.26f,.67f,.37f), 1.5f);
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var boltMesh = cylinder.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cylinder);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var box = cube.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(cube);
            if (!console.Find("Monitor hardware"))
            {
                var hardware = new GameObject("Monitor hardware").transform;
                hardware.SetParent(console, false);
                foreach (var x in new[] { -.53f, .53f })
                {
                    Part("Lower gasket", box, cap, new Vector3(x,1.55f,-.157f), new Vector3(.97f,.017f,.018f));
                    Part("Power indicator", boltMesh, led, new Vector3(x+.43f,1.549f,-.17f), new Vector3(.009f,.007f,.009f), true);
                    for (var i = 0; i < 3; i++)
                        Part("Bezel key", box, trim, new Vector3(x+.31f+i*.025f,1.549f,-.165f), new Vector3(.015f,.009f,.008f));
                }

                void Part(string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, bool turn = false)
                {
                    var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(hardware,false);
                    part.transform.SetLocalPositionAndRotation(position, turn ? Quaternion.Euler(90,0,0) : Quaternion.identity);
                    part.transform.localScale = scale;
                    part.GetComponent<MeshFilter>().sharedMesh = mesh;
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                    GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.BatchingStatic);
                }
            }

            var timber = console.Find("Worktop").GetComponent<MeshRenderer>().sharedMaterial;
            var grain = NormalMap("Desk_TimberDepth", .13f, 526, true);
            timber.SetTexture("_BumpMap", grain);
            timber.SetFloat("_BumpScale", .38f);
            timber.EnableKeyword("_NORMALMAP");
            timber.SetFloat("_Smoothness", .27f);
            EditorUtility.SetDirty(timber);
            foreach (var lamp in cabin.GetComponentsInChildren<Light>().Where(lamp => lamp.type == LightType.Point))
            {
                lamp.color = Color.Lerp(lamp.color, new Color(1f,.79f,.59f), .32f);
                lamp.shadowStrength = .74f;
            }
        }
    }
}
