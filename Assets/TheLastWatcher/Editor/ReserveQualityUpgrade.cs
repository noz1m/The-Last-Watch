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
    public static class ReserveQualityUpgrade
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";
        private const string Settings = "Assets/Settings/LastWatch/";
        private const string Downloaded = "Assets/Downloaded/Poly Haven Reserve Materials/";

        internal readonly struct Surface
        {
            public readonly Texture2D Color;
            public readonly Texture2D Normal;
            public readonly Texture2D Mask;

            public Surface(string name)
            {
                var folder = Downloaded + name + "/";
                var maskPath = LWAssets.TexDir + "/ReservePbr_" + name + "_Mask.png";
                WriteMask(folder + "arm.png", maskPath);
                Color = Import(folder + "Diffuse.jpg", TextureImporterType.Default, true);
                Normal = Import(folder + "nor_gl.jpg", TextureImporterType.NormalMap, false);
                Mask = Import(maskPath, TextureImporterType.Default, false);
            }
        }

        [MenuItem("Tools/The Last Watch/Apply reserve visual quality")]
        public static void Apply()
        {
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            UpgradeMaterials(terrain);
            UpgradeFoliage(terrain);
            PlaceForestDebris(terrain);
            UpgradeBoulder();
            UpgradeCampfires();
            UpgradeAtmosphere();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the reserve scene.");
        }

        private static void UpgradeMaterials(Terrain terrain)
        {
            var timber = new Surface("wood_floor_worn");
            var bark = new Surface("pine_bark");
            var litter = new Surface("forrest_ground_03");
            var trail = new Surface("rocky_trail");
            var fabric = new Surface("rough_linen");
            var metal = new Surface("painted_metal_shutter");

            var count = 0;
            var paths = AssetDatabase.FindAssets("t:Material", new[] { LWAssets.MatDir, Settings.TrimEnd('/') });
            foreach (var guid in paths)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                var name = material.name;
                if (name.StartsWith("DispatchModel_Oak", StringComparison.Ordinal) ||
                    name is "DispatchModel_StainedTrim" or "Tower-Floor" or "Tower-Walls" or "Tower-Ceiling" or
                    "Console-Worktop" or "Watchtower-WeatheredTimber" or "Field_OiledTimber" or "Dock-Timber" or
                    "Bridge_Wood" or "Wood" or "Wood_Light" or "Bld_Log" or "Bld_LogDark" or "Dispatch_Walnut")
                {
                    // Keep the shading of the existing oak plank variants and worktop trim.
                    var keepColor = name.StartsWith("DispatchModel_Oak", StringComparison.Ordinal);
                    var tint = name is "Tower-Floor" or "Tower-Walls" or "Tower-Ceiling"
                        ? new Color(.82f, .77f, .70f) : new Color(.86f, .82f, .77f);
                    ApplySurface(material, timber, .56f, !keepColor, preserveTint: keepColor, tint: tint);
                }
                else if (name is "Reserve_ReferenceBark" or "Reserve_Bark" or "Tree_Bark")
                {
                    ApplySurface(material, bark, .78f, true, tint: new Color(.83f, .80f, .75f));
                    material.mainTextureScale = new Vector2(1f, .62f);
                }
                else if (name.StartsWith("Tent_", StringComparison.Ordinal) ||
                    name.StartsWith("Reserve_WeatheredCanvas", StringComparison.Ordinal) ||
                    name is "Field_Canvas" or "Field_Linen" or "DispatchModel_OliveCanvas" or
                    "DispatchModel_SlateWool" or "DispatchModel_StoneLinen" or "DispatchModel_Rug" or
                    "Camp-OchreCanvas" or "Camp-OliveCanvas" or "Dispatch_Canvas" or "Dispatch_Linen")
                {
                    ApplySurface(material, fabric, .38f, false);
                }
                else if (name is "AccessRoad-Gravel" or "Camp-FireStone" or "Roadside_Stucco")
                {
                    ApplySurface(material, trail, .62f, name != "Roadside_Stucco", tint: new Color(.90f,.88f,.83f));
                }
                else if (name is "Camp-LeafLitter")
                {
                    ApplySurface(material, litter, .58f, true, tint: new Color(.97f,.94f,.90f));
                }
                else if (name is "Tower-SeamedRoof" or "Bld_RoofBrown" or "Bld_RoofGreen" or "Bld_RoofDark" or "Bld_GarageDoor")
                {
                    ApplySurface(material, metal, .42f, false);
                }
                else if (name is "CCTV_Body" or "SecurityCamera_Housing" or "Field_PowderCoat" or "Field_Appliance" or
                    "Dispatch_PowderCoat" or "Station-PowderCoat" or "Station-Switchgear" or "Tower-ExteriorIron" ||
                    name.StartsWith("Car_", StringComparison.Ordinal))
                {
                    MakeLit(material);
                    material.SetFloat("_Smoothness", name.StartsWith("Car_", StringComparison.Ordinal) ? .59f : .28f);
                    material.SetFloat("_Metallic", name == "Tower-ExteriorIron" ? .45f : .06f);
                }
                else continue;

                EditorUtility.SetDirty(material);
                count++;
            }

            foreach (var layer in terrain.terrainData.terrainLayers)
            {
                switch (layer.name)
                {
                    case "TL_ForestFloor":
                        SetTerrainSurface(layer, litter, 2.8f, .68f);
                        break;
                    case "TL_Dirt":
                        SetTerrainSurface(layer, trail, 4.2f, .45f);
                        break;
                    case "TL_Gravel":
                        SetTerrainSurface(layer, trail, 2.9f, .68f);
                        break;
                }
            }
            var stone = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Rock_Boulder.mat");
            stone.SetTexture("_SurfaceMap", trail.Color);
            stone.SetColor("_BaseColor", new Color(.50f,.49f,.46f));
            stone.SetColor("_MossColor", new Color(.36f,.42f,.23f));
            EditorUtility.SetDirty(stone);
            Debug.Log($"Reserve materials updated: {count} surface materials and three terrain layers.");
        }

        private static void MakeLit(Material material)
        {
            if (material.shader.name == "Universal Render Pipeline/Lit") return;
            var color = material.color;
            var texture = material.mainTexture;
            var scale = material.mainTextureScale;
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.color = color;
            material.mainTexture = texture;
            material.mainTextureScale = scale;
        }

        internal static void ApplySurface(Material material, Surface surface, float normalScale, bool replaceColor,
            bool preserveTint = false, Color tint = default)
        {
            MakeLit(material);
            if (replaceColor)
            {
                material.mainTexture = surface.Color;
                if (!preserveTint) material.color = tint;
            }
            material.SetTexture("_BumpMap", surface.Normal);
            material.SetFloat("_BumpScale", normalScale);
            material.SetTexture("_MetallicGlossMap", surface.Mask);
            material.SetTexture("_OcclusionMap", surface.Mask);
            material.SetFloat("_OcclusionStrength", .72f);
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
        }

        private static void SetTerrainSurface(TerrainLayer layer, Surface surface, float tile, float normalScale)
        {
            layer.diffuseTexture = surface.Color;
            layer.normalMapTexture = surface.Normal;
            layer.maskMapTexture = surface.Mask;
            layer.maskMapRemapMax = new Vector4(0f, 1f, 1f, .36f);
            layer.tileSize = Vector2.one * tile;
            layer.normalScale = normalScale;
            EditorUtility.SetDirty(layer);
        }

        private static void UpgradeFoliage(Terrain terrain)
        {
            ReserveSurfaceTextures.Canopy();
            for (var variant = 0; variant < 3; variant++)
            for (var lod = 0; lod < 3; lod++)
                ReserveCanopy.Spruce($"Reserve_ReferenceSpruce_{variant}_{lod}", variant, lod);
            ReserveCanopy.Spruce("Reserve_ReferenceSpruce_Horizon", 0, 2);

            foreach (var prototype in terrain.terrainData.treePrototypes)
            {
                var group = prototype.prefab.GetComponent<LODGroup>();
                if (!group) continue;
                var lods = group.GetLODs();
                for (var level = 0; level < lods.Length; level++)
                foreach (var renderer in lods[level].renderers)
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (!material || !material.HasProperty("_WindStrength")) continue;
                        var solidCrown = (prototype.prefab.name is "Tree_Oak" or "Tree_Birch") && level == 0;
                        material.SetFloat("_Cull", (float)(solidCrown ? CullMode.Back : CullMode.Off));
                        material.SetFloat("_WindStrength", level == 0 ? .14f : 0f);
                        if (material.name == "Reserve_ReferenceNeedles")
                        {
                            material.SetFloat("_WindStrength", .13f);
                            material.color = new Color(.37f,.48f,.34f);
                        }
                        material.enableInstancing = true;
                        EditorUtility.SetDirty(material);
                    }

                    if (level < 2 && renderer.TryGetComponent<MeshFilter>(out var filter) &&
                        filter.sharedMesh && AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith(LWAssets.MeshDir + "/", StringComparison.Ordinal) &&
                        renderer.sharedMaterials.Any(material => material && material.IsKeywordEnabled("_NORMALMAP")))
                    {
                        filter.sharedMesh.RecalculateTangents();
                        EditorUtility.SetDirty(filter.sharedMesh);
                    }
                }
            }
        }

        private static void PlaceForestDebris(Terrain terrain)
        {
            var terrainOrigin = terrain.GetPosition();
            var data = terrain.terrainData;
            var layerIndex = Array.FindIndex(data.terrainLayers, layer => layer.name == "TL_Grass");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Reserve_ReferenceBark.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Wood_Light.mat");
            var random = new System.Random(1753);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            Vector3 OnGround(Vector3 at)
            {
                at.y = terrain.SampleHeight(at) + terrainOrigin.y;
                return at;
            }

            foreach (var name in new[] { "Cedar", "Pines", "Lakeside", "ForestLake", "RiverValley", "Riverside" })
            {
                var camp = GameObject.Find("Camp_" + name + "Camp").transform;
                var meshBuilder = new MeshBuilder(2);
                var logs = 0;
                for (var attempt = 0; attempt < 36 && logs < 7; attempt++)
                {
                    var direction = Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward;
                    var start = OnGround(camp.position + direction * Range(17f, 36f));
                    var u = (start.x - terrainOrigin.x) / data.size.x;
                    var v = (start.z - terrainOrigin.z) / data.size.z;
                    if (u <= 0f || u >= 1f || v <= 0f || v >= 1f) continue;
                    var map = data.GetAlphamaps((int)(u * data.alphamapWidth), (int)(v * data.alphamapHeight), 1, 1);
                    if (map[0, 0, layerIndex] < .46f || data.GetSteepness(u, v) > 21f) continue;

                    var radius = Range(.06f,.17f);
                    var axis = Quaternion.Euler(0f, Range(-110f, 110f), 0f) * direction;
                    var end = OnGround(start + axis * Range(.8f, 2.25f));
                    var a = camp.InverseTransformPoint(start + Vector3.up * (radius * .62f));
                    var b = camp.InverseTransformPoint(end + Vector3.up * (radius * .43f));
                    AddBranch(meshBuilder, a, b, radius, radius * Range(.39f, .68f));
                    var knot = Vector3.Lerp(a, b, Range(.25f, .65f));
                    AddBranch(meshBuilder, knot, knot + Vector3.Cross(Vector3.up, axis) * (radius * 2.8f) +
                        Vector3.up * (radius * 1.40f), radius * .42f, radius * .12f);
                    logs++;
                }

                var detail = camp.Find("Fallen limbs");
                if (!detail)
                {
                    detail = new GameObject("Fallen limbs", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    detail.SetParent(camp, false);
                }
                var mesh = meshBuilder.Fill(LWAssets.MeshAsset("Reserve_FallenLimbs_" + name));
                mesh.RecalculateTangents();
                detail.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = detail.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = new[] { bark, wood };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(detail.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                if (!detail.TryGetComponent<LODGroup>(out var lod)) lod = detail.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.25f, new Renderer[] { renderer }) });
                lod.RecalculateBounds();
            }
        }

        private static void AddBranch(MeshBuilder mesh, Vector3 start, Vector3 end, float root, float tip)
        {
            const int sides = 8;
            var axis = (end - start).normalized;
            var right = Vector3.Cross(Vector3.up, axis).normalized;
            var up = Vector3.Cross(axis, right);
            var length = Vector3.Distance(start, end);
            Vector3 Radial(int side)
            {
                var angle = side * (2f * Mathf.PI / sides);
                return right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            }
            for (var side = 0; side < sides; side++)
            {
                var radial = Radial(side);
                var next = Radial(side + 1);
                var a = start + radial * root;
                var b = start + next * root;
                var c = end + next * tip;
                var d = end + radial * tip;
                var u = side / (float)sides;
                var v = (side + 1) / (float)sides;
                mesh.AddUVTri(0, a, b, c, new Vector2(u,0f), new Vector2(v,0f), new Vector2(v,length), radial);
                mesh.AddUVTri(0, a, c, d, new Vector2(u,0f), new Vector2(v,length), new Vector2(u,length), radial);
                var uvA = new Vector2(Mathf.Cos(u * 2f * Mathf.PI), Mathf.Sin(u * 2f * Mathf.PI)) * .49f + Vector2.one * .5f;
                var uvB = new Vector2(Mathf.Cos(v * 2f * Mathf.PI), Mathf.Sin(v * 2f * Mathf.PI)) * .49f + Vector2.one * .5f;
                mesh.AddUVTri(1, start, a, b, Vector2.one * .5f, uvA, uvB, -axis);
                mesh.AddUVTri(1, end, d, c, Vector2.one * .5f, uvA, uvB, axis);
            }
        }

        private static void UpgradeBoulder()
        {
            var mesh = LWAssets.MeshAsset("Rock_Boulder");
            var sourceBounds = mesh.bounds;
            var builder = new MeshBuilder(1);
            const int sides = 18;
            var ringRadii = new[] { .60f, .91f, .87f, .63f, .36f };
            var ringHeights = new[] { -.97f, -.61f, -.08f, .49f, .78f };
            var points = new Vector3[ringRadii.Length, sides];
            for (var row = 0; row < ringRadii.Length; row++)
            for (var side = 0; side < sides; side++)
            {
                var angle = (side + row * .26f) * (2f * Mathf.PI / sides);
                var radius = ringRadii[row] * (1f + .095f * Mathf.Sin(angle * 5f + row) + .057f * Mathf.Cos(angle * 9f));
                var y = ringHeights[row] + (row == 0 ? 0f : .10f * Mathf.Sin(angle * 3f - row));
                points[row, side] = new Vector3(Mathf.Cos(angle) * radius + row * .046f, y, Mathf.Sin(angle) * radius);
            }

            var rawBounds = new Bounds(points[0, 0], Vector3.zero);
            foreach (var point in points) rawBounds.Encapsulate(point);
            Vector3 Fit(Vector3 point) => sourceBounds.center + Vector3.Scale(
                new Vector3((point.x - rawBounds.center.x) / rawBounds.extents.x,
                    (point.y - rawBounds.center.y) / rawBounds.extents.y,
                    (point.z - rawBounds.center.z) / rawBounds.extents.z), sourceBounds.extents);
            for (var side = 0; side < sides; side++)
            {
                var next = (side + 1) % sides;
                for (var row = 1; row < ringRadii.Length; row++)
                    builder.Quad(0, Fit(points[row - 1, side]), Fit(points[row - 1, next]),
                        Fit(points[row, next]), Fit(points[row, side]), sourceBounds.center);
                var top = ringRadii.Length - 1;
                builder.Tri(0, Fit(points[0, side]), Fit(points[0, next]), Fit(new Vector3(0f, -.97f, 0f)), sourceBounds.center);
                builder.Tri(0, Fit(points[top, side]), Fit(points[top, next]), Fit(new Vector3(.19f, .84f, -.08f)), sourceBounds.center);
            }
            builder.Fill(mesh);
        }

        private static void UpgradeCampfires()
        {
            var builder = new MeshBuilder(1);
            for (var plane = 0; plane < 3; plane++)
            {
                var right = Quaternion.Euler(0, plane * 60f, 0) * Vector3.right * .42f;
                var top = Vector3.up * .85f;
                var facing = Vector3.Cross(right, top);
                builder.AddUVTri(0, -right, right, top + right, Vector2.zero, Vector2.right, Vector2.one, facing);
                builder.AddUVTri(0, -right, top + right, top - right, Vector2.zero, Vector2.one, Vector2.up, facing);
            }
            var mesh = builder.Fill(LWAssets.MeshAsset("Reserve_CampfireCards"));
            var material = LWAssets.Mat("Reserve_FlickeringFire", Color.white);
            material.shader = Shader.Find("The Last Watch/Campfire");
            EditorUtility.SetDirty(material);
            foreach (var fire in Object.FindObjectsByType<Transform>().Where(t => t.name == "Campfire"))
            {
                var first = fire.Find("Flame");
                if (!first) continue;
                first.localPosition = Vector3.up * .17f;
                first.localScale = Vector3.one;
                fire.Find("Flame2")?.gameObject.SetActive(false);
                first.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = first.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private static void UpgradeAtmosphere()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/UniversalRP.asset");
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            pipeline.shadowDistance = 66f;
            var settings = new SerializedObject(pipeline);
            settings.FindProperty("m_SoftShadowQuality").intValue = 2;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Settings + "ReserveForwardRenderer.asset");
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (!renderer.postProcessData) throw new InvalidOperationException("URP post-processing resources were not found.");
            EditorUtility.SetDirty(renderer);
            var occlusion = renderer.rendererFeatures.Single(f => f.name == "Reserve ambient occlusion");
            var ao = new SerializedObject(occlusion);
            var aoSettings = ao.FindProperty("m_Settings");
            aoSettings.FindPropertyRelative("Intensity").floatValue = .82f;
            aoSettings.FindPropertyRelative("Radius").floatValue = .55f;
            aoSettings.FindPropertyRelative("Falloff").floatValue = 42f;
            ao.ApplyModifiedPropertiesWithoutUndo();

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Settings + "Reserve-NaturalColor.asset");
            GetOverride<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var grade = GetOverride<ColorAdjustments>(profile);
            grade.postExposure.Override(.16f);
            grade.contrast.Override(6f);
            grade.saturation.Override(-4f);
            var bloom = GetOverride<Bloom>(profile);
            bloom.threshold.Override(1.28f);
            bloom.intensity.Override(.17f);
            bloom.scatter.Override(.58f);
            bloom.clamp.Override(4f);
            bloom.maxIterations.Override(4);
            EditorUtility.SetDirty(profile);

            var skyPath = Downloaded + "kloofendal_38d_partly_cloudy_puresky/Sky.hdr";
            var skyImporter = (TextureImporter)AssetImporter.GetAtPath(skyPath);
            skyImporter.textureShape = TextureImporterShape.TextureCube;
            skyImporter.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
            skyImporter.maxTextureSize = 2048;
            skyImporter.mipmapEnabled = true;
            skyImporter.textureCompression = TextureImporterCompression.CompressedHQ;
            skyImporter.wrapMode = TextureWrapMode.Clamp;
            skyImporter.SaveAndReimport();
            var sky = AssetDatabase.LoadAssetAtPath<Cubemap>(skyPath);
            if (!sky) throw new InvalidOperationException("The daylight HDR cubemap failed to import.");
            var skyMaterial = LWAssets.Mat("Reserve_PhotographicSky", Color.white);
            skyMaterial.shader = Shader.Find("Skybox/Cubemap");
            skyMaterial.SetTexture("_Tex", sky);
            skyMaterial.SetColor("_Tint", new Color(.5f,.5f,.5f));
            skyMaterial.SetFloat("_Exposure", .85f);
            skyMaterial.SetFloat("_Rotation", 0f);
            RenderSettings.skybox = skyMaterial;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = sky;
            RenderSettings.reflectionIntensity = .40f;
            RenderSettings.fogColor = new Color(.62f,.69f,.73f);
            RenderSettings.fogDensity = .00132f;
            RenderSettings.ambientSkyColor = new Color(.58f,.64f,.70f);
            RenderSettings.ambientEquatorColor = new Color(.42f,.44f,.42f);
            RenderSettings.ambientGroundColor = new Color(.24f,.23f,.19f);
            var sun = RenderSettings.sun;
            sun.color = new Color(1f,.95f,.86f);
            sun.intensity = 1.46f;
            sun.shadowStrength = .88f;
            EditorUtility.SetDirty(sun);
            EditorUtility.SetDirty(skyMaterial);
        }

        private static T GetOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(component);
            return component;
        }

        private static Texture2D Import(string path, TextureImporterType type, bool srgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void WriteMask(string path, string destination)
        {
            var data = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!data.LoadImage(File.ReadAllBytes(path))) throw new InvalidOperationException($"Could not decode {path}.");
                var pixels = data.GetPixels32();
                for (var i = 0; i < pixels.Length; i++)
                {
                    var arm = pixels[i];
                    pixels[i] = new Color32(arm.b, arm.r, 128, (byte)(255 - arm.g));
                }
                data.SetPixels32(pixels);
                data.Apply(false);
                File.WriteAllBytes(destination, data.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(data);
            }
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
