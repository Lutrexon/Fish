using UnityEngine;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteInEditMode]
public class ГенерацияДеревьев : MonoBehaviour
{
    [Header("Настройки генерации")]
    public GameObject[] префабыДеревьев;
    public int количествоДеревьев = 50;
    public float отступОтПоверхности = 0.1f;
    public float минМасштаб = 1f;  // минимальный размер
    public float максМасштаб = 1f; // максимальный размер
    public float отступОтКрая = 5f; // минимальное расстояние от края террейна/меша
    public float максУголНаклона = 30f; // макс угол наклона для деревьев

    [Header("Контейнер для деревьев")]
    public Transform контейнер;

    [Header("Объект для генерации")]
    public GameObject объектДляГенерации; // Terrain или Mesh

    [Header("Запретные зоны")]
    public List<Transform> объектыЗапрета = new List<Transform>();
    public float радиусЗапрета = 5f;


    bool ВЗапретнойЗоне(Vector3 позиция)
    {
        foreach (var obj in объектыЗапрета)
        {
            if (obj == null) continue;

            float дистанция = Vector3.Distance(позиция, obj.position);
            if (дистанция <= радиусЗапрета)
                return true;
        }
        return false;
    }
    void Start()
    {
        if (!Application.isPlaying) return; // Генерируем только в Play Mode

        if (префабыДеревьев.Length == 0) { Debug.LogWarning("Нет префабов деревьев!"); return; }
        if (контейнер == null)
        {
            GameObject go = new GameObject("Деревья");
            контейнер = go.transform;
            контейнер.parent = this.transform;
        }
        if (объектДляГенерации == null) { Debug.LogWarning("Нет объекта для генерации!"); return; }

        if (объектДляГенерации.GetComponent<Terrain>() != null)
            ГенерироватьДеревьяНаТеррейне();
        else
            ГенерироватьДеревьяНаМеше();
    }

    float СлучайныйМасштаб()
    {
        return Random.Range(минМасштаб, максМасштаб);
    }

    void ГенерироватьДеревьяНаТеррейне()
    {
        Terrain террейн = объектДляГенерации.GetComponent<Terrain>();
        TerrainData td = террейн.terrainData;
        Vector3 террейнПозиция = террейн.transform.position;

        for (int i = 0; i < количествоДеревьев; i++)
        {
            float x = Random.Range(отступОтКрая, td.size.x - отступОтКрая);
            float z = Random.Range(отступОтКрая, td.size.z - отступОтКрая);

            // проверяем наклон
            float угол = td.GetSteepness(x / td.size.x, z / td.size.z); // нормализованные координаты
            if (угол > максУголНаклона)
            {
                i--; // пропускаем этот спавн, пробуем снова
                continue;
            }

            float y = td.GetHeight(Mathf.RoundToInt(x / td.size.x * td.heightmapResolution),
                                   Mathf.RoundToInt(z / td.size.z * td.heightmapResolution));

            Vector3 позиция = new Vector3(x + террейнПозиция.x, y + террейнПозиция.y + отступОтПоверхности, z + террейнПозиция.z);


            if (ВЗапретнойЗоне(позиция))
            {
                i--;
                continue;
            }


            // нормаль поверхности для наклона дерева
            Vector3 нормаль = td.GetInterpolatedNormal(x / td.size.x, z / td.size.z);

            GameObject деревоПрефаб = префабыДеревьев[Random.Range(0, префабыДеревьев.Length)];
            Quaternion поворот = Quaternion.LookRotation(Vector3.forward, нормаль) * Quaternion.Euler(0, Random.Range(0, 360), 0);

            GameObject дерево = Instantiate(деревоПрефаб, позиция, поворот, контейнер);
            float масштаб = СлучайныйМасштаб();
            дерево.transform.localScale = Vector3.one * масштаб;
        }
    }

    void ГенерироватьДеревьяНаМеше()
    {
        MeshCollider meshCollider = объектДляГенерации.GetComponent<MeshCollider>();
        if (meshCollider == null) meshCollider = объектДляГенерации.AddComponent<MeshCollider>();

        Mesh mesh = объектДляГенерации.GetComponent<MeshFilter>().sharedMesh;
        Bounds bounds = mesh.bounds;

        for (int i = 0; i < количествоДеревьев; i++)
        {
            float x = Random.Range(bounds.min.x + отступОтКрая, bounds.max.x - отступОтКрая);
            float z = Random.Range(bounds.min.z + отступОтКрая, bounds.max.z - отступОтКрая);
            float y = bounds.max.y + 10f;

            Vector3 мироваяПозиция = объектДляГенерации.transform.TransformPoint(new Vector3(x, y, z));

            if (Physics.Raycast(мироваяПозиция, Vector3.down, out RaycastHit hit, 100f))
            {
                // проверка наклона
                float угол = Vector3.Angle(hit.normal, Vector3.up);
                if (угол > максУголНаклона)
                {
                    i--;
                    continue;
                }

                GameObject деревоПрефаб = префабыДеревьев[Random.Range(0, префабыДеревьев.Length)];
                Quaternion поворот = Quaternion.LookRotation(Vector3.forward, hit.normal) * Quaternion.Euler(0, Random.Range(0, 360), 0);


                Vector3 позиция = hit.point + Vector3.up * отступОтПоверхности;

                if (ВЗапретнойЗоне(позиция))
                {
                    i--;
                    continue;
                }

                GameObject дерево = Instantiate(деревоПрефаб, hit.point + Vector3.up * отступОтПоверхности, поворот, контейнер);



                float масштаб = СлучайныйМасштаб();
                дерево.transform.localScale = Vector3.one * масштаб;
            }
            else
            {
                i--; // если не нашли поверхность, пробуем снова
            }
        }
    }

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    static void РегистрироватьОчистку()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                ГенерацияДеревьев[] всеГенераторы = FindObjectsOfType<ГенерацияДеревьев>();
                foreach (var генератор in всеГенераторы)
                {
                    if (генератор.контейнер != null)
                    {
                        for (int i = генератор.контейнер.childCount - 1; i >= 0; i--)
                            GameObject.DestroyImmediate(генератор.контейнер.GetChild(i).gameObject);
                    }
                }
            }
        };
    }
#endif
}