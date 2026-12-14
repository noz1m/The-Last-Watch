using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Kind = TheLastWatch.Networking.Bootstrap.ReserveWildlife.Species;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed partial class ReserveWildlifeHabitat
    {
        private readonly Mesh[,] models = new Mesh[15,3];
        private readonly List<Mesh> generated = new();
        private Material coat;
        internal Mesh Model(int kind,int lod) => models[kind,lod];

        private void Populate()
        {
            var residents = GetComponentsInChildren<ReserveWildlife>();
            if (residents.Length == 0) return;
            var sites = new List<Vector3>();
            foreach (var animal in residents)
            {
                int kind = (int)animal.Kind;
                if (kind < 4) sites.Add(animal.transform.position);
                if (models[kind,0]) continue;
                for (int lod=0;lod<3;lod++)
                {
                    var part = animal.Parts[lod];
                    models[kind,lod] = part.GetComponent<MeshFilter>().sharedMesh;
                    coat = part.sharedMaterial;
                }
            }
            if (sites.Count == 0) return;
            for (int i=11;i<=14;i++)
            for (int lod=0;lod<3;lod++)
            {
                var mesh = Resources.Load<Mesh>($"Wildlife/{(Kind)i}_LOD{lod}");
                if (!mesh)
                {
                    mesh = i<=12 ? new CervidMesh().Build(i==12,lod) : Finch(models[i==13?6:9,lod]);
                    generated.Add(mesh);
                }
                models[i,lod] = mesh;
            }
            var lakes = new[]{ GameObject.Find("Lake_ForestLake"), GameObject.Find("Lake_NorthLake") };
            int serial = 0;
            void Add(Kind kind, Vector3 center, float radius)
            {
                int id = ++serial;
                float margin = kind == Kind.Moose ? .91f : kind == Kind.Deer ? .72f : .55f;
                for (int j=0;j<180;j++)
                {
                    float r = radius + 3f + j*.92f;
                    var p = center + Quaternion.Euler(0,id*71f+j*137.5f,0)*Vector3.forward*r;
                    if (!IsWalkable(p)) continue;
                    p.y = Height(p);
                    if (BlockedAt(p,p.y,margin) || !RouteClear(p,p+Vector3.forward*2,margin)) continue;
                    CreateResident(kind,p,id);
                    return;
                }
                Debug.LogWarning($"No dry site for {kind} near {center}");
            }
            for (int i=0;i<6;i++)
            {
                var meadow = sites[(i*3)%sites.Count];
                for (int j=0;j<3;j++) Add(Kind.Deer,meadow,4+j*3);
                var lake = lakes[i%2];
                Add(Kind.Moose,lake ? lake.transform.position : meadow,15+i*6);
                Add(Kind.Bullfinch,meadow,9);
            }
            int[] extra = {4,4,2,2,3,2,3};
            for (int i=0;i<extra.Length;i++)
            for (int j=0;j<extra[i];j++) Add((Kind)i,sites[(serial*7)%sites.Count],18);
            PrepareCalls();
        }

        private static Mesh Finch(Mesh source)
        {
            var mesh = Instantiate(source);
            var vertices = mesh.vertices;
            var colors = mesh.colors;
            for (int i=0;i<vertices.Length;i++)
            {
                var q = vertices[i]/.20f;
                if (q.y>.26f && q.y<.68f && q.z>0 && Mathf.Abs(q.x)<.19f)
                    colors[i] = new Color(.68f,.069f,.035f);
                else if (q.y>.68f) colors[i] = new Color(.021f,.025f,.03f);
                else colors[i] = Color.Lerp(colors[i],Color.gray,.32f);
            }
            mesh.colors = colors;
            return mesh;
        }

        private void CreateResident(Kind kind,Vector3 site,int id)
        {
            var actor = new GameObject($"{kind} · {id:00}");
            actor.SetActive(false);
            actor.transform.SetParent(transform,false);
            actor.transform.SetPositionAndRotation(site,Quaternion.Euler(0,id*137.5f,0));
            actor.transform.localScale = Vector3.one * ((kind==Kind.Moose?1.49f:1f) * (.95f+.09f*Mathf.Repeat(id*.618f,1)));
            var levels = new LOD[3];
            var parts = new Renderer[3];
            for (int lod=0;lod<3;lod++)
            {
                var part = new GameObject($"LOD{lod}",typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(actor.transform,false);
                part.GetComponent<MeshFilter>().sharedMesh = models[(int)kind,lod];
                var renderer = parts[lod] = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = coat;
                renderer.shadowCastingMode = lod==0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                levels[lod] = new LOD(lod==0?.085f:lod==1?.032f:.006f,new[]{renderer});
            }
            var group = actor.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
            actor.AddComponent<ReserveWildlife>().Configure(this,kind,18017+id*131,parts);
            actor.SetActive(true);
        }

        private void OnDestroy()
        {
            foreach (var mesh in generated) if (mesh) Destroy(mesh);
            foreach (var clip in synthesized) if (clip) Destroy(clip);
        }
    }
}
