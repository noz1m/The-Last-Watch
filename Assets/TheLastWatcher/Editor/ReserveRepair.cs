using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReserveRepair
{
    const string Scene = "Assets/Scenes/LastWatchPrototype.unity";
    static Terrain Open()
    {
        EditorSceneManager.OpenScene(Scene);
        return Terrain.activeTerrain;
    }
    [MenuItem("Tools/The Last Watch/Check reserve crossings and shorelines")]
    public static void Validate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var terrain = Open();
        Physics.SyncTransforms();
        ValidateBridges();
        var data = terrain.terrainData;
        int n = data.detailResolution;
        var water = Wet(terrain, 3);
        for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
        {
            var counts = data.GetDetailLayer(0, 0, n, n, layer);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    if (water[z, x] && counts[z, x] != 0)
                        throw new Exception($"Submerged foliage in layer {layer} at {x}, {z}");
        }

        var boulder = Array.FindIndex(data.treePrototypes, item => item.prefab.name == "Rock_Boulder");
        var mast = At("RadioMast").position;
        foreach (var tree in data.treeInstances)
        {
            if (tree.prototypeIndex == boulder) continue;
            int x = Mathf.Clamp((int)(tree.position.x * n), 0, n - 1);
            int z = Mathf.Clamp((int)(tree.position.z * n), 0, n - 1);
            var p = terrain.GetPosition() + Vector3.Scale(tree.position, data.size);
            if (water[z, x] || new Vector2(p.x - mast.x, p.z - mast.z).sqrMagnitude < 100)
                throw new Exception("Tree intersects water or radio mast at " + p);
        }
        Debug.Log("PASS reserve vegetation");
    }

    static Transform[] Bridges => GameObject.Find("Bridges").transform.Cast<Transform>()
        .Where(b => b.name.StartsWith("Bridge_") || b.name.StartsWith("Footbridge_")).ToArray();

    static void ValidateBridges()
    {
        if (Bridges.Length != 5) throw new Exception("Expected five crossings");
        foreach (var b in Bridges)
        {
            float half = b.Find("Deck").localScale.z * .5f;
            float worst = 0;
            foreach (float lane in new[] { -.95f, 0, .95f })
            {
                float last = 0;
                for (int i = 0; i <= (half + 9) * 8; i++)
                {
                    var p = b.position + b.forward * (i * .25f - half - 9) + b.right * lane;
                    if (!Physics.Raycast(p + Vector3.up * 6, Vector3.down, out var h, 12, -1, QueryTriggerInteraction.Ignore))
                        throw new Exception("Gap " + p);
                    if (i > 0) worst = Mathf.Max(worst, Mathf.Abs(h.point.y - last));
                    last = h.point.y;
                    if (lane == 0 && Physics.CheckBox(h.point + Vector3.up * 1.35f, new Vector3(1.15f, 1.1f, .1f), b.rotation, -1, QueryTriggerInteraction.Ignore))
                        throw new Exception("Blocked " + p);
                }
            }
            Debug.Log($"PASS {b.name} max rise per 25cm {worst}");
            if (worst > .16f) throw new Exception("Step " + b.name);
        }
    }
    static Transform At(string name) => GameObject.Find(name).transform;
    static readonly string[] Bodies = { "Lake_NorthLake", "Lake_ForestLake", "River_North", "River_South" };
    // Rasterize the actual shorelines in terrain detail space, including bends and inlet overlaps.
    internal static bool[,] Wet(Terrain t, int pad)
    {
        var d = t.terrainData;
        int n = d.detailResolution;
        var mask = new bool[n, n];
        foreach (var id in Bodies)
        {
            var f = At(id).GetComponent<MeshFilter>();
            var m = f.sharedMesh;
            var v = m.vertices.Select(p => f.transform.TransformPoint(p) - t.GetPosition())
                .Select(p => new Vector2(p.x * n / d.size.x, p.z * n / d.size.z)).ToArray();
            var ix = m.triangles;
            for (int i = 0; i < ix.Length; i += 3)
            {
                var a = v[ix[i]]; var b = v[ix[i + 1]]; var c = v[ix[i + 2]];
                var lo = Vector2Int.FloorToInt(Vector2.Min(a, Vector2.Min(b, c)));
                var hi = Vector2Int.CeilToInt(Vector2.Max(a, Vector2.Max(b, c)));
                float Cross(Vector2 u, Vector2 w) => u.x * w.y - u.y * w.x;
                for (int z = Math.Max(0, lo.y); z < Math.Min(n, hi.y); z++)
                    for (int x = Math.Max(0, lo.x); x < Math.Min(n, hi.x); x++)
                    {
                        var p = new Vector2(x + .5f, z + .5f);
                        var u = Cross(b - a, p - a); var w = Cross(c - b, p - b); var h = Cross(a - c, p - c);
                        if ((u >= 0 && w >= 0 && h >= 0) || (u <= 0 && w <= 0 && h <= 0)) mask[z, x] = true;
                    }
            }
        }
        var expanded = (bool[,])mask.Clone();
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                if (mask[z, x])
                    for (int j = Math.Max(0, z - pad); j <= Math.Min(n - 1, z + pad); j++)
                        for (int i = Math.Max(0, x - pad); i <= Math.Min(n - 1, x + pad); i++)
                            expanded[j, i] = true;
        return expanded;
    }

}
