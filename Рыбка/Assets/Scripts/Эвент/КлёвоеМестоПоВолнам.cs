using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Деформирует визуал клёвого места по той же поверхности волн,
/// которую строит ScriptedShorelineWaves. Animator продолжает менять
/// SpriteRenderer.sprite, а этот компонент переносит текущий кадр на Mesh.
/// </summary>
[DisallowMultipleComponent]
public sealed class КлёвоеМестоПоВолнам : MonoBehaviour
{
    [Header("Поверхность")]
    [SerializeField] private ScriptedShorelineWaves волны;
    [SerializeField, Range(3, 25)] private int детализацияСетки = 11;
    [SerializeField, Min(0f)] private float смещениеНадВодой = 0.015f;
    [SerializeField, Min(0.02f)] private float частотаОбновления = 30f;

    private SpriteRenderer исходныйСпрайт;

    public MeshFilter фильтр;
    public MeshRenderer визуал;

    private GameObject объектМеша;


    private Mesh меш;
    private Material материал;
    private MaterialPropertyBlock свойстваМатериала;
    private Vector3[] вершины;
    private Vector2[] uv;
    private int[] треугольники;
    private Vector3 локальныйМинимум;
    private Vector3 локальныйМаксимум;
    private float следующийШаг;
    private bool сеткаСоздана;
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");
    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private bool предупреждениеОВолнахВыведено;

    private void Awake()
    {
        исходныйСпрайт = GetComponent<SpriteRenderer>();
        if (исходныйСпрайт == null)
        {
            Debug.LogError("[КлёвоеМестоПоВолнам] На объекте отсутствует SpriteRenderer. Компонент не будет отключаться автоматически.", this);
            return;
        }
    }

    private void Start()
    {
        // Start вызывается после Awake всех объектов сцены.
        // Если система воды создаётся позднее или временно неактивна,
        // поиск продолжится в LateUpdate.
        ПопробоватьИнициализировать();
    }

    private void ПопробоватьИнициализировать()
    {
        if (сеткаСоздана || исходныйСпрайт == null)
            return;

        if (волны == null)
            волны = FindObjectOfType<ScriptedShorelineWaves>(true);

        // Создание визуальной сетки не должно зависеть от наличия системы волн.
        // Даже если вода ещё не найдена или не инициализирована, MeshFilter и
        // MeshRenderer создаются сразу, а PNG-анимация остаётся рабочей.

        if (исходныйСпрайт.sharedMaterial == null)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null)
            {
                Debug.LogError("[КлёвоеМестоПоВолнам] Не найден материал или шейдер Sprites/Default. Исходная PNG-анимация оставлена видимой.", this);
                return;
            }
            материал = new Material(spriteShader);
        }
        else
        {
            материал = new Material(исходныйСпрайт.sharedMaterial);
        }

        // Рендер меша размещаем на отдельнем дочернем объекте.
        // Так SpriteRenderer, Animator и коллайдер клёвого места не конфликтуют
        // с MeshRenderer на одном GameObject.
        объектМеша = new GameObject("Клёвое место — деформируемый меш");
        Transform transformМеша = объектМеша.transform;
        transformМеша.SetParent(transform, false);
        transformМеша.localPosition = Vector3.zero;
        transformМеша.localRotation = Quaternion.identity;
        transformМеша.localScale = Vector3.one;

        фильтр = объектМеша.AddComponent<MeshFilter>();
        визуал = объектМеша.AddComponent<MeshRenderer>();

        if (фильтр == null || визуал == null)
        {
            Debug.LogError("[КлёвоеМестоПоВолнам] Unity не смогла создать MeshFilter или MeshRenderer на дочернем объекте.", this);
            if (объектМеша != null)
            {
                if (Application.isPlaying) Destroy(объектМеша);
                else DestroyImmediate(объектМеша);
            }
            объектМеша = null;
            return;
        }

        визуал.sharedMaterial = материал;
        визуал.shadowCastingMode = ShadowCastingMode.Off;
        визуал.receiveShadows = false;
        визуал.sortingLayerID = исходныйСпрайт.sortingLayerID;
        визуал.sortingOrder = исходныйСпрайт.sortingOrder;
        визуал.lightProbeUsage = LightProbeUsage.Off;
        визуал.reflectionProbeUsage = ReflectionProbeUsage.Off;

        свойстваМатериала = new MaterialPropertyBlock();
        детализацияСетки = Mathf.Clamp(детализацияСетки, 3, 25);
        меш = new Mesh { name = "Клёвое место — волновая сетка" };
        меш.MarkDynamic();
        фильтр.sharedMesh = меш;

        ОбновитьКадрСпрайта(true);
        сеткаСоздана = true;
        следующийШаг = 0f;
        исходныйСпрайт.forceRenderingOff = true;

        if (волны == null)
        {
            if (!предупреждениеОВолнахВыведено)
            {
                Debug.LogWarning("[КлёвоеМестоПоВолнам] Mesh создан, но ScriptedShorelineWaves пока не найдена. Поиск волн будет продолжаться.", this);
                предупреждениеОВолнахВыведено = true;
            }
        }
        else
        {
            предупреждениеОВолнахВыведено = false;
            Debug.Log("[КлёвоеМестоПоВолнам] Сетка клёвого места создана; система волн найдена.", this);
        }
    }

    private void LateUpdate()
    {
        if (!сеткаСоздана)
        {
            ПопробоватьИнициализировать();
            if (!сеткаСоздана)
                return;
        }

        if (исходныйСпрайт == null || исходныйСпрайт.sprite == null)
            return;

        ОбновитьКадрСпрайта(false);

        // Повторно ищем систему воды независимо от уже созданного меша.
        if (волны == null)
        {
            волны = FindObjectOfType<ScriptedShorelineWaves>(true);
            if (волны == null)
                return;
            предупреждениеОВолнахВыведено = false;
            Debug.Log("[КлёвоеМестоПоВолнам] Система волн найдена; деформация сетки включена.", this);
        }

        if (Time.unscaledTime < следующийШаг)
            return;

        следующийШаг = Time.unscaledTime + 1f / Mathf.Max(0.02f, частотаОбновления);
        ОбновитьВысотыВершин();
    }

    private void ОбновитьКадрСпрайта(bool принудительно)
    {
        Sprite sprite = исходныйСпрайт.sprite;
        if (sprite == null) return;

        Bounds bounds = sprite.bounds;
        bool размерИзменился = !Mathf.Approximately(локальныйМинимум.x, bounds.min.x) ||
                              !Mathf.Approximately(локальныйМинимум.y, bounds.min.y) ||
                              !Mathf.Approximately(локальныйМаксимум.x, bounds.max.x) ||
                              !Mathf.Approximately(локальныйМаксимум.y, bounds.max.y);

        if (принудительно || вершины == null || размерИзменился)
        {
            локальныйМинимум = bounds.min;
            локальныйМаксимум = bounds.max;
            СоздатьСетку();
        }

        Rect rect = sprite.textureRect;
        Texture texture = sprite.texture;
        if (texture != null)
        {
            float invWidth = 1f / texture.width;
            float invHeight = 1f / texture.height;
            int side = детализацияСетки;
            for (int y = 0; y < side; y++)
            {
                float v = (float)y / (side - 1);
                for (int x = 0; x < side; x++)
                {
                    float u = (float)x / (side - 1);
                    int index = y * side + x;
                    uv[index] = new Vector2(
                        (rect.xMin + rect.width * u) * invWidth,
                        (rect.yMin + rect.height * v) * invHeight);
                }
            }
            меш.uv = uv;

            визуал.GetPropertyBlock(свойстваМатериала);
            // Обновляем и сам материал, и MaterialPropertyBlock:
            // это важно для шейдеров SpriteRenderer, которые читают _MainTex.
            материал.mainTexture = texture;
            свойстваМатериала.SetTexture(MainTex, texture);
            свойстваМатериала.SetTexture(BaseMap, texture);
            свойстваМатериала.SetColor(ColorId, исходныйСпрайт.color);
            свойстваМатериала.SetColor(BaseColor, исходныйСпрайт.color);
            визуал.SetPropertyBlock(свойстваМатериала);
        }
    }

    private void СоздатьСетку()
    {
        int side = детализацияСетки;
        int count = side * side;
        вершины = new Vector3[count];
        uv = new Vector2[count];
        треугольники = new int[(side - 1) * (side - 1) * 6];

        int triangle = 0;
        for (int y = 0; y < side; y++)
        {
            float v = (float)y / (side - 1);
            for (int x = 0; x < side; x++)
            {
                float u = (float)x / (side - 1);
                int index = y * side + x;
                вершины[index] = new Vector3(
                    Mathf.Lerp(локальныйМинимум.x, локальныйМаксимум.x, u),
                    Mathf.Lerp(локальныйМинимум.y, локальныйМаксимум.y, v),
                    0f);

                if (x >= side - 1 || y >= side - 1) continue;
                int a = index;
                int b = index + 1;
                int c = index + side;
                int d = c + 1;
                треугольники[triangle++] = a;
                треугольники[triangle++] = b;
                треугольники[triangle++] = c;
                треугольники[triangle++] = b;
                треугольники[triangle++] = d;
                треугольники[triangle++] = c;
            }
        }

        меш.Clear();
        меш.vertices = вершины;
        меш.uv = uv;
        меш.triangles = треугольники;
        меш.bounds = new Bounds(
            new Vector3((локальныйМинимум.x + локальныйМаксимум.x) * 0.5f,
                        (локальныйМинимум.y + локальныйМаксимум.y) * 0.5f, 0f),
            new Vector3(локальныйМаксимум.x - локальныйМинимум.x,
                        локальныйМаксимум.y - локальныйМинимум.y, 0.5f));
    }

    private void ОбновитьВысотыВершин()
    {
        Vector3 центр = transform.TransformPoint(new Vector3(
            (локальныйМинимум.x + локальныйМаксимум.x) * 0.5f,
            (локальныйМинимум.y + локальныйМаксимум.y) * 0.5f,
            0f));
        float высотаЦентра = центр.y;
        bool центрНаВоде = волны.TryGetSurfaceHeight(центр, out высотаЦентра);

        for (int i = 0; i < вершины.Length; i++)
        {
            Vector3 мироваяТочка = transform.TransformPoint(new Vector3(
                Mathf.Lerp(локальныйМинимум.x, локальныйМаксимум.x, (i % детализацияСетки) / (float)(детализацияСетки - 1)),
                Mathf.Lerp(локальныйМинимум.y, локальныйМаксимум.y, (i / детализацияСетки) / (float)(детализацияСетки - 1)),
                0f));

            float высота;
            if (!волны.TryGetSurfaceHeight(мироваяТочка, out высота))
                высота = центрНаВоде ? высотаЦентра : transform.position.y;

            мироваяТочка.y = высота + смещениеНадВодой;
            вершины[i] = transform.InverseTransformPoint(мироваяТочка);
        }

        меш.vertices = вершины;
        меш.RecalculateNormals();
        меш.RecalculateBounds();
        Bounds bounds = меш.bounds;
        bounds.Expand(new Vector3(0f, 0f, 0.5f));
        меш.bounds = bounds;
    }

    private void OnDestroy()
    {
        if (исходныйСпрайт != null)
            исходныйСпрайт.forceRenderingOff = false;

        if (фильтр != null && фильтр.sharedMesh == меш)
            фильтр.sharedMesh = null;

        if (объектМеша != null)
        {
            if (Application.isPlaying) Destroy(объектМеша);
            else DestroyImmediate(объектМеша);
        }

        if (меш != null)
        {
            if (Application.isPlaying) Destroy(меш);
            else DestroyImmediate(меш);
        }

        if (материал != null)
        {
            if (Application.isPlaying) Destroy(материал);
            else DestroyImmediate(материал);
        }
    }
}
