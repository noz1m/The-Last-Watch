using System;
using TheLastWatch.Networking.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        public static void FitObservationPosts()
        {
            DressField();
            LWAssets.Begin();
            var scene = EditorSceneManager.OpenScene(ModelScene);
            var dark = FinishAsset("Field_DarkSteel");
            var nickel = FinishAsset("DispatchModel_Nickel");
            var paper = FinishAsset("DispatchModel_Paper");
            var red = FinishAsset("Paint_Red");
            var lamp = FinishAsset("Lookout_TaskLens");

            // The west gate is also the dispatch anchor. Align the physical head with the calm feed.
            var terrain = UnityEngine.Object.FindAnyObjectByType<Terrain>();
            var gate = Find("Reserve West Gate");
            var channelList = new SerializedObject(UnityEngine.Object.FindAnyObjectByType<SurveillanceMonitor>())
                .FindProperty("channels");
            for(int i=0;i<channelList.arraySize;i++)
            {
                var source = channelList.GetArrayElementAtIndex(i);
                var mount = (Transform)source.FindPropertyRelative("mount").objectReferenceValue;
                if (!mount) throw new InvalidOperationException($"Missing CCTV mount {i+1}");
                float angle = source.FindPropertyRelative("fieldOfView").floatValue;
                if(source.FindPropertyRelative("zoneId").stringValue=="west-road")
                {
                    mount.parent.parent.position = Ground(terrain,gate.position+new Vector3(9,0,-15));
                    var focal = gate.position+new Vector3(0,1,-1.5f);
                    Aim(mount,focal);
                    FrameCheck(mount,focal,angle,16f/9,"West gate");
                }
                Debug.Log($"CCTV audit {i+1}: {mount.position}, {mount.eulerAngles}, FOV {angle}");
            }

            var barrier = new MeshBuilder(4);
            foreach(float x in new[]{-5.55f,5.55f})
            {
                Box(barrier,0,new(x,.82f,0),new(.56f,1.72f,.53f),bevel:.042f);
                Box(barrier,1,new(x,.94f,-.293f),new(.48f,1.18f,.069f),bevel:.018f);
                for(int i=0;i<6;i++) Box(barrier,0,new(x,.58f+.06f*i,-.34f),new(.32f,.024f,.036f));
                Lathe(barrier,3,new(x,1.68f,0),Vector3.up,16,(0,.125f),(.19f,.125f),(.236f,.093f),(.24f,0));
                for(int i=0;i<4;i++)
                {
                    var p = new Vector3(x,-.12f,2f+i*2.6f);
                    Lathe(barrier,0,p,Vector3.up,8,(-.58f,.08f),(1.18f,.08f),(1.2f,0));
                    Lathe(barrier,2,p,Vector3.up,8,(.87f,.085f),(1.04f,.085f));
                }
            }
            Fittings(gate,SaveMesh(barrier,"Field_Checkpoint"),.086f,dark,FinishAsset("Paint_Orange"),paper,lamp);

            // Instruments are mounted on the timber piers, outside the binocular sightline.
            var board = new MeshBuilder(6);
            Box(board,0,new(-3.96f,1.94f,4.719f),new(1.35f,.78f,.14f),bevel:.033f);
            for(int i=0;i<3;i++)
            {
                var p = new Vector3(-4.39f+i*.43f,2.015f,4.64f);
                Lathe(board,1,p,Vector3.back,40,(-.02f,.195f),(.046f,.195f),(.06f,.18f),(.06f,.162f),(.042f,.162f));
                Lathe(board,2,p,Vector3.back,40,(.036f,.165f),(.045f,.165f),(.045f,0));
                for(int j=0;j<=40;j++)
                {
                    float a = -138+j*6.9f;
                    var rotation = Quaternion.Euler(0,0,a);
                    Box(board,j>35?3:0,p+rotation*new Vector3(0,.136f,-.048f),
                        new(.005f,j%5==0?.036f:.016f,.003f),rotation);
                }
                var needle = Quaternion.Euler(0,0,54-47*i);
                Box(board,3,p+needle*new Vector3(0,.05f,-.054f),new(.009f,.161f,.005f),needle);
                Bolt(board,0,p+Vector3.back*.057f,Vector3.back,.017f);
                Box(board,1,p+new Vector3(0,-.281f,-.005f),new(.265f,.072f,.022f),bevel:.004f);
                for(int j=0;j<2;j++) Bolt(board,0,p+new Vector3(j*.22f-.11f,-.281f,-.018f),Vector3.back,.006f);
            }
            Cable(board,1,.019f,new(-4.48f,2.3f,4.74f),new(-4.48f,3.52f,4.74f),new(-4.38f,3.64f,4.74f),new(-2.9f,3.64f,4.74f));
            Box(board,0,new(3.94f,1.94f,4.742f),new(1.48f,.763f,.094f),bevel:.016f);
            var a0 = new Vector3(3.25f,1.617f,4.69f);
            var a1 = a0+Vector3.right*1.38f;
            var a2 = a1+Vector3.up*.646f;
            var a3 = a0+Vector3.up*.646f;
            board.AddUVTri(4,a0,a1,a2,Vector2.zero,Vector2.right,Vector2.one,Vector3.back);
            board.AddUVTri(4,a0,a2,a3,Vector2.zero,Vector2.one,Vector2.up,Vector3.back);
            foreach(var pin in new[]{a0,a1,a2,a3,new Vector3(3.87f,1.97f,4.69f),new Vector3(4.23f,2.15f,4.69f)})
                Bolt(board,3,pin,Vector3.back,.015f);
            Box(board,0,new(3.94f,2.37f,4.63f),new(1.04f,.072f,.26f),bevel:.018f);
            Box(board,5,new(3.94f,2.331f,4.59f),new(.92f,.014f,.091f));
            var instruments=SaveMesh(board,"Lookout_WeatherPanel");
            foreach(var name in new[]{"Prototype-Tower-Room","South watchtower"})
            {
                var room=Find(name);
                Fittings(room,instruments,.22f,dark,FinishAsset("Dispatch_Brass"),paper,red,FinishAsset("WS_PaperMap"),lamp);
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Observation posts save failed");
        }
    }
}
