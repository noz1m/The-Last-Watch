using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

/// P9 — Atmospheric Life
/// • Boosts terrain detail render distance 55 → 100 m, density → 1.0
/// • Creates "Reserve Atmosphere" GO with falling-leaf, pollen, and firefly particles
/// Menu: Tools → The Last Watch → P9 — Atmospheric Life
public static class P9_AtmosphereSetup
{
    const string k_Menu = "Tools/The Last Watch/";

    // ── entry points ──────────────────────────────────────────────────────────

    [MenuItem(k_Menu + "P9 — Atmospheric Life")]
    public static void ApplyAll()
    {
        BoostDetailDistance();
        CreateAtmosphere();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[P9] ✓ Atmospheric Life applied — detail 100 m + atmosphere GO created");
    }

    [MenuItem(k_Menu + "P9 — Build macOS")]
    public static void BuildMacOS()
    {
        var opts = new BuildPlayerOptions
        {
            scenes           = new[] { "Assets/Scenes/LastWatchPrototype.unity" },
            locationPathName = System.Environment.GetFolderPath(
                                   System.Environment.SpecialFolder.Desktop)
                               + "/The Last Watch.app",
            target           = BuildTarget.StandaloneOSX,
            options          = BuildOptions.None
        };
        var r = BuildPipeline.BuildPlayer(opts);
        Debug.Log($"[P9] Build {r.summary.result} — {r.summary.totalErrors} errors");
    }

    // ── terrain detail boost ──────────────────────────────────────────────────

    static void BoostDetailDistance()
    {
        int count = 0;
        foreach (var t in Object.FindObjectsByType<Terrain>())
        {
            Undo.RecordObject(t, "P9 Detail Boost");
            t.detailObjectDistance = 100f;
            t.detailObjectDensity  = 1f;
            t.heightmapPixelError  = 2f;
            EditorUtility.SetDirty(t);
            count++;
        }
        Debug.Log($"[P9] Boosted detail on {count} terrain(s): distance→100 m  density→1.0  pixelError→2");
    }

    // ── atmosphere GO + particle systems ─────────────────────────────────────

    static void CreateAtmosphere()
    {
        const string k_Name = "Reserve Atmosphere";
        var old = GameObject.Find(k_Name);
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(k_Name);
        Undo.RegisterCreatedObjectUndo(root, "P9 Atmosphere");

        var atm = root.AddComponent<ReserveAtmosphere>();

        var leaves    = BuildLeafPS(root.transform);
        var pollen    = BuildPollenPS(root.transform);
        var fireflies = BuildFireflyPS(root.transform);

        // Wire refs via serialized properties so Unity tracks them properly
        var so = new SerializedObject(atm);
        so.FindProperty("_leaves").objectReferenceValue    = leaves;
        so.FindProperty("_pollen").objectReferenceValue    = pollen;
        so.FindProperty("_fireflies").objectReferenceValue = fireflies;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(root);
        Debug.Log("[P9] Reserve Atmosphere GO ready (Leaves + Pollen + Fireflies)");
    }

    // ── leaf particle system ──────────────────────────────────────────────────

    static ParticleSystem BuildLeafPS(Transform parent)
    {
        var go = new GameObject("Leaves");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop              = true;
        main.simulationSpace   = ParticleSystemSimulationSpace.World;
        main.startLifetime     = new ParticleSystem.MinMaxCurve(8f, 14f);
        main.startSpeed        = new ParticleSystem.MinMaxCurve(0.3f, 1.3f);
        main.startSize         = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
        main.startRotation     = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier   = 0.07f;
        main.maxParticles      = 300;
        main.startColor        = new ParticleSystem.MinMaxGradient(
            new Color(0.25f, 0.60f, 0.15f, 0.90f),
            new Color(0.80f, 0.58f, 0.08f, 0.80f));

        var em = ps.emission;
        em.rateOverTime = 8f;

        var sh = ps.shape;
        sh.enabled   = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale     = new Vector3(16f, 1f, 16f);
        sh.position  = new Vector3(0f, 9f, 0f);

        var noise = ps.noise;
        noise.enabled      = true;
        noise.strength     = 0.5f;
        noise.frequency    = 0.15f;
        noise.scrollSpeed  = 0.2f;
        noise.octaveCount  = 2;

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z       = new ParticleSystem.MinMaxCurve(-2f, 2f); // ≈±115 deg/s spin

        ApplyMaterial(go, "P9_LeafParticles", new Color(0.35f, 0.68f, 0.18f, 0.85f));
        ps.Play();
        return ps;
    }

    // ── pollen / dust-mote particle system ────────────────────────────────────

    static ParticleSystem BuildPollenPS(Transform parent)
    {
        var go = new GameObject("Pollen");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop            = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(12f, 22f);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
        main.startSize       = new ParticleSystem.MinMaxCurve(0.012f, 0.042f);
        main.gravityModifier = 0f;
        main.maxParticles    = 450;
        main.startColor      = new ParticleSystem.MinMaxGradient(
            new Color(1.00f, 0.98f, 0.60f, 0.50f),
            new Color(1.00f, 1.00f, 0.88f, 0.28f));

        var em = ps.emission;
        em.rateOverTime = 22f;

        var sh = ps.shape;
        sh.enabled          = true;
        sh.shapeType        = ParticleSystemShapeType.Sphere;
        sh.radius           = 10f;
        sh.radiusThickness  = 1f;

        var noise = ps.noise;
        noise.enabled     = true;
        noise.strength    = 0.4f;
        noise.frequency   = 0.08f;
        noise.scrollSpeed = 0.05f;
        noise.octaveCount = 1;

        ApplyMaterial(go, "P9_PollenParticles", new Color(1f, 0.97f, 0.62f, 0.38f));
        ps.Play();
        return ps;
    }

    // ── firefly particle system ───────────────────────────────────────────────

    static ParticleSystem BuildFireflyPS(Transform parent)
    {
        var go = new GameObject("Fireflies");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop            = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime   = new ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSpeed      = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
        main.startSize       = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.gravityModifier = 0f;
        main.maxParticles    = 60;
        main.startColor      = new Color(0.55f, 1.00f, 0.28f, 0.90f);

        var em = ps.emission;
        em.rateOverTime = 0f; // ReserveAtmosphere enables this at night

        var sh = ps.shape;
        sh.enabled         = true;
        sh.shapeType       = ParticleSystemShapeType.Sphere;
        sh.radius          = 14f;
        sh.radiusThickness = 1f;

        var noise = ps.noise;
        noise.enabled     = true;
        noise.strength    = 1.3f;
        noise.frequency   = 0.4f;
        noise.scrollSpeed = 0.6f;
        noise.octaveCount = 2;

        // Blink: alpha pulses over lifetime
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.55f, 1f, 0.28f), 0f),
                new GradientColorKey(new Color(0.55f, 1f, 0.28f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f,   0.00f),
                new GradientAlphaKey(1f,   0.15f),
                new GradientAlphaKey(0f,   0.38f),
                new GradientAlphaKey(1f,   0.62f),
                new GradientAlphaKey(0f,   0.84f),
                new GradientAlphaKey(0.8f, 1.00f)
            });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ApplyMaterial(go, "P9_FireflyParticles", new Color(0.5f, 1f, 0.2f, 0.9f));
        return ps;
    }

    // ── material helper ───────────────────────────────────────────────────────

    static void ApplyMaterial(GameObject go, string assetName, Color color)
    {
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (r == null) return;

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) { Debug.LogWarning("[P9] URP Particles/Unlit shader not found"); return; }

        var mat = new Material(shader);
        mat.SetColor("_BaseColor", color);

        const string k_Dir  = "Assets/Settings/LastWatch";
        string       path   = $"{k_Dir}/{assetName}.mat";

        if (!Directory.Exists(k_Dir)) Directory.CreateDirectory(k_Dir);
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            AssetDatabase.DeleteAsset(path);

        AssetDatabase.CreateAsset(mat, path);
        r.material = AssetDatabase.LoadAssetAtPath<Material>(path);
    }
}
