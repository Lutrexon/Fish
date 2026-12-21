using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class ТерреторияПлюс : MonoBehaviour
{
    [Header("Настройки травы")]
    public Mesh траваМеш;
    public Material материалТравы;

    [Range(0.1f, 10f)]
    public float масштабТравы = 1f;

    [Tooltip("Шаг вершин (чем больше — тем меньше травы)")]
    public int шаг = 150;

    [Tooltip("Сколько травинок в одном комбинированном меше")]
    public int травинокВПачке = 5000;

    [Range(0f, 1f)]
    public float плотностьТравы = 0.35f;

    [ContextMenu("Сгенерировать Траву")]
    public void Start()
    {
        СоздатьТраву();
    }

    public void СоздатьТраву()
    {
        Terrain terrain = GetComponent<Terrain>();
        if (!terrain)
        {
            Debug.LogError("❌ Этот скрипт должен висеть на Terrain!");
            return;
        }

        if (!траваМеш || !материалТравы)
        {
            Debug.LogError("❌ Укажи меш травы и материал!");
            return;
        }

        // Удаляем старую траву
        GameObject старый = GameObject.Find("🌿Трава");
        if (старый) DestroyImmediate(старый);

        GameObject корень = new GameObject("🌿Трава");
        корень.transform.SetParent(transform);

        Mesh mesh = TerrainToMesh(terrain.terrainData);
        Vector3[] vertices = mesh.vertices;

        List<CombineInstance> combine = new List<CombineInstance>();
        int count = 0;
        int батчИндекс = 0;

        for (int i = 0; i < vertices.Length; i += шаг)
        {
            if (Random.value > плотностьТравы) continue;

            Vector3 pos = transform.TransformPoint(vertices[i]);

            CombineInstance ci = new CombineInstance();
            ci.mesh = траваМеш;
            ci.subMeshIndex = 0;
            ci.transform = Matrix4x4.TRS(
                pos,
                Quaternion.Euler(0, Random.Range(0f, 360f), 0),
                Vector3.one * масштабТравы
            );

            combine.Add(ci);
            count++;

            if (count >= травинокВПачке) // создаём батч
            {
                СоздатьБатч(combine, корень, батчИндекс++);
                combine.Clear();
                count = 0;
            }
        }

        if (combine.Count > 0)
        {
            СоздатьБатч(combine, корень, батчИндекс++);
        }

        Debug.Log($"✔ Генерация травы завершена! Батчей: {батчИндекс}");
    }

    void СоздатьБатч(List<CombineInstance> combine, GameObject корень, int индекс)
    {
        Mesh combined = new Mesh();
        combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combined.CombineMeshes(combine.ToArray(), true);

        GameObject пачка = new GameObject("Пачка_" + индекс);
        пачка.transform.SetParent(корень.transform);

        MeshFilter mf = пачка.AddComponent<MeshFilter>();
        mf.sharedMesh = combined;

        MeshRenderer mr = пачка.AddComponent<MeshRenderer>();
        mr.sharedMaterial = материалТравы;
    }

    Mesh TerrainToMesh(TerrainData t)
    {
        Mesh mesh = new Mesh();

        int w = t.heightmapResolution;
        int h = t.heightmapResolution;

        Vector3[] verts = new Vector3[w * h];
        int[] tris = new int[(w - 1) * (h - 1) * 6];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                verts[i] = new Vector3(
                    x / (float)(w - 1) * t.size.x,
                    t.GetHeight(x, y),
                    y / (float)(h - 1) * t.size.z
                );
            }
        }

        int tri = 0;
        for (int y = 0; y < h - 1; y++)
        {
            for (int x = 0; x < w - 1; x++)
            {
                int i = y * w + x;
                tris[tri++] = i;
                tris[tri++] = i + w;
                tris[tri++] = i + 1;

                tris[tri++] = i + 1;
                tris[tri++] = i + w;
                tris[tri++] = i + w + 1;
            }
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        return mesh;
    }
}