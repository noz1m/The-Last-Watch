using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    internal static class ReserveGroundCover
    {
        private const string TextureFolder = "Assets/TheLastWatcher/Generated/Textures";
        private const int Grid = 512;

        public static void Apply(Terrain terrain, Transform[] towers, Transform camps, Transform roadside)
        {
            var data = terrain.terrainData;
            var width = data.alphamapWidth;
            var height = data.alphamapHeight;
            var alpha = data.GetAlphamaps(0, 0, width, height);
            var layers = data.terrainLayers;
            var grass = System.Array.FindIndex(layers, layer => layer.name == "TL_Grass");
            var litter = System.Array.FindIndex(layers, layer => layer.name == "TL_ForestFloor");
            var dirt = System.Array.FindIndex(layers, layer => layer.name == "TL_Dirt");
            var gravel = System.Array.FindIndex(layers, layer => layer.name == "TL_Gravel");
            var sand = System.Array.FindIndex(layers, layer => layer.name == "TL_Sand");
            if (new[] { grass, litter, dirt, gravel, sand }.Any(i => i < 0))
                throw new System.InvalidOperationException("Missing expected reserve terrain layers.");

            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                if (alpha[z,x,gravel] > .075f || alpha[z,x,sand] > .1f) continue;
                var forest = Mathf.SmoothStep(.09f, .72f, Mathf.PerlinNoise(x * .025f, z * .023f));
                var dry = Mathf.SmoothStep(.15f, .91f, Mathf.PerlinNoise(x * .077f + 13f, z * .081f));
                var cover = alpha[z,x,grass] * .54f * forest;
                alpha[z,x,grass] -= cover;
                alpha[z,x,litter] += cover * (1f - .26f * dry);
                alpha[z,x,dirt] += cover * .26f * dry;
            }
            data.SetAlphamaps(0, 0, alpha);
            data.SetDetailResolution(Grid, 16);
            var prototypes = new[] {
                Detail("GrassFine", 0, .26f, .58f, .24f, .57f, new Color(.30f,.44f,.20f), new Color(.5f,.49f,.265f)),
                Detail("GrassTall", 1, .25f, .63f, .49f, .91f, new Color(.30f,.40f,.21f), new Color(.51f,.47f,.24f)),
                Detail("Fern", 2, .50f, 1.00f, .31f, .71f, new Color(.24f,.41f,.22f), new Color(.37f,.43f,.20f)),
                Detail("ForestDebris", 3, .42f, .91f, .12f, .25f, new Color(.27f,.22f,.15f), new Color(.44f,.39f,.30f))
            };
            data.detailPrototypes = prototypes;
            var grids = prototypes.Select(_ => new int[Grid, Grid]).ToArray();
            var origin = terrain.GetPosition();
            var size = data.size;
            var locations = towers.Select(tower => tower.position).Concat(camps.Cast<Transform>().Select(camp => camp.position)).ToArray();
            var occupied = roadside.Cast<Transform>().Select(site => site.position).ToArray();
            var exclusions = camps.GetComponentsInChildren<Transform>().Where(item => item.name == "Tent" ||
                item.name == "Campfire" || item.name == "PicnicTable").Select(item => item.position).ToArray();

            for (var z = 0; z < Grid; z++)
            for (var x = 0; x < Grid; x++)
            {
                var u = (x + .5f) / Grid;
                var v = (z + .5f) / Grid;
                var xx = Mathf.FloorToInt(u * width);
                var zz = Mathf.FloorToInt(v * height);
                var p = origin + new Vector3(u * size.x, 0f, v * size.z);
                if (alpha[zz,xx,gravel] > .055f || alpha[zz,xx,sand] > .12f ||
                    occupied.Any(site => Mathf.Abs(site.x - p.x) < 47f && p.z < site.z + 5f && p.z > site.z - 71f) ||
                    towers.Any(tower => Flat(tower.position,p) < 17f * 17f) ||
                    exclusions.Any(item => Flat(item,p) < 4.9f * 4.9f)) continue;
                if (alpha[zz,xx,grass] + alpha[zz,xx,litter] < .55f || data.GetSteepness(u,v) > 29f) continue;
                var cluster = Mathf.PerlinNoise(x * .115f, z * .105f);
                var pockets = Mathf.PerlinNoise(x * .177f + 378f, z * .171f);
                var near = locations.Any(site => Flat(site,p) < 120f * 120f);
                if (cluster > (near ? .38f : .58f)) grids[0][z,x] = near ? 9 : 4;
                if (cluster > .58f && pockets < .53f) grids[1][z,x] = near ? 6 : 2;
                if (pockets > (near ? .61f : .70f)) grids[2][z,x] = 1;
                if (near && alpha[zz,xx,litter] > .28f && pockets < .45f) grids[3][z,x] = 1;
            }
            for (var i = 0; i < grids.Length; i++) data.SetDetailLayer(0, 0, i, grids[i]);
            terrain.detailObjectDistance = 56f;
            terrain.detailObjectDensity = .81f;
            terrain.drawTreesAndFoliage = true;
        }

        public static void Bake(Terrain terrain)
        {
            var data = terrain.terrainData;
            var allowed = ReserveVisualUpgrade.TerrainPlantingMask(terrain, true);
            var prototypes = data.detailPrototypes;
            var meadow = System.Array.FindIndex(prototypes, p => p.prototype && p.prototype.name == "Reserve_MeadowGrass");
            var tuft = System.Array.FindIndex(prototypes, p => p.prototype && p.prototype.name == "Forest_GrassTuft");
            var fern = System.Array.FindIndex(prototypes, p => p.prototype && p.prototype.name.Contains("fern_02"));
            var shrub = System.Array.FindIndex(prototypes, p => p.prototype && p.prototype.name.Contains("shrub_02"));
            if (meadow < 0 || tuft < 0 || fern < 0 || shrub < 0)
                throw new System.InvalidOperationException("The reserve grass, fern or shrub detail prototype is missing.");

            var width = data.detailWidth;
            var height = data.detailHeight;
            var detailMaps = new int[prototypes.Length][,];
            for (var i = 0; i < prototypes.Length; i++)
            {
                detailMaps[i] = data.GetDetailLayer(0, 0, width, height, i);
                if (prototypes[i].usePrototypeMesh) prototypes[i].useInstancing = true;
            }
            data.detailPrototypes = prototypes;
            var layers = data.terrainLayers;
            int Layer(string name) => System.Array.FindIndex(layers, layer => layer && layer.name == name);
            var grass = Layer("TL_Grass");
            var leaf = Layer("TL_LeafLitter");
            var floor = Layer("TL_ForestFloor");
            var soil = Layer("TL_Dirt");
            var stone = Layer("TL_Rock");
            if (grass < 0 || leaf < 0 || floor < 0 || soil < 0 || stone < 0)
                throw new System.InvalidOperationException("The terrain surface layers required for grass are missing.");
            var aw = data.alphamapWidth;
            var ah = data.alphamapHeight;
            var weights = data.GetAlphamaps(0, 0, aw, ah);
            var cover = new bool[height, width];
            var count = 0;
            long grassInstances = 0;
            for (var z = 0; z < height; z++)
            for (var x = 0; x < width; x++)
            {
                var u = (x + .5f) / width;
                var v = (z + .5f) / height;
                var ax = Mathf.Min(aw - 1, (int)(u * aw));
                var az = Mathf.Min(ah - 1, (int)(v * ah));
                var altitude = data.GetInterpolatedHeight(u, v);
                var slope = data.GetSteepness(u, v);
                var bareRock = altitude > 146f || slope > 38f || weights[az, ax, stone] > .64f;
                if (bareRock)
                {
                    foreach (var map in detailMaps) map[z, x] = 0;
                    continue;
                }
                if (!allowed[(int)(v * allowed.GetLength(0)), (int)(u * allowed.GetLength(1))]) continue;
                cover[z, x] = true;
                count++;
                var patch = Mathf.PerlinNoise(u * 63f + 11.2f, v * 63f + 8.8f);
                // Keep a budget per 2 m Terrain detail cell while filling the gaps between old patches.
                detailMaps[meadow][z, x] = Mathf.Clamp(detailMaps[meadow][z, x], 2, patch > .54f ? 5 : 3);
                detailMaps[tuft][z, x] = Mathf.Clamp(detailMaps[tuft][z, x], patch > .54f ? 1 : 0, 2);
                var hash = unchecked((uint)x * 0x9e3779b9u ^ (uint)z * 0x85ebca6bu);
                hash ^= hash >> 16;
                if ((hash & 15) == 0) detailMaps[fern][z, x] = Mathf.Max(1, detailMaps[fern][z, x]);
                if ((hash & 63) == 7) detailMaps[shrub][z, x] = Mathf.Max(1, detailMaps[shrub][z, x]);
                grassInstances += detailMaps[meadow][z, x] + detailMaps[tuft][z, x];
            }
            for (var i = 0; i < detailMaps.Length; i++)
                data.SetDetailLayer(0, 0, i, detailMaps[i]);

            // Project the same coverage into the terrain basemap. This provides continuously
            // mipmapped green cover beyond the last blades and retains the rock and path weights.
            for (var z = 0; z < ah; z++)
            for (var x = 0; x < aw; x++)
            {
                var u = (x + .5f) / aw;
                var v = (z + .5f) / ah;
                if (!cover[(int)(v * height), (int)(u * width)]) continue;
                var available = weights[z, x, floor] + weights[z, x, leaf] + weights[z, x, soil];
                if (available <= .001f) continue;
                var patch = Mathf.PerlinNoise(u * 81f + 8.4f, v * 81f + 3.7f);
                var target = (available + weights[z, x, grass]) * Mathf.Lerp(.48f, .81f, patch);
                var transfer = Mathf.Clamp(target - weights[z, x, grass], 0f, available);
                var remaining = 1f - transfer / available;
                weights[z, x, floor] *= remaining;
                weights[z, x, leaf] *= remaining;
                weights[z, x, soil] *= remaining;
                weights[z, x, grass] += transfer;
            }
            data.SetAlphamaps(0, 0, weights);
            terrain.detailObjectDistance = 54f;
            terrain.detailObjectDensity = .82f;
            data.RefreshPrototypes();
            terrain.Flush();
            EditorUtility.SetDirty(data);
            Debug.Log($"RESERVE GROUNDCOVER: {count} covered detail cells, {grassInstances} instanced grass tufts, 54 m mesh range plus terrain basemap.");
        }

        private static float Flat(Vector3 a, Vector3 b) => (new Vector2(a.x - b.x, a.z - b.z)).sqrMagnitude;

        private static DetailPrototype Detail(string name, int shape, float minWidth, float maxWidth, float minHeight,
            float maxHeight, Color healthy, Color dry)
        {
            var path = TextureFolder + "/Reserve_" + name + ".png";
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var random = new System.Random(1471 + shape * 77);
            void Stroke(Vector2 a, Vector2 b, float width, float tip, Color color)
            {
                for (var y = Mathf.Max(0, (int)(Mathf.Min(a.y,b.y) - width)); y <= Mathf.Min(n-1, b.y + width); y++)
                for (var x = Mathf.Max(0, (int)(Mathf.Min(a.x,b.x) - width)); x <= Mathf.Min(n-1, Mathf.Max(a.x,b.x) + width); x++)
                {
                    var p = new Vector2(x, y);
                    var t = Mathf.Clamp01(Vector2.Dot(p-a, b-a)/(b-a).sqrMagnitude);
                    if (Vector2.Distance(p, Vector2.Lerp(a,b,t)) < Mathf.Lerp(width,tip,t))
                        tex.SetPixel(x,y,color);
                }
            }
            var pixels = new Color[n*n];
            tex.SetPixels(pixels);
            if (shape <= 1)
            {
                for (var i = 0; i < 15; i++)
                {
                    float start = random.Next(19,46);
                    float end = Mathf.Clamp(start + random.Next(-24,25), 2, 61);
                    var color = Color.Lerp(new Color(.63f,.74f,.48f),new Color(.91f,.91f,.62f),(float)random.NextDouble());
                    Stroke(new Vector2(start, 1), new Vector2(end, random.Next(20,62)), shape == 0 ? 1.6f : 2.3f, .4f, color);
                }
            }
            else if (shape == 2)
            {
                foreach (var direction in new[] {-1, 1})
                for (var stem = 1; stem <= 3; stem++)
                {
                    var root = new Vector2(31,1);
                    var end = new Vector2(32 + direction * (9 + stem * 6), 56 - stem * 9);
                    Stroke(root,end,1.1f,.5f,new Color(.47f,.70f,.36f));
                    for (var leaf = 1; leaf < 9; leaf++)
                    {
                        var node = Vector2.Lerp(root,end,leaf / 9f);
                        var reach = 7f - .51f * leaf;
                        foreach (var half in new[] {-1, 1})
                            Stroke(node,node+new Vector2(half*reach,reach * .58f + 1f), 2.25f,.32f,new Color(.65f,.82f,.47f));
                    }
                }
            }
            else
            {
                Stroke(new Vector2(7,3),new Vector2(56,12),2.1f,.75f,new Color(.65f,.53f,.38f));
                Stroke(new Vector2(20,5),new Vector2(34,20),1.25f,.44f,new Color(.64f,.49f,.31f));
                for (var i = 0; i < 13; i++)
                {
                    var p = new Vector2(random.Next(5,58),random.Next(1,10));
                    Stroke(p,p+new Vector2(random.Next(-6,7),random.Next(3,9)), random.Next(1,4), .50f,
                        Color.Lerp(new Color(.69f,.47f,.22f),new Color(.84f,.78f,.69f),(float)random.NextDouble()));
                }
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var settings = (TextureImporter)AssetImporter.GetAtPath(path);
            settings.alphaIsTransparency = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.SaveAndReimport();
            return new DetailPrototype {
                prototypeTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path),
                minWidth = minWidth, maxWidth = maxWidth, minHeight = minHeight, maxHeight = maxHeight,
                healthyColor = healthy, dryColor = dry, noiseSpread = .26f, renderMode = DetailRenderMode.GrassBillboard
            };
        }
    }
}
