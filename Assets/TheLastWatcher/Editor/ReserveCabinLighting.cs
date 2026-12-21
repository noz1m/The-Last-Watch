using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastWatcher.MapGen
{
    public static partial class ReserveHardwareDetail
    {
        public static void FinishSites()
        {
            DressField();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LastWatch/Reserve-NaturalColor.asset");
            if (profile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.Override(1.18f);
                bloom.intensity.Override(.119f);
                EditorUtility.SetDirty(bloom);
            }
            if (profile.TryGet<ColorAdjustments>(out var grade))
            {
                grade.contrast.Override(2);
                grade.saturation.Override(-6);
                EditorUtility.SetDirty(grade);
            }
            var glass = LWAssets.Mat("Lookout_Glass",Color.white);
            glass.shader = Shader.Find("The Last Watch/Lookout Glass");
            glass.renderQueue = -1;
            EditorUtility.SetDirty(glass);
            foreach(var label in new[]{"Prototype-Tower-Room","South watchtower"})
            {
                var room = GameObject.Find(label).transform;
                var point = room.Find("Cabin reflection") ?? AddNode(room,"Cabin reflection",new(0,1.85f,0));
                if(!point.TryGetComponent<ReflectionProbe>(out var probe)) probe = point.gameObject.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Custom;
                probe.boxProjection = true;
                probe.size = new Vector3(10.6f,4.35f,10.6f);
                probe.resolution = 128;
                probe.farClipPlane = 100;
                probe.intensity = .52f;
                probe.renderDynamicObjects = true;
                string path = LWAssets.TexDir + "/Lookout_" + (label=="South watchtower"?"South":"North") + ".exr";
                if(!Lightmapping.BakeReflectionProbe(probe,path)) throw new InvalidOperationException("Probe "+label);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                if(!probe.customBakedTexture) throw new InvalidOperationException(path);
                var panes = room.Find("Dry glazing") ?? AddNode(room,"Dry glazing");
                foreach(Transform pane in room.Find("Wet window glass"))
                {
                    var sheet = InstallMesh(panes,pane.name,pane.GetComponent<MeshFilter>().sharedMesh,glass);
                    sheet.transform.SetLocalPositionAndRotation(pane.localPosition,pane.localRotation);
                    sheet.transform.localScale = pane.localScale;
                    sheet.shadowCastingMode = ShadowCastingMode.Off;
                    sheet.probeAnchor = point;
                }
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Lighting save failed");
            Debug.Log("Lookout lighting complete");
        }
    }
}
