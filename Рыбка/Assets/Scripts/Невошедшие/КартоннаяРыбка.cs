using UnityEngine;
using System.Collections.Generic;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class КартоннаяРыбка : MonoBehaviour
{
    public Sprite sprite;
    [Range(0.001f, 0.2f)] public float thickness = 0.05f;
    public Color edgeColor = Color.gray;
    public int pixelsPerUnit = 100; // для пиксельного эффекта ступенек

    void Start() => Generate();
    void OnValidate() => Generate();

    void Generate()
    {
        if (!sprite) return;

        // === Передняя/задняя стороны ===
        var verts2D = sprite.vertices;
        var tris = sprite.triangles;
        var uv = sprite.uv;
        int vCount = verts2D.Length;

        Vector3[] frontVerts = new Vector3[vCount];
        Vector3[] backVerts = new Vector3[vCount];

        for (int i = 0; i < vCount; i++)
        {
            Vector2 v = verts2D[i];
            frontVerts[i] = new Vector3(v.x, v.y, thickness / 2f);
            backVerts[i] = new Vector3(v.x, v.y, -thickness / 2f);
        }

        List<Vector3> finalVerts = new();
        List<int> finalTris = new();
        List<Vector2> finalUV = new();

        // передняя сторона
        int offset = 0;
        finalVerts.AddRange(frontVerts);
        finalUV.AddRange(uv);
        foreach (var t in tris)
            finalTris.Add(offset + t);

        // задняя сторона (перевёрнутая)
        offset = finalVerts.Count;
        finalVerts.AddRange(backVerts);
        finalUV.AddRange(uv);
        for (int i = 0; i < tris.Length; i += 3)
        {
            finalTris.Add(offset + tris[i]);
            finalTris.Add(offset + tris[i + 2]);
            finalTris.Add(offset + tris[i + 1]);
        }

        // === БОКОВИНЫ ===
        int shapeCount = sprite.GetPhysicsShapeCount();
        for (int s = 0; s < shapeCount; s++)
        {
            List<Vector2> shape = new();
            sprite.GetPhysicsShape(s, shape);

            // центр контура для "подрезки"
            Vector2 center = Vector2.zero;
            foreach (var p in shape) center += p;
            center /= shape.Count;

            for (int i = 0; i < shape.Count; i++)
            {
                int j = (i + 1) % shape.Count;

                // направление к центру
                Vector2 dir1 = (shape[i] - center).normalized;
                Vector2 dir2 = (shape[j] - center).normalized;

                // сдвиг внутрь контура и округление для пиксельного эффекта
                Vector2 p1 = shape[i] - dir1 * thickness / 2f;
                Vector2 p2 = shape[j] - dir2 * thickness / 2f;
                p1.x = Mathf.Round(p1.x * pixelsPerUnit) / pixelsPerUnit;
                p1.y = Mathf.Round(p1.y * pixelsPerUnit) / pixelsPerUnit;
                p2.x = Mathf.Round(p2.x * pixelsPerUnit) / pixelsPerUnit;
                p2.y = Mathf.Round(p2.y * pixelsPerUnit) / pixelsPerUnit;

                Vector3 v1 = new(p1.x, p1.y, thickness / 2f);
                Vector3 v2 = new(p2.x, p2.y, thickness / 2f);
                Vector3 v3 = new(p2.x, p2.y, -thickness / 2f);
                Vector3 v4 = new(p1.x, p1.y, -thickness / 2f);

                int baseIndex = finalVerts.Count;
                finalVerts.AddRange(new[] { v1, v2, v3, v4 });
                finalUV.AddRange(new Vector2[4]);

                finalTris.AddRange(new int[] { baseIndex, baseIndex + 1, baseIndex + 2, baseIndex + 2, baseIndex + 3, baseIndex });
            }
        }

        // === Создание меша ===
        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(finalVerts);
        mesh.SetTriangles(finalTris, 0);
        mesh.SetUVs(0, finalUV);
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().sharedMesh = mesh;

        // === Материалы ===
        var renderer = GetComponent<MeshRenderer>();
        var mats = new Material[2];
        mats[0] = new Material(Shader.Find("Unlit/Transparent")) { mainTexture = sprite.texture };
        mats[1] = new Material(Shader.Find("Unlit/Color")) { color = edgeColor };
        renderer.sharedMaterials = mats;
    }
}