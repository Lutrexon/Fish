using System.Collections;
using UnityEngine;
using TMPro;

public class УстановитьЦену : MonoBehaviour
{
    public float золото;                // текущее золото
    public TMP_Text текстЗолото;        // основной текст золота

    [Header("Префаб визуального золота")]
    public GameObject префабЗолото;
    public Transform контейнерЗолота;

    [Header("Настройки анимации")]
    public float скоростьАнимации = 1f;
    public float паузаПередАнимацией = 0.2f;

    Coroutine импульсКорутина;

    [Header("Импульс при нехватке золота")]
    public Color цветОбычный = Color.white;
    public Color цветОшибка = Color.red;
    public float множительИмпульса = 1.2f;
    public float длительность = 0.15f;


    public СохранитьЦену сохранитьЦ;

    private void Start()
    {
        текстЗолото.text = золото + " $";

        ПодогнатьШирину();
    }
    public void ПолучитьЗолото(float сумма, bool прибавить)
    {
        сохранитьЦ.СохранитьЗолото();
        // создаём визуальный префаб
        GameObject новый = Instantiate(префабЗолото, контейнерЗолота.position, Quaternion.identity, контейнерЗолота);
        TMP_Text текстПлюс = новый.GetComponentInChildren<TMP_Text>();

        if (текстПлюс != null)
        {
            // знак + или -
            текстПлюс.text = (прибавить ? "+" : "-") + ФорматЗолота(сумма);

            // задаём цвет в зависимости от прибавления/отнятия
            текстПлюс.color = прибавить ? new Color32(0, 255, 38, 255) : new Color32(255, 26, 0, 255);

            // сразу подгоняем ширину префаба
            RectTransform rtПлюс = текстПлюс.GetComponent<RectTransform>();
            if (rtПлюс != null)
                rtПлюс.sizeDelta = new Vector2(текстПлюс.preferredWidth, rtПлюс.sizeDelta.y);
        }

        // запускаем корутину для анимации
        StartCoroutine(АнимацияДобавленияЗолота(сумма, прибавить, текстПлюс, новый));
    }

    private IEnumerator АнимацияДобавленияЗолота(float сумма, bool прибавить, TMP_Text текстПлюс, GameObject объект)
    {
        yield return new WaitForSecondsRealtime(паузаПередАнимацией);

        float начальноеЗолото = золото;

        // обновляем общий счётчик золота
        золото += (прибавить ? сумма : -сумма);

        float таймер = 0f;
        float длительностьАнимации = Mathf.Clamp(сумма * 0.02f, 0.15f, 0.6f);
        RectTransform rtОсновной = текстЗолото.GetComponent<RectTransform>();
        RectTransform rtПлюс = текстПлюс != null ? текстПлюс.GetComponent<RectTransform>() : null;

        while (таймер < длительностьАнимации)
        {
            таймер += Time.unscaledDeltaTime;
            float доля = Mathf.Clamp01(таймер / скоростьАнимации);

            // плавное увеличение/уменьшение основного счётчика
            if (текстЗолото != null)
            {
                float текущее = Mathf.Lerp(начальноеЗолото, золото, доля);
                текстЗолото.text = ФорматЗолота(текущее);

                if (rtОсновной != null)
                    rtОсновной.sizeDelta = new Vector2(текстЗолото.preferredWidth, rtОсновной.sizeDelta.y);
            }

            // плавное исчезновение префаба плюса/минуса
            if (текстПлюс != null)
            {
                float текущаяСумма = Mathf.Lerp(сумма, 0, доля);
                текстПлюс.text = (прибавить ? "+" : "-") + ФорматЗолота(сумма);

                if (rtПлюс != null)
                    rtПлюс.sizeDelta = new Vector2(текстПлюс.preferredWidth, rtПлюс.sizeDelta.y);
            }

            yield return null;
        }

        // финальная установка
        if (текстЗолото != null)
        {
              текстЗолото.text = ФорматЗолота(золото);
           
            if (rtОсновной != null)
                rtОсновной.sizeDelta = new Vector2(текстЗолото.preferredWidth, rtОсновной.sizeDelta.y);
        }

        if (текстПлюс != null)
        {
            текстПлюс.text = (прибавить ? "+" : "-") + "0";
            if (rtПлюс != null)
                rtПлюс.sizeDelta = new Vector2(текстПлюс.preferredWidth, rtПлюс.sizeDelta.y);
        }

        Destroy(объект);
    }


    public void ОбновитьТекст()
    {
        текстЗолото.text = ФорматЗолота(золото);
    }

    public void ИмпульсНедостаточноЗолота()
    {
        if (импульсКорутина != null)
            StopCoroutine(импульсКорутина);

        импульсКорутина = StartCoroutine(Импульс());
    }
    string ФорматЗолота(float значение)
    {
        bool целое = Mathf.Approximately(значение % 1f, 0f);
        return целое
            ? $"{значение:0} $"
            : $"{значение:0.00} $";  
    }
    IEnumerator Импульс()
    {
        RectTransform rt = текстЗолото.rectTransform;
        Vector3 стартScale = Vector3.one;

        // сразу красим в красный
        текстЗолото.color = цветОшибка;

        float t = 0f;

        // ⬆ Увеличение
        while (t < длительность)
        {
            t += Time.unscaledDeltaTime;
            float k = t / длительность;
            rt.localScale = Vector3.Lerp(
                стартScale,
                стартScale * множительИмпульса,
                k
            );
            yield return null;
        }

        t = 0f;

        // ⬇ Возврат в норму
        while (t < длительность)
        {
            t += Time.unscaledDeltaTime;
            float k = t / длительность;
            rt.localScale = Vector3.Lerp(
                стартScale * множительИмпульса,
                стартScale,
                k
            );
            yield return null;
        }

        // 🧼 Финальная фиксация (на случай дерганий)
        rt.localScale = стартScale;
        текстЗолото.color = цветОбычный;
    }
    void ПодогнатьШирину()
    {
        RectTransform rt = текстЗолото.rectTransform;

        float ширинаТекста = текстЗолото.preferredWidth;

        rt.sizeDelta = new Vector2(ширинаТекста, rt.sizeDelta.y);
    }
}