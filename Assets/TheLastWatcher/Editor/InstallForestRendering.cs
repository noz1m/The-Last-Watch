using System.Collections.Generic;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class InstallForestRendering
    {
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var renderer = terrain.GetComponent<ReserveForestRenderer>();
            if (!renderer) renderer = terrain.gameObject.AddComponent<ReserveForestRenderer>();
            var shader = Shader.Find("The Last Watch/Distant Woodland");
            const string materialPath = "Assets/TheLastWatcher/Generated/Materials/DistantWoodland_Proxy.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            var binding = new SerializedObject(renderer);
            binding.FindProperty("terrain").objectReferenceValue = terrain;
            binding.FindProperty("playerView").objectReferenceValue = GameObject.Find("Prototype-Camera").GetComponent<Camera>();
            binding.FindProperty("securityView").objectReferenceValue = GameObject.Find("Reserve-CCTV-Camera").GetComponent<Camera>();
            binding.FindProperty("distantTree").objectReferenceValue = CreateProxy();
            binding.FindProperty("distantMaterial").objectReferenceValue = material;
            binding.FindProperty("backdrop").objectReferenceValue = GameObject.Find("Distant landscape").GetComponent<MeshFilter>();
            binding.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
        }

        private static Mesh CreateProxy()
        {
            var mesh = LWAssets.MeshAsset("DistantWoodland_Proxy");
            var points = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            var layers = new[] { (2.2f, 2.10f, 4.35f), (4.35f, 1.88f, 3.65f),
                (6.40f, 1.43f, 3.15f), (8.45f, 1.04f, 2.50f), (10.10f, .59f, 2.20f) };
            foreach (var axis in new[] { Vector3.right, Vector3.forward })
            {
                var i = points.Count;
                points.AddRange(new[] { -.16f * axis, .16f * axis, Vector3.up * 4f + .13f * axis,
                    Vector3.up * 4f - .13f * axis });
                colors.AddRange(new[] { new Color(.49f,.40f,.25f), new Color(.49f,.40f,.25f),
                    new Color(.55f,.44f,.27f), new Color(.55f,.44f,.27f) });
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                foreach (var (y, half, height) in layers)
                {
                    i = points.Count;
                    points.AddRange(new[] { Vector3.up * (y + height) + axis * (half * .06f),
                        axis * -half + Vector3.up * (y + .12f), axis * (-half * .41f) + Vector3.up * (y + .37f),
                        Vector3.up * y, axis * (half * .50f) + Vector3.up * (y + .31f),
                        axis * (half * .94f) + Vector3.up * (y + .07f) });
                    colors.AddRange(new[] { Color.white, Color.gray, Color.gray, Color.gray, Color.gray, Color.gray });
                    for (var edge = 1; edge < 5; edge++) triangles.AddRange(new[] { i, i + edge, i + edge + 1 });
                }
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
