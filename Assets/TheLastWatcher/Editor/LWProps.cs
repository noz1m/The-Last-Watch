using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    internal struct HubSite
    {
        public string id;
        public Vector2 posM;   // метры от центра узла (x восток, y север)
        public float rotY;
        public float clearR;   // радиус гравийной площадки
        public HubSite(string id, float x, float y, float rot, float r) { this.id = id; posM = new Vector2(x, y); rotY = rot; clearR = r; }
    }

    /// <summary>Расстановка зданий центрального узла (метры от центра узла).</summary>
    internal static class LWHub
    {
        public static readonly HubSite[] Sites =
        {
            new HubSite("FireStation", 0f, 95f, 0f, 40f),
            new HubSite("RescueStation", -100f, 72f, 0f, 26f),
            new HubSite("Helipad", -100f, 25f, 0f, 17f),
            new HubSite("RangerBase", 8f, 22f, 0f, 30f),
            new HubSite("RadioMast", 38f, 138f, 0f, 6f),
            new HubSite("Clinic", 100f, 72f, 0f, 22f),
            new HubSite("HunterLodge", 175f, 45f, -15f, 18f),
            new HubSite("Motel", -125f, -35f, 0f, 38f),
            new HubSite("MotelParking", -125f, -72f, 0f, 22f),
            new HubSite("Store", 12f, -55f, 0f, 28f),
            new HubSite("StoreParking", 12f, -88f, 0f, 20f),
            new HubSite("GasStation", 125f, -45f, 0f, 28f),
        };

        public static Vector2 ToN(Vector2 m, float terrainSize) { return LWLayout.Hub + m / terrainSize; }
    }

    /// <summary>Строит все объекты: здания узла, вышки, лагеря, CCTV, мосты, пирс.</summary>
    internal partial class LWProps
    {
        readonly Terrain _t;
        readonly LWTerrain _g;
        readonly float S, H;
        readonly Vector3 _origin;
        readonly System.Random _rnd;

        Mesh _prism, _pyramid, _cone;

        // материалы
        Material mRedBrick, mRoofDark, mGarage, mWinWarm, mWhite, mConcrete, mAsphalt, mLog, mLogDark, mRoofGreen,
                 mRoofBrown, mWood, mWoodLight, mGray, mOrange, mRed, mGlass, mBlack, mChrome, mStone, mEmRed, mEmBlue,
                 mEmOrange, mEmWhite, mFire, mGreenFlag, mLineWhite, mCamBody;

        public LWProps(Terrain terrain, LWTerrain gen, int seed)
        {
            _t = terrain;
            _g = gen;
            S = gen.S; H = gen.H;
            _origin = terrain.transform.position;
            _rnd = new System.Random(seed + 17);
            _prism = LWAssets.Prism();
            _pyramid = LWAssets.Pyramid();
            _cone = LWAssets.Cone("LW_Cone", 12);

            mRedBrick = LWAssets.Mat("Bld_RedBrick", new Color(0.62f, 0.13f, 0.10f));
            mRoofDark = LWAssets.Mat("Bld_RoofDark", new Color(0.17f, 0.17f, 0.19f));
            mGarage = LWAssets.Mat("Bld_GarageDoor", new Color(0.32f, 0.32f, 0.34f), 0.4f, 0.4f);
            mWinWarm = LWAssets.Emissive("Window_Warm", new Color(1f, 0.76f, 0.42f), 1.8f);
            mWhite = LWAssets.Mat("Bld_White", new Color(0.90f, 0.90f, 0.87f));
            mConcrete = LWAssets.Mat("Ground_Concrete", new Color(0.55f, 0.55f, 0.52f));
            mAsphalt = LWAssets.Mat("Ground_Asphalt", new Color(0.17f, 0.17f, 0.18f), 0.25f);
            mLog = LWAssets.Mat("Bld_Log", new Color(0.50f, 0.32f, 0.17f));
            mLogDark = LWAssets.Mat("Bld_LogDark", new Color(0.33f, 0.20f, 0.11f));
            mRoofGreen = LWAssets.Mat("Bld_RoofGreen", new Color(0.18f, 0.32f, 0.20f));
            mRoofBrown = LWAssets.Mat("Bld_RoofBrown", new Color(0.28f, 0.17f, 0.12f));
            mWood = LWAssets.Mat("Wood", new Color(0.42f, 0.28f, 0.16f));
            mWoodLight = LWAssets.Mat("Wood_Light", new Color(0.62f, 0.45f, 0.28f));
            mGray = LWAssets.Mat("Bld_Gray", new Color(0.55f, 0.57f, 0.60f));
            mOrange = LWAssets.Mat("Paint_Orange", new Color(0.95f, 0.45f, 0.08f));
            mRed = LWAssets.Mat("Paint_Red", new Color(0.75f, 0.06f, 0.05f), 0.5f);
            mGlass = LWAssets.Mat("Glass_Dark", new Color(0.10f, 0.13f, 0.16f), 0.9f);
            mBlack = LWAssets.Mat("Rubber_Black", new Color(0.05f, 0.05f, 0.05f), 0.2f);
            mChrome = LWAssets.Mat("Metal_Chrome", new Color(0.75f, 0.75f, 0.78f), 0.8f, 0.9f);
            mStone = LWAssets.Mat("Stone", new Color(0.45f, 0.44f, 0.42f));
            mEmRed = LWAssets.Emissive("Light_Red", new Color(1f, 0.08f, 0.05f), 4f);
            mEmBlue = LWAssets.Emissive("Light_Blue", new Color(0.1f, 0.35f, 1f), 3f);
            mEmOrange = LWAssets.Emissive("Sign_Orange", new Color(1f, 0.55f, 0.15f), 2.2f);
            mEmWhite = LWAssets.Emissive("Light_White", new Color(1f, 0.95f, 0.85f), 2.5f);
            mFire = LWAssets.Emissive("Fire", new Color(1f, 0.45f, 0.08f), 6f);
            mGreenFlag = LWAssets.Mat("Flag_Green", new Color(0.12f, 0.45f, 0.20f));
            mLineWhite = LWAssets.Mat("Paint_White", new Color(0.95f, 0.95f, 0.95f));
            mCamBody = LWAssets.Mat("CCTV_Body", new Color(0.85f, 0.86f, 0.88f), 0.5f);
        }

        // ================================================================== public entry points

        public void BuildAll(Transform parent, bool generateTowers = true)
        {
            var hub = new GameObject("CentralHub").transform;
            hub.SetParent(parent, false);
            BuildHub(hub);

            if (generateTowers)
            {
                var towers = new GameObject("LookoutTowers").transform;
                towers.SetParent(parent, false);
                BuildTower(towers, _g.northTower, "Tower_North", "Вышка «Север» (Территория A)", "North Tower (Territory A)", "A");
                BuildTower(towers, _g.southTower, "Tower_South", "Вышка «Юг» (Территория B)", "South Tower (Territory B)", "B");
                MarkStatic(towers.gameObject);
            }

            var camps = new GameObject("Campsites").transform;
            camps.SetParent(parent, false);
            foreach (var c in LWLayout.Camps) BuildCamp(camps, c);

            var bridges = new GameObject("Bridges").transform;
            bridges.SetParent(parent, false);
            int bi = 0;
            foreach (var cr in _g.crossings) BuildBridge(bridges, cr, bi++);
            BuildPier(bridges);

            MarkStatic(hub.gameObject);
            MarkStatic(camps.gameObject);
            MarkStatic(bridges.gameObject);
        }

        static void MarkStatic(GameObject root)
        {
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr.GetComponent<Light>() != null || tr.GetComponent<Camera>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        // ================================================================== helpers

        public float GroundY(Vector3 world)
        {
            return _t.SampleHeight(world) + _t.transform.position.y;
        }

        Vector3 WorldN(Vector2 n)
        {
            var w = _origin + new Vector3(n.x * S, 0f, n.y * S);
            w.y = GroundY(w);
            return w;
        }

        Transform Node(Transform parent, string name, Vector3 localPos, float rotY = 0f)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return g.transform;
        }

        /// <summary>Узел на поверхности земли в мировой точке.</summary>
        Transform NodeAtWorld(Transform parent, string name, Vector3 worldXZ, float rotY)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, true);
            worldXZ.y = GroundY(worldXZ);
            g.transform.position = worldXZ;
            g.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            return g.transform;
        }

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3 euler, bool collider)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        static GameObject Box(Transform p, string n, Vector3 center, Vector3 size, Material m, bool col = true)
        {
            return Prim(PrimitiveType.Cube, p, n, center, size, m, Vector3.zero, col);
        }

        static GameObject BoxR(Transform p, string n, Vector3 center, Vector3 size, Material m, Vector3 euler, bool col = true)
        {
            return Prim(PrimitiveType.Cube, p, n, center, size, m, euler, col);
        }

        /// <summary>Вертикальный цилиндр, стоящий основанием в точке baseCenter.</summary>
        static GameObject Cyl(Transform p, string n, Vector3 baseCenter, float r, float h, Material m, bool col = true)
        {
            return Prim(PrimitiveType.Cylinder, p, n, baseCenter + Vector3.up * h * 0.5f, new Vector3(r * 2f, h * 0.5f, r * 2f), m, Vector3.zero, col);
        }

        /// <summary>Цилиндр по центру с поворотом (колёса, брёвна).</summary>
        static GameObject CylC(Transform p, string n, Vector3 center, float r, float len, Material m, Vector3 euler, bool col = false)
        {
            return Prim(PrimitiveType.Cylinder, p, n, center, new Vector3(r * 2f, len * 0.5f, r * 2f), m, euler, col);
        }

        static GameObject Sphere(Transform p, string n, Vector3 c, Vector3 size, Material m, bool col = false)
        {
            return Prim(PrimitiveType.Sphere, p, n, c, size, m, Vector3.zero, col);
        }

        /// <summary>Балка между двумя локальными точками.</summary>
        static GameObject Beam(Transform p, string n, Vector3 a, Vector3 b, float thick, Material m, bool col = false)
        {
            var g = Prim(PrimitiveType.Cube, p, n, (a + b) * 0.5f, new Vector3(thick, (b - a).magnitude, thick), m, Vector3.zero, col);
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            return g;
        }

        /// <summary>Плоская доска/пролёт между точками (ширина горизонтальна).</summary>
        static GameObject Plank(Transform p, string n, Vector3 a, Vector3 b, float width, float thick, Material m, bool col = true)
        {
            var g = Prim(PrimitiveType.Cube, p, n, (a + b) * 0.5f, new Vector3(width, thick, (b - a).magnitude), m, Vector3.zero, col);
            g.transform.localRotation = Quaternion.LookRotation(b - a, Vector3.up);
            return g;
        }

        GameObject MeshObj(Transform p, string n, Mesh mesh, Vector3 lp, Vector3 scale, Material m, Vector3 euler)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            g.transform.localPosition = lp;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static Light PointLight(Transform p, string n, Vector3 lp, Color c, float range, float intensity)
        {
            var g = new GameObject(n);
            g.transform.SetParent(p, false);
            g.transform.localPosition = lp;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        static void POI(GameObject g, MapPOIType type, string ru, string en, string territory)
        {
            var p = g.AddComponent<MapPOI>();
            p.type = type; p.nameRu = ru; p.nameEn = en; p.territory = territory;
        }

        Color RandomCarColor()
        {
            Color[] cols =
            {
                new Color(0.75f, 0.1f, 0.08f), new Color(0.12f, 0.25f, 0.55f), new Color(0.9f, 0.9f, 0.88f), new Color(0.1f, 0.1f, 0.1f),
                new Color(0.55f, 0.57f, 0.6f), new Color(0.2f, 0.4f, 0.22f), new Color(0.8f, 0.6f, 0.15f)
            };
            return cols[_rnd.Next(cols.Length)];
        }

        // ================================================================== generic house

        /// <summary>Здание: фундамент, стены, крыша (двускатная если roofH>0), окна по этажам, дверь. Фасад смотрит на -Z.</summary>
        Transform House(Transform parent, string name, Vector3 lp, float rotY, float w, float h, float d,
                        Material wall, Material roof, float roofH, int floors, bool groundFrontWindows, Material winMat = null)
        {
            var b = Node(parent, name, lp, rotY);
            if (winMat == null) winMat = mWinWarm;
            Box(b, "Foundation", new Vector3(0, -0.9f, 0), new Vector3(w + 0.5f, 2f, d + 0.5f), mConcrete);
            Box(b, "Walls", new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), wall);
            if (roofH > 0f) MeshObj(b, "Roof", _prism, new Vector3(0, h, 0), new Vector3(w + 1.2f, roofH, d + 1.6f), roof, Vector3.zero);
            else Box(b, "Roof", new Vector3(0, h + 0.25f, 0), new Vector3(w + 0.4f, 0.5f, d + 0.4f), roof);

            float fh = h / floors;
            for (int f = 0; f < floors; f++)
            {
                float y = f * fh + fh * 0.55f;
                for (float x = -w * 0.5f + 2.5f; x <= w * 0.5f - 2.4f; x += 4f)
                {
                    bool front = !(f == 0 && (!groundFrontWindows || Mathf.Abs(x) < 2f));
                    if (front) Box(b, "Win", new Vector3(x, y, -d * 0.5f - 0.06f), new Vector3(1.4f, Mathf.Min(1.4f, fh * 0.45f), 0.12f), winMat, false);
                    Box(b, "Win", new Vector3(x, y, d * 0.5f + 0.06f), new Vector3(1.4f, Mathf.Min(1.4f, fh * 0.45f), 0.12f), winMat, false);
                }
                for (float z = -d * 0.5f + 3f; z <= d * 0.5f - 3f; z += 5f)
                {
                    Box(b, "Win", new Vector3(-w * 0.5f - 0.06f, y, z), new Vector3(0.12f, Mathf.Min(1.4f, fh * 0.45f), 1.4f), winMat, false);
                    Box(b, "Win", new Vector3(w * 0.5f + 0.06f, y, z), new Vector3(0.12f, Mathf.Min(1.4f, fh * 0.45f), 1.4f), winMat, false);
                }
            }
            if (groundFrontWindows)
                Box(b, "Door", new Vector3(0, 1.2f, -d * 0.5f - 0.07f), new Vector3(1.6f, 2.4f, 0.14f), mWood, false);
            return b;
        }

        // ================================================================== vehicles

        void Car(Transform p, string n, Vector3 lp, float rotY, Color color, float scale = 1f)
        {
            var c = Node(p, n, lp, rotY);
            c.localScale = Vector3.one * scale;
            var body = LWAssets.Mat("Car_" + ColorUtility.ToHtmlStringRGB(color), color, 0.6f, 0.2f);
            Box(c, "Body", new Vector3(0, 0.7f, 0), new Vector3(1.8f, 0.75f, 4.4f), body);
            Box(c, "Cabin", new Vector3(0, 1.38f, -0.2f), new Vector3(1.6f, 0.62f, 2.3f), mGlass, false);
            Box(c, "RoofTop", new Vector3(0, 1.72f, -0.25f), new Vector3(1.62f, 0.08f, 2.0f), body, false);
            Box(c, "Headlights", new Vector3(0, 0.75f, 2.21f), new Vector3(1.5f, 0.15f, 0.04f), mEmWhite, false);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.85f, z = (i < 2 ? 1.4f : -1.4f);
                CylC(c, "Wheel", new Vector3(x, 0.36f, z), 0.36f, 0.3f, mBlack, new Vector3(0, 0, 90));
            }
        }

        void FireTruck(Transform p, string n, Vector3 lp, float rotY)
        {
            var c = Node(p, n, lp, rotY);
            Box(c, "Body", new Vector3(0, 1.9f, -0.8f), new Vector3(2.5f, 2.4f, 6.0f), mRed);
            Box(c, "Cab", new Vector3(0, 1.75f, 3.1f), new Vector3(2.5f, 2.2f, 2.0f), mRed);
            Box(c, "Windshield", new Vector3(0, 2.35f, 4.11f), new Vector3(2.2f, 0.9f, 0.05f), mGlass, false);
            Box(c, "Stripe", new Vector3(0, 1.3f, 0.2f), new Vector3(2.52f, 0.22f, 8.0f), mLineWhite, false);
            Box(c, "Ladder", new Vector3(0, 3.25f, -0.6f), new Vector3(0.7f, 0.25f, 6.4f), mChrome, false);
            Box(c, "LightBarR", new Vector3(-0.45f, 2.95f, 3.1f), new Vector3(0.8f, 0.2f, 0.35f), mEmRed, false);
            Box(c, "LightBarB", new Vector3(0.45f, 2.95f, 3.1f), new Vector3(0.8f, 0.2f, 0.35f), mEmBlue, false);
            float[] zs = { 3.0f, -1.6f, -3.0f };
            foreach (float z in zs)
            {
                CylC(c, "Wheel", new Vector3(-1.2f, 0.55f, z), 0.55f, 0.45f, mBlack, new Vector3(0, 0, 90));
                CylC(c, "Wheel", new Vector3(1.2f, 0.55f, z), 0.55f, 0.45f, mBlack, new Vector3(0, 0, 90));
            }
        }

        void Van(Transform p, string n, Vector3 lp, float rotY, Material body, Material stripe)
        {
            var c = Node(p, n, lp, rotY);
            Box(c, "Body", new Vector3(0, 1.5f, -0.3f), new Vector3(2.1f, 2.3f, 4.8f), body);
            Box(c, "Hood", new Vector3(0, 0.95f, 2.5f), new Vector3(2.0f, 1.1f, 1.0f), body);
            Box(c, "Windshield", new Vector3(0, 1.95f, 2.12f), new Vector3(1.9f, 0.8f, 0.05f), mGlass, false);
            Box(c, "Stripe", new Vector3(0, 1.3f, -0.3f), new Vector3(2.12f, 0.3f, 4.82f), stripe, false);
            Box(c, "LightBar", new Vector3(0, 2.72f, 1.8f), new Vector3(1.4f, 0.18f, 0.3f), mEmRed, false);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.95f, z = (i < 2 ? 2.0f : -1.9f);
                CylC(c, "Wheel", new Vector3(x, 0.42f, z), 0.42f, 0.32f, mBlack, new Vector3(0, 0, 90));
            }
        }

        void Helicopter(Transform p, Vector3 lp, float rotY)
        {
            var c = Node(p, "Helicopter", lp, rotY);
            Sphere(c, "Body", new Vector3(0, 1.7f, 0), new Vector3(2.2f, 2.0f, 4.6f), mRed, true);
            Sphere(c, "Glass", new Vector3(0, 1.9f, 1.4f), new Vector3(1.8f, 1.4f, 2.0f), mGlass);
            Box(c, "TailBoom", new Vector3(0, 2.0f, -4.4f), new Vector3(0.4f, 0.4f, 5.0f), mRed);
            Box(c, "TailFin", new Vector3(0, 2.6f, -6.7f), new Vector3(0.1f, 1.4f, 0.8f), mRed);
            Box(c, "TailRotor", new Vector3(0.15f, 2.6f, -6.8f), new Vector3(0.05f, 1.6f, 0.15f), mBlack, false);
            Box(c, "SkidL", new Vector3(-1.1f, 0.12f, 0.2f), new Vector3(0.12f, 0.12f, 4.2f), mBlack);
            Box(c, "SkidR", new Vector3(1.1f, 0.12f, 0.2f), new Vector3(0.12f, 0.12f, 4.2f), mBlack);
            Beam(c, "StrutA", new Vector3(-1.1f, 0.1f, 1.0f), new Vector3(-0.6f, 1.0f, 0.9f), 0.1f, mBlack);
            Beam(c, "StrutB", new Vector3(1.1f, 0.1f, 1.0f), new Vector3(0.6f, 1.0f, 0.9f), 0.1f, mBlack);
            Beam(c, "StrutC", new Vector3(-1.1f, 0.1f, -0.8f), new Vector3(-0.6f, 1.0f, -0.8f), 0.1f, mBlack);
            Beam(c, "StrutD", new Vector3(1.1f, 0.1f, -0.8f), new Vector3(0.6f, 1.0f, -0.8f), 0.1f, mBlack);
            Cyl(c, "Mast", new Vector3(0, 2.6f, 0), 0.15f, 0.5f, mBlack, false);
            BoxR(c, "Rotor1", new Vector3(0, 3.15f, 0), new Vector3(11f, 0.06f, 0.35f), mBlack, new Vector3(0, 20, 0), false);
            BoxR(c, "Rotor2", new Vector3(0, 3.15f, 0), new Vector3(11f, 0.06f, 0.35f), mBlack, new Vector3(0, 110, 0), false);
        }

        // ================================================================== hub

        void BuildHub(Transform hub)
        {
            Vector3 hubW = WorldN(LWLayout.Hub);
            POI(hub.gameObject, MapPOIType.RangerBase, "Центральный узел", "Central Hub", "0");
            hub.position = hubW;

            foreach (var site in LWHub.Sites)
            {
                Vector3 w = _origin + new Vector3((LWLayout.Hub.x * S) + site.posM.x, 0, (LWLayout.Hub.y * S) + site.posM.y);
                var root = NodeAtWorld(hub, site.id, w, site.rotY);
                switch (site.id)
                {
                    case "FireStation": FireStation(root); break;
                    case "RescueStation": RescueStation(root); break;
                    case "Helipad": Helipad(root); break;
                    case "RangerBase": RangerBase(root); break;
                    case "RadioMast": RadioMast(root); break;
                    case "Clinic": Clinic(root); break;
                    case "HunterLodge": HunterLodge(root); break;
                    case "Motel": Motel(root); break;
                    case "MotelParking": Parking(root, 50f, 18f, 5); break;
                    case "Store": Store(root); break;
                    case "StoreParking": Parking(root, 40f, 16f, 4); break;
                    case "GasStation": GasStation(root); break;
                }
            }

            // фонари вдоль главной улицы
            var lamps = Node(hub, "StreetLamps", Vector3.zero);
            for (float x = -240f; x <= 240f; x += 40f)
            {
                Vector3 w = _origin + new Vector3(LWLayout.Hub.x * S + x, 0, LWLayout.Hub.y * S + LWLayout.HubRoadOffsetM + 9f);
                var l = NodeAtWorld(lamps, "Lamp", w, 0f);
                Cyl(l, "Pole", Vector3.zero, 0.12f, 7f, mRoofDark);
                Box(l, "Arm", new Vector3(0, 7f, -0.8f), new Vector3(0.12f, 0.12f, 1.8f), mRoofDark, false);
                Box(l, "Head", new Vector3(0, 6.85f, -1.6f), new Vector3(0.5f, 0.2f, 0.8f), mEmWhite, false);
            }

            // камеры наблюдения в узле
            CCTV(hub, _origin + new Vector3(LWLayout.Hub.x * S + 108f, 0, LWLayout.Hub.y * S - 62f), hubW + new Vector3(15f, 0, 15f), "Камера: АЗС", "CCTV: Gas Station");
            CCTV(hub, _origin + new Vector3(LWLayout.Hub.x * S - 160f, 0, LWLayout.Hub.y * S - 96f), hubW + new Vector3(-100f, 0, -110f), "Камера: въезд (запад)", "CCTV: West Entrance");

            // точка появления игрока
            var spawn = NodeAtWorld(hub, "PlayerSpawn", _origin + new Vector3(LWLayout.Hub.x * S + 8f, 0, LWLayout.Hub.y * S - 8f), 0f);
            spawn.position += Vector3.up * 1f;
            POI(spawn.gameObject, MapPOIType.PlayerSpawn, "Старт игрока", "Player Spawn", "0");
        }

        void FireStation(Transform r)
        {
            POI(r.gameObject, MapPOIType.FireStation, "Пожарная часть", "Fire Station", "0");
            House(r, "Hall", Vector3.zero, 0, 54f, 10f, 22f, mRedBrick, mRoofDark, 0f, 2, false);
            for (int i = -1; i <= 1; i++)
                Box(r, "GarageDoor", new Vector3(i * 15f, 2.8f, -11.08f), new Vector3(7f, 5.6f, 0.2f), mGarage, false);
            Box(r, "SignBand", new Vector3(0, 8.6f, -11.15f), new Vector3(20f, 1.3f, 0.15f), mLineWhite, false);
            Box(r, "Apron", new Vector3(0, 0.06f, -19f), new Vector3(58f, 0.12f, 16f), mConcrete);
            Box(r, "HoseTower", new Vector3(31f, 9f, 5f), new Vector3(6f, 18f, 6f), mRedBrick);
            MeshObj(r, "HoseTowerRoof", _pyramid, new Vector3(31f, 18f, 5f), new Vector3(7f, 3f, 7f), mRoofDark, Vector3.zero);
            for (int i = -1; i <= 1; i++) FireTruck(r, "FireTruck", new Vector3(i * 15f, 0.1f, -19f), 180f);
        }

        void RescueStation(Transform r)
        {
            POI(r.gameObject, MapPOIType.RescueStation, "Спасательный отряд", "Rescue Squad", "0");
            House(r, "Building", Vector3.zero, 0, 34f, 8f, 20f, mGray, mRoofDark, 0f, 2, false);
            Box(r, "Stripe", new Vector3(0, 6.2f, 0), new Vector3(34.15f, 0.9f, 20.15f), mOrange, false);
            Box(r, "GarageDoor", new Vector3(-8f, 2.4f, -10.08f), new Vector3(6f, 4.8f, 0.2f), mGarage, false);
            Box(r, "GarageDoor", new Vector3(8f, 2.4f, -10.08f), new Vector3(6f, 4.8f, 0.2f), mGarage, false);
            Box(r, "Apron", new Vector3(0, 0.06f, -16f), new Vector3(36f, 0.12f, 12f), mConcrete);
            Van(r, "RescueVan", new Vector3(-8f, 0.1f, -16f), 180f, mOrange, mLineWhite);
            Van(r, "RescueVan", new Vector3(8f, 0.1f, -16f), 180f, mWhite, mOrange);
        }

        void Helipad(Transform r)
        {
            POI(r.gameObject, MapPOIType.Helipad, "Вертолётная площадка", "Helipad", "0");
            Cyl(r, "Pad", new Vector3(0, -0.3f, 0), 14f, 0.5f, mAsphalt);
            Cyl(r, "Ring", new Vector3(0, 0.2f, 0), 12f, 0.02f, mLineWhite, false);
            Cyl(r, "RingInner", new Vector3(0, 0.21f, 0), 11.3f, 0.02f, mAsphalt, false);
            Box(r, "H1", new Vector3(-2.2f, 0.24f, 0), new Vector3(1f, 0.02f, 7f), mLineWhite, false);
            Box(r, "H2", new Vector3(2.2f, 0.24f, 0), new Vector3(1f, 0.02f, 7f), mLineWhite, false);
            Box(r, "H3", new Vector3(0, 0.24f, 0), new Vector3(4.4f, 0.02f, 1f), mLineWhite, false);
            Helicopter(r, new Vector3(0, 0.2f, 0), 35f);
        }

        void RangerBase(Transform r)
        {
            POI(r.gameObject, MapPOIType.RangerBase, "База рейнджеров (Центральный узел)", "Ranger Base", "0");
            House(r, "Lodge", Vector3.zero, 0, 40f, 9f, 24f, mLog, mRoofGreen, 5f, 2, true);
            Box(r, "Porch", new Vector3(0, 0.3f, -14f), new Vector3(14f, 0.6f, 4f), mWood);
            Box(r, "PorchRoof", new Vector3(0, 4.2f, -14.2f), new Vector3(14f, 0.3f, 4.4f), mRoofGreen, false);
            for (int i = -1; i <= 1; i += 2) Cyl(r, "PorchPost", new Vector3(i * 6.5f, 0.6f, -15.8f), 0.18f, 3.6f, mLogDark);
            Cyl(r, "FlagPole", new Vector3(-24f, 0, -16f), 0.12f, 13f, mChrome);
            Box(r, "Flag", new Vector3(-22.75f, 12.1f, -16f), new Vector3(2.4f, 1.4f, 0.05f), mGreenFlag, false);
            Cyl(r, "DishMount", new Vector3(12f, 13.5f, 6f), 0.15f, 1.5f, mChrome, false);
            var dish = Sphere(r, "SatDish", new Vector3(12f, 15.2f, 6f), new Vector3(2.4f, 0.5f, 2.4f), mWhite);
            dish.transform.localRotation = Quaternion.Euler(35f, 200f, 0f);
            Cyl(r, "SignPostL", new Vector3(-2.2f, 0, -24f), 0.12f, 2.6f, mLogDark);
            Cyl(r, "SignPostR", new Vector3(2.2f, 0, -24f), 0.12f, 2.6f, mLogDark);
            Box(r, "SignBoard", new Vector3(0, 2.2f, -24f), new Vector3(5f, 1.4f, 0.2f), mWood);
        }

        void RadioMast(Transform r)
        {
            for (int i = 0; i < 8; i++)
                Box(r, "Seg" + i, new Vector3(0, i * 6f + 3f, 0), new Vector3(1.1f, 6f, 1.1f), i % 2 == 0 ? mRed : mLineWhite);
            Sphere(r, "Beacon", new Vector3(0, 48.5f, 0), Vector3.one * 0.8f, mEmRed);
            var l = PointLight(r, "BeaconLight", new Vector3(0, 49f, 0), new Color(1f, 0.1f, 0.05f), 40f, 3f);
            var f = l.gameObject.AddComponent<LightFlicker>();
            f.beacon = true; f.baseIntensity = 3f; f.speed = 2.5f;
        }

        void Clinic(Transform r)
        {
            POI(r.gameObject, MapPOIType.Clinic, "Медпункт", "Medical Clinic", "0");
            House(r, "Building", Vector3.zero, 0, 30f, 7f, 20f, mWhite, mGray, 0f, 2, true);
            Box(r, "RoofCrossA", new Vector3(0, 7.6f, 0), new Vector3(9f, 0.25f, 2.6f), mRed, false);
            Box(r, "RoofCrossB", new Vector3(0, 7.6f, 0), new Vector3(2.6f, 0.25f, 9f), mRed, false);
            Box(r, "FacadeCrossA", new Vector3(8f, 5.2f, -10.12f), new Vector3(2.6f, 0.8f, 0.1f), mEmRed, false);
            Box(r, "FacadeCrossB", new Vector3(8f, 5.2f, -10.12f), new Vector3(0.8f, 2.6f, 0.1f), mEmRed, false);
            Box(r, "Canopy", new Vector3(0, 3.4f, -12f), new Vector3(6f, 0.3f, 4f), mWhite, false);
            Cyl(r, "CanopyPost", new Vector3(-2.7f, 0, -13.7f), 0.12f, 3.3f, mChrome);
            Cyl(r, "CanopyPost", new Vector3(2.7f, 0, -13.7f), 0.12f, 3.3f, mChrome);
            Van(r, "Ambulance", new Vector3(-9f, 0.1f, -15f), 160f, mWhite, mRed);
        }

        void HunterLodge(Transform r)
        {
            POI(r.gameObject, MapPOIType.HunterLodge, "Охотничья изба", "Hunter's Lodge", "0");
            House(r, "Lodge", Vector3.zero, 0, 22f, 6f, 16f, mLogDark, mRoofBrown, 4.5f, 1, true);
            Box(r, "Chimney", new Vector3(7f, 5f, 3f), new Vector3(1.6f, 10f, 1.6f), mStone);
            Box(r, "Porch", new Vector3(0, 0.25f, -10f), new Vector3(22f, 0.5f, 4f), mWood);
            for (int i = -2; i <= 2; i++) Cyl(r, "PorchPost", new Vector3(i * 5f, 0.5f, -11.8f), 0.16f, 3.2f, mLog);
            Box(r, "PorchRoof", new Vector3(0, 3.8f, -10.2f), new Vector3(22.5f, 0.3f, 4.6f), mRoofBrown, false);
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < 5 - row; k++)
                    CylC(r, "Firewood", new Vector3(13.5f, 0.25f + row * 0.42f, -4f + k * 0.45f + row * 0.22f), 0.2f, 1.6f, mLog, new Vector3(0, 0, 90), false);
            Car(r, "Pickup", new Vector3(-15f, 0.1f, -8f), 200f, new Color(0.25f, 0.32f, 0.22f), 1.15f);
        }

        void Motel(Transform r)
        {
            POI(r.gameObject, MapPOIType.Motel, "Отель «Север»", "Motel \"Sever\"", "0");
            House(r, "Building", Vector3.zero, 0, 64f, 7f, 16f, mWoodLight, mRoofBrown, 4f, 2, true);
            Box(r, "Walkway", new Vector3(0, 3.45f, -9.1f), new Vector3(64f, 0.3f, 2.2f), mWood);
            Box(r, "Rail", new Vector3(0, 4.5f, -10.15f), new Vector3(64f, 0.1f, 0.1f), mWood, false);
            for (float x = -32f; x <= 32f; x += 8f) Cyl(r, "Post", new Vector3(x, 0, -10.1f), 0.12f, 4.6f, mWood);
            for (float x = -28f; x <= 28f; x += 8f)
            {
                Box(r, "RoomDoor", new Vector3(x + 1.6f, 1.1f, -8.07f), new Vector3(1.1f, 2.2f, 0.12f), mWood, false);
                Box(r, "RoomDoor2", new Vector3(x + 1.6f, 4.6f, -8.07f), new Vector3(1.1f, 2.2f, 0.12f), mWood, false);
            }
            Cyl(r, "SignPole", new Vector3(-36f, 0, -16f), 0.2f, 7f, mRoofDark);
            Box(r, "Sign", new Vector3(-36f, 7.8f, -16f), new Vector3(6f, 1.8f, 0.3f), mEmOrange, false);
        }

        void Parking(Transform r, float w, float d, int cars)
        {
            Box(r, "Asphalt", new Vector3(0, 0.05f, 0), new Vector3(w, 0.12f, d), mAsphalt);
            float step = w / (cars + 1);
            for (int i = 0; i <= cars; i++)
                Box(r, "Line", new Vector3(-w * 0.5f + step * (i + 0.5f), 0.12f, 2f), new Vector3(0.15f, 0.02f, 5f), mLineWhite, false);
            for (int i = 0; i < cars; i++)
                if (_rnd.NextDouble() < 0.8)
                    Car(r, "Car", new Vector3(-w * 0.5f + step * (i + 1), 0.12f, 2f), _rnd.NextDouble() < 0.5 ? 0f : 180f, RandomCarColor());
        }

        void Store(Transform r)
        {
            POI(r.gameObject, MapPOIType.Store, "Магазин: продукты, снаряжение, кемпинг", "General Store", "0");
            House(r, "Building", Vector3.zero, 0, 46f, 8f, 24f, mWood, mRoofBrown, 4f, 1, false);
            float[] xs = { -15f, -7.5f, 7.5f, 15f };
            foreach (float x in xs) Box(r, "ShopWindow", new Vector3(x, 2.2f, -12.07f), new Vector3(5.5f, 3f, 0.12f), mWinWarm, false);
            Box(r, "Door", new Vector3(0, 1.3f, -12.08f), new Vector3(2.6f, 2.6f, 0.14f), mGlass, false);
            Box(r, "Sign", new Vector3(0, 6.6f, -12.25f), new Vector3(22f, 1.8f, 0.3f), mEmOrange, false);
            Box(r, "PorchRoof", new Vector3(0, 4.3f, -14f), new Vector3(46f, 0.3f, 4f), mRoofBrown, false);
            for (float x = -22f; x <= 22f; x += 11f) Cyl(r, "PorchPost", new Vector3(x, 0, -15.8f), 0.15f, 4.2f, mWood);
            Color[] gear = { new Color(0.9f, 0.3f, 0.1f), new Color(0.2f, 0.5f, 0.8f), new Color(0.3f, 0.6f, 0.2f), new Color(0.9f, 0.8f, 0.2f) };
            for (int i = 0; i < 8; i++)
            {
                var gm = LWAssets.Mat("Gear_" + (i % gear.Length), gear[i % gear.Length], 0.3f);
                Box(r, "Gear", new Vector3(-20f + i * 1.3f, 0.45f, -14.5f), new Vector3(0.9f, 0.9f, 0.7f), gm, false);
            }
        }

        void GasStation(Transform r)
        {
            POI(r.gameObject, MapPOIType.GasStation, "АЗС", "Gas Station", "0");
            Box(r, "Apron", new Vector3(0, 0.05f, 0), new Vector3(34f, 0.12f, 22f), mConcrete);
            Box(r, "Canopy", new Vector3(0, 6.1f, 0), new Vector3(26f, 0.9f, 14f), mWhite);
            Box(r, "Fascia", new Vector3(0, 5.55f, 0), new Vector3(26.2f, 0.45f, 14.2f), mRed, false);
            Box(r, "CanopyLights", new Vector3(0, 5.3f, 0), new Vector3(20f, 0.05f, 9f), mEmWhite, false);
            for (int i = 0; i < 4; i++)
                Box(r, "Pillar", new Vector3(i < 2 ? -10f : 10f, 2.75f, i % 2 == 0 ? -4f : 4f), new Vector3(0.6f, 5.5f, 0.6f), mWhite);
            float[] px = { -8f, -2.7f, 2.7f, 8f };
            foreach (float x in px)
            {
                Box(r, "Island", new Vector3(x, 0.15f, 0), new Vector3(1.6f, 0.3f, 7f), mConcrete);
                Box(r, "Pump", new Vector3(x, 1.25f, 0), new Vector3(1.0f, 2.0f, 0.7f), mRed);
                Box(r, "PumpTop", new Vector3(x, 2.35f, 0), new Vector3(1.05f, 0.25f, 0.75f), mLineWhite, false);
            }
            House(r, "Kiosk", new Vector3(20f, 0, 10f), 0f, 14f, 4.5f, 10f, mWhite, mRed, 0f, 1, true);
            Cyl(r, "PylonBase", new Vector3(-17f, 0, -8f), 0.4f, 2f, mConcrete);
            Box(r, "Pylon", new Vector3(-17f, 5.5f, -8f), new Vector3(2.2f, 7f, 0.6f), mRed);
            Box(r, "PylonPanel", new Vector3(-17f, 6f, -8.32f), new Vector3(1.8f, 4f, 0.05f), mEmWhite, false);
            Car(r, "Car", new Vector3(-5.4f, 0.12f, 1.5f), 0f, RandomCarColor());
        }

        // ================================================================== CCTV

        void CCTV(Transform parent, Vector3 worldXZ, Vector3 lookAtWorld, string ru, string en)
        {
            Vector3 dir = lookAtWorld - worldXZ; dir.y = 0f;
            float yaw = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir).eulerAngles.y : 0f;
            var root = NodeAtWorld(parent, "CCTV_Camera", worldXZ, yaw);
            POI(root.gameObject, MapPOIType.CCTV, ru, en, "");
            Cyl(root, "Pole", Vector3.zero, 0.1f, 6f, mRoofDark);
            Box(root, "Arm", new Vector3(0, 5.85f, 0.35f), new Vector3(0.1f, 0.1f, 0.8f), mRoofDark, false);
            var head = Node(root, "Head", new Vector3(0, 5.6f, 0.75f));
            head.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Box(head, "Body", Vector3.zero, new Vector3(0.32f, 0.32f, 0.7f), mCamBody, false);
            Box(head, "Hood", new Vector3(0, 0.2f, 0.05f), new Vector3(0.4f, 0.05f, 0.85f), mCamBody, false);
            CylC(head, "Lens", new Vector3(0, 0, 0.36f), 0.11f, 0.06f, mGlass, new Vector3(90, 0, 0));
            Sphere(head, "LED", new Vector3(0.1f, -0.1f, 0.36f), Vector3.one * 0.06f, mEmRed);
            var view = Node(head, "View", new Vector3(0, 0, 0.45f));
            var cam = view.gameObject.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 600f;
            cam.enabled = false; // включайте из кода системы наблюдения
        }

        // ================================================================== lookout towers

        void BuildTower(Transform parent, Vector2 peakN, string id, string ru, string en, string territory)
        {
            Vector3 w = WorldN(peakN);
            var r = NodeAtWorld(parent, id, w, 20f);
            POI(r.gameObject, MapPOIType.LookoutTower, ru, en, territory);

            const float top = 22f, b = 3.2f, t = 2.0f;
            Vector3[] baseC = { new Vector3(-b, -1.5f, -b), new Vector3(b, -1.5f, -b), new Vector3(b, -1.5f, b), new Vector3(-b, -1.5f, b) };
            Vector3[] topC = { new Vector3(-t, top, -t), new Vector3(t, top, -t), new Vector3(t, top, t), new Vector3(-t, top, t) };
            for (int i = 0; i < 4; i++)
            {
                Beam(r, "Leg", baseC[i], topC[i], 0.45f, mLogDark, true);
                Box(r, "Footing", new Vector3(baseC[i].x, 0.1f, baseC[i].z), new Vector3(1.2f, 1.2f, 1.2f), mConcrete);
            }

            float[] levels = { 0.6f, 5.5f, 11f, 16.5f, 22f };
            for (int l = 0; l < levels.Length; l++)
            {
                float k = (levels[l] + 1.5f) / (top + 1.5f);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = Vector3.Lerp(baseC[i], topC[i], k), c = Vector3.Lerp(baseC[(i + 1) % 4], topC[(i + 1) % 4], k);
                    Beam(r, "Brace", a, c, 0.22f, mLog);
                    if (l < levels.Length - 1)
                    {
                        float k2 = (levels[l + 1] + 1.5f) / (top + 1.5f);
                        Vector3 a2 = Vector3.Lerp(baseC[i], topC[i], k2), c2 = Vector3.Lerp(baseC[(i + 1) % 4], topC[(i + 1) % 4], k2);
                        Beam(r, "XBrace", a, c2, 0.12f, mLog);
                        Beam(r, "XBrace", c, a2, 0.12f, mLog);
                    }
                }
            }

            // лестница зигзагом
            for (int l = 0; l < 4; l++)
            {
                float y0 = levels[l] - (l == 0 ? 0.6f : 0f), y1 = levels[l + 1];
                float side = l % 2 == 0 ? -1f : 1f;
                Plank(r, "Stair", new Vector3(-1.4f * side, y0, -0.4f), new Vector3(1.4f * side, y1, -0.4f), 0.9f, 0.12f, mWood);
                Box(r, "Landing", new Vector3(1.6f * side, y1 - 0.05f, -0.4f), new Vector3(1.0f, 0.1f, 1.2f), mWood);
            }

            // кабина наблюдателя
            Box(r, "Platform", new Vector3(0, top + 0.2f, 0), new Vector3(6.6f, 0.4f, 6.6f), mWood);
            Box(r, "CabinLower", new Vector3(0, top + 1f, 0), new Vector3(4.6f, 1.2f, 4.6f), mLog);
            Box(r, "CabinGlass", new Vector3(0, top + 2.35f, 0), new Vector3(4.5f, 1.5f, 4.5f), mWinWarm, false);
            for (int i = 0; i < 4; i++)
                Cyl(r, "CabinPost", new Vector3(i < 2 ? -2.25f : 2.25f, top + 0.4f, i % 2 == 0 ? -2.25f : 2.25f), 0.12f, 3f, mLogDark, false);
            MeshObj(r, "CabinRoof", _pyramid, new Vector3(0, top + 3.1f, 0), new Vector3(6.8f, 2.3f, 6.8f), mRoofBrown, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = new Vector3(i < 2 ? -3.2f : 3.2f, 0, 0);
                if (i % 2 == 0) Box(r, "Railing", new Vector3(a.x, top + 1.3f, 0), new Vector3(0.08f, 0.08f, 6.5f), mLogDark, false);
                else Box(r, "Railing", new Vector3(0, top + 1.3f, i < 2 ? -3.2f : 3.2f), new Vector3(6.5f, 0.08f, 0.08f), mLogDark, false);
            }
            Cyl(r, "Antenna", new Vector3(0, top + 5.2f, 0), 0.05f, 4f, mChrome, false);
            Sphere(r, "Beacon", new Vector3(0, top + 9.4f, 0), Vector3.one * 0.6f, mEmRed);
            var bl = PointLight(r, "BeaconLight", new Vector3(0, top + 9.6f, 0), new Color(1f, 0.1f, 0.05f), 45f, 3f);
            var fl = bl.gameObject.AddComponent<LightFlicker>();
            fl.beacon = true; fl.baseIntensity = 3f; fl.speed = 2f;
            PointLight(r, "CabinLight", new Vector3(0, top + 2.2f, 0), new Color(1f, 0.75f, 0.45f), 12f, 1.5f);

            var obs = Node(r, "ObserverPoint", new Vector3(0, top + 1.9f, 0));
            POI(obs.gameObject, MapPOIType.LookoutTower, ru + " — пост наблюдателя", en + " — observer post", territory);

            // табличка у подножия
            Cyl(r, "SignPost", new Vector3(0, 0, -7f), 0.1f, 2f, mLogDark);
            Box(r, "Sign", new Vector3(0, 1.8f, -7f), new Vector3(2f, 0.8f, 0.1f), mWood);
        }

        // ================================================================== campsites

        void BuildCamp(Transform parent, LWLayout.Camp camp)
        {
            Vector3 c = WorldN(camp.c);
            var r = NodeAtWorld(parent, "Camp_" + camp.en.Replace(" ", ""), c, 0f);
            POI(r.gameObject, MapPOIType.Campsite, camp.ru, camp.en, camp.territory);

            // костёр
            var fire = Node(r, "Campfire", Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                Sphere(fire, "Stone", new Vector3(Mathf.Cos(a) * 0.95f, 0.1f, Mathf.Sin(a) * 0.95f), new Vector3(0.45f, 0.35f, 0.45f), mStone);
            }
            CylC(fire, "Log", new Vector3(0, 0.15f, 0), 0.12f, 1.4f, mLogDark, new Vector3(0, 45, 90));
            CylC(fire, "Log", new Vector3(0, 0.15f, 0), 0.12f, 1.4f, mLogDark, new Vector3(0, -45, 90));
            MeshObj(fire, "Flame", _cone, new Vector3(0, 0.1f, 0), new Vector3(0.45f, 1.1f, 0.45f), mFire, Vector3.zero);
            MeshObj(fire, "Flame2", _cone, new Vector3(0.15f, 0.1f, 0.1f), new Vector3(0.28f, 0.75f, 0.28f), mFire, new Vector3(0, 30, 0));
            var fl = PointLight(fire, "FireLight", new Vector3(0, 1.2f, 0), new Color(1f, 0.55f, 0.2f), 15f, 2.5f);
            fl.gameObject.AddComponent<LightFlicker>();

            // брёвна-скамейки
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f + 30f;
                float ar = a * Mathf.Deg2Rad;
                CylC(r, "LogBench", new Vector3(Mathf.Cos(ar) * 3.4f, 0.22f, Mathf.Sin(ar) * 3.4f), 0.22f, 2.4f, mLog, new Vector3(0, -(a + 90f), 90), true);
            }

            // палатки по кругу входом к костру
            for (int i = 0; i < camp.tents; i++)
            {
                float a = (i * 360f / camp.tents + 20f + (float)_rnd.NextDouble() * 18f) * Mathf.Deg2Rad;
                float rad = 10f + (float)_rnd.NextDouble() * 3f;
                Vector3 lp = new Vector3(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad);
                Vector3 wpos = r.TransformPoint(lp);
                var tent = NodeAtWorld(r, "Tent", wpos, Quaternion.LookRotation(-lp).eulerAngles.y);
                var col = LWLayout.TentColors[_rnd.Next(LWLayout.TentColors.Length)];
                var tm = LWAssets.Mat("Tent_" + ColorUtility.ToHtmlStringRGB(col), col, 0.25f);
                var body = MeshObj(tent, "Body", _prism, new Vector3(0, -0.05f, 0), new Vector3(3.4f, 1.7f, 2.6f), tm, new Vector3(0, 90, 0));
                body.AddComponent<BoxCollider>();
                Box(tent, "Entrance", new Vector3(0, 0.5f, 1.68f), new Vector3(0.8f, 1.0f, 0.05f), mBlack, false);
            }

            // столик для пикника
            var table = Node(r, "PicnicTable", new Vector3(6f, 0, -7f), 15f);
            Box(table, "Top", new Vector3(0, 0.75f, 0), new Vector3(2f, 0.08f, 0.9f), mWood);
            Box(table, "BenchA", new Vector3(0, 0.45f, -0.75f), new Vector3(2f, 0.08f, 0.35f), mWood);
            Box(table, "BenchB", new Vector3(0, 0.45f, 0.75f), new Vector3(2f, 0.08f, 0.35f), mWood);
            Box(table, "LegA", new Vector3(-0.85f, 0.37f, 0), new Vector3(0.1f, 0.75f, 1.8f), mWood, false);
            Box(table, "LegB", new Vector3(0.85f, 0.37f, 0), new Vector3(0.1f, 0.75f, 1.8f), mWood, false);

            // дрова
            for (int k = 0; k < 4; k++)
                CylC(r, "Firewood", new Vector3(-5f, 0.2f + (k / 2) * 0.38f, 5f + (k % 2) * 0.42f), 0.18f, 1.2f, mLog, new Vector3(0, 0, 90));

            // указатель
            var sign = NodeAtWorld(r, "Sign", r.TransformPoint(new Vector3(0, 0, -19f)), 0f);
            Cyl(sign, "PostL", new Vector3(-1.1f, 0, 0), 0.08f, 2.1f, mLogDark);
            Cyl(sign, "PostR", new Vector3(1.1f, 0, 0), 0.08f, 2.1f, mLogDark);
            Box(sign, "Board", new Vector3(0, 1.7f, 0), new Vector3(2.8f, 0.9f, 0.1f), mWood);

            // парковка
            var park = NodeAtWorld(r, "Parking", r.TransformPoint(new Vector3(14f, 0, -16f)), 0f);
            Cyl(park, "PSignPole", new Vector3(-5f, 0, -4f), 0.06f, 2.4f, mChrome);
            Box(park, "PSign", new Vector3(-5f, 2.3f, -4f), new Vector3(0.6f, 0.6f, 0.05f), LWAssets.Mat("Sign_Blue", new Color(0.1f, 0.3f, 0.75f)), false);
            Car(park, "Car", new Vector3(0, 0.05f, 0), 90f + (float)_rnd.NextDouble() * 20f, RandomCarColor());

            // камера наблюдения
            CCTV(r, r.TransformPoint(new Vector3(-13f, 0, -12f)), c, "Камера: " + camp.ru, "CCTV: " + camp.en);
        }

        // ================================================================== bridges & pier

        void BuildBridge(Transform parent, Crossing cr, int index)
        {
            float L = cr.riverWidth + (cr.isRoad ? 16f : 9f);
            float W = cr.isRoad ? cr.pathWidth + 1f : 2.4f;
            Vector3 center = _origin + new Vector3(cr.pos.x * S, 0f, cr.pos.y * S);
            Vector3 dirW = new Vector3(cr.dir.x, 0f, cr.dir.y).normalized;

            float deckTop;
            if (cr.isRoad) deckTop = _origin.y + cr.deckN * H + 0.2f;
            else
            {
                float ya = GroundY(center + dirW * (L * 0.5f)), yb = GroundY(center - dirW * (L * 0.5f));
                deckTop = Mathf.Max(ya, yb) + 0.3f;
            }

            var root = new GameObject((cr.isRoad ? "Bridge_" : "Footbridge_") + index).transform;
            root.SetParent(parent, true);
            root.position = new Vector3(center.x, deckTop, center.z);
            root.rotation = Quaternion.LookRotation(dirW, Vector3.up);
            POI(root.gameObject, MapPOIType.Bridge, cr.isRoad ? "Мост" : "Пешеходный мост", cr.isRoad ? "Bridge" : "Footbridge", "");

            var wood = LWAssets.Mat("Bridge_Wood", new Color(0.45f, 0.30f, 0.17f));
            Box(root, "Deck", new Vector3(0, -0.3f, 0), new Vector3(W, 0.6f, L), wood);
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * (W * 0.5f - 0.15f);
                Box(root, "Handrail", new Vector3(x, 1.0f, 0), new Vector3(0.18f, 0.15f, L), mLogDark);
                for (float z = -L * 0.5f + 0.5f; z <= L * 0.5f - 0.4f; z += 3f)
                    Box(root, "Post", new Vector3(x, 0.5f, z), new Vector3(0.18f, 1.0f, 0.18f), mLogDark, false);
            }
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    var pier = Prim(PrimitiveType.Cylinder, root, "Pier", new Vector3(j * (W * 0.5f - 0.5f), -4.5f, i * cr.riverWidth * 0.35f),
                                    new Vector3(0.7f, 4f, 0.7f), mLogDark, Vector3.zero, true);
                    pier.name = "Pier";
                }
        }

        void BuildPier(Transform parent)
        {
            // деревянный пирс на Лесном озере в сторону лагеря
            int li = 1;
            if (_g.lakeWaterN == null || _g.lakeWaterN.Length <= li) return;
            var lake = LWLayout.Lakes[li];
            Vector2 toCamp = (LWLayout.Camps[4].c - lake.c).normalized;
            Vector2 startN = lake.c + toCamp * LWLayout.LakeR(li, Mathf.Atan2(toCamp.y, toCamp.x)) * 0.99f;
            Vector3 start = _origin + new Vector3(startN.x * S, 0f, startN.y * S);
            start.y = _origin.y + _g.lakeWaterN[li] * H + 0.7f;
            Vector3 dir = new Vector3(-toCamp.x, 0, -toCamp.y);
            var root = new GameObject("Pier_ForestLake").transform;
            root.SetParent(parent, true);
            root.position = start + dir * 11f;
            root.rotation = Quaternion.LookRotation(dir, Vector3.up);
            var wood = LWAssets.Mat("Bridge_Wood", new Color(0.45f, 0.30f, 0.17f));
            Box(root, "Deck", new Vector3(0, -0.15f, 0), new Vector3(2.6f, 0.3f, 24f), wood);
            Box(root, "End", new Vector3(0, -0.15f, 13.5f), new Vector3(7f, 0.3f, 4f), wood);
            for (float z = -11f; z <= 14f; z += 3f)
                for (int s = -1; s <= 1; s += 2)
                    Cyl(root, "Pile", new Vector3(s * 1.2f, -3.5f, z), 0.15f, 4.2f, mLogDark, false);
            Box(root, "Boat", new Vector3(4.6f, -0.45f, 9f), new Vector3(1.4f, 0.5f, 4f), LWAssets.Mat("Boat_Red", new Color(0.7f, 0.15f, 0.1f)));
        }
    }
}
