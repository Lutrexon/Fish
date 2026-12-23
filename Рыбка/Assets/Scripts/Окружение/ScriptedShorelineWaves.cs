using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Generates geometric ocean waves on the existing water mesh.
/// Wave amplitude fades near the island shoreline and water triangles are
/// omitted wherever the tagged island terrain rises above the waterline.
/// No shader or material changes are required.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class ScriptedShorelineWaves : MonoBehaviour
{
    [Serializable]
    public struct WaveLayer
    {
        public Vector2 direction;
        [Min(0.1f)] public float wavelength;
        [Min(0f)] public float amplitude;
        [Min(0f)] public float speed;
        public float phaseOffset;
    }

    [Header("Остров и берег")]
    [SerializeField] private Terrain islandTerrain;
    [SerializeField, Range(64, 512)] private int gridResolution = 320;
    [SerializeField, Min(0.1f)] private float shoreFadeDistance = 22f;
    [SerializeField, Min(0f)] private float shorelineClipOffset = 0.04f;
    [Tooltip("Дополнительное расстояние от контура суши до края воды в метрах. 0 — вода подходит максимально близко к рассчитанной линии берега.")]
    [SerializeField, Min(0f)] private float shorelineWaterGap = 0f;

    [Header("Сила волн")]
    [SerializeField, Min(0f)] private float waveHeightMultiplier = 1f;
    [SerializeField] private WaveLayer[] waveLayers =
    {
        new WaveLayer { direction = new Vector2(0.82f, 0.57f), wavelength = 34f, amplitude = 0.22f, speed = 0.72f, phaseOffset = 0f },
        new WaveLayer { direction = new Vector2(-0.38f, 0.92f), wavelength = 19f, amplitude = 0.11f, speed = 1.08f, phaseOffset = 1.7f },
        new WaveLayer { direction = new Vector2(0.96f, -0.27f), wavelength = 8f, amplitude = 0.035f, speed = 1.75f, phaseOffset = 3.1f }
    };

    private MeshFilter meshFilter;
    private Mesh originalMesh;
    private Mesh waveMesh;

    private Vector3[] vertices;
    private Vector3[] normals;
    private Vector2[] uvs;
    private Vector2[] worldXZ;
    private bool[] landMask;
    private float[] distanceToLand;
    private Vector2[] normalizedDirections;

    private float[] waveNumbers;
    private float baseLocalY;
    private float waterLevel;
    private float localHeightScale;
    private float localXScale;
    private float localZScale;
    private bool initialized;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("[ScriptedShorelineWaves] На объекте воды не найден MeshFilter с исходной сеткой.", this);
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
            Debug.LogError("[ScriptedShorelineWaves] Не найден Terrain объекта «ОстровГлавный» с тегом «Пол». Волны не запущены.", this);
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

        gridResolution = Mathf.Clamp(gridResolution, 64, 512);
        PrepareWaveData();
        BuildWaterSurface();
        initialized = true;

        Debug.Log("[ScriptedShorelineWaves] Волны включены. Сетка: " + gridResolution + "x" + gridResolution +
                  ", береговая зона затухания: " + shoreFadeDistance.ToString("0.#") + " м.", this);
    }

    private void PrepareWaveData()
    {
        if (waveLayers == null || waveLayers.Length == 0)
        {
            waveLayers = new[]
            {
                new WaveLayer { direction = new Vector2(0.82f, 0.57f), wavelength = 34f, amplitude = 0.22f, speed = 0.72f },
                new WaveLayer { direction = new Vector2(-0.38f, 0.92f), wavelength = 19f, amplitude = 0.11f, speed = 1.08f },
                new WaveLayer { direction = new Vector2(0.96f, -0.27f), wavelength = 8f, amplitude = 0.035f, speed = 1.75f }
            };
        }

        normalizedDirections = new Vector2[waveLayers.Length];
        waveNumbers = new float[waveLayers.Length];

        for (int i = 0; i < waveLayers.Length; i++)
        {
            Vector2 direction = waveLayers[i].direction;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.right;

            normalizedDirections[i] = direction.normalized;
            float wavelength = Mathf.Max(0.1f, waveLayers[i].wavelength);
            waveNumbers[i] = 2f * Mathf.PI / wavelength;
        }
    }

    private void BuildWaterSurface()
    {
        int resolution = gridResolution;
        int vertexCount = resolution * resolution;

        vertices = new Vector3[vertexCount];
        normals = new Vector3[vertexCount];
        uvs = new Vector2[vertexCount];
        worldXZ = new Vector2[vertexCount];
        landMask = new bool[vertexCount];
        distanceToLand = new float[vertexCount];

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

                landMask[index] = IsDryLand(
                    world.x, world.z, terrainPosition, terrainScale, terrainSize, terrainData);
            }
        }

        BuildDistanceField(resolution);

        List<int> triangles = new List<int>((resolution - 1) * (resolution - 1) * 6);
        for (int z = 0; z < resolution - 1; z++)
        {
            for (int x = 0; x < resolution - 1; x++)
            {
                int a = z * resolution + x;
                int b = a + 1;
                int c = a + resolution;
                int d = c + 1;

                // Four corner tests plus a centre test keep triangles from
                // bridging narrow shoreline sections or extending over land.
                if (landMask[a] || landMask[b] || landMask[c] || landMask[d])
                    continue;

                // Optional horizontal inset from the detected dry-land contour.
                if (shorelineWaterGap > 0f &&
                    (distanceToLand[a] < shorelineWaterGap ||
                     distanceToLand[b] < shorelineWaterGap ||
                     distanceToLand[c] < shorelineWaterGap ||
                     distanceToLand[d] < shorelineWaterGap))
                    continue;

                float centerX = (worldXZ[a].x + worldXZ[b].x + worldXZ[c].x + worldXZ[d].x) * 0.25f;
                float centerZ = (worldXZ[a].y + worldXZ[b].y + worldXZ[c].y + worldXZ[d].y) * 0.25f;
                if (IsDryLand(centerX, centerZ, terrainPosition, terrainScale, terrainSize, terrainData))
                    continue;

                if (shorelineWaterGap > 0f)
                {
                    float centerDistance = (distanceToLand[a] + distanceToLand[b] +
                                            distanceToLand[c] + distanceToLand[d]) * 0.25f;
                    if (centerDistance < shorelineWaterGap)
                        continue;
                }

                // Winding matches the top face of the original Unity cube.
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);

                triangles.Add(b);
                triangles.Add(c);
                triangles.Add(d);
            }
        }

        waveMesh = new Mesh
        {
            name = "Scripted Shoreline Wave Surface",
            indexFormat = IndexFormat.UInt32
        };
        waveMesh.MarkDynamic();
        waveMesh.vertices = vertices;
        waveMesh.uv = uvs;
        waveMesh.normals = normals;
        waveMesh.SetTriangles(triangles, 0, true);

        float maxWaveHeight = 0f;
        for (int i = 0; i < waveLayers.Length; i++)
            maxWaveHeight += Mathf.Max(0f, waveLayers[i].amplitude);

        waveMesh.bounds = new Bounds(
            new Vector3(0f, baseLocalY, 0f),
            new Vector3(1.02f, (maxWaveHeight * 2f / Mathf.Abs(localHeightScale)) + 0.2f, 1.02f));

        meshFilter.sharedMesh = waveMesh;
    }

    private bool IsDryLand(
        float worldX,
        float worldZ,
        Vector3 terrainPosition,
        Vector3 terrainScale,
        Vector3 terrainSize,
        TerrainData terrainData)
    {
        float scaledWidth = terrainSize.x * terrainScale.x;
        float scaledLength = terrainSize.z * terrainScale.z;
        if (Mathf.Abs(scaledWidth) < 0.0001f || Mathf.Abs(scaledLength) < 0.0001f)
            return false;

        float u = (worldX - terrainPosition.x) / scaledWidth;
        float v = (worldZ - terrainPosition.z) / scaledLength;

        // Outside the island Terrain footprint is open water.
        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return false;

        float terrainWorldHeight =
            terrainPosition.y + terrainData.GetInterpolatedHeight(u, v) * terrainScale.y;

        // Clip at the shoreline, with a tiny safety margin to prevent
        // wave crests from visually crawling onto the dry terrain.
        return terrainWorldHeight >= waterLevel - shorelineClipOffset;
    }

    private void BuildDistanceField(int resolution)
    {
        const float infinity = 100000000f;
        for (int i = 0; i < distanceToLand.Length; i++)
            distanceToLand[i] = landMask[i] ? 0f : infinity;

        float stepX = Vector2.Distance(worldXZ[0], worldXZ[1]);
        float stepZ = Vector2.Distance(worldXZ[0], worldXZ[resolution]);
        float diagonal = Mathf.Sqrt(stepX * stepX + stepZ * stepZ);

        // Forward chamfer pass.
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * resolution + x;
                float best = distanceToLand[i];

                if (x > 0) best = Mathf.Min(best, distanceToLand[i - 1] + stepX);
                if (z > 0) best = Mathf.Min(best, distanceToLand[i - resolution] + stepZ);
                if (x > 0 && z > 0) best = Mathf.Min(best, distanceToLand[i - resolution - 1] + diagonal);
                if (x < resolution - 1 && z > 0) best = Mathf.Min(best, distanceToLand[i - resolution + 1] + diagonal);

                distanceToLand[i] = best;
            }
        }

        // Backward chamfer pass.
        for (int z = resolution - 1; z >= 0; z--)
        {
            for (int x = resolution - 1; x >= 0; x--)
            {
                int i = z * resolution + x;
                float best = distanceToLand[i];

                if (x < resolution - 1) best = Mathf.Min(best, distanceToLand[i + 1] + stepX);
                if (z < resolution - 1) best = Mathf.Min(best, distanceToLand[i + resolution] + stepZ);
                if (x < resolution - 1 && z < resolution - 1) best = Mathf.Min(best, distanceToLand[i + resolution + 1] + diagonal);
                if (x > 0 && z < resolution - 1) best = Mathf.Min(best, distanceToLand[i + resolution - 1] + diagonal);

                distanceToLand[i] = best;
            }
        }

        if (shoreFadeDistance <= 0.001f)
        {
            for (int i = 0; i < distanceToLand.Length; i++)
                distanceToLand[i] = landMask[i] ? 0f : 1f;
        }
    }

    private void Update()
    {
        if (!initialized || waveMesh == null)
            return;

        float time = Time.time;
        int count = vertices.Length;

        for (int i = 0; i < count; i++)
        {
            Vector3 baseVertex = vertices[i];
            if (landMask[i])
            {
                // Land vertices are not referenced by any triangle.
                baseVertex.y = baseLocalY;
                vertices[i] = baseVertex;
                normals[i] = Vector3.up;
                continue;
            }

            float shoreFactor = shoreFadeDistance <= 0.001f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distanceToLand[i] / shoreFadeDistance));

            float height = 0f;
            float slopeX = 0f;
            float slopeZ = 0f;
            Vector2 position = worldXZ[i];

            for (int wave = 0; wave < waveLayers.Length; wave++)
            {
                WaveLayer layer = waveLayers[wave];
                float waveNumber = waveNumbers[wave];
                Vector2 direction = normalizedDirections[wave];

                float phase = waveNumber * Vector2.Dot(position, direction)
                              - layer.speed * time
                              + layer.phaseOffset;

                float sine = Mathf.Sin(phase);
                float cosine = Mathf.Cos(phase);
                height += layer.amplitude * sine;
                float slope = layer.amplitude * waveNumber * cosine;
                slopeX += slope * direction.x;
                slopeZ += slope * direction.y;
            }

            height *= shoreFactor * waveHeightMultiplier;
            slopeX *= shoreFactor * waveHeightMultiplier;
            slopeZ *= shoreFactor * waveHeightMultiplier;

            baseVertex.y = baseLocalY + height / localHeightScale;
            vertices[i] = baseVertex;

            float normalX = -slopeX * localXScale / localHeightScale;
            float normalZ = -slopeZ * localZScale / localHeightScale;
            normals[i] = new Vector3(normalX, 1f, normalZ).normalized;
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
            if (Application.isPlaying)
                Destroy(waveMesh);
            else
                DestroyImmediate(waveMesh);
        }
    }
}
