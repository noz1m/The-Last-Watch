using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static class InstallDispatchInterior
    {
        private const string Model = "Assets/TheLastWatcher/Generated/DispatchInterior/DispatchInterior.fbx";
        private const string Textures = "Assets/TheLastWatcher/Generated/Textures/";

        [MenuItem("The Last Watch/Install modeled dispatch interior")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (!model) throw new InvalidOperationException("Dispatch interior FBX is missing.");
            LWAssets.Begin();
            var timber = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Reserve_Surface_Timber.png");
            var timberNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Reserve_Surface_Timber_Normal.png");
            var canvas = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Reserve_Surface_Canvas.png");
            var oak = new Material[8];
            var tones = new[] { .66f, .76f, .85f, .93f, 1f, 1.08f, 1.17f, 1.25f };
            for (var i = 0; i < oak.Length; i++)
                oak[i] = Surface($"DispatchModel_Oak_{i}", new Color(.55f, .37f, .25f) * tones[i], .32f, timber, timberNormal);
            var cloth = Surface("DispatchModel_StoneLinen", new Color(.70f,.65f,.54f), .12f, canvas);
            var fridge = LWAssets.Mat("DispatchModel_RefrigeratorEnamel", new Color(.67f,.78f,.76f), .28f);
            var slate = Surface("DispatchModel_SlateWool", new Color(.24f,.33f,.37f), .1f, canvas);
            var olive = Surface("DispatchModel_OliveCanvas", new Color(.34f,.38f,.23f), .1f, canvas);
            var stained = Surface("DispatchModel_StainedTrim", new Color(.25f,.19f,.14f), .25f, timber);
            var violet = LWAssets.Mat("DispatchModel_Plum", new Color(.34f,.25f,.40f), .4f, .2f);
            var graphite = LWAssets.Mat("DispatchModel_Graphite", new Color(.14f,.17f,.18f), .37f, .32f);
            var nickel = LWAssets.Mat("DispatchModel_Nickel", new Color(.51f,.53f,.53f), .5f, .65f);
            var paper = LWAssets.Mat("DispatchModel_Paper", new Color(.8f,.72f,.55f), .15f);
            var rug = Surface("DispatchModel_Rug", new Color(.42f,.36f,.29f), .1f, canvas);
            Material Finish(string name)
            {
                if (name.Contains("Oak board", StringComparison.Ordinal) &&
                    int.TryParse(name.Substring(name.LastIndexOf(' ') + 1), out var shade) && shade < oak.Length)
                    return oak[shade];
                if (name.Contains("Stone linen", StringComparison.OrdinalIgnoreCase)) return cloth;
                if (name.Contains("slate", StringComparison.OrdinalIgnoreCase)) return slate;
                if (name.Contains("olive", StringComparison.OrdinalIgnoreCase)) return olive;
                if (name.Contains("stained", StringComparison.OrdinalIgnoreCase)) return stained;
                if (name.Contains("blue spruce", StringComparison.OrdinalIgnoreCase)) return fridge;
                if (name.Contains("plum", StringComparison.OrdinalIgnoreCase)) return violet;
                if (name.Contains("nickel", StringComparison.OrdinalIgnoreCase)) return nickel;
                if (name.Contains("ivory", StringComparison.OrdinalIgnoreCase)) return paper;
                if (name.Contains("woven", StringComparison.OrdinalIgnoreCase)) return rug;
                return graphite;
            }

            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower" })
            {
                var room = GameObject.Find(name).transform;
                var old = room.Find("Modeled dispatch interior");
                if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var furniture = room.Find("Dispatch furnishings");
                foreach (Transform item in furniture)
                    item.gameObject.SetActive(item.name == "Dispatch chair" || item.name == "Radio sideboard" ||
                        item.name == "Sideboard pull" || item.name.StartsWith("Receiver ", StringComparison.Ordinal));
                var fixtures = room.Find("Night station fixtures");
                if (fixtures)
                    foreach (Transform item in fixtures)
                        if (item.name == "Ceiling joist") item.gameObject.SetActive(false);

                var installed = new GameObject("Modeled dispatch interior");
                installed.transform.SetParent(room, false);
                var geometry = (GameObject)PrefabUtility.InstantiatePrefab(model, installed.transform);
                geometry.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 180, 0));
                geometry.transform.localScale = Vector3.one;
                var renderers = installed.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length < 12) throw new InvalidOperationException("Missing material groups in modeled interior.");
                foreach (var mesh in renderers)
                {
                    mesh.sharedMaterial = Finish(mesh.name);
                    GameObjectUtility.SetStaticEditorFlags(mesh.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                }
                var bounds = new Bounds();
                var first = true;
                foreach (var mesh in renderers)
                {
                    var local = mesh.GetComponent<MeshFilter>().sharedMesh.bounds;
                    for (var corner = 0; corner < 8; corner++)
                    {
                        var point = room.InverseTransformPoint(mesh.transform.TransformPoint(new Vector3(
                            (corner & 1) == 0 ? local.min.x : local.max.x,
                            (corner & 2) == 0 ? local.min.y : local.max.y,
                            (corner & 4) == 0 ? local.min.z : local.max.z)));
                        if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                        else bounds.Encapsulate(point);
                    }
                }
                if (bounds.size.x < 9.75f || bounds.size.x > 10.1f ||
                    bounds.size.z < 9.75f || bounds.size.z > 10.1f || bounds.size.y < 3.85f || bounds.size.y > 4.2f)
                    throw new InvalidOperationException($"Unexpected imported dimensions: {bounds.size}");
                AddCollision(installed.transform, "Bed A", new Vector3(-3.05f,.29f,-3.03f), new Vector3(1.1f,.58f,2.14f));
                AddCollision(installed.transform, "Lockers", new Vector3(4.36f,1.04f,1.53f), new Vector3(.73f,2.08f,1.03f));
                AddCollision(installed.transform, "Refrigerator", new Vector3(4.33f,.735f,-.92f), new Vector3(.73f,1.47f,1.03f));
                AddCollision(installed.transform, "Writing desk right", new Vector3(3.57f,.375f,3.64f), new Vector3(1.78f,.75f,.78f));
                StationFurniture.FitWritingDesk(installed.transform.Find("Writing desk right"));
                ReserveHardwareDetail.ClearWindowPanes(room);
                Debug.Log($"Dispatch interior installed in {name}: {renderers.Length} material groups, {bounds.size} m");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dispatch interiors.");
            AssetDatabase.SaveAssets();
        }

        private static Material Surface(string name, Color tint, float smoothness, Texture texture, Texture normal = null)
        {
            tint.a = 1;
            var material = LWAssets.Mat(name, tint, smoothness);
            material.mainTexture = texture;
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", .36f);
                material.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddCollision(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var collider = new GameObject(name, typeof(BoxCollider));
            collider.transform.SetParent(parent, false);
            collider.transform.localPosition = center;
            collider.GetComponent<BoxCollider>().size = size;
        }
    }
}
