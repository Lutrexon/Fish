using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FloatTagSettings
{
    public string tag; // тег объекта
    [Tooltip("Глубина погружения в воду")]
    public float глубинаВес = 0.5f;
    [HideInInspector] public HashSet<Rigidbody> objectsInWater = new HashSet<Rigidbody>();
    [HideInInspector] public Dictionary<Rigidbody, HashSet<Collider>> collidersInWater =
        new Dictionary<Rigidbody, HashSet<Collider>>();
    [HideInInspector] public Dictionary<Rigidbody, float> lastSurfaceHeights =
        new Dictionary<Rigidbody, float>();
}

[RequireComponent(typeof(Collider))]
public class WaterGravity : MonoBehaviour
{
    [Header("Настройки тегов")]
    public List<FloatTagSettings> tagSettings;

    [Header("Защита от попадания под остров")]
    [SerializeField, Tooltip("Если включено, предметы, пересекающие объём Terrain острова, исключаются из плавучести.")]
    private bool проверятьПересечениеСОстровом = true;
    [SerializeField, Min(0f), Tooltip("Небольшой допуск на погрешность контакта с поверхностью. Метры.")]
    private float допускПоверхностиОстрова = 0.15f;
    [SerializeField, Range(3, 11), Tooltip("Количество точек проверки по каждой стороне Bounds коллайдера. Большее значение точнее для крупных предметов.")]
    private int плотностьПроверкиКоллайдера = 7;

    [Header("Сила гравитации")]
    public float gravity = 9.81f;

    private Terrain terrainОстрова;
    private ScriptedShorelineWaves системаВолн;

    private void НайтиСистемуВолн()
    {
        if (системаВолн == null)
            системаВолн = FindObjectOfType<ScriptedShorelineWaves>();
    }

    private bool ПопробоватьПолучитьВысотуВоды(Vector3 worldPosition, out float высотаВолны)
    {
        НайтиСистемуВолн();
        высотаВолны = 0f;

        return системаВолн != null &&
               системаВолн.TryGetSurfaceHeight(worldPosition, out высотаВолны);
    }

    private bool ИмеетТегВИерархии(Collider collider, string tag)
    {
        if (collider == null || string.IsNullOrEmpty(tag))
            return false;

        Transform current = collider.transform;
        while (current != null)
        {
            if (current.CompareTag(tag))
                return true;

            current = current.parent;
        }

        return false;
    }

    private bool ПопробоватьПолучитьВысотуДляRigidbody(
        Rigidbody rb, out float surfaceY, out float смещениеЦентраОтRigidbody)
    {
        surfaceY = 0f;
        смещениеЦентраОтRigidbody = 0f;
        if (rb == null || !системаВолнИнициализирована())
            return false;

        Collider[] colliders = rb.GetComponentsInChildren<Collider>();
        Bounds bounds = new Bounds(rb.position, Vector3.zero);
        bool hasBounds = false;

        foreach (Collider item in colliders)
        {
            if (item == null || !item.enabled || item.isTrigger)
                continue;

            if (!hasBounds)
            {
                bounds = item.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(item.bounds);
            }
        }

        if (!hasBounds)
        {
            foreach (Collider item in colliders)
            {
                if (item == null || !item.enabled)
                    continue;

                if (!hasBounds)
                {
                    bounds = item.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(item.bounds);
                }
            }
        }

        if (!hasBounds)
            bounds = new Bounds(rb.position, Vector3.zero);

        смещениеЦентраОтRigidbody = bounds.center.y - rb.position.y;

        // Сначала берём центр общей оболочки. Если он попал за край водной
        // сетки, проверяем углы и середины сторон — это важно для плоских коллайдеров.
        Vector3 center = bounds.center;
        if (ПопробоватьПолучитьВысотуВоды(center, out surfaceY))
            return true;

        float minX = bounds.min.x;
        float maxX = bounds.max.x;
        float minZ = bounds.min.z;
        float maxZ = bounds.max.z;
        float midX = center.x;
        float midZ = center.z;

        Vector3[] samples =
        {
            new Vector3(minX, center.y, minZ),
            new Vector3(maxX, center.y, minZ),
            new Vector3(minX, center.y, maxZ),
            new Vector3(maxX, center.y, maxZ),
            new Vector3(midX, center.y, minZ),
            new Vector3(midX, center.y, maxZ),
            new Vector3(minX, center.y, midZ),
            new Vector3(maxX, center.y, midZ),
            rb.position
        };

        float bestDistance = float.PositiveInfinity;
        float bestHeight = 0f;
        bool found = false;

        foreach (Vector3 sample in samples)
        {
            if (!ПопробоватьПолучитьВысотуВоды(sample, out float candidateHeight))
                continue;

            float dx = sample.x - center.x;
            float dz = sample.z - center.z;
            float distance = dx * dx + dz * dz;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestHeight = candidateHeight;
                found = true;
            }
        }

        if (found)
            surfaceY = bestHeight;

        return found;
    }

    private bool системаВолнИнициализирована()
    {
        НайтиСистемуВолн();
        return системаВолн != null && системаВолн.isActiveAndEnabled;
    }

    private void ЗапомнитьКоллайдерВВоде(FloatTagSettings setting, Rigidbody rb, Collider item)
    {
        if (!setting.collidersInWater.TryGetValue(rb, out HashSet<Collider> colliders))
        {
            colliders = new HashSet<Collider>();
            setting.collidersInWater[rb] = colliders;
        }

        colliders.Add(item);
    }

    private void УдалитьОбъектИзВоды(FloatTagSettings setting, Rigidbody rb)
    {
        if (rb == null)
            return;

        setting.objectsInWater.Remove(rb);
        setting.collidersInWater.Remove(rb);
        setting.lastSurfaceHeights.Remove(rb);
    }

    private TerrainData данныеОстрова;
    private Vector3 позицияОстрова;
    private Vector3 масштабОстрова;
    private Vector3 размерОстрова;

    private void НайтиTerrainОстрова()
    {
        if (terrainОстрова != null && terrainОстрова.terrainData != null)
            return;

        Terrain[] terrains = FindObjectsOfType<Terrain>();
        foreach (Terrain terrain in terrains)
        {
            if (terrain != null && terrain.CompareTag("Пол") && terrain.terrainData != null)
            {
                terrainОстрова = terrain;
                break;
            }
        }

        if (terrainОстрова == null)
        {
            GameObject остров = GameObject.Find("ОстровГлавный");
            if (остров != null)
                terrainОстрова = остров.GetComponent<Terrain>();
        }

        if (terrainОстрова == null || terrainОстрова.terrainData == null)
            return;

        данныеОстрова = terrainОстрова.terrainData;
        позицияОстрова = terrainОстрова.transform.position;
        масштабОстрова = terrainОстрова.transform.lossyScale;
        размерОстрова = данныеОстрова.size;
    }

    private bool ПроверитьКоллайдерНаПересечениеСОстровом(Collider itemCollider)
    {
        if (!проверятьПересечениеСОстровом || itemCollider == null || !itemCollider.enabled)
            return false;

        НайтиTerrainОстрова();
        if (данныеОстрова == null)
            return false;

        Bounds bounds = itemCollider.bounds;
        int samples = Mathf.Clamp(плотностьПроверкиКоллайдера, 3, 11);
        float width = размерОстрова.x * масштабОстрова.x;
        float length = размерОстрова.z * масштабОстрова.z;
        if (Mathf.Abs(width) < 0.0001f || Mathf.Abs(length) < 0.0001f)
            return false;

        // Проверяем сетку по всей площади коллайдера, а не только его центр.
        // Это ловит большие сундуки, частично заведённые под край острова.
        for (int z = 0; z < samples; z++)
        {
            float worldZ = Mathf.Lerp(bounds.min.z, bounds.max.z, z / (float)(samples - 1));
            for (int x = 0; x < samples; x++)
            {
                float worldX = Mathf.Lerp(bounds.min.x, bounds.max.x, x / (float)(samples - 1));
                float u = (worldX - позицияОстрова.x) / width;
                float v = (worldZ - позицияОстрова.z) / length;

                if (u < 0f || u > 1f || v < 0f || v > 1f)
                    continue;

                float surfaceY = позицияОстрова.y +
                    данныеОстрова.GetInterpolatedHeight(u, v) * масштабОстрова.y;

                // Если нижняя часть коллайдера находится ниже поверхности Terrain,
                // предмет пересекает объём острова или целиком провалился под него.
                if (bounds.min.y < surfaceY - допускПоверхностиОстрова)
                    return true;
            }
        }

        return false;
    }

    private bool RigidbodyПересекаетОстров(Rigidbody rb)
    {
        if (rb == null || !проверятьПересечениеСОстровом)
            return false;

        Collider[] colliders = rb.GetComponentsInChildren<Collider>();
        foreach (Collider itemCollider in colliders)
        {
            if (itemCollider == null || itemCollider.isTrigger)
                continue;

            if (ПроверитьКоллайдерНаПересечениеСОстровом(itemCollider))
                return true;
        }

        return false;
    }

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true; // Куб становится триггером
        НайтиTerrainОстрова();
    }

    private void Start()
    {
        ПроверитьОбъектыВВоде();
    }

    private bool ПредметКасаетсяПола(Collider предметныйКоллайдер)
    {
        ТегЗемляКасание земляComp = предметныйКоллайдер.GetComponentInParent<ТегЗемляКасание>();
        return земляComp != null && земляComp.КасаетсяПола;
    }

    private void ДобавитьОбъектВВоду(Collider other, FloatTagSettings setting)
    {
        if (other == null || setting == null || !ИмеетТегВИерархии(other, setting.tag))
            return;

        // Поплавком управляет Poplavok + ScriptedShorelineWaves.
        if (other.GetComponentInParent<Poplavok>() != null)
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        if (ИмеетТегВИерархии(other, "Предмет"))
        {
            ТегЗемляКасание земляComp = other.GetComponentInParent<ТегЗемляКасание>();

            // Сохраняем прежнее требование: предмет должен хотя бы однажды
            // коснуться земли, прежде чем WaterGravity начнёт им управлять.
            if (земляComp == null || !земляComp.земля)
                return;

            // Если ЛЮБОЙ коллайдер предмета сейчас касается острова,
            // вода не имеет права погружать или поднимать этот предмет.
            if (земляComp.КасаетсяПола)
            {
                УдалитьОбъектИзВоды(setting, rb);
                return;
            }
        }

        // Учитываем каждый коллайдер Rigidbody отдельно. Выход одного дочернего
        // коллайдера из воды не отключает плавучесть, пока другие ещё в воде.
        ЗапомнитьКоллайдерВВоде(setting, rb, other);
        if (!setting.objectsInWater.Add(rb))
            return;

        if (ПопробоватьПолучитьВысотуДляRigidbody(
            rb, out float surfaceY, out float centerOffsetY))
        {
            setting.lastSurfaceHeights[rb] = surfaceY;
            float targetRigidbodyY = surfaceY - setting.глубинаВес - centerOffsetY;
            rb.position = new Vector3(rb.position.x, targetRigidbodyY, rb.position.z);

            // Не обнуляем горизонтальный импульс брошенного предмета.
            rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        }
    }

    private void ПроверитьОбъектыВВоде()
    {
        Collider waterCollider = GetComponent<Collider>();
        Collider[] hits = Physics.OverlapBox(
            waterCollider.bounds.center,
            waterCollider.bounds.extents,
            transform.rotation
        );

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            foreach (FloatTagSettings setting in tagSettings)
                ДобавитьОбъектВВоду(hit, setting);
        }
    }

    private void FixedUpdate()
    {
        foreach (FloatTagSettings setting in tagSettings)
        {
            List<Rigidbody> toRemove = new List<Rigidbody>();

            foreach (Rigidbody rb in setting.objectsInWater)
            {
                if (rb == null || !rb.gameObject.activeInHierarchy)
                {
                    toRemove.Add(rb);
                    continue;
                }

                // Не применяем вторую систему плавучести к рыболовному поплавку.
                if (rb.GetComponentInParent<Poplavok>() != null ||
                    rb.GetComponentInChildren<Poplavok>() != null)
                {
                    toRemove.Add(rb);
                    continue;
                }

                // Не даём воде плавать предметам, которые оказались внутри
                // объёма острова, даже если они больше не касаются TerrainCollider.
                if (RigidbodyПересекаетОстров(rb))
                {
                    toRemove.Add(rb);
                    continue;
                }

                // Проверяем все коллайдеры, принадлежащие этому Rigidbody:
                // достаточно касания пола хотя бы одним из них.
                ТегЗемляКасание земляComp = rb.GetComponent<ТегЗемляКасание>();
                if (земляComp == null)
                    земляComp = rb.GetComponentInChildren<ТегЗемляКасание>();

                if (земляComp != null && земляComp.КасаетсяПола)
                {
                    toRemove.Add(rb);
                    continue;
                }

                // Удаляем отключённые/уничтоженные коллайдеры из набора.
                if (setting.collidersInWater.TryGetValue(rb, out HashSet<Collider> waterColliders))
                {
                    waterColliders.RemoveWhere(item => item == null || !item.enabled);
                    if (waterColliders.Count == 0)
                    {
                        toRemove.Add(rb);
                        continue;
                    }
                }
                else
                {
                    toRemove.Add(rb);
                    continue;
                }

                // Обновляем высоту по центру общей оболочки. Если центр оказался
                // за краем водной сетки, пробуем точки по периметру коллайдера.
                // При кратковременном отказе используем последнюю реальную высоту
                // волны, а не Y объекта WaterGravity.
                float centerOffsetY = 0f;
                bool foundSurface = ПопробоватьПолучитьВысотуДляRigidbody(
                    rb, out float surfaceY, out centerOffsetY);

                if (foundSurface)
                    setting.lastSurfaceHeights[rb] = surfaceY;
                else if (!setting.lastSurfaceHeights.TryGetValue(rb, out surfaceY))
                    continue;

                float targetY = surfaceY - setting.глубинаВес - centerOffsetY;

                // Управление ускорением не зависит от массы Rigidbody.
                // Компенсируем фактическую глобальную гравитацию Unity.
                const float жесткостьСледования = 18f;
                const float вертикальноеДемпфирование = 24f;
                float компенсацияГравитации = rb.useGravity ? -Physics.gravity.y : 0f;

                float ошибкаВысоты = targetY - rb.position.y;
                float ускорениеВверх =
                    ошибкаВысоты * жесткостьСледования -
                    rb.velocity.y * вертикальноеДемпфирование +
                    компенсацияГравитации;

                rb.AddForce(Vector3.up * ускорениеВверх, ForceMode.Acceleration);
            }

            foreach (Rigidbody r in toRemove)
                УдалитьОбъектИзВоды(setting, r);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
            return;

        foreach (FloatTagSettings setting in tagSettings)
            ДобавитьОбъектВВоду(other, setting);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other == null)
            return;

        // Если вода сработала раньше столкновения с землёй, не добавляем
        // предмет до тех пор, пока он не перестанет касаться TerrainCollider.
        foreach (FloatTagSettings setting in tagSettings)
            ДобавитьОбъектВВоду(other, setting);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == null)
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        foreach (FloatTagSettings setting in tagSettings)
        {
            if (!ИмеетТегВИерархии(other, setting.tag))
                continue;

            if (setting.collidersInWater.TryGetValue(rb, out HashSet<Collider> colliders))
            {
                colliders.Remove(other);
                colliders.RemoveWhere(item => item == null || !item.enabled);

                // Rigidbody остаётся плавающим, пока в воде есть хотя бы один
                // его активный коллайдер.
                if (colliders.Count == 0)
                    УдалитьОбъектИзВоды(setting, rb);
            }
            else
            {
                УдалитьОбъектИзВоды(setting, rb);
            }
        }
    }

    private void OnDisable()
    {
        foreach (FloatTagSettings setting in tagSettings)
        {
            setting.objectsInWater.Clear();
            setting.collidersInWater.Clear();
            setting.lastSurfaceHeights.Clear();
        }
    }
}