using UnityEngine;

/// <summary>
/// Последняя страховка для физических предметов: обнаруживает объект,
/// который целиком провалился ниже поверхности Terrain, и возвращает его наверх.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class ЗащитаОтПровалаВTerrain : MonoBehaviour
{
    [Header("Защита от проваливания под остров")]
    [SerializeField, Min(0f)] private float допускПровала = 0.08f;
    [SerializeField, Min(0f)] private float зазорНадПоверхностью = 0.04f;
    [SerializeField, Range(3, 9)] private int точекПроверки = 5;
    [SerializeField, Range(0.5f, 1f)] private float доляТочекНижеПоверхности = 0.6f;

    private Rigidbody rb;
    private TerrainCollider terrainCollider;
    private TerrainData terrainData;
    private Collider[] colliders;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        НайтиTerrain();
    }

    private void FixedUpdate()
    {
        ПроверитьИИсправитьСейчас();
    }

    public void ПроверитьИИсправитьСейчас()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (rb == null || rb.isKinematic)
            return;

        if (terrainCollider == null || terrainData == null || !terrainCollider.enabled)
            НайтиTerrain();

        if (terrainCollider == null || terrainData == null || !terrainCollider.enabled)
            return;

        if (colliders == null || colliders.Length == 0)
            colliders = GetComponentsInChildren<Collider>();

        float максимальныйПодъём = 0f;
        int samples = Mathf.Clamp(точекПроверки, 3, 9);

        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || !itemCollider.enabled || itemCollider.isTrigger ||
                itemCollider.attachedRigidbody != rb)
                continue;

            Bounds bounds = itemCollider.bounds;
            int validPoints = 0;
            int buriedPoints = 0;
            float highestSampledTerrain = float.NegativeInfinity;

            for (int z = 0; z < samples; z++)
            {
                float worldZ = Mathf.Lerp(bounds.min.z, bounds.max.z, z / (float)(samples - 1));

                for (int x = 0; x < samples; x++)
                {
                    float worldX = Mathf.Lerp(bounds.min.x, bounds.max.x, x / (float)(samples - 1));
                    if (!ПолучитьВысотуTerrain(worldX, worldZ, out float terrainY))
                        continue;

                    validPoints++;
                    highestSampledTerrain = Mathf.Max(highestSampledTerrain, terrainY);

                    // Срабатываем только когда верхняя грань коллайдера уже ниже земли.
                    // Это не поднимает нормально стоящий на склоне предмет.
                    if (bounds.max.y < terrainY - допускПровала)
                        buriedPoints++;
                }
            }

            if (validPoints == 0 || highestSampledTerrain == float.NegativeInfinity)
                continue;

            float buriedRatio = buriedPoints / (float)validPoints;
            if (buriedRatio < доляТочекНижеПоверхности)
                continue;

            float lift = highestSampledTerrain + зазорНадПоверхностью - bounds.min.y;
            максимальныйПодъём = Mathf.Max(максимальныйПодъём, lift);
        }

        if (максимальныйПодъём <= 0f)
            return;

        rb.position += Vector3.up * максимальныйПодъём;

        Vector3 velocity = rb.velocity;
        if (velocity.y < 0f)
            velocity.y = 0f;
        rb.velocity = velocity;
        rb.WakeUp();
        Physics.SyncTransforms();
    }

    private bool ПолучитьВысотуTerrain(float worldX, float worldZ, out float worldY)
    {
        worldY = 0f;
        if (terrainCollider == null || terrainData == null)
            return false;

        Transform terrainTransform = terrainCollider.transform;
        Vector3 local = terrainTransform.InverseTransformPoint(
            new Vector3(worldX, terrainTransform.position.y, worldZ));

        Vector3 size = terrainData.size;
        if (size.x <= 0f || size.z <= 0f)
            return false;

        float u = local.x / size.x;
        float v = local.z / size.z;

        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return false;

        float localHeight = terrainData.GetInterpolatedHeight(u, v);
        worldY = terrainTransform.TransformPoint(new Vector3(local.x, localHeight, local.z)).y;
        return true;
    }

    private void НайтиTerrain()
    {
        terrainCollider = null;
        terrainData = null;

        TerrainCollider[] terrains = FindObjectsOfType<TerrainCollider>();
        foreach (TerrainCollider candidate in terrains)
        {
            if (candidate == null || !candidate.enabled || candidate.terrainData == null)
                continue;

            if (candidate.CompareTag("Пол"))
            {
                terrainCollider = candidate;
                break;
            }
        }

        if (terrainCollider == null)
        {
            GameObject island = GameObject.Find("ОстровГлавный");
            if (island != null)
                terrainCollider = island.GetComponent<TerrainCollider>();
        }

        if (terrainCollider == null && terrains.Length > 0)
        {
            foreach (TerrainCollider candidate in terrains)
            {
                if (candidate != null && candidate.enabled && candidate.terrainData != null)
                {
                    terrainCollider = candidate;
                    break;
                }
            }
        }

        if (terrainCollider != null)
            terrainData = terrainCollider.terrainData;
    }
}