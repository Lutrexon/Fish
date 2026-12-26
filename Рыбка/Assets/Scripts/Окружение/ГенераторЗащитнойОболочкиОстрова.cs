using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Создаёт единую скрытую физическую оболочку под Terrain острова.
/// Оболочка повторяет высоты Terrain, смещена вниз и замкнута боковыми
/// стенками и нижней крышкой. Её MeshCollider служит запасным барьером
/// для любых динамических предметов — отдельные компоненты на предметах не нужны.
/// </summary>
[DefaultExecutionOrder(-1000)]
public sealed class ГенераторЗащитнойОболочкиОстрова : MonoBehaviour
{
    [Header("Поиск острова")]
    [SerializeField] private string имяОстрова = "ОстровГлавный";
    [SerializeField] private string тегПола = "Пол";
    [SerializeField] private string тегЗащитнойОболочки = "ООО";

    [Header("Геометрия оболочки")]
    [SerializeField, Min(0.01f), Tooltip("Насколько верх оболочки смещён ниже поверхности Terrain.")]
    private float смещениеПодПоверхность = 0.2f;
    [SerializeField, Min(1f), Tooltip("Глубина оболочки вниз от самой низкой точки Terrain.")]
    private float глубинаВниз = 80f;
    [SerializeField, Range(17, 257), Tooltip("Разрешение сетки по каждой стороне. 129 обычно достаточно для страховочного коллайдера.")]
    private int разрешениеСетки = 129;

    private const string ИмяОбъектаОболочки = "ЗащитнаяОболочкаОстрова";
    private Terrain terrainОстрова;
    private GameObject объектОболочки;
    private Mesh meshОболочки;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void СоздатьСистему()
    {
        if (FindObjectOfType<ГенераторЗащитнойОболочкиОстрова>() != null)
            return;

        var systemObject = new GameObject("СистемаЗащитыОстрова");
        DontDestroyOnLoad(systemObject);
        systemObject.AddComponent<ГенераторЗащитнойОболочкиОстрова>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += ПриЗагрузкеСцены;
        ПостроитьЕслиНайденОстров();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= ПриЗагрузкеСцены;
    }

    private void ПриЗагрузкеСцены(Scene scene, LoadSceneMode mode)
    {
        ПостроитьЕслиНайденОстров();
    }

    private void ПостроитьЕслиНайденОстров()
    {
        Terrain найденный = НайтиTerrainОстрова();
        if (найденный == null || найденный.terrainData == null)
            return;

        if (terrainОстрова == найденный && объектОболочки != null)
            return;

        УдалитьСтаруюОболочку();
        terrainОстрова = найденный;
        СоздатьОболочку(terrainОстрова);
    }

    private Terrain НайтиTerrainОстрова()
    {
        GameObject islandObject = GameObject.Find(имяОстрова);
        if (islandObject != null)
        {
            Terrain directTerrain = islandObject.GetComponent<Terrain>();
            if (directTerrain != null && directTerrain.terrainData != null)
                return directTerrain;
        }

        Terrain[] terrains = FindObjectsOfType<Terrain>();
        foreach (Terrain candidate in terrains)
        {
            if (candidate != null && candidate.terrainData != null &&
                candidate.CompareTag(тегПола))
                return candidate;
        }

        return null;
    }

    private void СоздатьОболочку(Terrain terrain)
    {
        TerrainData data = terrain.terrainData;
        int resolution = Mathf.Clamp(разрешениеСетки, 17, 257);
        if (resolution % 2 == 0)
            resolution++;

        int count = resolution * resolution;
        var vertices = new Vector3[count * 2];
        var triangles = new int[(resolution - 1) * (resolution - 1) * 12 +
                                (resolution - 1) * 24];

        float lowest = float.PositiveInfinity;
        float[,] heights = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);

        float SampleHeight(float u, float v)
        {
            float hx = u * (data.heightmapResolution - 1);
            float hz = v * (data.heightmapResolution - 1);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(hx), 0, data.heightmapResolution - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(hz), 0, data.heightmapResolution - 1);
            int x1 = Mathf.Min(x0 + 1, data.heightmapResolution - 1);
            int z1 = Mathf.Min(z0 + 1, data.heightmapResolution - 1);
            float tx = hx - x0;
            float tz = hz - z0;
            float a = Mathf.Lerp(heights[z0, x0], heights[z0, x1], tx);
            float b = Mathf.Lerp(heights[z1, x0], heights[z1, x1], tx);
            return Mathf.Lerp(a, b, tz) * data.size.y;
        }

        for (int z = 0; z < resolution; z++)
        {
            float v = z / (float)(resolution - 1);
            for (int x = 0; x < resolution; x++)
            {
                float u = x / (float)(resolution - 1);
                float y = SampleHeight(u, v) - смещениеПодПоверхность;
                lowest = Mathf.Min(lowest, y);
                int index = z * resolution + x;
                float px = u * data.size.x;
                float pz = v * data.size.z;
                vertices[index] = new Vector3(px, y, pz);
            }
        }

        float bottomY = lowest - глубинаВниз;
        for (int i = 0; i < count; i++)
            vertices[count + i] = new Vector3(vertices[i].x, bottomY, vertices[i].z);

        int t = 0;
        for (int z = 0; z < resolution - 1; z++)
        {
            for (int x = 0; x < resolution - 1; x++)
            {
                int a = z * resolution + x;
                int b = a + 1;
                int c = a + resolution;
                int d = c + 1;
                ДобавитьТреугольник(triangles, ref t, a, c, b);
                ДобавитьТреугольник(triangles, ref t, b, c, d);

                int ba = count + a;
                int bb = count + b;
                int bc = count + c;
                int bd = count + d;
                ДобавитьТреугольник(triangles, ref t, ba, bb, bc);
                ДобавитьТреугольник(triangles, ref t, bb, bd, bc);
            }
        }

        // Замыкаем четыре края объёма, чтобы предмет не мог обойти оболочку сбоку.
        for (int i = 0; i < resolution - 1; i++)
        {
            ДобавитьСтенку(triangles, ref t, i, i + 1, count);
            int backA = (resolution - 1) * resolution + i;
            ДобавитьСтенку(triangles, ref t, backA + 1, backA, count);

            int leftA = i * resolution;
            ДобавитьСтенку(triangles, ref t, leftA + resolution, leftA, count);
            int rightA = i * resolution + resolution - 1;
            ДобавитьСтенку(triangles, ref t, rightA, rightA + resolution, count);
        }

        meshОболочки = new Mesh
        {
            name = "Mesh_ЗащитнаяОболочкаОстрова",
            indexFormat = count * 2 > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16,
            vertices = vertices,
            triangles = triangles
        };
        meshОболочки.RecalculateBounds();

        объектОболочки = new GameObject(ИмяОбъектаОболочки);
        // Отдельный тег позволяет физике различать Terrain и страховочную оболочку.
        // Если тег ещё не создан в Project Settings > Tags and Layers, временно
        // оставляем оболочке тег пола, чтобы не получить исключение при запуске.
        try
        {
            объектОболочки.tag = тегЗащитнойОболочки;
        }
        catch (UnityException)
        {
            объектОболочки.tag = тегПола;
            Debug.LogError($"[Защита острова] Тег '{тегЗащитнойОболочки}' не найден. Добавь его в Project Settings > Tags and Layers; пока оболочке назначен тег '{тегПола}'.", объектОболочки);
        }
        объектОболочки.layer = terrain.gameObject.layer;
        объектОболочки.transform.SetParent(terrain.transform, false);
        объектОболочки.transform.localPosition = Vector3.zero;
        объектОболочки.transform.localRotation = Quaternion.identity;
        объектОболочки.transform.localScale = Vector3.one;

        MeshCollider meshCollider = объектОболочки.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = meshОболочки;
        meshCollider.convex = false;

        Debug.Log($"[Защита острова] Создана оболочка Terrain '{terrain.name}': смещение {смещениеПодПоверхность:F2} м, глубина {глубинаВниз:F1} м, сетка {resolution}x{resolution}.", объектОболочки);
    }

    private static void ДобавитьТреугольник(int[] triangles, ref int index, int a, int b, int c)
    {
        triangles[index++] = a;
        triangles[index++] = b;
        triangles[index++] = c;
    }

    private static void ДобавитьСтенку(int[] triangles, ref int index, int topA, int topB, int bottomOffset)
    {
        int bottomA = bottomOffset + topA;
        int bottomB = bottomOffset + topB;
        ДобавитьТреугольник(triangles, ref index, topA, bottomA, topB);
        ДобавитьТреугольник(triangles, ref index, topB, bottomA, bottomB);
    }

    private void УдалитьСтаруюОболочку()
    {
        if (объектОболочки != null)
            Destroy(объектОболочки);
        if (meshОболочки != null)
            Destroy(meshОболочки);

        объектОболочки = null;
        meshОболочки = null;
    }

    private void OnDestroy()
    {
        УдалитьСтаруюОболочку();
    }
}