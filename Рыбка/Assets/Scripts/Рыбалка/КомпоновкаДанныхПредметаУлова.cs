using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Управляет размерами окон названия и описания предмета.
/// Золотая рамка и тёмная панель центрируются относительно корня окна.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class КомпоновкаДанныхПредметаУлова : MonoBehaviour
{
    [Header("Окно названия")]
    [SerializeField] private RectTransform название;
    [SerializeField] private RectTransform названиеПанель;
    [SerializeField] private RectTransform названиеРамка;
    [SerializeField] private TMP_Text текстНазвания;
    [SerializeField] private Vector2 размерНазвание = new Vector2(254.7096f, 50f);
    [SerializeField, Min(1f)] private float минимальнаяШиринаНазвания = 254.7096f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаНазвания = 472f;
    [SerializeField, Min(0f)] private float горизонтальныеОтступыНазвания = 38f;

    [Header("Окно описания")]
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform описаниеПанель;
    [SerializeField] private RectTransform описаниеРамка;
    [SerializeField] private TMP_Text текстОписания;
    [SerializeField] private Vector2 размерОписание = new Vector2(400f, 72f);
    [SerializeField, Min(1f)] private float минимальнаяВысотаОписания = 72f;
    [SerializeField, Min(0f)] private float внутренниеОтступыОписания = 26f;
    [SerializeField, Min(1f)] private float максимальнаяВысотаОписания = 150f;
    [SerializeField, Min(0f)] private float отступДоКнопкиОК = 18f;
    [SerializeField, Min(1f)] private float минимальнаяШиринаОписания = 400f;
    [SerializeField, Min(1f)] private float максимальнаяШиринаОписания = 680f;
    [SerializeField, Min(0f)] private float безопасныйОтступДоКраёв = 48f;

    [Header("Толщина рамки")]
    [SerializeField, Range(2f, 4f)] private float выступРамки = 3f;

    private string последнийТекстНазвания;
    private string последнийТекстОписания;

    private void OnValidate() => ПрименитьРазмерыОкон();

    private void LateUpdate()
    {
        bool titleChanged = текстНазвания != null && текстНазвания.text != последнийТекстНазвания;
        bool descriptionChanged = текстОписания != null && текстОписания.text != последнийТекстОписания;
        if (titleChanged || descriptionChanged)
            ПрименитьРазмерыОкон();
    }

    [ContextMenu("Применить размеры окон названия и описания")]
    public void ПрименитьРазмерыОкон()
    {
        ОбновитьРазмерНазвания();
        ОбновитьРазмерОписания();

        НастроитьСлои(название, названиеРамка, названиеПанель);
        НастроитьСлои(описание, описаниеРамка, описаниеПанель);

        НастройкаОтступовДанныхПредметаУлова spacing = GetComponent<НастройкаОтступовДанныхПредметаУлова>();
        if (spacing != null)
            spacing.ПрименитьОтступы();
    }

    private void ОбновитьРазмерНазвания()
    {
        if (название == null)
            return;

        float width = размерНазвание.x;
        if (текстНазвания != null && !string.IsNullOrEmpty(текстНазвания.text))
        {
            float preferredWidth = текстНазвания.GetPreferredValues(текстНазвания.text).x;
            width = Mathf.Clamp(preferredWidth + горизонтальныеОтступыНазвания,
                минимальнаяШиринаНазвания, максимальнаяШиринаНазвания);
        }

        название.sizeDelta = new Vector2(width, размерНазвание.y);
        последнийТекстНазвания = текстНазвания != null ? текстНазвания.text : null;
    }

    private void ОбновитьРазмерОписания()
    {
        if (описание == null) return;
        float availableWidth = ПолучитьДоступнуюШиринуОписания();
        float width = Mathf.Clamp(размерОписание.x, минимальнаяШиринаОписания,
            Mathf.Min(максимальнаяШиринаОписания, availableWidth));
        float height = Mathf.Max(размерОписание.y, минимальнаяВысотаОписания);

        if (текстОписания != null)
        {
            текстОписания.enableWordWrapping = true;
            текстОписания.overflowMode = TextOverflowModes.Ellipsis;
            if (!string.IsNullOrEmpty(текстОписания.text))
            {
                float naturalWidth = текстОписания.GetPreferredValues(текстОписания.text, 0f, 0f).x
                    + внутренниеОтступыОписания + выступРамки * 2f;
                width = Mathf.Clamp(naturalWidth, минимальнаяШиринаОписания,
                    Mathf.Min(максимальнаяШиринаОписания, availableWidth));
                float textWidth = Mathf.Max(1f, width - внутренниеОтступыОписания - выступРамки * 2f);
                float preferredHeight = текстОписания.GetPreferredValues(текстОписания.text, textWidth, 0f).y;
                height = Mathf.Max(минимальнаяВысотаОписания,
                    preferredHeight + внутренниеОтступыОписания + выступРамки * 2f);
            }
        }

        height = Mathf.Clamp(height, минимальнаяВысотаОписания, ПолучитьОграничениеВысотыОписания());
        описание.sizeDelta = new Vector2(width, height);
        последнийТекстОписания = текстОписания != null ? текстОписания.text : null;
    }

    private float ПолучитьОграничениеВысотыОписания()
    {
        float maxHeight = Mathf.Max(минимальнаяВысотаОписания, максимальнаяВысотаОписания);
        RectTransform родитель = описание != null ? описание.parent as RectTransform : null;
        if (родитель == null) return maxHeight;

        Vector3 pivotLocal = родитель.InverseTransformPoint(описание.position);
        float масштабY = Mathf.Max(0.0001f, описание.lossyScale.y);
        float нижняяГраница = родитель.rect.yMin + отступДоКнопкиОК / масштабY;
        float доступноПоРодителю = (pivotLocal.y - нижняяГраница) / Mathf.Max(0.01f, описание.pivot.y);
        maxHeight = Mathf.Min(maxHeight, доступноПоРодителю);

        float лучшийВерхКнопки = float.NegativeInfinity;
        Vector3[] углыОписания = new Vector3[4];
        описание.GetWorldCorners(углыОписания);
        Button[] кнопки = transform.root.GetComponentsInChildren<Button>(true);
        foreach (Button кнопка in кнопки)
        {
            if (кнопка == null) continue;
            string имя = кнопка.name.ToLowerInvariant();
            TMP_Text подпись = кнопка.GetComponentInChildren<TMP_Text>(true);
            string текст = подпись != null ? подпись.text.Trim().ToLowerInvariant() : string.Empty;
            if (!(имя.Contains("ок") || имя.Contains("ok") || текст == "ок" || текст == "ok"))
                continue;
            RectTransform rect = кнопка.transform as RectTransform;
            if (rect == null) continue;
            Vector3[] углыКнопки = new Vector3[4];
            rect.GetWorldCorners(углыКнопки);
            bool пересекаютсяПоX = углыКнопки[2].x > углыОписания[0].x &&
                углыКнопки[0].x < углыОписания[2].x;
            if (!пересекаютсяПоX) continue;
            float верхКнопки = родитель.InverseTransformPoint(углыКнопки[1]).y;
            if (верхКнопки < pivotLocal.y && верхКнопки > лучшийВерхКнопки)
                лучшийВерхКнопки = верхКнопки;
        }
        if (!float.IsNegativeInfinity(лучшийВерхКнопки))
        {
            float доступноДоКнопки = (pivotLocal.y - лучшийВерхКнопки - отступДоКнопкиОК / масштабY)
                / Mathf.Max(0.01f, описание.pivot.y);
            maxHeight = Mathf.Min(maxHeight, доступноДоКнопки);
        }
        return Mathf.Max(минимальнаяВысотаОписания, maxHeight);
    }

    private float ПолучитьДоступнуюШиринуОписания()
    {
        Canvas canvas = описание != null ? описание.GetComponentInParent<Canvas>() : null;
        RectTransform canvasRect = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRect == null)
            return максимальнаяШиринаОписания;

        float scale = Mathf.Max(0.0001f, canvasRect.lossyScale.x);
        return Mathf.Max(минимальнаяШиринаОписания,
            canvasRect.rect.width - безопасныйОтступДоКраёв * 2f / scale);
    }

    private void НастроитьСлои(RectTransform окно, RectTransform рамка, RectTransform панель)
    {
        if (окно == null || рамка == null || панель == null) return;
        if (рамка.parent != окно) рамка.SetParent(окно, false);
        if (панель.parent != окно) панель.SetParent(окно, false);
        ИсключитьИзАвторазметки(панель);
        ИсключитьИзАвторазметки(рамка);

        // Панель подгоняется под реальные размеры рамки. Саму рамку не меняем.
        Vector3 центрРамки = окно.InverseTransformPoint(рамка.TransformPoint(рамка.rect.center));
        панель.localScale = рамка.localScale;
        панель.localRotation = рамка.localRotation;
        панель.anchorMin = панель.anchorMax = new Vector2(0.5f, 0.5f);
        панель.pivot = new Vector2(0.5f, 0.5f);
        панель.anchoredPosition3D = центрРамки;
        панель.sizeDelta = new Vector2(
            Mathf.Max(0f, рамка.rect.width - выступРамки * 2f),
            Mathf.Max(0f, рамка.rect.height - выступРамки * 2f));

        рамка.SetAsLastSibling();
        Image image = рамка.GetComponent<Image>();
        if (image != null && image.sprite != null)
        {
            if (image.sprite.border.sqrMagnitude > 0f)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }
            else
                Debug.LogWarning($"У рамки {рамка.name} спрайт не содержит 9-slice Borders. Проверьте Sprite Editor.", рамка);
        }
    }

    private static void ИсключитьИзАвторазметки(RectTransform слой)
    {
        LayoutElement element = слой.GetComponent<LayoutElement>();
        if (element == null)
            element = слой.gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
    }

    private static void НастроитьЦентрированныйСлой(RectTransform слой, Vector2 size)
    {
        слой.anchorMin = слой.anchorMax = new Vector2(0.5f, 0.5f);
        слой.pivot = new Vector2(0.5f, 0.5f);
        слой.anchoredPosition3D = Vector3.zero;
        слой.sizeDelta = size;
    }
}
