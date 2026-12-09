using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveCinematicArt
    {
        private const string Downloaded = "Assets/Downloaded/Poly Haven Cinematic Reserve/";
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Settings = "Assets/Settings/LastWatch/";

        [MenuItem("The Last Watch/Apply cinematic reserve art")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var water = terrain.transform.parent.Find("Water");
            ConfigureWater(water);
            PlantRiverMargins(terrain, water.Find("River_North").GetComponent<MeshFilter>());
            ConfigureNeedles();
            ConfigureUnderstory();
            ConfigureStone(terrain);
            ConfigureTiling(terrain);
            ConfigureLighting();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the reserve scene.");
            AssetDatabase.SaveAssets();
        }

        private static void PlantRiverMargins(Terrain terrain, MeshFilter river)
        {
            var data = terrain.terrainData;
            int grass = Array.FindIndex(data.detailPrototypes, prototype => prototype.prototype && prototype.prototype.name == "Forest_GrassTuft");
            int ferns = Array.FindIndex(data.detailPrototypes, prototype => prototype.prototype && prototype.prototype.name == "Forest_FernClump");
            if (grass < 0 || ferns < 0) throw new InvalidOperationException("Missing riverbank Terrain Detail prototypes.");
            int width = data.detailWidth, height = data.detailHeight;
            var grassMap = data.GetDetailLayer(0, 0, width, height, grass);
            var fernMap = data.GetDetailLayer(0, 0, width, height, ferns);
            var weights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
            int gravel = Array.FindIndex(data.terrainLayers, layer => layer.name == "TL_Gravel");
            int sand = Array.FindIndex(data.terrainLayers, layer => layer.name == "TL_Sand");
            var mesh = river.sharedMesh;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            var rows = Enumerable.Range(0, vertices.Length).GroupBy(index => uv[index].y).OrderBy(group => group.Key)
                .Select(group => (
                    Left: river.transform.TransformPoint(vertices[group.First(index => uv[index].x < .5f)]),
                    Right: river.transform.TransformPoint(vertices[group.First(index => uv[index].x > .5f)])
                )).ToArray();
            var origin = terrain.GetPosition();
            for (int row = 1; row < rows.Length; row++)
            {
                var a = rows[row - 1];
                var b = rows[row];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a.Left, b.Left) / 2f));
                for (int step = 0; step < steps; step++)
                {
                    float t = step / (float)steps;
                    var left = Vector3.Lerp(a.Left, b.Left, t);
                    var right = Vector3.Lerp(a.Right, b.Right, t);
                    var across = (right - left).normalized;
                    for (float margin = 2f; margin <= 15f; margin += 2.1f)
                    {
                        Place(left - across * margin);
                        Place(right + across * margin);
                    }
                }
            }

            void Place(Vector3 point)
            {
                float u = (point.x - origin.x) / data.size.x;
                float v = (point.z - origin.z) / data.size.z;
                if (u <= 0 || v <= 0 || u >= 1 || v >= 1) return;
                int ax = (int)(u * data.alphamapWidth);
                int az = (int)(v * data.alphamapHeight);
                float heightAboveWater = terrain.SampleHeight(point) + origin.y - point.y;
                if (heightAboveWater < .40f || data.GetSteepness(u, v) > 36f ||
                    weights[az, ax, gravel] > .34f || weights[az, ax, sand] > .52f) return;
                int x = (int)(u * width), z = (int)(v * height);
                float patch = Mathf.PerlinNoise(point.x * .19f, point.z * .17f);
                grassMap[z, x] = Mathf.Max(grassMap[z, x], Mathf.RoundToInt(3 + 8 * patch));
                if (patch > .62f) fernMap[z, x] = Mathf.Max(fernMap[z, x], 2);
            }

            data.SetDetailLayer(0, 0, grass, grassMap);
            data.SetDetailLayer(0, 0, ferns, fernMap);
            EditorUtility.SetDirty(data);
        }

        private static void ConfigureWater(Transform water)
        {
            var shader = Shader.Find("The Last Watch/Daylight Freshwater");
            var lake = LWAssets.Mat("Forest_Freshwater", Color.white);
            var river = LWAssets.Mat("Reserve_TransparentRapids", Color.white);
            foreach (var material in new[] { lake, river })
            {
                bool moving = material == river;
                material.shader = shader;
                material.renderQueue = -1;
                material.SetColor("_BaseColor", moving ? new Color(.16f, .31f, .28f) : new Color(.10f, .26f, .30f));
                material.SetColor("_FoamColor", new Color(.80f, .87f, .84f));
                material.SetFloat("_Flow", moving ? .96f : 0f);
                material.SetFloat("_Absorption", moving ? .72f : 1.05f);
                EditorUtility.SetDirty(material);
            }

            foreach (Transform surface in water)
            {
                if (surface.name.StartsWith("River_", StringComparison.Ordinal))
                    surface.GetComponent<MeshRenderer>().sharedMaterial = river;
                else if (surface.name.StartsWith("Lake_", StringComparison.Ordinal))
                    surface.GetComponent<MeshRenderer>().sharedMaterial = lake;
            }
        }

        private static void ConfigureNeedles()
        {
            const string fir = Downloaded + "fir_tree_01/fir_tree_01_twig_";
            var photo = ReadImage(fir + "diff_2k.jpg");
            var opacity = ReadImage(fir + "alpha_2k.jpg");
            var previous = ReadImage(LWAssets.Root + "/Textures/Reserve_CanopyAtlas.png");
            const int size = 2048;
            const int band = 1590;
            var pixels = new Color32[size * size];

            // Keep canopy geometry, twig orientation and far LODs. Pack photographed sprigs into the existing branch UVs.
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1);
                float v = y / (float)(size - 1);
                if (y >= band)
                {
                    pixels[y * size + x] = previous.GetPixelBilinear(u, v);
                    continue;
                }

                float t = (v - .035f) / .71f;
                var best = Color.clear;
                AddSprig(ref best, photo, opacity, u, t, .5f, .49f, .48f, .54f, 0f);
                AddSprig(ref best, photo, opacity, u, t, .30f, .38f, .30f, .38f, -.52f);
                AddSprig(ref best, photo, opacity, u, t, .70f, .32f, .30f, .37f, .53f);
                AddSprig(ref best, photo, opacity, u, t, .49f, .73f, .27f, .30f, -.07f);
                // A soft painted core prevents thin leaf cards and mipmaps from opening holes through the crown.
                var core = previous.GetPixelBilinear(u, v);
                if (best.a < .50f && core.a > .45f)
                {
                    best = new Color(core.r * .54f, core.g * .62f, core.b * .56f, core.a * .69f);
                }
                pixels[y * size + x] = best.a > 0f ? best : new Color(.25f, .34f, .21f, 0);
            }

            string atlasPath = LWAssets.Root + "/Textures/Reserve_PhotographicNeedles.png";
            var atlas = new Texture2D(size, size, TextureFormat.RGBA32, false);
            atlas.SetPixels32(pixels);
            WriteImage(atlas, atlasPath);
            Object.DestroyImmediate(photo);
            Object.DestroyImmediate(opacity);
            Object.DestroyImmediate(previous);

            var importer = (TextureImporter)AssetImporter.GetAtPath(atlasPath);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .37f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
            var needles = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Reserve_ReferenceNeedles.mat");
            ReserveSurfaceTextures.ConfigureFoliage(needles, texture);
            needles.SetColor("_BaseColor", new Color(.76f, .85f, .73f));
            needles.SetFloat("_WindStrength", .16f);
            EditorUtility.SetDirty(needles);
        }

        private static void AddSprig(ref Color best, Texture2D photo, Texture2D opacity,
            float u, float v, float x, float y, float width, float height, float rotation)
        {
            var delta = new Vector2((u - x) / width, (v - y) / height);
            float cos = Mathf.Cos(rotation);
            float sin = Mathf.Sin(rotation);
            var sample = new Vector2(delta.x * cos + delta.y * sin, delta.y * cos - delta.x * sin) * .5f + Vector2.one * .5f;
            if (sample.x < 0 || sample.x > 1 || sample.y < 0 || sample.y > 1) return;
            float a = Mathf.Lerp(.288f, .646f, sample.x);
            float b = Mathf.Lerp(.218f, .607f, sample.y);
            float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.09f, .65f, opacity.GetPixelBilinear(a, b).r));
            if (alpha <= best.a) return;
            var color = photo.GetPixelBilinear(a, b);
            best = new Color(Mathf.Min(1f, color.r * 1.16f + .06f), Mathf.Min(1f, color.g * 1.25f + .09f),
                Mathf.Min(1f, color.b * 1.17f + .06f), alpha);
        }

        private static void ConfigureUnderstory()
        {
            var shader = Shader.Find("The Last Watch/Understory Wind");
            foreach (var name in new[] { "Forest_GrassTuft", "Forest_FernClump", "Reserve_MeadowGrass" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/" + name + ".mat");
                var color = material.color;
                material.shader = shader;
                material.color = color;
                material.SetFloat("_WindStrength", name == "Forest_FernClump" ? .065f : .115f);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }
        }

        private static void ConfigureStone(Terrain terrain)
        {
            const string cliffs = Downloaded + "rock_face_04/";
            var layer = terrain.terrainData.terrainLayers.Single(item => item.name == "TL_Rock");
            layer.diffuseTexture = ImportTexture(cliffs + "Diffuse.jpg", TextureImporterType.Default);
            layer.normalMapTexture = ImportTexture(cliffs + "Normal.jpg", TextureImporterType.NormalMap);
            layer.maskMapTexture = PackMask(cliffs + "ARM.jpg", "Reserve_ScreeMask");
            layer.tileSize = new Vector2(5f, 5f);
            layer.normalScale = .72f;
            layer.maskMapRemapMax = new Vector4(0f, 1f, 1f, .38f);
            EditorUtility.SetDirty(layer);

            const string rock = Downloaded + "rock_moss_set_02/rock_moss_set_02_";
            var material = LWAssets.Mat("Reserve_ScannedMossRock", Color.white);
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.enableInstancing = true;
            material.SetTexture("_BaseMap", ImportTexture(rock + "diff_2k.jpg", TextureImporterType.Default));
            material.SetTexture("_BumpMap", ImportTexture(rock + "nor_gl_2k.jpg", TextureImporterType.NormalMap));
            material.SetFloat("_BumpScale", .8f);
            var mask = PackMask(rock + "arm_2k.jpg", "Reserve_MossRockMask");
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetTexture("_OcclusionMap", mask);
            material.SetFloat("_Smoothness", .56f);
            material.SetFloat("_OcclusionStrength", .72f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(material);

            var models = AssetDatabase.LoadAllAssetsAtPath(
                Downloaded + "rock_moss_set_02/MossRockGameLOD.fbx").OfType<Mesh>().ToArray();
            ReplaceBoulder(terrain, models, material);
        }

        private static void ReplaceBoulder(Terrain terrain, Mesh[] scans, Material material)
        {
            var model = terrain.terrainData.treePrototypes.Single(item => item.prefab.name == "Rock_Boulder").prefab;
            string path = AssetDatabase.GetAssetPath(model);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var group = root.GetComponent<LODGroup>();
                var lods = group.GetLODs();
                var bounds = lods[0].renderers.Single().GetComponent<MeshFilter>().sharedMesh.bounds;
                for (int lod = 0; lod < lods.Length; lod++)
                {
                    var scan = scans.Single(item => item.name == $"MossRockLOD{lod}");
                    var detail = lods[lod].renderers.Single();
                    var source = scan.bounds;
                    var scale = new Vector3(bounds.size.x / source.size.x, bounds.size.y / source.size.y, bounds.size.z / source.size.z);
                    var mesh = LWAssets.MeshAsset($"Reserve_ScannedMossRock_LOD{lod}");
                    mesh.Clear();
                    mesh.vertices = scan.vertices.Select(point => bounds.min + Vector3.Scale(point - source.min, scale)).ToArray();
                    mesh.uv = scan.uv;
                    mesh.triangles = scan.triangles;
                    var inverse = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                    mesh.normals = scan.normals.Select(normal => Vector3.Scale(normal, inverse).normalized).ToArray();
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    detail.GetComponent<MeshFilter>().sharedMesh = mesh;
                    detail.sharedMaterial = material;
                    EditorUtility.SetDirty(mesh);
                    Debug.Log($"RESERVE STONE LOD{lod}: {mesh.GetIndexCount(0) / 3} triangles");
                }
                group.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            terrain.terrainData.RefreshPrototypes();
        }

        private static void ConfigureLighting()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = true;
            pipeline.renderScale = 1f;
            pipeline.shadowDistance = 75f;
            EditorUtility.SetDirty(pipeline);
            PlayerSettings.defaultScreenWidth = 3840;
            PlayerSettings.defaultScreenHeight = 2160;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.63f, .70f, .73f);
            RenderSettings.fogDensity = .00118f;
            var sun = RenderSettings.sun;
            sun.color = new Color(1f, .94f, .84f);
            sun.intensity = 1.65f;
            sun.shadowStrength = .89f;
            EditorUtility.SetDirty(sun);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "Reserve-NaturalColor.asset");
            if (profile.TryGet(out ColorAdjustments grade))
            {
                grade.postExposure.Override(.10f);
                grade.contrast.Override(8f);
                grade.saturation.Override(-6f);
                EditorUtility.SetDirty(grade);
            }
            if (profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(1.43f);
                bloom.intensity.Override(.12f);
                EditorUtility.SetDirty(bloom);
            }
            var focusObject = GameObject.Find("Reserve cinematic focus");
            if (!focusObject) focusObject = new GameObject("Reserve cinematic focus", typeof(Volume));
            var focusProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "Reserve-CinematicFocus.asset");
            if (!focusProfile)
            {
                focusProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(focusProfile, Settings + "Reserve-CinematicFocus.asset");
            }
            if (!focusProfile.TryGet(out DepthOfField focus))
            {
                focus = focusProfile.Add<DepthOfField>();
                AssetDatabase.AddObjectToAsset(focus, focusProfile);
            }
            focus.mode.Override(DepthOfFieldMode.Bokeh);
            focus.focusDistance.Override(12f);
            focus.focalLength.Override(50f);
            focus.aperture.Override(4f);
            EditorUtility.SetDirty(focus);
            EditorUtility.SetDirty(focusProfile);
            var focusVolume = focusObject.GetComponent<Volume>();
            focusVolume.isGlobal = true;
            focusVolume.priority = 30f;
            focusVolume.sharedProfile = focusProfile;
            focusVolume.weight = 0f;
        }

        private static void ConfigureTiling(Terrain terrain)
        {
            var bark = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Reserve_ReferenceBark.mat");
            var barkMaps = new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" }.Select(bark.GetTexture);
            var soilMaps = terrain.terrainData.terrainLayers
                .SelectMany(layer => new Texture[] { layer.diffuseTexture, layer.normalMapTexture, layer.maskMapTexture });
            foreach (var texture in barkMaps.Concat(soilMaps).Where(texture => texture).Distinct())
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                if (!importer || importer.wrapMode == TextureWrapMode.Repeat) continue;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D ReadImage(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
                throw new InvalidOperationException("Could not read " + path);
            return texture;
        }

        private static void WriteImage(Texture2D texture, string path)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Texture2D PackMask(string source, string name)
        {
            // Poly Haven packs AO/roughness/metallic. URP expects metallic/AO/detail/smoothness.
            var image = ReadImage(source);
            var pixels = image.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                pixels[i] = new Color32(p.b, p.r, 128, (byte)(255 - p.g));
            }
            var mask = new Texture2D(image.width, image.height, TextureFormat.RGBA32, false, true);
            Object.DestroyImmediate(image);
            mask.SetPixels32(pixels);
            string path = LWAssets.Root + "/Textures/" + name + ".png";
            WriteImage(mask, path);
            return ImportTexture(path, TextureImporterType.Default, false);
        }

        private static Texture2D ImportTexture(string path, TextureImporterType type, bool srgb = true)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new InvalidOperationException("Missing texture: " + path);
            importer.textureType = type;
            importer.sRGBTexture = srgb && type != TextureImporterType.NormalMap;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
