using UnityEngine;

public class ГенерацияОстрова : MonoBehaviour
{
    [Header("Трава")]
    public GameObject префабТравы;
    public int количество = 150;           // сколько травинок за раз
    public float разброс = 10f;           // радиус разбрасывания по XZ
    public float минВысота = 0.8f;        // минимальный scale
    public float максВысота = 1.4f;       // максимальный scale

    [Header("Целевая грань по нормали")]
    public Vector3 целеваяНормаль = Vector3.up; // только верх острова
    public float допускНормали = 0.4f;          // угол, под которым разрешено ставить траву

    private MeshCollider meshCol;

    void Start()
    {
        meshCol = GetComponent<MeshCollider>();
        if (meshCol == null)
        {
            Debug.LogError("На объекте нет MeshCollider!");
            return;
        }

        Генерировать();
    }

    void Генерировать()
    {
        for (int i = 0; i < количество; i++)
        {
            // --- 1. Рандом в пределах острова по XZ ---
            Vector3 randomPos = transform.position + new Vector3(
                Random.Range(-разброс, разброс),
                20f,
                Random.Range(-разброс, разброс)
            );

            Ray ray = new Ray(randomPos, Vector3.down);

            // --- 2. Лупим луч вниз ---
            if (meshCol.Raycast(ray, out RaycastHit hit, 100f))
            {
                // --- 3. Проверка нормали (грань) ---
                float dot = Vector3.Dot(hit.normal, целеваяНормаль);
                if (dot < допускНормали) continue; // не та грань

                // --- 4. Спавн травы ---
                GameObject трава = Instantiate(префабТравы, hit.point, Quaternion.identity);

                // убираем влияние масштаба острова
                трава.transform.SetParent(null);

                // нормализуем масштаб независимо от родителя
                float scale = Random.Range(минВысота, максВысота);
                трава.transform.localScale = new Vector3(scale, scale, scale);

                // поворот травы
                трава.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            }
        }
    }
}