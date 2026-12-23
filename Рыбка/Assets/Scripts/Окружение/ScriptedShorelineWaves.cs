using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class ScriptedShorelineWaves : MonoBehaviour
{
    [Serializable]
    public struct WaveLayer
    {
        [InspectorName("Направление волн"), Tooltip("Направление распространения волн по поверхности воды.")]
        public Vector2 direction;
        [InspectorName("Длина волны"), Min(0.1f), Tooltip("Расстояние между соседними гребнями волн, в метрах.")]
        public float wavelength;
        [InspectorName("Высота волны"), Min(0f), Tooltip("Амплитуда этого слоя волн, в метрах.")]
        public float amplitude;
        [InspectorName("Скорость движения"), Min(0f), Tooltip("Скорость перемещения этого слоя волн.")]
        public float speed;
        [InspectorName("Сдвиг фазы"), Tooltip("Сдвигает рисунок волн относительно остальных слоёв.")]
        public float phaseOffset;
    }

    [Header("Настройки берега")]
    [InspectorName("Рельеф острова"), Tooltip("Terrain острова, по которому определяется линия берега.")]
    [SerializeField] private Terrain islandTerrain;
    [InspectorName("Детализация сетки"), SerializeField, Range(64, 256), Tooltip("Количество вершин сетки воды по каждой стороне. Выше значение — более точный край, но больше нагрузка.")]
    private int gridResolution = 160;
    [InspectorName("Дальность затухания волн"), SerializeField, Min(0f), Tooltip("На каком расстоянии от края воды волны плавно набирают полную высоту. Метры.")]
    private float shoreFadeDistance = 14f;
    [InspectorName("Порог обрезки по высоте"), SerializeField, Min(0f), Tooltip("Насколько ниже уровня воды должна быть суша, чтобы считаться берегом. Метры.")]
    private float shorelineClipOffset = 0.04f;
    [InspectorName("Смещение воды относительно берега"), Tooltip("Положительное значение отодвигает воду от берега. Отрицательное заводит воду под край суши. Метры; диапазон от -10 до 10. Изменение во время Play перестраивает край воды.")]
    [SerializeField, Range(-10f, 10f)] private float shorelineWaterGap = 1.5f;
    [InspectorName("Частота обновления волн"), SerializeField, Range(10, 60), Tooltip("Сколько раз в секунду пересчитывается поверхность воды. Выше значение — плавнее движение, но больше нагрузка.")]
    private int updatesPerSecond = 30;

    [Header("Настройки волн")]
    [InspectorName("Общая высота волн"), SerializeField, Min(0f), Tooltip("Общий множитель высоты всех слоёв волн. 1 — стандартная высота.")]
    private float waveHeightMultiplier = 1f;
    [InspectorName("Слои волн"), Tooltip("Несколько наложенных друг на друга волн с разной длиной, высотой и скоростью.")]
    [SerializeField] private WaveLayer[] waveLayers =
    {
        new WaveLayer { direction = new Vector2(0.82f, 0.57f), wavelength = 34f, amplitude = 0.20f, speed = 0.72f, phaseOffset = 0f },
        new WaveLayer { direction = new Vector2(-0.38f, 0.92f), wavelength = 19f, amplitude = 0.09f, speed = 1.08f, phaseOffset = 1.7f },
        new WaveLayer { direction = new Vector2(0.96f, -0.27f), wavelength = 8f, amplitude = 0.025f, speed = 1.75f, phaseOffset = 3.1f }
    };

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh waveMesh;
    private Vector3[] vertices;
    private Vector3[] normals;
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
    private float nextWaveUpdate;
    private float builtGap = float.NaN;
    private float builtFade = float.NaN;
    private float builtClip = float.NaN;
    private int builtResolution = -1;
    private bool initialized;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("[ScriptedShorelineWaves] Не найден исходный MeshFilter.", this);
            enabled = false;
            return;
        }

        if (islandTerrain == null)
        {
            GameObject island = GameObject.Find("ОстровГлавный");
            if (island != null && island.CompareTag("Пол"))
                islandTerrain = island.GetComponent<Terrain>();
        }

        if (islandTerrain == null || islandTerrain.terrainData == null)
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

        gridResolution = Mathf.Clamp(gridResolution, 64, 256);
        PrepareWaveData();
        RebuildWaterSurface();
        initialized = true;
    }

    private void PrepareWaveData()
    {
        if (waveLayers == null || waveLayers.Length == 0)
            waveLayers = new[] { new WaveLayer { direction = Vector2.right, wavelength = 24f, amplitude = 0.15f, speed = 0.8f } };

        int count = waveLayers.Length;
        waveNumbers = new float[count];
        waveDirections = new Vector2[count];

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = waveLayers[i].direction;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
            waveDirections[i] = direction.normalized;
            waveNumbers[i] = 2f * Mathf.PI / Mathf.Max(0.1f, waveLayers[i].wavelength);
        }
    }

    private void RebuildWaterSurface()
    {
        int resolution = Mathf.Clamp(gridResolution, 64, 256);
        int vertexCount = resolution * resolution;

        vertices = new Vector3[vertexCount];
        normals = new Vector3[vertexCount];
        uvs = new Vector2[vertexCount];
        worldXZ = new Vector2[vertexCount];
        landMask = new bool[vertexCount];
        distanceToLand = new float[vertexCount];
        shoreFactors = new float[vertexCount];

        TerrainData terrainData = islandTerrain.terrainData;
        Vector3 terrainPosition = islandTerrain.transform.position;
        Vector3 terrainScale = islandTerrain.transform.lossyScale;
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

        BuildDistanceField(resolution);
        for (int i = 0; i < vertexCount; i++)
        {
            // The fade follows the adjusted shoreline, including a negative overlap into land.
            float distanceFromWaterEdge = distanceToLand[i] - shorelineWaterGap;
            shoreFactors[i] = shoreFadeDistance <= 0.001f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceFromWaterEdge / shoreFadeDistance));
        }

        // Cache each vertex's wave phase. Per-frame work then avoids world-space dot products.
        basePhases = new float[waveLayers.Length][];
        for (int w = 0; w < waveLayers.Length; w++)
        {
            basePhases[w] = new float[vertexCount];
            for (int i = 0; i < vertexCount; i++)
                basePhases[w][i] = waveNumbers[w] * Vector2.Dot(worldXZ[i], waveDirections[w]) + waveLayers[w].phaseOffset;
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
                if (distanceToLand[a] < shorelineWaterGap || distanceToLand[b] < shorelineWaterGap ||
                    distanceToLand[c] < shorelineWaterGap || distanceToLand[d] < shorelineWaterGap)
                    continue;

                float centerSignedDistance = (distanceToLand[a] + distanceToLand[b] +
                    distanceToLand[c] + distanceToLand[d]) * 0.25f;
                if (centerSignedDistance < shorelineWaterGap) continue;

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
        for (int i = 0; i < waveLayers.Length; i++) maxWaveHeight += Mathf.Max(0f, waveLayers[i].amplitude);
        waveMesh.bounds = new Bounds(new Vector3(0f, baseLocalY, 0f),
            new Vector3(1.02f, maxWaveHeight * 2f / Mathf.Abs(localHeightScale) + 0.2f, 1.02f));
        meshFilter.sharedMesh = waveMesh;

        if (oldMesh != null)
        {
            if (Application.isPlaying) Destroy(oldMesh);
            else DestroyImmediate(oldMesh);
        }

        builtGap = shorelineWaterGap;
        builtFade = shoreFadeDistance;
        builtClip = shorelineClipOffset;
        builtResolution = gridResolution;
        nextWaveUpdate = 0f;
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
        return height >= waterLevel - shorelineClipOffset;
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

    private void Update()
    {
        if (!initialized || waveMesh == null) return;

        // Inspector edits during Play rebuild the shoreline once, not every frame.
        if (!Mathf.Approximately(builtGap, shorelineWaterGap) ||
            !Mathf.Approximately(builtFade, shoreFadeDistance) ||
            !Mathf.Approximately(builtClip, shorelineClipOffset) ||
            builtResolution != gridResolution)
        {
            RebuildWaterSurface();
            return;
        }

        float interval = 1f / Mathf.Clamp(updatesPerSecond, 10, 60);
        if (Time.time < nextWaveUpdate) return;
        nextWaveUpdate = Time.time + interval;

        float time = Time.time;
        int count = vertices.Length;
        for (int i = 0; i < count; i++)
        {
            if (distanceToLand[i] < shorelineWaterGap) continue;
            float height = 0f;
            float slopeX = 0f;
            float slopeZ = 0f;

            for (int w = 0; w < waveLayers.Length; w++)
            {
                WaveLayer layer = waveLayers[w];
                float phase = basePhases[w][i] - layer.speed * time;
                float sine = Mathf.Sin(phase);
                float cosine = Mathf.Cos(phase);
                float amplitude = layer.amplitude;
                height += amplitude * sine;
                float slope = amplitude * waveNumbers[w] * cosine;
                slopeX += slope * waveDirections[w].x;
                slopeZ += slope * waveDirections[w].y;
            }

            float shore = shoreFactors[i] * waveHeightMultiplier;
            Vector3 vertex = vertices[i];
            vertex.y = baseLocalY + height * shore / localHeightScale;
            vertices[i] = vertex;
            normals[i] = new Vector3(
                -slopeX * shore * localXScale / localHeightScale,
                1f,
                -slopeZ * shore * localZScale / localHeightScale).normalized;
        }

        waveMesh.vertices = vertices;
        waveMesh.normals = normals;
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
