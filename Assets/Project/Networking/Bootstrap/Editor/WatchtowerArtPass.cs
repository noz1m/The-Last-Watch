using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class WatchtowerArtPass
    {
        private const string Folder = "Assets/Settings/LastWatch/";

        internal static void Apply(Camera camera, Transform room, Image panel)
        {
            ApplySky(camera);
            var wood = GetWoodMaterial();
            RefineRoom(room, wood);
            RefineForest();
            RefineEquipment(room, wood);
            ApplyWeather(room);
            StyleControls(panel);
            AssetDatabase.SaveAssets();
        }

        private static void ApplyWeather(Transform room)
        {
            if (room.Find("Wet window glass") == null)
            {
                var glass = GetMaterial("Weather-WetGlass", "The Last Watch/Wet Window Glass", Color.white, 0f);
                var panes = new GameObject("Wet window glass").transform;
                panes.SetParent(room, false);
                for (var direction = 0; direction < 4; direction++)
                {
                    var rotation = Quaternion.Euler(0f, direction * 90f, 0f);
                    var position = rotation * new Vector3(0f, 2.05f, 4.94f);
                    AddPart(panes, "Wet glass " + direction, PrimitiveType.Quad, position,
                        new Vector3(4.4f, 2.42f, 1f), glass).localRotation = rotation;
                }
            }

            if (GameObject.Find("Reserve rainfall") == null)
            {
                var rain = new GameObject("Reserve rainfall", typeof(MeshFilter), typeof(MeshRenderer));
                rain.GetComponent<MeshFilter>().sharedMesh = GetRainMesh();
                var renderer = rain.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = GetMaterial("Weather-ReserveRain", "The Last Watch/Reserve Rain", Color.white, 0f);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static Mesh GetRainMesh()
        {
            var path = Folder + "Weather-RainField.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            const int dropCount = 4400;
            var vertices = new List<Vector3>(dropCount * 4);
            var corners = new List<Vector2>(dropCount * 4);
            var seeds = new List<Vector2>(dropCount * 4);
            var triangles = new List<int>(dropCount * 6);
            var random = new System.Random(640);
            while (vertices.Count < dropCount * 4)
            {
                var x = (float)random.NextDouble() * 108f - 54f;
                var z = (float)random.NextDouble() * 108f - 54f;
                if (Mathf.Abs(x) < 6.8f && Mathf.Abs(z) < 6.8f) continue;
                var position = new Vector3(x, (float)random.NextDouble() * 13.5f, z);
                var seed = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                var first = vertices.Count;
                for (var corner = 0; corner < 4; corner++)
                {
                    vertices.Add(position);
                    corners.Add(new Vector2(corner % 2, corner / 2));
                    seeds.Add(seed);
                }
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first + 2);
                triangles.Add(first + 1);
                triangles.Add(first + 3);
            }

            mesh = new Mesh { name = "Reserve Rain Field" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, seeds);
            mesh.SetTriangles(triangles, 0, false);
            // Bounds include the vertex shader's full falling cycle and wind drift.
            mesh.bounds = new Bounds(new Vector3(1f, 5.5f, 0f), new Vector3(112f, 17f, 110f));
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void RefineEquipment(Transform room, Material wood)
        {
            var wetlands = GameObject.Find("Reserve-Landscape").transform.Find("Wetlands");
            wetlands.GetComponent<MeshRenderer>().sharedMaterial =
                GetMaterial("Reserve-RippleWater", "The Last Watch/Reserve Water", Color.white, 0f);

            var terminal = room.Find("Watch-Terminal");
            terminal.Find("Live CRT").GetComponent<MeshRenderer>().sharedMaterial =
                GetMaterial("Console-CrtGlass", "The Last Watch/CCTV Glass", Color.white, 0f);
            var alloy = GetMaterial("Console-Graphite", "Universal Render Pipeline/Lit",
                new Color(0.22f, 0.24f, 0.24f), 0.38f);
            var trim = GetMaterial("Console-RecessedTrim", "Universal Render Pipeline/Lit",
                new Color(0.095f, 0.105f, 0.104f), 0.30f);
            var caseMesh = GetBeveledCase();
            foreach (var name in new[] { "CRT housing", "CRT bezel", "Radio" })
            {
                var part = terminal.Find(name);
                part.GetComponent<MeshFilter>().sharedMesh = caseMesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = name == "CRT housing" ? alloy : trim;
            }

            var worktop = terminal.Find("Worktop").GetComponent<MeshRenderer>();
            worktop.sharedMaterial = wood;
            terminal.Find("Desk lamp").localScale = new Vector3(0.27f, 0.06f, 0.25f);
            if (terminal.Find("Equipment details") == null)
            {
                var details = new GameObject("Equipment details").transform;
                details.SetParent(terminal, false);
                AddPart(details, "Lamp shade", PrimitiveType.Cylinder,
                    new Vector3(-0.62f, 2.145f, 0.13f), new Vector3(0.30f, 0.055f, 0.28f), alloy);
                for (var offset = 0; offset < 5; offset++)
                {
                    AddPart(details, "Radio vent", PrimitiveType.Cube, new Vector3(0.55f + offset * 0.035f, 1.48f, -0.132f),
                        new Vector3(0.018f, 0.034f, 0.011f), alloy);
                }
            }

            var sites = GameObject.Find("Surveillance-Sites").transform;
            foreach (Transform part in sites)
            {
                if (part.name == "Dock board" || part.name == "Dock pile")
                {
                    part.GetComponent<MeshRenderer>().sharedMaterial = wood;
                }
            }
            if (sites.Find("Dock practical light") == null)
            {
                var lamp = new GameObject("Dock practical light", typeof(Light)).GetComponent<Light>();
                lamp.transform.SetParent(sites, false);
                lamp.transform.localPosition = new Vector3(-1.02f, 1.47f, 33f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.66f, 0.35f);
                lamp.range = 7f;
                lamp.intensity = 5f;
            }
        }

        private static Transform AddPart(Transform parent, string name, PrimitiveType kind, Vector3 position,
            Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(kind);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            return part.transform;
        }

        private static Material GetMaterial(string name, string shaderName, Color tint, float smoothness)
        {
            var path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader " + shaderName);
            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Mesh GetBeveledCase()
        {
            var path = Folder + "Console-BeveledCase.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            const float innerEdge = 0.41f;
            const float bevel = 0.09f;
            var steps = new[] { -0.5f, -innerEdge, innerEdge, 0.5f };
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            var faces = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            foreach (var face in faces)
            {
                var up = Mathf.Abs(face.y) > 0.5f ? Vector3.forward : Vector3.up;
                var right = Vector3.Cross(up, face);
                var start = vertices.Count;
                for (var row = 0; row < steps.Length; row++)
                for (var column = 0; column < steps.Length; column++)
                {
                    var point = face * 0.5f + right * steps[column] + up * steps[row];
                    var core = new Vector3(
                        Mathf.Clamp(point.x, -innerEdge, innerEdge),
                        Mathf.Clamp(point.y, -innerEdge, innerEdge),
                        Mathf.Clamp(point.z, -innerEdge, innerEdge));
                    var normal = (point - core).normalized;
                    vertices.Add(core + normal * bevel);
                    normals.Add(normal);
                    if (row == 0 || column == 0) continue;
                    var d = start + row * steps.Length + column;
                    var a = d - steps.Length - 1;
                    triangles.AddRange(new[] { a, d - steps.Length, d - 1, d - steps.Length, d, d - 1 });
                }
            }

            mesh = new Mesh { name = "Console Beveled Case" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void ApplySky(Camera camera)
        {
            var path = Folder + "Reserve-Overcast-Sky.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("The Last Watch/Reserve Overcast");
                if (shader == null) throw new InvalidOperationException("The reserve sky shader is unavailable.");
                material = new Material(shader) { name = "Reserve Overcast Sky" };
                AssetDatabase.CreateAsset(material, path);
            }

            RenderSettings.skybox = material;
            camera.clearFlags = CameraClearFlags.Skybox;
            var feed = GameObject.Find("Reserve-CCTV-Camera");
            if (feed != null) feed.GetComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
        }

        private static Material GetWoodMaterial()
        {
            var texturePath = Folder + "Watchtower-TimberGrain.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                const int size = 256;
                texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
                {
                    name = "Watchtower Timber Grain",
                    wrapMode = TextureWrapMode.Repeat,
                    anisoLevel = 4
                };
                var colors = new Color32[size * size];
                for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var board = x / 32;
                    var seam = x % 32;
                    var coarse = Mathf.PerlinNoise(x * 0.17f, y * 0.019f);
                    var grain = Mathf.PerlinNoise(x * 0.67f, y * 0.065f);
                    var brightness = 0.36f + coarse * 0.21f + grain * 0.13f + (board % 3) * 0.025f;
                    if (seam == 0) brightness *= 0.40f;
                    else if (seam == 1) brightness *= 0.74f;
                    colors[y * size + x] = new Color(brightness, brightness * 0.85f, brightness * 0.70f);
                }

                texture.SetPixels32(colors);
                texture.Apply(true, true);
                AssetDatabase.CreateAsset(texture, texturePath);
            }

            var path = Folder + "Watchtower-WeatheredTimber.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", new Color(0.74f, 0.63f, 0.55f));
                material.SetFloat("_Smoothness", 0.19f);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        private static void RefineRoom(Transform room, Material wood)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.27f, 0.34f);
            var key = GameObject.Find("Prototype-Key-Light").GetComponent<Light>();
            key.color = new Color(0.73f, 0.81f, 1f);
            key.intensity = 0.65f;

            foreach (var name in new[] { "North", "South", "East", "West" })
            {
                var horizontal = name == "North" || name == "South";
                var wall = name + "-Wall-";
                ResizePanel(room.Find(wall + "Left"), horizontal, -3.6f, 2f, 2.8f, 4f, wood);
                ResizePanel(room.Find(wall + "Right"), horizontal, 3.6f, 2f, 2.8f, 4f, wood);
                ResizePanel(room.Find(wall + "Bottom"), horizontal, 0f, 0.42f, 4.4f, 0.84f, wood);
                ResizePanel(room.Find(wall + "Top"), horizontal, 0f, 3.63f, 4.4f, 0.74f, wood);
                ResizePanel(room.Find(wall + "Window-Sill"), horizontal, 0f, 0.84f, 4.4f, 0.10f, wood);
            }

            room.Find("Floor").GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        private static void ResizePanel(Transform part, bool horizontal, float side, float height,
            float width, float span, Material wood)
        {
            var position = part.localPosition;
            var scale = part.localScale;
            part.localPosition = horizontal
                ? new Vector3(side, height, position.z)
                : new Vector3(position.x, height, side);
            part.localScale = horizontal
                ? new Vector3(width, span, scale.z)
                : new Vector3(scale.x, span, width);
            part.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        private static void RefineForest()
        {
            var forest = GameObject.Find("Reserve-Landscape").transform;
            var path = Folder + "Reserve-BranchingSpruce.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = CreateSpruce();
                AssetDatabase.CreateAsset(mesh, path);
            }

            foreach (Transform part in forest)
            {
                if (part.name != "Canopy") continue;
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = GetFoliage(part.localPosition.x > 0f);
                part.localRotation = Quaternion.Euler(0f, part.localPosition.x * 29f, 0f);
            }

            AddDistantBelt(forest, mesh);
        }

        private static Material GetFoliage(bool lighter)
        {
            var path = Folder + (lighter ? "Reserve-Fir-Mist.mat" : "Reserve-Fir-Shadow.mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("The Last Watch/Reserve Foliage");
                if (shader == null) throw new InvalidOperationException("The reserve foliage shader is unavailable.");
                material = new Material(shader);
                material.SetColor("_BaseColor", lighter ? new Color(0.22f, 0.34f, 0.30f) : new Color(0.16f, 0.27f, 0.24f));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static void AddDistantBelt(Transform forest, Mesh spruce)
        {
            var path = Folder + "Reserve-BranchingSpruceBelt.asset";
            var belt = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (belt == null)
            {
                const int count = 120;
                var instances = new CombineInstance[count];
                var random = new System.Random(831);
                for (var i = 0; i < count; i++)
                {
                    var angle = (i + (float)random.NextDouble()) * Mathf.PI * 2f / count;
                    var radius = 47f + (float)random.NextDouble() * 12f;
                    var height = 6f + (float)random.NextDouble() * 5f;
                    var position = new Vector3(Mathf.Cos(angle) * radius, -1.6f + height / 2f, Mathf.Sin(angle) * radius);
                    var rotation = Quaternion.Euler(0f, i * 29f, 0f);
                    var scale = new Vector3(3.1f, height, 3.1f);
                    instances[i] = new CombineInstance { mesh = spruce, transform = Matrix4x4.TRS(position, rotation, scale) };
                }

                belt = new Mesh { name = "Reserve Spruce Belt" };
                belt.CombineMeshes(instances);
                AssetDatabase.CreateAsset(belt, path);
            }

            var existing = forest.Find("Distant Spruce Belt");
            var backdrop = existing != null
                ? existing.gameObject
                : new GameObject("Distant Spruce Belt", typeof(MeshFilter), typeof(MeshRenderer));
            if (existing == null) backdrop.transform.SetParent(forest, false);
            backdrop.GetComponent<MeshFilter>().sharedMesh = belt;
            var renderer = backdrop.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetFoliage(false);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Mesh CreateSpruce()
        {
            const int sides = 19;
            var radii = new[] { 0.15f, 0.49f, 0.40f, 0.45f, 0.34f, 0.39f, 0.30f, 0.34f, 0.24f, 0.29f,
                0.19f, 0.23f, 0.14f, 0.17f, 0.085f, 0.10f, 0.045f, 0.006f };
            var random = new System.Random(904);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var ring = 0; ring < radii.Length; ring++)
            {
                for (var side = 0; side < sides; side++)
                {
                    var angle = (side + (ring % 2) * 0.4f) * Mathf.PI * 2f / sides;
                    var radius = radii[ring] * (0.69f + (float)random.NextDouble() * 0.6f);
                    var heightJitter = (float)random.NextDouble() * 0.03f;
                    var elevation = (float)ring / (radii.Length - 1) - 0.5f - heightJitter;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * radius, elevation, Mathf.Sin(angle) * radius));
                    if (ring == 0) continue;
                    var a = (ring - 1) * sides + side;
                    var b = (ring - 1) * sides + (side + 1) % sides;
                    triangles.Add(a);
                    triangles.Add(a + sides);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(a + sides);
                    triangles.Add(b + sides);
                }
            }

            var mesh = new Mesh { name = "Reserve Spruce" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void StyleControls(Image panel)
        {
            panel.color = new Color(0.034f, 0.053f, 0.061f, 0.975f);
            foreach (var button in panel.GetComponentsInChildren<Button>(true))
            {
                var background = button.image;
                background.color = new Color(0.19f, 0.24f, 0.26f);
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(0.78f, 0.91f, 0.92f);
                colors.pressedColor = new Color(0.59f, 0.77f, 0.78f);
                colors.selectedColor = new Color(0.80f, 0.91f, 0.92f);
                colors.disabledColor = new Color(0.62f, 0.68f, 0.71f, 0.90f);
                button.colors = colors;
                var label = button.GetComponentInChildren<Text>();
                label.color = new Color(0.86f, 0.91f, 0.91f);
                label.fontSize = 13;
                if (button.name == "Dispatch Next-Button" || button.name == "Start Shift-Button")
                {
                    background.color = new Color(0.22f, 0.36f, 0.34f);
                }
            }
        }
    }
}
