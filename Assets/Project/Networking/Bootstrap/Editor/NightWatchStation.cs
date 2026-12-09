using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class NightWatchStation
    {
        private const string Folder = "Assets/Settings/LastWatch/";
        private static readonly string[] ChannelLabels = { "NORTH DOCK", "SOUTH POST", "EAST CAMPGROUND", "WEST ACCESS ROAD" };

        internal static void Apply(Transform room, Canvas dispatch)
        {
            RenderSettings.ambientLight = new Color32(55, 65, 86, 255);
            RenderSettings.fogColor = new Color32(26, 36, 49, 255);
            RenderSettings.fogDensity = 0.012f;
            var moon = GameObject.Find("Prototype-Key-Light").GetComponent<Light>();
            moon.transform.rotation = Quaternion.Euler(25f, -142f, 0f);
            moon.color = new Color32(163, 188, 237, 255);
            moon.intensity = 0.32f;

            var wood = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Watchtower-WeatheredTimber.mat");
            var metal = Finish("Station-PowderCoat", new Color32(43, 47, 51, 255), 0.37f);
            var rubber = Finish("Station-Rubber", new Color32(29, 31, 29, 255), 0.18f);
            var paper = Finish("Station-FieldNotes", new Color32(170, 158, 132, 255), 0.2f);
            var brass = Finish("Station-Switchgear", new Color32(102, 94, 70, 255), 0.45f);
            var bulb = Finish("Station-WarmGlass", new Color32(249, 190, 102, 255), 0.4f, new Color(1.2f, 0.59f, 0.22f));

            room.Find("Ceiling").GetComponent<MeshRenderer>().sharedMaterial = wood;
            room.Find("Dispatcher-Desk").gameObject.SetActive(false);
            var north = room.Find("Viewpoint-North");
            north.localPosition = new Vector3(0.95f, 2.20f, 1.17f);
            north.localRotation = Quaternion.Euler(2f, 0f, 0f);

            var terminal = room.Find("Watch-Terminal");
            var worktop = terminal.Find("Worktop");
            worktop.localScale = new Vector3(2.87f, 0.10f, 0.84f);
            worktop.localPosition = new Vector3(0f, 1.32f, -0.07f);
            foreach (var name in new[] { "CRT housing", "CRT bezel", "Live CRT", "Desk base", "Equipment details" })
            {
                terminal.Find(name).gameObject.SetActive(false);
            }

            var fixtures = ReplaceGroup(room, "Night station fixtures");
            for (var index = -2; index <= 2; index++)
            {
                Part(fixtures, "Ceiling joist", new Vector3(index * 1.96f, 3.83f, 0f),
                    new Vector3(0.16f, 0.22f, 9.72f), wood, 0f);
            }
            foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
            {
                var rotation = Quaternion.Euler(0f, yaw, 0f);
                var mullion = Part(fixtures, "Window mullion", rotation * new Vector3(-0.47f, 2.05f, 4.87f),
                    new Vector3(0.095f, 2.48f, 0.14f), wood, yaw);
                mullion.gameObject.AddComponent<BoxCollider>();
                Part(fixtures, "Window crossbar", rotation * new Vector3(0f, 2.94f, 4.87f),
                    new Vector3(4.4f, 0.10f, 0.14f), wood, yaw);
            }

            var equipment = ReplaceGroup(terminal, "Night desk equipment");
            foreach (var x in new[] { -0.53f, 0.53f })
            {
                Part(equipment, "Display chassis", new Vector3(x, 1.84f, -0.058f),
                    new Vector3(1.006f, 0.589f, 0.127f), metal, 0f);
                Part(equipment, "Monitor pedestal", new Vector3(x, 1.49f, -0.024f),
                    new Vector3(0.12f, 0.24f, 0.10f), metal, 0f);
                Part(equipment, "Pedestal foot", new Vector3(x, 1.388f, -0.040f),
                    new Vector3(0.43f, 0.035f, 0.25f), rubber, 0f);
            }

            Part(equipment, "Keyboard", new Vector3(-0.10f, 1.385f, -0.354f),
                new Vector3(0.60f, 0.028f, 0.164f), rubber, 0f);
            for (var row = 0; row < 4; row++)
            for (var column = 0; column < 15; column++)
            {
                Part(equipment, "Key", new Vector3(-0.365f + column * 0.038f, 1.402f, -0.405f + row * 0.032f),
                    new Vector3(0.031f, 0.012f, 0.025f), metal, 0f);
            }
            Part(equipment, "Mouse mat", new Vector3(0.39f, 1.374f, -0.342f), new Vector3(0.26f, 0.007f, 0.22f), rubber, 0f);
            Part(equipment, "Mouse", new Vector3(0.40f, 1.39f, -0.348f), new Vector3(0.07f, 0.045f, 0.12f), metal, 0f, PrimitiveType.Sphere);

            terminal.Find("Radio").localPosition = new Vector3(-1.20f, 1.48f, -0.01f);
            terminal.Find("Radio display").localPosition = new Vector3(-1.21f, 1.51f, -0.171f);
            terminal.Find("Radio display").GetComponent<MeshRenderer>().sharedMaterial = bulb;
            for (var i = 0; i < 3; i++)
            {
                Part(equipment, "Radio knob", new Vector3(-1.3f + i * 0.077f, 1.45f, -0.169f),
                    new Vector3(0.042f, 0.035f, 0.042f), metal, 0f, PrimitiveType.Sphere);
            }
            Part(equipment, "Shift log", new Vector3(0.96f, 1.378f, -0.33f), new Vector3(0.28f, 0.013f, 0.20f), paper, -13f);
            for (var i = 0; i < 5; i++)
            {
                Part(equipment, "Written line", new Vector3(0.96f + i * 0.004f, 1.385f, -0.383f + i * 0.022f),
                    new Vector3(0.17f, 0.0015f, 0.003f), brass, -13f);
            }
            Part(equipment, "Pencil", new Vector3(1.05f, 1.385f, -0.335f), new Vector3(0.009f, 0.009f, 0.145f), metal, 31f);
            Part(equipment, "Thermos", new Vector3(-1.19f, 1.54f, 0.23f), new Vector3(0.14f, 0.17f, 0.14f), brass, 0f, PrimitiveType.Cylinder);
            Part(equipment, "Thermos lid", new Vector3(-1.19f, 1.726f, 0.23f), new Vector3(0.15f, 0.019f, 0.15f), metal, 0f, PrimitiveType.Cylinder);
            Part(equipment, "Drawer cabinet", new Vector3(0.98f, 0.66f, 0.02f), new Vector3(0.62f, 1.27f, 0.68f), wood, 0f)
                .gameObject.AddComponent<BoxCollider>();
            for (var i = 0; i < 3; i++)
            {
                Part(equipment, "Drawer pull", new Vector3(0.98f, 0.37f + i * 0.31f, -0.329f),
                    new Vector3(0.17f, 0.035f, 0.025f), brass, 0f);
            }
            Part(equipment, "Desk trestle", new Vector3(-1.19f, 0.66f, -0.03f), new Vector3(0.085f, 1.30f, 0.72f), metal, 0f)
                .gameObject.AddComponent<BoxCollider>();

            terminal.Find("Lamp stem").localPosition = new Vector3(1.27f, 1.66f, 0.07f);
            terminal.Find("Desk lamp").localPosition = new Vector3(1.24f, 2.04f, -0.055f);
            terminal.Find("Desk lamp").GetComponent<MeshRenderer>().sharedMaterial = bulb;
            Part(equipment, "Desk lamp shade", new Vector3(1.24f, 2.09f, -0.055f),
                new Vector3(0.34f, 0.07f, 0.33f), metal, 0f, PrimitiveType.Sphere);
            var deskLight = terminal.Find("Desk practical light").GetComponent<Light>();
            deskLight.transform.localPosition = new Vector3(1.23f, 1.988f, -0.11f);
            deskLight.intensity = 2.9f;
            deskLight.range = 3.2f;

            Part(fixtures, "Pendant stem", new Vector3(0.95f, 3.67f, 3.65f), new Vector3(0.045f, 0.28f, 0.045f), metal, 0f, PrimitiveType.Cylinder);
            Part(fixtures, "Pendant shroud", new Vector3(0.95f, 3.40f, 3.65f), new Vector3(0.54f, 0.23f, 0.54f), metal, 0f, PrimitiveType.Sphere);
            Part(fixtures, "Pendant diffuser", new Vector3(0.95f, 3.307f, 3.65f), new Vector3(0.44f, 0.037f, 0.44f), bulb, 0f, PrimitiveType.Sphere);
            LightAt(fixtures, "Pendant warm pool", new Vector3(0.95f, 3.22f, 3.65f), new Color32(255, 194, 133, 255), 5.2f, 5.2f);
            LightAt(fixtures, "Ceiling bounce", new Vector3(0.95f, 3.55f, 2.23f), new Color32(243, 188, 141, 255), 0.8f, 2.3f);

            var sites = GameObject.Find("Surveillance-Sites").transform;
            var mounts = ReserveNightSites.Apply(sites, wood, metal, bulb);
            SurveillanceDeskLayout.Apply(terminal, dispatch.transform, sites.Find("Reserve-CCTV-Camera").GetComponent<Camera>(),
                mounts, ChannelLabels);
            var panel = dispatch.transform.Find("Observation-Panel").GetComponent<Image>();
            DispatchHudLayout.Apply(panel, terminal.GetComponent<SurveillanceMonitor>());
            AssetDatabase.SaveAssets();
        }

        internal static Material Finish(string name, Color color, float smoothness, Color emission = default)
        {
            var path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            return material;
        }

        internal static Transform Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material, float yaw = 0f,
            PrimitiveType kind = PrimitiveType.Cube)
        {
            var part = GameObject.CreatePrimitive(kind);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part.transform;
        }

        internal static Transform ReplaceGroup(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        internal static Light LightAt(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            return light;
        }
    }
}
