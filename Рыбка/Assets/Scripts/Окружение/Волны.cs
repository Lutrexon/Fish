using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Волны : MonoBehaviour
{
    public int Dimension = 10;
    public float UVScale = 2f;
    public Octave[] Octaves;

    private MeshFilter mf;
    private Mesh mesh;

    private Vector3[] baseVerts;
    private int[] triangles;
    private Vector2[] uvs;

    void Start()
    {
        mf = GetComponent<MeshFilter>();
        if (!mf) mf = gameObject.AddComponent<MeshFilter>();

        var mr = GetComponent<MeshRenderer>();
        if (!mr) mr = gameObject.AddComponent<MeshRenderer>();

        mesh = new Mesh();
        mesh.name = "WaveCube";

        GenerateCube();

        mf.mesh = mesh;
    }

    void GenerateCube()
    {
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        List<Vector2> uv = new List<Vector2>();

        // 6 граней куба — каждая "плоскость"
        BuildFace(Vector3.forward, Vector3.up, ref verts, ref tris, ref uv);   // front
        BuildFace(Vector3.back, Vector3.up, ref verts, ref tris, ref uv);      // back
        BuildFace(Vector3.left, Vector3.up, ref verts, ref tris, ref uv);      // left
        BuildFace(Vector3.right, Vector3.up, ref verts, ref tris, ref uv);     // right
        BuildFace(Vector3.up, Vector3.forward, ref verts, ref tris, ref uv);   // top
        BuildFace(Vector3.down, Vector3.forward, ref verts, ref tris, ref uv); // bottom

        baseVerts = verts.ToArray();
        triangles = tris.ToArray();
        uvs = uv.ToArray();

        mesh.vertices = baseVerts;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        mesh.RecalculateNormals();
    }

    void BuildFace(Vector3 normal, Vector3 up, ref List<Vector3> verts, ref List<int> tris, ref List<Vector2> uv)
    {
        Vector3 right = Vector3.Cross(up, normal);

        int startIndex = verts.Count;

        for (int x = 0; x <= Dimension; x++)
        {
            for (int y = 0; y <= Dimension; y++)
            {
                Vector3 pos =
                    normal * (0.5f) +
                    right * ((float)x / Dimension - 0.5f) +
                    up * ((float)y / Dimension - 0.5f);

                verts.Add(pos);
                uv.Add(new Vector2((x / UVScale) % 1f, (y / UVScale) % 1f));
            }
        }

        for (int x = 0; x < Dimension; x++)
        {
            for (int y = 0; y < Dimension; y++)
            {
                int i = startIndex + x * (Dimension + 1) + y;

                tris.Add(i);
                tris.Add(i + Dimension + 2);
                tris.Add(i + 1);

                tris.Add(i);
                tris.Add(i + Dimension + 1);
                tris.Add(i + Dimension + 2);
            }
        }
    }

    void Update()
    {
        Vector3[] verts = new Vector3[baseVerts.Length];
        baseVerts.CopyTo(verts, 0);

        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];

            float waveY = 0f;

            foreach (var o in Octaves)
            {
                float px = v.x * o.scale.x + o.speed.x * Time.time;
                float pz = v.z * o.scale.y + o.speed.y * Time.time;

                float perlin = Mathf.PerlinNoise(px, pz) - 0.5f;
                waveY += perlin * o.height;
            }

            verts[i] = new Vector3(v.x, v.y + waveY, v.z);
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals();
    }

    [Serializable]
    public struct Octave
    {
        public Vector2 speed;
        public Vector2 scale;
        public float height;
    }
    private void OnDrawGizmos()
    {
        if (mesh == null || mesh.vertices == null) return;

        Gizmos.color = Color.red;

        foreach (var v in mesh.vertices)
        {
            Gizmos.DrawSphere(transform.TransformPoint(v), 0.02f);
        }
    }
}
