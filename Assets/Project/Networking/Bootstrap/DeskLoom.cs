using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastWatch.Networking.Bootstrap
{
    // One static mesh for the two monitor leads, keyboard, mouse, cord grips and mouse wheel.
    internal sealed class DeskLoom : MonoBehaviour
    {
        private Mesh mesh, contacts;
        private Material contactMaterial;

        internal static void Fit(Transform terminal)
        {
            if (!terminal || terminal.Find("Peripheral cables")) return;
            var keyboard = terminal.Find("Night desk equipment/Keyboard");
            if (!keyboard || !keyboard.TryGetComponent<MeshRenderer>(out var casing)) return;
            var obj = new GameObject("Peripheral cables", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(terminal, false);
            var display = obj.GetComponent<MeshRenderer>();
            display.sharedMaterial = casing.sharedMaterial;
            display.shadowCastingMode = ShadowCastingMode.Off;
            var loom = obj.AddComponent<DeskLoom>();
            loom.mesh = CreateMesh();
            obj.GetComponent<MeshFilter>().sharedMesh = loom.mesh;
            loom.BuildContacts(terminal.parent.name == "South watchtower");
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (contacts) Destroy(contacts);
            if (contactMaterial) Destroy(contactMaterial);
        }

        // The lamp has no realtime shadows. Batch the fixed props' contact gradients
        // and cool screen bounce into one transparent mesh, with no shadow camera.
        private void BuildContacts(bool south)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Pool(float x, float z, float rx, float rz, float opacity, float height = 1.371f, bool bounce = false)
            {
                int i = vertices.Count;
                Color tint = bounce ? new Color(.13f, .23f, .24f, opacity) : new Color(.004f, .002f, .001f, opacity);
                for (int corner = 0; corner < 4; corner++)
                {
                    float px = Mathf.Clamp(x + (corner % 2 == 0 ? -rx : rx), -1.434f, 1.434f);
                    float pz = Mathf.Clamp(z + (corner < 2 ? -rz : rz), -.489f, .349f);
                    vertices.Add(new Vector3(px, height, pz));
                    uv.Add(new Vector2((px-x)/rx, (pz-z)/rz));
                    colors.Add(tint);
                }
                triangles.AddRange(new[]{ i, i+1, i+2, i+2, i+1, i+3 });
            }
            foreach (float x in new[]{-.53f,.53f})
            {
                Pool(x, -.19f, .62f, .31f, .14f, 1.3706f, true);
                Pool(x, -.04f, .39f, .23f, .90f);
                Pool(x - .08f, -.09f, .22f, .15f, .61f);
            }
            Pool(-.10f, -.356f, .46f, .143f, .87f, 1.372f);
            Pool(.39f, -.35f, .11f, .105f, .95f, 1.378f);
            Pool(.84f, -.17f, .27f, .18f, .8f);
            Pool(1.29f, .17f, .18f, .17f, .86f);
            Pool(south ? -.63f : -.71f, -.42f, .123f, .089f, .96f);
            Pool(south ? -1.12f : -1.08f, south ? -.30f : -.16f, .28f, .20f, .83f);
            Pool(.665f, -.40f, .158f, .104f, .92f);
            Pool(1.06f, .24f, .12f, .11f, .78f);
            var shade = new GameObject("Desk contact lighting", typeof(MeshFilter), typeof(MeshRenderer));
            shade.transform.SetParent(transform, false);
            contacts = new Mesh { name = "Desk contact gradients" };
            contacts.SetVertices(vertices);
            contacts.SetColors(colors);
            contacts.SetUVs(0, uv);
            contacts.SetTriangles(triangles, 0);
            contacts.UploadMeshData(true);
            shade.GetComponent<MeshFilter>().sharedMesh = contacts;
            var renderer = shade.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            contactMaterial = new Material(Resources.Load<Shader>("DeskContact"));
            renderer.sharedMaterial = contactMaterial;
        }

        private static Mesh CreateMesh()
        {
            var points = new List<Vector3>();
            var indices = new List<int>();
            var normals = new List<Vector3>();
            const int sides = 8;
            const float table = 1.375f;

            void Lead(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius, int steps = 24)
            {
                Vector3 normal = Vector3.up;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps, u = 1 - t;
                    Vector3 center = u*u*u*a + 3*u*u*t*b + 3*u*t*t*c + t*t*t*d;
                    Vector3 tangent = (u*u*(b-a) + 2*u*t*(c-b) + t*t*(d-c)).normalized;
                    normal = Vector3.ProjectOnPlane(normal, tangent).normalized;
                    var binormal = Vector3.Cross(tangent, normal);
                    int start = points.Count;
                    for (int j = 0; j < sides; j++)
                    {
                        float angle = j * (Mathf.PI * 2 / sides);
                        Vector3 n = Mathf.Cos(angle)*normal + Mathf.Sin(angle)*binormal;
                        points.Add(center + n * radius);
                        normals.Add(n);
                        if (i == 0) continue;
                        int here = start + j, next = start + (j + 1) % sides;
                        indices.Add(here - sides); indices.Add(next - sides); indices.Add(here);
                        indices.Add(here); indices.Add(next - sides); indices.Add(next);
                    }
                }
            }

            foreach (float x in new[]{-.53f,.53f})
            {
                Lead(new(x+.13f,1.64f,.06f), new(x+.18f,1.41f,.18f),
                    new(x-.18f,table,.12f), new(x-.20f,table,.36f), .0055f);
                Lead(new(x-.11f,1.64f,.06f), new(x-.15f,1.38f,.21f),
                    new(x-.17f,table,.18f), new(x-.18f,table,.36f), .004f);
            }
            Lead(new(-.16f,1.385f,-.277f), new(-.16f,table,-.12f),
                new(.19f,table,-.24f), new(.09f,table,.36f), .0036f);
            Lead(new(.40f,1.390f,-.30f), new(.39f,1.388f,-.12f),
                new(.13f,table,-.28f), new(.17f,table,.36f), .003f);
            Lead(new(.395f,1.406f,-.322f), new(.398f,1.406f,-.322f),
                new(.402f,1.406f,-.322f), new(.405f,1.406f,-.322f), .010f, 2);
            var result = new Mesh { name = "Desk leads" };
            result.SetVertices(points);
            result.SetNormals(normals);
            result.SetTriangles(indices, 0);
            result.UploadMeshData(true);
            return result;
        }
    }
}
