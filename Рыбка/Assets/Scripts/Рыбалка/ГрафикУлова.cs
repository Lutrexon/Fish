using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Построение и очистка графика стоимости улова.</summary>
public sealed class ГрафикУлова : MonoBehaviour
{
    [Header("Ссылки графика")]
    public Transform графикParent;
    public GameObject префабТочки;

    [Header("Параметры графика")]
    [Min(2)] public int количествоТочек = 20;
    public Color красный;
    public Color золотой;
    public Color зелёный;

    [Header("Подписи минимального и максимального значений")]
    [SerializeField] private string текстМаксимумаСлева = "MAX";
    [SerializeField] private string текстМинимумаСлева = "0";
    [SerializeField] private string текстМаксимумаСправа = "MAX";
    [SerializeField, Min(1f)] private float размерШрифтаПодписей = 14f;
    [SerializeField] private Vector2 позицияМаксимумаСлева = new Vector2(34f, 380f);
    [SerializeField] private Vector2 позицияМинимумаСлева = new Vector2(30f, 14f);
    [SerializeField] private Vector2 позицияМаксимумаСправа = new Vector2(475f, 18f);
    [SerializeField] private Vector2 размерОбластиПодписей = new Vector2(76f, 28f);

    [Header("Жёлтая линейка и оси")]
    [SerializeField] private Vector2 позицияВертикальнойОси = new Vector2(0f, 204f);
    [SerializeField, Min(1f)] private float длинаВертикальнойОси = 412f;
    [SerializeField, Min(0.1f)] private float толщинаВертикальнойОси = 3f;
    [SerializeField] private Vector2 позицияГоризонтальнойОси = new Vector2(255f, 0f);
    [SerializeField, Min(1f)] private float длинаГоризонтальнойОси = 510f;
    [SerializeField, Min(0.1f)] private float толщинаГоризонтальнойОси = 3f;

    [Header("Шрифт подписей")]
    public TMP_Text названиеUI;

    [Header("Предпросмотр настройки графика в Play Mode")]
    [SerializeField] private bool предпросмотрНастроекВPlayMode;
    [SerializeField, Range(0.05f, 3f)] private float высотаКраснойЛинииПредпросмотра = 0.88f;
    [SerializeField, Range(0.1f, 2f)] private float минимальнаяВидимаяДлинаКраснойЛинии = 1f;
    [SerializeField, Range(0.05f, 0.98f)] private float высотаЗелёнойЛинииПредпросмотра = 0.78f;
    [SerializeField, Min(0.1f)] private float толщинаКраснойЛинии = 5f;
    [SerializeField, Min(0.1f)] private float толщинаЗелёнойЛинии = 6f;

    // Последние реальные данные и снимок настроек для живого предпросмотра.
    [System.NonSerialized] private Предмет последнийПредмет;
    [System.NonSerialized] private float последняяЦена;
    [System.NonSerialized] private float последнийВес;
    [System.NonSerialized] private bool естьПоследниеДанные;
    [System.NonSerialized] private int последнийХэшНастроек;
    [System.NonSerialized] private bool предпросмотрНарисован;

    private void Update()
    {
        if (!Application.isPlaying || графикParent == null || префабТочки == null)
            return;

        if (!предпросмотрНастроекВPlayMode)
        {
            // При выключении предпросмотра возвращаем реальный график последнего улова.
            if (предпросмотрНарисован)
            {
                if (естьПоследниеДанные)
                    Обновить(последнийПредмет, последняяЦена, последнийВес);
                else
                    Очистить();
            }
            return;
        }

        int хэш = ПолучитьХэшНастроек();
        if (!предпросмотрНарисован || хэш != последнийХэшНастроек)
            НарисоватьПредпросмотрНастроек(хэш);
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        предпросмотрНарисован = false;
    }

    private int ПолучитьХэшНастроек()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + количествоТочек;
            hash = hash * 31 + размерШрифтаПодписей.GetHashCode();
            hash = hash * 31 + позицияМаксимумаСлева.GetHashCode();
            hash = hash * 31 + позицияМинимумаСлева.GetHashCode();
            hash = hash * 31 + позицияМаксимумаСправа.GetHashCode();
            hash = hash * 31 + размерОбластиПодписей.GetHashCode();
            hash = hash * 31 + позицияВертикальнойОси.GetHashCode();
            hash = hash * 31 + длинаВертикальнойОси.GetHashCode();
            hash = hash * 31 + толщинаВертикальнойОси.GetHashCode();
            hash = hash * 31 + позицияГоризонтальнойОси.GetHashCode();
            hash = hash * 31 + длинаГоризонтальнойОси.GetHashCode();
            hash = hash * 31 + толщинаГоризонтальнойОси.GetHashCode();
            hash = hash * 31 + высотаКраснойЛинииПредпросмотра.GetHashCode();
            hash = hash * 31 + минимальнаяВидимаяДлинаКраснойЛинии.GetHashCode();
            hash = hash * 31 + высотаЗелёнойЛинииПредпросмотра.GetHashCode();
            hash = hash * 31 + толщинаКраснойЛинии.GetHashCode();
            hash = hash * 31 + толщинаЗелёнойЛинии.GetHashCode();
            hash = hash * 31 + (текстМаксимумаСлева ?? "").GetHashCode();
            hash = hash * 31 + (текстМинимумаСлева ?? "").GetHashCode();
            hash = hash * 31 + (текстМаксимумаСправа ?? "").GetHashCode();
            hash = hash * 31 + красный.GetHashCode();
            hash = hash * 31 + золотой.GetHashCode();
            hash = hash * 31 + зелёный.GetHashCode();
            return hash;
        }
    }

    private void НарисоватьПредпросмотрНастроек(int хэш)
    {
        Очистить();
        if (графикParent == null || префабТочки == null)
            return;

        НарисоватьСеткуГрафика();

        // Высота зелёной линии задаётся независимо в координатах графика.
        // Если она выше красной границы, ограничиваем её самой красной линией.
        НарисоватьОтрезок(Vector2.zero, new Vector2(510f, 0f), золотой, 3.5f, false);
        Color верхняяГраница = Color.Lerp(красный, new Color(1f, 0.16f, 0.08f, 1f), 0.4f);
        верхняяГраница.a = 1f;
        Vector2 конецКрасной = ПолучитьКонецКраснойЛинии();
        НарисоватьЛоманую(конецКрасной, верхняяГраница, толщинаКраснойЛинии, false, false);

        Vector2 конецЗелёной = ПолучитьКонецЗелёнойЛинии(конецКрасной, высотаЗелёнойЛинииПредпросмотра);
        Color цветЛинии = Color.Lerp(зелёный, new Color(0.58f, 1f, 0.12f, 1f), 0.4f);
        цветЛинии.a = 1f;
        НарисоватьЛоманую(конецЗелёной, цветЛинии, толщинаЗелёнойЛинии, false, false);

        последнийХэшНастроек = хэш;
        предпросмотрНарисован = true;
    }

    public void Обновить(Предмет item, float цена, float вес)
    {
        последнийПредмет = item;
        последняяЦена = цена;
        последнийВес = вес;
        естьПоследниеДанные = item != null;

        Очистить();
        предпросмотрНарисован = false;
        if (графикParent == null || префабТочки == null || item == null) return;
        НарисоватьСеткуГрафика();
        if (item.вид != Вид.Рыба && !item.Рыба) return;
        НарисоватьЛиниюМинСтоимость();
        НарисоватьЛиниюМаксСтоимость();
        НарисоватьЛиниюЦенаПредмета(вес, item);
    }

    public void Очистить()
    {
        предпросмотрНарисован = false;
        if (графикParent == null) return;
        for (int i = графикParent.childCount - 1; i >= 0; i--)
            Object.Destroy(графикParent.GetChild(i).gameObject);
    }

private void НарисоватьЛиниюМинСтоимость()
    {
        НарисоватьОтрезок(Vector2.zero, new Vector2(510f, 0f), золотой, 3.5f, false);
    }

private Vector2 ПолучитьКонецКраснойЛинии()
    {
        float крутизна = Mathf.Max(0.05f, высотаКраснойЛинииПредпросмотра);
        float y = Mathf.Min(400f, крутизна * 400f);
        float x = Mathf.Min(510f, 510f / крутизна);
        Vector2 конец = new Vector2(x, y);

        // Обрезаем именно кончик вдоль красной линии, не меняя её угол.
        return конец * Mathf.Clamp(минимальнаяВидимаяДлинаКраснойЛинии, 0.1f, 2f);
    }

    private Vector2 ПолучитьКонецЗелёнойЛинии(Vector2 конецКрасной, float доляПоворота)
    {
        float уголКрасной = Mathf.Atan2(конецКрасной.y, конецКрасной.x);
        float уголЗелёной = Mathf.Lerp(0f, уголКрасной, Mathf.Clamp01(доляПоворота));
        float длина = конецКрасной.magnitude;
        return new Vector2(Mathf.Cos(уголЗелёной), Mathf.Sin(уголЗелёной)) * длина;
    }

    private void НарисоватьЛиниюМаксСтоимость()
    {
        Color верхняяГраница = Color.Lerp(красный, new Color(1f, 0.16f, 0.08f, 1f), 0.4f);
        верхняяГраница.a = 1f;
        НарисоватьЛоманую(ПолучитьКонецКраснойЛинии(), верхняяГраница, толщинаКраснойЛинии, false, false);
    }

private void НарисоватьЛиниюЦенаПредмета(float вес, Предмет item)
    {
        // Реальный улов рассчитывается по диапазону веса конкретной рыбы,
        // а не по стоимости. 98 при диапазоне 60–100 даёт 95% пути к красной границе.
        float tВес = Mathf.InverseLerp(item.МинВес, item.МаксВес, вес);
        // Настройка высоты зелёной линии предпросмотра не ограничивает реальный улов.
        float доляПоворота = Mathf.Clamp01(tВес);
        Vector2 конецЗелёной = ПолучитьКонецЗелёнойЛинии(ПолучитьКонецКраснойЛинии(), доляПоворота);
        Color цветЛинии = Color.Lerp(зелёный, new Color(0.58f, 1f, 0.12f, 1f), 0.4f);
        цветЛинии.a = 1f;
        НарисоватьЛоманую(конецЗелёной, цветЛинии, толщинаЗелёнойЛинии, false, false);
    }

private void СоздатьТочку(float x, float y, Color color)
    {
        GameObject точка = Object.Instantiate(префабТочки, графикParent);
        точка.name = "Узел графика";
        RectTransform rt = точка.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(8f, 8f);
        rt.localScale = Vector3.one;

        Image img = точка.GetComponent<Image>();
        if (img != null)
        {
            img.color = color;
            img.raycastTarget = false;
        }
    }

private void НарисоватьСеткуГрафика()
    {
        if (графикParent == null || префабТочки == null)
            return;

        Color сетка = new Color(0.18f, 0.39f, 0.37f, 0.32f);
        for (int i = 1; i < 5; i++)
        {
            float y = i * 80f;
            СоздатьПолосу(new Vector2(255f, y), new Vector2(510f, 2f), 0f, сетка);
        }
        for (int i = 1; i < 6; i++)
        {
            float x = i * 85f;
            СоздатьПолосу(new Vector2(x, 200f), new Vector2(2f, 400f), 0f, сетка);
        }

        Color оси = new Color(0.91f, 0.73f, 0.35f, 0.95f);
        СоздатьПолосу(позицияГоризонтальнойОси,
            new Vector2(длинаГоризонтальнойОси, толщинаГоризонтальнойОси), 0f, оси);
        // Длина и положение вертикальной линейки настраиваются отдельно в Inspector.
        СоздатьПолосу(позицияВертикальнойОси,
            new Vector2(толщинаВертикальнойОси, длинаВертикальнойОси), 0f, оси);

        for (int i = 1; i <= 5; i++)
        {
            float x = i * 85f;
            СоздатьПолосу(new Vector2(x, 5f), new Vector2(2f, 10f), 0f, оси);
        }
        for (int i = 1; i <= 4; i++)
        {
            float y = i * 80f;
            СоздатьПолосу(new Vector2(5f, y), new Vector2(10f, 2f), 0f, оси);
        }

        // Тексты и позиции подписей настраиваются независимо друг от друга.
        СоздатьПодписьГрафика(текстМаксимумаСлева, позицияМаксимумаСлева, TextAlignmentOptions.Left);
        СоздатьПодписьГрафика(текстМинимумаСлева, позицияМинимумаСлева, TextAlignmentOptions.Left);
        СоздатьПодписьГрафика(текстМаксимумаСправа, позицияМаксимумаСправа, TextAlignmentOptions.Right);
    }

private void СоздатьПолосу(Vector2 позиция, Vector2 размер, float угол, Color цвет)
    {
        GameObject объект = Object.Instantiate(префабТочки, графикParent);
        объект.name = "Декор графика";
        RectTransform rect = объект.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = позиция;
        rect.sizeDelta = размер;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.Euler(0f, 0f, угол);

        Image image = объект.GetComponent<Image>();
        if (image != null)
        {
            image.color = цвет;
            image.raycastTarget = false;
        }
    }

private void СоздатьПодписьГрафика(string текст, Vector2 позиция, TextAlignmentOptions выравнивание)
    {
        GameObject объект = new GameObject("Подпись шкалы", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        объект.transform.SetParent(графикParent, false);

        RectTransform rect = объект.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = позиция;
        rect.sizeDelta = размерОбластиПодписей;

        TMP_Text label = объект.GetComponent<TMP_Text>();
        label.font = названиеUI != null ? названиеUI.font : null;
        label.text = текст;
        label.fontSize = размерШрифтаПодписей;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Overflow;
        label.color = new Color(0.91f, 0.77f, 0.48f, 1f);
        label.alignment = выравнивание;
        label.raycastTarget = false;
    }

private void НарисоватьОтрезок(Vector2 начало, Vector2 конец, Color цвет, float толщина, bool свечение)
    {
        Vector2 направление = конец - начало;
        float длина = направление.magnitude;
        if (длина <= 0.01f)
            return;

        float угол = Mathf.Atan2(направление.y, направление.x) * Mathf.Rad2Deg;
        Vector2 центр = (начало + конец) * 0.5f;

        // Небольшое перекрытие соседних сегментов убирает щели на изломах.
        float длинаСПерекрытием = длина + 2f;
        Color подложка = new Color(0.025f, 0.045f, 0.035f, 0.96f);
        СоздатьПолосу(центр, new Vector2(длинаСПерекрытием, толщина + 3f), угол, подложка);

        if (свечение)
        {
            Color glow = цвет;
            glow.a = 0.22f;
            СоздатьПолосу(центр, new Vector2(длинаСПерекрытием, толщина * 2.5f), угол, glow);
        }

        СоздатьПолосу(центр, new Vector2(длинаСПерекрытием, толщина), угол, цвет);
    }

private void НарисоватьЛоманую(float конечнаяВысота, Color цвет, float толщина, bool свечение, bool узлы)
    {
        НарисоватьЛоманую(new Vector2(510f, конечнаяВысота), цвет, толщина, свечение, узлы);
    }

    private void НарисоватьЛоманую(Vector2 конец, Color цвет, float толщина, bool свечение, bool узлы)
    {
        int count = Mathf.Max(2, количествоТочек);
        Vector2[] точки = new Vector2[count + 1];

        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            точки[i] = Vector2.Lerp(Vector2.zero, конец, t);
        }

        // Сначала рисуем подложки всех сегментов. Иначе подложка следующего
        // сегмента может перекрыть цветную часть предыдущего на стыке.
        Color подложка = new Color(0.025f, 0.045f, 0.035f, 0.96f);
        for (int i = 1; i <= count; i++)
            НарисоватьСлойОтрезка(точки[i - 1], точки[i], подложка, толщина + 3f);

        // Затем свечение всей линии, чтобы оно не перекрывало уже готовые сегменты.
        if (свечение)
        {
            Color glow = цвет;
            glow.a = 0.22f;
            for (int i = 1; i <= count; i++)
                НарисоватьСлойОтрезка(точки[i - 1], точки[i], glow, толщина * 2.5f);
        }

        // Цветные сегменты всегда находятся поверх подложек и свечения.
        for (int i = 1; i <= count; i++)
            НарисоватьСлойОтрезка(точки[i - 1], точки[i], цвет, толщина);

        if (узлы)
        {
            for (int i = 0; i <= count; i++)
            {
                if (i % 4 == 0 || i == count)
                    СоздатьТочку(точки[i].x, точки[i].y, цвет);
            }
        }
    }

    private void НарисоватьСлойОтрезка(Vector2 начало, Vector2 конец, Color цвет, float толщина)
    {
        Vector2 направление = конец - начало;
        float длина = направление.magnitude;
        if (длина <= 0.01f)
            return;

        float угол = Mathf.Atan2(направление.y, направление.x) * Mathf.Rad2Deg;
        Vector2 центр = (начало + конец) * 0.5f;
        СоздатьПолосу(центр, new Vector2(длина + 2f, толщина), угол, цвет);
    }
}