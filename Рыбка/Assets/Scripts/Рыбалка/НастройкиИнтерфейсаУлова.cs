using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Только компоновка карточки: отступы и размеры рамок названия,
/// иконки, панели характеристик (РТС) и веса.
/// Адаптивные размеры текста и описание настраиваются отдельно.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class НастройкиИнтерфейсаУлова : MonoBehaviour
{
    [Header("Элементы карточки")]
    [SerializeField, HideInInspector] private RectTransform название;
    [SerializeField, HideInInspector] private RectTransform иконка;
    [SerializeField, HideInInspector] private RectTransform панельХарактеристик;
    [SerializeField, HideInInspector] private RectTransform вес;
    [SerializeField, HideInInspector] private RectTransform вашУлов;

    [Header("Рамки и внутренние панели")]
    [SerializeField, HideInInspector] private RectTransform рамкаНазвания;
    [SerializeField, HideInInspector] private RectTransform рамкаИконки;
    [SerializeField, HideInInspector] private RectTransform рамкаРТС;
    [SerializeField, HideInInspector] private RectTransform рамкаВеса;
    [SerializeField, HideInInspector] private RectTransform панельНазвания;
    [SerializeField, HideInInspector] private RectTransform панельИконки;
    [SerializeField, HideInInspector] private RectTransform панельВеса;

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

    [Header("Отступы от нижней границы «Ваш улов» до верхней границы элемента")]
    [SerializeField, Min(0f)] private float отступДоНазвания = 24f;
    [SerializeField, Min(0f)] private float отступДоИконки = 104f;
    [SerializeField, Min(0f)] private float отступДоРТС = 184f;
    [SerializeField, Min(0f)] private float отступДоВеса = 248f;

    private void OnEnable()
    {
        НайтиСсылки();
        ПрименитьНастройки();
    }

    private void OnValidate()
    {
        if (isActiveAndEnabled)
        {
            НайтиСсылки();
            ПрименитьНастройки();
        }
    }

    [ContextMenu("Применить настройки интерфейса улова")]
    public void ПрименитьНастройки()
    {
        НайтиСсылки();
        ОбеспечитьРазмерыПоУмолчанию();
        ПрименитьРазмерыРамок();
        ПрименитьОтступы();
    }

    private void ОбеспечитьРазмерыПоУмолчанию()
    {
        if (размерРамкиНазвания.x <= 1f || размерРамкиНазвания.y <= 1f)
            размерРамкиНазвания = new Vector2(560f, 96f);
        if (размерРамкиИконки.x <= 1f || размерРамкиИконки.y <= 1f)
            размерРамкиИконки = new Vector2(150f, 150f);
        if (размерРамкиРТС.x <= 1f || размерРамкиРТС.y <= 1f)
            размерРамкиРТС = new Vector2(720f, 72f);
        if (размерРамкиВеса.x <= 1f || размерРамкиВеса.y <= 1f)
            размерРамкиВеса = new Vector2(360f, 72f);
    }

    private void НайтиСсылки()
    {
        if (название == null) название = Найти("Название улова");
        if (панельХарактеристик == null) панельХарактеристик = НайтиНачинающийся("Панель редкости");
        if (вес == null) вес = Найти("Вес улова");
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

        if (панельНазвания == null) панельНазвания = НайтиДочернийЭлемент(название, "Panel");
        if (панельВеса == null) панельВеса = НайтиДочернийЭлемент(вес, "Panel");
        if (панельИконки == null && иконка != null)
        {
            RectTransform[] all = иконка.GetComponentsInChildren<RectTransform>(true);
            foreach (RectTransform rect in all)
                if (rect.name == "Фон иконки предмета")
                { панельИконки = rect; break; }
        }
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

    private static void ИсключитьИзАвторазметки(RectTransform layer)
    {
        if (layer == null) return;
        LayoutElement element = layer.GetComponent<LayoutElement>();
        if (element == null) element = layer.gameObject.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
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
