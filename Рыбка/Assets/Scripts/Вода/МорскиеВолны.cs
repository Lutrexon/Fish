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
    [SerializeField, Range(48, 144)] private int деления = 96;
    [SerializeField, Min(0f)] private float высотаПервойВолны = 0.06f;
    [SerializeField, Min(0f)] private float высотаВторойВолны = 0.03f;
    [SerializeField, Min(2f)] private float длинаПервойВолны = 58f;
    [SerializeField, Min(2f)] private float длинаВторойВолны = 37f;
    [SerializeField, Min(0f)] private float скоростьПервойВолны = 0.9f;
    [SerializeField, Min(0f)] private float скоростьВторойВолны = 1.3f;

    [Header("Пена у берега")]
    [SerializeField, Range(0.25f, 4f)] private float ширинаПены = 1.6f;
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
    private float[] высотаБерега;
    private bool[] естьТеррейн;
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
            позиция.y += (волна1 + волна2) / делениеY;
            вершины[i] = позиция;
        }

        сеткаВолн.SetVertices(вершины, 0, вершины.Length, MeshUpdateFlags.DontRecalculateBounds);

        ОбновитьВысотуПены(время, k1, k2, фаза1, фаза2, делениеY);
        if (рендерПены != null && материалПены != null)
        {
            float пульс = 0.58f + 0.42f * (0.5f + 0.5f * Mathf.Sin(время * скоростьПульсаПены));
            Color цветПены = new Color(0.69f, 0.96f, 1f, прозрачностьПены * пульс);
            блокПены.SetColor(BaseColorId, цветПены);
            блокПены.SetColor(ColorId, цветПены);
            рендерПены.SetPropertyBlock(блокПены);
        }
    }

    private bool СоздатьСеткуВолн()
    {
        int ячеек = Mathf.Clamp(деления, 48, 144);
        int сторона = ячеек + 1;
        Bounds границы = исходнаяСетка.bounds;
        float yВерх = границы.max.y + 0.0005f;

        вершины = new Vector3[сторона * сторона];
        исходныеВершины = new Vector3[вершины.Length];
        мировыеX = new float[вершины.Length];
        мировыеZ = new float[вершины.Length];
        высотаБерега = new float[вершины.Length];
        естьТеррейн = new bool[вершины.Length];
        Terrain[] террейны = Terrain.activeTerrains;
        Vector2[] uv = new Vector2[вершины.Length];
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
                вершины[индекс] = локальная;
                исходныеВершины[индекс] = локальная;
                Vector3 мировая = transform.TransformPoint(локальная);
                мировыеX[индекс] = мировая.x;
                мировыеZ[индекс] = мировая.z;
                if (террейны != null && НайтиВысотуЗемли(террейны, мировая, out float высотаЗемли))
                {
                    естьТеррейн[индекс] = true;
                    высотаБерега[индекс] = высотаЗемли;
                }
                else
                    высотаБерега[индекс] = уровеньМоря - 1000f;
                uv[индекс] = new Vector2(u, v);
            }
        }

        int[] треугольники = new int[ячеек * ячеек * 6];
        int треугольник = 0;
        for (int z = 0; z < ячеек; z++)
        {
            for (int x = 0; x < ячеек; x++)
            {
                int a = z * сторона + x;
                int b = a + сторона;
                int c = a + 1;
                int d = b + 1;
                треугольники[треугольник++] = a;
                треугольники[треугольник++] = b;
                треугольники[треугольник++] = c;
                треугольники[треугольник++] = c;
                треугольники[треугольник++] = b;
                треугольники[треугольник++] = d;
            }
        }

        сеткаВолн = new Mesh
        {
            name = "Море — волновая сетка",
            hideFlags = HideFlags.DontSave
        };
        сеткаВолн.MarkDynamic();
        сеткаВолн.vertices = вершины;
        сеткаВолн.uv = uv;
        сеткаВолн.triangles = треугольники;
        сеткаВолн.normals = СоздатьНормалиВверх(вершины.Length);
        сеткаВолн.bounds = new Bounds(
            границы.center + Vector3.up * yВерх,
            new Vector3(границы.size.x, (высотаПервойВолны + высотаВторойВолны) * 2f, границы.size.z));
        фильтрСетки.sharedMesh = сеткаВолн;
        return true;
    }

    private void СоздатьПенуУБерега()
    {
        if (естьТеррейн == null || естьТеррейн.Length == 0)
            return;

        int ячеек = Mathf.Clamp(деления, 48, 144);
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
                Vector3 pa = исходныеВершины[a];
                Vector3 pb = исходныеВершины[b];
                Vector3 pc = исходныеВершины[c];
                Vector3 pd = исходныеВершины[d];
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
                        средняяВысота, yПены, ширинаПены, точки, индексы);
                else if (пересечения.Count == 4)
                {
                    ДобавитьПолосуПены(пересечения[0], пересечения[1], pa, pb, pc, pd,
                        средняяВысота, yПены, ширинаПены, точки, индексы);
                    ДобавитьПолосуПены(пересечения[2], пересечения[3], pa, pb, pc, pd,
                        средняяВысота, yПены, ширинаПены, точки, индексы);
                }
            }
        }

        if (точки.Count == 0)
            return;

        объектПены = new GameObject("Пена прибоя");
        объектПены.transform.SetParent(transform, false);
        объектПены.hideFlags = HideFlags.DontSave;
        MeshFilter filter = объектПены.AddComponent<MeshFilter>();
        сеткаПены = new Mesh { name = "Контур прибоя", hideFlags = HideFlags.DontSave };
        filter.sharedMesh = сеткаПены;
        сеткаПены.SetVertices(точки);
        сеткаПены.SetTriangles(индексы, 0);
        сеткаПены.bounds = сеткаВолн.bounds;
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
        float средняяВысота, float y, float width, List<Vector3> vertices, List<int> triangles)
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
        Vector3 offset = waterSide * width;
        a.y = y;
        b.y = y;
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(a + offset);
        vertices.Add(b);
        vertices.Add(b + offset);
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

    private static bool НайтиВысотуЗемли(Terrain[] террейны, Vector3 world, out float высота)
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

            высота = terrain.SampleHeight(world);
            return true;
        }

        высота = 0f;
        return false;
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
        material.SetOverrideTag("RenderType", "Transparent");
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
