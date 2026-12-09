using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    internal static class ReserveSurfaceTextures
    {
        [MenuItem("The Last Watch/Refresh canopy atlas")]
        public static void RefreshCanopyAtlas() => Canopy();

        public static Texture2D Canopy()
        {
            const int width = 1024;
            const int height = 1024;
            const int scale = width / 256;
            var random = new System.Random(4163);
            var pixel = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (y >= 204 * scale)
                {
                    var fine = .57f + .24f * Mathf.PerlinNoise(x*.04f, y*.07f) +
                        .16f * Mathf.PerlinNoise(x*.17f, y*.24f) + .08f*(float)random.NextDouble();
                    pixel[y*width+x] = new Color(fine*.88f, fine, fine*.79f, 1f);
                }
                else pixel[y*width+x] = new Color(.80f, .90f, .67f, 0);
            }

            void Stroke(Vector2 a, Vector2 b, float radius, Color color)
            {
                a *= scale;
                b *= scale;
                radius *= scale;
                for (var y = Mathf.Max(0, (int)(Mathf.Min(a.y,b.y) - radius)); y <= Mathf.Min(194 * scale, Mathf.Max(a.y,b.y) + radius); y++)
                for (var x = Mathf.Max(0, (int)(Mathf.Min(a.x,b.x) - radius)); x <= Mathf.Min(width - 1, Mathf.Max(a.x,b.x) + radius); x++)
                {
                    var p = new Vector2(x, y);
                    var t = Mathf.Clamp01(Vector2.Dot(p-a, b-a) / (b-a).sqrMagnitude);
                    if ((p - Vector2.Lerp(a,b,t)).sqrMagnitude <= Mathf.Pow(radius * (1f - .72f * t),2f))
                    {
                        var variation = .88f + .16f * Mathf.PerlinNoise(x*.17f, y*.27f) + .08f * t;
                        pixel[y*width+x] = new Color(color.r * variation, color.g * variation, color.b * variation, 1f);
                    }
                }
            }

            var root = new Vector2(128, 6);
            var tip = new Vector2(129, 187);
            var wood = new Color(.40f,.43f,.27f,1f);
            var deep = new Color(.43f,.60f,.38f,1f);
            var bright = new Color(.80f,.88f,.63f,1f);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            Stroke(root, tip, 2.65f, wood);
            for (var branch = 0; branch < 19; branch++)
            foreach (var side in new[] { -1, 1 })
            {
                var t = .06f + branch * .046f + Range(-.014f, .022f);
                var start = Vector2.Lerp(root, tip, t);
                var spread = (99f - branch * 4.15f) * Range(.75f, 1.10f);
                var elbow = start + new Vector2(side * spread * .63f, (1f-t) * Range(13f, 26f) + 5f);
                var end = start + new Vector2(side * spread, (1f-t) * Range(23f, 40f) + 8f);
                Stroke(start, elbow, Range(1.9f,3f), deep);
                Stroke(elbow, end, Range(1.1f,1.9f), deep);
                for (var spray = 0; spray < 20; spray++)
                {
                    var fraction = Mathf.Clamp01((spray + 1 + Range(-.6f,.6f)) / 21f);
                    var node = fraction < .63f ? Vector2.Lerp(start, elbow, fraction / .63f) :
                        Vector2.Lerp(elbow, end, (fraction - .63f) / .37f);
                    var reach = (1f - fraction * .53f) * Range(8f, 23f);
                    var color = Color.Lerp(deep, bright, Range(.12f,.68f) + .18f * fraction);
                    var direction = new Vector2(side * reach * Range(.53f,.88f), reach * Range(.77f,1.25f));
                    if (spray % 3 == 1) direction.y *= -.70f;
                    Stroke(node, node + direction, Range(.64f,1.12f), color);
                    for (var needle = 0; needle < 10; needle++)
                    {
                        var ratio = (needle + 1) / 11f;
                        var basePoint = node + direction * ratio;
                        var needleLength = (1f - .65f * ratio) * Range(2.2f, 5.9f);
                        var offset = new Vector2(side * needleLength * Range(.4f,1f),
                            needleLength * (needle % 2 == 0 ? .72f : -.52f));
                        Stroke(basePoint, basePoint + offset, Range(.26f,.60f),
                            Color.Lerp(color, bright, Range(0f,.47f)));
                    }
                }
            }
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false);
            texture.SetPixels32(pixel);
            texture.Apply();
            const string path = "Assets/TheLastWatcher/Generated/Textures/Reserve_CanopyAtlas.png";
            File.WriteAllBytes(LWAssets.FullPath(path),texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .37f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void ConfigureFoliage(Material material, Texture2D atlas)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", atlas);
            else material.mainTexture = atlas;
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", .37f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        public static Texture2D Bark() => LWAssets.NoiseTexture("Reserve_BarkGrain", new Color(.48f,.41f,.34f),
            new Color(.88f,.80f,.69f), new Color(.32f,.26f,.22f), .045f, 13, 671, true);

        public static void ImproveBuildings()
        {
            const string folder = "Assets/TheLastWatcher/Generated/Materials/";
            var texture = LWAssets.NoiseTexture("Reserve_StuccoGrain", new Color(.73f,.72f,.70f),
                new Color(.99f,.96f,.92f), new Color(.61f,.59f,.56f), .09f, 8, 417);
            foreach (var name in new[] { "Roadside_Stucco", "Roadside_Navy" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(folder + name + ".mat");
                material.mainTexture = texture;
                material.mainTextureScale = new Vector2(6f, 3f);
                EditorUtility.SetDirty(material);
            }
        }
    }
}
