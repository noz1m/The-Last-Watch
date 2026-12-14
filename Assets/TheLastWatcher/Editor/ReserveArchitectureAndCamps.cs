using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        [MenuItem("Tools/The Last Watch/Bake buildings and camps")]
        public static void BakeArchitectureAndCampsAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(ModelScene);
            var terrain = Object.FindAnyObjectByType<Terrain>();
            if (!terrain) throw new InvalidOperationException("Reserve terrain is missing.");
            LWAssets.Begin();

            var wood = new ReserveQualityUpgrade.Surface("wood_floor_worn");
            var canvas = new ReserveQualityUpgrade.Surface("rough_linen");
            var grit = new ReserveQualityUpgrade.Surface("rocky_trail");
            var painted = new ReserveQualityUpgrade.Surface("painted_metal_shutter");
            var steel = LitSurface("FieldGalvanizedSteel", new Color(.55f,.57f,.55f), .43f, painted, .31f, false);
            steel.SetFloat("_Metallic", .56f);
            var enamel = LitSurface("FieldAgedEnamel", new Color(.32f,.37f,.36f), .31f, painted, .26f, false);
            var timber = LitSurface("FieldPlatformTimber", new Color(.73f,.64f,.52f), .24f, wood, .59f);
            var polymer = LitSurface("FieldCasePolymer",new Color(.41f,.43f,.29f), .25f, grit, .19f, false);
            var fabric = LitSurface("TentZipFabric",new Color(.37f,.35f,.28f), .16f, canvas, .32f);
            var trim = LWAssets.Mat("Built_SealsAndVents",new Color(.17f,.179f,.164f),.27f);

            var motel = ModelNode("Three motel wings");
            var rooms = BakeMotelFittings(motel, steel, enamel, trim);
            BakeServiceFixtures(ModelNode("Convenience store"), steel, enamel, trim, false);
            var hall = ModelNode("Emergency apparatus hall with three bays");
            var facade = hall.Find("Roadside architectural details").GetComponent<MeshRenderer>().sharedMaterials;
            RefineEmergencyHall(facade[0], facade[1], facade[2], facade[3], facade[4], facade[5]);
            BakeServiceFixtures(hall, steel, enamel, trim, true);

            var camps = ModelNode("Campsites");
            var tents = camps.GetComponentsInChildren<Transform>().Where(node => node.name == "Tent").ToArray();
            var closeTent = BakeTent(false);
            var distantTent = BakeTent(true);
            foreach (var tent in tents)
            {
                var material = tent.Find("Modeled canvas close").GetComponent<MeshRenderer>().sharedMaterial;
                PlaceTent(tent, terrain, closeTent, distantTent, material, fabric, trim);
            }

            var stations = camps.GetComponentsInChildren<Transform>()
                .Where(node => node.name == "Field supply station").ToArray();
            var closeStation = BakeSupplyStation(false);
            var distantStation = BakeSupplyStation(true);
            foreach (var station in stations)
                PlaceSupplyStation(station, terrain, closeStation, distantStation, timber, polymer, trim, steel);

            ClearSupplyFootprints(terrain, stations);
            Debug.Log($"RESERVE ARCHITECTURE: {rooms} room entrances, 2 service buildings, " +
                $"{tents.Length} tent entrances, {stations.Length} supply stations.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save buildings and camps.");
            AutonomousBuildMac.BuildStaging();
        }

        private static void AddTentEntrance(MeshBuilder tent, float front)
        {
            // Sewn door and a small covered vent, both sitting forward of the main front panel.
            var z = front + .007f;
            var zip = new Vector3[13];
            for (var i = 0; i < zip.Length; i++)
            {
                var angle = Mathf.PI * i / (zip.Length - 1);
                zip[i] = new Vector3(Mathf.Cos(angle)*.67f,.33f+Mathf.Sin(angle)*.91f,z+.012f);
            }
            var baseLeft = new Vector3(-.67f,-.045f,z+.012f);
            var baseRight = new Vector3(.67f,-.045f,z+.012f);
            Cable(tent,1,.016f,baseRight,zip[0]);
            Cable(tent,1,.016f,zip);
            Cable(tent,1,.016f,zip[^1],baseLeft);
            Cable(tent,1,.016f,baseLeft,baseRight);
            Cable(tent,1,.011f,new Vector3(.018f,-.04f,z+.012f),new Vector3(.018f,1.225f,z+.017f));
            Box(tent,2,new Vector3(.018f,.47f,z+.025f),new Vector3(.024f,.057f,.016f),bevel:.004f);
            Box(tent,2,new Vector3(0,1.405f,z+.006f),new Vector3(.45f,.125f,.027f),bevel:.010f);
            Box(tent,1,new Vector3(0,1.486f,z+.053f),new Vector3(.55f,.059f,.15f),
                Quaternion.Euler(-13f,0,0),bevel:.018f);
            foreach (var x in new[] {-.34f,.34f})
                Box(tent,1,new Vector3(x,.18f,z+.014f),new Vector3(.038f,.17f,.018f),bevel:.005f);
        }

        private static int BakeMotelFittings(Transform motel, Material steel, Material enamel, Material trim)
        {
            var fittings = new MeshBuilder(3);
            var count = 0;
            foreach (var room in motel.Cast<Transform>().Where(node => node.name.EndsWith("courtyard entrance",StringComparison.Ordinal)))
            {
                var door = room.Find("Individual room door");
                if (!door) continue;
                var depth = door.localPosition.z + door.localScale.z*.5f;
                var x = door.localPosition.x;
                var y = door.localPosition.y;
                var width = door.localScale.x;
                var bottom = y - door.localScale.y*.5f;

                void Attach(int mat, float px, float py, float pz, Vector3 size, float bevel = 0f)
                {
                    var center = motel.InverseTransformPoint(room.TransformPoint(new Vector3(px,py,pz)));
                    Box(fittings,mat,center,size,Quaternion.Inverse(motel.rotation)*room.rotation,bevel);
                }

                Attach(0,x,bottom+.104f,depth+.013f,new Vector3(width*.83f,.168f,.026f));
                Attach(2,x+width*.31f,y-.04f,depth+.025f,new Vector3(.061f,.154f,.026f),.008f);
                Attach(0,x+width*.273f,y-.014f,depth+.068f,new Vector3(.107f,.026f,.052f),.010f);
                Attach(1,x,y+.485f,depth+.019f,new Vector3(.056f,.056f,.028f));
                Attach(0,x,bottom+.013f,depth+.040f,new Vector3(width*1.01f,.028f,.088f));
                var window = room.Find("Room window");
                var edge = window.localPosition.z + window.localScale.z*.5f;
                var wx = window.localPosition.x;
                var wy = window.localPosition.y;
                // Recessed blind slats stop above the horizontal glazing bar.
                int slats = 2 + count % 4;
                for (int i = 0; i < slats; i++)
                    Attach(1,wx,wy+.505f-i*.093f,edge+.026f,new Vector3(2.61f,.065f,.045f));
                Attach(0,wx,wy+.637f,edge+.071f,new Vector3(2.96f,.042f,.189f));
                // Through-wall HVAC housing, rubber gasket, stamped vents and drip lip.
                Attach(2,wx,.454f,.085f,new Vector3(1.26f,.465f,.19f));
                Attach(1,wx,.454f,.185f,new Vector3(1.19f,.419f,.17f));
                Attach(2,wx,.46f,.267f,new Vector3(1.075f,.293f,.025f));
                for (int i = 0; i < 5; i++)
                    Attach(0,wx,.354f+i*.052f,.287f,new Vector3(1.035f,.018f,.037f));
                Attach(0,wx,.674f,.206f,new Vector3(1.25f,.028f,.211f));
                count++;
            }
            AddBuildingDetailLevel(motel,"Door hardware and thresholds",fittings,"Stage3_MotelFittings",steel,enamel,trim);
            return count;
        }

        private static void BakeServiceFixtures(Transform building, Material steel,
            Material enamel, Material trim, bool fireStation)
        {
            var model = new MeshBuilder(3);
            var shell = building.Find(fireStation ? "Roof slab" : "Retail shell");
            var cap = shell.localPosition.y + shell.localScale.y*.5f;
            var rear = shell.localPosition.z - shell.localScale.z*.5f;
            var width = shell.localScale.x;
            // Place equipment at the back, clear of the helipad, glazing and customer passages.
            foreach (var side in new[] {-1f,1f})
            {
                var x = side * width*.31f;
                var z = rear + 2.20f;
                Box(model,2,new Vector3(x,cap+.11f,z),new Vector3(2.1f,.21f,1.48f),bevel:.035f);
                Box(model,1,new Vector3(x,cap+.48f,z),new Vector3(1.88f,.62f,1.28f),bevel:.055f);
                Box(model,0,new Vector3(x,cap+.81f,z),new Vector3(1.98f,.093f,1.39f),bevel:.025f);
                Box(model,2,new Vector3(x,cap+.50f,z-.648f),new Vector3(1.56f,.42f,.045f),bevel:.010f);
                for (int louver = 0; louver < 6; louver++)
                    Box(model,0,new Vector3(x,cap+.34f+louver*.064f,z-.676f),new Vector3(1.51f,.021f,.051f));

                var junction = new Vector3(x,1.29f,rear-.085f);
                Box(model,1,junction,new Vector3(.61f,.67f,.20f),bevel:.023f);
                Box(model,0,junction + new Vector3(0,.015f,-.11f),new Vector3(.59f,.64f,.044f),bevel:.015f);
                Box(model,2,junction + new Vector3(.245f,0,-.143f),new Vector3(.078f,.032f,.026f),bevel:.007f);
                Cable(model,0,.034f,junction+new Vector3(-.17f,.32f,-.015f),
                    new Vector3(x-.17f,cap-.21f,rear-.11f),new Vector3(x-.17f,cap+.21f,rear+.28f));
            }
            if (!fireStation)
            {
                foreach (var pane in building.Cast<Transform>().Where(t => t.name == "Storefront glazing"))
                {
                    float x = pane.localPosition.x;
                    float z = pane.localPosition.z + pane.localScale.z*.5f;
                    // Separate awnings leave the entrance sign unobstructed.
                    float offset = Mathf.Abs(x) < 5f ? Mathf.Sign(x)*.23f : 0f;
                    float span = Mathf.Abs(x) < 5f ? 4.06f : 4.52f;
                    var pivot = new Vector3(x+offset,3.31f,z+.51f);
                    Box(model,1,pivot,new Vector3(span,.084f,1.24f),Quaternion.Euler(16f,0,0));
                    Box(model,0,pivot+new Vector3(0,-.202f,.585f),new Vector3(span,.12f,.048f));
                    foreach (float side in new[] {-1f,1f})
                    {
                        float bracket = pivot.x + side*(span*.5f-.13f);
                        Beam(model,0,new Vector3(bracket,2.69f,z+.05f),
                            new Vector3(bracket,3.18f,z+.948f),.048f,.048f);
                        Box(model,2,new Vector3(bracket,2.69f,z+.061f),new Vector3(.102f,.135f,.09f));
                    }
                }
            }
            AddBuildingDetailLevel(building,"Ventilation and service fittings",model,
                fireStation ? "Stage3_FireService" : "Stage3_StoreService",steel,enamel,trim);
        }

        private static Mesh BakeSupplyStation(bool low)
        {
            var model = new MeshBuilder(4);
            foreach (var x in new[] {-.43f,.43f})
            foreach (var z in new[] {-.23f,.23f})
                Box(model,0,new Vector3(x,.032f,z),new Vector3(.135f,.315f,.137f),bevel:low ? 0 : .012f);
            for (var i = 0; i < 5; i++)
                Box(model,0,new Vector3(0,.139f,(i-2)*.126f),new Vector3(1.18f,.076f,.119f));
            foreach (var x in new[] {-.28f,.28f})
            {
                Box(model,1,new Vector3(x,.335f,0),new Vector3(.455f,.324f,.444f),bevel:low ? 0 : .036f);
                Box(model,2,new Vector3(x,.481f,0),new Vector3(.480f,.035f,.466f),bevel:low ? 0 : .015f);
                Box(model,1,new Vector3(x,.522f,0),new Vector3(.49f,.067f,.479f),bevel:low ? 0 : .018f);
                if (low) continue;
                foreach (var side in new[] {-1f,1f})
                {
                    Box(model,2,new Vector3(x+side*.116f,.456f,-.241f),new Vector3(.066f,.109f,.035f),bevel:.009f);
                    Box(model,3,new Vector3(x+side*.116f,.466f,-.262f),new Vector3(.042f,.054f,.016f),bevel:.006f);
                    Box(model,2,new Vector3(x+side*.152f,.557f,0),new Vector3(.041f,.027f,.412f));
                    Box(model,2,new Vector3(x+side*.134f,.486f,.239f),new Vector3(.080f,.061f,.027f),bevel:.008f);
                }
                // Cast ribs and lid recess on each field case.
                foreach (float side in new[] {-1f,1f})
                foreach (float dz in new[] {-.15f,0f,.15f})
                    Box(model,1,new Vector3(x+side*.228f,.326f,dz),new Vector3(.022f,.252f,.031f));
                Box(model,2,new Vector3(x,.554f,0),new Vector3(.185f,.012f,.101f));
                Box(model,3,new Vector3(x,.561f,0),new Vector3(.165f,.007f,.084f));
                Cable(model,2,.020f,new Vector3(x-.094f,.352f,-.225f),new Vector3(x-.068f,.313f,-.257f),
                    new Vector3(x+.068f,.313f,-.257f),new Vector3(x+.094f,.352f,-.225f));
            }
            return SaveMesh(model,low ? "Stage3_FieldStation_Distance" : "Stage3_FieldStation_Close");
        }

        private static void ClearSupplyFootprints(Terrain terrain, Transform[] stations)
        {
            var data = terrain.terrainData;
            var origin = terrain.GetPosition();
            var cellX = data.size.x / data.detailWidth;
            var cellZ = data.size.z / data.detailHeight;
            var cells = new HashSet<Vector2Int>();
            foreach (var station in stations)
            {
                var bounds = station.Find("Field platform close").GetComponent<MeshRenderer>().bounds;
                var minX = Mathf.Max(0, Mathf.FloorToInt((bounds.min.x - origin.x - .25f) / cellX));
                var maxX = Mathf.Min(data.detailWidth - 1, Mathf.FloorToInt((bounds.max.x - origin.x + .25f) / cellX));
                var minZ = Mathf.Max(0, Mathf.FloorToInt((bounds.min.z - origin.z - .25f) / cellZ));
                var maxZ = Mathf.Min(data.detailHeight - 1, Mathf.FloorToInt((bounds.max.z - origin.z + .25f) / cellZ));
                for (var x = minX; x <= maxX; x++)
                for (var z = minZ; z <= maxZ; z++)
                    cells.Add(new Vector2Int(x,z));
            }
            for (var layer = 0; layer < data.detailPrototypes.Length; layer++)
            {
                var map = data.GetDetailLayer(0,0,data.detailWidth,data.detailHeight,layer);
                var changed = false;
                foreach (var cell in cells)
                {
                    if (map[cell.y,cell.x] == 0) continue;
                    map[cell.y,cell.x] = 0;
                    changed = true;
                }
                if (changed) data.SetDetailLayer(0,0,layer,map);
            }
            EditorUtility.SetDirty(data);
            Debug.Log($"RESERVE SUPPLY FOOTPRINTS: {cells.Count} local detail cells.");
        }

        private static void PlaceSupplyStation(Transform node, Terrain terrain, Mesh close, Mesh far,
            params Material[] materials)
        {
            foreach (var part in node.Cast<Transform>())
                if (part.name is "Raised platform" or "Weatherproof supply case" or "Reinforced lid" or "Case latch")
                    if (part.TryGetComponent<MeshRenderer>(out var renderer)) renderer.enabled = false;
            var nearRenderer = InstallMesh(node,"Field platform close",close,materials);
            var farRenderer = InstallMesh(node,"Field platform distance",far,materials);
            DetailLods(node,nearRenderer,farRenderer);
            GroundOnSupports(node,terrain,new[] {new Vector3(-.43f,0,.23f),new Vector3(.43f,0,.23f),
                new Vector3(-.43f,0,-.23f),new Vector3(.43f,0,-.23f)},false);
        }
    }
}
