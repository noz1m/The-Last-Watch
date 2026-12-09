using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TheLastWatch.Networking.Bootstrap.Editor.NightWatchStation;

namespace TheLastWatch.Networking.Bootstrap.Editor
{
    public static class DispatchLivingArea
    {
        [MenuItem("The Last Watch/Update dispatch living area")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/LastWatch/Watchtower-WeatheredTimber.mat");
            var cabinet = Finish("Station-CabinetDoors", new Color32(103, 76, 55, 255), .25f);
            var metal = Finish("Station-DrawerHardware", new Color32(57, 59, 57, 255), .52f);
            var enamel = Finish("Station-MugEnamel", new Color32(192, 172, 139, 255), .35f);
            var cloth = Finish("Station-FoldedThrow", new Color32(69, 90, 75, 255), .2f);

            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower" })
            {
                var room = GameObject.Find(name).transform;
                var group = ReplaceGroup(room, "Dispatch living area");
                var storage = new GameObject("Linen cupboard").transform;
                storage.SetParent(group, false);
                storage.SetLocalPositionAndRotation(new Vector3(-4.40f, 0, -.80f), Quaternion.Euler(0, 90, 0));
                Part(storage, "Cupboard case", new Vector3(0, .58f, 0), new Vector3(.92f, 1.16f, .47f), oak);
                Part(storage, "Cupboard top", new Vector3(0, 1.17f, 0), new Vector3(.96f, .045f, .51f), oak);
                foreach (var x in new[] { -.226f, .226f })
                {
                    Part(storage, "Paneled door", new Vector3(x, .62f, .249f), new Vector3(.43f, 1.0f, .04f), cabinet);
                    Part(storage, "Inset panel", new Vector3(x, .62f, .274f), new Vector3(.31f, .82f, .018f), oak);
                    Part(storage, "Cupboard handle", new Vector3(x * .24f, .68f, .292f), new Vector3(.021f, .13f, .045f), metal);
                }
                var collider = storage.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0, .59f, .015f);
                collider.size = new Vector3(.96f, 1.18f, .54f);
                Part(storage, "Folded blanket", new Vector3(.18f, 1.23f, -.025f), new Vector3(.37f, .075f, .27f), cloth);
                Part(storage, "Enamel cup", new Vector3(-.24f, 1.239f, .055f), new Vector3(.095f, .048f, .095f), enamel, 0f, PrimitiveType.Cylinder);
                Part(storage, "Cup rim", new Vector3(-.24f, 1.29f, .055f), new Vector3(.1f, .004f, .1f), metal, 0f, PrimitiveType.Cylinder);

                var fixtures = room.Find("Night station fixtures");
                var second = ReplaceGroup(fixtures, "Second pendant");
                second.localPosition = new Vector3(-2.60f, 0, -5.85f);
                foreach (var part in new[] { "Pendant stem", "Pendant shroud", "Pendant diffuser", "Pendant warm pool" })
                {
                    var original = fixtures.Find(part);
                    var clone = Object.Instantiate(original.gameObject, second, false);
                    clone.name = part;
                }
                Aim(fixtures.Find("Pendant warm pool").GetComponent<Light>(), new Vector3(.2f, -1, -.38f));
                Aim(second.Find("Pendant warm pool").GetComponent<Light>(), new Vector3(-.2f, -1, .38f));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save the dispatch living area.");
            AssetDatabase.SaveAssets();
        }

        private static void Aim(Light lamp, Vector3 direction)
        {
            lamp.type = LightType.Spot;
            lamp.transform.localRotation = Quaternion.LookRotation(direction);
            lamp.intensity = 6.5f;
            lamp.range = 8.2f;
            lamp.spotAngle = 120f;
            lamp.innerSpotAngle = 82f;
        }
    }
}
