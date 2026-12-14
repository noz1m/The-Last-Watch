using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        private static void RefineRoadside()
        {
            var graphite = PaintedMetal("Roadside_WeatheredGraphite", new Color(.38f, .42f, .42f), .29f, .41f);
            var zinc = PaintedMetal("Roadside_AgedZinc", new Color(.66f, .67f, .61f), .37f, .38f);
            var fadedRed = PaintedMetal("Roadside_OxideRed", new Color(.60f, .27f, .21f), .32f, .18f);
            var pumpGlass = LWAssets.Mat("Roadside_SmokedGlazing", new Color(.13f, .18f, .19f), .82f, .23f);
            var led = LWAssets.Emissive("Roadside_PlasticDiffuser", new Color(.78f, .77f, .65f), .52f);
            var timber = LWAssets.Mat("Roadside_WeatheredCedar", new Color(.74f, .67f, .57f), .23f);
            var masonry = LWAssets.Mat("Roadside_WeatheredBrick", new Color(.64f, .50f, .43f), .18f);
            var mortar = LWAssets.Mat("Roadside_Foundation", new Color(.33f, .32f, .28f), .21f);
            ApplySurface(timber, PolyHaven + "wood_floor_worn/Diffuse.jpg", PolyHaven + "wood_floor_worn/nor_gl.jpg", .64f);
            var brick = new ReserveQualityUpgrade.Surface("brick_wall_001");
            ReserveQualityUpgrade.ApplySurface(masonry, brick, .68f, true, tint: Color.white);
            masonry.enableInstancing = true;
            ApplySurface(mortar, LWAssets.TexDir + "/Reserve_Surface_Masonry.png", LWAssets.TexDir + "/Reserve_Surface_Masonry_Normal.png", .39f);

            RefineEmergencyHall(graphite, zinc, masonry, mortar, pumpGlass, fadedRed);
            RefineFuelCanopy(graphite, zinc, fadedRed, pumpGlass, led);
            RefineMarket(graphite, zinc, mortar, pumpGlass);
            RefineMotel(timber, graphite, zinc, pumpGlass, led);
        }

        private static void RefineEmergencyHall(Material steel, Material zinc, Material brick, Material mortar, Material glass, Material red)
        {
            var hall = Find("Emergency apparatus hall with three bays");
            var detail = new MeshBuilder(6);
            foreach (var part in hall.Cast<Transform>())
            {
                if (part.name == "Apparatus bay pier")
                {
                    float x = part.localPosition.x;
                    var pier = LWProps.BayPier(Mathf.Sign(x), Mathf.Abs(x) > 15.5f);
                    part.localPosition = pier.center;
                    part.localScale = pier.size; // Keep the original unit BoxCollider aligned.
                }
                Vector3 size = part.localScale;
                var position = part.localPosition;
                switch (part.name)
                {
                    case "Rear wall":
                    case "Side wall":
                    case "Bay header":
                    case "Apparatus bay pier":
                        part.GetComponent<MeshRenderer>().enabled = false;
                        Box(detail, 2, position, size, part.localRotation, uvScale: 1f / 3f);
                        if (part.name == "Apparatus bay pier")
                        {
                            Box(detail, 3, new Vector3(position.x, .53f, 14.064f), new Vector3(size.x, 1.02f, .076f), uvScale: .45f);
                            Box(detail, 2, new Vector3(position.x, 1.12f, 14.073f), new Vector3(size.x, .18f, .095f), uvScale: .52f);
                        }
                        break;
                    case "Closed sectional garage door":
                        part.GetComponent<MeshRenderer>().sharedMaterial = zinc;
                        break;
                    case "Sectional panel seam":
                        part.GetComponent<MeshRenderer>().sharedMaterial = steel;
                        break;
                }
            }

            Box(detail, 0, new Vector3(0, 8.59f, 14.05f), new Vector3(56.4f, .34f, .20f));
            Box(detail, 0, new Vector3(0, 6.1f, 14.09f), new Vector3(55.9f, .13f, .14f));
            foreach (var x in new[] { -15.5f, 0f, 15.5f })
            {
                Box(detail, 0, new Vector3(x, 5.67f, 14.12f), new Vector3(9.38f, .28f, .20f));
                Box(detail, 1, new Vector3(x, 5.50f, 13.99f), new Vector3(9.22f, .10f, .09f));
                foreach (var side in new[] { -1f, 1f })
                {
                    Box(detail, 0, new Vector3(x + side * 4.58f, 2.83f, 13.90f), new Vector3(.20f, 5.66f, .27f));
                    Lathe(detail, 5, new Vector3(x + side * 4.99f, 0, 14.83f), Vector3.up, 12,
                        (0, .101f), (1.02f, .101f), (1.06f, .08f), (1.06f, 0));
                }
                // Close the gap between the sectional door and the lintel.
                Box(detail,0,new Vector3(x,5.535f,13.71f),new Vector3(9.1f,.47f,.19f));
                if (x < 0) continue;
                for (int j = -2; j <= 2; j++)
                {
                    var at = x + j * 1.52f;
                    Box(detail, 0, new Vector3(at, 3.16f, 13.574f), new Vector3(1.19f, .405f, .057f), bevel: .021f);
                    Box(detail, 4, new Vector3(at, 3.16f, 13.608f), new Vector3(1.075f, .32f, .020f));
                }
            }
            foreach (var x in new[] { -24.6f, 24.6f })
            {
                Box(detail, 0, new Vector3(x, 5.39f, 14.09f), new Vector3(.51f, .35f, .35f), bevel: .06f);
                Box(detail, 1, new Vector3(x, 5.23f, 14.24f), new Vector3(.36f, .09f, .11f));
                Beam(detail, 0, new Vector3(x - 1.18f, .28f, 14.075f), new Vector3(x - 1.18f, 7.64f, 14.075f), .032f, .04f);
                Box(detail, 1, new Vector3(x - 1.18f, 1.55f, 14.11f), new Vector3(.31f, .42f, .13f), bevel: .022f);
            }
            AddBuildingDetail(hall, detail, "EmergencyFacade", steel, zinc, brick, mortar, glass, red);
        }

        private static void RefineFuelCanopy(Material steel, Material zinc, Material red, Material glass, Material led)
        {
            var canopy = Find("Fuel canopy and two pump islands");
            ReplaceMaterial(canopy, "Flat steel canopy", zinc);
            ReplaceMaterial(canopy, "Red fascia", red);
            var detail = new MeshBuilder(5);
            Box(detail, 2, new Vector3(0, 5.36f, -8.57f), new Vector3(34.4f, .52f, .2f));
            foreach (var side in new[] { -1f, 1f })
            {
                Box(detail, 2, new Vector3(side * 17.12f, 5.36f, 0), new Vector3(.18f, .52f, 17.13f));
                Box(detail, 0, new Vector3(side * 17.16f, 5.09f, 0), new Vector3(.15f, .055f, 17.08f));
            }
            var lampPositions = new[] { -10.4f, -5.2f, 0, 5.2f, 10.4f };
            foreach (var row in new[] { -3.6f, 3.6f })
            {
                foreach (var x in lampPositions)
                {
                    Box(detail, 0, new Vector3(x, 5.14f, row + 1.77f), new Vector3(.89f, .105f, 1.49f));
                    Box(detail, 4, new Vector3(x, 5.073f, row + 1.77f), new Vector3(.70f, .036f, 1.27f));
                }
                foreach (var x in new[] { -10.4f, 10.4f })
                {
                    Box(detail, 0, new Vector3(x, .255f, row), new Vector3(.56f, .12f, .58f));
                    for (var i = 0; i < 4; i++)
                        Bolt(detail, 1, new Vector3(x + (i % 2 == 0 ? -.216f : .216f), .32f,
                            row + (i < 2 ? -.226f : .226f)), Vector3.up, .026f);
                }
                foreach (var x in new[] { -6.1f, 6.1f })
                {
                    Box(detail, 1, new Vector3(x, 1.29f, row + .35f), new Vector3(.735f, .56f, .055f), bevel: .022f);
                    Box(detail, 3, new Vector3(x, 1.36f, row + .385f), new Vector3(.417f, .175f, .024f), bevel: .01f);
                    Box(detail, 4, new Vector3(x, 1.36f, row + .401f), new Vector3(.263f, .045f, .014f));
                    for (int i = -1; i <= 1; i++)
                        Box(detail, i == 0 ? 2 : 0, new Vector3(x + i * .123f, 1.13f, row + .39f),
                            new Vector3(.079f, .057f, .035f), bevel: .01f);
                    Box(detail, 1, new Vector3(x, .40f, row + .351f), new Vector3(.46f, .22f, .035f));
                    Cable(detail, 0, .027f, new Vector3(x + .44f, 1.61f, row + .23f),
                        new Vector3(x + .59f, 1.39f, row + .35f), new Vector3(x + .70f, .54f, row + .37f),
                        new Vector3(x + .65f, .28f, row + .37f), new Vector3(x + .55f, .30f, row + .37f),
                        new Vector3(x + .46f, .73f, row + .34f));
                }
            }
            foreach (var part in canopy.Cast<Transform>())
            {
                if (part.name == "Fuel dispenser") part.GetComponent<MeshRenderer>().sharedMaterial = red;
                if (part.name.StartsWith("Fuel hose", StringComparison.Ordinal)) part.GetComponent<MeshRenderer>().enabled = false;
                if (part.name == "Pump top") part.GetComponent<MeshRenderer>().sharedMaterial = zinc;
            }
            AddBuildingDetail(canopy, detail, "FuelCanopy", steel, zinc, red, glass, led);
        }

        private static void RefineMarket(Material steel, Material zinc, Material baseStone, Material glass)
        {
            var shop = Find("Convenience store");
            ReplaceMaterial(shop, "Retail shell", steel);
            ReplaceMaterial(shop, "Parapet cap", zinc);
            foreach (var old in shop.Cast<Transform>().Where(node => node.name is "Storefront glazing" or "Entrance door pane"))
                old.GetComponent<MeshRenderer>().sharedMaterial = glass;

            var detail = new MeshBuilder(3);
            Box(detail, 2, new Vector3(0, .32f, 8.06f), new Vector3(46.95f, .59f, .143f), uvScale: .60f);
            Box(detail, 0, new Vector3(0, 3.38f, 8.11f), new Vector3(46.95f, .15f, .16f));
            Box(detail, 0, new Vector3(0, .64f, 8.16f), new Vector3(46.95f, .067f, .14f));
            for (int i = -46; i <= 46; i++)
                Box(detail, 1, new Vector3(i * .5f, 4.04f, 8.026f), new Vector3(.034f, .70f, .055f));
            for (int i = -4; i <= 4; i++)
            {
                if (i == 0) continue;
                var x = i * 4.75f;
                foreach (float inset in new[] { -2.245f, 0, 2.245f })
                    Box(detail, 0, new Vector3(x + inset, 1.92f, 8.156f), new Vector3(.085f, 2.54f, .122f));
                Box(detail, 0, new Vector3(x, 2.69f, 8.145f), new Vector3(4.56f, .056f, .104f));
            }
            foreach (var side in new[] { -1f, 1f })
            {
                Box(detail, 1, new Vector3(side * .19f, 1.3f, 8.22f), new Vector3(.06f, .51f, .093f), bevel: .019f);
                Box(detail, 0, new Vector3(side * 1.62f, 1.48f, 8.13f), new Vector3(.115f, 2.91f, .183f));
            }
            AddBuildingDetail(shop, detail, "MarketFacade", steel, zinc, baseStone);
        }

        private static void RefineMotel(Material timber, Material steel, Material zinc, Material glass, Material led)
        {
            var motel = Find("Three motel wings");
            var details = new MeshBuilder(5);
            foreach (var node in motel.Cast<Transform>())
            {
                if (node.name.EndsWith("two-story room wing", StringComparison.Ordinal))
                {
                    node.GetComponent<MeshRenderer>().enabled = false;
                    var position = node.localPosition;
                    var size = node.localScale;
                    Box(details, 0, position, size, uvScale: .60f);
                    AddMotelBattens(details, position, size);
                }
                else if (node.name.EndsWith("roof overhang", StringComparison.Ordinal))
                    node.GetComponent<MeshRenderer>().sharedMaterial = steel;
                else if (node.name.EndsWith("courtyard entrance", StringComparison.Ordinal))
                {
                    ReplaceMaterial(node, "Individual room door", steel);
                    ReplaceMaterial(node, "Room window", glass);
                    ReplaceMaterial(node, "Window mullion", zinc);
                    void Trim(int material, float x, float y, float depth, float width, float height, float thickness) =>
                        Box(details, material, node.localPosition + node.localRotation * new Vector3(x, y, depth),
                            new Vector3(width, height, thickness), node.localRotation);
                    foreach (float dx in new[] { -1.38f, 1.38f })
                        Trim(1, 1.45f + dx, 1.4f, .146f, .10f, 1.34f, .10f);
                    Trim(1, 1.45f, 2.033f, .143f, 2.83f, .085f, .13f);
                    Trim(2, 1.45f, .768f, .175f, 2.92f, .095f, .16f);
                    Trim(2, 1.45f, 1.4f, .148f, 2.67f, .033f, .073f);
                    foreach (float dx in new[] { -.619f, .619f })
                        Trim(0, -1.06f + dx, 1.03f, .076f, .087f, 2.07f, .11f);
                    Trim(0, -1.06f, 2.059f, .073f, 1.32f, .087f, .11f);
                    Trim(2, -.633f, 1.03f, .091f, .11f, .045f, .098f);
                    Trim(1, -2.13f, 2.22f, .161f, .38f, .067f, .28f);
                    Trim(4, -2.13f, 2.11f, .246f, .225f, .105f, .019f);
                }
            }

            var sign = Find("Classic roadside motel sign");
            ReplaceMaterial(sign, "Motel blade", steel);
            ReplaceMaterial(sign, "Vacancy marquee", AssetDatabase.LoadAssetAtPath<Material>(LWAssets.MatDir + "/Roadside_OxideRed.mat"));
            var signMesh = new MeshBuilder(2);
            foreach (float signSide in new[] { -1f, 1f })
            {
                Box(signMesh, 1, new Vector3(0, 6.13f + signSide * 1.515f, .305f), new Vector3(8.27f, .064f, .093f));
                Box(signMesh, 1, new Vector3(signSide * 4.098f, 6.13f, .305f), new Vector3(.064f, 3.04f, .093f));
                Box(signMesh, 0, new Vector3(signSide * 1.87f, 5.32f, -.325f), new Vector3(.24f, 1.46f, .08f));
            }
            InstallMesh(sign, "Weathered metal sign surround", SaveMesh(signMesh, "ReserveHardware_MotelSign"), steel, zinc);
            AddBuildingDetail(motel, details, "CedarMotel", timber, steel, zinc, glass, led);
        }

        private static void AddMotelBattens(MeshBuilder details, Vector3 center, Vector3 size)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var y = center.y - size.y * .5f;
                Box(details, 1, new Vector3(center.x, y + .20f, center.z + side * size.z * .5f),
                    new Vector3(size.x + .04f, .38f, .088f));
                Box(details, 1, new Vector3(center.x + side * size.x * .5f, y + .20f, center.z),
                    new Vector3(.088f, .38f, size.z + .04f));
                // Exposed ends receive vertical battens. The room doors and window bays remain clear.
                if (size.x < size.z && side == 1f)
                {
                    for (float x = -size.x * .5f + .26f; x < size.x * .5f; x += .45f)
                        Box(details, 0, new Vector3(center.x + x, center.y, center.z + size.z * .5f + .03f),
                            new Vector3(.048f, size.y - .5f, .09f), uvScale: .58f);
                }
                if (size.x >= size.z && side == -1f)
                {
                    for (float x = -size.x * .5f + .28f; x < size.x * .5f; x += .53f)
                        Box(details, 0, new Vector3(center.x + x, center.y, center.z - size.z * .5f - .03f),
                            new Vector3(.048f, size.y - .5f, .09f), uvScale: .58f);
                }
            }
        }

        private static void ReplaceMaterial(Transform parent, string name, Material material)
        {
            var mesh = parent.Find(name);
            if (mesh && material) mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void AddBuildingDetail(Transform root, MeshBuilder detail, string name, params Material[] materials)
        {
            var renderer = InstallMesh(root, "Roadside architectural details", SaveMesh(detail, "ReserveHardware_" + name), materials);
            if (!root.TryGetComponent<LODGroup>(out var group)) return;
            var levels = group.GetLODs();
            levels[0].renderers = levels[0].renderers.Where(item => item && item.enabled && item != renderer).Append(renderer).ToArray();
            group.SetLODs(levels);
            group.RecalculateBounds();
            Debug.Log($"Roadside · {name} · {renderer.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3} detail triangles · {levels.Length} LODs");
        }

        internal static void ClearWindowPanes(Transform tower)
        {
            var paper = tower.Find("Modeled dispatch interior")?.GetComponentsInChildren<MeshFilter>()
                .SingleOrDefault(filter => filter.name.StartsWith("Storage Paper", StringComparison.Ordinal));
            if (!paper || !paper.sharedMesh) return;
            var removed = ClearPaperAtGlass(tower, paper);
            Debug.Log($"Dispatch window cleanup · {tower.name} · {removed} glass overlays removed");
        }

        private static int ClearPaperAtGlass(Transform tower, MeshFilter filter)
        {
            const string paperMesh = LWAssets.MeshDir + "/ReserveHardware_DispatchPaper.asset";
            var source = filter.sharedMesh;
            if (AssetDatabase.GetAssetPath(source) == paperMesh) return 0;
            var vertices = source.vertices;
            var triangles = source.GetTriangles(0);
            var meshToRoom = tower.worldToLocalMatrix * filter.transform.localToWorldMatrix;

            // The imported interior combines desk papers and window notices in one mesh.
            // Weld coincident positions so UV and normal seams do not split a sheet.
            var welded = new Dictionary<Vector3Int, int>();
            var parents = Enumerable.Range(0, vertices.Length).ToArray();
            for (int index = 0; index < vertices.Length; index++)
            {
                var point = vertices[index] * 10000f;
                var key = Vector3Int.RoundToInt(point);
                if (welded.TryGetValue(key, out var first)) parents[index] = first;
                else welded.Add(key, index);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var parent = Root(triangles[i]);
                parents[Root(triangles[i + 1])] = parent;
                parents[Root(triangles[i + 2])] = parent;
            }

            var shapes = new Dictionary<int, Bounds>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int parent = Root(i);
                var point = meshToRoom.MultiplyPoint3x4(vertices[i]);
                if (shapes.TryGetValue(parent, out var bounds)) bounds.Encapsulate(point);
                else bounds = new Bounds(point, Vector3.zero);
                shapes[parent] = bounds;
            }

            var excluded = new HashSet<int>();
            foreach (var item in shapes)
            {
                var box = item.Value;
                var center = box.center;
                var size = box.size;
                bool UprightPane(float fixedAxis, float width, float span) =>
                    Mathf.Abs(fixedAxis) > 4.54f && Mathf.Abs(fixedAxis) < 5.06f && width < .057f && Mathf.Abs(span) < 3.5f;
                if (box.min.y > .86f && box.max.y < 3.29f && size.y < .72f &&
                    (UprightPane(center.x, size.x, center.z) || UprightPane(center.z, size.z, center.x)))
                    excluded.Add(item.Key);
            }
            if (excluded.Count == 0) return 0;

            var indices = new List<int>(triangles.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (excluded.Contains(Root(triangles[i]))) continue;
                indices.Add(triangles[i]);
                indices.Add(triangles[i + 1]);
                indices.Add(triangles[i + 2]);
            }
            var cleaned = AssetDatabase.LoadAssetAtPath<Mesh>(paperMesh);
            if (!cleaned)
            {
                cleaned = Object.Instantiate(source);
                cleaned.name = "Dispatch papers with clear glass";
                cleaned.SetTriangles(indices, 0);
                AssetDatabase.CreateAsset(cleaned, paperMesh);
            }
            filter.sharedMesh = cleaned;
            return excluded.Count;

            int Root(int index)
            {
                while (parents[index] != index)
                {
                    parents[index] = parents[parents[index]];
                    index = parents[index];
                }
                return index;
            }
        }
    }
}
