using UnityEngine;

[ExecuteInEditMode]
public class ТолстыйТерраинКоллайдер : MonoBehaviour
{
    public Terrain terrain;
    public float глубина = -20f; // Насколько вниз тянуть

    void Start()
    {
        if (!terrain) return;

        TerrainData td = terrain.terrainData;
        int w = td.heightmapResolution;
        int h = td.heightmapResolution;

        float[,] heights = td.GetHeights(0, 0, w, h);

        Vector3 size = td.size;

        Vector3[] вершины = new Vector3[w * h * 2];
        int idx = 0;

        // Верхний слой (как terrain)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                вершины[idx++] = new Vector3(
                    (float)x / (w - 1) * size.x,
                    heights[y, x] * size.y,
                    (float)y / (h - 1) * size.z
                );

        // Нижний слой (экструд вниз)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                вершины[idx++] = new Vector3(
                    (float)x / (w - 1) * size.x,
                    heights[y, x] * size.y + глубина,
                    (float)y / (h - 1) * size.z
                );

        int quads = (w - 1) * (h - 1);
        int[] треугольники = new int[quads * 6 * 2]; // верх + низ

        int t = 0;

        // Верхний слой
        for (int y = 0; y < h - 1; y++)
        {
            for (int x = 0; x < w - 1; x++)
            {
                int i = y * w + x;

                треугольники[t++] = i;
                треугольники[t++] = i + w;
                треугольники[t++] = i + 1;

                треугольники[t++] = i + 1;
                треугольники[t++] = i + w;
                треугольники[t++] = i + w + 1;
            }
        }

        // Нижний слой (перевёрнут)
        int offset = w * h;
        for (int y = 0; y < h - 1; y++)
        {
            for (int x = 0; x < w - 1; x++)
            {
                int i = offset + y * w + x;

                треугольники[t++] = i + 1;
                треугольники[t++] = i + w;
                треугольники[t++] = i;

                треугольники[t++] = i + w + 1;
                треугольники[t++] = i + w;
                треугольники[t++] = i + 1;
            }
        }

        // Создаём Mesh
        Mesh m = new Mesh();
        m.vertices = вершины;
        m.triangles = треугольники;
        m.RecalculateNormals();
        m.RecalculateBounds();

        MeshCollider mc = GetComponent<MeshCollider>();
        if (!mc) mc = gameObject.AddComponent<MeshCollider>();

        mc.sharedMesh = m;
        mc.convex = false;

        Debug.Log("Толстый MeshCollider построен!");
    }
}