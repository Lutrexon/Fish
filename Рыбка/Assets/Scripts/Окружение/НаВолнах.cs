using UnityEngine;
using System.Collections.Generic;

public class НаВолнах : MonoBehaviour
{
    public Волны waves;
    public string тег = "Floatable";

    [Header("Настройки движения")]
    public float плавность = 5f;
    public float плавностьПоворота = 4f;

    [Header("Погружение")]
    [Tooltip("Насколько объект утапливается ниже уровня волны (положительное значение — глубже)")]
    public float глубинаПогружения = 0.3f;

    private readonly List<Rigidbody> bodies = new List<Rigidbody>();

    void Start()
    {
        if (waves == null)
            waves = FindObjectOfType<Волны>();
    }

    void FixedUpdate()
    {
        foreach (var rb in bodies)
        {
            if (rb == null) continue;

            Vector3 pos = rb.position;

            float waveY = GetWaveHeight(pos);

            // 👉 Добавляем погружение
            float targetY = waveY - глубинаПогружения;

            // Лерпим к цели
            float newY = Mathf.Lerp(pos.y, targetY, Time.fixedDeltaTime * плавность);
            rb.MovePosition(new Vector3(pos.x, newY, pos.z));

            // Нормаль волны → наклон
            Vector3 normal = GetWaveNormal(pos);
            Quaternion targetRot = Quaternion.FromToRotation(rb.transform.up, normal) * rb.rotation;

            rb.MoveRotation(Quaternion.Slerp(
                rb.rotation,
                targetRot,
                Time.fixedDeltaTime * плавностьПоворота
            ));
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(тег))
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb != null && !bodies.Contains(rb))
                bodies.Add(rb);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(тег))
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb != null)
                bodies.Remove(rb);
        }
    }

    float GetWaveHeight(Vector3 wp)
    {
        float y = 0f;

        foreach (var o in waves.Octaves)
        {
            float px = wp.x * o.scale.x + o.speed.x * Time.time;
            float pz = wp.z * o.scale.y + o.speed.y * Time.time;

            float perlin = Mathf.PerlinNoise(px, pz) - 0.5f;
            y += perlin * o.height;
        }

        return waves.transform.position.y + y;
    }

    Vector3 GetWaveNormal(Vector3 wp)
    {
        float offset = 0.1f;

        float hL = GetWaveHeight(wp + Vector3.left * offset);
        float hR = GetWaveHeight(wp + Vector3.right * offset);
        float hF = GetWaveHeight(wp + Vector3.forward * offset);
        float hB = GetWaveHeight(wp + Vector3.back * offset);

        Vector3 normal = new Vector3(hL - hR, 2f, hB - hF);
        return normal.normalized;
    }
}