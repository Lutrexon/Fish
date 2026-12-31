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

        // Элемент остаётся справа от баланса. Он не летит в сам счётчик,
        // поэтому цифры визуально не сливаются друг с другом.
        Transform родитель = rect.parent;
        Vector3 позицияБаланса = родитель != null && текстЗолото != null
            ? родитель.InverseTransformPoint(текстЗолото.rectTransform.position)
            : rect.localPosition;

        Vector3 позицияПоказа = позицияБаланса + new Vector3(138f, 12f, 0f);
        Vector3 начальнаяПозиция = позицияПоказа + new Vector3(28f, -5f, 0f);
        rect.localPosition = начальнаяПозиция;
        rect.localScale = Vector3.one * 0.82f;

        Color исходныйЦвет = текст != null ? текст.color : Color.white;
        float время = 0f;

        // Три понятные фазы: мягкое появление, короткая пауза, растворение.
        const float конецПоявления = 0.24f;
        const float началоИсчезновения = 0.66f;

        while (время < длительностьАнимации)
        {
            время += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(время / длительностьАнимации);

            Vector3 позиция;
            float масштаб;
            float альфа;

            if (t < конецПоявления)
            {
                float фаза = t / конецПоявления;
                float плавность = 1f - Mathf.Pow(1f - фаза, 3f);

                позиция = Vector3.LerpUnclamped(начальнаяПозиция, позицияПоказа, плавность);
                // Один небольшой упругий отклик вместо нескольких резких колебаний.
                float подпружинивание = Mathf.Sin(фаза * Mathf.PI) * 0.045f;
                масштаб = Mathf.Lerp(0.82f, 1f, плавность) + подпружинивание;
                альфа = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(фаза * 1.35f));
            }
            else if (t < началоИсчезновения)
            {
                float фаза = (t - конецПоявления) / (началоИсчезновения - конецПоявления);
                float плавность = фаза * фаза * (3f - 2f * фаза);

                // Во время паузы подпись едва заметно приподнимается.
                позиция = позицияПоказа + Vector3.up * (4f * плавность);
                масштаб = 1f;
                альфа = 1f;
            }
            else
            {
                float фаза = (t - началоИсчезновения) / (1f - началоИсчезновения);
                float плавность = фаза * фаза * (3f - 2f * фаза);

                позиция = позицияПоказа + Vector3.up * (4f + 13f * плавность);
                масштаб = Mathf.Lerp(1f, 0.9f, плавность);
                альфа = 1f - плавность;
            }

            rect.localPosition = позиция;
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

                // Счётчик слегка реагирует на начисление, но не подпрыгивает резко.
                float импульс = 1f + Mathf.Sin(t * Mathf.PI) * 0.035f;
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