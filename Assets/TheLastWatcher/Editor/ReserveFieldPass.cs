using System.Linq;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class ReserveFieldPass
    {
        [MenuItem("The Last Watch/Apply reserve field update")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            if (GameObject.Find("Prototype-Tower-Room").transform.Find("Dispatch furnishings"))
            {
                Debug.Log("The reserve field update is already installed.");
                return;
            }
            LWAssets.Begin();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var metal = LWAssets.Mat("Field_DarkSteel", new Color(.14f,.17f,.17f), .42f, .45f);
            var timber = LWAssets.Mat("Field_OiledTimber", new Color(.34f,.22f,.14f), .33f);
            var fabric = LWAssets.Mat("Field_Canvas", new Color(.27f,.31f,.23f), .12f);
            var linen = LWAssets.Mat("Field_Linen", new Color(.72f,.70f,.61f), .16f);
            var appliance = LWAssets.Mat("Field_Appliance", new Color(.56f,.61f,.60f), .41f, .21f);
            var cameraPosts = GameObject.Find("Reserve security cameras").transform;
            foreach (Transform post in cameraPosts)
            {
                var head = post.Find("Camera head");
                var pole = post.Find("Camera pole");
                if (!head || !pole) continue;
                var index = post.name.Length >= 6 ? post.name.Substring(0, 6) : post.name;
                var towerPost = index == "CAM 02" || index == "CAM 05" || index == "CAM 11" || index == "CAM 12";
                if (!towerPost) continue;
                var headPose = head.position;
                var footing = post.position;
                footing.y = terrain.SampleHeight(footing) + terrain.GetPosition().y - .05f;
                post.position = footing;
                head.position = headPose;
                var height = Mathf.Max(1f, post.InverseTransformPoint(headPose).y - .20f);
                pole.gameObject.SetActive(true);
                pole.localPosition = Vector3.up * height * .5f;
                pole.localScale = new Vector3(.36f, height * .5f, .36f);
                var foot = post.Find("Concrete foot");
                if (foot) foot.gameObject.SetActive(true);
                var band = post.Find("Identification band");
                if (band)
                {
                    band.gameObject.SetActive(true);
                    band.localPosition = Vector3.up * (height - .85f);
                    band.GetComponent<MeshRenderer>().sharedMaterial = metal;
                }
                var sensor = post.Find("Tracking sensor");
                if (sensor) sensor.GetComponent<MeshRenderer>().sharedMaterial = appliance;
                var lamp = Part(post, "Sector spotlight housing", PrimitiveType.Cube,
                    new Vector3(0, height - 1.5f, .28f), new Vector3(.76f,.37f,.24f), metal);
                var target = index == "CAM 02" || index == "CAM 12" ? GameObject.Find("South tower stairs") : GameObject.Find("Tower approach");
                lamp.rotation = Quaternion.LookRotation(target.transform.position + Vector3.up - lamp.position);
                Part(lamp, "Frosted lens", PrimitiveType.Cube, new Vector3(0,0,.52f), new Vector3(.88f,.78f,.05f), appliance);
                var source = Child(lamp, "Sector spotlight");
                source.localPosition = new Vector3(0, 0, .61f);
                var light = source.gameObject.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f,.92f,.78f);
                light.intensity = 10f;
                light.range = 69f;
                light.spotAngle = 62f;
                light.shadows = LightShadows.None;
                light.enabled = false;
            }

            foreach (Transform site in GameObject.Find("Reserve-Signals").transform)
            {
                var ground = site.position;
                ground.y = terrain.SampleHeight(ground) + terrain.GetPosition().y;
                site.position = ground;
                foreach (Transform beacon in site)
                {
                    var lens = beacon.Find("Lens");
                    var trace = beacon.Find("Signal trace");
                    if (!lens || !trace) continue;
                    var signal = lens.GetComponent<MeshRenderer>().sharedMaterial;
                    trace.localPosition = Vector3.up * .65f;
                    trace.localScale = new Vector3(.14f,.65f,.14f);
                    trace.GetComponent<MeshRenderer>().sharedMaterial = metal;
                    lens.localPosition = Vector3.up * 1.39f;
                    lens.localScale = new Vector3(.20f,.11f,.20f);
                    lens.localRotation = Quaternion.identity;
                    Part(beacon, "Beacon collar", PrimitiveType.Cylinder, Vector3.up * 1.29f,
                        new Vector3(.25f,.035f,.25f), metal);
                    Part(beacon, "Reflector", PrimitiveType.Cube, new Vector3(0,1.11f,-.071f),
                        new Vector3(.09f,.14f,.015f), signal);
                }
            }

            foreach (var name in new[] { "Tower approach", "South tower stairs" })
                FixLanding(GameObject.Find(name).transform);
            foreach (var name in new[] { "Prototype-Tower-Room", "South watchtower" })
                Furnish(GameObject.Find(name).transform, metal, timber, fabric, linen, appliance);

            var player = Object.FindAnyObjectByType<TowerPlayerController>();
            var playerFields = new SerializedObject(player);
            var view = (Camera)playerFields.FindProperty("playerCamera").objectReferenceValue;
            var flashlight = Child(view.transform, "Personal flashlight");
            flashlight.localPosition = new Vector3(.27f,-.19f,.48f);
            flashlight.localRotation = Quaternion.Euler(90f,0,0);
            Part(flashlight, "Grip", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.075f,.095f,.075f), metal);
            Part(flashlight, "Lens collar", PrimitiveType.Cylinder, new Vector3(0,.10f,0), new Vector3(.112f,.033f,.112f), metal);
            Part(flashlight, "Lens", PrimitiveType.Cylinder, new Vector3(0,.134f,0), new Vector3(.083f,.004f,.083f), appliance);
            var emitter = Child(flashlight, "Beam");
            emitter.localPosition = Vector3.up * .14f;
            emitter.localRotation = Quaternion.Euler(-90,0,0);
            var beam = emitter.gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 35;
            beam.spotAngle = 49;
            beam.intensity = 4;
            beam.color = new Color(.91f,.96f,1f);
            flashlight.gameObject.SetActive(false);
            playerFields.FindProperty("personalFlashlight").objectReferenceValue = flashlight.gameObject;
            playerFields.ApplyModifiedPropertiesWithoutUndo();

            ReserveVisualUpgrade.ApplyFieldTerrain(terrain);
            AddFieldDetails(terrain, metal, timber, fabric);
            if (!StaticOcclusionCulling.Compute()) Debug.LogWarning("Reserve occlusion bake did not complete.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save field update.");
            AssetDatabase.SaveAssets();
            BakeDispatchChart.Bake();
        }

        public static void FinishInstalledScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            var terrain = Object.FindAnyObjectByType<Terrain>();
            LWAssets.Begin();
            var materials = GameObject.Find("Prototype-Tower-Room").GetComponentsInChildren<MeshRenderer>()
                .Select(renderer => renderer.sharedMaterial).Where(material => material).Distinct().ToArray();
            Material Existing(string name) => materials.First(material => material.name == name);
            AddFieldDetails(terrain, Existing("Field_DarkSteel"), Existing("Field_OiledTimber"), Existing("Field_Canvas"));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save field props.");
            AssetDatabase.SaveAssets();
        }

        private static void AddFieldDetails(Terrain terrain, Material metal, Material wood, Material canvas)
        {
            var frame = LWAssets.Mat("Field_PowderCoat", new Color(.10f,.12f,.12f), .37f,.38f);
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                var vehicle = renderer.transform.parent;
                if (renderer.name != "Body" || !vehicle || !vehicle.Find("Wheel") || !vehicle.Find("Cabin") ||
                    vehicle.Find("Utility fittings")) continue;
                var fittings = Child(vehicle, "Utility fittings");
                var shell = renderer.transform;
                var side = Mathf.Abs(shell.localScale.x) * .5f;
                var depth = Mathf.Abs(shell.localScale.z) * .5f;
                foreach (var sign in new[] { -1f, 1f })
                {
                    Part(fittings, "Running board", PrimitiveType.Cube,
                        new Vector3(sign * (side + .06f), .40f, -.05f),
                        new Vector3(.16f,.07f,Mathf.Min(depth,1.45f)), frame);
                    Part(fittings, "Mud flap", PrimitiveType.Cube,
                        new Vector3(sign * (side - .09f), .35f, -depth + .18f),
                        new Vector3(.29f,.22f,.043f), frame);
                }
                Part(fittings, "Rear step", PrimitiveType.Cube, new Vector3(0,.40f,-depth-.07f),
                    new Vector3(.70f,.07f,.16f), metal);
            }

            var camps = GameObject.Find("Campsites").transform;
            foreach (Transform camp in camps)
            {
                if (!camp.name.StartsWith("Camp_") || camp.Find("Field supply station")) continue;
                var station = Child(camp, "Field supply station");
                var point = camp.TransformPoint(new Vector3(6.2f,0,-4.7f));
                point.y = terrain.SampleHeight(point) + terrain.GetPosition().y;
                station.position = point;
                Part(station, "Raised platform", PrimitiveType.Cube, new Vector3(0,.10f,0),
                    new Vector3(1.18f,.16f,.64f), wood);
                for (var i = 0; i < 2; i++)
                {
                    var x = -.28f + i * .56f;
                    Part(station, "Weatherproof supply case", PrimitiveType.Cube, new Vector3(x,.34f,0),
                        new Vector3(.46f,.32f,.45f), canvas);
                    Part(station, "Reinforced lid", PrimitiveType.Cube, new Vector3(x,.505f,0),
                        new Vector3(.49f,.038f,.48f), frame);
                    Part(station, "Case latch", PrimitiveType.Cube, new Vector3(x,.45f,-.232f),
                        new Vector3(.09f,.08f,.021f), metal);
                }
                foreach (var renderer in station.GetComponentsInChildren<MeshRenderer>())
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
        }

        private static void FixLanding(Transform stair)
        {
            var landing = stair.Find("Lower landing").GetComponent<BoxCollider>();
            if (landing.name == "Lower landing" && landing.center.y > .03f) return;
            var bounds = new Bounds(landing.transform.localPosition, landing.size);
            const float lift = .06f;
            foreach (var filter in stair.Find("Steel exterior").GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var vertices = mesh.vertices;
                var changed = false;
                for (var i = 0; i < vertices.Length; i++)
                {
                    var relative = vertices[i] - bounds.center;
                    var extents = bounds.extents;
                    if (Mathf.Abs(Mathf.Abs(relative.x) - extents.x) > .001f ||
                        Mathf.Abs(Mathf.Abs(relative.y) - extents.y) > .001f ||
                        Mathf.Abs(Mathf.Abs(relative.z) - extents.z) > .001f) continue;
                    if (relative.y > 0) vertices[i].y += lift;
                    changed = true;
                }
                if (!changed) continue;
                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            landing.center += Vector3.up * (lift * .5f);
            landing.size += Vector3.up * lift;
        }

        internal static void Furnish(Transform room, Material metal, Material wood, Material fabric, Material linen, Material steel)
        {
            var old = room.Find("Dispatch furnishings");
            if (old) Object.DestroyImmediate(old.gameObject);
            var set = Child(room, "Dispatch furnishings");
            Transform Unit(string title, Vector3 position) { var item = Child(set,title); item.localPosition = position; return item; }
            void Box(Transform item, string title, float x,float y,float z,float w,float h,float d,Material material, bool solid = false) =>
                Part(item,title,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),material,solid);
            var bed = Unit("Duty bed",new Vector3(-3.55f,0,-2.15f));
            Box(bed,"Bed frame",0,.27f,0,1.03f,.28f,2.1f,wood,true);
            Box(bed,"Mattress",0,.46f,0,.96f,.13f,1.99f,linen);
            Box(bed,"Folded blanket",0,.55f,.28f,.97f,.07f,1.36f,fabric);
            Box(bed,"Pillow",0,.57f,-.68f,.65f,.11f,.34f,linen);
            var notes = Unit("Writing desk",new Vector3(-3.82f,0,1.1f));
            Box(notes,"Top",0,.76f,0,.76f,.08f,1.34f,wood,true);
            foreach (var offset in new[] { -.59f,.59f }) Box(notes,"Support",0,.36f,offset,.62f,.72f,.08f,metal);
            Box(notes,"Duty notes",.06f,.808f,.13f,.28f,.017f,.22f,linen);
            var locker = Unit("Uniform locker", new Vector3(3.95f,0,2.94f));
            Box(locker,"Locker body",0,1f,0,.72f,2f,.63f,metal,true);
            Box(locker,"Inset door",-.367f,1.02f,0,.025f,1.85f,.58f,steel);
            Box(locker,"Latch",-.395f,1.04f,.19f,.04f,.14f,.06f,metal);
            var fridge = Unit("Compact refrigerator",new Vector3(3.95f,0,1.60f));
            Box(fridge,"Fridge body",0,.46f,0,.63f,.92f,.58f,steel,true);
            Box(fridge,"Door gasket",-.322f,.48f,0,.02f,.85f,.54f,metal);
            Box(fridge,"Door",-.347f,.48f,0,.049f,.83f,.53f,steel);
            Box(fridge,"Handle",-.389f,.66f,.16f,.055f,.23f,.04f,metal);
            var files = Unit("Shift logs and document cabinet",new Vector3(-3.55f,0,3.48f));
            Box(files,"Cabinet body",0,.57f,0,.73f,1.14f,.63f,metal,true);
            for (var i = 0; i < 3; i++)
            {
                var y = .24f + i * .31f;
                Box(files,"Drawer face",0,y,-.322f,.66f,.265f,.028f,steel);
                Box(files,"Label holder",0,y,-.35f,.16f,.044f,.023f,linen);
            }
            Box(files,"Station ledger",0,1.174f,0,.34f,.061f,.28f,wood);
            var chair = Unit("Dispatch chair",new Vector3(.95f,0,2.48f));
            Box(chair,"Seat cushion",0,.49f,0,.54f,.11f,.5f,fabric);
            Box(chair,"Back rest",0,.83f,-.24f,.54f,.56f,.105f,fabric);
            Part(chair,"Swivel pedestal",PrimitiveType.Cylinder,Vector3.up * .25f,new Vector3(.075f,.24f,.075f),metal);
            Box(chair,"Base crossbar",0,.068f,0,.65f,.059f,.085f,metal);
            Box(chair,"Base crossbar",0,.068f,0,.085f,.059f,.65f,metal);
            room.Find("Desk interaction point").localPosition = chair.localPosition + Vector3.up * .04f;
        }

        private static Transform Child(Transform parent, string name)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        internal static Transform Part(Transform root, string name, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, bool solid = false)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(root, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(item.GetComponent<Collider>());
            return item.transform;
        }
    }
}
