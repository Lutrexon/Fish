using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Lightweight CPU animated waves and a pulsing foam strip at the terrain
/// shoreline. It keeps the assigned water material and its colors unchanged.
/// </summary>
[DisallowMultipleComponent]
public sealed class МорскиеВолны : MonoBehaviour
{
    [Header("Волны")]
    [SerializeField, Range(192, 384)] private int деления = 192;
    [SerializeField, Min(0f)] private float высотаПервойВолны = 0.06f;
    [SerializeField, Min(0f)] private float высотаВторойВолны = 0.03f;
    [SerializeField, Min(2f)] private float длинаПервойВолны = 58f;
    [SerializeField, Min(2f)] private float длинаВторойВолны = 37f;
    [SerializeField, Min(0f)] private float скоростьПервойВолны = 0.9f;
    [SerializeField, Min(0f)] private float скоростьВторойВолны = 1.3f;
    [SerializeField, Range(2f, 40f)] private float ширинаЗатуханияУБерега = 18f;
    [SerializeField, Range(0.5f, 8f)] private float заходВодыПодБерег = 3.5f;

    [Header("Пена у берега")]
    [SerializeField, Range(0.25f, 4f)] private float ширинаПены = 2.4f;
    [SerializeField, Range(0.05f, 1.5f)] private float заходПеныНаСушу = 0.45f;
    [SerializeField, Range(0f, 1f)] private float прозрачностьПены = 0.62f;
    [SerializeField, Min(0.1f)] private float скоростьПульсаПены = 1.7f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private MeshFilter фильтрСетки;
    private Mesh исходнаяСетка;
    private Mesh сеткаВолн;
    private Vector3[] вершины;
    private Vector3[] исходныеВершины;
    private float[] мировыеX;
    private float[] мировыеZ;
    private float[] множительВолн;
    private float[] высотаБерега;
    private float[] высотаДляОбрезки;
    private bool[] естьТеррейн;
    private Vector3[] вершиныСеткиДляПены;
    private readonly List<MeshCollider> коллайдерыСуши = new List<MeshCollider>();
    private readonly List<MeshCollider> созданныеКоллайдерыСуши = new List<MeshCollider>();
    private float уровеньМоря;
    private float масштабY;

    private GameObject объектПены;
    private Mesh сеткаПены;
    private MeshRenderer рендерПены;
    private Material материалПены;
    private MaterialPropertyBlock блокПены;
    private Vector3[] исходныеВершиныПены;
    private Vector3[] вершиныПены;
    private float[] мировыеXPены;
    private float[] мировыеZПены;
    private bool готово;
    private float последняяШиринаПены = float.NaN;
    private float последнийЗаходПеныНаСушу = float.NaN;

    private void OnEnable()
    {
        if (готово)
            return;

        фильтрСетки = GetComponent<MeshFilter>();
        if (фильтрСетки == null || фильтрСетки.sharedMesh == null)
            return;

        исходнаяСетка = фильтрСетки.sharedMesh;
        if (!СоздатьСеткуВолн())
            return;

        СоздатьПенуУБерега();
        готово = true;
    }

    private void Update()
    {
        if (!готово || сеткаВолн == null)
            return;

        if (!Mathf.Approximately(ширинаПены, последняяШиринаПены) ||
            !Mathf.Approximately(заходПеныНаСушу, последнийЗаходПеныНаСушу))
        {
            ПерестроитьПенуУБерега();
        }

        float время = Time.time;

        float k1 = Mathf.PI * 2f / длинаПервойВолны;
        float k2 = Mathf.PI * 2f / длинаВторойВолны;
        float фаза1 = время * скоростьПервойВолны;
        float фаза2 = время * скоростьВторойВолны;
        float делениеY = Mathf.Max(0.001f, масштабY);

        for (int i = 0; i < вершины.Length; i++)
        {
            float волна1 = Mathf.Sin((мировыеX[i] * 0.82f + мировыеZ[i] * 0.57f) * k1 + фаза1)
                           * высотаПервойВолны;
            float волна2 = Mathf.Sin((мировыеX[i] * 0.68f + мировыеZ[i] * 0.73f) * k2 - фаза2)
                           * высотаВторойВолны;
            Vector3 позиция = исходныеВершины[i];
            позиция.y += (волна1 + волна2) * множительВолн[i] / делениеY;
            вершины[i] = позиция;
        }

        сеткаВолн.SetVertices(вершины, 0, вершины.Length, MeshUpdateFlags.DontRecalculateBounds);

        ОбновитьВысотуПены(время, k1, k2, фаза1, фаза2, делениеY);
        if (рендерПены != null && материалПены != null)
        {
            float пульс = 0.58f + 0.42f * (0.5f + 0.5f * Mathf.Sin(время * скоростьПульсаПены));
            Color цветПены = new Color(0.69f, 0.96f, 1f, прозрачностьПены * пульс);
            if (блокПены == null)
                блокПены = new MaterialPropertyBlock();
            материалПены.SetColor(BaseColorId, цветПены);
            if (материалПены.HasProperty(ColorId))
                материалПены.SetColor(ColorId, цветПены);
            блокПены.SetColor(BaseColorId, цветПены);
            блокПены.SetColor(ColorId, цветПены);
            рендерПены.SetPropertyBlock(блокПены);
        }
    }

    private bool СоздатьСеткуВолн()
    {
        int ячеек = Mathf.Clamp(деления, 192, 384);
        int сторона = ячеек + 1;
        Bounds границы = исходнаяСетка.bounds;
        // Расширяем саму область построения сетки в мировых метрах.
        // Ранее менялась только классификация точек внутри прежних границ,
        // поэтому вода не могла продолжиться за край исходного меша.
        float масштабX = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
        float масштабZ = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.z));
        float отступX = заходВодыПодБерег / масштабX;
        float отступZ = заходВодыПодБерег / масштабZ;
        границы.Expand(new Vector3(отступX * 2f, 0f, отступZ * 2f));
        float yВерх = исходнаяСетка.bounds.max.y + 0.0005f;

        // Сначала строим исходную регулярную сетку и измеряем высоту Terrain
        // в каждой её точке. Затем обрезаем каждый треугольник по уровню моря.
        Vector3[] исходнаяСеткаВершин = new Vector3[сторона * сторона];
        Vector2[] исходныеUV = new Vector2[исходнаяСеткаВершин.Length];
        высотаБерега = new float[исходнаяСеткаВершин.Length];
        естьТеррейн = new bool[исходнаяСеткаВершин.Length];
        Terrain[] террейны = Terrain.activeTerrains;
        НайтиКоллайдерыОстровов();
        int точекСуши = 0;
        int точекВоды = 0;
        string примерыСуши = "";
        string примерыВоды = "";
        масштабY = transform.lossyScale.y;
        уровеньМоря = transform.TransformPoint(new Vector3(0f, yВерх, 0f)).y;

        for (int z = 0; z < сторона; z++)
        {
            float v = z / (float)ячеек;
            for (int x = 0; x < сторона; x++)
            {
                float u = x / (float)ячеек;
                int индекс = z * сторона + x;
                Vector3 локальная = new Vector3(
                    Mathf.Lerp(границы.min.x, границы.max.x, u), yВерх,
                    Mathf.Lerp(границы.min.z, границы.max.z, v));
                исходнаяСеткаВершин[индекс] = локальная;
                Vector3 мировая = transform.TransformPoint(локальная);

                if (НайтиВысотуЗемли(террейны, коллайдерыСуши, мировая, уровеньМоря,
                    out float высотаЗемли, out string источникЗемли))
                {
                    // Сушей считаем только поверхность, которая действительно выше моря.
                    естьТеррейн[индекс] = true;
                    высотаБерега[индекс] = высотаЗемли;
                    точекСуши++;
                    if (точекСуши <= 6)
                        примерыСуши += $" ({мировая.x:F1}, {мировая.y:F1}, {мировая.z:F1}; " +
                                       $"верх {высотаЗемли:F1}; объект: {источникЗемли})";
                }
                else
                {
                    // Подводное дно и точки без поверхности считаются водой.
                    высотаБерега[индекс] = уровеньМоря - 1000f;
                    точекВоды++;
                    if (точекВоды <= 6)
                    {
                        string поверхность = float.IsNegativeInfinity(высотаЗемли)
                            ? "поверхность не найдена"
                            : $"поверхность {высотаЗемли:F1}; объект: {источникЗемли}";
                        примерыВоды += $" ({мировая.x:F1}, {мировая.y:F1}, {мировая.z:F1}; {поверхность})";
                    }
                }

                исходныеUV[индекс] = new Vector2(u, v);
            }
        }

        вершиныСеткиДляПены = исходнаяСеткаВершин;
        float[] затуханиеВолнНаСетке = РассчитатьЗатуханиеВолн(исходнаяСеткаВершин, сторона, ячеек);
        // Визуальная поверхность воды заходит под берег, чтобы не оставлять
        // щель из-за различий между выборкой высоты Terrain и его рендер-сеткой.
        высотаДляОбрезки = (float[])высотаБерега.Clone();
        РасширитьВодуПодБерег(исходнаяСеткаВершин, сторона, ячеек);

        Debug.Log(
            $"[МорскиеВолны] Диагностика берега: точек суши выше уровня моря: {точекСуши}; " +
            $"точек воды (подводное дно или нет поверхности): {точекВоды}; " +
            $"уровень моря Y={уровеньМоря:F2}.\n" +
            $"Примеры суши:{(string.IsNullOrEmpty(примерыСуши) ? " нет" : примерыСуши)}\n" +
            $"Примеры воды:{(string.IsNullOrEmpty(примерыВоды) ? " нет" : примерыВоды)}",
            this);

        List<Vector3> обрезанныеВершины = new List<Vector3>(сторона * сторона);
        List<Vector2> обрезанныеUV = new List<Vector2>(сторона * сторона);
        List<float> обрезанныеМножителиВолн = new List<float>(сторона * сторона);
        List<int> треугольники = new List<int>(ячеек * ячеек * 6);

        for (int z = 0; z < ячеек; z++)
        {
            for (int x = 0; x < ячеек; x++)
            {
                int a = z * сторона + x;
                int b = a + сторона;
                int c = a + 1;
                int d = b + 1;

                // Сохраняем исходную диагональ ячейки, чтобы не менять рисунок сетки.
                ДобавитьОбрезанныйТреугольник(a, b, c, исходнаяСеткаВершин, исходныеUV, затуханиеВолнНаСетке,
                    обрезанныеВершины, обрезанныеUV, обрезанныеМножителиВолн, треугольники);
                ДобавитьОбрезанныйТреугольник(c, b, d, исходнаяСеткаВершин, исходныеUV, затуханиеВолнНаСетке,
                    обрезанныеВершины, обрезанныеUV, обрезанныеМножителиВолн, треугольники);
            }
        }

        // Не оставляем исходный Cube, если Terrain не найден или вся выборка
        // ошибочно классифицирована как суша: в таком случае хотя бы создаём
        // рабочую водную сетку и выводим диагностику в Console.
        if (обрезанныеВершины.Count == 0 || треугольники.Count == 0)
        {
            Debug.LogWarning(
                $"[МорскиеВолны] Обрезка не дала ни одного водного треугольника. " +
                $"Активных Terrain: {(террейны == null ? 0 : террейны.Length)}. " +
                "Создаю полную сетку воды как резервный вариант; проверьте высоту воды и Terrain.",
                this);

            обрезанныеВершины.Clear();
            обрезанныеUV.Clear();
            обрезанныеМножителиВолн.Clear();
            треугольники.Clear();

            for (int z = 0; z < ячеек; z++)
            {
                for (int x = 0; x < ячеек; x++)
                {
                    int a = z * сторона + x;
                    int b = a + сторона;
                    int cc = a + 1;
                    int d = b + 1;
                    int start = обрезанныеВершины.Count;

                    обрезанныеВершины.Add(исходнаяСеткаВершин[a]);
                    обрезанныеВершины.Add(исходнаяСеткаВершин[b]);
                    обрезанныеВершины.Add(исходнаяСеткаВершин[cc]);
                    обрезанныеВершины.Add(исходнаяСеткаВершин[d]);
                    обрезанныеUV.Add(исходныеUV[a]);
                    обрезанныеUV.Add(исходныеUV[b]);
                    обрезанныеUV.Add(исходныеUV[cc]);
                    обрезанныеUV.Add(исходныеUV[d]);
                    обрезанныеМножителиВолн.Add(1f);
                    обрезанныеМножителиВолн.Add(1f);
                    обрезанныеМножителиВолн.Add(1f);
                    обрезанныеМножителиВолн.Add(1f);

                    треугольники.Add(start);
                    треугольники.Add(start + 1);
                    треугольники.Add(start + 2);
                    треугольники.Add(start + 2);
                    треугольники.Add(start + 1);
                    треугольники.Add(start + 3);
                }
            }
        }

        вершины = обрезанныеВершины.ToArray();
        исходныеВершины = (Vector3[])вершины.Clone();
        множительВолн = обрезанныеМножителиВолн.ToArray();
        мировыеX = new float[вершины.Length];
        мировыеZ = new float[вершины.Length];
        for (int i = 0; i < вершины.Length; i++)
        {
            Vector3 мировая = transform.TransformPoint(исходныеВершины[i]);
            мировыеX[i] = мировая.x;
            мировыеZ[i] = мировая.z;
        }

        сеткаВолн = new Mesh
        {
            name = "Море — волновая сетка (обрезана по берегу)",
            hideFlags = HideFlags.DontSave,
            indexFormat = IndexFormat.UInt32
        };
        сеткаВолн.MarkDynamic();
        сеткаВолн.SetVertices(вершины);
        сеткаВолн.SetUVs(0, обрезанныеUV);
        сеткаВолн.SetTriangles(треугольники, 0);
        сеткаВолн.normals = СоздатьНормалиВверх(вершины.Length);
        сеткаВолн.bounds = new Bounds(
            new Vector3(границы.center.x, yВерх, границы.center.z),
            new Vector3(границы.size.x,
                Mathf.Max(0.1f, (высотаПервойВолны + высотаВторойВолны) * 2f + 0.1f),
                границы.size.z));
        фильтрСетки.sharedMesh = сеткаВолн;
        return true;
    }


    private float[] РассчитатьЗатуханиеВолн(Vector3[] точкиСетки, int сторона, int ячеек)
    {
        float[] результат = new float[точкиСетки.Length];
        float шагX = Mathf.Abs(исходнаяСетка.bounds.size.x) / ячеек * Mathf.Abs(transform.lossyScale.x);
        float шагZ = Mathf.Abs(исходнаяСетка.bounds.size.z) / ячеек * Mathf.Abs(transform.lossyScale.z);
        float минимальныйШаг = Mathf.Max(0.001f, Mathf.Min(шагX, шагZ));
        int радиусЯчеек = Mathf.CeilToInt(ширинаЗатуханияУБерега / минимальныйШаг) + 1;

        for (int z = 0; z < сторона; z++)
        {
            for (int x = 0; x < сторона; x++)
            {
                int индекс = z * сторона + x;
                if (естьТеррейн[индекс])
                {
                    результат[индекс] = 0f;
                    continue;
                }

                float ближайшееРасстояние = float.PositiveInfinity;
                int minZ = Mathf.Max(0, z - радиусЯчеек);
                int maxZ = Mathf.Min(сторона - 1, z + радиусЯчеек);
                int minX = Mathf.Max(0, x - радиусЯчеек);
                int maxX = Mathf.Min(сторона - 1, x + радиусЯчеек);

                for (int соседZ = minZ; соседZ <= maxZ; соседZ++)
                {
                    for (int соседX = minX; соседX <= maxX; соседX++)
                    {
                        int сосед = соседZ * сторона + соседX;
                        if (!естьТеррейн[сосед])
                            continue;

                        Vector3 разница = точкиСетки[индекс] - точкиСетки[сосед];
                        float расстояние = new Vector2(разница.x * transform.lossyScale.x,
                            разница.z * transform.lossyScale.z).magnitude;
                        if (расстояние < ближайшееРасстояние)
                            ближайшееРасстояние = расстояние;
                    }
                }

                результат[индекс] = float.IsPositiveInfinity(ближайшееРасстояние)
                    ? 1f
                    : Mathf.SmoothStep(0f, 1f, ближайшееРасстояние / ширинаЗатуханияУБерега);
            }
        }

        return результат;
    }



    private void РасширитьВодуПодБерег(Vector3[] точкиСетки, int сторона, int ячеек)
    {
        if (заходВодыПодБерег <= 0f)
            return;

        // Размер ячейки берём уже из расширенной сетки, а не из исходного меша.
        float шагX = Vector3.Distance(
            transform.TransformPoint(точкиСетки[0]),
            transform.TransformPoint(точкиСетки[1]));
        float шагZ = Vector3.Distance(
            transform.TransformPoint(точкиСетки[0]),
            transform.TransformPoint(точкиСетки[сторона]));

        int радиусX = Mathf.CeilToInt(заходВодыПодБерег / Mathf.Max(0.001f, шагX)) + 1;
        int радиусZ = Mathf.CeilToInt(заходВодыПодБерег / Mathf.Max(0.001f, шагZ)) + 1;
        float допускСетки = 0.5f * Mathf.Sqrt(шагX * шагX + шагZ * шагZ);
        float максимальноеРасстояние = заходВодыПодБерег + допускСетки;
        float квадратРасстояния = максимальноеРасстояние * максимальноеРасстояние;

        for (int z = 0; z < сторона; z++)
        {
            for (int x = 0; x < сторона; x++)
            {
                int индекс = z * сторона + x;
                if (!естьТеррейн[индекс])
                    continue;

                Vector3 мироваяТочка = transform.TransformPoint(точкиСетки[индекс]);
                int minZ = Mathf.Max(0, z - радиусZ);
                int maxZ = Mathf.Min(сторона - 1, z + радиусZ);
                int minX = Mathf.Max(0, x - радиусX);
                int maxX = Mathf.Min(сторона - 1, x + радиусX);
                bool рядомСВодой = false;

                for (int соседZ = minZ; соседZ <= maxZ && !рядомСВодой; соседZ++)
                {
                    for (int соседX = minX; соседX <= maxX; соседX++)
                    {
                        int сосед = соседZ * сторона + соседX;
                        if (естьТеррейн[сосед])
                            continue;

                        Vector3 мироваяСоседняяТочка = transform.TransformPoint(точкиСетки[сосед]);
                        float dx = мироваяТочка.x - мироваяСоседняяТочка.x;
                        float dz = мироваяТочка.z - мироваяСоседняяТочка.z;
                        if (dx * dx + dz * dz <= квадратРасстояния)
                        {
                            рядомСВодой = true;
                            break;
                        }
                    }
                }

                if (рядомСВодой)
                    высотаДляОбрезки[индекс] = уровеньМоря - 0.001f;
            }
        }
    }

    private struct ВершинаОбрезки
    {
        public Vector3 позиция;
        public Vector2 uv;
        public float сторона;
        public float затухание;

        public ВершинаОбрезки(Vector3 позиция, Vector2 uv, float сторона, float затухание)
        {
            this.позиция = позиция;
            this.uv = uv;
            this.сторона = сторона;
            this.затухание = затухание;
        }
    }

    private void ДобавитьОбрезанныйТреугольник(
        int ia, int ib, int ic, Vector3[] исходныеТочки, Vector2[] исходныеUV, float[] затуханиеСетки,
        List<Vector3> вершиныРезультата, List<Vector2> uvРезультата, List<float> множителиВолнРезультата, List<int> индексыРезультата)
    {
        List<ВершинаОбрезки> вход = new List<ВершинаОбрезки>(4)
        {
            new ВершинаОбрезки(исходныеТочки[ia], исходныеUV[ia], уровеньМоря - высотаДляОбрезки[ia], затуханиеСетки[ia]),
            new ВершинаОбрезки(исходныеТочки[ib], исходныеUV[ib], уровеньМоря - высотаДляОбрезки[ib], затуханиеСетки[ib]),
            new ВершинаОбрезки(исходныеТочки[ic], исходныеUV[ic], уровеньМоря - высотаДляОбрезки[ic], затуханиеСетки[ic])
        };
        List<ВершинаОбрезки> выход = new List<ВершинаОбрезки>(4);

        // Sutherland–Hodgman: оставляем только часть треугольника,
        // где поверхность Terrain находится ниже уровня воды.
        ВершинаОбрезки предыдущая = вход[вход.Count - 1];
        bool предыдущаяВВоде = предыдущая.сторона >= 0f;
        for (int i = 0; i < вход.Count; i++)
        {
            ВершинаОбрезки текущая = вход[i];
            bool текущаяВВоде = текущая.сторона >= 0f;

            if (текущаяВВоде != предыдущаяВВоде)
            {
                float t = предыдущая.сторона / (предыдущая.сторона - текущая.сторона);
                выход.Add(new ВершинаОбрезки(
                    Vector3.Lerp(предыдущая.позиция, текущая.позиция, t),
                    Vector2.Lerp(предыдущая.uv, текущая.uv, t),
                    0f, 0f));
            }

            if (текущаяВВоде)
                выход.Add(текущая);

            предыдущая = текущая;
            предыдущаяВВоде = текущаяВВоде;
        }

        if (выход.Count < 3)
            return;

        int начало = вершиныРезультата.Count;
        for (int i = 0; i < выход.Count; i++)
        {
            вершиныРезультата.Add(выход[i].позиция);
            uvРезультата.Add(выход[i].uv);
            множителиВолнРезультата.Add(выход[i].затухание);
        }

        for (int i = 1; i < выход.Count - 1; i++)
        {
            индексыРезультата.Add(начало);
            индексыРезультата.Add(начало + i);
            индексыРезультата.Add(начало + i + 1);
        }
    }

    private void СоздатьПенуУБерега()
    {
        if (естьТеррейн == null || естьТеррейн.Length == 0)
        {
            Debug.LogWarning("[МорскиеВолны] Пена не создана: данные берега отсутствуют. Проверьте, что сетка воды успешно построена.", this);
            return;
        }

        int ячеек = Mathf.Clamp(деления, 192, 384);
        int сторона = ячеек + 1;
        float[] разницаВысот = new float[сторона * сторона];
        for (int z = 0; z < сторона; z++)
        {
            for (int x = 0; x < сторона; x++)
            {
                int индекс = z * сторона + x;
                if (!естьТеррейн[индекс])
                    разницаВысот[индекс] = 1000f;
                else
                    // Positive means water; negative means land above sea level.
                    разницаВысот[индекс] = уровеньМоря - высотаБерега[индекс];
            }
        }

        List<Vector3> точки = new List<Vector3>(2048);
        List<int> индексы = new List<int>(3072);
        float yПены = исходнаяСетка.bounds.max.y + 0.025f / Mathf.Max(0.001f, масштабY);

        for (int z = 0; z < ячеек; z++)
        {
            for (int x = 0; x < ячеек; x++)
            {
                int a = z * сторона + x;
                int b = a + 1;
                int c = a + сторона;
                int d = c + 1;
                Vector3 pa = вершиныСеткиДляПены[a];
                Vector3 pb = вершиныСеткиДляПены[b];
                Vector3 pc = вершиныСеткиДляПены[c];
                Vector3 pd = вершиныСеткиДляПены[d];
                List<Vector3> пересечения = null;
                ДобавитьПересечение(pa, pb, разницаВысот[a], разницаВысот[b], ref пересечения);
                ДобавитьПересечение(pb, pd, разницаВысот[b], разницаВысот[d], ref пересечения);
                ДобавитьПересечение(pd, pc, разницаВысот[d], разницаВысот[c], ref пересечения);
                ДобавитьПересечение(pc, pa, разницаВысот[c], разницаВысот[a], ref пересечения);

                if (пересечения == null || пересечения.Count < 2)
                    continue;

                float средняяВысота = (разницаВысот[a] + разницаВысот[b] + разницаВысот[c] + разницаВысот[d]) * 0.25f;
                if (пересечения.Count == 2)
                    ДобавитьПолосуПены(пересечения[0], пересечения[1], pa, pb, pc, pd,
                        средняяВысота, yПены, ширинаПены, заходПеныНаСушу, точки, индексы);
                else if (пересечения.Count == 4)
                {
                    ДобавитьПолосуПены(пересечения[0], пересечения[1], pa, pb, pc, pd,
                        средняяВысота, yПены, ширинаПены, заходПеныНаСушу, точки, индексы);
                    ДобавитьПолосуПены(пересечения[2], пересечения[3], pa, pb, pc, pd,
                        средняяВысота, yПены, ширинаПены, заходПеныНаСушу, точки, индексы);
                }
            }
        }

        if (точки.Count == 0)
        {
            Debug.LogWarning("[МорскиеВолны] Пена не создана: на сетке не найдено пересечений уровня моря с сушей. Проверьте Terrain/коллайдеры острова и уровень воды.", this);
            return;
        }

        // Поднимаем только ту часть береговой полосы, которая действительно
        // находится над сушей. Иначе плоский меш на уровне моря оказывается
        // внутри склона острова и полностью перекрывается Terrain/MeshRenderer.
        Terrain[] террейныПены = Terrain.activeTerrains;
        for (int i = 0; i < точки.Count; i++)
        {
            Vector3 мироваяТочка = transform.TransformPoint(точки[i]);
            if (НайтиВысотуЗемли(террейныПены, коллайдерыСуши, мироваяТочка,
                уровеньМоря, out float высотаСуши, out string источник))
            {
                мироваяТочка.y = высотаСуши + 0.04f;
                точки[i] = transform.InverseTransformPoint(мироваяТочка);
            }
        }

        объектПены = new GameObject("Пена прибоя");
        объектПены.transform.SetParent(transform, false);
        объектПены.hideFlags = HideFlags.DontSave;
        MeshFilter filter = объектПены.AddComponent<MeshFilter>();
        сеткаПены = new Mesh { name = "Контур прибоя", hideFlags = HideFlags.DontSave };
        filter.sharedMesh = сеткаПены;
        сеткаПены.SetVertices(точки);
        сеткаПены.SetTriangles(индексы, 0);
        сеткаПены.RecalculateBounds();
        исходныеВершиныПены = точки.ToArray();
        вершиныПены = new Vector3[исходныеВершиныПены.Length];
        мировыеXPены = new float[исходныеВершиныПены.Length];
        мировыеZПены = new float[исходныеВершиныПены.Length];
        for (int i = 0; i < исходныеВершиныПены.Length; i++)
        {
            Vector3 world = transform.TransformPoint(исходныеВершиныПены[i]);
            мировыеXPены[i] = world.x;
            мировыеZПены[i] = world.z;
        }

        рендерПены = объектПены.AddComponent<MeshRenderer>();
        рендерПены.shadowCastingMode = ShadowCastingMode.Off;
        рендерПены.receiveShadows = false;
        рендерПены.lightProbeUsage = LightProbeUsage.Off;
        рендерПены.reflectionProbeUsage = ReflectionProbeUsage.Off;
        материалПены = СоздатьМатериалПены();
        if (материалПены == null)
        {
            рендерПены.enabled = false;
            return;
        }

        рендерПены.sharedMaterial = материалПены;
        блокПены = new MaterialPropertyBlock();
        последняяШиринаПены = ширинаПены;
        последнийЗаходПеныНаСушу = заходПеныНаСушу;
        Debug.Log($"[МорскиеВолны] Береговая пена создана: вершин {исходныеВершиныПены.Length}, ширина {ширинаПены:F2}, заход на сушу {заходПеныНаСушу:F2}.", this);
    }

    private void ПерестроитьПенуУБерега()
    {
        УдалитьПенуУБерега();
        СоздатьПенуУБерега();
        // Сохраняем значения даже при отсутствии подходящей береговой линии,
        // чтобы не пытаться перестраивать меш каждый кадр.
        последняяШиринаПены = ширинаПены;
        последнийЗаходПеныНаСушу = заходПеныНаСушу;
    }

    private void УдалитьПенуУБерега()
    {
        if (объектПены != null)
        {
            if (Application.isPlaying) Destroy(объектПены);
            else DestroyImmediate(объектПены);
            объектПены = null;
        }
        if (сеткаПены != null)
        {
            if (Application.isPlaying) Destroy(сеткаПены);
            else DestroyImmediate(сеткаПены);
            сеткаПены = null;
        }
        if (материалПены != null)
        {
            if (Application.isPlaying) Destroy(материалПены);
            else DestroyImmediate(материалПены);
            материалПены = null;
        }
        рендерПены = null;
        блокПены = null;
        исходныеВершиныПены = null;
        вершиныПены = null;
        мировыеXPены = null;
        мировыеZПены = null;
    }

    private void ОбновитьВысотуПены(float время, float k1, float k2, float фаза1, float фаза2, float делениеY)
    {
        if (сеткаПены == null || исходныеВершиныПены == null)
            return;

        for (int i = 0; i < исходныеВершиныПены.Length; i++)
        {
            float волна1 = Mathf.Sin((мировыеXPены[i] * 0.82f + мировыеZПены[i] * 0.57f) * k1 + фаза1)
                           * высотаПервойВолны;
            float волна2 = Mathf.Sin((мировыеXPены[i] * 0.68f + мировыеZПены[i] * 0.73f) * k2 - фаза2)
                           * высотаВторойВолны;
            Vector3 position = исходныеВершиныПены[i];
            position.y += (волна1 + волна2) / делениеY;
            вершиныПены[i] = position;
        }

        сеткаПены.SetVertices(вершиныПены, 0, вершиныПены.Length, MeshUpdateFlags.DontRecalculateBounds);
    }

    private static void ДобавитьПересечение(
        Vector3 a, Vector3 b, float va, float vb, ref List<Vector3> points)
    {
        if ((va < 0f) == (vb < 0f))
            return;

        float t = va / (va - vb);
        if (points == null)
            points = new List<Vector3>(4);
        points.Add(Vector3.Lerp(a, b, Mathf.Clamp01(t)));
    }

    private static void ДобавитьПолосуПены(
        Vector3 a, Vector3 b, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 pd,
        float средняяВысота, float y, float width, float landOverlap, List<Vector3> vertices, List<int> triangles)
    {
        Vector3 direction = b - a;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            return;

        direction.Normalize();
        Vector3 middle = (a + b) * 0.5f;
        Vector3 cellMiddle = (pa + pb + pc + pd) * 0.25f;
        Vector3 waterSide = cellMiddle - middle;
        waterSide.y = 0f;
        if (средняяВысота < 0f)
            waterSide = -waterSide;
        waterSide -= direction * Vector3.Dot(waterSide, direction);
        if (waterSide.sqrMagnitude < 0.0001f)
            waterSide = new Vector3(-direction.z, 0f, direction.x);
        waterSide.Normalize();
        // Береговая полоса немного перекрывает сушу и продолжается в сторону воды.
        Vector3 landOffset = -waterSide * landOverlap;
        Vector3 waterOffset = waterSide * width;
        a.y = y;
        b.y = y;
        int start = vertices.Count;
        vertices.Add(a + landOffset);
        vertices.Add(a + waterOffset);
        vertices.Add(b + landOffset);
        vertices.Add(b + waterOffset);
        Vector3 offset = waterOffset - landOffset;
        if (Vector3.Cross(offset, direction).y >= 0f)
        {
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start + 1);
            triangles.Add(start + 3);
            triangles.Add(start + 2);
        }
        else
        {
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 1);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }
    }

    private void НайтиКоллайдерыОстровов()
    {
        коллайдерыСуши.Clear();
        созданныеКоллайдерыСуши.Clear();

        // В проекте есть суша, собранная в отдельный Combined Mesh
        // (например, объект "ОстровМайн"). Terrain.SampleHeight такие объекты
        // не видит, поэтому добавляем временные MeshCollider только островам.
        MeshFilter[] фильтры = FindObjectsOfType<MeshFilter>();
        for (int i = 0; i < фильтры.Length; i++)
        {
            MeshFilter filter = фильтры[i];
            if (filter == null || filter.sharedMesh == null || filter.transform == transform)
                continue;

            // В этой сцене острова помечены не только именем:
            // на скриншотах у них Tag "Пол" и/или Layer "Сталь".
            // После объединения геометрии имя MeshFilter становится "Combined Mesh",
            // поэтому ориентируемся также на тег и слой самого GameObject.
            string имя = filter.gameObject.name.ToLowerInvariant();
            bool имяПохожеНаСушу = имя.Contains("остров") || имя.Contains("island") ||
                                  имя.Contains("landmass") || имя.Contains("суша");
            bool тегПола = filter.gameObject.CompareTag("Пол");
            int слойСтали = LayerMask.NameToLayer("Сталь");
            bool слойСуши = слойСтали >= 0 && filter.gameObject.layer == слойСтали;
            if (!имяПохожеНаСушу && !тегПола && !слойСуши)
                continue;

            MeshCollider meshCollider = filter.GetComponent<MeshCollider>();
            if (meshCollider == null)
            {
                meshCollider = filter.gameObject.AddComponent<MeshCollider>();
                meshCollider.hideFlags = HideFlags.HideAndDontSave;
                созданныеКоллайдерыСуши.Add(meshCollider);
            }

            // MeshCollider должен использовать именно объединённую геометрию MeshFilter.
            if (meshCollider.sharedMesh != filter.sharedMesh)
                meshCollider.sharedMesh = filter.sharedMesh;
            meshCollider.enabled = true;

            if (meshCollider.sharedMesh != null)
            {
                коллайдерыСуши.Add(meshCollider);
                Debug.Log($"[МорскиеВолны] Суша для обрезки: {filter.gameObject.name}, tag={filter.gameObject.tag}, layer={LayerMask.LayerToName(filter.gameObject.layer)}", filter.gameObject);
            }
        }

        Debug.Log($"[МорскиеВолны] Для береговой обрезки найдено Mesh-островов: {коллайдерыСуши.Count}.", this);
    }

    private static bool НайтиВысотуЗемли(
        Terrain[] террейны, List<MeshCollider> meshКоллайдеры, Vector3 world,
        float уровеньМоря, out float высота, out string источник)
    {
        bool найдено = false;
        высота = float.NegativeInfinity;
        источник = "нет поверхности";

        // Проверяем Terrain по реальной высоте heightmap, включая позицию и масштаб объекта.
        // SampleHeight здесь не используем: явное преобразование координат делает
        // сравнение с мировым уровнем моря однозначным.
        if (террейны != null)
        {
            for (int i = 0; i < террейны.Length; i++)
            {
                Terrain terrain = террейны[i];
                if (terrain == null || terrain.terrainData == null)
                    continue;

                Vector3 local = terrain.transform.InverseTransformPoint(world);
                Vector3 size = terrain.terrainData.size;
                if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z)
                    continue;

                float normalizedX = Mathf.Clamp01(local.x / size.x);
                float normalizedZ = Mathf.Clamp01(local.z / size.z);
                float localHeight = terrain.terrainData.GetInterpolatedHeight(normalizedX, normalizedZ);
                float worldHeight = terrain.transform.TransformPoint(
                    new Vector3(local.x, localHeight, local.z)).y;

                if (!найдено || worldHeight > высота)
                {
                    высота = worldHeight;
                    источник = $"Terrain '{terrain.name}' (tag={terrain.tag}, layer={LayerMask.LayerToName(terrain.gameObject.layer)})";
                }
                найдено = true;
            }
        }

        // Затем проверяем отдельные острова по их реальной Mesh-геометрии.
        if (meshКоллайдеры != null && meshКоллайдеры.Count > 0)
        {
            Ray луч = new Ray(
                new Vector3(world.x, world.y + 10000f, world.z),
                Vector3.down);
            for (int i = 0; i < meshКоллайдеры.Count; i++)
            {
                MeshCollider meshCollider = meshКоллайдеры[i];
                if (meshCollider == null || !meshCollider.enabled || meshCollider.sharedMesh == null)
                    continue;

                if (meshCollider.Raycast(луч, out RaycastHit hit, 20000f))
                {
                    if (!найдено || hit.point.y > высота)
                    {
                        высота = hit.point.y;
                        GameObject hitObject = hit.collider.gameObject;
                        источник = $"MeshCollider '{hitObject.name}' (tag={hitObject.tag}, layer={LayerMask.LayerToName(hitObject.layer)})";
                    }
                    найдено = true;
                }
            }
        }

        if (!найдено)
            return false;

        // Ключевое исправление: поверхность ниже уровня моря — это подводное дно,
        // а не суша. Только точки выше моря участвуют в береговой обрезке.
        return высота > уровеньМоря + 0.001f;
    }

    private static Vector3[] СоздатьНормалиВверх(int количество)
    {
        Vector3[] normals = new Vector3[количество];
        for (int i = 0; i < normals.Length; i++)
            normals[i] = Vector3.up;
        return normals;
    }

    private static Material СоздатьМатериалПены()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            return null;

        Material material = new Material(shader)
        {
            name = "Пена прибоя (runtime)",
            hideFlags = HideFlags.DontSave,
            renderQueue = (int)RenderQueue.Transparent + 1
        };
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetColor(BaseColorId, new Color(0.69f, 0.96f, 1f, 0.62f));
        return material;
    }

    private void OnDisable()
    {
        if (фильтрСетки != null && фильтрСетки.sharedMesh == сеткаВолн)
            фильтрСетки.sharedMesh = исходнаяСетка;

        УдалитьRuntimeОбъекты();
        готово = false;
    }

    private void OnDestroy()
    {
        УдалитьRuntimeОбъекты();
    }

    private void УдалитьRuntimeОбъекты()
    {
        for (int i = 0; i < созданныеКоллайдерыСуши.Count; i++)
        {
            if (созданныеКоллайдерыСуши[i] != null)
            {
                if (Application.isPlaying) Destroy(созданныеКоллайдерыСуши[i]);
                else DestroyImmediate(созданныеКоллайдерыСуши[i]);
            }
        }
        созданныеКоллайдерыСуши.Clear();
        коллайдерыСуши.Clear();

        if (объектПены != null)
        {
            if (Application.isPlaying)
                Destroy(объектПены);
            else
                DestroyImmediate(объектПены);
            объектПены = null;
        }

        if (сеткаВолн != null)
        {
            if (Application.isPlaying)
                Destroy(сеткаВолн);
            else
                DestroyImmediate(сеткаВолн);
            сеткаВолн = null;
        }

        if (материалПены != null)
        {
            if (Application.isPlaying)
                Destroy(материалПены);
            else
                DestroyImmediate(материалПены);
            материалПены = null;
        }
    }
}
