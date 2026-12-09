using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Окно генератора карты «The Last Watcher — Заповедник Северные долины».
    /// Меню: Tools ▸ The Last Watcher ▸ Map Generator
    /// </summary>
    public class LastWatcherMapWindow : EditorWindow
    {
        const string RootName = "TheLastWatcher_Map";

        int _size = 4096;
        float _height = 600f;
        int _resIndex = 1;
        int _seed = 1337;
        float _treeDensity = 1f;
        bool _trees = true, _props = true, _water = true, _lighting = true;
        int _captureRes = 4096;

        static readonly int[] ResValues = { 1025, 2049, 4097 };
        static readonly string[] ResLabels = { "1025 (быстро, 4 м/пиксель)", "2049 (рекомендуется, 2 м)", "4097 (максимум, 1 м, медленно)" };
        static readonly int[] SizeValues = { 2048, 3072, 4096, 6144, 8192 };
        static readonly string[] SizeLabels = { "2 × 2 км", "3 × 3 км", "4 × 4 км (по умолчанию)", "6 × 6 км", "8 × 8 км" };

        [MenuItem("Tools/The Last Watcher/Map Generator", false, 0)]
        static void Open()
        {
            var w = GetWindow<LastWatcherMapWindow>("Last Watcher Map");
            w.minSize = new Vector2(380, 430);
        }

        [MenuItem("Tools/The Last Watcher/Capture Top-Down Map PNG", false, 20)]
        static void CaptureMenu() { CaptureTopDown(4096); }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Заповедник «Северные долины»", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Генерирует 3D-карту в текущей сцене: рельеф с двумя горными хребтами, побережье, реки, озёра, лес, " +
                                    "центральный узел (пожарная часть, спасатели, медпункт, охотничья изба, мотель, АЗС, магазин), " +
                                    "2 пожарные вышки, 6 лагерей с камерами CCTV и мосты.", MessageType.Info);

            int sIdx = System.Array.IndexOf(SizeValues, _size); if (sIdx < 0) sIdx = 2;
            _size = SizeValues[EditorGUILayout.Popup("Размер карты", sIdx, SizeLabels)];
            _height = EditorGUILayout.Slider("Макс. высота гор, м", _height, 250f, 1200f);
            _resIndex = EditorGUILayout.Popup("Разрешение высот", _resIndex, ResLabels);
            _seed = EditorGUILayout.IntField("Seed", _seed);

            EditorGUILayout.Space();
            _trees = EditorGUILayout.Toggle("Лес и валуны", _trees);
            using (new EditorGUI.DisabledScope(!_trees))
                _treeDensity = EditorGUILayout.Slider("Плотность леса", _treeDensity, 0.2f, 2.5f);
            _water = EditorGUILayout.Toggle("Вода (океан, озёра, реки)", _water);
            _props = EditorGUILayout.Toggle("Здания, вышки, лагеря, мосты", _props);
            _lighting = EditorGUILayout.Toggle("Свет «золотой час» + туман", _lighting);

            EditorGUILayout.Space();
            if (GUILayout.Button("Сгенерировать карту", GUILayout.Height(36))) Generate();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("2D-карта для UI / миникарты", EditorStyles.boldLabel);
            _captureRes = EditorGUILayout.IntPopup("Разрешение PNG", _captureRes, new[] { "2048", "4096", "8192" }, new[] { 2048, 4096, 8192 });
            if (GUILayout.Button("Снять вид сверху в PNG")) CaptureTopDown(_captureRes);

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Ассеты сохраняются в " + LWAssets.Root + ". Повторная генерация заменяет объект «" + RootName + "» в сцене.", MessageType.None);
        }

        void Generate()
        {
            var s = new LWSettings
            {
                size = _size,
                height = _height,
                heightmapResolution = ResValues[_resIndex],
                seed = _seed,
                treeDensity = _treeDensity,
                trees = _trees,
                props = _props,
                water = _water
            };
            Run(s, _lighting);
        }

        static void Progress(string title, float p)
        {
            EditorUtility.DisplayProgressBar("The Last Watcher — генерация карты", title, Mathf.Clamp01(p));
        }

        internal static LWTerrain Run(LWSettings s, bool lighting, bool gameplayScene = false)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Progress("Подготовка ассетов…", 0f);
                LWAssets.Begin();

                var old = GameObject.Find(RootName);
                if (old != null) Undo.DestroyObjectImmediate(old);

                var gen = new LWTerrain(s);

                gen.BuildBase(p => Progress("Рельеф: горы, побережье…", 0.02f + p * 0.18f));
                Progress("Озёра…", 0.21f); gen.CarveLakes();
                Progress("Вершины, центральный узел, лагеря…", 0.23f); gen.BuildPeaksAndFlats();
                var northPadHeight = gen.SampleN(gen.northTower);
                var southPadHeight = gen.SampleN(gen.southTower);
                Progress("Дороги…", 0.26f); gen.BuildRoads();
                Progress("Реки…", 0.30f); gen.BuildRivers();
                Progress("Тропы и мосты…", 0.33f); gen.BuildTrails();
                if (s.compactReserve)
                {
                    gen.Flatten(gen.northTower, 36f, 48f, northPadHeight);
                    gen.Flatten(gen.southTower, 36f, 48f, southPadHeight);
                }

                Progress("Текстуры земли…", 0.36f);
                var layers = new[]
                {
                    LWAssets.Layer("TL_Grass", LWAssets.NoiseTexture("T_Grass", new Color(0.30f, 0.42f, 0.16f), new Color(0.42f, 0.50f, 0.20f), new Color(0.55f, 0.52f, 0.25f), 0.04f, 6, 1), 6f, 0.05f),
                    LWAssets.Layer("TL_ForestFloor", LWAssets.NoiseTexture("T_ForestFloor", new Color(0.20f, 0.24f, 0.11f), new Color(0.33f, 0.26f, 0.15f), new Color(0.45f, 0.30f, 0.15f), 0.08f, 5, 2), 5f, 0.05f),
                    LWAssets.Layer("TL_Rock", LWAssets.NoiseTexture("T_Rock", new Color(0.36f, 0.35f, 0.34f), new Color(0.55f, 0.53f, 0.50f), new Color(0.25f, 0.24f, 0.23f), 0.05f, 4, 3, true), 14f, 0.15f),
                    LWAssets.Layer("TL_Snow", LWAssets.NoiseTexture("T_Snow", new Color(0.86f, 0.89f, 0.93f), new Color(0.97f, 0.98f, 1.00f), new Color(0.75f, 0.80f, 0.88f), 0.02f, 4, 4), 10f, 0.45f),
                    LWAssets.Layer("TL_Sand", LWAssets.NoiseTexture("T_Sand", new Color(0.66f, 0.58f, 0.42f), new Color(0.78f, 0.70f, 0.52f), new Color(0.50f, 0.44f, 0.33f), 0.06f, 6, 5), 6f, 0.1f),
                    LWAssets.Layer("TL_Dirt", LWAssets.NoiseTexture("T_Dirt", new Color(0.45f, 0.34f, 0.22f), new Color(0.58f, 0.46f, 0.31f), new Color(0.35f, 0.28f, 0.20f), 0.07f, 6, 6), 5f, 0.08f),
                    LWAssets.Layer("TL_Gravel", LWAssets.NoiseTexture("T_Gravel", new Color(0.48f, 0.46f, 0.42f), new Color(0.62f, 0.60f, 0.56f), new Color(0.30f, 0.29f, 0.27f), 0.25f, 10, 7), 4f, 0.12f),
                };

                Progress("Создание Terrain…", 0.40f);
                var td = gen.CreateTerrainData(LWAssets.TerrainDir + "/NorthernValleys_TerrainData.asset", layers,
                    p => Progress("Покраска террейна…", 0.40f + p * 0.2f));

                var root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Generate Last Watcher Map");
                var origin = new Vector3(-s.size * 0.5f, 0f, -s.size * 0.5f);

                var tgo = Terrain.CreateTerrainGameObject(td);
                tgo.name = "Terrain_NorthernValleys";
                tgo.transform.SetParent(root.transform, false);
                tgo.transform.position = origin;
                var terrain = tgo.GetComponent<Terrain>();
                terrain.heightmapPixelError = s.compactReserve ? 7f : 4f;
                terrain.basemapDistance = s.compactReserve ? 320f : 1200f;
                terrain.treeDistance = s.compactReserve ? 475f : 1600f;
                terrain.treeBillboardDistance = s.compactReserve ? 90f : 300f;
                terrain.treeCrossFadeLength = 30f;
                terrain.treeMaximumFullLODCount = s.compactReserve ? 65 : 200;
                terrain.drawInstanced = true;

                if (s.trees)
                {
                    Progress("Лес…", 0.62f);
                    var prefabs = LWAssets.TreePrefabs();
                    var protos = new TreePrototype[prefabs.Length];
                    for (int i = 0; i < prefabs.Length; i++) protos[i] = new TreePrototype { prefab = prefabs[i] };
                    td.treePrototypes = protos;
                    var trees = gen.ScatterTrees(p => Progress("Расстановка деревьев…", 0.64f + p * 0.16f));
                    td.SetTreeInstances(trees, true);
                    Debug.Log("[The Last Watcher] Деревьев и валунов: " + trees.Length);
                }

                if (s.water)
                {
                    Progress("Вода…", 0.82f);
                    gen.BuildWater(root.transform, origin);
                }

                if (s.props)
                {
                    Progress("Здания, вышки, лагеря…", 0.86f);
                    new LWProps(terrain, gen, s.seed).BuildAll(root.transform, !gameplayScene);
                }

                if (lighting)
                {
                    Progress("Освещение…", 0.95f);
                    SetupLighting();
                }
                if (!gameplayScene) SetupCamera(root.transform, gen, origin);

                EditorUtility.SetDirty(td);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                Selection.activeGameObject = root;
                FrameHub(gen, origin);
                Debug.Log(string.Format("[The Last Watcher] Карта сгенерирована за {0:0.0} с. Мостов: {1}.", sw.Elapsed.TotalSeconds, gen.crossings.Count));
                return gen;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode || gameplayScene) throw;
                EditorUtility.DisplayDialog("The Last Watcher", "Ошибка генерации:\n" + e.Message + "\n\nПодробности в Console.", "OK");
                return null;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>();
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        static void SetupLighting()
        {
            Light sun = null;
            foreach (var l in FindAll<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                var g = new GameObject("Sun");
                Undo.RegisterCreatedObjectUndo(g, "Sun");
                sun = g.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(17f, 72f, 0f);
            sun.color = new Color(1f, 0.76f, 0.52f);
            if (LWAssets.CurrentPipeline != LWAssets.Pipeline.HDRP) sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.62f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.47f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00045f;
            RenderSettings.fogColor = new Color(0.86f, 0.70f, 0.52f);
        }

        static void SetupCamera(Transform root, LWTerrain gen, Vector3 origin)
        {
            if (Camera.main != null) return;
            var g = new GameObject("PreviewCamera");
            g.tag = "MainCamera";
            g.transform.SetParent(root, false);
            var cam = g.AddComponent<Camera>();
            cam.farClipPlane = 6000f;
            g.AddComponent<AudioListener>();
            g.AddComponent<FlyCamera>();
            Vector3 hub = origin + new Vector3(LWLayout.Hub.x * gen.S, gen.SampleN(LWLayout.Hub) * gen.H, LWLayout.Hub.y * gen.S);
            g.transform.position = hub + new Vector3(-60f, 90f, -330f);
            g.transform.LookAt(hub + new Vector3(0f, 0f, 20f));
        }

        static void FrameHub(LWTerrain gen, Vector3 origin)
        {
            var sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            Vector3 hub = origin + new Vector3(LWLayout.Hub.x * gen.S, gen.SampleN(LWLayout.Hub) * gen.H, LWLayout.Hub.y * gen.S);
            sv.LookAt(hub, Quaternion.Euler(35f, 20f, 0f), 450f);
            if (sv.cameraSettings != null) sv.cameraSettings.farClip = 10000f;
            sv.Repaint();
        }

        // ================================================================== top-down capture

        public static void CaptureTopDown(int res)
        {
            var rootGo = GameObject.Find(RootName);
            Terrain t = rootGo != null ? rootGo.GetComponentInChildren<Terrain>() : Terrain.activeTerrain;
            if (t == null) { EditorUtility.DisplayDialog("The Last Watcher", "Сначала сгенерируйте карту.", "OK"); return; }

            Vector3 size = t.terrainData.size;
            Vector3 pos = t.transform.position;
            var go = new GameObject("__MapCaptureCam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size.z * 0.5f;
            cam.aspect = size.x / size.z;
            cam.transform.position = pos + new Vector3(size.x * 0.5f, size.y + 600f, size.z * 0.5f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = size.y + 1500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.22f, 0.33f);

            var rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;

            float oldTreeDist = t.treeDistance, oldPixErr = t.heightmapPixelError, oldBase = t.basemapDistance, oldBias = QualitySettings.lodBias;
            bool oldFog = RenderSettings.fog;
            try
            {
                t.treeDistance = 100000f;
                t.heightmapPixelError = 1f;
                t.basemapDistance = 100000f;
                QualitySettings.lodBias = 40f;
                RenderSettings.fog = false;
                cam.Render();

                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(res, res, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;

                LWAssets.EnsureFolder(LWAssets.Root);
                string path = LWAssets.Root + "/TopDownMap_" + res + ".png";
                File.WriteAllBytes(LWAssets.FullPath(path), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.maxTextureSize = Mathf.Max(2048, res);
                    ti.SaveAndReimport();
                }
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                Debug.Log("[The Last Watcher] Вид сверху сохранён: " + path);
            }
            finally
            {
                t.treeDistance = oldTreeDist;
                t.heightmapPixelError = oldPixErr;
                t.basemapDistance = oldBase;
                QualitySettings.lodBias = oldBias;
                RenderSettings.fog = oldFog;
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(go);
            }
        }
    }
}
