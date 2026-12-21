using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ГенерацияОстрова_Оптим : MonoBehaviour
{
    [Header("Трава")]
    public Mesh мешТравы;
    public Material материалТравы;
    public int количество = 5000;
    public float разброс = 10f;
    public float минВысота = 0.8f;
    public float максВысота = 1.4f;

    [Header("Целевая грань по нормали")]
    public Vector3 целеваяНормаль = Vector3.up;
    public float допускНормали = 0.4f;

    [Header("Настройки пробелов")]
    [Range(0f, 1f)] public float плотность = 0.6f; // средняя плотность травы
    public float масштабШума = 5f;                  // масштаб шума для крупных клочков
    public float смещениеШума = 0f;                // случайное смещение для вариативности

    private MeshCollider meshCol;

    void Start()
    {
        transform.localScale = Vector3.one;

        meshCol = GetComponent<MeshCollider>();
        if (meshCol == null)
        {
            Debug.LogError("На объекте нет MeshCollider!");
            return;
        }

        Генерировать();
        meshCol.enabled = false;
    }

    void Генерировать()
    {
        List<CombineInstance> combine = new List<CombineInstance>();

        for (int i = 0; i < количество; i++)
        {
            Vector3 randomPos = transform.position + new Vector3(
                Random.Range(-разброс, разброс),
                20f,
                Random.Range(-разброс, разброс)
            );

            // Генерация шума для просветов
            float шум = Mathf.PerlinNoise(
                (randomPos.x + смещениеШума) / масштабШума,
                (randomPos.z + смещениеШума) / масштабШума
            );

            if (шум < плотность) // пропуск травинки в зависимости от шума
            {
                Ray ray = new Ray(randomPos, Vector3.down);
                if (meshCol.Raycast(ray, out RaycastHit hit, 100f))
                {
                    if (Vector3.Dot(hit.normal, целеваяНормаль) < допускНормали) continue;

                    float scale = Random.Range(минВысота, максВысота);
                    Quaternion rot = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    CombineInstance ci = new CombineInstance
                    {
                        mesh = мешТравы,
                        transform = Matrix4x4.TRS(hit.point, rot, Vector3.one * scale)
                    };
                    combine.Add(ci);
                }
            }
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combine.ToArray());

        MeshFilter mf = GetComponent<MeshFilter>();
        mf.mesh = combinedMesh;

        MeshRenderer mr = GetComponent<MeshRenderer>();
        mr.material = материалТравы;
    }
}