using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class КонтроллерДождя : MonoBehaviour
{
    [Header("🌧️ Визуал")]
    public GameObject дождьGO;
    public ParticleSystem частицы;

    [Header("🔊 Аудио")]
    public AudioSource аудио;

    [Header("🎨 Постпроцесс")]
    public Volume globalVolume;

    [Tooltip("Сатурация во время дождя")]
    public float saturationRain = -74.7f;

    [Tooltip("Сатурация после дождя")]
    public float saturationClear = 36.7f;

    [Tooltip("Время плавного перехода")]
    public float transitionTime = 2f;

    private ColorAdjustments colorAdjustments;

    [Header("🌊 Волны во время дождя")]
    [Tooltip("Можно назначить вручную. Если не назначено, контроллер найдёт ScriptedShorelineWaves автоматически.")]
    public ScriptedShorelineWaves волны;

    [Header("☁️ Тучи (Particles)")]
    public ParticleSystem тучи;
    [Tooltip("Максимальная интенсивность туч")]
    public float maxCloudRate = 25f;
    [Tooltip("Время нарастания/спада")]
    public float cloudTransitionTime = 2f;

    private ParticleSystem.EmissionModule emission;
    private Coroutine cloudCoroutine;
    [Header("⚡ Молния")]
    public Молния молния;

    void Awake()
    {
        if (волны == null)
            волны = FindObjectOfType<ScriptedShorelineWaves>();

        if (!globalVolume.profile.TryGet(out colorAdjustments))
        {
            Debug.LogError("Color Adjustments не найден в Global Volume");
        }

        if (тучи != null)
        {
            emission = тучи.emission;
            emission.rateOverTime = 0f; // стартуем с нуля
        }
    }

    void Start()
    {
        if (тучи != null)
        {
            тучи.Play();
        }
    }

    public void Включить()
    {
        if (волны == null)
            волны = FindObjectOfType<ScriptedShorelineWaves>();
        if (волны != null)
            волны.УстановитьШторм(true);

        дождьGO.SetActive(true);
        частицы.Play();

        StartCoroutine(ПлавнаяГромкость(1f));
        StartCoroutine(ПлавнаяСатурация(saturationRain));

        if (тучи != null)
        {
            тучи.Play();
            if (cloudCoroutine != null) StopCoroutine(cloudCoroutine);
            cloudCoroutine = StartCoroutine(ПлавныйRate(0f, maxCloudRate, cloudTransitionTime));
        }
        if (молния != null)
            молния.ПерваяМолния();
    }

    public void Выключить()
    {
        if (волны == null)
            волны = FindObjectOfType<ScriptedShorelineWaves>();
        if (волны != null)
            волны.УстановитьШторм(false);

        if (частицы != null)
            частицы.Stop();

        StartCoroutine(ПлавнаяГромкость(0f));
        StartCoroutine(ПлавнаяСатурация(saturationClear));

        if (тучи != null)
        {
            if (cloudCoroutine != null)
                StopCoroutine(cloudCoroutine);

            // ❗ ТУТ ТОЛЬКО ЗАДЕРЖКА
            cloudCoroutine = StartCoroutine(СпадТуч(15f));
        }
        if (молния != null)
            молния.ВыключитьМолнии();
    }
    IEnumerator СпадТуч(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (тучи == null) yield break;

        // плавно гасим emission
        yield return StartCoroutine(
            ПлавныйRate(emission.rateOverTime.constant, 0f, cloudTransitionTime)
        );

        // и ТОЛЬКО ПОТОМ чистим
        тучи.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    IEnumerator ПлавнаяГромкость(float цель, System.Action onEnd = null)
    {
        float старт = аудио.volume;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / transitionTime;
            аудио.volume = Mathf.Lerp(старт, цель, t);
            yield return null;
        }

        onEnd?.Invoke();
    }

    IEnumerator ПлавнаяСатурация(float цель)
    {
        float старт = colorAdjustments.saturation.value;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / transitionTime;
            colorAdjustments.saturation.value = Mathf.Lerp(старт, цель, t);
            yield return null;
        }
    }

    IEnumerator ПлавныйRate(float старт, float цель, float время)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / время;
            emission.rateOverTime = Mathf.Lerp(старт, цель, t);
            yield return null;
        }
        emission.rateOverTime = цель;
    }

  
}