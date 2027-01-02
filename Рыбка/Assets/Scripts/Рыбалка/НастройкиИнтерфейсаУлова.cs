using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Единый компонент настроек интерфейса карточки улова:
/// отступы, размеры рамок, адаптивное описание и тестовый предпросмотр.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкиИнтерфейсаУлова : MonoBehaviour
{
    [Header("Существующие контейнеры карточки")]
    [SerializeField, HideInInspector] private RectTransform основнойКонтейнер;
    [SerializeField, HideInInspector] private RectTransform контейнерОписания;
    [SerializeField, HideInInspector] private RectTransform название;
    [SerializeField, HideInInspector] private RectTransform иконка;
    [SerializeField, HideInInspector] private RectTransform панельХарактеристик;
    [SerializeField, HideInInspector] private RectTransform вес;
    [SerializeField, HideInInspector] private RectTransform описание;
    [SerializeField, HideInInspector] private RectTransform вашУлов;

    [Header("Рамки и внутренние панели")]
    [SerializeField, HideInInspector] private RectTransform рамкаНазвания;
    [SerializeField, HideInInspector] private RectTransform рамкаИконки;
    [SerializeField, HideInInspector] private RectTransform рамкаРТС;
    [SerializeField, HideInInspector] private RectTransform рамкаВеса;
    [SerializeField, HideInInspector] private RectTransform рамкаОписания;
    [SerializeField, HideInInspector] private RectTransform панельНазвания;
    [SerializeField, HideInInspector] private RectTransform панельИконки;
    [SerializeField, HideInInspector] private RectTransform панельВеса;
    [SerializeField, HideInInspector] private RectTransform панельОписания;

    [Header("Размер рамки названия")]
    [SerializeField] private Vector2 размерРамкиНазвания = new Vector2(560f, 96f);
    [SerializeField, Min(0f)] private float внутреннийОтступНазвания = 8f;

    [Header("Размер рамки иконки")]
    [SerializeField] private Vector2 размерРамкиИконки = new Vector2(150f, 150f);
    [SerializeField, Min(0f)] private float внутреннийОтступИконки = 5f;

    [Header("Размер рамки RTS")]
    [SerializeField] private Vector2 размерРамкиРТС = new Vector2(720f, 72f);

    [Header("Размер рамки веса")]
    [SerializeField] private Vector2 размерРамкиВеса = new Vector2(360f, 72f);
    [SerializeField, Min(0f)] private float внутреннийОтступВеса = 6f;

    [Header("Размер описания")]
    [SerializeField, Min(1f)] private float минимальнаяШиринаОписания = 400f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаОписания = 680f;
    [SerializeField, Min(1f)] private float минимальнаяВысотаОписания = 72f;
    [SerializeField, Min(1f)] private float максимальнаяВысотаОписания = 150f;
    [SerializeField, Min(0f)] private float внутренниеОтступыОписания = 26f;
    [SerializeField, Min(0f)] private float отступДоКнопкиОК = 18f;
    [SerializeField, Min(0f)] private float безопасныйОтступДоКраёв = 48f;

    [Header("Отступы от нижней границы «Ваш улов» до верхней границы элемента")]
    [SerializeField, Min(0f)] private float отступДоНазвания = 24f;
    [SerializeField, Min(0f)] private float отступДоИконки = 104f;
    [SerializeField, Min(0f)] private float отступДоРТС = 184f;
    [SerializeField, Min(0f)] private float отступДоВеса = 248f;
    [SerializeField, Min(0f)] private float отступДоОписания = 312f;

    [Header("Предпросмотр длинного описания в Play Mode")]
    [SerializeField] private bool включитьПредпросмотр;
    [SerializeField, TextArea(4, 12)] private string тестовоеОписание =
        "Это тестовое описание предмета. Оно специально сделано длинным, чтобы проверить, как карточка увеличивает ширину, переносит строки и растёт по высоте.\n\nИзменяйте текст и пределы размера прямо в Inspector во время Play Mode. Рамка должна оставаться вокруг панели, не выступать за её края и не приближаться к кнопке ОК.";

    private TMP_Text текстОписания;
    private string последнийТекстОписания;
    private string исходноеОписаниеПредпросмотра;
    private bool предпросмотрПрименён;

    private void OnEnable()
    {
        НайтиСсылки();
        ПрименитьНастройки();
    }

    private void OnDisable()
    {
        ВосстановитьОписаниеПослеПредпросмотра();
    }

    private void OnValidate()
    {
        if (Application.isPlaying && isActiveAndEnabled)
        {
            НайтиСсылки();
            ОбновитьПредпросмотр();
            ПрименитьНастройки();
        }
    }

    private void LateUpdate()
    {
        ОбновитьПредпросмотр();
        if (текстОписания != null && текстОписания.text != последнийТекстОписания)
            ПрименитьНастройки();
    }

    [ContextMenu("Применить настройки интерфейса улова")]
    public void ПрименитьНастройки()
    {
        НайтиСсылки();
        ОбеспечитьЗначенияПоУмолчанию();
        ПрименитьРазмерыРамок();
        ПрименитьОтступы();
        ОбновитьРазмерОписания();
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }

    private void ОбеспечитьЗначенияПоУмолчанию()
    {
        if (размерРамкиНазвания.x <= 1f || размерРамкиНазвания.y <= 1f)
            размерРамкиНазвания = new Vector2(560f, 96f);
        if (размерРамкиИконки.x <= 1f || размерРамкиИконки.y <= 1f)
            размерРамкиИконки = new Vector2(150f, 150f);
        if (размерРамкиРТС.x <= 1f || размерРамкиРТС.y <= 1f)
            размерРамкиРТС = new Vector2(720f, 72f);
        if (размерРамкиВеса.x <= 1f || размерРамкиВеса.y <= 1f)
            размерРамкиВеса = new Vector2(360f, 72f);
        if (минимальнаяШиринаОписания <= 1f) минимальнаяШиринаОписания = 400f;
        if (максимальнаяШиринаОписания <= 1f) максимальнаяШиринаОписания = 680f;
        if (минимальнаяВысотаОписания <= 1f) минимальнаяВысотаОписания = 72f;
        if (максимальнаяВысотаОписания <= 1f) максимальнаяВысотаОписания = 150f;
    }

    private void НайтиСсылки()
    {
        if (основнойКонтейнер == null) основнойКонтейнер = Найти("Основная группа");
        if (контейнерОписания == null) контейнерОписания = Найти("Контейнер описания");
        if (название == null) название = Найти("Название улова");
        if (панельХарактеристик == null) панельХарактеристик = НайтиНачинающийся("Панель редкости");
        if (вес == null) вес = Найти("Вес улова");
        if (описание == null) описание = Найти("Описание улова");
        if (вашУлов == null) вашУлов = НайтиНачинающийся("Ваш улов надпись");

        if (иконка == null)
        {
            RectTransform[] all = transform.root.GetComponentsInChildren<RectTransform>(true);
            foreach (RectTransform rect in all)
                if (rect.name == "Контейнер иконки" && rect.parent != null &&
                    rect.parent.name == "Основная группа")
                { иконка = rect; break; }
        }

        if (рамкаНазвания == null) рамкаНазвания = НайтиДочернююРамку(название);
        if (рамкаИконки == null) рамкаИконки = НайтиДочернююРамку(иконка);
        if (рамкаРТС == null) рамкаРТС = НайтиДочернююРамку(панельХарактеристик);
        if (рамкаВеса == null) рамкаВеса = НайтиДочернююРамку(вес);
        if (рамкаОписания == null) рамкаОписания = НайтиДочернююРамку(описание);

        if (панельНазвания == null) панельНазвания = НайтиДочернийЭлемент(название, "Panel");
        if (панельВеса == null) панельВеса = НайтиДочернийЭлемент(вес, "Panel");
        if (панельОписания == null) панельОписания = НайтиДочернийЭлемент(описание, "Panel");
        if (панельИконки == null)
        {
            RectTransform[] all = иконка != null
                ? иконка.GetComponentsInChildren<RectTransform>(true)
                : new RectTransform[0];
            foreach (RectTransform rect in all)
                if (rect.name == "Фон иконки предмета")
                { панельИконки = rect; break; }
        }

        if (текстОписания == null && панельОписания != null)
            текстОписания = панельОписания.GetComponentInChildren<TMP_Text>(true);
    }

    private RectTransform Найти(string exactName)
    {
        RectTransform[] all = transform.root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in all)
            if (rect.name == exactName) return rect;
        return null;
    }

    private RectTransform НайтиНачинающийся(string nameStart)
    {
        RectTransform[] all = transform.root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in all)
            if (rect.name.StartsWith(nameStart, System.StringComparison.OrdinalIgnoreCase))
                return rect;
        return null;
    }

    private static RectTransform НайтиДочернийЭлемент(RectTransform root, string exactName)
    {
        if (root == null) return null;
        RectTransform[] all = root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in all)
            if (rect != root && rect.name == exactName) return rect;
        return null;
    }

    private static RectTransform НайтиДочернююРамку(RectTransform root)
    {
        if (root == null) return null;
        RectTransform[] all = root.GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rect in all)
            if (rect != root && rect.name.ToLowerInvariant().Contains("рамка"))
                return rect;
        return null;
    }

    private void ПрименитьРазмерыРамок()
    {
        ПрименитьРазмерЭлемента(название, рамкаНазвания, панельНазвания,
            размерРамкиНазвания, внутреннийОтступНазвания);
        ПрименитьРазмерЭлемента(иконка, рамкаИконки, панельИконки,
            размерРамкиИконки, внутреннийОтступИконки);
        ПрименитьРазмерЭлемента(панельХарактеристик, рамкаРТС, null,
            размерРамкиРТС, 0f);
        ПрименитьРазмерЭлемента(вес, рамкаВеса, панельВеса,
            размерРамкиВеса, внутреннийОтступВеса);
    }

    private static void ПрименитьРазмерЭлемента(RectTransform root, RectTransform frame,
        RectTransform panel, Vector2 visibleSize, float inset)
    {
        if (root == null || frame == null) return;

        ИсключитьИзАвторазметки(frame);
        if (panel != null) ИсключитьИзАвторазметки(panel);

        visibleSize.x = Mathf.Max(1f, visibleSize.x);
        visibleSize.y = Mathf.Max(1f, visibleSize.y);
        root.sizeDelta = visibleSize;

        frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
        frame.pivot = new Vector2(0.5f, 0.5f);
        frame.anchoredPosition3D = Vector3.zero;
        float sx = Mathf.Max(0.0001f, Mathf.Abs(frame.localScale.x));
        float sy = Mathf.Max(0.0001f, Mathf.Abs(frame.localScale.y));
        frame.sizeDelta = new Vector2(visibleSize.x / sx, visibleSize.y / sy);
        frame.SetAsLastSibling();

        if (panel != null)
        {
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition3D = Vector3.zero;
            panel.localRotation = Quaternion.identity;
            panel.localScale = Vector3.one;
            panel.sizeDelta = new Vector2(
                Mathf.Max(1f, visibleSize.x - inset * 2f),
                Mathf.Max(1f, visibleSize.y - inset * 2f));
            panel.SetAsFirstSibling();
            frame.SetAsLastSibling();
        }
    }

    private void ОбновитьРазмерОписания()
    {
        if (описание == null) return;

        float availableWidth = ПолучитьДоступнуюШиринуОписания();
        float maxWidth = Mathf.Max(1f, Mathf.Min(максимальнаяШиринаОписания, availableWidth));
        float minWidth = Mathf.Min(минимальнаяШиринаОписания, maxWidth);
        float width = minWidth;
        float height = минимальнаяВысотаОписания;

        if (текстОписания != null)
        {
            текстОписания.enableWordWrapping = true;
            текстОписания.overflowMode = TextOverflowModes.Ellipsis;
            if (!string.IsNullOrEmpty(текстОписания.text))
            {
                Vector2 natural = текстОписания.GetPreferredValues(текстОписания.text, 0f, 0f);
                width = Mathf.Clamp(natural.x + внутренниеОтступыОписания,
                    minWidth, maxWidth);
                float textWidth = Mathf.Max(1f, width - внутренниеОтступыОписания);
                float preferredHeight = текстОписания.GetPreferredValues(
                    текстОписания.text, textWidth, 0f).y;
                height = preferredHeight + внутренниеОтступыОписания;
            }
        }

        float maxHeight = ПолучитьДоступнуюВысотуОписания();
        float effectiveMaxHeight = Mathf.Max(1f, Mathf.Min(максимальнаяВысотаОписания, maxHeight));
        float effectiveMinHeight = Mathf.Min(минимальнаяВысотаОписания, effectiveMaxHeight);
        height = Mathf.Clamp(height, effectiveMinHeight, effectiveMaxHeight);

        Vector2 size = new Vector2(width, height);
        описание.sizeDelta = size;
        if (контейнерОписания != null)
            контейнерОписания.sizeDelta = size;

        ИсключитьИзАвторазметки(рамкаОписания);
        ИсключитьИзАвторазметки(панельОписания);
        ПодогнатьСлой(рамкаОписания, size, true);
        ПодогнатьСлой(панельОписания,
            new Vector2(Mathf.Max(1f, width - внутренниеОтступыОписания),
                        Mathf.Max(1f, height - внутренниеОтступыОписания)), false);

        if (рамкаОписания != null)
            рамкаОписания.SetAsLastSibling();
    }

    private float ПолучитьДоступнуюШиринуОписания()
    {
        RectTransform reference = основнойКонтейнер;
        if (reference == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            reference = canvas != null ? canvas.transform as RectTransform : null;
        }
        if (reference == null) return максимальнаяШиринаОписания;

        float scale = Mathf.Max(0.0001f, reference.lossyScale.x);
        return Mathf.Max(1f,
            reference.rect.width - безопасныйОтступДоКраёв * 2f / scale);
    }

    private float ПолучитьДоступнуюВысотуОписания()
    {
        float limit = максимальнаяВысотаОписания;
        if (описание == null) return limit;

        RectTransform parent = описание.parent as RectTransform;
        if (parent == null) return limit;

        float topY = parent.InverseTransformPoint(описание.position).y;
        float nearestButtonTop = float.NegativeInfinity;
        Button[] buttons = transform.root.GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button == null) continue;
            string objectName = button.name.ToLowerInvariant();
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            string labelText = label != null ? label.text.Trim().ToLowerInvariant() : string.Empty;
            if (!(objectName.Contains("ок") || objectName.Contains("ok") ||
                  labelText == "ок" || labelText == "ok"))
                continue;

            RectTransform buttonRect = button.transform as RectTransform;
            if (buttonRect == null) continue;
            Vector3[] corners = new Vector3[4];
            buttonRect.GetWorldCorners(corners);
            float buttonTop = parent.InverseTransformPoint(corners[1]).y;
            if (buttonTop < topY && buttonTop > nearestButtonTop)
                nearestButtonTop = buttonTop;
        }

        if (!float.IsNegativeInfinity(nearestButtonTop))
            limit = Mathf.Min(limit, topY - nearestButtonTop - отступДоКнопкиОК);
        return Mathf.Max(минимальнаяВысотаОписания, limit);
    }

    private static void ИсключитьИзАвторазметки(RectTransform layer)
    {
        if (layer == null) return;
        LayoutElement element = layer.GetComponent<LayoutElement>();
        if (element == null)
            element = layer.gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
    }

    private static void ПодогнатьСлой(RectTransform layer, Vector2 visibleSize, bool frame)
    {
        if (layer == null) return;
        layer.anchorMin = layer.anchorMax = new Vector2(0.5f, 0.5f);
        layer.pivot = new Vector2(0.5f, 0.5f);
        layer.anchoredPosition3D = Vector3.zero;
        layer.localRotation = Quaternion.identity;

        if (frame)
        {
            float sx = Mathf.Max(0.0001f, Mathf.Abs(layer.localScale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(layer.localScale.y));
            layer.sizeDelta = new Vector2(visibleSize.x / sx, visibleSize.y / sy);
        }
        else
        {
            layer.localScale = Vector3.one;
            layer.sizeDelta = visibleSize;
        }
    }

    private void ПрименитьОтступы()
    {
        if (вашУлов == null) вашУлов = НайтиНачинающийся("Ваш улов надпись");
        if (вашУлов == null) return;

        float baseline = НижняяГраница(вашУлов);
        float scale = Mathf.Max(0.0001f, вашУлов.lossyScale.y);
        УстановитьВерхнююГраницу(название, baseline - отступДоНазвания * scale);
        УстановитьВерхнююГраницу(иконка, baseline - отступДоИконки * scale);
        УстановитьВерхнююГраницу(панельХарактеристик, baseline - отступДоРТС * scale);
        УстановитьВерхнююГраницу(вес, baseline - отступДоВеса * scale);
        УстановитьВерхнююГраницу(контейнерОписания != null ? контейнерОписания : описание,
            baseline - отступДоОписания * scale);
    }

    private static float НижняяГраница(RectTransform rect)
    {
        if (rect == null) return 0f;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float minY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            minY = Mathf.Min(minY, corners[i].y);
        return minY;
    }

    private static void УстановитьВерхнююГраницу(RectTransform rect, float targetWorldY)
    {
        if (rect == null) return;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float maxY = corners[0].y;
        for (int i = 1; i < corners.Length; i++)
            maxY = Mathf.Max(maxY, corners[i].y);
        Vector3 position = rect.position;
        position.y += targetWorldY - maxY;
        rect.position = position;
    }

    private void ОбновитьПредпросмотр()
    {
        if (текстОписания == null) return;
        if (включитьПредпросмотр && Application.isPlaying)
        {
            if (!предпросмотрПрименён)
            {
                исходноеОписаниеПредпросмотра = текстОписания.text;
                предпросмотрПрименён = true;
            }
            if (текстОписания.text != тестовоеОписание)
                текстОписания.text = тестовоеОписание;
        }
        else
        {
            ВосстановитьОписаниеПослеПредпросмотра();
        }
    }

    private void ВосстановитьОписаниеПослеПредпросмотра()
    {
        if (!предпросмотрПрименён) return;
        if (текстОписания != null)
            текстОписания.text = исходноеОписаниеПредпросмотра;
        предпросмотрПрименён = false;
        исходноеОписаниеПредпросмотра = null;
    }
}
