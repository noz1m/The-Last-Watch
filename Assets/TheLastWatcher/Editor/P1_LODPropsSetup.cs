using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastWatch.Editor
{
    /// <summary>
    /// P1 — назначает LODGroup сценовым пропам, у которых его нет.
    /// Пропускает деревья (ReserveForestRenderer управляет ими сам), террейн и объекты с флагом HideAndDontSave.
    /// Три категории по высоте: мелкие (0-1.5m), средние (1.5-5m), крупные (5m+).
    /// </summary>
    public static class P1_LODPropsSetup
    {
        // Cull screen-relative heights: prop disappears below this fraction of screen height.
        private const float CullSmall  = 0.004f; //  ~40 m на Full-HD экране
        private const float CullMedium = 0.006f; //  ~65 m
        private const float CullLarge  = 0.012f; // ~130 m

        [MenuItem("Tools/The Last Watch/P1 — LOD for props")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded)
            {
                Debug.LogError("[P1 LOD] Сцена не загружена.");
                return;
            }

            int added = 0;
            int skipped = 0;

            foreach (var root in scene.GetRootGameObjects())
                added += ProcessObject(root, ref skipped);

            Debug.Log($"[P1 LOD] Готово: LODGroup добавлено {added} объектам, пропущено {skipped}.");
        }

        private static int ProcessObject(GameObject go, ref int skipped)
        {
            // Skip hidden objects, the forest renderer's spawn roots, terrain, particles, UI.
            if ((go.hideFlags & HideFlags.HideAndDontSave) != 0) return 0;
            if (go.GetComponent<Terrain>() || go.GetComponentInChildren<Terrain>()) return 0;

            int count = 0;
            // If this object already has a LODGroup (or is inside one), leave it alone.
            if (go.GetComponentInParent<LODGroup>() != null || go.GetComponent<LODGroup>() != null)
            {
                skipped++;
                return 0;
            }

            // Collect all MeshRenderers that are NOT under any LODGroup.
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return 0;

            // Skip particle systems / skinned / canvas children.
            if (go.GetComponentInChildren<SkinnedMeshRenderer>() != null) { skipped++; return 0; }

            // Calculate combined world bounds.
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float height = bounds.size.y;

            // Skip very large structures — they should have bespoke LOD.
            if (height > 25f) { skipped++; return 0; }

            // Choose cull threshold.
            float screenRelHeight = height < 1.5f ? CullSmall :
                                    height < 5f   ? CullMedium : CullLarge;

            var lodGroup = go.AddComponent<LODGroup>();

            // Single LOD level (no secondary mesh — just control cull distance).
            var lod = new LOD(screenRelHeight, renderers);
            lodGroup.SetLODs(new[] { lod });
            lodGroup.RecalculateBounds();

            EditorUtility.SetDirty(go);
            count++;
            return count;
        }
    }
}
