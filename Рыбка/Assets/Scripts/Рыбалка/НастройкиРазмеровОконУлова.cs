using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Отдельная настройка размеров окон названия и описания карточки улова.
/// Содержит адаптивное изменение размеров и тестовый предпросмотр описания в Play Mode.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкиРазмеровОконУлова : MonoBehaviour
{
    [Header("Ссылки на окна")]
    [SerializeField, HideInInspector] private RectTransform основнойКонтейнер;
    [SerializeField, HideInInspector] private RectTransform название;
    [SerializeField, HideInInspector] private RectTransform панельНазвания;
    [SerializeField, HideInInspector] private RectTransform рамкаНазвания;
    [SerializeField, HideInInspector] private TMP_Text текстНазвания;
    [SerializeField, HideInInspector] private RectTransform контейнерОписания;
    [SerializeField, HideInInspector] private RectTransform описание;
    [SerializeField, HideInInspector] private RectTransform панельОписания;
    [SerializeField, HideInInspector] private RectTransform рамкаОписания;
    [SerializeField, HideInInspector] private TMP_Text текстОписания;

    [Header("Размер названия предмета")]
    [SerializeField, Min(1f)] private float минимальнаяШиринаНазвания = 254.7f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаНазвания = 472f;
    [SerializeField, Min(1f)] private float минимальнаяВысотаНазвания = 72f;
    [SerializeField, Min(0f)] private float внутренниеОтступыНазвания = 24f;
    [SerializeField, Min(0f)] private float внутреннийОтступТекстаНазвания = 12f;
    [SerializeField, Min(1f)] private float минимальныйШрифтНазвания = 18f;
    [SerializeField, Min(1f)] private float максимальныйШрифтНазвания = 26f;

    [Header("Размер описания")]
    [SerializeField, Min(1f)] private float минимальнаяШиринаОписания = 400f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаОписания = 680f;
    [SerializeField, Min(1f)] private float минимальнаяВысотаОписания = 72f;
    [SerializeField, Min(1f)] private float максимальнаяВысотаОписания = 150f;
    [SerializeField, Min(0f)] private float внутренниеОтступыОписания = 26f;
    [SerializeField, Min(0f)] private float внутреннийОтступТекстаОписания = 12f;
    [SerializeField, Min(0f)] private float отступДоКнопкиОК = 18f;
    [SerializeField, Min(0f)] private float безопасныйОтступДоКраёв = 48f;
    [SerializeField, Min(1f)] private float минимальныйШрифтОписания = 12f;
    [SerializeField, Min(1f)] private float максимальныйШрифтОписания = 18f;

    [Header("Независимый предпросмотр текста в Play Mode")]
    [SerializeField] private bool предпросмотрНазвания;
    [SerializeField, TextArea(1, 3)] private string тестовоеНазвание = "Древний золотой сундук";
    [SerializeField] private bool предпросмотрОписания;
    [SerializeField, TextArea(4, 12)] private string тестовоеОписание =
        "Это тестовое описание предмета. Оно специально сделано длинным, чтобы проверить, как карточка увеличивает ширину, переносит строки и растёт по высоте.\n\nИзменяйте текст и пределы размера прямо в Inspector во время Play Mode. Рамка должна оставаться вокруг панели, не выступать за её края и не приближаться к кнопке ОК.";

    private string последнийТекстНазвания;
    private string последнийТекстОписания;
    private string исходноеНазваниеПредпросмотра;
    private string исходноеОписаниеПредпросмотра;
    private bool предпросмотрНазванияПрименён;
    private bool предпросмотрОписанияПрименён;
    private Vector2 исходныйРазмерНазванияПредпросмотра;
    private Vector2 исходныйРазмерПанелиНазванияПредпросмотра;
    private bool размерыНазванияПредпросмотраСохранены;

    private void OnEnable()
    {
        НайтиСсылки();
        ОбновитьРазмерНазвания(Application.isPlaying && предпросмотрНазвания);
        ОбновитьРазмерОписания();
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }

    private void OnDisable()
    {
        ВосстановитьОписаниеПослеПредпросмотра();
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        НайтиСсылки();
        ОбновитьПредпросмотр();
        // Параметры этого компонента применяются и в Edit Mode, и в Play Mode.
        // Флаг предпросмотра управляет только подменой текста тестовыми строками.
        ОбновитьРазмерНазвания(Application.isPlaying && предпросмотрНазвания);
        ОбновитьРазмерОписания();
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }

    private void LateUpdate()
    {
        ОбновитьПредпросмотр();
        bool titleChanged = текстНазвания != null && текстНазвания.text != последнийТекстНазвания;
        if (titleChanged)
        {
            if (!Application.isPlaying || предпросмотрНазвания)
                ОбновитьРазмерНазвания(Application.isPlaying && предпросмотрНазвания);
            последнийТекстНазвания = текстНазвания.text;
        }

        bool descriptionChanged = текстОписания != null && текстОписания.text != последнийТекстОписания;
        if (descriptionChanged)
        {
            ОбновитьРазмерОписания();
            последнийТекстОписания = текстОписания.text;
        }
    }

    [ContextMenu("Применить размеры названия и описания")]
    public void ПрименитьНастройки()
    {
        НайтиСсылки();
        ОбновитьПредпросмотр();
        ОбновитьРазмерНазвания(Application.isPlaying && предпросмотрНазвания);
        ОбновитьРазмерОписания();
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }

    private void НайтиСсылки()
    {
        if (основнойКонтейнер == null) основнойКонтейнер = Найти("Основная группа");
        if (название == null) название = Найти("Название улова");
        if (контейнерОписания == null) контейнерОписания = Найти("Контейнер описания");
        if (описание == null) описание = Найти("Описание улова");
        if (панельНазвания == null) панельНазвания = НайтиДочернийЭлемент(название, "Panel");
        if (рамкаНазвания == null) рамкаНазвания = НайтиДочернююРамку(название);
        if (панельОписания == null) панельОписания = НайтиДочернийЭлемент(описание, "Panel");
        if (рамкаОписания == null) рамкаОписания = НайтиДочернююРамку(описание);
        if (текстНазвания == null && панельНазвания != null)
            текстНазвания = панельНазвания.GetComponentInChildren<TMP_Text>(true);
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

    private void ОбновитьРазмерНазвания(bool режимПредпросмотра = false)
    {
        if (название == null) return;

        // Высота берётся из настроек компонента независимо от режима предпросмотра.
        float titleHeight = Mathf.Max(1f, минимальнаяВысотаНазвания);
        float panelHeight = Mathf.Max(1f, titleHeight - внутренниеОтступыНазвания);

        float maxWidth = Mathf.Max(1f, максимальнаяШиринаНазвания);
        float minWidth = Mathf.Min(минимальнаяШиринаНазвания, maxWidth);
        float width = minWidth;

        if (текстНазвания != null)
        {
            // Измеряем строку по максимальному размеру шрифта.
            // TMP затем уменьшает его в диапазоне max -> min, если текст не помещается.
            float minFont = Mathf.Min(минимальныйШрифтНазвания, максимальныйШрифтНазвания);
            float maxFont = Mathf.Max(минимальныйШрифтНазвания, максимальныйШрифтНазвания);
            текстНазвания.enableAutoSizing = false;
            текстНазвания.fontSize = maxFont;
            float titleTextPadding = Mathf.Max(0f, внутреннийОтступТекстаНазвания);
            Vector4 titleTextMargin = new Vector4(titleTextPadding, titleTextPadding,
                titleTextPadding, titleTextPadding);
            // Измеряем без TMP margin, а затем применяем безопасный внутренний отступ.
            текстНазвания.margin = Vector4.zero;
            текстНазвания.enableWordWrapping = false;
            текстНазвания.overflowMode = TextOverflowModes.Ellipsis;
            текстНазвания.ForceMeshUpdate(true, true);
            if (!string.IsNullOrEmpty(текстНазвания.text))
            {
                float preferredWidth = текстНазвания.GetPreferredValues(
                    текстНазвания.text, 0f, titleHeight).x;
                width = Mathf.Clamp(preferredWidth + внутренниеОтступыНазвания + titleTextPadding * 2f, minWidth, maxWidth);
            }
            текстНазвания.margin = titleTextMargin;
            текстНазвания.fontSizeMin = minFont;
            текстНазвания.fontSizeMax = maxFont;
            текстНазвания.fontSize = maxFont;
            текстНазвания.enableAutoSizing = true;
            текстНазвания.ForceMeshUpdate(true, true);
        }

        Vector2 rootSize = new Vector2(width, titleHeight);
        название.sizeDelta = rootSize;

        ИсключитьИзАвторазметки(панельНазвания);
        ПодогнатьСлой(рамкаНазвания, rootSize, true);
        if (рамкаНазвания != null) рамкаНазвания.SetAsLastSibling();

        if (панельНазвания != null)
        {
            ПодогнатьСлой(панельНазвания, new Vector2(
                Mathf.Max(1f, width - внутренниеОтступыНазвания),
                panelHeight), false);
            if (рамкаНазвания != null) рамкаНазвания.SetAsLastSibling();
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
            Canvas.ForceUpdateCanvases();
            float minFont = Mathf.Min(минимальныйШрифтОписания, максимальныйШрифтОписания);
            float maxFont = Mathf.Max(минимальныйШрифтОписания, максимальныйШрифтОписания);
            текстОписания.enableAutoSizing = false;
            текстОписания.fontSize = maxFont;
            текстОписания.fontSizeMin = minFont;
            текстОписания.fontSizeMax = maxFont;
            текстОписания.enableWordWrapping = true;
            текстОписания.overflowMode = TextOverflowModes.Ellipsis;
            текстОписания.ForceMeshUpdate(true, true);
            float textPadding = Mathf.Max(0f, внутреннийОтступТекстаОписания);
            Vector4 textMargin = new Vector4(textPadding, textPadding, textPadding, textPadding);
            // Измеряем чистый текст без TMP margin, чтобы не учитывать отступ дважды.
            текстОписания.margin = Vector4.zero;
            if (!string.IsNullOrEmpty(текстОписания.text))
            {
                float totalHorizontalPadding = внутренниеОтступыОписания + textPadding * 2f;
                float totalVerticalPadding = внутренниеОтступыОписания + textPadding * 2f;
                Vector2 natural = текстОписания.GetPreferredValues(текстОписания.text, 0f, 0f);
                width = Mathf.Clamp(natural.x + totalHorizontalPadding, minWidth, maxWidth);
                float contentWidth = Mathf.Max(1f, width - totalHorizontalPadding);
                height = текстОписания.GetPreferredValues(текстОписания.text, contentWidth, 0f).y
                    + totalVerticalPadding;
            }
            текстОписания.margin = textMargin;
            // После измерения сохраняем максимум как базовый размер для TMP Auto Size.
            текстОписания.fontSize = maxFont;
            текстОписания.fontSizeMin = minFont;
            текстОписания.fontSizeMax = maxFont;
            текстОписания.enableAutoSizing = true;
            текстОписания.ForceMeshUpdate(true, true);
        }

        float maxHeight = Mathf.Max(1f, Mathf.Min(максимальнаяВысотаОписания,
            ПолучитьДоступнуюВысотуОписания()));
        float minHeight = Mathf.Min(минимальнаяВысотаОписания, maxHeight);
        height = Mathf.Clamp(height, minHeight, maxHeight);

        Vector2 size = new Vector2(width, height);
        описание.sizeDelta = size;
        if (контейнерОписания != null) контейнерОписания.sizeDelta = size;

        ИсключитьИзАвторазметки(рамкаОписания);
        ИсключитьИзАвторазметки(панельОписания);
        ПодогнатьСлой(рамкаОписания, size, true);
        ПодогнатьСлой(панельОписания, new Vector2(
            Mathf.Max(1f, width - внутренниеОтступыОписания),
            Mathf.Max(1f, height - внутренниеОтступыОписания)), false);
        if (рамкаОписания != null) рамкаОписания.SetAsLastSibling();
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
        return Mathf.Max(1f, reference.rect.width - безопасныйОтступДоКраёв * 2f / scale);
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
        return Mathf.Max(1f, limit);
    }

    private static void ИсключитьИзАвторазметки(RectTransform layer)
    {
        if (layer == null) return;
        LayoutElement element = layer.GetComponent<LayoutElement>();
        if (element == null) element = layer.gameObject.AddComponent<LayoutElement>();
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

    private void ОбновитьПредпросмотр()
    {
        if (!Application.isPlaying)
        {
            ВосстановитьОписаниеПослеПредпросмотра();
            return;
        }

        if (предпросмотрНазвания && текстНазвания != null)
        {
            if (!предпросмотрНазванияПрименён)
            {
                исходноеНазваниеПредпросмотра = текстНазвания.text;
                if (название != null)
                {
                    исходныйРазмерНазванияПредпросмотра = название.sizeDelta;
                    исходныйРазмерПанелиНазванияПредпросмотра = панельНазвания != null
                        ? панельНазвания.sizeDelta : Vector2.zero;
                    размерыНазванияПредпросмотраСохранены = true;
                }
                предпросмотрНазванияПрименён = true;
            }
            if (текстНазвания.text != тестовоеНазвание)
                текстНазвания.text = тестовоеНазвание;
        }
        else if (предпросмотрНазванияПрименён)
        {
            ВосстановитьТолькоНазваниеПослеПредпросмотра();
        }

        if (предпросмотрОписания && текстОписания != null)
        {
            if (!предпросмотрОписанияПрименён)
            {
                исходноеОписаниеПредпросмотра = текстОписания.text;
                предпросмотрОписанияПрименён = true;
            }
            if (текстОписания.text != тестовоеОписание)
                текстОписания.text = тестовоеОписание;
        }
        else if (предпросмотрОписанияПрименён)
        {
            ВосстановитьТолькоОписаниеПослеПредпросмотра();
        }
    }

    private void ВосстановитьОписаниеПослеПредпросмотра()
    {
        ВосстановитьТолькоНазваниеПослеПредпросмотра();
        ВосстановитьТолькоОписаниеПослеПредпросмотра();
    }

    private void ВосстановитьТолькоНазваниеПослеПредпросмотра()
    {
        if (!предпросмотрНазванияПрименён) return;
        if (текстНазвания != null && исходноеНазваниеПредпросмотра != null)
            текстНазвания.text = исходноеНазваниеПредпросмотра;
        if (размерыНазванияПредпросмотраСохранены && название != null)
        {
            название.sizeDelta = исходныйРазмерНазванияПредпросмотра;
            if (панельНазвания != null)
                панельНазвания.sizeDelta = исходныйРазмерПанелиНазванияПредпросмотра;
        }
        размерыНазванияПредпросмотраСохранены = false;
        предпросмотрНазванияПрименён = false;
        исходноеНазваниеПредпросмотра = null;
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
    }

    private void ВосстановитьТолькоОписаниеПослеПредпросмотра()
    {
        if (!предпросмотрОписанияПрименён) return;
        if (текстОписания != null && исходноеОписаниеПредпросмотра != null)
            текстОписания.text = исходноеОписаниеПредпросмотра;
        предпросмотрОписанияПрименён = false;
        исходноеОписаниеПредпросмотра = null;
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }
}
