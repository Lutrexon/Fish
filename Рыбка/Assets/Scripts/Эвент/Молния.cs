using System.Collections;
using UnityEngine;

public class Молния : MonoBehaviour
{
    public Light lightningLight;

    [Header("Сила")]
    public float maxIntensity = 8f;

    [Header("Тайминги")]
    public float flashDuration = 0.1f; // мгновенная вспышка
    public float minDelay = 2f;        // минимальный интервал между молниями
    public float maxDelay = 6f;        // максимальный интервал
    [Range(0f, 1f)]
    public float chance = 0.3f;        // вероятность молнии при каждом интервале

    private Coroutine flashCoroutine;
    private bool canFlash = false;
    public Transform игрок;
    private Coroutine randomCoroutine;
    private void Awake()
    {
        if (lightningLight != null)
            lightningLight.intensity = 0f;
    }

    // включаем молнии
    public void ВключитьМолнии()
    {
        canFlash = true;

        if (randomCoroutine == null)
            randomCoroutine = StartCoroutine(СлучайныеМолнии());
    }

    public void ВыключитьМолнии()
    {
        canFlash = false;

        if (randomCoroutine != null)
        {
            StopCoroutine(randomCoroutine);
            randomCoroutine = null;
        }

        if (lightningLight != null)
            lightningLight.intensity = 0f;
    }

    public void ПерваяМолния()
    {
        StartCoroutine(Вспышка());
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Гром", игрок.transform.position);
        // ❌ НЕ перезапускаем случайные молнии, они уже идут
        ВключитьМолнии();
    }

    IEnumerator СлучайныеМолнии()
    {
        while (canFlash)
        {
            float delay = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(delay);

            if (!canFlash) yield break;

            if (Random.value <= chance)
            {
                StartCoroutine(Вспышка());
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Гром", игрок.transform.position);
            }
        }

        randomCoroutine = null; // корутина завершилась
    }

    IEnumerator Вспышка()
    {
        if (lightningLight == null) yield break;

        lightningLight.intensity = maxIntensity;
        yield return new WaitForSeconds(flashDuration);
        lightningLight.intensity = 0f;
    }
}