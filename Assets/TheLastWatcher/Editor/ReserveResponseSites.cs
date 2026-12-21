using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        public static void DressField()
        {
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene(ModelScene);
            var steel = FinishAsset("DispatchModel_Nickel");
            var dark = FinishAsset("Field_DarkSteel");
            var orange = FinishAsset("Paint_Orange");
            var white = FinishAsset("Paint_White");
            var red = FinishAsset("Paint_Red");
            var warm = LWAssets.Emissive("Lookout_TaskLens",new Color(1,.77f,.49f),2.7f);
            // Pitched fly over the stores, leaving the central work area and approach open.
            var shelter = new MeshBuilder(5);
            foreach(float side in new[]{-1f,1f})
            {
                Beam(shelter,0,new(0,2.86f,0),new(side*2.21f,2.04f,0),3.35f,.045f);
                Box(shelter,1,new(side*2.17f,2.012f,0),new(.07f,.105f,3.35f));
                foreach(float end in new[]{-1f,1f})
                {
                    var p = new Vector3(side*2.09f,0,end*1.54f);
                    Lathe(shelter,2,p,Vector3.up,8,(-.28f,.04f),(2.08f,.04f));
                    Beam(shelter,2,p+Vector3.up*2.04f,new(0,2.82f,p.z),.055f,.055f);
                    var stake = new Vector3(side*2.95f,.08f,end*1.92f);
                    Cable(shelter,3,.013f,p+Vector3.up*2.06f,stake);
                    Lathe(shelter,3,stake,Vector3.up,6,(-.32f,.038f),(.12f,.038f));
                }
                var drum = new Vector3(side*1.48f,0,.76f);
                Lathe(shelter,1,drum,Vector3.up,16,(-.08f,.29f),(.85f,.29f),(.86f,0));
                foreach(float y in new[]{.02f,.28f,.57f,.85f})
                    Lathe(shelter,2,drum+Vector3.up*y,Vector3.up,16,(-.025f,.29f),(0,.305f),(.025f,.29f));
                Box(shelter,2,new(side*.86f,.48f,-.78f),new(.73f,.94f,.46f),bevel:.03f);
                for(int i=0;i<3;i++)
                    Box(shelter,1,new(side*.86f,.17f+i*.31f,-1.024f),new(.46f,.08f,.045f));
            }
            Beam(shelter,2,new(0,2.78f,-1.57f),new(0,2.78f,1.57f),.08f,.08f);
            Box(shelter,4,new(0,2.708f,0),new(.16f,.08f,1.2f));
            var stores = SaveMesh(shelter,"Field_Stores");
            var ground = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            foreach(string label in new[]{"Lakeside","RiverValley","ForestLake"})
            {
                var site = GameObject.Find("Camp_"+label+"Camp").transform;
                var supply = site.Find("Field supply station");
                Fittings(supply,stores,.036f,FinishAsset(label=="Lakeside"?"Built_OchreCanvas":"Built_OliveCanvas"),
                    dark,steel,orange,warm);
                // Keep the leaking equipment and both responders in front of the canopy.
                supply.Find(stores.name).localPosition = new Vector3(0,0,2.35f);
                ClearFootpaths(ground,site,supply);
            }

            var baseRoot = GameObject.Find("01 Emergency Services Base").transform;
            var yard = new MeshBuilder(5);
            foreach(float x in new[]{-15.5f,0,15.5f})
            {
                Box(yard,1,new(x,6.03f,-29.77f),new(3.7f,.22f,.48f),bevel:.04f);
                Box(yard,4,new(x,5.97f,-29.51f),new(3.45f,.11f,.06f));
                foreach(float s in new[]{-1f,1f})
                {
                    Box(yard,0,new(x+s*3.68f,.06f,-21.5f),new(.134f,.012f,16));
                    var p = new Vector3(x+s*4.85f,.05f,-29.12f);
                    Lathe(yard,2,p,Vector3.up,10,(0,.17f),(.055f,.17f),(.06f,.105f),(1.38f,.105f),(1.41f,0));
                    foreach(float y in new[]{.72f,1.11f})
                        Lathe(yard,1,p+Vector3.up*y,Vector3.up,10,(0,.11f),(.18f,.11f));
                    for(int j=0;j<3;j++)
                    {
                        var cone = new Vector3(x+s*3.18f,.06f,-27+j*3.8f);
                        Box(yard,1,cone,new(.49f,.065f,.49f));
                        Lathe(yard,2,cone,Vector3.up,10,(.03f,.201f),(.79f,.04f),(.79f,0));
                        Lathe(yard,0,cone,Vector3.up,10,(.36f,.136f),(.51f,.104f));
                    }
                }
                Box(yard,3,new(x,.062f,-13.5f),new(7.5f,.012f,.21f));
            }
            for(int i=0;i<4;i++)
            {
                if (i < 3) Box(yard,0,new(28,.064f,-15.25f-i*6.5f),new(10,.014f,.13f));
                Box(yard,3,new(23.15f,.151f,-18.5f-i*6.5f),new(.31f,.21f,3.2f),bevel:.06f);
            }
            Fittings(baseRoot,SaveMesh(yard,"Field_Apron"),.15f,white,dark,orange,FinishAsset("Built_ConcreteFooting"),warm);

            var pump = new MeshBuilder(4);
            foreach(float x in new[]{-.91f,-.30f})
                Box(pump,0,new(x,3.22f,-.84f),new(.084f,.11f,5.29f),bevel:.012f);
            for(int i=0;i<15;i++)
                Box(pump,0,new(-.605f,3.22f,-3.28f+i*.35f),new(.61f,.056f,.066f));
            foreach(float z in new[]{-3.12f,1.36f})
                Box(pump,1,new(-.605f,3.137f,z),new(.86f,.114f,.11f));
            for(int i=0;i<4;i++)
                Lathe(pump,2,new(.38f+i*.154f,3.17f,-3.54f),Vector3.forward,10,(0,.073f),(5.22f,.073f));
            foreach(float z in new[]{-3.55f,-2f,.2f,1.66f})
                Box(pump,0,new(.611f,3.17f,z),new(.73f,.192f,.069f));
            foreach(float sign in new[]{-1f,1f})
                Box(pump,3,new(sign*1.252f,1.39f,-.79f),new(.025f,.12f,5.8f));
            Fittings(baseRoot.Find("Engine 01 emerging from open bay"),SaveMesh(pump,"Field_LadderRack"),.047f,steel,dark,orange,white);
            var ems = new MeshBuilder(2);
            foreach(float s in new[]{-1f,1f})
            {
                Box(ems,0,new(s*1.06f,1.17f,-.16f),new(.026f,.153f,4.97f));
                Box(ems,1,new(s*1.071f,2,-1.79f),new(.035f,.64f,.64f));
                Box(ems,0,new(s*1.096f,2,-1.79f),new(.027f,.46f,.14f));
                Box(ems,0,new(s*1.096f,2,-1.79f),new(.026f,.14f,.46f));
            }
            Fittings(baseRoot.Find("Ambulance at adjacent bay"),SaveMesh(ems,"Field_Medic"),.035f,red,white);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Field save failed");
        }

        private static void ClearFootpaths(Terrain terrain, Transform site, Transform stores)
        {
            var data = terrain.terrainData;
            int res = data.detailResolution;
            var centre = site.Find("Campfire").position;
            var paths = site.Cast<Transform>().Where(t=>t.name=="Tent" || t==stores)
                .Select(t=>new Vector2(t.position.x-centre.x,t.position.z-centre.z)).ToArray();
            var step = new Vector2(data.size.x/res,data.size.z/res);
            var offset = terrain.transform.position-centre;
            int r = Mathf.CeilToInt(45/Mathf.Min(step.x,step.y));
            int x = Mathf.Clamp(Mathf.RoundToInt(-offset.x/step.x)-r,0,res-2*r);
            int z = Mathf.Clamp(Mathf.RoundToInt(-offset.z/step.y)-r,0,res-2*r);
            for(int layer=0;layer<data.detailPrototypes.Length;layer++)
            {
                var grid = data.GetDetailLayer(x,z,r*2,r*2,layer);
                for(int i=0;i<2*r;i++)
                    for(int j=0;j<2*r;j++)
                    {
                        if(grid[i,j]==0) continue;
                        var p = new Vector2(offset.x+(x+j+.5f)*step.x,offset.z+(z+i+.5f)*step.y);
                        float noise = Mathf.PerlinNoise(p.x*.58f+30,p.y*.58f+30);
                        if(p.magnitude<3.65f+1.4f*noise || paths.Any(v=>
                            (p-v).sqrMagnitude<5 || (p-v*Mathf.Clamp01(Vector2.Dot(v,p)/Mathf.Max(.01f,v.sqrMagnitude))).magnitude<.44f+.62f*noise))
                            grid[i,j]=0;
                    }
                data.SetDetailLayer(x,z,layer,grid);
            }
            EditorUtility.SetDirty(data);
        }
    }
}
