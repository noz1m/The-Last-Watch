// Temporary batch runner — called once via -executeMethod.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastWatcher.MapGen;

public static class P89_BatchRunner
{
    public static void Run()
    {
        UnityEngine.Debug.Log("[P89] === Batch run START ===");

        // P8 — Dense forest (80k trees + understory + floor paint)
        P8_DenseForest.Apply();

        // P9 — Atmospheric life + terrain detail boost
        P9_AtmosphereSetup.ApplyAll();

        // Save scene and assets
        AssetDatabase.SaveAssets();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene);

        // macOS build
        P9_AtmosphereSetup.BuildMacOS();

        // Write a marker so we can verify the method actually ran
        File.WriteAllText(
            "Library/p89_ran.marker",
            $"P89+Build ran at {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        UnityEngine.Debug.Log("[P89] === Batch run COMPLETE — scene saved + build triggered ===");
    }
}
