using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    internal class LWSettings
    {
        public int size = 4096;            // метров по X и Z
        public float height = 600f;        // максимальная высота рельефа, м
        public int heightmapResolution = 2049;
        public int seed = 1337;
        public float treeDensity = 1f;
        public bool compactReserve;
        public bool trees = true;
        public bool props = true;
        public bool water = true;
    }

    internal class SampledPath
    {
        public string name;
        public bool isRoad;
        public float width;
        public readonly List<Vector2> p = new List<Vector2>();  // нормализованные точки (шаг ~2 м)
        public float[] target;                                   // высота полотна (норм.), только для дорог
    }

    internal class SampledRiver
    {
        public LWLayout.RiverDef def;
        public readonly List<Vector2> p = new List<Vector2>();
        public float[] bed;   // норм. высота дна
        public float WaterN(int i) { return bed[i] + def.depth * 0.75f / _h; }
        public float _h;
    }

    internal struct Crossing
    {
        public Vector2 pos;      // норм.
        public Vector2 dir;      // направление пути (норм., единичный)
        public bool isRoad;
        public float pathWidth;
        public float riverWidth;
        public float deckN;      // высота настила для дорог (норм.)
        public string pathName, riverName;
    }

    /// <summary>Генерация рельефа, текстурирования, рек, озёр и деревьев.</summary>
    internal class LWTerrain
    {
        public readonly LWSettings s;
        public readonly int res, aRes;
        public readonly float S, H;
        public readonly float[,] h;          // [z, x] нормализованная высота
        public float SeaN { get { return 0.03f; } }
        public const float SnowN = 0.50f, TreeLineN = 0.42f;

        public Vector2 northTower, southTower;
        public float[] lakeWaterN;
        public readonly List<SampledPath> roads = new List<SampledPath>();
        public readonly List<SampledPath> trails = new List<SampledPath>();
        public readonly List<SampledRiver> rivers = new List<SampledRiver>();
        public readonly List<Crossing> crossings = new List<Crossing>();
        public readonly List<KeyValuePair<Vector2, float>> gravelSpots = new List<KeyValuePair<Vector2, float>>(); // норм. позиция, радиус м

        // маски в разрешении альфамапы
        float[,] _roadA, _trailA, _gravelA, _bankA, _clearA;

        readonly Vector2[] _off = new Vector2[16];
        readonly System.Random _rnd;

        public LWTerrain(LWSettings settings)
        {
            s = settings;
            res = settings.heightmapResolution;
            aRes = res - 1;
            S = settings.size;
            H = settings.height;
            h = new float[res, res];
            _rnd = new System.Random(settings.seed);
            for (int i = 0; i < _off.Length; i++) _off[i] = new Vector2((float)_rnd.NextDouble() * 1000f, (float)_rnd.NextDouble() * 1000f);
            _roadA = new float[aRes, aRes];
            _trailA = new float[aRes, aRes];
            _gravelA = new float[aRes, aRes];
            _bankA = new float[aRes, aRes];
            _clearA = new float[aRes, aRes];
        }

        // ================================================================== noise helpers

        float Perlin(float x, float y, int o) { return Mathf.PerlinNoise(x + _off[o].x, y + _off[o].y); }

        float Fbm(float x, float y, int oct, int o)
        {
            float sum = 0, amp = 0.5f, norm = 0, f = 1;
            for (int i = 0; i < oct; i++) { sum += amp * Perlin(x * f, y * f, o); norm += amp; amp *= 0.5f; f *= 2.03f; }
            return sum / norm;
        }

        float Ridged(float x, float y, int oct, int o)
        {
            float sum = 0, amp = 0.5f, norm = 0, f = 1;
            for (int i = 0; i < oct; i++)
            {
                float n = 1f - Mathf.Abs(Perlin(x * f, y * f, o) * 2f - 1f);
                sum += amp * n * n; norm += amp; amp *= 0.5f; f *= 2.1f;
            }
            return sum / norm;
        }

        public float ForestMask(float u, float v) { return Fbm(u * 9f, v * 9f, 4, 9); }

        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        // ================================================================== sampling

        public float SampleN(Vector2 n)
        {
            float fx = Mathf.Clamp(n.x, 0f, 1f) * (res - 1), fz = Mathf.Clamp(n.y, 0f, 1f) * (res - 1);
            int x0 = Mathf.Min((int)fx, res - 2), z0 = Mathf.Min((int)fz, res - 2);
            float tx = fx - x0, tz = fz - z0;
            return Mathf.Lerp(Mathf.Lerp(h[z0, x0], h[z0, x0 + 1], tx), Mathf.Lerp(h[z0 + 1, x0], h[z0 + 1, x0 + 1], tx), tz);
        }

        float SlopeDeg(int x, int z)
        {
            int x0 = Mathf.Max(x - 1, 0), x1 = Mathf.Min(x + 1, res - 1), z0 = Mathf.Max(z - 1, 0), z1 = Mathf.Min(z + 1, res - 1);
            float cell = S / (res - 1);
            float dx = (h[z, x1] - h[z, x0]) * H / ((x1 - x0) * cell);
            float dz = (h[z1, x] - h[z0, x]) * H / ((z1 - z0) * cell);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        public float SlopeAtN(Vector2 n)
        {
            return SlopeDeg(Mathf.RoundToInt(Mathf.Clamp01(n.x) * (res - 1)), Mathf.RoundToInt(Mathf.Clamp01(n.y) * (res - 1)));
        }

        internal bool IsPlantingPath(Vector2 position) => MaskA(_clearA, position) > .01f;

        float MaskA(float[,] m, Vector2 n)
        {
            int x = Mathf.Clamp((int)(n.x * aRes), 0, aRes - 1), z = Mathf.Clamp((int)(n.y * aRes), 0, aRes - 1);
            return m[z, x];
        }

        // ================================================================== 1. base relief

        public void BuildBase(System.Action<float> progress)
        {
            var bumps = LWLayout.Mountains;
            for (int z = 0; z < res; z++)
            {
                if ((z & 63) == 0) progress(z / (float)res);
                float v = z / (float)(res - 1);
                float coast = LWLayout.CoastX(v) + 0.008f * (Fbm(v * 30f, 0.5f, 3, 6) - 0.5f);
                for (int x = 0; x < res; x++)
                {
                    float u = x / (float)(res - 1);
                    float hh = 0.065f + 0.06f * Fbm(u * 4.5f, v * 4.5f, 5, 0) + 0.035f * Fbm(u * 13f, v * 13f, 4, 1) + 0.008f * Fbm(u * 45f, v * 45f, 2, 5);

                    float ridge = -1f;
                    for (int b = 0; b < bumps.Length; b++)
                    {
                        float dx = u - bumps[b].c.x, dz = v - bumps[b].c.y;
                        float d = Mathf.Sqrt(dx * dx + dz * dz) / bumps[b].r;
                        if (d > 1.8f) continue;
                        if (ridge < 0f) ridge = Ridged(u * 8f, v * 8f, 5, 2);
                        float g = Mathf.Exp(-d * d * 2.2f);
                        hh += bumps[b].amp * g * (0.45f + 0.55f * ridge);
                    }

                    float e = Smooth(0.84f, 0.985f, u);
                    if (e > 0f) hh += e * (0.18f + 0.22f * Ridged(u * 7f, v * 7f, 4, 3));

                    // мелкие скалистые холмы вдоль побережья
                    float cliff = Smooth(coast + 0.06f, coast, u) * Smooth(coast - 0.01f, coast + 0.005f, u);
                    hh += cliff * 0.03f * Ridged(u * 30f, v * 30f, 3, 4);

                    float t = Smooth(coast - 0.03f, coast + 0.012f, u);
                    hh = Mathf.Lerp(0.004f, hh, t);
                    h[z, x] = Mathf.Clamp01(hh);
                }
            }
        }

        // ================================================================== 2. lakes, peaks, flats

        public void CarveLakes()
        {
            var lakes = LWLayout.Lakes;
            lakeWaterN = new float[lakes.Length];
            for (int i = 0; i < lakes.Length; i++)
            {
                var L = lakes[i];
                float minRim = float.MaxValue;
                float[] radii = { 1.0f, 1.08f, 1.18f, 1.3f, 1.45f };
                foreach (float rf in radii)
                    for (int k = 0; k < 48; k++)
                    {
                        float a = k * Mathf.PI * 2f / 48f;
                        minRim = Mathf.Min(minRim, SampleN(L.c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LWLayout.LakeR(i, a) * rf));
                    }
                float water = minRim - 0.6f / H;
                lakeWaterN[i] = water;
                int li = i;

                ForCells(L.c, L.r * 1.35f * S, (x, z, dM) =>
                {
                    float f = LWLayout.LakeF(li, new Vector2(x / (float)(res - 1), z / (float)(res - 1)));
                    if (f >= 1f) return;
                    float target = water - 8f / H + 8.6f / H * Mathf.Pow(f, 2.5f);
                    if (target < h[z, x]) h[z, x] = target;
                });
            }
        }

        public Vector2 FindPeak(Vector2 c, float radiusN)
        {
            Vector2 best = c; float bh = -1f;
            ForCells(c, radiusN * S, (x, z, d) =>
            {
                if (h[z, x] > bh) { bh = h[z, x]; best = new Vector2(x / (float)(res - 1), z / (float)(res - 1)); }
            });
            return best;
        }

        public float AverageN(Vector2 c, float radiusM)
        {
            float sum = 0; int n = 0;
            for (int i = -3; i <= 3; i++)
                for (int j = -3; j <= 3; j++)
                {
                    sum += SampleN(c + new Vector2(i, j) * (radiusM / 3f / S));
                    n++;
                }
            return sum / n;
        }

        public void Flatten(Vector2 c, float radiusM, float falloffM, float targetN)
        {
            ForCells(c, radiusM + falloffM, (x, z, d) =>
            {
                float w = d <= radiusM ? 1f : 1f - Smooth(0f, 1f, (d - radiusM) / falloffM);
                h[z, x] = Mathf.Lerp(h[z, x], targetN, w);
            });
        }

        public void BuildPeaksAndFlats()
        {
            northTower = s.compactReserve ? new Vector2(.38f, .72f) : FindPeak(LWLayout.NorthPeak, .035f);
            southTower = s.compactReserve ? new Vector2(.62f, .35f) : FindPeak(LWLayout.SouthPeak, .035f);
            Flatten(northTower, 35f, 48f, (s.compactReserve ? AverageN(northTower, 95f) + 22f / H : SampleN(northTower) - .6f / H));
            Flatten(southTower, 35f, 48f, (s.compactReserve ? AverageN(southTower, 95f) + 22f / H : SampleN(southTower) - .6f / H));

            Flatten(LWLayout.Hub, LWLayout.HubFlatRadiusM, LWLayout.HubFlatFalloffM, AverageN(LWLayout.Hub, LWLayout.HubFlatRadiusM));
            foreach (var c in LWLayout.Camps)
                Flatten(c.c, 26f, 30f, AverageN(c.c, 26f));

            AddGravel(northTower, 35f);
            AddGravel(southTower, 35f);
            foreach (var c in LWLayout.Camps)
            {
                AddGravel(c.c, 20f);
                AddGravel(c.c + new Vector2(14f, -16f) / S, 9f); // парковка
            }
            foreach (var site in LWHub.Sites)
                AddGravel(LWHub.ToN(site.posM, S), site.clearR);
        }

        void AddGravel(Vector2 n, float rM) { gravelSpots.Add(new KeyValuePair<Vector2, float>(n, rM)); }

        // ================================================================== 3. paths

        public void SamplePath(LWLayout.PathDef def, SampledPath sp, float stepM)
        {
            var pts = def.pts;
            int n = pts.Count;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, n - 1)];
                float len = (p2 - p1).magnitude * S;
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / stepM));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    sp.p.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            sp.p.Add(pts[n - 1]);
        }

        static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public void BuildRoads()
        {
            var defs = LWLayout.BuildRoads(S);
            // внутренние проезды узла
            int idx = 0;
            foreach (var street in LWLayout.HubStreetsM)
            {
                var d = new LWLayout.PathDef("Hub_Street_" + (idx++), 7f, true);
                foreach (var m in street) d.pts.Add(LWHub.ToN(m, S));
                defs.Add(d);
            }

            var wBest = new float[res, res];
            var tBest = new float[res, res];
            foreach (var def in defs)
            {
                var sp = new SampledPath { name = def.name, isRoad = true, width = def.width };
                SamplePath(def, sp, 2f);
                int n = sp.p.Count;
                var t = new float[n];
                for (int i = 0; i < n; i++) t[i] = SampleN(sp.p[i]);
                for (int pass = 0; pass < 4; pass++) t = MovingAverage(t, 18);
                for (int i = 0; i < n; i++) t[i] = Mathf.Max(t[i], SeaN + 3f / H);
                sp.target = t;
                roads.Add(sp);

                float half = def.width * 0.5f + 1f, shoulder = 12f;
                for (int i = 0; i < n; i++)
                {
                    float ti = t[i];
                    ForCells(sp.p[i], half + shoulder, (x, z, d) =>
                    {
                        float w = d <= half ? 1f : 1f - Smooth(0f, 1f, (d - half) / shoulder);
                        if (w > wBest[z, x]) { wBest[z, x] = w; tBest[z, x] = ti; }
                    });
                    StampA(_roadA, sp.p[i], def.width * 0.5f, 1.5f, 1f);
                    StampA(_clearA, sp.p[i], def.width * 0.5f + 5f, 0f, 1f);
                }
            }
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    if (wBest[z, x] > 0f) h[z, x] = Mathf.Lerp(h[z, x], tBest[z, x], wBest[z, x]);
        }

        static float[] MovingAverage(float[] a, int r)
        {
            int n = a.Length;
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                int i0 = Mathf.Max(0, i - r), i1 = Mathf.Min(n - 1, i + r);
                float sum = 0;
                for (int k = i0; k <= i1; k++) sum += a[k];
                o[i] = sum / (i1 - i0 + 1);
            }
            return o;
        }

        // ================================================================== 4. rivers

        public void BuildRivers()
        {
            foreach (var def in LWLayout.BuildRivers())
            {
                var r = new SampledRiver { def = def, _h = H };
                var tmp = new SampledPath();
                SamplePath(new LWLayout.PathDef(def.name, def.width, false) { pts = def.pts }, tmp, 2f);
                r.p.AddRange(tmp.p);
                Meander(r.p);
                int n = r.p.Count;
                r.bed = new float[n];
                float depthN = def.depth / H;
                float prev = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float b = SampleN(r.p[i]) - depthN;
                    b = Mathf.Min(b, prev - 0.0004f / H);
                    b = Mathf.Max(b, SeaN - depthN * 0.8f);
                    r.bed[i] = b;
                    prev = b;
                }
                rivers.Add(r);

                float half = def.width * 0.5f, bank = 8f, levee = 4f;
                // ближайшая точка русла для каждой клетки
                var dMin = new float[res, res];
                var bedAt = new float[res, res];
                for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) dMin[z, x] = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    float bed = r.bed[i];
                    ForCells(r.p[i], half + bank, (x, z, d) =>
                    {
                        if (d < dMin[z, x]) { dMin[z, x] = d; bedAt[z, x] = bed; }
                    });
                    StampA(_bankA, r.p[i], half + 3f, 3f, 1f);
                    StampA(_clearA, r.p[i], half + 6f, 0f, 1f);
                }
                // русло задаётся точно (и выемка, и подсыпка), берега — валиком, чтобы вода не «висела»
                float seaGuard = SeaN + 0.3f / H;
                for (int z = 0; z < res; z++)
                    for (int x = 0; x < res; x++)
                    {
                        float d = dMin[z, x];
                        if (d == float.MaxValue) continue;
                        float bed = bedAt[z, x];
                        float top = bed + depthN;
                        if (d < half)
                        {
                            float c = bed + depthN * (d / half) * (d / half);
                            h[z, x] = top > seaGuard ? c : Mathf.Min(h[z, x], c);
                        }
                        else
                        {
                            float c = Mathf.Lerp(top, h[z, x], Smooth(0f, 1f, (d - half) / bank));
                            float hv = Mathf.Min(h[z, x], c);
                            if (d <= half + levee && top > seaGuard) hv = Mathf.Max(hv, bed + depthN * 0.95f);
                            h[z, x] = hv;
                        }
                    }
            }
        }

        /// <summary>Добавляет рекам естественные изгибы (смещение поперёк русла).</summary>
        void Meander(List<Vector2> pts)
        {
            int n = pts.Count;
            if (n < 8) return;
            var src = pts.ToArray();
            float dist = 0f;
            float phase = (float)_rnd.NextDouble() * 10f;
            for (int i = 1; i < n - 1; i++)
            {
                dist += (src[i] - src[i - 1]).magnitude * S;
                Vector2 dir = (src[i + 1] - src[i - 1]).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float fade = Mathf.Min(1f, Mathf.Min(i, n - 1 - i) / 60f);
                float off = (Mathf.Sin(dist / 140f + phase) * 22f + (Perlin(dist / 260f, phase, 12) - 0.5f) * 70f) * fade;
                pts[i] = src[i] + perp * (off / S);
            }
        }

        // ================================================================== 5. trails & crossings

        public void BuildTrails()
        {
            var defs = LWLayout.BuildTowerTrails(S, northTower, southTower, s.compactReserve);

            // тропы от лагерей к ближайшей дороге
            foreach (var camp in LWLayout.Camps)
            {
                Vector2 best = camp.c; float bd = float.MaxValue;
                foreach (var rd in roads)
                {
                    if (rd.name.StartsWith("Hub_")) continue;
                    foreach (var p in rd.p) { float d = (p - camp.c).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
                }
                Vector2 dir = best - camp.c;
                Vector2 perp = new Vector2(-dir.y, dir.x) * 0.18f;
                var d2 = new LWLayout.PathDef("Trail_" + camp.en.Replace(" ", ""), 3.5f, false);
                d2.pts.Add(camp.c + dir.normalized * (18f / S));
                d2.pts.Add(camp.c + dir * 0.5f + perp);
                d2.pts.Add(best);
                defs.Add(d2);
            }

            // кольцевые тропы вокруг озёр
            foreach (var lake in LWLayout.Lakes)
            {
                var d3 = new LWLayout.PathDef("Trail_Loop_" + lake.en.Replace(" ", ""), 2.5f, false);
                int lakeIndex = System.Array.IndexOf(LWLayout.Lakes, lake);
                for (int k = 0; k <= 24; k++)
                {
                    float a = k * Mathf.PI * 2f / 24f;
                    float wob = 1.28f + 0.06f * Mathf.Sin(a * 3f);
                    d3.pts.Add(lake.c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * LWLayout.LakeR(lakeIndex, a) * wob);
                }
                defs.Add(d3);
            }

            foreach (var def in defs)
            {
                var sp = new SampledPath { name = def.name, isRoad = false, width = def.width };
                SamplePath(def, sp, 2f);
                trails.Add(sp);
                foreach (var p in sp.p)
                {
                    StampA(_trailA, p, def.width * 0.5f, 1.5f, 1f);
                    StampA(_clearA, p, def.width * 0.5f + 2.5f, 0f, 1f);
                }
            }

            FindCrossings();
        }

        void FindCrossings()
        {
            var all = new List<SampledPath>();
            all.AddRange(roads);
            all.AddRange(trails);
            foreach (var path in all)
            {
                foreach (var river in rivers)
                {
                    const int st = 4; // сегменты по ~8 м
                    for (int i = 0; i + st < path.p.Count; i += st)
                    {
                        Vector2 a = path.p[i], b = path.p[i + st];
                        for (int j = 0; j + st < river.p.Count; j += st)
                        {
                            Vector2 c = river.p[j], d = river.p[j + st];
                            Vector2 hit;
                            if (!SegIntersect(a, b, c, d, out hit)) continue;
                            bool dup = false;
                            foreach (var cr in crossings)
                                if ((cr.pos - hit).magnitude * S < 40f) dup = true;
                            if (dup) continue;
                            crossings.Add(new Crossing
                            {
                                pos = hit,
                                dir = (b - a).normalized,
                                isRoad = path.isRoad,
                                pathWidth = path.width,
                                riverWidth = river.def.width,
                                deckN = path.isRoad ? path.target[Mathf.Min(i + st / 2, path.target.Length - 1)] : 0f,
                                pathName = path.name,
                                riverName = river.def.name
                            });
                        }
                    }
                }
            }
        }

        static bool SegIntersect(Vector2 p, Vector2 p2, Vector2 q, Vector2 q2, out Vector2 hit)
        {
            hit = Vector2.zero;
            Vector2 r = p2 - p, s = q2 - q;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-12f) return false;
            Vector2 qp = q - p;
            float t = (qp.x * s.y - qp.y * s.x) / den;
            float u = (qp.x * r.y - qp.y * r.x) / den;
            if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
            hit = p + r * t;
            return true;
        }

        // ================================================================== grid helpers

        void ForCells(Vector2 cN, float radiusM, System.Action<int, int, float> act)
        {
            float cell = S / (res - 1);
            float cx = cN.x * (res - 1), cz = cN.y * (res - 1);
            int rC = Mathf.CeilToInt(radiusM / cell) + 1;
            int x0 = Mathf.Max(0, (int)cx - rC), x1 = Mathf.Min(res - 1, (int)cx + rC);
            int z0 = Mathf.Max(0, (int)cz - rC), z1 = Mathf.Min(res - 1, (int)cz + rC);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) * cell, dz = (z - cz) * cell;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d <= radiusM) act(x, z, d);
                }
        }

        void StampA(float[,] m, Vector2 cN, float coreM, float softM, float value)
        {
            float cell = S / aRes;
            float cx = cN.x * aRes - 0.5f, cz = cN.y * aRes - 0.5f;
            float R = coreM + softM;
            int rC = Mathf.CeilToInt(R / cell) + 1;
            int x0 = Mathf.Max(0, (int)cx - rC), x1 = Mathf.Min(aRes - 1, (int)cx + rC);
            int z0 = Mathf.Max(0, (int)cz - rC), z1 = Mathf.Min(aRes - 1, (int)cz + rC);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x - cx) * cell, dz = (z - cz) * cell;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d > R) continue;
                    float w = d <= coreM ? value : value * (1f - Smooth(0f, 1f, (d - coreM) / Mathf.Max(softM, 0.01f)));
                    if (w > m[z, x]) m[z, x] = w;
                }
        }

        // ================================================================== 6. terrain asset

        public TerrainData CreateTerrainData(string assetPath, TerrainLayer[] layers, System.Action<float> progress)
        {
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath) != null) AssetDatabase.DeleteAsset(assetPath);
            var td = new TerrainData();
            td.heightmapResolution = res;
            td.alphamapResolution = aRes;
            td.baseMapResolution = 1024;
            td.size = new Vector3(S, H, S);
            AssetDatabase.CreateAsset(td, assetPath);

            td.SetHeights(0, 0, h);
            td.terrainLayers = layers;
            PaintSplats(td, progress);
            return td;
        }

        // слои: 0 трава, 1 лесная подстилка, 2 скала, 3 снег, 4 песок, 5 грунт дороги, 6 гравий
        void PaintSplats(TerrainData td, System.Action<float> progress)
        {
            foreach (var g in gravelSpots) StampA(_gravelA, g.Key, g.Value, 4f, 1f);

            const int L = 7, strip = 128;
            var lakes = LWLayout.Lakes;
            for (int z0 = 0; z0 < aRes; z0 += strip)
            {
                progress(z0 / (float)aRes);
                int rows = Mathf.Min(strip, aRes - z0);
                var map = new float[rows, aRes, L];
                for (int zz = 0; zz < rows; zz++)
                {
                    int az = z0 + zz;
                    float v = (az + 0.5f) / aRes;
                    for (int ax = 0; ax < aRes; ax++)
                    {
                        float u = (ax + 0.5f) / aRes;
                        var n = new Vector2(u, v);
                        float hn = SampleN(n);
                        float slope = SlopeDeg(Mathf.RoundToInt(u * (res - 1)), Mathf.RoundToInt(v * (res - 1)));
                        float forest = ForestMask(u, v);
                        float var1 = Fbm(u * 60f, v * 60f, 2, 10);

                        float hubD = (n - LWLayout.Hub).magnitude * S;
                        float meadow = 1f - Smooth(LWLayout.HubFlatRadiusM - 60f, LWLayout.HubFlatRadiusM + 120f, hubD);
                        float grass = 1f - Smooth(0.28f, 0.48f, forest) * 0.85f * (1f - meadow);
                        float forestW = 1f - grass;
                        float rock = Smooth(27f, 40f, slope + (var1 - 0.5f) * 8f);
                        float snow = Smooth(SnowN - 0.03f, SnowN + 0.02f, hn + (var1 - 0.5f) * 0.05f) * (1f - Smooth(42f, 58f, slope));
                        float sand = 1f - Smooth(SeaN + 2f / H, SeaN + 6f / H, hn);
                        for (int i = 0; i < lakes.Length; i++)
                        {
                            if ((n - lakes[i].c).magnitude > lakes[i].r * 1.6f) continue;
                            float f = LWLayout.LakeF(i, n);
                            sand = Mathf.Max(sand, 1f - Smooth(0.98f, 1.1f, f));
                        }
                        sand = Mathf.Max(sand, _bankA[az, ax] * 0.7f);
                        float gravel = _gravelA[az, ax];
                        float dirt = Mathf.Max(_roadA[az, ax], _trailA[az, ax] * 0.8f);

                        float w0 = grass, w1 = forestW, w2 = 0, w3 = 0, w4 = 0, w5 = 0, w6 = 0;
                        // накладываем слоями
                        float k = rock; w0 *= 1 - k; w1 *= 1 - k; w2 += k;
                        k = snow; w0 *= 1 - k; w1 *= 1 - k; w2 *= 1 - k; w3 += k;
                        k = sand; w0 *= 1 - k; w1 *= 1 - k; w2 *= 1 - k; w3 *= 1 - k; w4 += k;
                        k = gravel; w0 *= 1 - k; w1 *= 1 - k; w2 *= 1 - k; w3 *= 1 - k; w4 *= 1 - k; w6 += k;
                        k = dirt; w0 *= 1 - k; w1 *= 1 - k; w2 *= 1 - k; w3 *= 1 - k; w4 *= 1 - k; w6 *= 1 - k; w5 += k;

                        float sum = w0 + w1 + w2 + w3 + w4 + w5 + w6;
                        if (sum < 1e-4f) { w0 = 1; sum = 1; }
                        map[zz, ax, 0] = w0 / sum; map[zz, ax, 1] = w1 / sum; map[zz, ax, 2] = w2 / sum;
                        map[zz, ax, 3] = w3 / sum; map[zz, ax, 4] = w4 / sum; map[zz, ax, 5] = w5 / sum; map[zz, ax, 6] = w6 / sum;
                    }
                }
                td.SetAlphamaps(0, z0, map);
            }
        }

        // ================================================================== 7. trees

        public TreeInstance[] ScatterTrees(System.Action<float> progress, bool plantAroundHub = false)
        {
            var list = new List<TreeInstance>();
            float spacing = 9.5f / Mathf.Sqrt(Mathf.Max(0.05f, s.treeDensity));
            int nCells = Mathf.CeilToInt(S / spacing);
            var lakes = LWLayout.Lakes;
            float hubClear = LWLayout.HubFlatRadiusM - 40f;

            for (int gz = 0; gz < nCells; gz++)
            {
                if ((gz & 31) == 0) progress(gz / (float)nCells);
                for (int gx = 0; gx < nCells; gx++)
                {
                    float u = (gx + (float)_rnd.NextDouble()) * spacing / S;
                    float v = (gz + (float)_rnd.NextDouble()) * spacing / S;
                    if (u < 0.002f || v < 0.002f || u > 0.998f || v > 0.998f) continue;
                    var n = new Vector2(u, v);

                    float hn = SampleN(n);
                    if (hn < SeaN + 7f / H) continue;
                    if (MaskA(_clearA, n) > 0.01f || MaskA(_gravelA, n) > 0.01f) continue;

                    bool inLake = false;
                    for (int i = 0; i < lakes.Length; i++)
                        if ((n - lakes[i].c).magnitude < lakes[i].r * 1.6f && LWLayout.LakeF(i, n) < 1.12f) inLake = true;
                    if (inLake) continue;

                    float hubD = (n - LWLayout.Hub).magnitude * S;
                    bool aroundHub = plantAroundHub && hubD <= LWLayout.HubFlatRadiusM;
                    if (hubD < hubClear && !aroundHub) continue;
                    if (aroundHub && InHubAccessLane((n - LWLayout.Hub) * S)) continue;
                    if ((n - northTower).magnitude * S < 39f || (n - southTower).magnitude * S < 39f) continue;
                    bool nearCamp = false;
                    foreach (var c in LWLayout.Camps) if ((n - c.c).magnitude * S < 34f) nearCamp = true;
                    if (nearCamp) continue;

                    float slope = SlopeAtN(n);
                    if (slope > 38f) continue;
                    float treeLine = TreeLineN + (Fbm(u * 40f, v * 40f, 2, 11) - 0.5f) * 0.05f;
                    if (hn > treeLine) continue;

                    float forest = ForestMask(u, v);
                    float prob = Smooth(0.26f, 0.46f, forest) * 0.95f + 0.04f;
                    if (aroundHub) prob = Mathf.Lerp(.97f, prob, Smooth(220f, LWLayout.HubFlatRadiusM, hubD));
                    else if (hubD < hubClear + 120f && !plantAroundHub) prob *= 0.35f;
                    prob *= 1f - Smooth(treeLine - 0.04f, treeLine, hn) * 0.7f;
                    if ((float)_rnd.NextDouble() > prob) continue;

                    var proto = StylizedWoodland.Species(u, v, hn, (float)_rnd.NextDouble());

                    float sc = .75f + (float)_rnd.NextDouble() * (s.compactReserve ? .35f : .75f);
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(u, 0f, v),
                        prototypeIndex = proto,
                        heightScale = sc,
                        widthScale = sc * (0.85f + (float)_rnd.NextDouble() * 0.3f),
                        rotation = (float)_rnd.NextDouble() * Mathf.PI * 2f,
                        color = Color.white,
                        lightmapColor = Color.white
                    });
                }
            }

            // валуны: склоны, побережье, редкие в лесу
            float bSpacing = 22f;
            int bCells = Mathf.CeilToInt(S / bSpacing);
            for (int gz = 0; gz < bCells; gz++)
                for (int gx = 0; gx < bCells; gx++)
                {
                    float u = (gx + (float)_rnd.NextDouble()) * bSpacing / S;
                    float v = (gz + (float)_rnd.NextDouble()) * bSpacing / S;
                    if (u <= 0f || v <= 0f || u >= 1f || v >= 1f) continue;
                    var n = new Vector2(u, v);
                    float hn = SampleN(n);
                    if (hn < SeaN + 0.5f / H) continue;
                    if (MaskA(_clearA, n) > 0.01f || MaskA(_gravelA, n) > 0.01f) continue;
                    if ((n - LWLayout.Hub).magnitude * S < LWLayout.HubFlatRadiusM) continue;
                    float slope = SlopeAtN(n);
                    float prob = 0.02f;
                    if (slope > 16f && slope < 45f) prob = 0.22f;
                    if (hn < SeaN + 10f / H) prob = 0.3f;
                    if ((float)_rnd.NextDouble() > prob) continue;
                    float sc = 0.5f + (float)_rnd.NextDouble() * 1.6f;
                    list.Add(new TreeInstance
                    {
                        position = new Vector3(u, 0f, v),
                        prototypeIndex = 3,
                        heightScale = sc,
                        widthScale = sc * (0.8f + (float)_rnd.NextDouble() * 0.5f),
                        rotation = (float)_rnd.NextDouble() * Mathf.PI * 2f,
                        color = Color.white,
                        lightmapColor = Color.white
                    });
                }
            return list.ToArray();
        }

        private static bool InHubAccessLane(Vector2 offset) =>
            offset.y >= LWLayout.HubRoadOffsetM &&
            ((offset.y <= -72f && Mathf.Abs(offset.x + 125f) < 26f) ||
             (offset.y <= 3f && Mathf.Abs(offset.x - 8f) < 5f));

        // ================================================================== 8. water meshes

        public void BuildWater(Transform parent, Vector3 origin)
        {
            var root = new GameObject("Water").transform;
            root.SetParent(parent, false);

            float sea = SeaN * H;
            // Океан на западе
            {
                var mb = new MeshBuilder(1);
                float x0 = -S * 1.5f, x1 = S * 0.2f, z0 = -S * 0.5f, z1 = S * 1.5f;
                mb.QuadFacing(0, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), Vector3.up);
                var m = mb.Fill(LWAssets.MeshAsset("Water_Ocean"), true);
                var go = MakeWaterGO("Ocean", m, LWAssets.Water("Water_Ocean", new Color(0.05f, 0.24f, 0.36f, 0.86f)), root);
                go.transform.position = origin + new Vector3(0, sea, 0);
            }

            // Озёра (полигон по неровному берегу)
            for (int i = 0; i < LWLayout.Lakes.Length; i++)
            {
                var L = LWLayout.Lakes[i];
                var mb = new MeshBuilder(1);
                const int seg = 96;
                for (int k = 0; k < seg; k++)
                {
                    float a0 = k * Mathf.PI * 2f / seg, a1 = (k + 1) * Mathf.PI * 2f / seg;
                    float r0 = LWLayout.LakeR(i, a0) * S * 1.03f, r1 = LWLayout.LakeR(i, a1) * S * 1.03f;
                    mb.TriFacing(0, Vector3.zero, new Vector3(Mathf.Cos(a0) * r0, 0, Mathf.Sin(a0) * r0), new Vector3(Mathf.Cos(a1) * r1, 0, Mathf.Sin(a1) * r1), Vector3.up);
                }
                var mesh = mb.Fill(LWAssets.MeshAsset("Water_Lake_" + i), true);
                var go = MakeWaterGO("Lake_" + L.en.Replace(" ", ""), mesh, LWAssets.Water("Water_Lake", new Color(0.08f, 0.36f, 0.48f, 0.82f)), root);
                go.transform.position = origin + new Vector3(L.c.x * S, lakeWaterN[i] * H, L.c.y * S);
                var poi = go.AddComponent<MapPOI>();
                poi.type = MapPOIType.Lake; poi.nameRu = L.ru; poi.nameEn = L.en;
            }

            // Реки
            foreach (var river in rivers)
            {
                var mb = new MeshBuilder(1);
                float halfW = river.def.width * 0.5f * 0.92f;
                int step = 3; // ~6 м
                float acc = 0f;
                Vector3 pl = Vector3.zero, pr = Vector3.zero; float prevAcc = 0f; bool has = false;
                for (int i = 0; i < river.p.Count; i += step)
                {
                    int ip = Mathf.Max(0, i - step), inx = Mathf.Min(river.p.Count - 1, i + step);
                    Vector2 dir = (river.p[inx] - river.p[ip]).normalized;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    Vector2 pn = river.p[i];
                    float y = river.WaterN(i) * H;
                    Vector3 c = new Vector3(pn.x * S, y, pn.y * S);
                    Vector3 l = c + new Vector3(perp.x, 0, perp.y) * halfW;
                    Vector3 rr = c - new Vector3(perp.x, 0, perp.y) * halfW;
                    if (has)
                    {
                        acc += (c - (pl + pr) * 0.5f).magnitude;
                        mb.AddUVTri(0, pl, pr, rr, new Vector2(0, prevAcc / 10f), new Vector2(1, prevAcc / 10f), new Vector2(1, acc / 10f), Vector3.up);
                        mb.AddUVTri(0, pl, rr, l, new Vector2(0, prevAcc / 10f), new Vector2(1, acc / 10f), new Vector2(0, acc / 10f), Vector3.up);
                    }
                    pl = l; pr = rr; prevAcc = acc; has = true;
                }
                var m = mb.Fill(LWAssets.MeshAsset("Water_" + river.def.name), true);
                var go = MakeWaterGO(river.def.name, m, LWAssets.Water("Water_River", new Color(0.12f, 0.40f, 0.50f, 0.80f)), root);
                go.transform.position = origin;
            }
        }

        static GameObject MakeWaterGO(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
