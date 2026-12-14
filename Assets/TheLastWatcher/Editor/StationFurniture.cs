using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    // Bake static collision into the scene. The interaction triggers remain separate.
    public static class StationFurniture
    {
        [MenuItem("The Last Watch/Update dispatch furniture")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            foreach (var name in new[] {"Prototype-Tower-Room", "South watchtower"})
            {
                var room = GameObject.Find(name).transform;
                FitReceiver(room.Find("Dispatch furnishings"));
                FitTerminal(room.Find("Watch-Terminal"), name == "South watchtower");
                FitWritingDesk(room.Find("Modeled dispatch interior/Writing desk right"));
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save dispatch furniture");
        }

        private static BoxCollider Box(Transform item, Vector3 size)
        {
            if (!item.TryGetComponent<BoxCollider>(out var collider))
                collider = item.gameObject.AddComponent<BoxCollider>();
            collider.enabled = true;
            collider.isTrigger = false;
            collider.center = Vector3.zero;
            collider.size = size;
            return collider;
        }

        private static Transform Part(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var item = parent.Find(name);
            if (!item)
            {
                item = new GameObject(name).transform;
                item.SetParent(parent,false);
            }
            item.localPosition = position;
            Box(item,size);
            return item;
        }

        internal static void FitReceiver(Transform group)
        {
            var cabinet = group.Find("Radio sideboard");
            var receiver = group.Find("Receiver and power supply");
            Box(cabinet,Vector3.one);
            Box(receiver,Vector3.one);
            float surface = cabinet.localPosition.y + cabinet.localScale.y / 2;
            float correction = surface + receiver.localScale.y / 2 - receiver.localPosition.y;
            foreach (Transform part in group)
                if (part == receiver || part.name is "Receiver display" or "Receiver knob" or "Receiver vent")
                    part.localPosition += Vector3.up * correction;
        }

        internal static void FitTerminal(Transform terminal, bool south)
        {
            var top = terminal.Find("Worktop");
            Box(top,Vector3.one);
            var surface = top.localPosition.y + top.localScale.y / 2;
            var equipment = terminal.Find("Night desk equipment");
            var obsolete = equipment.Find("Desk trestle");
            if (obsolete) obsolete.gameObject.SetActive(false);
            Box(equipment.Find("Drawer cabinet"),Vector3.one);

            // The left pedestal, rear brace and transceiver are merged by material during dressing.
            var supports = terminal.Find("Workstation dressing");
            var bottom = -terminal.localPosition.y;
            var height = surface - top.localScale.y - bottom;
            Part(supports,"Left pedestal",new Vector3(-1.10f,bottom+height/2,.02f),new Vector3(.62f,height,.68f));
            Part(supports,"Rear brace",new Vector3(-.06f,bottom+height*.63f,.33f),new Vector3(1.44f,height*.677f,.02f));
            Part(supports,"Desk transceiver",new Vector3(south ? -1.12f : -1.08f,surface+.039f,south ? -.30f : -.16f),
                new Vector3(.28f,.078f,.24f)).localRotation = Quaternion.Euler(0,south ? 4 : 6,0);
            var panel = terminal.Find("Radio patch panel");
            if (!panel) return;
            var enclosure = panel.Find("Console enclosure");
            Box(enclosure,Vector3.one);
            // Keep the tilted panel between the monitor foot and the shift log.
            panel.localScale = Vector3.one * .78f;
            var extent = enclosure.localScale * .39f;
            var rise = Mathf.Abs((panel.localRotation * Vector3.up).y)*extent.y +
                       Mathf.Abs((panel.localRotation * Vector3.forward).y)*extent.z;
            panel.localPosition = new Vector3(.84f,surface+rise,-.17f);
        }

        internal static void FitWritingDesk(Transform desk)
        {
            // DispatchInterior.fbx has a 9 cm oak top and four separate posts.
            desk.localPosition = new Vector3(3.57f,.707f,3.64f);
            Box(desk,new Vector3(1.78f,.09f,.78f));
            foreach (int x in new[] {-1,1})
            foreach (int z in new[] {-1,1})
                Part(desk,$"Post {x} {z}",new Vector3(.79f*x,-.375f,.28f*z),new Vector3(.09f,.664f,.09f));
        }
    }
}
