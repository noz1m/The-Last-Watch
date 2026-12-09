using UnityEditor;
using UnityEngine;
using static TheLastWatch.Networking.Bootstrap.Editor.NightWatchStation;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    internal static class ReserveNightSites
    {
        private const float Ground = -1.6f;
        private const string AssetFolder = "Assets/Settings/LastWatch/";

        internal static Transform[] Apply(Transform sites, Material wood, Material metal, Material bulb)
        {
            var sets = ReplaceGroup(sites, "Night camera locations");
            var soil = Surface("Camp-LeafLitter", new Color32(76, 72, 58, 255));
            var road = Surface("AccessRoad-Gravel", new Color32(108, 108, 101, 255));
            var canvas = Finish("Camp-OliveCanvas", new Color32(108, 116, 77, 255), 0.24f);
            var ochre = Finish("Camp-OchreCanvas", new Color32(144, 102, 57, 255), 0.21f);
            var seam = Finish("Camp-Seam", new Color32(38, 42, 34, 255), 0.28f);
            var ash = Finish("Camp-FireStone", new Color32(100, 96, 84, 255), 0.32f);
            var fire = Finish("Camp-Embers", new Color32(252, 128, 32, 255), 0.16f, new Color(2.6f, 0.58f, 0.095f));
            var coldLamp = Finish("Reserve-FieldLamp", new Color32(206, 216, 212, 255), 0.25f, new Color(1.3f, 1.6f, 1.7f));

            Part(sets, "Camp clearing", new Vector3(23.5f, Ground + 0.012f, 9.3f), new Vector3(13.6f, 0.015f, 15.7f), soil, 11f);
            Part(sets, "Trail gravel", new Vector3(13.2f, Ground + 0.016f, 9.32f), new Vector3(8.3f, 0.016f, 1.55f), soil, -12f);
            Tent(sets, new Vector3(22.4f, Ground, 11.8f), 16f, canvas, seam);
            Tent(sets, new Vector3(28.1f, Ground, 12.7f), -49f, ochre, seam);
            Tent(sets, new Vector3(25.1f, Ground, 5.8f), 143f, canvas, seam);
            var firePit = new Vector3(24.9f, Ground, 9.5f);
            for (var index = 0; index < 11; index++)
            {
                var angle = index * 0.5712f;
                var fromFire = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Part(sets, "Fire ring stone", firePit + fromFire * 0.55f + Vector3.up * 0.07f,
                    new Vector3(0.39f, 0.21f, 0.27f), ash, index * 29, PrimitiveType.Sphere);
            }
            for (var index = 0; index < 4; index++)
            {
                var angle = index * 90f;
                var outward = Quaternion.Euler(0f, angle, 0f);
                Part(sets, "Split firewood", firePit + Vector3.up * (0.05f + index * 0.07f),
                    new Vector3(0.57f, 0.10f, 0.10f), wood, angle).Rotate(0f, 0f, 20f);
                var benchCenter = firePit + outward * new Vector3(0f, 0.40f, 1.75f);
                Part(sets, "Camp bench", benchCenter, new Vector3(1.1f, 0.12f, 0.28f), wood, angle)
                    .gameObject.AddComponent<BoxCollider>();
                foreach (var x in new[] { -0.37f, 0.37f })
                {
                    Part(sets, "Bench leg", benchCenter + outward * new Vector3(x, -0.18f, 0f),
                        new Vector3(0.085f, 0.38f, 0.085f), metal, angle);
                }
            }
            Part(sets, "Fire core", firePit + Vector3.up * 0.19f, new Vector3(0.46f, 0.29f, 0.41f), fire, 0f, PrimitiveType.Sphere);
            LightAt(sets, "Campfire", firePit + Vector3.up * 0.55f, new Color32(255, 156, 80, 255), 9.0f, 8.8f);
            Pole(sets, new Vector3(27.7f, Ground, 15.3f), 2.7f, 180f, metal, bulb, 5f, new Color32(253, 192, 122, 255));

            Part(sets, "Gravel access road", new Vector3(-25f, Ground + 0.012f, -3f), new Vector3(5.0f, 0.016f, 31f), road, 10f);
            for (var index = 0; index < 7; index++)
            {
                var stakePoint = new Vector3(-22.65f + index * 0.47f, Ground + 0.44f, -17f + index * 2.65f);
                Part(sets, "Road fence post", stakePoint, new Vector3(0.13f, 0.88f, 0.13f), wood);
                if (index == 6) continue;
                foreach (var height in new[] { 0.0f, 0.32f })
                {
                    Part(sets, "Road fence rail", stakePoint + new Vector3(0.235f, height, 1.33f),
                        new Vector3(0.07f, 0.095f, 2.72f), wood, 10f).gameObject.AddComponent<BoxCollider>();
                }
            }
            Pole(sets, new Vector3(-27.7f, Ground, -10.5f), 3.4f, 90f, metal, coldLamp, 12f, new Color32(207, 224, 255, 255));
            Pole(sets, new Vector3(-25.2f, Ground, 4.5f), 3.4f, 90f, metal, coldLamp, 8f, new Color32(207, 224, 255, 255));

            var shack = sites.Find("Ranger shack");
            shack.GetComponent<MeshRenderer>().sharedMaterial = wood;
            Part(sets, "Shack porch", new Vector3(0.95f, Ground + 0.13f, -24.22f), new Vector3(3.45f, 0.26f, 0.8f), wood)
                .gameObject.AddComponent<BoxCollider>();
            Part(sets, "Porch overhang", new Vector3(0.95f, 1.42f, -24.13f), new Vector3(3.72f, 0.11f, 0.98f), metal);
            Part(sets, "Post entrance", new Vector3(2.05f, -0.47f, -24.58f), new Vector3(0.68f, 2.26f, 0.09f), metal);
            Part(sets, "Post doorway lamp", new Vector3(2.05f, 1.15f, -24.50f), new Vector3(0.20f, 0.10f, 0.14f), bulb);
            LightAt(sets, "Post doorway pool", new Vector3(1.65f, 0.95f, -23.98f), new Color32(255, 190, 137, 255), 6.5f, 5.9f);
            for (var i = 0; i < 3; i++)
            {
                Part(sets, "Post window frame", new Vector3(0.44f + i * 0.50f, 0.61f, -24.543f),
                    new Vector3(0.045f, 0.84f, 0.04f), wood);
            }

            for (var row = 0; row < 5; row++)
            foreach (var side in new[] { -1f, 1f })
            {
                var z = 24.5f + row * 2.55f;
                Part(sets, "Dock handrail post", new Vector3(side * 1.22f, -0.62f, z), new Vector3(0.10f, 0.76f, 0.10f), wood);
                if (row == 4) continue;
                Part(sets, "Dock handrail", new Vector3(side * 1.22f, -0.28f, z + 1.27f), new Vector3(0.13f, 0.12f, 2.61f), wood)
                    .gameObject.AddComponent<BoxCollider>();
            }
            sites.Find("Dock practical light").GetComponent<Light>().intensity = 9f;

            var dock = Aim(sites.Find("Dock mount"), new Vector3(2.7f, 2.45f, 23.5f), new Vector3(-0.8f, -0.8f, 32.2f));
            var post = Aim(sites.Find("Post mount"), new Vector3(-3.15f, 2.7f, -18.9f), new Vector3(0.8f, -0.42f, -25.6f));
            var camp = Aim(Mount(sets, "Camp mount"), new Vector3(19.9f, 2.65f, 16.8f), new Vector3(25f, -1.1f, 9.3f));
            var access = Aim(Mount(sets, "Road mount"), new Vector3(-21.5f, 2.45f, -18.3f), new Vector3(-25.2f, -1.07f, -5f));
            return new[] { dock, post, camp, access };
        }

        private static Transform Mount(Transform parent, string name)
        {
            var mount = new GameObject(name).transform;
            mount.SetParent(parent, false);
            return mount;
        }

        private static Transform Aim(Transform mount, Vector3 position, Vector3 target)
        {
            mount.SetLocalPositionAndRotation(position, Quaternion.LookRotation(target - position));
            return mount;
        }

        private static void Pole(Transform parent, Vector3 foot, float height, float yaw, Material metal, Material lamp,
            float intensity, Color color)
        {
            var top = foot + Vector3.up * height;
            var arm = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.54f;
            Part(parent, "Field lamp pole", foot + Vector3.up * height * 0.5f,
                new Vector3(0.115f, height * 0.5f, 0.115f), metal, yaw, PrimitiveType.Cylinder);
            Part(parent, "Field lamp bracket", top + arm * 0.5f, new Vector3(0.10f, 0.12f, 0.64f), metal, yaw);
            Part(parent, "Field lamp diffuser", top + arm - Vector3.up * 0.095f, new Vector3(0.21f, 0.08f, 0.34f), lamp, yaw);
            LightAt(parent, "Field lamp pool", top + arm - Vector3.up * 0.28f, color, intensity, 9f);
        }

        private static void Tent(Transform parent, Vector3 position, float yaw, Material fabric, Material trim)
        {
            var group = Mount(parent, "Pitch tent");
            group.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var tent = new GameObject("Ridge canvas", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            tent.transform.SetParent(group, false);
            var mesh = TentMesh();
            tent.GetComponent<MeshFilter>().sharedMesh = mesh;
            tent.GetComponent<MeshCollider>().sharedMesh = mesh;
            tent.GetComponent<MeshRenderer>().sharedMaterial = fabric;
            Part(group, "Front zipper seam", new Vector3(0f, 0.76f, -1.022f), new Vector3(0.046f, 1.50f, 0.031f), trim);
            Part(group, "Ground skirt", new Vector3(0f, 0.04f, 0f), new Vector3(2.42f, 0.085f, 2.05f), trim);
        }

        private static Mesh TentMesh()
        {
            var path = AssetFolder + "Camp-RidgeTent.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var a = new Vector3(-1.2f, 0.035f, -1f);
            var b = new Vector3(0f, 1.55f, -1.01f);
            var c = new Vector3(1.2f, 0.035f, -1f);
            var d = new Vector3(-1.2f, 0.035f, 1f);
            var e = new Vector3(0f, 1.55f, 1.01f);
            var f = new Vector3(1.2f, 0.035f, 1f);
            mesh = new Mesh { name = "Ridge Tent Canopy" };
            mesh.vertices = new[] { a, b, c, f, e, d, a, d, e, b, f, c, b, e, a, c, f, d };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 6, 8, 9, 10, 11, 12, 10, 12, 13, 14, 15, 16, 14, 16, 17 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material Surface(string name, Color tint)
        {
            var material = Finish(name, tint, 0.23f);
            var path = AssetFolder + name + "-Detail.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                const int side = 256;
                texture = new Texture2D(side, side, TextureFormat.RGB24, true) { name = name + " Detail", anisoLevel = 8 };
                var seed = new System.Random(572);
                var pixels = new Color32[side * side];
                for (var y = 0; y < side; y++)
                for (var x = 0; x < side; x++)
                {
                    var patches = Mathf.PerlinNoise(x * 0.062f + 15f, y * 0.043f);
                    var detail = Mathf.PerlinNoise(x * 0.47f, y * 0.43f + 5f);
                    var chip = seed.NextDouble() < 0.035 ? 0.14f : 0f;
                    var tone = 0.40f + patches * 0.31f + detail * 0.24f + chip;
                    pixels[y * side + x] = new Color(tone, tone * 0.99f, tone * 0.97f);
                }
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                AssetDatabase.CreateAsset(texture, path);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
            return material;
        }
    }
}
