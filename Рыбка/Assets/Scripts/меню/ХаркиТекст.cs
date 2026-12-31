using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Serializable]
public class ПоказательХарактеристикиUI
{
    [Tooltip("Имя поля в компоненте Характеристики. Например: Привлекательность, Мастерство или новое публичное поле.")]
    public string полеДанных;

    [Tooltip("Категория, в которой отображается показатель.")]
    public КатегорияПоказателяUI категория = КатегорияПоказателяUI.Персонаж;

    [Tooltip("TMP-текст, который показывает текущее значение.")]
    public TMP_Text текстЗначения;

    [Tooltip("Необязательный Slider. Оставь пустым для показателей без шкалы, например МультиКрюк.")]
    public Slider слайдер;

    [Tooltip("Минимальное значение шкалы для нормализации.")]
    public float минимум = 0f;

    [Tooltip("Максимальное значение шкалы для нормализации.")]
    public float максимум = 100f;

    [Tooltip("Формат текста. Например: {0:0}% или Ур. {0:0.#}")]
    public string форматЗначения = "{0:0}%";

    [Tooltip("Уменьшать размер шрифта, если значение занимает много символов.")]
    public bool уменьшатьШрифтПриДлинномЗначении = true;

    [Min(1)] public int длинаДляКомпактногоШрифта = 4;
    [Min(1f)] public float обычныйРазмерШрифта = 12.5f;
    [Min(1f)] public float компактныйРазмерШрифта = 10f;

    [NonSerialized] private string закэшированноеИмяПоля;
    [NonSerialized] private FieldInfo закэшированноеПоле;
    [NonSerialized] private PropertyInfo закэшированноеСвойство;
    [NonSerialized] private bool предупреждениеОПоле;

    public bool ПопробоватьПолучитьЗначение(Характеристики источник, out float значение)
    {
        значение = 0f;
        if (источник == null || string.IsNullOrWhiteSpace(полеДанных))
            return false;

        if (!string.Equals(закэшированноеИмяПоля, полеДанных, StringComparison.Ordinal))
        {
            закэшированноеИмяПоля = полеДанных;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type тип = typeof(Характеристики);

            закэшированноеПоле = тип.GetField(полеДанных, flags);
            закэшированноеСвойство = закэшированноеПоле == null
                ? тип.GetProperty(полеДанных, flags)
                : null;
            предупреждениеОПоле = false;
        }

        try
        {
            object исходноеЗначение = null;

            if (закэшированноеПоле != null)
                исходноеЗначение = закэшированноеПоле.GetValue(источник);
            else if (закэшированноеСвойство != null)
                исходноеЗначение = закэшированноеСвойство.GetValue(источник, null);
            else
            {
                if (!предупреждениеОПоле)
                {
                    Debug.LogWarning($"[ХаркиТекст] В Характеристики не найдено поле или свойство «{полеДанных}».");
                    предупреждениеОПоле = true;
                }
                return false;
            }

            if (исходноеЗначение == null)
                return false;

            значение = Convert.ToSingle(исходноеЗначение, CultureInfo.InvariantCulture);
            if (float.IsNaN(значение) || float.IsInfinity(значение))
                значение = 0f;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[ХаркиТекст] Не удалось прочитать «{полеДанных}»: {exception.Message}");
            return false;
        }
    }
}

public enum КатегорияПоказателяUI
{
    Персонаж = 0,
    Рыба = 1,
    УдочкаСнасти = 2,
    Локация = 3
}

public class ХаркиТекст : MonoBehaviour
{
    [Header("Источник характеристик")]
    public Характеристики харки;

    [Header("Показатели панели")]
    [Tooltip("Добавляй сюда новые показатели. Для каждого укажи имя поля из Характеристики, минимум/максимум и TMP/Slider.")]
    [SerializeField] private List<ПоказательХарактеристикиUI> показатели = new List<ПоказательХарактеристикиUI>();

    [Header("Старые ссылки для совместимости")]
    [HideInInspector] public TMP_Text привлекательность;
    [HideInInspector] public TMP_Text удача;
    [HideInInspector] public TMP_Text бедствие;
    [HideInInspector] public TMP_Text мастерство;
    [HideInInspector] public TMP_Text свежесть;
    [HideInInspector] public TMP_Text мультиКрюк;

    [HideInInspector] public Slider привлекательностьПрогресс;
    [HideInInspector] public Slider удачаПрогресс;
    [HideInInspector] public Slider бедствиеПрогресс;
    [HideInInspector] public Slider мастерствоПрогресс;
    [HideInInspector] public Slider свежестьПрогресс;

    private void Awake()
    {
        if (показатели == null || показатели.Count == 0)
            показатели = СоздатьСтандартныеПоказатели();

        НастроитьСлайдеры();
        ОбновитьПоказатели();
    }

    private void Update()
    {
        ОбновитьПоказатели();
    }

    private void OnValidate()
    {
        if (показатели != null)
            НастроитьСлайдеры();
    }

    private void НастроитьСлайдеры()
    {
        if (показатели == null)
            return;

        foreach (ПоказательХарактеристикиUI показатель in показатели)
        {
            if (показатель == null || показатель.слайдер == null)
                continue;

            Slider шкала = показатель.слайдер;
            шкала.minValue = 0f;
            шкала.maxValue = 1f;
            шкала.wholeNumbers = false;
            шкала.direction = Slider.Direction.LeftToRight;
            шкала.interactable = false;
            шкала.handleRect = null;
        }
    }

    private void ОбновитьПоказатели()
    {
        if (харки == null || показатели == null)
            return;

        foreach (ПоказательХарактеристикиUI показатель in показатели)
        {
            if (показатель == null ||
                !показатель.ПопробоватьПолучитьЗначение(харки, out float значение))
                continue;

            if (показатель.текстЗначения != null)
                ОбновитьТекст(показатель, значение);

            if (показатель.слайдер != null)
                ОбновитьСлайдер(показатель, значение);
        }
    }

    private void ОбновитьТекст(ПоказательХарактеристикиUI показатель, float значение)
    {
        string формат = string.IsNullOrWhiteSpace(показатель.форматЗначения)
            ? "{0:0.#}"
            : показатель.форматЗначения;

        string готовыйТекст;
        try
        {
            готовыйТекст = string.Format(CultureInfo.CurrentCulture, формат, значение);
        }
        catch (FormatException)
        {
            готовыйТекст = значение.ToString("0.##", CultureInfo.CurrentCulture);
        }

        if (показатель.текстЗначения.text != готовыйТекст)
            показатель.текстЗначения.text = готовыйТекст;

        float размерШрифта = показатель.обычныйРазмерШрифта;
        if (показатель.уменьшатьШрифтПриДлинномЗначении &&
            готовыйТекст.Length >= Mathf.Max(1, показатель.длинаДляКомпактногоШрифта))
        {
            размерШрифта = показатель.компактныйРазмерШрифта;
        }

        if (!Mathf.Approximately(показатель.текстЗначения.fontSize, размерШрифта))
            показатель.текстЗначения.fontSize = размерШрифта;
    }

    private void ОбновитьСлайдер(ПоказательХарактеристикиUI показатель, float значение)
    {
        Slider шкала = показатель.слайдер;
        float минимум = показатель.минимум;
        float максимум = показатель.максимум;

        float нормализованноеЗначение = максимум > минимум
            ? Mathf.Clamp01(Mathf.InverseLerp(минимум, максимум, значение))
            : (значение >= максимум ? 1f : 0f);

        шкала.value = нормализованноеЗначение;

        // FillRect здесь — область обрезки. Дочернее изображение остаётся полной ширины,
        // поэтому при малом значении оно не сжимается в узкий овал.
        RectTransform областьЗаливки = шкала.fillRect;
        if (областьЗаливки != null)
        {
            bool показыватьЗаливку = нормализованноеЗначение > 0.0001f;
            if (областьЗаливки.gameObject.activeSelf != показыватьЗаливку)
                областьЗаливки.gameObject.SetActive(показыватьЗаливку);
        }
    }

    private List<ПоказательХарактеристикиUI> СоздатьСтандартныеПоказатели()
    {
        return new List<ПоказательХарактеристикиUI>
        {
            СоздатьПоказатель("Привлекательность", привлекательность, привлекательностьПрогресс, 0f, 250f, "{0:0}%"),
            СоздатьПоказатель("Мастерство", мастерство, мастерствоПрогресс, 0f, 1000f, "{0:0}%"),
            СоздатьПоказатель("Свежесть", свежесть, свежестьПрогресс, 0f, 300f, "{0:0}%"),
            СоздатьПоказатель("Удача", удача, удачаПрогресс, 0f, 250f, "{0:0}%"),
            СоздатьПоказатель("Бедствие", бедствие, бедствиеПрогресс, 0f, 100f, "{0:0}%"),
            СоздатьПоказатель("МультиКрюк", мультиКрюк, null, 1f, 10f, "Ур. {0:0.#}", false)
        };
    }

    private ПоказательХарактеристикиUI СоздатьПоказатель(
        string поле, TMP_Text текст, Slider слайдер,
        float минимум, float максимум, string формат, bool уменьшатьШрифт = true)
    {
        return new ПоказательХарактеристикиUI
        {
            полеДанных = поле,
            текстЗначения = текст,
            слайдер = слайдер,
            минимум = минимум,
            максимум = максимум,
            форматЗначения = формат,
            уменьшатьШрифтПриДлинномЗначении = уменьшатьШрифт,
            длинаДляКомпактногоШрифта = 4,
            обычныйРазмерШрифта = уменьшатьШрифт ? 12.5f : 12.2f,
            компактныйРазмерШрифта = 10f
        };
    }
}
