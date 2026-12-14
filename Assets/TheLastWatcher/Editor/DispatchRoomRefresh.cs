using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static class DispatchRoomRefresh
    {
        [MenuItem("The Last Watch/Refresh dispatch rooms")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/LastWatchPrototype.unity");
            LWAssets.Begin();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            var posts = GameObject.Find("Reserve security cameras").transform.Cast<Transform>().ToArray();
            var surveillance = new SerializedObject(Object.FindAnyObjectByType<SurveillanceMonitor>());
            var poleViews = surveillance.FindProperty("towerPoleViews");
            poleViews.arraySize = 4;
            var slot = 0;
            foreach (var (roomName, first, second, suffix) in new[]
            {
                ("Prototype-Tower-Room", "CAM 05", "CAM 11", "North"),
                ("South watchtower", "CAM 02", "CAM 12", "South")
            })
            {
                var room = GameObject.Find(roomName).transform;
                RestoreRoof(room, suffix);
                Furnish(room);
                poleViews.GetArrayElementAtIndex(slot++).objectReferenceValue =
                    PlaceCamera(posts.Single(post => post.name.StartsWith(second, StringComparison.Ordinal)), room, terrain, 1);
                poleViews.GetArrayElementAtIndex(slot++).objectReferenceValue =
                    PlaceCamera(posts.Single(post => post.name.StartsWith(first, StringComparison.Ordinal)), room, terrain, -1);
            }
            surveillance.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Dispatch room scene could not be saved.");
            AssetDatabase.SaveAssets();
        }

        private static void RestoreRoof(Transform room, string suffix)
        {
            var exterior = room.Find("Steel exterior");
            var upper = exterior.Find("Watchtower_Steel");
            var source = upper.GetComponent<MeshFilter>().sharedMesh;
            var vertices = source.vertices;
            var indices = source.triangles;
            var underside = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            for (var i = 0; i < indices.Length; i += 3)
            {
                var a = vertices[indices[i]];
                var b = vertices[indices[i + 1]];
                var c = vertices[indices[i + 2]];
                // Only the hip panels begin at the roof eave. The steel mesh also contains cabin trim.
                var low = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
                var normal = Vector3.Cross(b - a, c - a);
                if (Mathf.Abs(low - 4.03f) > .002f || Mathf.Abs(normal.y) < 1f) continue;
                foreach (var point in normal.y > 0f ? new[] { a, c, b } : new[] { a, b, c })
                {
                    triangles.Add(underside.Count);
                    underside.Add(point - Vector3.up * .025f);
                    uv.Add(new Vector2(point.x, point.z) * .35f);
                }
            }
            if (triangles.Count != 18) throw new InvalidOperationException($"Expected six roof triangles for {room.name}, got {triangles.Count / 3}.");
            var mesh = LWAssets.MeshAsset("DispatchRoofSoffit_" + suffix);
            mesh.Clear();
            mesh.SetVertices(underside);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var soffit = exterior.Find("Closed roof soffit");
            if (!soffit)
            {
                soffit = new GameObject("Closed roof soffit", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                soffit.SetParent(exterior, false);
            }
            soffit.GetComponent<MeshFilter>().sharedMesh = mesh;
            soffit.GetComponent<MeshRenderer>().sharedMaterial = upper.GetComponent<MeshRenderer>().sharedMaterial;
            soffit.gameObject.isStatic = true;
        }

        private static Transform PlaceCamera(Transform post, Transform room, Terrain terrain, int side)
        {
            var axis = new Vector3(side, 0, side).normalized;
            var center = room.position;
            float Ground(Vector3 point) => terrain.SampleHeight(point) + terrain.GetPosition().y;
            var foot = center + axis * 39f;
            foot.y = Ground(foot) - .05f;
            var eye = Mathf.Max(center.y + 3.5f, foot.y + 3.05f);
            var subject = new Vector3(center.x, (Ground(center) + center.y + 5.55f) * .5f, center.z);
            post.position = foot;
            var head = post.Find("Camera head");
            var pole = post.Find("Camera pole");
            var height = eye - foot.y - .20f;
            pole.localPosition = Vector3.up * (height * .5f);
            pole.localScale = new Vector3(.36f, height * .5f, .36f);
            head.position = new Vector3(foot.x, eye, foot.z);
            head.rotation = Quaternion.LookRotation(subject - head.position);
            var band = post.Find("Identification band");
            if (band) band.localPosition = Vector3.up * (height - .85f);
            var lamp = post.Find("Sector spotlight housing");
            if (lamp)
            {
                lamp.localPosition = new Vector3(0, height - 1.5f, .28f);
                lamp.rotation = Quaternion.LookRotation(center - Vector3.up * 5f - lamp.position);
            }
            var sensor = post.Find("Tracking sensor");
            if (sensor) sensor.rotation = Quaternion.Euler(0, head.eulerAngles.y, 0);
            var lens = head.Find("Tower camera viewpoint");
            if (!lens)
            {
                lens = new GameObject("Tower camera viewpoint").transform;
                lens.SetParent(head, false);
            }
            lens.localPosition = Vector3.forward * .80f;
            return lens;
        }

        private static void Furnish(Transform room)
        {
            var steel = LWAssets.Mat("Dispatch_PowderCoat", new Color(.12f,.14f,.14f), .27f,.2f);
            var walnut = LWAssets.Mat("Dispatch_Walnut", new Color(.31f,.21f,.14f), .28f);
            var canvas = LWAssets.Mat("Dispatch_Canvas", new Color(.32f,.29f,.24f), .08f);
            var linen = LWAssets.Mat("Dispatch_Linen", new Color(.67f,.62f,.53f), .12f);
            var sage = LWAssets.Mat("Dispatch_Appliance", new Color(.34f,.38f,.35f), .32f,.16f);
            var brass = LWAssets.Mat("Dispatch_Brass", new Color(.46f,.35f,.21f), .39f,.42f);
            var amber = LWAssets.Emissive("Dispatch_Amber", new Color(.68f,.34f,.085f), 1.35f);
            const string textures = "Assets/TheLastWatcher/Generated/Textures/";
            walnut.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Reserve_Surface_Timber.png");
            walnut.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Reserve_Surface_Timber_Normal.png"));
            walnut.SetFloat("_BumpScale", .32f);
            walnut.EnableKeyword("_NORMALMAP");
            canvas.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "Reserve_Surface_Canvas.png");
            linen.mainTexture = canvas.mainTexture;
            ReserveFieldPass.Furnish(room, steel, walnut, canvas, linen, sage);
            var group = room.Find("Dispatch furnishings");
            Transform Shape(Transform parent, string name, Vector3 center, Vector3 size, Material material,
                PrimitiveType shape = PrimitiveType.Cube) =>
                ReserveFieldPass.Part(parent, name, shape, center, size, material);
            Transform Box(Transform parent, string name, float x, float y, float z,
                float w, float h, float d, Material material) =>
                Shape(parent, name, new Vector3(x,y,z), new Vector3(w,h,d), material);

            Box(group,"Woven floor runner",.45f,.023f,.40f,3.84f,.024f,4.50f,canvas);
            foreach (var x in new[] { -1.42f, 2.32f })
                Box(group,"Runner bound edge",x,.037f,.40f,.033f,.008f,4.47f,linen);

            var bed = group.Find("Duty bed");
            bed.Find("Pillow").gameObject.SetActive(false);
            Shape(bed,"Soft pillow",new Vector3(0,.573f,-.69f),new Vector3(.72f,.21f,.39f),linen,PrimitiveType.Sphere);
            Box(bed,"Rolled top of blanket",0,.594f,-.32f,.96f,.045f,.15f,canvas);
            Box(bed,"Headboard",0,.47f,-1.055f,1.05f,.56f,.085f,walnut);
            foreach (var x in new[] { -.487f,.487f })
                Box(bed,"Blanket drop",x,.492f,.28f,.024f,.17f,1.32f,canvas);

            var notes = group.Find("Writing desk");
            Box(notes,"Shelf",0,.21f,0,.61f,.045f,1.14f,walnut);
            Box(notes,"Coffee maker",-.075f,.95f,-.41f,.25f,.31f,.23f,steel);
            Box(notes,"Carafe bay",.057f,.90f,-.41f,.024f,.16f,.18f,sage);
            Shape(notes,"Coffee mug",new Vector3(.18f,.855f,-.16f),new Vector3(.084f,.053f,.084f),linen,PrimitiveType.Cylinder);
            for (var i = 0; i < 4; i++)
            {
                Box(notes,"Field manual",.055f,.255f + i * .038f,.23f,.36f,.034f,.25f,
                    i % 2 == 0 ? sage : walnut).localRotation = Quaternion.Euler(0, i * 4f - 6f, 0);
                Box(notes,"Paper block",.062f,.255f + i * .038f,.23f,.352f,.024f,.238f,linen)
                    .localRotation = Quaternion.Euler(0,i * 4f - 6f,0);
            }

            var locker = group.Find("Uniform locker");
            for (var i = 0; i < 5; i++)
                Box(locker,"Locker ventilation slot",-.385f,1.74f - .045f * i,-.02f,.012f,.012f,.26f,steel);
            var files = group.Find("Shift logs and document cabinet");
            for (var i = 0; i < 3; i++)
                Box(files,"Drawer pull",0,.178f + i * .31f,-.365f,.20f,.027f,.038f,brass);

            var chair = group.Find("Dispatch chair");
            chair.Find("Seat cushion").gameObject.SetActive(false);
            chair.Find("Back rest").gameObject.SetActive(false);
            Shape(chair,"Upholstered seat",new Vector3(0,.488f,0),new Vector3(.59f,.17f,.55f),canvas,PrimitiveType.Sphere);
            Shape(chair,"Upholstered high back",new Vector3(0,.91f,-.254f),new Vector3(.59f,.78f,.18f),canvas,PrimitiveType.Sphere)
                .localRotation = Quaternion.Euler(-9,0,0);
            foreach (var x in new[] { -.29f,.29f })
            {
                Box(chair,"Arm support",x,.574f,-.04f,.040f,.21f,.039f,steel);
                Box(chair,"Padded armrest",x,.685f,.015f,.073f,.036f,.27f,canvas);
            }

            Box(group,"Radio sideboard",-3.80f,.39f,2.35f,.69f,.78f,.88f,steel);
            Box(group,"Receiver and power supply",-3.80f,.90f,2.35f,.59f,.22f,.76f,sage);
            // Work in room coordinates so the sideboard and its details keep real-world dimensions.
            Box(group,"Receiver display",-3.493f,.929f,2.51f,.021f,.063f,.23f,amber);
            for (var i = 0; i < 5; i++)
            {
                Shape(group,"Receiver knob",new Vector3(-3.478f,.86f,2.09f + .095f * i),
                    new Vector3(.046f,.018f,.046f),steel,PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0,0,90);
                Box(group,"Receiver vent",-3.80f,1.013f,2.07f + .037f * i,.34f,.012f,.012f,steel);
            }
            Box(group,"Sideboard pull",-3.445f,.56f,2.38f,.035f,.035f,.20f,brass);

            var terminal = room.Find("Watch-Terminal");
            var oldConsole = terminal.Find("Radio patch panel");
            if (oldConsole) Object.DestroyImmediate(oldConsole.gameObject);
            var panel = new GameObject("Radio patch panel").transform;
            panel.SetParent(terminal, false);
            panel.localPosition = new Vector3(.78f, 1.43f, -.135f);
            panel.localRotation = Quaternion.Euler(16f, 0f, 0f);
            Box(panel,"Console enclosure",0,0,0,.38f,.13f,.19f,steel);
            Box(panel,"Channel display",-.065f,.024f,-.099f,.18f,.034f,.008f,amber);
            for (var i = 0; i < 4; i++)
                Box(panel,"Channel key",-.13f + i * .074f,-.024f,-.100f,.039f,.019f,.012f,sage);
            Box(panel,"Selector",.128f,.022f,-.107f,.045f,.043f,.025f,brass);
            StationFurniture.FitReceiver(group);
            if (terminal.Find("Workstation dressing")) StationFurniture.FitTerminal(terminal, room.name == "South watchtower");
            foreach (var detail in panel.GetComponentsInChildren<MeshRenderer>())
                detail.gameObject.isStatic = true;

            foreach (var item in group.GetComponentsInChildren<MeshRenderer>(true))
                item.gameObject.isStatic = true;
        }
    }
}
