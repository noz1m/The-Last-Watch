using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    public static class ApplyDemoSpruce
    {
        private const string SourcePath = "Assets/Downloaded/Derovo/Prefabs/DemoSpruce.prefab";
        private const string Destination = "Assets/TheLastWatcher/Generated/Prefabs/Tree_DemoSpruce.prefab";

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var data = terrain.terrainData;
            var prototypes = data.treePrototypes;
            var instances = data.treeInstances;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (!source) throw new InvalidOperationException("DemoSpruce prefab could not be imported.");
            var model = source.GetComponentInChildren<MeshFilter>();
            var materials = model.GetComponent<MeshRenderer>().sharedMaterials;
            if (!model.sharedMesh || materials.Length != model.sharedMesh.subMeshCount ||
                materials.Any(material => !material || !material.shader) ||
                !materials.Any(material => material.mainTexture))
                throw new InvalidOperationException("DemoSpruce geometry or material dependencies are incomplete.");

            var boulder = Array.FindIndex(prototypes, prototype => prototype.prefab.name == "Rock_Boulder");
            if (boulder < 0) throw new InvalidOperationException("Boulder prototype is missing.");
            var rock = prototypes[boulder];
            var treeCount = instances.Count(tree => tree.prototypeIndex != boulder);
            var treePrefab = CreateTerrainPrefab(model, materials);
            data.treePrototypes = new[] { new TreePrototype { prefab = treePrefab }, rock };
            for (var i = 0; i < instances.Length; i++)
                instances[i].prototypeIndex = instances[i].prototypeIndex == boulder ? 1 : 0;
            data.SetTreeInstances(instances, false);
            data.RefreshPrototypes();
            terrain.Flush();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            ExpandPlayableReserve.Validate();
            Debug.Log($"DEMO SPRUCE: {treeCount:N0} trees use the supplied model; {instances.Length - treeCount:N0} boulders retained.");
        }

        private static GameObject CreateTerrainPrefab(MeshFilter source, Material[] materials)
        {
            var mesh = source.sharedMesh;
            var height = mesh.bounds.size.y;
            if (height <= .01f) throw new InvalidOperationException("DemoSpruce mesh has no height.");
            var root = new GameObject("Tree_DemoSpruce", typeof(LODGroup));
            try
            {
                var child = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(root.transform, false);
                var scale = 12.35f / height;
                child.transform.localScale = Vector3.one * scale;
                child.transform.localPosition = Vector3.down * (mesh.bounds.min.y * scale + .20f);
                child.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var lod = root.GetComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.012f, new Renderer[] { renderer }) });
                lod.RecalculateBounds();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Destination);
                if (!prefab) throw new InvalidOperationException("Could not save terrain tree prefab.");
                Debug.Log($"DEMO SPRUCE GEOMETRY: {mesh.vertexCount:N0} vertices, {mesh.bounds.size} source bounds.");
                return prefab;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
