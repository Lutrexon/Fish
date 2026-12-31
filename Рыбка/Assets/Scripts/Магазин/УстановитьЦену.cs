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
    [Tooltip("Добавочная сумма при достижении полного значения характеристики. Для заданной шкалы установите 8.5: при характеристике 100 предмет за 1 золото даст +8.5 золота.")]
    [Min(0f)]
    public float максимальныйБонусЗолота = 8.5f;
    [Tooltip("Значение характеристики, на котором достигается максимальный бонус. Для заданной шкалы установите 100.")]
    [Min(0.01f)]
    public float насыщениеБонуса = 100f;

    [Header("Расположение всплывающих подписей")]
    [Tooltip("Зазор между основной ценой и зелёной добавочной суммой, в единицах UI.")]
    [Min(0f)]
    public float отступДобавочнойСуммыОтОсновнойЦены = 24f;
    [Tooltip("Горизонтальный зазор между зелёной добавочной суммой и жёлтым множителем, в единицах UI.")]
    [Min(0f)]
    public float отступМножителяОтДобавочнойСуммы = 24f;
    [Tooltip("Насколько выше основной цены поднимается общий контейнер зелёной суммы и жёлтого множителя.")]
    public float подъёмКонтейнераВсплывающихПодписей = 20f;

    public СохранитьЦену сохранитьЦ;

    private Coroutine импульсКорутина;
    private readonly Queue<ЗапросНачисления> очередьНачислений = new Queue<ЗапросНачисления>();
    private bool очередьОбрабатывается;
    private float ожидающееСписание;

    public float ДоступноеЗолото => Mathf.Max(0f, золото - ожидающееСписание);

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
        if (прибавить)
            ПоставитьВОчередь(сумма, true, 0f);
        else
            ПопробоватьСписатьЗолото(сумма);
    }

    // Списание резервируется сразу, а не после завершения визуальной анимации.
    // Поэтому несколько покупок подряд не могут потратить один и тот же баланс.
    public bool ПопробоватьСписатьЗолото(float сумма)
    {
        if (сумма <= 0f)
            return true;

        if (ДоступноеЗолото + 0.0001f < сумма)
            return false;

        ожидающееСписание += сумма;
        ПоставитьВОчередь(сумма, false, 0f);
        return true;
    }

    // Продажа предмета с учётом характеристики МножительЗолота.
    public void ПолучитьЗолотоСМножителем(float базоваяСумма, float значениеХарактеристики)
    {
        // Заданная игровая шкала бонуса на каждые 25 пунктов характеристики:
        // 0 -> 0%, 25 -> 2.5, 50 -> 3, 75 -> 5, 100 -> 8.5.
        // Между опорными точками значение плавно интерполируется линейно.
        // Максимальный бонус и насыщение задают масштаб и верхнюю границу шкалы.
        float максимум = Mathf.Max(0f, максимальныйБонусЗолота);
        float насыщение = Mathf.Max(0.01f, насыщениеБонуса);
        float прогресс = Mathf.Clamp01(Mathf.Max(0f, значениеХарактеристики) / насыщение);

        float доляМаксимума;
        if (прогресс <= 0.25f)
            доляМаксимума = Mathf.Lerp(0f, 2.5f / 8.5f, прогресс / 0.25f);
        else if (прогресс <= 0.5f)
            доляМаксимума = Mathf.Lerp(2.5f / 8.5f, 3f / 8.5f, (прогресс - 0.25f) / 0.25f);
        else if (прогресс <= 0.75f)
            доляМаксимума = Mathf.Lerp(3f / 8.5f, 5f / 8.5f, (прогресс - 0.5f) / 0.25f);
        else
            доляМаксимума = Mathf.Lerp(5f / 8.5f, 1f, (прогресс - 0.75f) / 0.25f);

        float процентБонуса = максимум * доляМаксимума;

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
            // Короткое окно сбора: если игрок быстро нажал продажу/покупку ещё раз,
            // обе операции попадут в один пакет до начала анимации.
            if (паузаПередАнимацией > 0f)
                yield return new WaitForSecondsRealtime(паузаПередАнимацией);

            // Объединяем все одинаковые по направлению операции,
            // накопившиеся за короткое окно сбора или предыдущую анимацию.
            ЗапросНачисления первый = очередьНачислений.Dequeue();
            float общаяСумма = первый.сумма;
            float общаяБонуснаяДоля = первый.сумма * первый.процентБонуса;
            int количествоОпераций = 1;

            while (очередьНачислений.Count > 0
                && очередьНачислений.Peek().прибавить == первый.прибавить)
            {
                ЗапросНачисления следующий = очередьНачислений.Dequeue();
                общаяСумма += следующий.сумма;
                общаяБонуснаяДоля += следующий.сумма * следующий.процентБонуса;
                количествоОпераций++;
            }

            ЗапросНачисления объединённый = new ЗапросНачисления
            {
                сумма = общаяСумма,
                прибавить = первый.прибавить,
                процентБонуса = общаяСумма > 0f
                    ? общаяБонуснаяДоля / общаяСумма
                    : 0f
            };

            yield return StartCoroutine(АнимацияНачисления(объединённый, количествоОпераций));
        }

        очередьОбрабатывается = false;
    }

    private IEnumerator АнимацияНачисления(ЗапросНачисления запрос, int количествоОпераций = 1)
    {
        float начальноеЗолото = золото;
        float базовоеИзменение = запрос.прибавить ? запрос.сумма : -запрос.сумма;
        float золотоПослеБазы = начальноеЗолото + базовоеИзменение;
        float бонуснаяСумма = запрос.прибавить ? запрос.сумма * запрос.процентБонуса : 0f;
        // Чем больше операций объединилось, тем быстрее прокручиваем общий итог.
        float ускорениеСерии = 1f + Mathf.Sqrt(Mathf.Max(0, количествоОпераций - 1)) * 0.75f;
        float длительностьЭтапа = Mathf.Clamp(
            0.95f / (Mathf.Max(0.25f, скоростьАнимации) * ускорениеСерии),
            0.14f, 0.95f);

        RectTransform контейнерВсплывающихПодписей = СоздатьКонтейнерВсплывающихПодписей();

        TMP_Text текстБазовойСуммы = СоздатьВсплывающийТекст(
            запрос.сумма, запрос.прибавить, false, 1f,
            out GameObject объектБазовойСуммы, контейнерВсплывающихПодписей);
        ПодготовитьВсплывающийЭлемент(объектБазовойСуммы, текстБазовойСуммы);
        РазместитьДобавочнуюСуммуВКонтейнере(объектБазовойСуммы, контейнерВсплывающихПодписей);

        Coroutine появлениеБазовойСуммы = объектБазовойСуммы != null
            ? StartCoroutine(АнимироватьПоявлениеВсплывающегоЭлемента(объектБазовойСуммы, текстБазовойСуммы))
            : null;

        yield return StartCoroutine(АнимироватьСчётчик(
            начальноеЗолото, золотоПослеБазы, длительностьЭтапа,
            объектБазовойСуммы, null));
        if (появлениеБазовойСуммы != null)
            yield return появлениеБазовойСуммы;

        золото = золотоПослеБазы;
        if (!запрос.прибавить)
            ожидающееСписание = Mathf.Max(0f, ожидающееСписание - запрос.сумма);

        GameObject объектМножителя = null;
        TMP_Text текстМножителя = null;
        Coroutine появлениеМножителя = null;

        if (бонуснаяСумма > 0.001f)
        {
            if (количествоОпераций <= 1)
                yield return new WaitForSecondsRealtime(0.18f);
            float итоговоеЗолото = золотоПослеБазы + бонуснаяСумма;
            float коэффициент = 1f + запрос.процентБонуса;

            текстМножителя = СоздатьВсплывающийТекст(
                бонуснаяСумма, true, true, коэффициент,
                out объектМножителя, контейнерВсплывающихПодписей);
            ПодготовитьВсплывающийЭлемент(объектМножителя, текстМножителя);
            РазместитьМножительВКонтейнере(объектБазовойСуммы, объектМножителя);

            появлениеМножителя = объектМножителя != null
                ? StartCoroutine(АнимироватьПоявлениеВсплывающегоЭлемента(объектМножителя, текстМножителя))
                : null;

            yield return StartCoroutine(АнимироватьСчётчик(
                золотоПослеБазы, итоговоеЗолото, длительностьЭтапа,
                объектБазовойСуммы, объектМножителя));
            if (появлениеМножителя != null)
                yield return появлениеМножителя;

            золото = итоговоеЗолото;
        }

        // Зелёная сумма остаётся видимой, пока появляется жёлтый множитель.
        // Затем обе подписи исчезают одновременно.
        yield return new WaitForSecondsRealtime(
            количествоОпераций > 1 ? 0.12f : 0.55f);

        Coroutine исчезновениеБазовойСуммы = объектБазовойСуммы != null
            ? StartCoroutine(АнимироватьИсчезновениеВсплывающегоЭлемента(объектБазовойСуммы, текстБазовойСуммы))
            : null;
        Coroutine исчезновениеМножителя = объектМножителя != null
            ? StartCoroutine(АнимироватьИсчезновениеВсплывающегоЭлемента(объектМножителя, текстМножителя))
            : null;

        if (исчезновениеБазовойСуммы != null)
            yield return исчезновениеБазовойСуммы;
        if (исчезновениеМножителя != null)
            yield return исчезновениеМножителя;

        if (контейнерВсплывающихПодписей != null)
            Destroy(контейнерВсплывающихПодписей.gameObject);

        if (текстЗолото != null)
        {
            текстЗолото.text = ФорматЗолота(золото);
            ПодогнатьШирину();
            текстЗолото.rectTransform.localScale = Vector3.one;
        }

        if (сохранитьЦ != null)
            сохранитьЦ.СохранитьЗолото();
    }

    private RectTransform СоздатьКонтейнерВсплывающихПодписей()
    {
        if (контейнерЗолота == null || текстЗолото == null)
            return null;

        Canvas canvas = контейнерЗолота.GetComponentInParent<Canvas>();
        if (canvas == null)
            return null;

        GameObject объектКонтейнера = new GameObject(
            "КонтейнерВсплывающихПодписей", typeof(RectTransform));
        RectTransform rectКонтейнера = объектКонтейнера.GetComponent<RectTransform>();
        rectКонтейнера.SetParent(canvas.transform, false);

        Vector3[] углыОсновнойЦены = new Vector3[4];
        текстЗолото.rectTransform.GetWorldCorners(углыОсновнойЦены);
        Vector3 центрОсновнойЦены = (углыОсновнойЦены[0] + углыОсновнойЦены[1]
            + углыОсновнойЦены[2] + углыОсновнойЦены[3]) * 0.25f;

        Vector3 позицияКонтейнера = canvas.transform.InverseTransformPoint(центрОсновнойЦены);
        позицияКонтейнера.y += подъёмКонтейнераВсплывающихПодписей;
        rectКонтейнера.localPosition = позицияКонтейнера;
        rectКонтейнера.localRotation = Quaternion.identity;
        rectКонтейнера.localScale = Vector3.one;

        return rectКонтейнера;
    }

    private void РазместитьДобавочнуюСуммуВКонтейнере(GameObject объект, RectTransform контейнер)
    {
        if (объект == null || контейнер == null || текстЗолото == null)
            return;

        RectTransform rect = объект.GetComponent<RectTransform>();
        if (rect == null)
            return;

        Vector3[] углы = new Vector3[4];
        текстЗолото.rectTransform.GetWorldCorners(углы);
        Vector3 праваяСередина = (углы[2] + углы[3]) * 0.5f;
        float правыйКрайВКонтейнере = контейнер.InverseTransformPoint(праваяСередина).x;

        // Оба элемента имеют общего родителя-контейнер, поэтому подъём
        // применяется ко всей группе и не зависит от анимации масштаба.
        Vector3 позиция = rect.localPosition;
        позиция.x = правыйКрайВКонтейнере + отступДобавочнойСуммыОтОсновнойЦены
            + rect.rect.width * rect.pivot.x;
        позиция.y = 0f;
        rect.localPosition = позиция;
    }

    private void РазместитьМножительВКонтейнере(GameObject объектСуммы, GameObject объектМножителя)
    {
        if (объектСуммы == null || объектМножителя == null)
            return;

        RectTransform rectСуммы = объектСуммы.GetComponent<RectTransform>();
        RectTransform rectМножителя = объектМножителя.GetComponent<RectTransform>();
        if (rectСуммы == null || rectМножителя == null || rectСуммы.parent != rectМножителя.parent)
            return;

        Vector3[] углыСуммы = new Vector3[4];
        rectСуммы.GetWorldCorners(углыСуммы);
        Vector3 праваяСередина = (углыСуммы[2] + углыСуммы[3]) * 0.5f;
        float правыйКрайВКонтейнере = rectСуммы.parent.InverseTransformPoint(праваяСередина).x;

        Vector3 позиция = rectМножителя.localPosition;
        позиция.x = правыйКрайВКонтейнере + отступМножителяОтДобавочнойСуммы
            + rectМножителя.rect.width * rectМножителя.pivot.x;
        позиция.y = 0f;
        rectМножителя.localPosition = позиция;
    }

    private void ПодготовитьВсплывающийЭлемент(GameObject объект, TMP_Text текст)
    {
        if (объект == null) return;
        RectTransform rect = объект.GetComponent<RectTransform>();
        if (rect == null) return;

        Transform родитель = rect.parent;
        Vector3 позицияБаланса = родитель != null && текстЗолото != null
            ? родитель.InverseTransformPoint(текстЗолото.rectTransform.position)
            : rect.localPosition;
        rect.localPosition = позицияБаланса + new Vector3(138f, 12f, 0f);
        rect.localScale = Vector3.one * 0.62f;

        if (текст != null)
        {
            Color цвет = текст.color;
            цвет.a = 0f;
            текст.color = цвет;
        }
    }

    private IEnumerator АнимироватьПоявлениеВсплывающегоЭлемента(GameObject объект, TMP_Text текст)
    {
        if (объект == null) yield break;
        RectTransform rect = объект.GetComponent<RectTransform>();
        if (rect == null) yield break;

        const float длительностьПоявления = 0.42f;
        float время = 0f;
        Color исходныйЦвет = текст != null ? текст.color : Color.white;

        while (время < длительностьПоявления)
        {
            время += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(время / длительностьПоявления);
            float отклик = 1f - Mathf.Exp(-7f * t) * Mathf.Cos(11f * t);
            rect.localScale = Vector3.one * (0.62f + 0.38f * отклик);

            if (текст != null)
            {
                Color цвет = исходныйЦвет;
                цвет.a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.8f));
                текст.color = цвет;
            }
            yield return null;
        }

        rect.localScale = Vector3.one;
        if (текст != null)
        {
            Color цвет = исходныйЦвет;
            цвет.a = 1f;
            текст.color = цвет;
        }
    }

    private TMP_Text СоздатьВсплывающийТекст(
        float сумма,
        bool прибавить,
        bool этоМножитель,
        float коэффициент,
        out GameObject объект,
        Transform родительВсплывающегоЭлемента = null)
    {
        объект = null;
        if (префабЗолото == null || контейнерЗолота == null)
            return null;

        // Не создаём всплывающие подписи внутри контейнера цены:
        // он и его родитель "наша цена" используют LayoutGroup,
        // который каждый кадр перезаписывает localPosition дочерних элементов.
        // Canvas — общий родитель вне этих LayoutGroup, поэтому ручное
        // позиционирование зелёной суммы и жёлтого множителя сохраняется.
        Canvas canvas = контейнерЗолота.GetComponentInParent<Canvas>();
        Transform родительВсплывающихЭлементов = родительВсплывающегоЭлемента != null
            ? родительВсплывающегоЭлемента
            : canvas != null
                ? canvas.transform
                : контейнерЗолота.parent != null && контейнерЗолота.parent.parent != null
                    ? контейнерЗолота.parent.parent
                    : контейнерЗолота;

        объект = Instantiate(префабЗолото, родительВсплывающихЭлементов);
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

        // Обновляем геометрию TMP до чтения preferredWidth, чтобы ширина
        // RectTransform соответствовала именно новой строке (например, ×1.05).
        текст.ForceMeshUpdate();
        RectTransform текстовыйRect = текст.GetComponent<RectTransform>();
        if (текстовыйRect != null)
            текстовыйRect.sizeDelta = new Vector2(текст.preferredWidth, текстовыйRect.sizeDelta.y);

        return текст;
    }

    private IEnumerator АнимироватьИсчезновениеВсплывающегоЭлемента(GameObject объект, TMP_Text текст)
    {
        if (объект == null) yield break;
        RectTransform rect = объект.GetComponent<RectTransform>();
        if (rect == null)
        {
            Destroy(объект);
            yield break;
        }

        const float длительностьИсчезновения = 0.34f;
        float время = 0f;
        Color исходныйЦвет = текст != null ? текст.color : Color.white;

        while (время < длительностьИсчезновения)
        {
            время += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(время / длительностьИсчезновения);
            float плавность = t * t * (3f - 2f * t);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.9f, плавность);
            if (текст != null)
            {
                Color цвет = исходныйЦвет;
                цвет.a = 1f - плавность;
                текст.color = цвет;
            }
            yield return null;
        }
        Destroy(объект);
    }

    private IEnumerator АнимироватьСчётчик(
        float от,
        float до,
        float длительностьАнимации,
        GameObject объектДобавочнойСуммы = null,
        GameObject объектМножителя = null)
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

                // По мере изменения основной суммы TMP меняет её фактическую ширину.
                // Каждый кадр привязываем зелёную сумму к новому правому краю,
                // а жёлтый множитель — к правому краю зелёной суммы.
                if (объектДобавочнойСуммы != null)
                {
                    RectTransform контейнер = объектДобавочнойСуммы.transform.parent as RectTransform;
                    РазместитьДобавочнуюСуммуВКонтейнере(объектДобавочнойСуммы, контейнер);
                    if (объектМножителя != null)
                        РазместитьМножительВКонтейнере(объектДобавочнойСуммы, объектМножителя);
                }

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

        // Принудительно пересчитываем геометрию TMP после смены строки,
        // иначе preferredWidth может вернуть ширину предыдущего значения.
        текстЗолото.ForceMeshUpdate();
        RectTransform rect = текстЗолото.rectTransform;
        rect.sizeDelta = new Vector2(текстЗолото.preferredWidth, rect.sizeDelta.y);
    }
}