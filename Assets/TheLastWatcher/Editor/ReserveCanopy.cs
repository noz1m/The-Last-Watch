using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    internal static class ReserveCanopy
    {
        public static Mesh Spruce(string name, int variant, int lod)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var colors = new List<Color>();
            var bark = new List<int>();
            var foliage = new List<int>();
            var random = new System.Random(718 + variant * 67);
            const float height = 12.5f;
            float Next() => (float)random.NextDouble();
            Vector3 Stem(float t) => new Vector3(.18f * t * t, t * height, -.12f * t);
            int Vertex(Vector3 point, Vector2 tex, float shade)
            {
                vertices.Add(point);
                uv.Add(tex);
                colors.Add(new Color(shade, shade, shade, 1f));
                return vertices.Count - 1;
            }

            var sides = lod == 0 ? 10 : 6;
            var trunkHeights = new[] { -.025f, .018f, .14f, .39f, .72f, .97f };
            var trunkWidths = new[] { .50f, .36f, .30f, .218f, .115f, .018f };
            // Bark V grows with height divided by the local circumference, so the texture keeps a square aspect on the
            // tapering trunk (previously V was plain height, which squeezed the bark into vertical streaks near the top).
            const float barkRepeatsAround = 2f;
            var trunkV = new float[trunkHeights.Length];
            for (var row = 1; row < trunkV.Length; row++)
            {
                var circumference = Mathf.Max(.5f, 2f * Mathf.PI * (trunkWidths[row - 1] + trunkWidths[row]) * .5f);
                trunkV[row] = trunkV[row - 1] + (trunkHeights[row] - trunkHeights[row - 1]) * height * barkRepeatsAround / circumference;
            }
            for (var row = 0; row < trunkHeights.Length; row++)
            for (var i = 0; i <= sides; i++)
            {
                var angle = i * Mathf.PI * 2f / sides;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var flare = 1f + Mathf.Cos(i * Mathf.PI) * (row < 2 ? .23f : .075f);
                var index = Vertex(Stem(trunkHeights[row]) + radial * trunkWidths[row] * flare,
                    lod == 2 ? new Vector2(.5f,.94f) : new Vector2(i / (float)sides * barkRepeatsAround, trunkV[row]), .60f);
                if (row > 0 && i > 0)
                {
                    var below = index - sides - 1;
                    (lod == 2 ? foliage : bark).AddRange(new[] { below - 1, index - 1, below, below, index - 1, index });
                }
            }

            var tiers = lod == 0 ? 13 : lod == 1 ? 9 : 6;
            for (var tier = 0; tier < tiers; tier++)
            {
                var t = tier / (float)(tiers - 1);
                var reach = Mathf.Lerp(2.94f + variant * .15f, .58f, Mathf.Pow(t, .77f));
                var branches = lod == 0 ? 9 : lod == 1 ? 6 : 5;
                for (var branch = 0; branch < branches; branch++)
                {
                    var angle = branch * Mathf.PI * 2f / branches + tier * 2.399963f + (Next() - .5f) * .42f;
                    var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var across = Vector3.Cross(Vector3.up, direction);
                    var length = reach * Mathf.Lerp(.76f, 1.24f, Next());
                    var width = length * Mathf.Lerp(.42f,.59f,Next());
                    var y = Mathf.Lerp(.225f + variant*.009f,.952f,t) + (Next()-.5f) * .033f;
                    var start = Stem(y) - direction * length * .22f + Vector3.up * length * .24f;
                    var rows = lod == 0 ? 3 : lod == 1 ? 2 : 1;
                    var first = vertices.Count;
                    for (var row = 0; row <= rows; row++)
                    {
                        var progress = row / (float)rows;
                        var droop = Mathf.Sin(progress * Mathf.PI) * .23f - progress * progress * Mathf.Lerp(.61f,.19f,Mathf.Pow(t,9f));
                        var center = start + direction * progress * length * 1.31f + Vector3.up * droop * length;
                        var acrossBough = across * width * Mathf.Lerp(.72f,1.09f,progress);
                        var atlasY = Mathf.Lerp(.024f,.747f,progress);
                        var shade = Mathf.Lerp(.72f,.99f,progress);
                        Vertex(center - acrossBough - Vector3.up * width * .23f, new Vector2(.004f, atlasY), shade*.88f);
                        Vertex(center + Vector3.up * width * .16f, new Vector2(.5f, atlasY), shade);
                        Vertex(center + acrossBough - Vector3.up * width * .28f, new Vector2(.996f, atlasY), shade*.89f);
                        if (row == 0) continue;
                        var n = first + row * 3;
                        foliage.AddRange(new[] { n-3,n,n-2, n-2,n,n+1, n-2,n+1,n-1, n-1,n+1,n+2 });
                    }
                }
            }

            // A few textured, tapered sprays cover the terminal shoot. The solid atlas
            // band belongs to rounded canopy volumes, and turns a pointed mesh into a shiny cone.
            for (var side = 0; side < 4; side++)
            {
                var angle = side * Mathf.PI * .5f + variant * .32f;
                var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var cross = Vector3.Cross(Vector3.up, radial);
                var root = Stem(.949f - (side % 2) * .012f);
                var bend = Stem(.976f) + radial * .088f;
                var tip = Stem(side == 0 ? 1.013f : .998f) + radial * (side == 0 ? .018f : .17f);
                var first = Vertex(root - cross * .102f, new Vector2(.004f, .024f), .72f);
                Vertex(root + cross * .096f, new Vector2(.996f, .024f), .72f);
                Vertex(bend - cross * .126f, new Vector2(.004f, .43f), .87f);
                Vertex(bend + cross * .126f, new Vector2(.996f, .43f), .87f);
                Vertex(tip - cross * .022f, new Vector2(.29f, .744f), .98f);
                Vertex(tip + cross * .022f, new Vector2(.71f, .744f), .98f);
                foliage.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3,
                    first + 2, first + 4, first + 3, first + 3, first + 4, first + 5 });
            }

            var mesh = LWAssets.MeshAsset(name);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.subMeshCount = lod == 2 ? 1 : 2;
            if (lod != 2) mesh.SetTriangles(bark, 0);
            mesh.SetTriangles(foliage, lod == 2 ? 0 : 1);
            mesh.RecalculateNormals();
            if (lod < 2) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh Build(string name, int species, bool proxy, bool includeProxyTrunk = false)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new[] { new List<int>(), new List<int>() };
            var rng = new System.Random(412 + species * 743);
            float Random() => (float)rng.NextDouble();

            void Segment(Vector3 a, Vector3 b, float lower, float upper)
            {
                var axis = (b - a).normalized;
                var right = Vector3.Cross(axis, Vector3.forward).normalized;
                var other = Vector3.Cross(axis, right);
                var start = vertices.Count;
                const int sides = 7;
                for (var i = 0; i <= sides; i++)
                {
                    var angle = 2 * Mathf.PI * i / sides;
                    var normal = right * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                    vertices.Add(a + normal * lower);
                    vertices.Add(b + normal * upper);
                    normals.Add(normal);
                    normals.Add(normal);
                    uv.Add(new Vector2(i / (float)sides, a.y));
                    uv.Add(new Vector2(i / (float)sides, b.y));
                    if (i == sides) continue;
                    var j = start + i * 2;
                    triangles[0].AddRange(new[] { j, j + 2, j + 1, j + 1, j + 2, j + 3 });
                }
            }

            void Crown(Vector3 center, Vector3 radius, float turn, int sides, int rings)
            {
                var start = vertices.Count;
                var rotation = Quaternion.Euler(0, turn, 0);
                var seed = Random() * 20f;
                for (var row = 0; row <= rings; row++)
                for (var i = 0; i <= sides; i++)
                {
                    var angle = 2 * Mathf.PI * (i % sides) / sides;
                    var latitude = Mathf.PI * row / rings;
                    var normal = new Vector3(Mathf.Sin(latitude) * Mathf.Cos(angle), Mathf.Cos(latitude), Mathf.Sin(latitude) * Mathf.Sin(angle));
                    var roughness = 1f + .19f * Mathf.Sin(seed + angle * 3f + latitude * 4f) * Mathf.Sin(latitude);
                    vertices.Add(center + rotation * Vector3.Scale(radius, normal * roughness));
                    normals.Add(rotation * new Vector3(normal.x / radius.x, normal.y / radius.y, normal.z / radius.z).normalized);
                    uv.Add(new Vector2(i / (float)sides, .82f + .16f * row / rings));
                    if (row == rings || i == sides) continue;
                    var j = start + row * (sides + 1) + i;
                    if (row > 0) triangles[1].AddRange(new[] { j, j + 1, j + sides + 1 });
                    if (row < rings - 1) triangles[1].AddRange(new[] { j + 1, j + sides + 2, j + sides + 1 });
                }
            }

            void Spray(Vector3 start, Vector3 direction, float reach, float lift, float width)
            {
                var side = Vector3.Cross(Vector3.up, direction);
                var a = vertices.Count;
                vertices.Add(start - side * width);
                vertices.Add(start + side * width);
                vertices.Add(start + direction * reach - side * width + Vector3.up * lift);
                vertices.Add(start + direction * reach + side * width + Vector3.up * lift);
                for (var i = 0; i < 4; ++i) normals.Add((Vector3.up - direction * lift / reach).normalized);
                uv.Add(new Vector2(.004f,.024f));
                uv.Add(new Vector2(.996f,.024f));
                uv.Add(new Vector2(.004f,.747f));
                uv.Add(new Vector2(.996f,.747f));
                triangles[1].AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            }

            var conifer = species < 2;
            var height = species == 2 ? 10.7f : 12.4f;
            var tilt = new Vector3(.17f + Random() * .37f, 0, -.28f + Random() * .55f);
            Vector3 Stem(float fraction) => height * fraction * Vector3.up + tilt * (fraction * fraction);
            var hasTrunk = !proxy || includeProxyTrunk;
            if (hasTrunk)
            {
                var radius = species == 3 ? .52f : species == 2 ? .18f : .30f;
                Segment(Vector3.down * .35f, Stem(.36f), radius * 1.3f, radius * .72f);
                Segment(Stem(.36f), Stem(.72f), radius * .72f, radius * .4f);
                Segment(Stem(.72f), Stem(.97f), radius * .4f, .035f);
            }
            var tiers = conifer ? (proxy ? 4 : 7) : (proxy ? 2 : 3);
            for (var tier = 0; tier < tiers; tier++)
            {
                float level = tier / (float)(tiers - 1);
                float y = conifer ? Mathf.Lerp(species == 0 ? .28f : .43f, .92f, level) : Mathf.Lerp(.61f, .86f, level);
                var reach = conifer ? Mathf.Lerp(species == 0 ? 2.8f : 3.0f, .55f, Mathf.Pow(level, .82f)) : Mathf.Lerp(species == 3 ? 2.25f : 1.65f, .85f, level);
                if (conifer && !proxy)
                    Crown(Stem(y) - Vector3.up * .13f, new Vector3(reach * .55f, .40f + reach * .27f, reach * .47f),
                        tier * 29, 7, 4);
                int branches = proxy ? 3 : 5;
                for (var branch = 0; branch < branches; branch++)
                {
                    var angle = branch * 360f / branches + tier * 37f + Random() * 20f;
                    var direction = Quaternion.Euler(0, angle, 0) * Vector3.right;
                    var width = reach * Mathf.Lerp(.76f, 1.15f, Random());
                    var center = Stem(y) + direction * width * .59f + Vector3.up * (Random() - .5f) * .65f;
                    if (!proxy && tier < tiers - 1)
                        Segment(Stem(y - (conifer ? .018f : .15f)), center + direction * width * .28f, .026f + width * .029f, .013f);
                    var foliage = conifer ? new Vector3(width * .59f, width * .33f + .24f, width * .42f + .04f)
                        : new Vector3(width * .64f + .45f, width * .45f + .74f, width * .59f + .42f);
                    if (conifer)
                    {
                        Spray(Stem(y) - direction * width * .1f, direction, width * 1.40f, -(.30f + .22f * Random()) * width, width * .51f);
                        Spray(Stem(y) - direction * width * .08f, direction, width * 1.34f, (.32f + .27f * Random()) * width, width * .48f);
                        if (!proxy)
                        {
                            var branchTurn = Quaternion.Euler(0, 28f, 0) * direction;
                            Spray(Stem(y) + direction * width * .18f, branchTurn, width * .83f, .26f * width, width * .42f);
                        }
                    }
                    else
                    {
                        Crown(center, foliage, angle, proxy ? 6 : 8, proxy ? 3 : 5);
                        if (!proxy && tier < tiers - 2)
                            Crown(center + direction * width * .41f + Vector3.down * .24f, foliage * .64f, angle + 18f, 6, 4);
                    }
                }
            }
            if (conifer)
            {
                Crown(Stem(.935f), new Vector3(.29f, .42f, .25f), 30, 6, 4);
                Spray(Stem(.932f), new Vector3(.6f,0,.8f), .78f, .83f, .50f);
                Spray(Stem(.945f), new Vector3(-.8f,0,.6f), .58f, .50f, .36f);
            }
            else Crown(Stem(.935f) + tilt * .32f, new Vector3(.91f,.92f,.78f), 30, proxy ? 5 : 7, 4);

            var mesh = LWAssets.MeshAsset(name);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = hasTrunk ? 2 : 1;
            if (hasTrunk) mesh.SetTriangles(triangles[0], 0);
            mesh.SetTriangles(triangles[1], hasTrunk ? 1 : 0);
            if (hasTrunk) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
