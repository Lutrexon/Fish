using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class ScriptedShorelineWaves : MonoBehaviour
{
    [Serializable]
    public struct WaveLayer
    {
        [Tooltip("Направление распространения волн по поверхности воды.")]
        [FormerlySerializedAs("direction")] public Vector2 направлениеВолн;
        [Min(0.1f), Tooltip("Расстояние между соседними гребнями волн, в метрах.")]
        [FormerlySerializedAs("wavelength")] public float длинаВолны;
        [Min(0f), Tooltip("Амплитуда этого слоя волн, в метрах.")]
        [FormerlySerializedAs("amplitude")] public float высотаВолны;
        [Min(0f), Tooltip("Скорость перемещения этого слоя волн.")]
        [FormerlySerializedAs("speed")] public float скоростьДвижения;
        [Tooltip("Сдвигает рисунок волн относительно остальных слоёв.")]
        [FormerlySerializedAs("phaseOffset")] public float сдвигФазы;
    }

    [Header("Настройки берега")]
    [Tooltip("Terrain острова, по которому определяется линия берега.")]
    [SerializeField] [FormerlySerializedAs("islandTerrain")] private Terrain рельефОстрова;
    [SerializeField, Range(64, 256), Tooltip("Количество вершин сетки воды по каждой стороне. Выше значение — более точный край, но больше нагрузка.")]
    [FormerlySerializedAs("gridResolution")] private int детализацияСетки = 160;
    [SerializeField, Min(0f), Tooltip("На каком расстоянии от края воды волны плавно набирают полную высоту. Метры.")]
    [FormerlySerializedAs("shoreFadeDistance")] private float дальностьЗатуханияВолн = 14f;
    [SerializeField, Min(0f), Tooltip("Насколько ниже уровня воды должна быть суша, чтобы считаться берегом. Метры.")]
    [FormerlySerializedAs("shorelineClipOffset")] private float порогОбрезкиПоВысоте = 0.04f;
    [Tooltip("Положительное значение отодвигает воду от берега. Отрицательное заводит воду под край суши. Метры; диапазон от -10 до 10. Изменение во время Play перестраивает край воды.")]
    [SerializeField, Range(-10f, 10f)] [FormerlySerializedAs("shorelineWaterGap")] private float смещениеВодыОтБерега = 1.5f;
    [Header("Шторм во время дождя")]
    [SerializeField, Min(1f), Tooltip("Во сколько раз увеличивается высота базового спектра во время дождя. 1.8 = на 80% выше.")]
    private float множительВысотыШторма = 1.8f;
    [SerializeField, Min(1f), Tooltip("Во сколько раз ускоряется движение волн базового спектра во время дождя.")]
    private float множительСкоростиШторма = 1.5f;
    [SerializeField, Min(0.1f), Tooltip("Время плавного усиления волн при начале дождя и возврата к базовым значениям после его окончания.")]
    private float времяПереходаШторма = 5f;

    private float интенсивностьШторма;
    private float целеваяИнтенсивностьШторма;
    private float скоростьСглаживанияШторма;

    [Header("Настройки волн")]
    [SerializeField, Min(0f), Tooltip("Общий множитель высоты всех слоёв волн. 1 — стандартная высота.")]
    [FormerlySerializedAs("waveHeightMultiplier")] private float общаяВысотаВолн = 1f;
    [Tooltip("Несколько наложенных друг на друга волн с разной длиной, высотой и скоростью.")]
    [SerializeField] [FormerlySerializedAs("waveLayers")] private WaveLayer[] слоиВолн =
    {
        new WaveLayer { направлениеВолн = new Vector2(0.82f, 0.57f), длинаВолны = 34f, высотаВолны = 0.20f, скоростьДвижения = 0.72f, сдвигФазы = 0f },
        new WaveLayer { направлениеВолн = new Vector2(-0.38f, 0.92f), длинаВолны = 19f, высотаВолны = 0.09f, скоростьДвижения = 1.08f, сдвигФазы = 1.7f },
        new WaveLayer { направлениеВолн = new Vector2(0.96f, -0.27f), длинаВолны = 8f, высотаВолны = 0.025f, скоростьДвижения = 1.75f, сдвигФазы = 3.1f }
    };

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh waveMesh;
    private Vector3[] vertices;
    private Vector3[] normals;
    // Physics snapshots let the rendered water surface interpolate in sync
    // with RigidbodyInterpolation between fixed physics steps.
    private Vector3[] previousVertices;
    private Vector3[] previousNormals;
    private Vector3[] renderVertices;
    private Vector3[] renderNormals;
    private Vector2[] uvs;
    private Vector2[] worldXZ;
    private bool[] landMask;
    private float[] distanceToLand; // Signed: positive in water, negative inside land.
    private float[] shoreFactors;
    private float[][] basePhases;
    private float[] waveNumbers;
    private Vector2[] waveDirections;
    private float baseLocalY;
    private float waterLevel;
    private float localHeightScale;
    private float localXScale;
    private float localZScale;
    private float времяВолн;
    private float builtGap = float.NaN;
    private float builtFade = float.NaN;
    private float builtClip = float.NaN;
    private int builtResolution = -1;
    private bool initialized;

    // Публичные параметры береговой линии для расчёта безопасной точки остановки.
    public float УровеньВоды => waterLevel;
    public float ПорогОбрезкиПоВысоте => порогОбрезкиПоВысоте;
    public float СмещениеВодыОтБерега => смещениеВодыОтБерега;

    /// <summary>
    /// Проверяет высоту исходного Terrain в мировой точке XZ.
    /// В отличие от маски водной сетки, не зависит от её детализации.
    /// </summary>
    public bool IsDryLandAtWorldPosition(Vector3 worldPosition)
    {
        if (!initialized || рельефОстрова == null || рельефОстрова.terrainData == null)
            return false;

        TerrainData terrainData = рельефОстрова.terrainData;
        Vector3 terrainPosition = рельефОстрова.transform.position;
        Vector3 terrainScale = рельефОстрова.transform.lossyScale;
        Vector3 terrainSize = terrainData.size;

        return IsDryLand(
            worldPosition.x,
            worldPosition.z,
            terrainPosition,
            terrainScale,
            terrainSize,
            terrainData);
    }

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("[ScriptedShorelineWaves] Не найден исходный MeshFilter.", this);
            enabled = false;
            return;
        }

        if (рельефОстрова == null)
        {
            GameObject island = GameObject.Find("ОстровГлавный");
            if (island != null && island.CompareTag("Пол"))
                рельефОстрова = island.GetComponent<Terrain>();
        }

        if (рельефОстрова == null || рельефОстрова.terrainData == null)
        {
            Debug.LogError("[ScriptedShorelineWaves] Не найден Terrain объекта «ОстровГлавный».", this);
            enabled = false;
            return;
        }

        originalMesh = meshFilter.sharedMesh;
        baseLocalY = originalMesh.bounds.max.y;
        waterLevel = transform.TransformPoint(new Vector3(0f, baseLocalY, 0f)).y;
        Vector3 scale = transform.lossyScale;
        localHeightScale = Mathf.Abs(scale.y) > 0.0001f ? scale.y : 1f;
        localXScale = scale.x;
        localZScale = scale.z;

        детализацияСетки = Mathf.Clamp(детализацияСетки, 64, 256);
        PrepareWaveData();
        RebuildWaterSurface();
        initialized = true;
    }

    private void PrepareWaveData()
    {
        if (слоиВолн == null || слоиВолн.Length == 0)
            слоиВолн = new[] { new WaveLayer { направлениеВолн = Vector2.right, длинаВолны = 24f, высотаВолны = 0.15f, скоростьДвижения = 0.8f } };

        int count = слоиВолн.Length;
        waveNumbers = new float[count];
        waveDirections = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            Vector2 направлениеВолн = слоиВолн[i].направлениеВолн;
            if (направлениеВолн.sqrMagnitude < 0.0001f) направлениеВолн = Vector2.right;
            waveDirections[i] = направлениеВолн.normalized;
            waveNumbers[i] = 2f * Mathf.PI / Mathf.Max(0.1f, слоиВолн[i].длинаВолны);
        }
    }

    private void RebuildWaterSurface()
    {
        int resolution = Mathf.Clamp(детализацияСетки, 64, 256);
        int vertexCount = resolution * resolution;

        vertices = new Vector3[vertexCount];
        normals = new Vector3[vertexCount];
        previousVertices = new Vector3[vertexCount];
        previousNormals = new Vector3[vertexCount];
        renderVertices = new Vector3[vertexCount];
        renderNormals = new Vector3[vertexCount];
        uvs = new Vector2[vertexCount];
        worldXZ = new Vector2[vertexCount];
        landMask = new bool[vertexCount];
        distanceToLand = new float[vertexCount];
        shoreFactors = new float[vertexCount];

        TerrainData terrainData = рельефОстрова.terrainData;
        Vector3 terrainPosition = рельефОстрова.transform.position;
        Vector3 terrainScale = рельефОстрова.transform.lossyScale;
        Vector3 terrainSize = terrainData.size;

        for (int z = 0; z < resolution; z++)
        {
            float v = (float)z / (resolution - 1);
            float localZ = Mathf.Lerp(-0.5f, 0.5f, v);
            for (int x = 0; x < resolution; x++)
            {
                float u = (float)x / (resolution - 1);
                float localX = Mathf.Lerp(-0.5f, 0.5f, u);
                int index = z * resolution + x;
                Vector3 world = transform.TransformPoint(new Vector3(localX, baseLocalY, localZ));
                worldXZ[index] = new Vector2(world.x, world.z);
                vertices[index] = new Vector3(localX, baseLocalY, localZ);
                normals[index] = Vector3.up;
                uvs[index] = new Vector2(u, v);
                landMask[index] = IsDryLand(world.x, world.z, terrainPosition, terrainScale, terrainSize, terrainData);
            }
        }

        // A rebuilt surface starts with identical previous/current states.
        Array.Copy(vertices, previousVertices, vertexCount);
        Array.Copy(normals, previousNormals, vertexCount);
        Array.Copy(vertices, renderVertices, vertexCount);
        Array.Copy(normals, renderNormals, vertexCount);

        BuildDistanceField(resolution);
        for (int i = 0; i < vertexCount; i++)
        {
            // The fade follows the adjusted shoreline, including a negative overlap into land.
            float distanceFromWaterEdge = distanceToLand[i] - смещениеВодыОтБерега;
            shoreFactors[i] = дальностьЗатуханияВолн <= 0.001f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceFromWaterEdge / дальностьЗатуханияВолн));
        }

        // Cache each vertex's wave phase. Per-frame work then avoids world-space dot products.
        basePhases = new float[слоиВолн.Length][];
        for (int w = 0; w < слоиВолн.Length; w++)
        {
            basePhases[w] = new float[vertexCount];
            for (int i = 0; i < vertexCount; i++)
                basePhases[w][i] = waveNumbers[w] * Vector2.Dot(worldXZ[i], waveDirections[w]) + слоиВолн[w].сдвигФазы;
        }

        List<int> triangles = new List<int>((resolution - 1) * (resolution - 1) * 6);
        for (int z = 0; z < resolution - 1; z++)
        {
            for (int x = 0; x < resolution - 1; x++)
            {
                int a = z * resolution + x;
                int b = a + 1;
                int c = a + resolution;
                int d = c + 1;
                // Signed distance allows positive gaps (water pulled away) and negative gaps
                // (water overlaps the land edge by the requested number of metres).
                if (distanceToLand[a] < смещениеВодыОтБерега || distanceToLand[b] < смещениеВодыОтБерега ||
                    distanceToLand[c] < смещениеВодыОтБерега || distanceToLand[d] < смещениеВодыОтБерега)
                    continue;

                float centerSignedDistance = (distanceToLand[a] + distanceToLand[b] +
                    distanceToLand[c] + distanceToLand[d]) * 0.25f;
                if (centerSignedDistance < смещениеВодыОтБерега) continue;

                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        }

        Mesh oldMesh = waveMesh;
        waveMesh = new Mesh { name = "Optimized Scripted Shoreline Waves", indexFormat = IndexFormat.UInt32 };
        waveMesh.MarkDynamic();
        waveMesh.vertices = vertices;
        waveMesh.uv = uvs;
        waveMesh.normals = normals;
        waveMesh.SetTriangles(triangles, 0, true);
        float maxWaveHeight = 0f;
        for (int i = 0; i < слоиВолн.Length; i++) maxWaveHeight += Mathf.Max(0f, слоиВолн[i].высотаВолны);
        maxWaveHeight *= Mathf.Max(1f, множительВысотыШторма);
        waveMesh.bounds = new Bounds(new Vector3(0f, baseLocalY, 0f),
            new Vector3(1.02f, maxWaveHeight * 2f / Mathf.Abs(localHeightScale) + 0.2f, 1.02f));
        meshFilter.sharedMesh = waveMesh;

        if (oldMesh != null)
        {
            if (Application.isPlaying) Destroy(oldMesh);
            else DestroyImmediate(oldMesh);
        }

        builtGap = смещениеВодыОтБерега;
        builtFade = дальностьЗатуханияВолн;
        builtClip = порогОбрезкиПоВысоте;
        builtResolution = детализацияСетки;
    }

    private bool IsDryLand(float worldX, float worldZ, Vector3 terrainPosition,
        Vector3 terrainScale, Vector3 terrainSize, TerrainData terrainData)
    {
        float width = terrainSize.x * terrainScale.x;
        float length = terrainSize.z * terrainScale.z;
        if (Mathf.Abs(width) < 0.0001f || Mathf.Abs(length) < 0.0001f) return false;
        float u = (worldX - terrainPosition.x) / width;
        float v = (worldZ - terrainPosition.z) / length;
        if (u < 0f || u > 1f || v < 0f || v > 1f) return false;
        float height = terrainPosition.y + terrainData.GetInterpolatedHeight(u, v) * terrainScale.y;
        return height >= waterLevel - порогОбрезкиПоВысоте;
    }

    private void BuildDistanceField(int resolution)
    {
        float stepX = Vector2.Distance(worldXZ[0], worldXZ[1]);
        float stepZ = Vector2.Distance(worldXZ[0], worldXZ[resolution]);
        float diagonal = Mathf.Sqrt(stepX * stepX + stepZ * stepZ);

        // Build distances from both sides of the shoreline, then combine them into
        // one signed field: positive in water, negative on land.
        float[] distanceToWater = new float[distanceToLand.Length];
        for (int i = 0; i < distanceToLand.Length; i++)
        {
            distanceToLand[i] = landMask[i] ? 0f : float.PositiveInfinity;
            distanceToWater[i] = landMask[i] ? float.PositiveInfinity : 0f;
        }

        PropagateDistance(distanceToLand, resolution, stepX, stepZ, diagonal);
        PropagateDistance(distanceToWater, resolution, stepX, stepZ, diagonal);

        for (int i = 0; i < distanceToLand.Length; i++)
        {
            if (landMask[i])
                distanceToLand[i] = -distanceToWater[i];
        }
    }

    private static void PropagateDistance(float[] distances, int resolution,
        float stepX, float stepZ, float diagonal)
    {
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            int i = z * resolution + x;
            float best = distances[i];
            if (x > 0) best = Mathf.Min(best, distances[i - 1] + stepX);
            if (z > 0) best = Mathf.Min(best, distances[i - resolution] + stepZ);
            if (x > 0 && z > 0) best = Mathf.Min(best, distances[i - resolution - 1] + diagonal);
            if (x < resolution - 1 && z > 0) best = Mathf.Min(best, distances[i - resolution + 1] + diagonal);
            distances[i] = best;
        }

        for (int z = resolution - 1; z >= 0; z--)
        for (int x = resolution - 1; x >= 0; x--)
        {
            int i = z * resolution + x;
            float best = distances[i];
            if (x < resolution - 1) best = Mathf.Min(best, distances[i + 1] + stepX);
            if (z < resolution - 1) best = Mathf.Min(best, distances[i + resolution] + stepZ);
            if (x < resolution - 1 && z < resolution - 1) best = Mathf.Min(best, distances[i + resolution + 1] + diagonal);
            if (x > 0 && z < resolution - 1) best = Mathf.Min(best, distances[i + resolution - 1] + diagonal);
            distances[i] = best;
        }
    }

    /// <summary>
    /// Вычисляет высоту волн непосредственно в мировой точке XZ.
    /// Использует тот же спектр, фазу и затухание у берега, что и визуальная сетка,
    /// но не зависит от частоты обновления Mesh (30 Гц по умолчанию).
    /// </summary>
    /// <summary>
    /// Возвращает ближайшую к мировой точке XZ ячейку суши на той же маске,
    /// по которой ScriptedShorelineWaves обрезает воду. Это надёжнее
    /// TerrainCollider.ClosestPoint: он может вернуть точку прямо под поплавком
    /// на подводной части TerrainCollider.
    /// </summary>
    public bool TryGetNearestShorePoint(Vector3 worldPosition, out Vector3 shorePoint)
    {
        shorePoint = Vector3.zero;
        if (!initialized || landMask == null || worldXZ == null)
            return false;

        float bestDistance = float.MaxValue;
        int bestIndex = -1;
        for (int i = 0; i < landMask.Length; i++)
        {
            if (!landMask[i])
                continue;

            float dx = worldXZ[i].x - worldPosition.x;
            float dz = worldXZ[i].y - worldPosition.z;
            float distance = dx * dx + dz * dz;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        if (bestIndex < 0)
            return false;

        shorePoint = new Vector3(worldXZ[bestIndex].x, waterLevel, worldXZ[bestIndex].y);
        return true;
    }

    public bool TryGetSurfaceHeight(Vector3 worldPosition, out float surfaceHeight)
    {
        surfaceHeight = 0f;
        if (!initialized || distanceToLand == null || shoreFactors == null ||
            waveNumbers == null || waveDirections == null)
            return false;

        int resolution = Mathf.Clamp(детализацияСетки, 64, 256);
        Vector3 local = transform.InverseTransformPoint(worldPosition);
        float u = local.x + 0.5f;
        float v = local.z + 0.5f;
        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return false;

        float gridX = u * (resolution - 1);
        float gridZ = v * (resolution - 1);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(gridX), 0, resolution - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(gridZ), 0, resolution - 1);
        int x1 = Mathf.Min(x0 + 1, resolution - 1);
        int z1 = Mathf.Min(z0 + 1, resolution - 1);

        int i00 = z0 * resolution + x0;
        int i10 = z0 * resolution + x1;
        int i01 = z1 * resolution + x0;
        int i11 = z1 * resolution + x1;
        float tx = gridX - x0;
        float tz = gridZ - z0;

        // Проверяем положение самой точки относительно берега,
        // а не требуем, чтобы все четыре соседние вершины были в воде.
        float distance0 = Mathf.Lerp(distanceToLand[i00], distanceToLand[i10], tx);
        float distance1 = Mathf.Lerp(distanceToLand[i01], distanceToLand[i11], tx);
        float distance = Mathf.Lerp(distance0, distance1, tz);
        if (distance < смещениеВодыОтБерега)
            return false;

        float shore0 = Mathf.Lerp(shoreFactors[i00], shoreFactors[i10], tx);
        float shore1 = Mathf.Lerp(shoreFactors[i01], shoreFactors[i11], tx);
        float shore = Mathf.Lerp(shore0, shore1, tz);

        float stormHeight = Mathf.Lerp(1f, Mathf.Max(1f, множительВысотыШторма), интенсивностьШторма);
        float waveHeight = 0f;
        Vector2 worldXZPoint = new Vector2(worldPosition.x, worldPosition.z);
        for (int w = 0; w < слоиВолн.Length; w++)
        {
            WaveLayer layer = слоиВолн[w];
            float phase = waveNumbers[w] * Vector2.Dot(worldXZPoint, waveDirections[w]) +
                          layer.сдвигФазы - layer.скоростьДвижения * времяВолн;
            waveHeight += layer.высотаВолны * stormHeight * Mathf.Sin(phase);
        }

        float localY = baseLocalY + waveHeight * shore * общаяВысотаВолн / localHeightScale;
        surfaceHeight = transform.TransformPoint(new Vector3(local.x, localY, local.z)).y;
        return true;
    }

    /// <summary>Включает или выключает штормовой режим, не изменяя базовый спектр волн.</summary>
    public void УстановитьШторм(bool активен)
    {
        целеваяИнтенсивностьШторма = активен ? 1f : 0f;
    }

    private void FixedUpdate()

    {
        if (!initialized || waveMesh == null) return;

        интенсивностьШторма = Mathf.SmoothDamp(
            интенсивностьШторма,
            целеваяИнтенсивностьШторма,
            ref скоростьСглаживанияШторма,
            Mathf.Max(0.1f, времяПереходаШторма),
            Mathf.Infinity,
            Time.fixedDeltaTime);

        float множительСкорости = Mathf.Lerp(1f, Mathf.Max(1f, множительСкоростиШторма), интенсивностьШторма);
        float множительВысоты = Mathf.Lerp(1f, Mathf.Max(1f, множительВысотыШторма), интенсивностьШторма);
        времяВолн += Time.fixedDeltaTime * множительСкорости;

        // Проверяем настройки берега в каждом физическом цикле.
        if (!Mathf.Approximately(builtGap, смещениеВодыОтБерега) ||
            !Mathf.Approximately(builtFade, дальностьЗатуханияВолн) ||
            !Mathf.Approximately(builtClip, порогОбрезкиПоВысоте) ||
            builtResolution != детализацияСетки)
        {
            RebuildWaterSurface();
            return;
        }


        int count = vertices.Length;
        Array.Copy(vertices, previousVertices, count);
        Array.Copy(normals, previousNormals, count);

        for (int i = 0; i < count; i++)
        {
            if (distanceToLand[i] < смещениеВодыОтБерега) continue;
            float height = 0f;
            float slopeX = 0f;
            float slopeZ = 0f;

            for (int w = 0; w < слоиВолн.Length; w++)
            {
                WaveLayer layer = слоиВолн[w];
                float phase = basePhases[w][i] - layer.скоростьДвижения * времяВолн;
                float sine = Mathf.Sin(phase);
                float cosine = Mathf.Cos(phase);
                float высотаВолны = layer.высотаВолны * множительВысоты;
                height += высотаВолны * sine;
                float slope = высотаВолны * waveNumbers[w] * cosine;
                slopeX += slope * waveDirections[w].x;
                slopeZ += slope * waveDirections[w].y;
            }

            float shore = shoreFactors[i] * общаяВысотаВолн;
            Vector3 vertex = vertices[i];
            vertex.y = baseLocalY + height * shore / localHeightScale;
            vertices[i] = vertex;
            normals[i] = new Vector3(
                -slopeX * shore * localXScale / localHeightScale,
                1f,
                -slopeZ * shore * localZScale / localHeightScale).normalized;
        }

    }


    private void LateUpdate()
    {
        if (!initialized || waveMesh == null ||
            previousVertices == null || vertices == null ||
            previousNormals == null || normals == null)
            return;

        float alpha = Time.fixedDeltaTime > 0.000001f
            ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime)
            : 1f;

        int count = vertices.Length;
        for (int i = 0; i < count; i++)
        {
            renderVertices[i] = Vector3.LerpUnclamped(
                previousVertices[i], vertices[i], alpha);

            Vector3 normal = Vector3.LerpUnclamped(
                previousNormals[i], normals[i], alpha);
            renderNormals[i] = normal.sqrMagnitude > 0.000001f
                ? normal.normalized
                : Vector3.up;
        }

        waveMesh.vertices = renderVertices;
        waveMesh.normals = renderNormals;
    }

    private void OnDestroy()
    {
        if (meshFilter != null && waveMesh != null && meshFilter.sharedMesh == waveMesh)
            meshFilter.sharedMesh = originalMesh;
        if (waveMesh != null)
        {
            if (Application.isPlaying) Destroy(waveMesh);
            else DestroyImmediate(waveMesh);
        }
    }
}
