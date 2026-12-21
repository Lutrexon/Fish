using System.Collections.Generic;
using UnityEngine;

public class GrassGPUInstancer : MonoBehaviour
{
    [Header("Трава")]
    public Mesh grassMesh;                // меш травы
    public Material grassMaterial;        // материал с GPU Instancing включён
    public int amount = 5000;             // количество травинок
    public float spread = 50f;            // разброс по XZ
    public float minHeight = 0f;          // минимальная высота травы на террейне
    public float maxHeight = 10f;         // максимальная высота

    [Header("Размер травы")]
    public Vector2 scaleRange = new Vector2(0.8f, 1.2f);

    private List<Matrix4x4> matrices = new List<Matrix4x4>();
    private Terrain terrain;

    void Start()
    {
        terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("На сцене нет Terrain!");
            return;
        }

        GenerateGrass();
    }

    void GenerateGrass()
    {
        matrices.Clear();

        for (int i = 0; i < amount; i++)
        {
            // случайная позиция в пределах Terrain
            float x = Random.Range(0f, terrain.terrainData.size.x);
            float z = Random.Range(0f, terrain.terrainData.size.z);
            float y = terrain.SampleHeight(new Vector3(x, 0, z));

            if (y < minHeight || y > maxHeight)
                continue;

            Vector3 pos = new Vector3(x, y, z);

            float scale = Random.Range(scaleRange.x, scaleRange.y);
            Vector3 localScale = new Vector3(scale, scale, scale);

            Quaternion rot = Quaternion.Euler(0, Random.Range(0, 360f), 0);

            matrices.Add(Matrix4x4.TRS(pos, rot, localScale));
        }
    }

    void Update()
    {
        // рисуем траву пачками по 1023 (лимит GPU Instancing)
        int batchSize = 1023;
        for (int i = 0; i < matrices.Count; i += batchSize)
        {
            int count = Mathf.Min(batchSize, matrices.Count - i);
            Graphics.DrawMeshInstanced(grassMesh, 0, grassMaterial, matrices.GetRange(i, count));
        }
    }
}