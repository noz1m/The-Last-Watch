using System;
using System.Collections.Generic;
using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveTreeLodMaterials
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        [MenuItem("Tools/The Last Watch/Synchronize Tree LOD Materials")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("The reserve terrain is missing.");
            foreach (var prototype in terrain.terrainData.treePrototypes)
            {
                var name = prototype.prefab.name;
                if (name == "Rock_Boulder" || name == ReserveForestRenderer.LegacySaplingName) continue;
                var broadleaf = name == "Tree_Oak" || name == "Tree_Birch";
                var bounds = ReserveForestRenderer.PrefabTreeBounds(prototype.prefab);
                var path = AssetDatabase.GetAssetPath(prototype.prefab);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var group = root.GetComponent<LODGroup>();
                    var lods = group.GetLODs();
                    var original = (MeshRenderer)lods[0].renderers[0];
                    var materials = original.sharedMaterials;
                    if (materials.Length != 2 || materials.Any(material => !material || !material.enableInstancing))
                        throw new InvalidOperationException($"Expected instanced bark and foliage materials on {name}.");
                    var medium = (MeshRenderer)lods[1].renderers[0];
                    if (!broadleaf)
                    {
                        var variant = name == "Tree_Pine" ? 1 : name == "Tree_OldGrowth" ? 2 : 0;
                        var closeMesh = original.GetComponent<MeshFilter>();
                        var midMesh = medium.GetComponent<MeshFilter>();
                        closeMesh.sharedMesh = ReserveCanopy.Spruce(closeMesh.sharedMesh.name, variant, 0);
                        midMesh.sharedMesh = ReserveCanopy.Spruce(midMesh.sharedMesh.name, variant, 1);
                    }
                    var foliage = materials[1];
                    if (foliage.HasProperty("_Cull")) foliage.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
                    if (foliage.HasProperty("_BaseMap") && foliage.HasProperty("_Cutoff"))
                    {
                        var atlas = foliage.GetTexture("_BaseMap");
                        var cutoff = foliage.GetFloat("_Cutoff");
                        if (atlas && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas)) is TextureImporter importer &&
                            (!importer.mipmapEnabled || !importer.mipMapsPreserveCoverage || !importer.alphaIsTransparency ||
                             importer.filterMode != FilterMode.Trilinear || !Mathf.Approximately(importer.alphaTestReferenceValue, cutoff)))
                        {
                            importer.mipmapEnabled = true;
                            importer.mipMapsPreserveCoverage = true;
                            importer.alphaIsTransparency = true;
                            importer.filterMode = FilterMode.Trilinear;
                            importer.alphaTestReferenceValue = cutoff;
                            importer.SaveAndReimport();
                        }
                    }
                    EditorUtility.SetDirty(foliage);

                    if (broadleaf)
                    {
                        var species = name == "Tree_Birch" ? 2 : 3;
                        medium.GetComponent<MeshFilter>().sharedMesh =
                            ReserveCanopy.Build($"{name}_LitLod1", species, proxy: true, includeProxyTrunk: true);
                    }
                    medium.sharedMaterials = materials;

                    var far = (MeshRenderer)lods[2].renderers[0];
                    far.transform.SetParent(root.transform, false);
                    far.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    far.transform.localScale = Vector3.one;
                    far.GetComponent<MeshFilter>().sharedMesh = BuildFar($"{name}_LitLod2", bounds, broadleaf);
                    far.sharedMaterials = materials;
                    far.receiveShadows = original.receiveShadows;
                    group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log($"RESERVE TREE LOD: {name} shares {materials[0].name} and {materials[1].name} across all LODs.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
        }

        public static void BakeAndBuild()
        {
            Bake();
            AutonomousBuildMac.BuildStaging();
        }

        private static Mesh BuildFar(string name, Bounds bounds, bool broadleaf)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var bark = new List<int>();
            var leaves = new List<int>();
            var height = bounds.size.y;
            var basePoint = Vector3.up * bounds.min.y;

            int Vertex(Vector3 point, Vector3 normal, Vector2 tex)
            {
                var index = vertices.Count;
                vertices.Add(point);
                normals.Add(normal);
                uv.Add(tex);
                return index;
            }

            // An inexpensive tapered trunk keeps the original repeating bark UVs.
            var trunkRadius = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * .072f, .17f, .52f);
            for (var row = 0; row <= 2; row++)
            for (var side = 0; side <= 4; side++)
            {
                var angle = side % 4 * Mathf.PI * .5f + Mathf.PI * .25f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var t = row * .5f;
                var index = Vertex(basePoint + Vector3.up * (height * t) + radial * (trunkRadius * Mathf.Lerp(1.25f, .07f, t)),
                    radial, new Vector2(side * .5f, t * height * 1.2f));
                if (row == 0 || side == 0) continue;
                bark.AddRange(new[] { index - 6, index - 1, index - 5, index - 5, index - 1, index });
            }

            if (broadleaf)
            {
                // Three overlapping lobes preserve the crown volume while sampling the exact
                // solid-leaf strip used on the source oak and birch models.
                for (var lobe = 0; lobe < 3; lobe++)
                {
                    var turn = Quaternion.Euler(0, lobe * 137.5f, 0);
                    var center = new Vector3(bounds.center.x, bounds.min.y + height * (.66f + .105f * lobe), bounds.center.z)
                        + turn * Vector3.right * (bounds.extents.x * (.31f - .11f * lobe));
                    var radii = new Vector3(bounds.extents.x * (.74f - .12f * lobe), height * .16f,
                        bounds.extents.z * (.74f - .12f * lobe));
                    var topPoint = center + Vector3.up * radii.y;
                    if (lobe == 2) topPoint.y = bounds.max.y;
                    var top = Vertex(topPoint, Vector3.up, new Vector2(.5f, .83f));
                    var bottom = Vertex(center - Vector3.up * radii.y, Vector3.down, new Vector2(.5f, .98f));
                    const int sides = 6;
                    for (var row = 0; row < 2; row++)
                    for (var i = 0; i <= sides; i++)
                    {
                        var angle = i % sides * (2f * Mathf.PI / sides);
                        var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var latitude = row == 0 ? .43f : -.43f;
                        var crest = (i % 3 - 1) * .11f;
                        var point = center + turn * Vector3.Scale(radii, radial * .88f + Vector3.up * (latitude + crest));
                        var j = Vertex(point, turn * (radial + Vector3.up * latitude).normalized,
                            new Vector2(i / (float)sides, row == 0 ? .87f : .94f));
                        if (i == 0) continue;
                        if (row == 0)
                            leaves.AddRange(new[] { top, j, j - 1 });
                        else
                        {
                            var above = j - sides - 1;
                            leaves.AddRange(new[] { above - 1, above, j - 1, above, j, j - 1, bottom, j - 1, j });
                        }
                    }
                }
            }
            else
            {
                // Interleaved sprigs use the same photographed needle atlas and UV orientation
                // as the higher spruce LODs, without an unlit or separately tinted impostor.
                const int tiers = 6;
                const int branches = 5;
                for (var tier = 0; tier < tiers; tier++)
                for (var branch = 0; branch < branches; branch++)
                {
                    var t = tier / (float)(tiers - 1);
                    var angle = branch * (2f * Mathf.PI / branches) + tier * 2.399963f;
                    var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var side = Vector3.Cross(Vector3.up, direction);
                    var profile = Mathf.Lerp(1f, .19f, Mathf.Pow(t, .76f));
                    var reach = Mathf.Max(bounds.extents.x, bounds.extents.z) * profile;
                    var attach = basePoint + Vector3.up * (height * Mathf.Lerp(.28f, .96f, t));
                    var lift = Mathf.Lerp(-.73f, -.21f, t);
                    var tip = attach + direction * reach + Vector3.up * (reach * lift);
                    var width = reach * .60f;
                    var normal = (Vector3.up - direction * lift).normalized;
                    var i = Vertex(attach - side * width * .83f, normal, new Vector2(.004f, .024f));
                    Vertex(attach + Vector3.up * width * .24f, normal, new Vector2(.5f, .024f));
                    Vertex(attach + side * width * .83f, normal, new Vector2(.996f, .024f));
                    Vertex(tip - side * width - Vector3.up * width * .15f, normal, new Vector2(.004f, .747f));
                    Vertex(tip + Vector3.up * width * .21f, normal, new Vector2(.5f, .747f));
                    Vertex(tip + side * width - Vector3.up * width * .15f, normal, new Vector2(.996f, .747f));
                    leaves.AddRange(new[] { i, i + 3, i + 1, i + 1, i + 3, i + 4,
                        i + 1, i + 4, i + 2, i + 2, i + 4, i + 5 });
                }
                // A pair of crossed leader cards completes the silhouette above the top sprigs.
                for (var side = 0; side < 2; side++)
                {
                    var axis = side == 0 ? Vector3.right : Vector3.forward;
                    var bottom = basePoint + Vector3.up * height * .86f;
                    var i = Vertex(bottom - axis * trunkRadius, Vector3.up, new Vector2(.004f, .024f));
                    Vertex(bottom + axis * trunkRadius, Vector3.up, new Vector2(.996f, .024f));
                    Vertex(basePoint + Vector3.up * height, Vector3.up, new Vector2(.5f, .74f));
                    leaves.AddRange(new[] { i, i + 1, i + 2 });
                }
            }

            var mesh = LWAssets.MeshAsset(name);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(bark, 0);
            mesh.SetTriangles(leaves, 1);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
