using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TheLastWatch.Networking.Bootstrap;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        public static void BakeStationPass()
        {
            var scene = EditorSceneManager.OpenScene(ModelScene);
            LWAssets.Begin();
            foreach (var tower in new[]{"Prototype-Tower-Room","South watchtower"})
                StationLighting.ArrangeLights(Find(tower));

            var ivory = LWAssets.Mat("FleetIvory", new Color32(224,226,217,255), .55f,.12f);
            var green = LWAssets.Mat("FleetPine", new Color32(23,88,66,255), .41f);
            var orange = LWAssets.Mat("FleetVermilion", new Color32(218,60,27,255), .44f);
            foreach (var fleet in new[]{"Park Ranger SUV","Ambulance at adjacent bay"})
            {
                var car = Find(fleet);
                var patrol = fleet == "Park Ranger SUV";
                if (patrol) car.localScale = new Vector3(.96f,.8f,.92f);
                foreach (var part in new[]{"Modeled vehicle close","Modeled vehicle distance"})
                {
                    var body = car.Find(part).GetComponent<Renderer>();
                    var finishes = body.sharedMaterials;
                    finishes[0] = ivory;
                    body.sharedMaterials = finishes;
                }
                var markings = new MeshBuilder(1);
                foreach (var side in new[]{-1,1})
                {
                    Box(markings,0,new Vector3(side*1.054f,1.02f,.12f),new Vector3(.012f,.17f,5.17f));
                    Box(markings,0,new Vector3(side*1.054f,1.137f,.12f),new Vector3(.012f,.018f,5.17f));
                    if (!patrol)
                    {
                        Box(markings,0,new Vector3(side*1.055f,.772f,.37f),new Vector3(.014f,.12f,.51f));
                        Box(markings,0,new Vector3(side*1.055f,.72f,.37f),new Vector3(.014f,.28f,.12f));
                    }
                }
                var bands = InstallMesh(car,"Fleet markings",SaveMesh(markings,patrol?"PatrolBands":"MedicBands"),patrol?green:orange);
                bands.shadowCastingMode = ShadowCastingMode.Off;
                var group = car.GetComponent<LODGroup>();
                var levels = group.GetLODs();
                // One renderer per level, with a shared mesh to keep the markings through LOD transitions.
                for (int i=0;i<levels.Length;i++)
                {
                    var stripe = i==0 ? bands : InstallMesh(car,"Fleet markings distant",bands.GetComponent<MeshFilter>().sharedMesh,bands.sharedMaterial);
                    stripe.shadowCastingMode = ShadowCastingMode.Off;
                    levels[i].renderers = levels[i].renderers.Where(r=>r!=stripe).Append(stripe).ToArray();
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
            }

            var motel = Find("Three motel wings");
            var trim = new MeshBuilder(2);
            var lit = LWAssets.Emissive("LodgeCurtainLight",new Color32(208,143,83,255),.56f);
            var cedar = LWAssets.Mat("LodgeCedarTrim",new Color32(104,64,43,255),.22f);
            foreach (Transform bay in motel)
            {
                if (!bay.name.EndsWith("courtyard entrance")) continue;
                int key = int.Parse(bay.name.Split(' ')[1]);
                bay.Find("Individual room door").GetComponent<Renderer>().sharedMaterial = green;
                if ((key*7)%11 < 4) bay.Find("Room window").GetComponent<Renderer>().sharedMaterial = lit;
                void Detail(int slot,Vector3 p,Vector3 size) =>
                    Box(trim,slot,bay.localPosition+bay.localRotation*p,size,bay.localRotation);
                Detail(0,new Vector3(-1.06f,2.52f,.36f),new Vector3(2.58f,.105f,.76f));
                foreach (int sign in new[]{-1,1})
                {
                    Detail(0,new Vector3(-1.06f+sign*.87f,2.365f,.24f),new Vector3(.1f,.22f,.41f));
                    Detail(1,new Vector3(1.45f+sign*1.11f,1.4f,.146f),new Vector3(.39f,1.15f,.014f));
                }
            }
            var blinds = LWAssets.Mat("LodgeLinen",new Color32(181,155,116,255),.08f);
            InstallMesh(motel,"Cedar entry canopies and curtains",SaveMesh(trim,"LodgeEntries"),cedar,blinds).shadowCastingMode = ShadowCastingMode.Off;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Station save failed");
            AssetDatabase.SaveAssets();
        }
    }
}
