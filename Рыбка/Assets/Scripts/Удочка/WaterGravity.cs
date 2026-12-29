using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FloatTagSettings
{
    public string tag; // тег объекта
    [Tooltip("Глубина погружения в воду")]
    public float глубинаВес = 0.5f;
    [Tooltip("Если включено, объект следует за реальной поверхностью волн ScriptedShorelineWaves.")]
    public bool swim = false;
    [HideInInspector] public HashSet<Rigidbody> objectsInWater = new HashSet<Rigidbody>();
}

[Serializable]
public class FloatTagWaveOverride
{
    public string tag;
    [Range(0f, 1f), Tooltip("Какая доля высоты реальной волны передаётся этому объекту.")]
    public float влияниеВолнНаПредметы = 0.3f;
    [Min(0.01f), Tooltip("Максимальная скорость подъёма и опускания объекта вслед за волной, м/с.")]
    public float максимальнаяСкоростьСледованияЗаВолной = 0.6f;
    [HideInInspector] public HashSet<Rigidbody> objectsInWater = new HashSet<Rigidbody>();
}

[RequireComponent(typeof(Collider))]
public class WaterGravity : MonoBehaviour
{
    [Header("Настройки тегов")]
    public List<FloatTagSettings> tagSettings;

    [Header("Исключения настроек волн")]
    [Tooltip("Теги из этого списка всегда следуют за реальными волнами. Их параметры влияния и скорости переопределяют общие настройки выше.")]
    [SerializeField] private List<FloatTagWaveOverride> исключенияНастроекВолн = new List<FloatTagWaveOverride>
    {
        new FloatTagWaveOverride { tag = "кувшинка", влияниеВолнНаПредметы = 0.5f, максимальнаяСкоростьСледованияЗаВолной = 1.0f },
        new FloatTagWaveOverride { tag = "тело", влияниеВолнНаПредметы = 0.5f, максимальнаяСкоростьСледованияЗаВолной = 1.0f }
    };

    [Header("Защита от попадания под остров")]
    [SerializeField, Tooltip("Если включено, предметы, пересекающие объём Terrain острова, исключаются из плавучести.")]
    private bool проверятьПересечениеСОстровом = true;
    [SerializeField, Min(0f), Tooltip("Небольшой допуск на погрешность контакта с поверхностью. Метры.")]
    private float допускПоверхностиОстрова = 0.15f;
    [SerializeField, Range(3, 11), Tooltip("Количество точек проверки по каждой стороне Bounds коллайдера. Большее значение точнее для крупных предметов.")]
    private int плотностьПроверкиКоллайдера = 7;

    [Header("Плавное следование предметов за волнами")]
    [SerializeField, Range(0f, 1f), Tooltip("Какая доля высоты визуальной волны передаётся предметам. 0.3 = предметы повторяют только 30% подъёма и спада, даже во время шторма.")]
    private float влияниеВолнНаПредметы = 0.3f;
    [SerializeField, Min(0.01f), Tooltip("Ограничивает скорость вертикального подъёма и опускания предметов, чтобы они не подпрыгивали на штормовых гребнях. Метры в секунду.")]
    private float максимальнаяСкоростьСледованияЗаВолной = 0.6f;
    [SerializeField, Min(0f), Tooltip("Сопротивление воды горизонтальному движению. Чем выше значение, тем быстрее затухает скорость предмета после броска или толчка.")]
    private float сопротивлениеГоризонталиВВоде = 1.2f;
    [SerializeField, Min(0f), Tooltip("Сопротивление воды вращению. Помогает сундукам, краболовкам и предметам останавливаться после столкновений.")]
    private float сопротивлениеВращениюВВоде = 2f;

    [Header("Сила гравитации")]
    public float gravity = 9.81f;

    // Кэшируем общий источник волн один раз, не ищем его каждый физический кадр.
    private ScriptedShorelineWaves волны;

    private float ПолучитьЦелевуюВысотуВолны(Vector3 позиция, FloatTagSettings setting)
    {
        return ПолучитьЦелевуюВысотуВолны(позиция, setting.глубинаВес, влияниеВолнНаПредметы);
    }

    private float ПолучитьЦелевуюВысотуВолны(Vector3 позиция, float глубинаВес, float влияниеВолн)
    {
        float базоваяПоверхность = transform.position.y;
        if (волны == null || !волны.TryGetSurfaceHeight(позиция, out float высотаВолны))
            return базоваяПоверхность - глубинаВес;

        float отклонениеВолны = высотаВолны - базоваяПоверхность;
        float сглаженнаяПоверхность = базоваяПоверхность +
            отклонениеВолны * Mathf.Clamp01(влияниеВолн);

        return сглаженнаяПоверхность - глубинаВес;
    }

    // Вода постепенно гасит инерцию, но не запрещает предметам двигаться
    // после броска или толчка. Экспоненциальное затухание не зависит от FPS.
    private void ПрименитьСопротивлениеВоды(Rigidbody rb)
    {
        if (rb == null || rb.isKinematic)
            return;

        float dt = Time.fixedDeltaTime;
        float горизонтальноеЗатухание = Mathf.Exp(-Mathf.Max(0f, сопротивлениеГоризонталиВВоде) * dt);
        Vector3 velocity = rb.velocity;
        velocity.x *= горизонтальноеЗатухание;
        velocity.z *= горизонтальноеЗатухание;
        rb.velocity = velocity;

        float вращательноеЗатухание = Mathf.Exp(-Mathf.Max(0f, сопротивлениеВращениюВВоде) * dt);
        rb.angularVelocity *= вращательноеЗатухание;
    }

    private Terrain terrainОстрова;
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
        волны = FindObjectOfType<ScriptedShorelineWaves>();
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

    // Тег может находиться как на самом коллайдере, так и на корневом объекте предмета.
    private bool ИмеетТегВИерархии(Collider other, string tag)
    {
        if (other == null || string.IsNullOrEmpty(tag))
            return false;

        Transform current = other.transform;
        while (current != null)
        {
            if (current.CompareTag(tag))
                return true;

            current = current.parent;
        }

        return false;
    }

    // Poplavok может находиться на дочернем объекте, а Rigidbody и
    // физический коллайдер — на корне. Проверяем всю иерархию в обе стороны,
    // чтобы WaterGravity никогда не захватывал тело рыболовного поплавка.
    private bool ЭтоПоплавок(Collider other)
    {
        if (other == null)
            return false;

        if (other.GetComponentInParent<Poplavok>() != null ||
            other.GetComponentInChildren<Poplavok>(true) != null)
            return true;

        Rigidbody body = other.attachedRigidbody;
        return body != null && ЭтоПоплавок(body);
    }

    private bool ЭтоПоплавок(Rigidbody body)
    {
        return body != null &&
            (body.GetComponentInParent<Poplavok>() != null ||
             body.GetComponentInChildren<Poplavok>(true) != null);
    }

    // Краболовка может находиться на дочернем объекте Rigidbody.
    // Определяем её по компоненту, а не по тегу корня (он может оставаться "Предмет").
    private bool ЭтоКраболовка(Rigidbody rb)
    {
        return rb != null && rb.GetComponentInChildren<Краболовка>(true) != null;
    }

    private FloatTagWaveOverride НайтиИсключениеВолн(Collider other)
    {
        if (other == null || исключенияНастроекВолн == null)
            return null;

        foreach (FloatTagWaveOverride exception in исключенияНастроекВолн)
        {
            if (exception != null && ИмеетТегВИерархии(other, exception.tag))
                return exception;
        }

        return null;
    }

    private float ПолучитьГлубинуДляИсключения(Collider other)
    {
        if (other != null && tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
            {
                if (setting != null && ИмеетТегВИерархии(other, setting.tag))
                    return setting.глубинаВес;
            }
        }

        return 0.5f;
    }

    private void ДобавитьИсключениеВВоду(Collider other)
    {
        if (other == null || other.isTrigger || ЭтоПоплавок(other))
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        FloatTagWaveOverride exception = НайтиИсключениеВолн(other);
        if (exception == null)
            return;

        if (ИмеетТегВИерархии(other, "Предмет"))
        {
            ТегЗемляКасание земляComp = other.GetComponentInParent<ТегЗемляКасание>();
            if (земляComp == null || !земляComp.земля || земляComp.КасаетсяПола)
                return;
        }

        if (tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
                setting?.objectsInWater.Remove(rb);
        }

        exception.objectsInWater.Add(rb);
    }

    private void ДобавитьОбъектВВоду(Collider other, FloatTagSettings setting)
    {
        if (НайтиИсключениеВолн(other) != null)
            return;

        // WaterGravity управляет физическим телом предмета только через его
        // настоящие коллайдеры. Дочерние триггеры нужны своим игровым механикам.
        if (other == null || other.isTrigger || setting == null)
            return;

        // Поплавком управляет Poplavok + ScriptedShorelineWaves.
        if (ЭтоПоплавок(other))
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        bool этоКраболовка = ЭтоКраболовка(rb);

        // Краболовка всегда использует отдельную строку настроек "Краболовка",
        // даже если корневой объект имеет тег "Предмет".
        if (этоКраболовка)
        {
            if (setting.tag != "Краболовка")
                return;
        }
        else if (!ИмеетТегВИерархии(other, setting.tag))
        {
            return;
        }

        // Для краболовки не применяем наземную логику обычных предметов.
        if (!этоКраболовка && ИмеетТегВИерархии(other, "Предмет"))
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
                setting.objectsInWater.Remove(rb);
                return;
            }
        }

        // При повторном OnTriggerStay не сбрасываем положение каждый кадр.
        if (!setting.objectsInWater.Add(rb))
            return;

        // Не телепортируем предмет на глубину плавучести и не обнуляем
        // его импульс в момент входа в воду. Он сохраняет движение после броска,
        // а FixedUpdate постепенно переводит его к нужной высоте.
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

            ДобавитьИсключениеВВоду(hit);

            if (tagSettings != null)
            {
                foreach (FloatTagSettings setting in tagSettings)
                    ДобавитьОбъектВВоду(hit, setting);
            }
        }
    }

    private void ОбновитьИсключенияВолн()
    {
        if (исключенияНастроекВолн == null)
            return;

        foreach (FloatTagWaveOverride exception in исключенияНастроекВолн)
        {
            if (exception == null)
                continue;

            List<Rigidbody> toRemove = new List<Rigidbody>();
            foreach (Rigidbody rb in exception.objectsInWater)
            {
                if (rb == null || !rb.gameObject.activeInHierarchy ||
                    ЭтоПоплавок(rb) ||
                    RigidbodyПересекаетОстров(rb))
                {
                    toRemove.Add(rb);
                    continue;
                }

                ТегЗемляКасание земляComp = rb.GetComponent<ТегЗемляКасание>();
                if (земляComp == null)
                    земляComp = rb.GetComponentInChildren<ТегЗемляКасание>();

                if (земляComp != null && земляComp.КасаетсяПола)
                {
                    toRemove.Add(rb);
                    continue;
                }

                ПрименитьСопротивлениеВоды(rb);

                Collider colliderДляТега = rb.GetComponentInChildren<Collider>();
                float глубинаВес = ПолучитьГлубинуДляИсключения(colliderДляТега);
                float targetY = ПолучитьЦелевуюВысотуВолны(
                    rb.position,
                    глубинаВес,
                    exception.влияниеВолнНаПредметы
                );

                float maxStep = Mathf.Max(0.01f, exception.максимальнаяСкоростьСледованияЗаВолной) *
                                Time.fixedDeltaTime;
                float newY = Mathf.MoveTowards(rb.position.y, targetY, maxStep);
                rb.MovePosition(new Vector3(rb.position.x, newY, rb.position.z));

                Vector3 velocity = rb.velocity;
                velocity.y = 0f;
                rb.velocity = velocity;
            }

            foreach (Rigidbody rb in toRemove)
                exception.objectsInWater.Remove(rb);
        }
    }

    private void FixedUpdate()
    {
        ОбновитьИсключенияВолн();

        if (tagSettings == null)
            return;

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
                if (ЭтоПоплавок(rb))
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

                // Сопротивление действует на все плавающие Rigidbody,
                // независимо от того, следуют они за волнами или используют старую плавучесть.
                ПрименитьСопротивлениеВоды(rb);

                float baseY = transform.position.y - setting.глубинаВес;

                if (setting.swim)
                {
                    // Используем ту же волну, что видна на воде, но передаём
                    // предмету только заданную долю её высоты.
                    float targetY = ПолучитьЦелевуюВысотуВолны(rb.position, setting);

                    // Жёсткий предел скорости не позволяет штормовому гребню
                    // резко подбросить объект вверх или быстро утянуть вниз.
                    float maxStep = максимальнаяСкоростьСледованияЗаВолной *
                                    Time.fixedDeltaTime;
                    float newY = Mathf.MoveTowards(rb.position.y, targetY, maxStep);
                    rb.MovePosition(new Vector3(rb.position.x, newY, rb.position.z));

                    // Вертикальное движение задаёт WaterGravity; не накапливаем
                    // физическую скорость, которая могла бы вызвать дополнительный отскок.
                    Vector3 velocity = rb.velocity;
                    velocity.y = 0f;
                    rb.velocity = velocity;
                }
                else
                {
                    float forceY = (baseY - rb.position.y) * 10f;
                    rb.AddForce(new Vector3(0, forceY, 0), ForceMode.Force);
                    rb.AddForce(Vector3.down * gravity, ForceMode.Acceleration);
                }
            }

            foreach (Rigidbody r in toRemove)
                setting.objectsInWater.Remove(r);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null)
            return;

        ДобавитьИсключениеВВоду(other);

        if (tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
                ДобавитьОбъектВВоду(other, setting);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other == null)
            return;

        // Если вода сработала раньше столкновения с землёй, не добавляем
        // предмет до тех пор, пока он не перестанет касаться TerrainCollider.
        ДобавитьИсключениеВВоду(other);

        if (tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
                ДобавитьОбъектВВоду(other, setting);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Выход вспомогательного триггера не должен удалять Rigidbody,
        // который всё ещё находится в воде своим основным коллайдером.
        if (other == null || other.isTrigger)
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        bool этоКраболовка = ЭтоКраболовка(rb);

        if (исключенияНастроекВолн != null)
        {
            foreach (FloatTagWaveOverride exception in исключенияНастроекВолн)
                exception?.objectsInWater.Remove(rb);
        }

        if (tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
            {
                if (этоКраболовка ? setting.tag == "Краболовка" : ИмеетТегВИерархии(other, setting.tag))
                    setting.objectsInWater.Remove(rb);
            }
        }
    }

    private void OnDisable()
    {
        if (tagSettings != null)
        {
            foreach (FloatTagSettings setting in tagSettings)
                setting?.objectsInWater.Clear();
        }

        if (исключенияНастроекВолн != null)
        {
            foreach (FloatTagWaveOverride exception in исключенияНастроекВолн)
                exception?.objectsInWater.Clear();
        }
    }
}