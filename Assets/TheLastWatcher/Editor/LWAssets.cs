using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    /// <summary>Материалы, текстуры, процедурные меши и префабы деревьев. Всё сохраняется в Assets/TheLastWatcher/Generated.</summary>
    internal static class LWAssets
    {
        public const string Root = "Assets/TheLastWatcher/Generated";
        public const string MatDir = Root + "/Materials";
        public const string MeshDir = Root + "/Meshes";
        public const string TexDir = Root + "/Textures";
        public const string PrefabDir = Root + "/Prefabs";
        public const string TerrainDir = Root + "/Terrain";

        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();

        public enum Pipeline { BuiltIn, URP, HDRP }
        public static Pipeline CurrentPipeline
        {
            get
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                if (rp == null) return Pipeline.BuiltIn;
                return rp.GetType().Name.Contains("HDRenderPipeline") ? Pipeline.HDRP : Pipeline.URP;
            }
        }

        public static void Begin()
        {
            _mats.Clear();
            _meshes.Clear();
            EnsureFolder(MatDir);
            EnsureFolder(MeshDir);
            EnsureFolder(TexDir);
            EnsureFolder(PrefabDir);
            EnsureFolder(TerrainDir);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        // ------------------------------------------------------------------ Materials

        static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            Shader s = null;
            switch (CurrentPipeline)
            {
                case Pipeline.URP: s = Shader.Find("Universal Render Pipeline/Lit"); break;
                case Pipeline.HDRP: s = Shader.Find("HDRP/Lit"); break;
            }
            if (s == null) s = rp != null && rp.defaultMaterial != null ? rp.defaultMaterial.shader : Shader.Find("Standard");
            return s;
        }

        public static Material Mat(string name, Color color, float smoothness = 0.15f, float metallic = 0f)
        {
            return MatEx(name, color, smoothness, metallic, Color.black, false);
        }

        public static Material Emissive(string name, Color color, float intensity = 2f)
        {
            return MatEx(name, color, 0.3f, 0f, color * intensity, false);
        }

        public static Material Water(string name, Color color)
        {
            return MatEx(name, color, 0.93f, 0f, Color.black, true);
        }

        public static Material MatEx(string name, Color color, float smoothness, float metallic, Color emission, bool transparent)
        {
            Material m;
            if (_mats.TryGetValue(name, out m) && m != null) return m;

            string path = MatDir + "/" + name + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            Shader shader = LitShader();
            if (isNew) m = new Material(shader);
            else if (m.shader != shader) m.shader = shader;

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
                if (m.HasProperty("_EmissiveColor"))
                {
                    m.SetColor("_EmissiveColor", emission * 400f); // HDRP работает в физических единицах
                    m.EnableKeyword("_EMISSIVE_COLOR_MAP");
                }
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (transparent) MakeTransparent(m);
            m.enableInstancing = true;

            if (isNew) AssetDatabase.CreateAsset(m, path);
            else EditorUtility.SetDirty(m);
            _mats[name] = m;
            return m;
        }

        static void MakeTransparent(Material m)
        {
            if (m.HasProperty("_Surface")) // URP Lit
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else if (m.HasProperty("_Mode")) // Built-in Standard
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHABLEND_ON");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            // HDRP: оставляем непрозрачной глянцевой водой — для HDRP лучше поставить штатную HDRP Water.
        }

        // ------------------------------------------------------------------ Textures

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static int Mod(int a, int p) { int r = a % p; return r < 0 ? r + p : r; }

        static float TileValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int X0 = Mod(x0, period), X1 = Mod(x0 + 1, period), Y0 = Mod(y0, period), Y1 = Mod(y0 + 1, period);
            float a = Hash(X0, Y0, seed), b = Hash(X1, Y0, seed), c = Hash(X0, Y1, seed), d = Hash(X1, Y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float TileFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            int p = basePeriod;
            for (int o = 0; o < octaves; o++)
            {
                sum += amp * TileValueNoise(u * p, v * p, p, seed + o * 31);
                norm += amp;
                amp *= 0.5f;
                p *= 2;
            }
            return sum / norm;
        }

        /// <summary>Генерирует бесшовную текстуру шума и сохраняет как PNG-ассет.</summary>
        public static Texture2D NoiseTexture(string name, Color a, Color b, Color speck, float speckDensity, int basePeriod, int seed, bool streaks = false)
        {
            const int N = 512;
            string path = TexDir + "/" + name + ".png";
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n = TileFbm(u, v, basePeriod, 5, seed);
                    if (streaks) n = Mathf.Lerp(n, TileFbm(u, v * 0.25f + n * 0.3f, basePeriod * 4, 3, seed + 7), 0.45f);
                    Color c = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, n));
                    float s = Hash(x, y, seed + 99);
                    if (s < speckDensity) c = Color.Lerp(c, speck, 0.4f + 0.6f * (s / Mathf.Max(speckDensity, 1e-4f)));
                    float fine = TileValueNoise(u * 128f, v * 128f, 128, seed + 3);
                    c *= 0.9f + 0.2f * fine;
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(FullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.anisoLevel = 4;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static string FullPath(string assetPath)
        {
            return Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath).Replace('\\', '/');
        }

        public static TerrainLayer Layer(string name, Texture2D tex, float tile, float smoothness)
        {
            string path = TerrainDir + "/" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            bool isNew = l == null;
            if (isNew) l = new TerrainLayer();
            l.diffuseTexture = tex;
            l.tileSize = new Vector2(tile, tile);
            l.smoothness = smoothness;
            l.metallic = 0f;
            if (isNew) AssetDatabase.CreateAsset(l, path);
            else EditorUtility.SetDirty(l);
            return l;
        }

        // ------------------------------------------------------------------ Meshes

        /// <summary>Возвращает меш-ассет (существующий очищается, чтобы сохранить ссылки).</summary>
        public static Mesh MeshAsset(string name)
        {
            Mesh m;
            if (_meshes.TryGetValue(name, out m) && m != null) return m;
            string path = MeshDir + "/" + name + ".asset";
            m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                m = new Mesh { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            else m.Clear();
            _meshes[name] = m;
            return m;
        }

        public static Mesh Prism()
        {
            // Двускатная крыша / палатка: основание x,z ∈ [-0.5,0.5], конёк вдоль X на y=1, z=0.
            var mb = new MeshBuilder(1);
            Vector3 c = new Vector3(0f, 0.35f, 0f);
            Vector3 a0 = new Vector3(-0.5f, 0, -0.5f), a1 = new Vector3(0.5f, 0, -0.5f);
            Vector3 b0 = new Vector3(-0.5f, 0, 0.5f), b1 = new Vector3(0.5f, 0, 0.5f);
            Vector3 r0 = new Vector3(-0.5f, 1, 0), r1 = new Vector3(0.5f, 1, 0);
            mb.Quad(0, a0, a1, r1, r0, c);
            mb.Quad(0, b1, b0, r0, r1, c);
            mb.Tri(0, a0, r0, b0, c);
            mb.Tri(0, a1, b1, r1, c);
            mb.Quad(0, a0, b0, b1, a1, c);
            return mb.Fill(MeshAsset("LW_Prism"));
        }

        public static Mesh Cone(string name, int seg, float angleOffsetDeg = 0f)
        {
            var mb = new MeshBuilder(1);
            AddCone(mb, 0, seg, 1f, 0f, 1f, angleOffsetDeg);
            return mb.Fill(MeshAsset(name));
        }

        public static Mesh Pyramid() { return Cone("LW_Pyramid", 4, 45f); }

        public static Mesh Disc(string name, int seg)
        {
            var mb = new MeshBuilder(1);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                mb.TriFacing(0, Vector3.zero, p0, p1, Vector3.up);
            }
            return mb.Fill(MeshAsset(name), true);
        }

        public static void AddCone(MeshBuilder mb, int sub, int seg, float radius, float y0, float height, float angleOffsetDeg = 0f)
        {
            Vector3 apex = new Vector3(0, y0 + height, 0);
            Vector3 center = new Vector3(0, y0 + height * 0.3f, 0);
            float off = angleOffsetDeg * Mathf.Deg2Rad;
            for (int i = 0; i < seg; i++)
            {
                float a0 = off + i * Mathf.PI * 2f / seg, a1 = off + (i + 1) * Mathf.PI * 2f / seg;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, y0, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, y0, Mathf.Sin(a1) * radius);
                mb.Tri(sub, p0, p1, apex, center);
                mb.TriFacing(sub, new Vector3(0, y0, 0), p0, p1, Vector3.down);
            }
        }

        public static void AddCylinder(MeshBuilder mb, int sub, int seg, float radius, float y0, float height, float topRadiusMul = 1f)
        {
            Vector3 center = new Vector3(0, y0 + height * 0.5f, 0);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = d0 * radius + Vector3.up * y0, b1 = d1 * radius + Vector3.up * y0;
                Vector3 t0 = d0 * radius * topRadiusMul + Vector3.up * (y0 + height), t1 = d1 * radius * topRadiusMul + Vector3.up * (y0 + height);
                mb.Quad(sub, b0, b1, t1, t0, center);
            }
        }

        /// <summary>Низкополигональная сфера (опционально с шумовой деформацией — для валунов и крон).</summary>
        public static void AddLowSphere(MeshBuilder mb, int sub, Vector3 center, Vector3 radius, int lon, int lat, float jitter, int seed)
        {
            var rnd = new System.Random(seed);
            var grid = new Vector3[lat + 1, lon];
            for (int j = 0; j <= lat; j++)
            {
                float th = Mathf.PI * j / lat;
                for (int i = 0; i < lon; i++)
                {
                    float ph = Mathf.PI * 2f * i / lon;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    float k = 1f + (j == 0 || j == lat ? 0f : ((float)rnd.NextDouble() * 2f - 1f) * jitter);
                    grid[j, i] = center + Vector3.Scale(d, radius) * k;
                }
            }
            for (int j = 0; j < lat; j++)
            {
                for (int i = 0; i < lon; i++)
                {
                    int i1 = (i + 1) % lon;
                    Vector3 a = grid[j, i], b = grid[j, i1], c = grid[j + 1, i1], d = grid[j + 1, i];
                    if (j == 0) mb.Tri(sub, a, c, d, center);
                    else if (j == lat - 1) mb.Tri(sub, a, b, d, center);
                    else mb.Quad(sub, a, b, c, d, center);
                }
            }
        }

        // ------------------------------------------------------------------ Tree prefabs

        // Distant trunks and crowns use one material and one draw per tree.
        private static void ApplyTreePalette(Mesh mesh, float crownU)
        {
            var trunk = mesh.GetTriangles(0);
            var crown = mesh.GetTriangles(1);
            var uv = new Vector2[mesh.vertexCount];
            foreach (var index in trunk) uv[index] = new Vector2(1f / 6f, .5f);
            foreach (var index in crown) uv[index] = new Vector2(crownU, .5f);
            mesh.uv = uv;
            mesh.subMeshCount = 1;
            mesh.SetTriangles(trunk.Concat(crown).ToArray(), 0);
            EditorUtility.SetDirty(mesh);
        }

        private static Material TreePalette()
        {
            const string path = TexDir + "/Tree_LODPalette.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                texture = new Texture2D(3, 1, TextureFormat.RGB24, false);
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                AssetDatabase.CreateAsset(texture, path);
            }
            texture.SetPixels(new[] { new Color(.30f, .20f, .13f), new Color(.20f, .34f, .19f),
                new Color(.29f, .45f, .19f) });
            texture.Apply();
            EditorUtility.SetDirty(texture);
            var material = Mat("Tree_LODPalette", Color.white, .05f);
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static GameObject[] TreePrefabs()
        {
            var bark = Mat("Tree_Bark", new Color(0.30f, 0.20f, 0.13f), 0.05f);
            var birchBark = Mat("Tree_BirchBark", new Color(0.85f, 0.83f, 0.78f), 0.1f);
            var pine = Mat("Tree_PineNeedles", new Color(.20f, .34f, .19f), 0.05f);
            var spruce = Mat("Tree_SpruceNeedles", new Color(.15f, .28f, .18f), 0.05f);
            var leaves = Mat("Tree_BirchLeaves", new Color(.36f, .48f, .25f), 0.05f);
            var oakLeaves = Mat("Tree_OakLeaves", new Color(.29f, .45f, .19f), .05f);
            var rock = Mat("Rock_Boulder", new Color(0.42f, 0.41f, 0.39f), 0.1f);

            // --- Сосна
            var mb = new MeshBuilder(2);
            AddCylinder(mb, 0, 7, .33f, -.5f, 10.6f, .28f);
            AddLowSphere(mb, 1, new Vector3(-.38f, 9.7f, 0), new Vector3(3.05f, 2.5f, 2.65f), 8, 4, .18f, 12);
            AddLowSphere(mb, 1, new Vector3(1.55f, 8.5f, .25f), new Vector3(1.85f, 1.75f, 1.70f), 7, 4, .15f, 14);
            AddLowSphere(mb, 1, new Vector3(-1.15f, 7.65f, -.65f), new Vector3(1.7f, 1.4f, 1.55f), 7, 4, .13f, 17);
            AddTreeBranch(mb, new Vector3(0, 5.85f, 0), new Vector3(1.6f, 8.35f, .26f), .14f);
            AddTreeBranch(mb, new Vector3(0, 5.35f, 0), new Vector3(-1.42f, 7.78f, -.72f), .12f);
            Mesh pine0 = mb.Fill(MeshAsset("Tree_Pine_LOD0"));
            mb = new MeshBuilder(2);
            AddCylinder(mb, 0, 4, .29f, -.5f, 9.6f, .28f);
            AddLowSphere(mb, 1, new Vector3(0, 9.15f, 0), new Vector3(3.1f, 3.0f, 2.7f), 5, 3, .12f, 22);
            Mesh pine1 = mb.Fill(MeshAsset("Tree_Pine_LOD1"));

            var (spruce0, spruce1) = BuildSpruceMeshes();

            // --- Берёза
            mb = new MeshBuilder(2);
            AddCylinder(mb, 0, 6, 0.2f, -0.5f, 7.5f, 0.6f);
            AddLowSphere(mb, 1, new Vector3(0, 7.2f, 0), new Vector3(2.4f, 3.0f, 2.4f), 8, 6, 0.18f, 11);
            AddLowSphere(mb, 1, new Vector3(0.9f, 5.6f, 0.4f), new Vector3(1.5f, 1.6f, 1.5f), 7, 5, 0.2f, 12);
            Mesh birch0 = mb.Fill(MeshAsset("Tree_Birch_LOD0"));
            mb = new MeshBuilder(1);
            AddLowSphere(mb, 0, new Vector3(0, 6.8f, 0), new Vector3(2.5f, 3.4f, 2.5f), 5, 4, 0f, 1);
            Mesh birch1 = mb.Fill(MeshAsset("Tree_Birch_LOD1"));

            // --- Валун
            mb = new MeshBuilder(1);
            AddLowSphere(mb, 0, new Vector3(0, 0.35f, 0), new Vector3(1.6f, 1.1f, 1.3f), 9, 6, 0.22f, 5);
            Mesh boulder = mb.Fill(MeshAsset("Rock_Boulder"));

            mb = new MeshBuilder(2);
            AddCylinder(mb, 0, 8, .64f, -.5f, 7.8f, .37f);
            AddLowSphere(mb, 1, new Vector3(0, 9f, 0), new Vector3(3.7f, 3.1f, 3.4f), 8, 5, .19f, 31);
            AddLowSphere(mb, 1, new Vector3(2.2f, 7.55f, .45f), new Vector3(2.25f, 2.1f, 2.35f), 7, 4, .18f, 32);
            AddLowSphere(mb, 1, new Vector3(-2.1f, 7.8f, -.8f), new Vector3(2.5f, 2.25f, 2.35f), 7, 4, .17f, 33);
            AddTreeBranch(mb, new Vector3(0, 3.3f, 0), new Vector3(2.4f, 7.5f, .58f), .31f);
            AddTreeBranch(mb, new Vector3(0, 3.9f, 0), new Vector3(-2.5f, 7.9f, -.92f), .26f);
            AddTreeBranch(mb, new Vector3(0, 4.4f, 0), new Vector3(.75f, 7.65f, -2.15f), .19f);
            var oak0 = mb.Fill(MeshAsset("Tree_Oak_LOD0"));
            mb = new MeshBuilder(2);
            AddCylinder(mb, 0, 4, .59f, -.5f, 7.5f, .45f);
            AddLowSphere(mb, 1, new Vector3(0, 8.85f, 0), new Vector3(4.05f, 3.15f, 3.65f), 6, 4, .13f, 31);
            var oak1 = mb.Fill(MeshAsset("Tree_Oak_LOD1"));

            ApplyTreePalette(pine1, .5f);
            ApplyTreePalette(oak1, 5f / 6f);
            var palette = TreePalette();
            return new[]
            {
                TreePrefab("Tree_Pine", pine0, new[] { bark, pine }, pine1, new[] { palette }),
                TreePrefab("Tree_Spruce", spruce0, new[] { bark, spruce }, spruce1, new[] { spruce }),
                TreePrefab("Tree_Birch", birch0, new[] { birchBark, leaves }, birch1, new[] { leaves }),
                TreePrefab("Rock_Boulder", boulder, new[] { rock }, null, null),
                TreePrefab("Tree_Oak", oak0, new[] { bark, oakLeaves }, oak1, new[] { palette }),
            };
        }

        internal static (Mesh near, Mesh far) BuildSpruceMeshes()
        {
            var near = new MeshBuilder(2);
            AddCylinder(near, 0, 7, .29f, -.35f, 12.25f, .12f);
            for (var tier = 0; tier < 7; tier++)
            {
                var radius = Mathf.Max(.59f, 2.8f - tier * .41f);
                var y = tier < 5 ? 3.2f + tier * 1.48f : 10.27f + (tier - 5) * .8f;
                var count = tier < 3 ? 6 : tier < 5 ? 5 : 4;
                for (var branch = 0; branch < count; branch++)
                {
                    var angle = branch * (2f * Mathf.PI / count) + tier * .73f;
                    var spread = radius * (1f + .14f * Mathf.Sin(branch * 2.31f + tier));
                    AddSpruceBough(near, angle, y + .18f * Mathf.Sin(branch * 4f), spread);
                }
            }
            AddSpruceTip(near, 1, 7);

            var far = new MeshBuilder(1);
            AddCone(far, 0, 5, 2.75f, 2.3f, 6.5f, 17f);
            AddCone(far, 0, 5, 1.93f, 5.3f, 5.7f, 48f);
            AddLowSphere(far, 0, new Vector3(.02f, 9.55f, -.08f), new Vector3(1.2f, 1.78f, 1.01f), 6, 3, .17f, 49);
            AddLowSphere(far, 0, new Vector3(-.40f, 10.41f, .20f), new Vector3(.65f, .76f, .57f), 5, 3, .14f, 76);
            AddSpruceTip(far, 0, 5);
            return (near.Fill(MeshAsset("Tree_Spruce_LOD0")), far.Fill(MeshAsset("Tree_Spruce_LOD1")));
        }

        private static void AddSpruceTip(MeshBuilder mesh, int submesh, int sides)
        {
            // A short, offset leader is surrounded by uneven, overlapping sprays.
            AddLowSphere(mesh, submesh, new Vector3(.05f, 11.35f, -.02f),
                new Vector3(.48f, .87f, .37f), sides, 4, .19f, 81);
            AddLowSphere(mesh, submesh, new Vector3(.33f, 11.58f, .11f),
                new Vector3(.34f, .56f, .29f), sides, 3, .19f, 82);
            AddLowSphere(mesh, submesh, new Vector3(-.22f, 11.73f, -.15f),
                new Vector3(.27f, .52f, .23f), sides, 3, .17f, 83);
            AddLowSphere(mesh, submesh, new Vector3(.16f, 12.01f, -.03f),
                new Vector3(.19f, .34f, .17f), sides, 4, .14f, 84);
        }

        private static void AddSpruceBough(MeshBuilder mesh, float angle, float y, float radius)
        {
            var forward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var side = new Vector3(-forward.z, 0, forward.x);
            var origin = Vector3.up * y;
            Vector3 P(float distance, float lateral, float height) =>
                origin + radius * (forward * distance + side * lateral + Vector3.up * height);
            var crest = P(.25f, 0, .30f);
            var underside = P(.39f, 0, -.16f);
            var outline = new[] { P(.02f, 0, .13f), P(.32f, -.32f, -.05f), P(.46f, -.19f, -.05f),
                P(.68f, -.28f, -.18f), P(.77f, -.10f, -.13f), P(1f, 0, -.24f),
                P(.78f, .10f, -.11f), P(.62f, .27f, -.14f), P(.45f, .19f, -.02f), P(.28f, .29f, -.03f) };
            for (var i = 0; i < outline.Length; i++)
            {
                var next = outline[(i + 1) % outline.Length];
                mesh.TriFacing(1, outline[i], next, crest, Vector3.up);
                mesh.TriFacing(1, outline[i], next, underside, Vector3.down);
            }
        }

        private static void AddTreeBranch(MeshBuilder mesh, Vector3 start, Vector3 end, float radius)
        {
            var direction = (end - start).normalized;
            var right = Vector3.Cross(direction, Vector3.forward).normalized;
            var front = Vector3.Cross(direction, right);
            for (var i = 0; i < 5; i++)
            {
                Vector3 Ring(int index)
                {
                    var angle = index * Mathf.PI * 2f / 5f;
                    return radius * (right * Mathf.Cos(angle) + front * Mathf.Sin(angle));
                }
                var a = Ring(i);
                var b = Ring(i + 1);
                mesh.Quad(0, start + a, start + b, end + b * .19f, end + a * .19f, (start + end) / 2);
            }
        }

        static GameObject TreePrefab(string name, Mesh lod0, Material[] mats0, Mesh lod1, Material[] mats1)
        {
            var root = new GameObject(name);
            var g0 = new GameObject("LOD0");
            g0.transform.SetParent(root.transform, false);
            g0.AddComponent<MeshFilter>().sharedMesh = lod0;
            var r0 = g0.AddComponent<MeshRenderer>();
            r0.sharedMaterials = mats0;
            if (lod1 != null)
                foreach (var material in mats0) material.enableInstancing = true;

            var lg = root.AddComponent<LODGroup>();
            if (lod1 != null)
            {
                var g1 = new GameObject("LOD1");
                g1.transform.SetParent(root.transform, false);
                g1.AddComponent<MeshFilter>().sharedMesh = lod1;
                var r1 = g1.AddComponent<MeshRenderer>();
                r1.sharedMaterials = mats1;
                r1.shadowCastingMode = ShadowCastingMode.Off;
                lg.SetLODs(new[] { new LOD(0.16f, new Renderer[] { r0 }), new LOD(0.006f, new Renderer[] { r1 }) });
            }
            else
            {
                lg.SetLODs(new[] { new LOD(0.01f, new Renderer[] { r0 }) });
            }
            lg.RecalculateBounds();

            string path = PrefabDir + "/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }

    /// <summary>Мини-сборщик мешей с плоским затенением (low-poly) и автоматическим выбором порядка обхода.</summary>
    internal class MeshBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int>[] _subs;

        public MeshBuilder(int submeshes)
        {
            _subs = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++) _subs[i] = new List<int>();
        }

        /// <summary>Треугольник, лицевая сторона смотрит от точки inside.</summary>
        public void Tri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            TriFacing(sub, a, b, c, (a + b + c) / 3f - inside);
        }

        public void TriFacing(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, facing) < 0f) { Vector3 t = b; b = c; c = t; }
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _uv.Add(UV(a)); _uv.Add(UV(b)); _uv.Add(UV(c));
            _subs[sub].Add(i); _subs[sub].Add(i + 1); _subs[sub].Add(i + 2);
        }

        public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Tri(sub, a, b, c, inside);
            Tri(sub, a, c, d, inside);
        }

        public void QuadFacing(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            TriFacing(sub, a, b, c, facing);
            TriFacing(sub, a, c, d, facing);
        }

        public void AddUVTri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 facing)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, facing) < 0f) { Vector3 t = b; b = c; c = t; Vector2 tu = ub; ub = uc; uc = tu; }
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _uv.Add(ua); _uv.Add(ub); _uv.Add(uc);
            _subs[sub].Add(i); _subs[sub].Add(i + 1); _subs[sub].Add(i + 2);
        }

        static Vector2 UV(Vector3 p) { return new Vector2(p.x + p.z, p.y); }

        public Mesh Fill(Mesh m, bool smooth = false)
        {
            m.Clear();
            m.indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(_v);
            m.SetUVs(0, _uv);
            m.subMeshCount = _subs.Length;
            for (int s = 0; s < _subs.Length; s++) m.SetTriangles(_subs[s], s);
            m.RecalculateNormals();
            if (smooth)
            {
                var n = new Vector3[_v.Count];
                for (int i = 0; i < n.Length; i++) n[i] = Vector3.up;
                m.normals = n;
            }
            m.RecalculateBounds();
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
