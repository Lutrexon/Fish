using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Настройки компоновки карточки улова.
/// Все RectTransform назначаются явно через Inspector — поиск объектов по имени не используется.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкиИнтерфейсаУлова : MonoBehaviour
{
    [Header("Основные RectTransform карточки")]
    [SerializeField] private RectTransform название;
    [SerializeField] private RectTransform описание;
    [SerializeField] private RectTransform панельХарактеристик;
    [SerializeField] private RectTransform вес;
    [SerializeField] private RectTransform контейнерИконки;
    [SerializeField] private RectTransform фонИконкиПредмета;
    [SerializeField] private RectTransform вашУлов;

    [Header("RectTransform рамок и внутренних панелей")]
    [SerializeField] private RectTransform рамкаИконки;
    [SerializeField] private RectTransform рамкаРТС;
    [SerializeField] private RectTransform рамкаВеса;
    [SerializeField] private RectTransform панельВеса;

    [Header("Размер рамки иконки")]
    [SerializeField] private Vector2 размерРамкиИконки = new Vector2(150f, 150f);
    [SerializeField, Min(0f)] private float внутреннийОтступИконки = 5f;

    [Header("Размер рамки RTS")]
    [SerializeField] private Vector2 размерРамкиРТС = new Vector2(720f, 72f);

    [Header("Размер рамки веса")]
    [SerializeField] private Vector2 размерРамкиВеса = new Vector2(360f, 72f);
    [SerializeField, Min(0f)] private float внутреннийОтступВеса = 6f;

    [Header("Отступы от нижней границы «Ваш улов» до верхней границы элемента")]
    [SerializeField, Min(0f)] private float отступДоНазвания = 24f;
    [SerializeField, Min(0f)] private float отступДоИконки = 104f;
    [SerializeField, Min(0f)] private float отступДоРТС = 184f;
    [SerializeField, Min(0f)] private float отступДоВеса = 248f;

    [Header("Положение описания для предметов без веса")]
    [SerializeField, Min(0f)] private float отступМеждуРТСИОписанием = 10f;

    private Vector3 исходнаяПозицияОписания;
    private bool исходнаяПозицияОписанияСохранена;

    private void OnEnable() => ПрименитьНастройки();

    private void OnValidate()
    {
        if (isActiveAndEnabled)
            ПрименитьНастройки();
    }

    [ContextMenu("Применить настройки интерфейса улова")]
    public void ПрименитьНастройки()
    {
        СохранитьИсходнуюПозициюОписания();
        ОбеспечитьРазмерыПоУмолчанию();
        ПрименитьРазмерыРамок();
        ПрименитьОтступы();
    }

    /// <summary>
    /// Для предметов без веса поднимает контейнер описания почти вплотную к RTS.
    /// Для рыбы возвращает описание в исходное положение карточки.
    /// </summary>
    public void ПрименитьПоложениеОписания(bool этоРыба)
    {
        if (описание == null || панельХарактеристик == null)
            return;

        СохранитьИсходнуюПозициюОписания();

        if (этоРыба)
        {
            описание.localPosition = исходнаяПозицияОписания;
            return;
        }

        Vector3[] descriptionCorners = new Vector3[4];
        Vector3[] rtsCorners = new Vector3[4];
        описание.GetWorldCorners(descriptionCorners);
        панельХарактеристик.GetWorldCorners(rtsCorners);

        float descriptionTop = Mathf.Max(
            Mathf.Max(descriptionCorners[0].y, descriptionCorners[1].y),
            Mathf.Max(descriptionCorners[2].y, descriptionCorners[3].y));
        float rtsBottom = Mathf.Min(
            Mathf.Min(rtsCorners[0].y, rtsCorners[1].y),
            Mathf.Min(rtsCorners[2].y, rtsCorners[3].y));

        float worldGap = Mathf.Max(0f, отступМеждуРТСИОписанием) *
            Mathf.Max(0.0001f, описание.lossyScale.y);
        Vector3 position = описание.position;
        position.y += rtsBottom - worldGap - descriptionTop;
        описание.position = position;
    }

    private void СохранитьИсходнуюПозициюОписания()
    {
        if (исходнаяПозицияОписанияСохранена || описание == null)
            return;

        исходнаяПозицияОписания = описание.localPosition;
        исходнаяПозицияОписанияСохранена = true;
    }

    private void ОбеспечитьРазмерыПоУмолчанию()
    {
        if (размерРамкиИконки.x <= 1f || размерРамкиИконки.y <= 1f)
            размерРамкиИконки = new Vector2(150f, 150f);
        if (размерРамкиРТС.x <= 1f || размерРамкиРТС.y <= 1f)
            размерРамкиРТС = new Vector2(720f, 72f);
        if (размерРамкиВеса.x <= 1f || размерРамкиВеса.y <= 1f)
            размерРамкиВеса = new Vector2(360f, 72f);
    }

    private void ПрименитьРазмерыРамок()
    {
        // Размер слота и его рамки задаётся контейнером, а внутренний фон предмета
        // получает размер с отступом отдельно. Само позиционирование фона — ниже.
        ПрименитьРазмерЭлемента(контейнерИконки, рамкаИконки, фонИконкиПредмета,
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

    private static void ИсключитьИзАвторазметки(RectTransform layer)
    {
        if (layer == null) return;
        LayoutElement element = layer.GetComponent<LayoutElement>();
        if (element == null) element = layer.gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
    }

    private void ПрименитьОтступы()
    {
        if (вашУлов == null) return;

        float baseline = НижняяГраница(вашУлов);
        float scale = Mathf.Max(0.0001f, вашУлов.lossyScale.y);
        УстановитьВерхнююГраницу(название, baseline - отступДоНазвания * scale);

        // Двигаем именно фон предмета, а не слот-контейнер иконки.
        УстановитьВерхнююГраницу(фонИконкиПредмета, baseline - отступДоИконки * scale);
        УстановитьВерхнююГраницу(панельХарактеристик, baseline - отступДоРТС * scale);
        УстановитьВерхнююГраницу(вес, baseline - отступДоВеса * scale);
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
        for (int i = 0; i < corners.Length; i++)
            maxY = Mathf.Max(maxY, corners[i].y);
        Vector3 position = rect.position;
        position.y += targetWorldY - maxY;
        rect.position = position;
    }
}
