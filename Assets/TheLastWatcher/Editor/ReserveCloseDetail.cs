using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        private static Material FinishAsset(string key) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{LWAssets.MatDir}/{key}.mat")
            ?? throw new InvalidOperationException(key);

        // One shared mesh per assembly. Small fittings never participate in shadow passes.
        private static void Fittings(Transform root, Mesh mesh, float cutoff, params Material[] surfaces)
        {
            var view = InstallMesh(root, mesh.name, mesh, surfaces);
            view.gameObject.layer = root.gameObject.layer;
            view.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(view.gameObject, StaticEditorFlags.OccludeeStatic);
            foreach (var surface in surfaces)
            {
                surface.enableInstancing = true;
                EditorUtility.SetDirty(surface);
            }
            if (!view.TryGetComponent<LODGroup>(out var group)) group = view.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{ new LOD(cutoff, new Renderer[]{view}) });
            group.RecalculateBounds();
            Debug.Log($"Detail {mesh.name}: {mesh.triangles.Length/3} tris, {mesh.bounds}");
        }

        public static void DressTowers()
        {
            var scene = EditorSceneManager.OpenScene(ModelScene);
            LWAssets.Begin();
            var metal = new ReserveQualityUpgrade.Surface("painted_metal_shutter");
            foreach (var key in new[]{"Steel","Deck","Cladding","Graphite"})
            {
                var mat = FinishAsset("Watchtower_" + key);
                ReserveQualityUpgrade.ApplySurface(mat, metal, key == "Cladding" ? .48f : .18f, true, true);
                mat.color = key switch {
                    "Steel" => new Color(.51f,.56f,.59f), "Deck" => new Color(.56f,.57f,.56f),
                    "Cladding" => new Color(.68f,.72f,.74f), _ => new Color(.29f,.35f,.36f) };
                mat.SetFloat("_Smoothness", .68f);
                EditorUtility.SetDirty(mat);
            }
            var concrete = FinishAsset("Watchtower_Concrete");
            concrete.CopyPropertiesFromMaterial(FinishAsset("Built_ConcreteFooting"));
            EditorUtility.SetDirty(concrete);
            // Reproject the combined cube UVs in metres, including long rails and thin deck strips.
            foreach (var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.transform.parent?.name != "Steel exterior" || !filter.name.StartsWith("Watchtower_")) continue;
                var mesh = filter.sharedMesh;
                var pos = mesh.vertices;
                var normals = mesh.normals;
                var uv = new Vector2[pos.Length];
                for (int i=0; i<pos.Length; i++)
                {
                    var n = normals[i];
                    var p = pos[i];
                    uv[i] = (Mathf.Abs(n.y) > .65f ? new Vector2(p.x,p.z) :
                        Mathf.Abs(n.x) > .65f ? new Vector2(p.z,p.y) : new Vector2(p.x,p.y)) * .38f;
                }
                mesh.uv = uv;
                mesh.RecalculateTangents();
                EditorUtility.SetDirty(mesh);
            }
            var railing = new MeshBuilder(3);
            void Row(Vector3 a,Vector3 b)
            {
                int count = Mathf.CeilToInt(Vector3.Distance(a,b)/1.55f);
                for(int i=0;i<count;i++)
                {
                    var p = Vector3.Lerp(a,b,(float)i/count);
                    Box(railing,0,p+Vector3.up*.013f,new(.21f,.026f,.21f),bevel:.005f);
                    foreach(float x in new[]{-.074f,.074f})
                        foreach(float z in new[]{-.074f,.074f})
                            Bolt(railing,1,p+new Vector3(x,.026f,z),Vector3.up,.015f);
                    foreach(float y in new[]{.18f,.60f,1.05f})
                        Box(railing,0,p+Vector3.up*y,new(.091f,.091f,.091f),bevel:.007f);
                    Box(railing,2,p+Vector3.up*.96f,new(.077f,.044f,.077f));
                }
                Beam(railing,0,a+Vector3.up*.063f,b+Vector3.up*.063f,.023f,.11f);
            }
            var corners = new[]{new Vector3(-6.45f,0,6.45f),new Vector3(6.45f,0,6.45f),
                new Vector3(6.45f,0,-8.30f),new Vector3(-6.45f,0,-8.30f)};
            for(int i=0;i<4;i++) Row(corners[i],corners[(i+1)%4]);
            var rails = SaveMesh(railing,"Lookout_RailJoints");

            var blind = new MeshBuilder(4);
            Box(blind,0,new(0,3.225f,4.743f),new(6.08f,.106f,.127f),bevel:.012f);
            for(int i=0;i<8;i++)
                Box(blind,1,new(0,3.15f-i*.039f,4.734f),new(5.96f,.006f,.078f),Quaternion.Euler(22,0,0));
            Box(blind,0,new(0,2.839f,4.734f),new(5.98f,.026f,.079f),bevel:.005f);
            foreach(float x in new[]{-2.75f,-1.32f,1.32f,2.75f})
            {
                Box(blind,2,new(x,3.01f,4.693f),new(.026f,.36f,.006f));
                Bolt(blind,3,new(x,3.222f,4.679f),Vector3.back,.012f);
            }
            Cable(blind,2,.005f,new(2.87f,3.2f,4.68f),new(2.87f,2.08f,4.68f),
                new(2.89f,2.055f,4.68f),new(2.91f,2.08f,4.68f),new(2.91f,3.2f,4.68f));
            Lathe(blind,0,new(2.89f,2.05f,4.68f),Vector3.up,12,(-.048f,0),(-.045f,.021f),(.01f,.013f),(.012f,0));
            var shade = SaveMesh(blind,"Lookout_Louvres");
            var nickel = FinishAsset("DispatchModel_Nickel");
            var graphite = FinishAsset("Watchtower_Graphite");
            foreach(var roomName in new[]{"Prototype-Tower-Room","South watchtower"})
            {
                var room = GameObject.Find(roomName).transform;
                Fittings(room,rails,.29f,graphite,nickel,FinishAsset("Paint_Orange"));
                for(int i=0;i<4;i++)
                {
                    string key = "Sunshade " + i;
                    var anchor = room.Find(key) ?? AddNode(room,key);
                    anchor.localRotation = Quaternion.Euler(0,i*90,0);
                    anchor.localPosition = i==2 ? Vector3.left*.8f : Vector3.zero;
                    Fittings(anchor,shade,.15f,graphite,FinishAsset("DispatchModel_Oak_3"),FinishAsset("Built_CanvasSeams"),nickel);
                }
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Tower save failed");
        }
    }
}
