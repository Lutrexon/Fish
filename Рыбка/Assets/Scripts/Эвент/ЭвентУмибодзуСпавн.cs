using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ЭвентУмибодзуСпавн : MonoBehaviour
{
    [Header("Спавн")]
    public GameObject префаб;
    public Transform остров;
    public float минРасстояние = 2f;
    public float максРасстояние = 5f;

    [Header("Y позиция спавна")]
    public float высота = 0f;
    public float высотаОпустить = 0f;

    [Header("Погружение")]
    [Min(0.1f)]
    [Tooltip("Длительность погружения в секундах.")]
    public float времяПогружения = 5f;
    [Tooltip("Управляет ускорением и замедлением движения во время погружения.")]
    public AnimationCurve криваяПогружения = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Tooltip("Перетащи сюда Умибодзу, размещённого прямо на сцене. Клавиша J проверит его погружение без уничтожения объекта.")]
    public Transform объектДляТестаПогружения;
    [Tooltip("Временный тест: клавиша J погружает назначенный выше объект и Умибодзу, созданных спавнерами.")]
    public bool тестПогруженияНаJ = true;

    [Header("Аудио")]
    public Transform игрок;
    public float минДистанцияДоИгрока = 2f;
    public float максДистанцияДоИгрока = 20f;
    public float дефолтнаяГромкость = 1f;

    private readonly List<GameObject> заспавненныеОбъекты = new List<GameObject>();
    private readonly List<AudioSource> аудиоИсточники = new List<AudioSource>();
    private bool выполняетсяПогружение;
    private bool выполняетсяТестовоеПогружение;
    private static int последнийКадрПроверкиJ = -1;

    private void Update()
    {
        if (!тестПогруженияНаJ || !Input.GetKeyDown(KeyCode.J))
            return;

        // Не допускаем многократного запуска от нескольких спавнеров в одном кадре.
        if (последнийКадрПроверкиJ == Time.frameCount)
            return;

        последнийКадрПроверкиJ = Time.frameCount;

        ЭвентУмибодзуСпавн[] всеСпавнеры = FindObjectsOfType<ЭвентУмибодзуСпавн>();
        foreach (ЭвентУмибодзуСпавн спавнер in всеСпавнеры)
        {
            спавнер.Удалить();
            if (спавнер.тестПогруженияНаJ && спавнер.объектДляТестаПогружения != null)
                спавнер.StartCoroutine(спавнер.ПлавноПогрузитьТестовыйОбъект());
        }
    }

    public void Спавнить()
    {
        if (префаб == null || остров == null)
        {
            Debug.LogWarning("Префаб или остров не назначены!");
            return;
        }

        float угол = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float радиус = Random.Range(минРасстояние, максРасстояние);

        Vector3 стартоваяПозиция = new Vector3(
            остров.position.x + Mathf.Cos(угол) * радиус,
            высотаОпустить,
            остров.position.z + Mathf.Sin(угол) * радиус
        );

        GameObject spawned = Instantiate(префаб, стартоваяПозиция, Quaternion.identity);
        заспавненныеОбъекты.Add(spawned);

        AudioSource source = spawned.GetComponent<AudioSource>();
        if (source != null)
        {
            source.volume = 0f;
            аудиоИсточники.Add(source);
        }
        else
        {
            аудиоИсточники.Add(null);
        }

        StartCoroutine(ПлавноПоднять(spawned));
    }

    public void Удалить()
    {
        if (выполняетсяПогружение || заспавненныеОбъекты.Count == 0)
            return;

        StartCoroutine(ОпуститьИУдалитьПлавно());
    }

    private IEnumerator ПлавноПогрузитьТестовыйОбъект()
    {
        if (выполняетсяТестовоеПогружение || объектДляТестаПогружения == null)
            yield break;

        выполняетсяТестовоеПогружение = true;

        Transform объект = объектДляТестаПогружения;
        Vector3 стартоваяПозиция = объект.position;
        Vector3 конечнаяПозиция = new Vector3(
            стартоваяПозиция.x,
            высотаОпустить,
            стартоваяПозиция.z
        );

        AudioSource источник = объект.GetComponent<AudioSource>();
        float начальнаяГромкость = источник != null ? источник.volume : 0f;
        float duration = Mathf.Max(0.1f, времяПогружения);
        float t = 0f;

        while (t < duration && объект != null)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / duration);
            float движение = криваяПогружения != null
                ? Mathf.Clamp01(криваяПогружения.Evaluate(progress))
                : progress;

            объект.position = Vector3.LerpUnclamped(стартоваяПозиция, конечнаяПозиция, движение);

            if (источник != null)
                источник.volume = Mathf.Lerp(начальнаяГромкость, 0f, движение);

            yield return null;
        }

        if (объект != null)
            объект.position = конечнаяПозиция;

        // Тестовый объект остаётся на сцене: его не уничтожаем.
        выполняетсяТестовоеПогружение = false;
    }

    private IEnumerator ОпуститьИУдалитьПлавно()
    {
        выполняетсяПогружение = true;

        float duration = Mathf.Max(0.1f, времяПогружения);
        float t = 0f;

        List<GameObject> объекты = new List<GameObject>(заспавненныеОбъекты);
        List<AudioSource> источники = new List<AudioSource>(аудиоИсточники);
        List<Vector3> стартовыеПозиции = new List<Vector3>();
        List<float> стартоваяГромкость = new List<float>();

        foreach (GameObject obj in объекты)
            стартовыеПозиции.Add(obj != null ? obj.transform.position : Vector3.zero);

        foreach (AudioSource source in источники)
            стартоваяГромкость.Add(source != null ? source.volume : 0f);

        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = Mathf.Clamp01(t / duration);
            float движение = криваяПогружения != null
                ? Mathf.Clamp01(криваяПогружения.Evaluate(progress))
                : progress;

            for (int i = 0; i < объекты.Count; i++)
            {
                if (объекты[i] != null)
                {
                    Vector3 старт = стартовыеПозиции[i];
                    Vector3 цель = new Vector3(старт.x, высотаОпустить, старт.z);
                    объекты[i].transform.position = Vector3.LerpUnclamped(старт, цель, движение);
                }

                if (источники[i] != null)
                    источники[i].volume = Mathf.Lerp(стартоваяГромкость[i], 0f, движение);
            }

            yield return null;
        }

        foreach (GameObject obj in объекты)
        {
            if (obj != null)
                Destroy(obj);
        }

        заспавненныеОбъекты.Clear();
        аудиоИсточники.Clear();
        выполняетсяПогружение = false;
    }

    private IEnumerator ПлавноПоднять(GameObject obj)
    {
        const float duration = 1f;
        float t = 0f;

        Vector3 startPos = obj.transform.position;
        Vector3 endPos = new Vector3(startPos.x, высота, startPos.z);

        while (t < duration && obj != null)
        {
            t += Time.deltaTime;
            obj.transform.position = Vector3.Lerp(startPos, endPos, t / duration);
            yield return null;
        }

        if (obj != null)
            obj.transform.position = endPos;
    }
}