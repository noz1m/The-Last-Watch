using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class RefreshSpruceCrowns
    {
        public static void Apply()
        {
            LWAssets.Begin();
            var (near, far) = LWAssets.BuildSpruceMeshes();
            if (near.subMeshCount != 2 || far.subMeshCount != 1 ||
                Mathf.Abs(near.bounds.max.y - far.bounds.max.y) > .02f)
                throw new InvalidOperationException("Spruce crown height or materials differ between LODs.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            ExpandPlayableReserve.Validate();
            Debug.Log($"SPRUCE CROWNS: matching {near.bounds.max.y:F2} m heights; {near.GetIndexCount(0) / 3 + near.GetIndexCount(1) / 3} near triangles, {far.GetIndexCount(0) / 3} far triangles.");
        }
    }
}
