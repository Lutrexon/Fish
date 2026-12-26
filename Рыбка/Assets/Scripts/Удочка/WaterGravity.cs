using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FloatTagSettings
{
    public string tag; // тег объекта
    [Tooltip("Глубина погружения в воду")]
    public float глубинаВес = 0.5f;
    [Tooltip("Если true, объект будет плавать вверх-вниз")]
    public bool swim = false;
    [Tooltip("Скорость плавания")]
    public float swimSpeed = 1f;
    [Tooltip("Амплитуда плавания")]
    public float swimAmplitude = 0.5f;
    [HideInInspector] public HashSet<Rigidbody> objectsInWater = new HashSet<Rigidbody>();
}

[RequireComponent(typeof(Collider))]
public class WaterGravity : MonoBehaviour
{
    [Header("Настройки тегов")]
    public List<FloatTagSettings> tagSettings;

    [Header("Сила гравитации")]
    public float gravity = 9.81f;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true; // Куб становится триггером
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
        if (other == null || setting == null || !other.CompareTag(setting.tag))
            return;

        // Поплавком управляет Poplavok + ScriptedShorelineWaves.
        if (other.GetComponentInParent<Poplavok>() != null)
            return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null)
            rb = other.GetComponentInParent<Rigidbody>();
        if (rb == null)
            return;

        if (other.CompareTag("Предмет"))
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

        float targetY = transform.position.y - setting.глубинаВес;
        rb.position = new Vector3(rb.position.x, targetY, rb.position.z);
        rb.velocity = Vector3.zero;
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

                // Проверяем все коллайдеры, принадлежащие этому Rigidbody:
                // достаточно касания пола хотя бы одним из них.
                ТегЗемляКасание земляComp = rb.GetComponent<ТегЗемляКасание>();
                if (земляComp == null)
                    земляComp = rb.GetComponentInChildren<TегЗемляКасание>();

                if (земляComp != null && земляComp.КасаетсяПола)
                {
                    toRemove.Add(rb);
                    continue;
                }

                float baseY = transform.position.y - setting.глубинаВес;

                if (setting.swim)
                {
                    float swimOffset = Mathf.Sin(Time.time * setting.swimSpeed * Mathf.PI * 2f) * setting.swimAmplitude;
                    float targetY = baseY + swimOffset;

                    Vector3 newPos = new Vector3(
                        rb.position.x,
                        Mathf.Lerp(rb.position.y, targetY, Time.fixedDeltaTime * setting.swimSpeed),
                        rb.position.z
                    );

                    rb.MovePosition(newPos);

                    Vector3 v = rb.velocity;
                    v.y = 0;
                    rb.velocity = v;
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
            if (other.CompareTag(setting.tag))
                setting.objectsInWater.Remove(rb);
        }
    }

    private void OnDisable()
    {
        foreach (FloatTagSettings setting in tagSettings)
            setting.objectsInWater.Clear();
    }
}