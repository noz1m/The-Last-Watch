using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    /// <summary>
    /// P0 upgrade 2/3: Marks scene objects with the correct static flags for
    /// Unity's baked Occlusion Culling, then triggers a bake.
    ///
    /// Why this matters: ReserveVisualUpgrade.Apply() already calls
    /// StaticOcclusionCulling.Compute(), but the major structures (watchtowers,
    /// hub buildings) were never tagged as OccluderStatic. Without occluders,
    /// Unity generates a nearly empty PVS (potentially visible set) and the
    /// bake provides almost no culling benefit.
    ///
    /// Strategy:
    ///   • Occluder + Occludee: solid structures > ~2 m in every dimension
    ///   • Occludee only: small props, vehicles, detail objects
    ///   • Skip: terrain (Unity handles internally), forest trees (ReserveForestRenderer),
    ///            transparent renderers, particle systems, LODGroup with tiny screen size
    /// </summary>
    public static class P0_OcclusionSetup
    {
        private const string ScenePath = "Assets/Scenes/LastWatchPrototype.unity";

        // Names of root GameObjects whose children are definitely solid big structures.
        private static readonly string[] OccluderRoots =
        {
            "Prototype-Tower-Room",
            "South watchtower",
            "CentralHub",
            "North Dock",
        };

        // Pattern prefixes whose objects are occludees (small), never occluders.
        private static readonly string[] OccludeeOnlyPrefixes =
        {
            "CCTV", "Sign", "PSignPole", "PSign", "Car", "Wheel",
            "Campfire", "Firewood", "LogBench", "PicnicTable",
            "Fallen limbs", "Parking",
        };

        [MenuItem("Tools/The Last Watch/P0 — 2: Setup occlusion culling")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            int occluders = 0, occludees = 0, skipped = 0;

            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(
                FindObjectsInactive.Include))
            {
                var go = renderer.gameObject;

                // Skip transparent / overlay materials — they can't occlude.
                if (renderer.sharedMaterials.Any(IsTransparent))
                {
                    skipped++;
                    continue;
                }

                // Skip terrain tree instances — handled by ReserveForestRenderer.
                if (go.GetComponentInParent<Terrain>() || IsForestPrototype(go))
                {
                    skipped++;
                    continue;
                }

                // Skip particle systems and UI.
                if (go.GetComponent<ParticleSystem>() || go.GetComponentInParent<Canvas>())
                {
                    skipped++;
                    continue;
                }

                var flags = GameObjectUtility.GetStaticEditorFlags(go);

                // Always tag everything as Occludee so it can be culled.
                flags |= StaticEditorFlags.OccludeeStatic;

                // Decide whether to add OccluderStatic.
                if (ShouldBeOccluder(go, renderer))
                {
                    flags |= StaticEditorFlags.OccluderStatic;
                    occluders++;
                }
                else
                {
                    // Remove occluder bit from small objects in case it was set accidentally.
                    flags &= ~StaticEditorFlags.OccluderStatic;
                    occludees++;
                }

                GameObjectUtility.SetStaticEditorFlags(go, flags);
            }

            // The terrain itself is always a solid occluder.
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                FindObjectsInactive.Include))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(terrain.gameObject);
                flags |= StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                GameObjectUtility.SetStaticEditorFlags(terrain.gameObject, flags);
                occluders++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"P0 OCCLUSION FLAGS — {occluders} occluders, {occludees} occludees-only, {skipped} skipped. " +
                      "Now baking… (Window → Rendering → Occlusion Culling → Bake, or see P0_OcclusionBake below).");

            // Kick off the bake in-process. This can take 30-120 s for a large scene.
            if (!StaticOcclusionCulling.Compute())
                Debug.LogWarning("P0 OCCLUSION: Compute() returned false — check the Occlusion Culling window for errors.");
            else
                Debug.Log("P0 OCCLUSION BAKE COMPLETE.");
        }

        private static bool ShouldBeOccluder(GameObject go, MeshRenderer renderer)
        {
            // Objects inside the named root objects are definitely solid structures.
            var root = go.transform;
            while (root.parent) root = root.parent;
            if (OccluderRoots.Contains(root.name)) return true;

            // Objects whose own name starts with a small-prop prefix are occludees only.
            if (OccludeeOnlyPrefixes.Any(prefix =>
                go.name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)))
                return false;

            // Use bounding-box volume as the heuristic: solid objects > 1 m³ are occluders.
            var bounds = renderer.bounds;
            var volume = bounds.size.x * bounds.size.y * bounds.size.z;
            return volume > 1f &&
                   bounds.size.x > 0.6f &&
                   bounds.size.y > 0.6f &&
                   bounds.size.z > 0.6f;
        }

        private static bool IsTransparent(Material m)
        {
            if (!m) return false;
            var mode = m.GetTag("RenderType", false);
            if (mode is "Transparent" or "TransparentCutout") return true;
            if (m.HasProperty("_Surface") && (int)m.GetFloat("_Surface") == 1) return true;
            return false;
        }

        private static bool IsForestPrototype(GameObject go)
        {
            // Tree prototype prefabs live under Assets/TheLastWatcher/Generated/Prefabs/
            var path = AssetDatabase.GetAssetPath(go);
            return path.Contains("Generated/Prefabs/Tree_");
        }
    }
}
