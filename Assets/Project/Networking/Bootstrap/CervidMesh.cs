using System.Collections.Generic;
using UnityEngine;

namespace TheLastWatch.Networking.Bootstrap
{
    // Metres, +Z forward. All pieces share one draw and the same shoulder pivot as Wildlife Coat.
    internal sealed class CervidMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Color> colors = new();
        readonly List<int> indices = new();
        int sides;

        void Oval(Vector3 center, Vector3 radius, Color color, float tilt = 0)
        {
            var rotation = Quaternion.Euler(tilt,0,0);
            int rings = sides / 2;
            int start = vertices.Count;
            for (int j = 0; j <= rings; j++)
            {
                float a = (j / (float)rings - .5f) * Mathf.PI;
                int count = j == 0 || j == rings ? 1 : sides;
                for (int i = 0; i < count; i++)
                {
                    float b = i * (2 * Mathf.PI / sides);
                    var p = new Vector3(Mathf.Cos(a)*Mathf.Cos(b), Mathf.Sin(a), Mathf.Cos(a)*Mathf.Sin(b));
                    vertices.Add(center + rotation * Vector3.Scale(p,radius));
                    colors.Add(color * (.88f + .12f * p.y));
                }
            }
            for (int i = 0; i < sides; i++)
            {
                int a = start+1+i, b = start+1+(i+1)%sides;
                Triangle(start,a,b);
                for (int j = 1; j < rings-1; j++, a+=sides, b+=sides)
                {
                    Triangle(a,a+sides,b);
                    Triangle(b,a+sides,b+sides);
                }
                Triangle(a,vertices.Count-1,b);
            }
        }

        void Triangle(int a,int b,int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        void Bone(Vector3 a, Vector3 b, float width, Color color)
        {
            var d = b-a;
            Oval((a+b)*.5f,new Vector3(width,d.magnitude*.57f,width),color,
                Mathf.Atan2(d.z,d.y)*Mathf.Rad2Deg);
        }

        public Mesh Build(bool moose, int lod)
        {
            var coat = moose ? new Color(.115f,.064f,.038f) : new Color(.37f,.146f,.05f);
            var dark = new Color(.027f,.018f,.012f);
            var cream = new Color(.68f,.52f,.33f);
            sides = 14 - lod*4;
            Oval(new(0,1,0),new(.224f,.30f,.69f),coat);
            Oval(new(0,1.24f,.46f),new(.154f,.41f,.184f),coat,29);
            Oval(new(0,1.55f,.68f),new(.115f,.137f,.208f),coat,18);
            Oval(new(0,1.49f,.854f),new(.091f,.092f,moose?.20f:.13f),coat,22);
            Oval(new(0,1.45f,moose?1.01f:.95f),new(.068f,.059f,.045f),dark);
            if (moose)
            {
                Oval(new(0,1.21f,.23f),new(.22f,.215f,.322f),coat*.73f);
                Oval(new(0,1.21f,.65f),new(.069f,.19f,.06f),coat*.45f);
            }
            else Oval(new(0,1.07f,-.658f),new(.069f,.129f,.047f),cream,20);
            sides = lod == 0 ? 8 : 6;
            foreach (int s in new[]{-1,1})
            {
                float x = s*.146f;
                foreach (int end in new[]{-1,1})
                {
                    float z = end*.41f;
                    Oval(new(x,.91f,z),new(.113f,.32f,.177f),coat);
                    var joint = new Vector3(x,.392f,z-.079f);
                    Bone(new(x,.78f,z),joint,.061f,coat);
                    Bone(joint,new(x,.033f,z),.037f,moose?cream*.65f:coat*.68f);
                    Oval(new(x,.044f,z+.022f),new(.047f,.044f,.078f),dark);
                }
                Oval(new(x,1.687f,.58f),new(.063f,.137f,.045f),coat,-36);
                if(lod<2) Oval(new(s*.108f,1.593f,.735f),new(.019f,.022f,.024f),dark);
                float spread = moose?.47f:.32f;
                var root = new Vector3(s*.06f,1.62f,.686f);
                var tip = new Vector3(s*spread,moose?1.76f:1.95f,.51f);
                var horn = cream*.68f;
                if(moose) Oval(tip,new(.19f,.088f,.17f),horn,23);
                // Lateral branches are built in a local frame along the beam.
                void Beam(Vector3 a, Vector3 b, float r)
                {
                    int first = vertices.Count;
                    Oval(Vector3.zero,new(r,(b-a).magnitude*.57f,r),horn);
                    var rot = Quaternion.FromToRotation(Vector3.up,b-a);
                    for(int k=first;k<vertices.Count;k++) vertices[k]=(a+b)*.5f+rot*vertices[k];
                }
                Beam(root,tip,.026f);
                if(lod<2)
                    for(int i=0;i<4;i++)
                    {
                        var p = moose ? tip+new Vector3(s*(i-1)*.068f,0,(i-2)*.058f)
                            : Vector3.Lerp(root,tip,.31f+i*.21f);
                        Beam(p,p+new Vector3(s*.058f,.17f-i*.014f,.12f-i*.035f),.015f);
                    }
            }
            var mesh = new Mesh { name = (moose?"Moose":"Deer")+" LOD"+lod };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new(0,1,.25f),new(1.6f,2.4f,2.9f));
            return mesh;
        }
    }
}
