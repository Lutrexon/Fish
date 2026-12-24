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
    private void Start()
    {
        ПроверитьОбъектыВВоде();
    }
    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true; // Куб становится триггером
    }
    private void ПроверитьОбъектыВВоде()
    {
        Collider waterCollider = GetComponent<Collider>();

        Collider[] hits = Physics.OverlapBox(
            waterCollider.bounds.center,
            waterCollider.bounds.extents,
            transform.rotation
        );

        foreach (var hit in hits)
        {
            // Поплавком управляет Poplavok + ScriptedShorelineWaves, не WaterGravity.
            if (hit.GetComponentInParent<Poplavok>() != null)
                continue;

            foreach (var setting in tagSettings)
            {
                if (!hit.CompareTag(setting.tag))
                    continue;

                // --- Проверка предмета ---
                if (hit.CompareTag("Предмет"))
                {
                    var земляComp = hit.GetComponent<ТегЗемляКасание>();

                    if (земляComp == null)
                        continue;
                }

                Rigidbody rb = hit.GetComponent<Rigidbody>();

                if (rb != null)
                {
                    setting.objectsInWater.Add(rb);

                    float targetY = transform.position.y - setting.глубинаВес;

                    rb.position = new Vector3(
                        rb.position.x,
                        targetY,
                        rb.position.z
                    );

                    rb.velocity = Vector3.zero;
                }
            }
        }
    }

    private void FixedUpdate()
    {
        foreach (var setting in tagSettings)
        {
            // создаём временный список, чтобы удалять безопасно
            List<Rigidbody> toRemove = new List<Rigidbody>();

            foreach (var rb in setting.objectsInWater)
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

            // удаляем всё, что выключено
            foreach (var r in toRemove)
                setting.objectsInWater.Remove(r);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Поплавок отслеживает высоту по сетке волн и не должен попадать в WaterGravity.
        if (other.GetComponentInParent<Poplavok>() != null)
            return;

        foreach (var setting in tagSettings)
        {
            if (other.CompareTag(setting.tag))
            {
                // --- 1. Проверяем "ТегЗемляКасание", если это предмет ---
                if (other.CompareTag("Предмет"))
                {
                    var земляComp = other.GetComponent<ТегЗемляКасание>();
                    if (земляComp != null)
                    {
                        if (земляComp.земля)
                        {
                          
                        }
                        // если НЕ лежал на земле — НЕ плаваем
                        if (!земляComp.земля)
                            return;
                    }
                    else
                    {
                        return;
                    }
                }

                // --- 2. Добавляем в воду ---
                Rigidbody rb = other.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    setting.objectsInWater.Add(rb);

                    // сразу ставим на уровень погружения
                    float targetY = transform.position.y - setting.глубинаВес;
                    rb.position = new Vector3(rb.position.x, targetY, rb.position.z);
                    rb.velocity = Vector3.zero;
                }
            }
        }
    }
    private void OnDisable()
    {
        // На всякий случай очищаем ВСЕ
        foreach (var setting in tagSettings)
            setting.objectsInWater.Clear();
    }
    private void OnTriggerExit(Collider other)
    {
        foreach (var setting in tagSettings)
        {
            if (other.CompareTag(setting.tag))
            {
                Rigidbody rb = other.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    setting.objectsInWater.Remove(rb);
                }
            }
        }
    }
}