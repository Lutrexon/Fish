using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class УстановитьЦену : MonoBehaviour
{
    public float золото;
    public TMP_Text текстЗолото;

    [Header("Префаб визуального золота")]
    public GameObject префабЗолото;
    public Transform контейнерЗолота;

    [Header("Настройки анимации")]
    public float скоростьАнимации = 1f;
    public float паузаПередАнимацией = 0.2f;

    [Header("Импульс при нехватке золота")]
    public Color цветОбычный = Color.white;
    public Color цветОшибка = Color.red;
    public float множительИмпульса = 1.2f;
    public float длительность = 0.15f;

    [Header("Бонус от характеристики")]
    [Tooltip("При 100 очках МножителяЗолота бонус составляет около 10%. Рост имеет убывающую отдачу.")]
    [Range(0f, 0.3f)]
    public float максимальныйБонусЗолота = 0.15f;
    [Min(1f)]
    public float насыщениеБонуса = 50f;

    public СохранитьЦену сохранитьЦ;

    private Coroutine импульсКорутина;
    private readonly Queue<ЗапросНачисления> очередьНачислений = new Queue<ЗапросНачисления>();
    private bool очередьОбрабатывается;

    private struct ЗапросНачисления
    {
        public float сумма;
        public bool прибавить;
        public float процентБонуса;
    }

    private void Start()
    {
        if (текстЗолото != null)
        {
            текстЗолото.text = ФорматЗолота(золото);
            ПодогнатьШирину();
        }
    }

    // Обычное изменение золота — например, покупка предмета.
    public void ПолучитьЗолото(float сумма, bool прибавить)
    {
        ПоставитьВОчередь(сумма, прибавить, 0f);
    }

    // Продажа предмета с учётом характеристики МножительЗолота.
    public void ПолучитьЗолотоСМножителем(float базоваяСумма, float значениеХарактеристики)
    {
        float значение = Mathf.Max(0f, значениеХарактеристики);
        float процентБонуса = значение <= 0f
            ? 0f
            : максимальныйБонусЗолота * значение / (значение + Mathf.Max(1f, насыщениеБонуса));

        ПоставитьВОчередь(базоваяСумма, true, процентБонуса);
    }

    private void ПоставитьВОчередь(float сумма, bool прибавить, float процентБонуса)
    {
        if (сумма <= 0f)
            return;

        очередьНачислений.Enqueue(new ЗапросНачисления
        {
            сумма = сумма,
            прибавить = прибавить,
            процентБонуса = прибавить ? Mathf.Max(0f, процентБонуса) : 0f
        });

        if (!очередьОбрабатывается)
            StartCoroutine(ОбработатьОчередьНачислений());
    }

    private IEnumerator ОбработатьОчередьНачислений()
    {
        очередьОбрабатывается = true;

        while (очередьНачислений.Count > 0)
        {
            ЗапросНачисления запрос = очередьНачислений.Dequeue();
            yield return StartCoroutine(АнимацияНачисления(запрос));
        }

        очередьОбрабатывается = false;
    }

    private IEnumerator АнимацияНачисления(ЗапросНачисления запрос)
    {
        if (паузаПередАнимацией > 0f)
            yield return new WaitForSecondsRealtime(паузаПередАнимацией);

        float начальноеЗолото = золото;
        float базовоеИзменение = запрос.прибавить ? запрос.сумма : -запрос.сумма;
        float золотоПослеБазы = начальноеЗолото + базовоеИзменение;
        float бонуснаяСумма = запрос.прибавить ? запрос.сумма * запрос.процентБонуса : 0f;

        // Сначала показываем обычную сумму продажи и доводим счётчик до неё.
        yield return StartCoroutine(АнимироватьЭтап(
            запрос.сумма,
            запрос.прибавить,
            начальноеЗолото,
            золотоПослеБазы,
            false));

        золото = золотоПослеБазы;

        // Затем отдельным всплывающим элементом показываем коэффициент характеристики.
        if (бонуснаяСумма > 0.001f)
        {
            yield return new WaitForSecondsRealtime(0.12f);

            float итоговоеЗолото = золотоПослеБазы + бонуснаяСумма;
            float коэффициент = 1f + запрос.процентБонуса;

            yield return StartCoroutine(АнимироватьЭтап(
                бонуснаяСумма,
                true,
                золотоПослеБазы,
                итоговоеЗолото,
                true,
                коэффициент));

            золото = итоговоеЗолото;
        }

        if (текстЗолото != null)
        {
            текстЗолото.text = ФорматЗолота(золото);
            ПодогнатьШирину();
            текстЗолото.rectTransform.localScale = Vector3.one;
        }

        // Сохраняем уже обновлённый баланс, а не прежнее значение.
        if (сохранитьЦ != null)
            сохранитьЦ.СохранитьЗолото();
    }

    private IEnumerator АнимироватьЭтап(
        float отображаемаяСумма,
        bool прибавить,
        float начальноеЗолото,
        float конечноеЗолото,
        bool этоМножитель,
        float коэффициент = 1f)
    {
        TMP_Text всплывающийТекст = СоздатьВсплывающийТекст(
            отображаемаяСумма,
            прибавить,
            этоМножитель,
            коэффициент,
            out GameObject всплывающийОбъект);

        // Даём числу и всплывающей подписи достаточно времени, чтобы движение читалось спокойно.
        float длительностьЭтапа = Mathf.Clamp(0.95f / Mathf.Max(0.25f, скоростьАнимации), 0.7f, 1.2f);

        Coroutine анимацияВсплытия = всплывающийОбъект != null
            ? StartCoroutine(АнимироватьВсплывающийЭлемент(всплывающийОбъект, всплывающийТекст, длительностьЭтапа))
            : null;

        yield return StartCoroutine(АнимироватьСчётчик(начальноеЗолото, конечноеЗолото, длительностьЭтапа));

        if (анимацияВсплытия != null)
            yield return анимацияВсплытия;
    }

    private TMP_Text СоздатьВсплывающийТекст(
        float сумма,
        bool прибавить,
        bool этоМножитель,
        float коэффициент,
        out GameObject объект)
    {
        объект = null;
        if (префабЗолото == null || контейнерЗолота == null)
            return null;

        объект = Instantiate(префабЗолото, контейнерЗолота);
        TMP_Text текст = объект.GetComponentInChildren<TMP_Text>();

        if (текст == null)
            return null;

        if (этоМножитель)
        {
            текст.text = "×" + коэффициент.ToString("0.00");
            текст.color = new Color32(255, 210, 80, 255);
        }
        else
        {
            текст.text = (прибавить ? "+" : "-") + ФорматЗолота(сумма);
            текст.color = прибавить
                ? new Color32(0, 255, 38, 255)
                : new Color32(255, 26, 0, 255);
        }

        RectTransform текстовыйRect = текст.GetComponent<RectTransform>();
        if (текстовыйRect != null)
            текстовыйRect.sizeDelta = new Vector2(текст.preferredWidth, текстовыйRect.sizeDelta.y);

        return текст;
    }

    private IEnumerator АнимироватьВсплывающийЭлемент(GameObject объект, TMP_Text текст, float длительностьАнимации)
    {
        if (объект == null)
            yield break;

        RectTransform rect = объект.GetComponent<RectTransform>();
        if (rect == null)
        {
            Destroy(объект);
            yield break;
        }

        // Ставим подпись сразу в её постоянную точку справа от баланса.
        // Никакого перелёта к тексту баланса или движения между Transform.
        Transform родитель = rect.parent;
        Vector3 позицияБаланса = родитель != null && текстЗолото != null
            ? родитель.InverseTransformPoint(текстЗолото.rectTransform.position)
            : rect.localPosition;
        Vector3 позицияПоказа = позицияБаланса + new Vector3(138f, 12f, 0f);
        rect.localPosition = позицияПоказа;
        rect.localScale = Vector3.one * 0.62f;

        Color исходныйЦвет = текст != null ? текст.color : Color.white;
        float время = 0f;
        const float конецПружины = 0.34f;
        const float началоИсчезновения = 0.70f;

        while (время < длительностьАнимации)
        {
            время += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(время / длительностьАнимации);
            float масштаб;
            float альфа;

            if (t < конецПружины)
            {
                float фаза = t / конецПружины;
                // Выраженный, но затухающий пружинный отклик: небольшой перелёт и возврат.
                float отклик = 1f - Mathf.Exp(-7f * фаза) * Mathf.Cos(11f * фаза);
                масштаб = 0.62f + 0.38f * отклик;
                альфа = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(фаза * 1.8f));
            }
            else if (t < началоИсчезновения)
            {
                масштаб = 1f;
                альфа = 1f;
            }
            else
            {
                float фаза = (t - началоИсчезновения) / (1f - началоИсчезновения);
                float плавность = фаза * фаза * (3f - 2f * фаза);
                масштаб = Mathf.Lerp(1f, 0.88f, плавность);
                альфа = 1f - плавность;
            }

            // Позиция остаётся неизменной на протяжении всей анимации.
            rect.localScale = Vector3.one * масштаб;

            if (текст != null)
            {
                Color цвет = исходныйЦвет;
                цвет.a = исходныйЦвет.a * альфа;
                текст.color = цвет;

                RectTransform текстовыйRect = текст.rectTransform;
                текстовыйRect.sizeDelta = new Vector2(текст.preferredWidth, текстовыйRect.sizeDelta.y);
            }

            yield return null;
        }

        Destroy(объект);
    }

    private IEnumerator АнимироватьСчётчик(float от, float до, float длительностьАнимации)
    {
        float время = 0f;
        RectTransform rect = текстЗолото != null ? текстЗолото.rectTransform : null;
        Vector3 обычныйМасштаб = rect != null ? rect.localScale : Vector3.one;

        while (время < длительностьАнимации)
        {
            время += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(время / длительностьАнимации);

            // SmootherStep даёт мягкий старт и такое же мягкое торможение в конце.
            float плавность = t * t * t * (t * (t * 6f - 15f) + 10f);

            if (текстЗолото != null)
            {
                текстЗолото.text = ФорматЗолота(Mathf.Lerp(от, до, плавность));
                ПодогнатьШирину();

                // Сам баланс тоже пружинит при начислении: один заметный перелёт
                // с затуханием, независимо от анимации всплывающей подписи.
                float фазаПружины = Mathf.Clamp01(t / 0.32f);
                float импульс = 1f + (1f - Mathf.Exp(-7f * фазаПружины))
                    * Mathf.Exp(-3f * фазаПружины) * Mathf.Sin(10f * фазаПружины) * 0.22f;
                if (rect != null)
                    rect.localScale = обычныйМасштаб * импульс;
            }

            yield return null;
        }

        if (текстЗолото != null)
            текстЗолото.text = ФорматЗолота(до);

        if (rect != null)
            rect.localScale = обычныйМасштаб;

        ПодогнатьШирину();
    }

    public void ОбновитьТекст()
    {
        if (текстЗолото == null)
            return;

        текстЗолото.text = ФорматЗолота(золото);
        ПодогнатьШирину();
    }

    public void ИмпульсНедостаточноЗолота()
    {
        if (импульсКорутина != null)
            StopCoroutine(импульсКорутина);

        импульсКорутина = StartCoroutine(Импульс());
    }

    private string ФорматЗолота(float значение)
    {
        bool целое = Mathf.Approximately(значение % 1f, 0f);
        return целое ? $"{значение:0} $" : $"{значение:0.00} $";
    }

    private IEnumerator Импульс()
    {
        if (текстЗолото == null)
            yield break;

        RectTransform rect = текстЗолото.rectTransform;
        Vector3 стартScale = Vector3.one;
        текстЗолото.color = цветОшибка;

        float t = 0f;
        while (t < длительность)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / длительность);
            rect.localScale = Vector3.Lerp(стартScale, стартScale * множительИмпульса, k);
            yield return null;
        }

        t = 0f;
        while (t < длительность)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / длительность);
            rect.localScale = Vector3.Lerp(стартScale * множительИмпульса, стартScale, k);
            yield return null;
        }

        rect.localScale = стартScale;
        текстЗолото.color = цветОбычный;
        импульсКорутина = null;
    }

    private void ПодогнатьШирину()
    {
        if (текстЗолото == null)
            return;

        RectTransform rect = текстЗолото.rectTransform;
        rect.sizeDelta = new Vector2(текстЗолото.preferredWidth, rect.sizeDelta.y);
    }
}