using UnityEngine;

/// <summary>
/// Защищает отпущенные физические предметы от прохождения сквозь Terrain.
/// Сначала использует точную проверку пересечения коллайдеров, затем —
/// запасную проверку по высоте Terrain для уже глубоко провалившихся объектов.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class ЗащитаОтПровалаВTerrain : MonoBehaviour
{
    [Header("Защита от проваливания под остров")]
    [SerializeField, Min(0f), Tooltip("Зазор после исправления фактического пересечения с Terrain.")]
    private float зазорНадПоверхностью = 0.03f;
    [SerializeField, Min(0f), Tooltip("Запасной порог для восстановления уже глубоко провалившегося предмета.")]
    private float допускПровала = 0.08f;
    [SerializeField, Range(3, 9), Tooltip("Точность запасной проверки высоты Terrain. Основная проверка использует реальные коллайдеры.")]
    private int точекПроверки = 7;
    [SerializeField, Range(0.5f, 1f)]
    private float доляТочекНижеПоверхности = 0.6f;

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

        // Главная проверка: реальное пересечение физических коллайдеров.
        // В отличие от проверки bounds, она срабатывает и при частичном
        // проникновении в склон, пока верхняя часть сундука ещё над землёй.
        float penetrationLift = НайтиПодъёмПоПересечениюКоллайдеров();
        if (penetrationLift > 0f)
        {
            ИсправитьПоложение(penetrationLift);
            return;
        }

        // Резервный способ — если предмет уже оказался глубоко под Terrain
        // и точная проверка не смогла восстановить контакт.
        float buriedLift = НайтиПодъёмДляГлубокоПровалившегосяПредмета();
        if (buriedLift > 0f)
            ИсправитьПоложение(buriedLift);
    }

    private float НайтиПодъёмПоПересечениюКоллайдеров()
    {
        float requiredLift = 0f;

        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || !itemCollider.enabled || itemCollider.isTrigger ||
                itemCollider.attachedRigidbody != rb)
                continue;

            // ComputePenetration требует, чтобы первый коллайдер был Box,
            // Sphere, Capsule или convex Mesh. Вторым может быть TerrainCollider.
            if (!(itemCollider is BoxCollider || itemCollider is SphereCollider ||
                  itemCollider is CapsuleCollider ||
                  (itemCollider is MeshCollider mesh && mesh.convex)))
                continue;

            if (!Physics.ComputePenetration(
                    itemCollider,
                    itemCollider.transform.position,
                    itemCollider.transform.rotation,
                    terrainCollider,
                    terrainCollider.transform.position,
                    terrainCollider.transform.rotation,
                    out Vector3 direction,
                    out float distance))
                continue;

            if (distance <= 0f)
                continue;

            float upwardComponent = Vector3.Dot(direction.normalized, Vector3.up);

            // Для поверхности Terrain направление разделения должно иметь
            // вертикальную составляющую вверх. При почти горизонтальном
            // результате используем консервативный вертикальный подъём.
            float lift = upwardComponent > 0.15f
                ? distance / upwardComponent
                : distance;

            requiredLift = Mathf.Max(requiredLift, lift + зазорНадПоверхностью);
        }

        return requiredLift;
    }

    private float НайтиПодъёмДляГлубокоПровалившегосяПредмета()
    {
        float requiredLift = 0f;
        int samples = Mathf.Clamp(точекПроверки, 3, 9);

        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || !itemCollider.enabled || itemCollider.isTrigger ||
                itemCollider.attachedRigidbody != rb)
                continue;

            Bounds bounds = itemCollider.bounds;
            int validPoints = 0;
            int buriedPoints = 0;
            float highestTerrain = float.NegativeInfinity;

            for (int z = 0; z < samples; z++)
            {
                float worldZ = Mathf.Lerp(bounds.min.z, bounds.max.z, z / (float)(samples - 1));
                for (int x = 0; x < samples; x++)
                {
                    float worldX = Mathf.Lerp(bounds.min.x, bounds.max.x, x / (float)(samples - 1));
                    if (!ПолучитьВысотуTerrain(worldX, worldZ, out float terrainY))
                        continue;

                    validPoints++;
                    highestTerrain = Mathf.Max(highestTerrain, terrainY);

                    if (bounds.max.y < terrainY - допускПровала)
                        buriedPoints++;
                }
            }

            if (validPoints == 0 || float.IsNegativeInfinity(highestTerrain))
                continue;

            if (buriedPoints / (float)validPoints < доляТочекНижеПоверхности)
                continue;

            float lift = highestTerrain + зазорНадПоверхностью - bounds.min.y;
            requiredLift = Mathf.Max(requiredLift, lift);
        }

        return requiredLift;
    }

    private void ИсправитьПоложение(float lift)
    {
        if (lift <= 0f)
            return;

        rb.position += Vector3.up * lift;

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

        if (terrainCollider == null)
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