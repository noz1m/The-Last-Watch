using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// Раскладка карты «Северные долины» по концепту.
    /// Координаты нормализованы: x = запад→восток (0..1), y = юг→север (0..1).
    /// Меняйте точки здесь, чтобы двигать дороги, реки, лагеря и горы.
    /// </summary>
    internal static class LWLayout
    {
        // ---------- Рельеф ----------
        public struct Bump { public Vector2 c; public float r; public float amp; public Bump(float x, float y, float r, float a) { c = new Vector2(x, y); this.r = r; amp = a; } }

        public static readonly Vector2 NorthPeak = new Vector2(0.45f, 0.86f);
        public static readonly Vector2 SouthPeak = new Vector2(0.48f, 0.12f);

        public static readonly Bump[] Mountains =
        {
            // Северный хребет (Территория A)
            new Bump(0.45f, 0.86f, 0.15f, 0.62f),
            new Bump(0.31f, 0.84f, 0.10f, 0.34f),
            new Bump(0.60f, 0.90f, 0.10f, 0.38f),
            new Bump(0.20f, 0.94f, 0.09f, 0.26f),
            new Bump(0.37f, 0.97f, 0.08f, 0.30f),
            // Южный хребет (Территория B)
            new Bump(0.48f, 0.12f, 0.13f, 0.58f),
            new Bump(0.34f, 0.07f, 0.09f, 0.32f),
            new Bump(0.63f, 0.07f, 0.10f, 0.36f),
            new Bump(0.75f, 0.11f, 0.08f, 0.24f),
            new Bump(0.22f, 0.04f, 0.07f, 0.20f),
        };

        /// <summary>Линия западного побережья: x берега для заданного y.</summary>
        public static float CoastX(float y)
        {
            return 0.075f + 0.02f * Mathf.Sin(y * 11f + 1f) + 0.012f * Mathf.Sin(y * 29f + 0.5f);
        }

        // ---------- Центральный узел ----------
        public static readonly Vector2 Hub = new Vector2(0.48f, 0.52f);
        /// <summary>Главная улица узла проходит южнее центра на столько метров.</summary>
        public const float HubRoadOffsetM = -110f;
        public const float HubFlatRadiusM = 290f;
        public const float HubFlatFalloffM = 220f;

        // ---------- Озёра ----------
        public struct Lake { public string ru, en; public Vector2 c; public float r; public Lake(string ru, string en, float x, float y, float r) { this.ru = ru; this.en = en; c = new Vector2(x, y); this.r = r; } }
        /// <summary>Неровный радиус берега озера i под углом angle (рад), нормализованный.</summary>
        public static float LakeR(int i, float angle)
        {
            float k = 1f + 0.15f * Mathf.Sin(2f * angle + i * 1.7f) + 0.08f * Mathf.Sin(5f * angle + i * 0.6f) + 0.04f * Mathf.Sin(9f * angle + i);
            return Lakes[i].r * k;
        }

        /// <summary>Отношение расстояния до центра к радиусу берега (f &lt; 1 — внутри озера).</summary>
        public static float LakeF(int i, Vector2 n)
        {
            Vector2 d = n - Lakes[i].c;
            return d.magnitude / LakeR(i, Mathf.Atan2(d.y, d.x));
        }

        public static readonly Lake[] Lakes =
        {
            new Lake("Озеро Северное", "North Lake", 0.72f, 0.85f, 0.050f),
            new Lake("Лесное озеро", "Forest Lake", 0.53f, 0.30f, 0.045f),
        };

        // ---------- Лагеря ----------
        public struct Camp { public string ru, en, territory; public Vector2 c; public int tents; public Camp(string ru, string en, string t, float x, float y, int n) { this.ru = ru; this.en = en; territory = t; c = new Vector2(x, y); tents = n; } }
        public static readonly Camp[] Camps =
        {
            new Camp("Туристический лагерь «Кедр»", "Cedar Camp", "A", 0.20f, 0.74f, 5),
            new Camp("Лагерь «Озёрный»", "Lakeside Camp", "A", 0.80f, 0.79f, 4),
            new Camp("Туристический лагерь «Сосны»", "Pines Camp", "0", 0.20f, 0.45f, 4),
            new Camp("Лагерь «Речная долина»", "River Valley Camp", "B", 0.745f, 0.42f, 4),
            new Camp("Лагерь «Лесное озеро»", "Forest Lake Camp", "B", 0.32895372f, 0.24511719f, 5),
            new Camp("Лагерь «Заречный»", "Riverside Camp", "B", 0.21f, 0.265f, 4),
        };

        // ---------- Дороги (грунтовые, ширина в метрах) ----------
        public class PathDef
        {
            public string name;
            public List<Vector2> pts = new List<Vector2>();
            public float width;
            public bool isRoad;   // дорога: выравнивает рельеф, мосты для машин
            public PathDef(string n, float w, bool road, params float[] xy)
            {
                name = n; width = w; isRoad = road;
                for (int i = 0; i + 1 < xy.Length; i += 2) pts.Add(new Vector2(xy[i], xy[i + 1]));
            }
        }

        /// <summary>Дороги. Главная улица узла достраивается в метрах в BuildRoads().</summary>
        public static List<PathDef> BuildRoads(float terrainSize)
        {
            float hubY = Hub.y + HubRoadOffsetM / terrainSize;
            float hw = 250f / terrainSize;
            var roads = new List<PathDef>
            {
                new PathDef("Road_WestCoast", 9f, true,
                    0.140f, 0.000f, 0.125f, 0.150f, 0.145f, 0.320f, 0.125f, hubY, 0.140f, 0.680f, 0.118f, 0.840f, 0.105f, 1.000f),
                new PathDef("Road_East", 9f, true,
                    0.800f, 0.000f, 0.830f, 0.180f, 0.855f, 0.360f, 0.845f, 0.520f, 0.835f, 0.680f, 0.870f, 0.840f, 0.910f, 1.000f),
                new PathDef("Road_Main", 10f, true,
                    0.125f, hubY, 0.220f, hubY - 0.010f, 0.320f, hubY - 0.006f, Hub.x - hw, hubY, Hub.x + hw, hubY, 0.660f, hubY - 0.020f, 0.750f, hubY - 0.012f, 0.845f, 0.520f),
                new PathDef("Road_SouthLoop", 8f, true,
                    0.355f, hubY - 0.005f, 0.400f, 0.420f, 0.460f, 0.380f, 0.580f, 0.395f, 0.680f, 0.440f, 0.750f, hubY - 0.012f),
            };
            return roads;
        }

        /// <summary>Внутренние проезды центрального узла, в метрах относительно центра узла (x восток, y север).</summary>
        public static readonly Vector2[][] HubStreetsM =
        {
            new[] { new Vector2(-45f, -110f), new Vector2(-45f, 58f), new Vector2(150f, 58f) },
            new[] { new Vector2(70f, -110f), new Vector2(70f, 58f) },
        };

        // ---------- Реки ----------
        public class RiverDef { public string name; public List<Vector2> pts = new List<Vector2>(); public float width, depth; }
        public static List<RiverDef> BuildRivers()
        {
            var a = new RiverDef { name = "River_North", width = 16f, depth = 3.5f };
            a.pts.AddRange(new[] {
                new Vector2(1.00f, 0.715f), new Vector2(0.93f, 0.700f), new Vector2(0.86f, 0.672f), new Vector2(0.78f, 0.665f),
                new Vector2(0.70f, 0.655f), new Vector2(0.62f, 0.660f), new Vector2(0.54f, 0.675f), new Vector2(0.45f, 0.655f),
                new Vector2(0.36f, 0.635f), new Vector2(0.27f, 0.620f), new Vector2(0.18f, 0.610f), new Vector2(0.10f, 0.600f),
                new Vector2(-0.02f, 0.595f) });
            var b = new RiverDef { name = "River_South", width = 14f, depth = 3f };
            b.pts.AddRange(new[] {
                new Vector2(0.505f, 0.288f), new Vector2(0.46f, 0.255f), new Vector2(0.40f, 0.225f), new Vector2(0.33f, 0.205f),
                new Vector2(0.26f, 0.190f), new Vector2(0.18f, 0.175f), new Vector2(0.11f, 0.165f), new Vector2(-0.02f, 0.160f) });
            return new List<RiverDef> { a, b };
        }

        // ---------- Пешеходные тропы к вышкам ----------
        public static List<PathDef> BuildTowerTrails(float terrainSize, Vector2 northTower, Vector2 southTower, bool compact)
        {
            if (compact)
            {
                var north = new PathDef("Trail_NorthTower", 4f, false,
                    .47f,.55f, .43f,.60f, .39f,.65f, .36f,.685f, .375f,.702f);
                north.pts.Add(northTower);
                var south = new PathDef("Trail_SouthTower", 4f, false,
                    .68f,.39f, .65f,.38f, .64f,.355f, .618f,.335f);
                south.pts.Add(southTower);
                return new List<PathDef> { north, south };
            }
            var n = new PathDef("Trail_NorthTower", 3f, false,
                Hub.x - 20f / terrainSize, Hub.y + 60f / terrainSize, Hub.x - 20f / terrainSize, Hub.y + 150f / terrainSize, 0.455f, 0.620f, 0.420f, 0.690f, 0.465f, 0.740f, 0.430f, 0.790f, 0.452f, 0.825f);
            n.pts.Add(northTower);
            var s = new PathDef("Trail_SouthTower", 3f, false,
                0.460f, 0.380f, 0.440f, 0.310f, 0.490f, 0.250f, 0.450f, 0.200f, 0.485f, 0.165f);
            s.pts.Add(southTower);
            return new List<PathDef> { n, s };
        }

        // ---------- Палитра палаток ----------
        public static readonly Color[] TentColors =
        {
            new Color(0.95f, 0.45f, 0.10f), new Color(0.20f, 0.55f, 0.25f), new Color(0.15f, 0.40f, 0.80f),
            new Color(0.95f, 0.80f, 0.15f), new Color(0.80f, 0.15f, 0.15f), new Color(0.55f, 0.30f, 0.65f),
        };
    }
}
