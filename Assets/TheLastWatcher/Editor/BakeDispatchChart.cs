using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    internal static class BakeDispatchChart
    {
        public static void Bake()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>().terrainData;
            const int resolution = 2048;
            const string path = "Assets/TheLastWatcher/Generated/Textures/NorthernValleys_SitePlan.asset";
            var alpha = terrain.GetAlphamaps(0, 0, terrain.alphamapWidth, terrain.alphamapHeight);
            var heights = terrain.GetHeights(0, 0, terrain.heightmapResolution, terrain.heightmapResolution);
            var palette = new[] { new Color(.32f,.39f,.27f), new Color(.19f,.30f,.24f),
                new Color(.41f,.43f,.40f), new Color(.77f,.81f,.83f), new Color(.49f,.48f,.36f),
                new Color(.61f,.50f,.33f), new Color(.57f,.57f,.51f) };
            var pixels = new Color32[resolution * resolution];
            var water = new Color(.09f, .23f, .29f);
            var shallows = new Color(.19f, .38f, .41f);
            var coast = new float[resolution];
            for (var y = 0; y < resolution; y++) coast[y] = LWLayout.CoastX((float)y / (resolution - 1));
            for (var y = 0; y < resolution; y++)
            for (var x = 0; x < resolution; x++)
            {
                var u = (float)x / (resolution - 1);
                var v = (float)y / (resolution - 1);
                var uv = new Vector2(u, v);
                var shore = u - coast[y];
                for (var lake = 0; lake < LWLayout.Lakes.Length; lake++)
                    if ((uv - LWLayout.Lakes[lake].c).sqrMagnitude < .008f)
                        shore = Mathf.Min(shore, (LWLayout.LakeF(lake, uv) - 1) * LWLayout.Lakes[lake].r);
                if (shore < -.002f)
                {
                    pixels[y * resolution + x] = Color.Lerp(shallows, water, Mathf.Clamp01(-shore * 160));
                    continue;
                }

                var ax = Mathf.Min((int)(u * terrain.alphamapWidth), terrain.alphamapWidth - 1);
                var ay = Mathf.Min((int)(v * terrain.alphamapHeight), terrain.alphamapHeight - 1);
                var color = Color.black;
                for (var layer = 0; layer < Mathf.Min(palette.Length, alpha.GetLength(2)); layer++)
                    color += palette[layer] * alpha[ay, ax, layer];

                var hx = u * (heights.GetLength(1) - 1);
                var hy = v * (heights.GetLength(0) - 1);
                var height = Height(hx, hy);
                var slope = (Height(hx + 1, hy - 1) - Height(hx - 1, hy + 1)) * terrain.size.y;
                var contour = height * terrain.size.y / 35f;
                var contourDistance = Mathf.Abs(contour - Mathf.Round(contour));
                var relief = Mathf.Clamp(slope * .022f, -.29f, .29f);
                var texture = (Mathf.PerlinNoise(u * 480, v * 480) - .5f) * .22f;
                color *= .98f + relief + texture - (1 - Mathf.SmoothStep(0, 1, contourDistance / .042f)) * .075f;
                pixels[y * resolution + x] = color;
            }
            var textureAsset = new Texture2D(resolution, resolution, TextureFormat.RGB24, true)
            {
                name = "Northern Valleys relief chart",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            textureAsset.SetPixels32(pixels);
            textureAsset.Apply();
            EditorUtility.CompressTexture(textureAsset, TextureFormat.DXT1, TextureCompressionQuality.Best);
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorUtility.CopySerialized(textureAsset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(textureAsset);
            AssetDatabase.SaveAssets();

            float Height(float x, float y)
            {
                x = Mathf.Clamp(x, 0, heights.GetLength(1) - 1);
                y = Mathf.Clamp(y, 0, heights.GetLength(0) - 1);
                var ix = Mathf.Min((int)x, heights.GetLength(1) - 2);
                var iy = Mathf.Min((int)y, heights.GetLength(0) - 2);
                return Mathf.Lerp(Mathf.Lerp(heights[iy, ix], heights[iy, ix + 1], x - ix),
                    Mathf.Lerp(heights[iy + 1, ix], heights[iy + 1, ix + 1], x - ix), y - iy);
            }
        }
    }
}
