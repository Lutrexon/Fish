using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class Рекорд
{
    public Предмет предмет;
    public float вес;
    public float цена;
    public GameObject слот;
    public bool новаяРыба;
    public bool новыйРекорд;


}

public class ЗаписьРекордов : MonoBehaviour
{
    public enum ВкладкаЖурнала { Все = 0, Новые = 1, ПоЦене = 2, ПоВесу = 3 }

    [Header("UI списка")]
    public Transform контейнерСлотов;
    public GameObject префабСлота;

    [Header("Каталог всех видов рыб")]
    [Tooltip("Добавь сюда все ScriptableObject рыб. Непойманные виды будут показаны силуэтами.")]
    public List<Предмет> каталогРыб = new List<Предмет>();

    [Header("Пойманные рекорды")]
    public List<Рекорд> рекорды = new List<Рекорд>();

    [Header("Поиск")]
    public TMP_InputField полеПоиска;

    [Header("Вкладки: Все, Новые, По цене, По весу")]
    public Button[] кнопкиВкладок = new Button[4];
    public Color цветАктивнойВкладки = new Color32(245, 184, 46, 255);
    public Color цветНеактивнойВкладки = new Color32(47, 93, 98, 255);

    [Header("Футер")]
    public TMP_Text текстОбщейСтоимость;
    public TMP_Text текстОбщегоВеса;
    public TMP_Text текстВсегоРыб;

    private ВкладкаЖурнала текущаяВкладка = ВкладкаЖурнала.Все;

    private ScrollRect scrollRectЖурнала;
    private RectTransform кореньЖурнала;
    private bool интерфейсСоздан;

    private void OnEnable()
    {
        СобратьПолнуюКомпоновку();
        ИсправитьРазметкуЖурнала();
        ПривязатьСтрелкиПрокрутки();
        if (полеПоиска != null)
            полеПоиска.onValueChanged.AddListener(ФильтрПоиска);

        if (кнопкиВкладок != null)
        {
            if (кнопкиВкладок.Length > 0 && кнопкиВкладок[0] != null) кнопкиВкладок[0].onClick.AddListener(ПоказатьВсе);
            if (кнопкиВкладок.Length > 1 && кнопкиВкладок[1] != null) кнопкиВкладок[1].onClick.AddListener(ПоказатьНовые);
            if (кнопкиВкладок.Length > 2 && кнопкиВкладок[2] != null) кнопкиВкладок[2].onClick.AddListener(СортироватьПоЦене);
            if (кнопкиВкладок.Length > 3 && кнопкиВкладок[3] != null) кнопкиВкладок[3].onClick.AddListener(СортироватьПоВесу);
        }

        ОбновитьВидВкладок();
        ОбновитьСписок();
    }

    private void OnDisable()
    {
        if (полеПоиска != null)
            полеПоиска.onValueChanged.RemoveListener(ФильтрПоиска);

        if (кнопкиВкладок == null) return;
        if (кнопкиВкладок.Length > 0 && кнопкиВкладок[0] != null) кнопкиВкладок[0].onClick.RemoveListener(ПоказатьВсе);
        if (кнопкиВкладок.Length > 1 && кнопкиВкладок[1] != null) кнопкиВкладок[1].onClick.RemoveListener(ПоказатьНовые);
        if (кнопкиВкладок.Length > 2 && кнопкиВкладок[2] != null) кнопкиВкладок[2].onClick.RemoveListener(СортироватьПоЦене);
        if (кнопкиВкладок.Length > 3 && кнопкиВкладок[3] != null) кнопкиВкладок[3].onClick.RemoveListener(СортироватьПоВесу);
    }

    public void ПоказатьВсе() => ВыбратьВкладку(ВкладкаЖурнала.Все);
    public void ПоказатьНовые() => ВыбратьВкладку(ВкладкаЖурнала.Новые);
    public void СортироватьПоЦене() => ВыбратьВкладку(ВкладкаЖурнала.ПоЦене);
    public void СортироватьПоВесу() => ВыбратьВкладку(ВкладкаЖурнала.ПоВесу);

    private void ВыбратьВкладку(ВкладкаЖурнала вкладка)
    {
        текущаяВкладка = вкладка;
        ОбновитьВидВкладок();
        ОбновитьСписок();
    }

    private void ОбновитьВидВкладок()
    {
        if (кнопкиВкладок == null) return;
        for (int i = 0; i < кнопкиВкладок.Length; i++)
        {
            Button кнопка = кнопкиВкладок[i];
            if (кнопка != null && кнопка.image != null)
            {
                bool активна = i == (int)текущаяВкладка;
                кнопка.image.color = активна ? цветАктивнойВкладки : цветНеактивнойВкладки;
                TMP_Text подпись = кнопка.GetComponentInChildren<TMP_Text>(true);
                if (подпись != null) подпись.color = активна
                    ? new Color32(27, 45, 42, 255) : Color.white;
            }
        }
    }

    private void ФильтрПоиска(string текст) => ОбновитьСписок();

    public void ДобавитьИлиОбновитьРекорд(Предмет предмет, float вес, float цена)
    {
        if (предмет == null || (предмет.вид != Вид.Рыба && !предмет.Рыба)) return;

        Рекорд запись = НайтиРекорд(предмет);
        if (запись == null)
        {
            запись = new Рекорд { предмет = предмет, вес = вес, цена = цена, новаяРыба = true };
            рекорды.Add(запись);
        }
        else
        {
            bool улучшенаЦена = цена > запись.цена;
            запись.вес = Mathf.Max(запись.вес, вес);
            запись.цена = Mathf.Max(запись.цена, цена);
            if (улучшенаЦена && !запись.новаяРыба) запись.новыйРекорд = true;
        }

        ОбновитьСписок();
    }

    private Рекорд НайтиРекорд(Предмет предмет)
    {
        if (предмет == null) return null;
        return рекорды.Find(r => r != null && r.предмет != null &&
            (r.предмет == предмет || (!string.IsNullOrEmpty(предмет.id) && r.предмет.id == предмет.id)));
    }

    public void ОбновитьСписок()
    {
        if (контейнерСлотов == null || префабСлота == null) return;

        string запрос = полеПоиска != null ? полеПоиска.text.Trim() : string.Empty;
        IEnumerable<Предмет> результат = ПолучитьКаталог();

        if (текущаяВкладка == ВкладкаЖурнала.Новые)
            результат = результат.Where(p => НайтиРекорд(p) != null && НайтиРекорд(p).новаяРыба);

        // Поиск не раскрывает имя непойманной рыбы.
        if (!string.IsNullOrEmpty(запрос))
            результат = результат.Where(p =>
            {
                if (НайтиРекорд(p) == null) return false;
                string имя = ПолучитьНазвание(p);
                return !string.IsNullOrEmpty(имя) &&
                    имя.IndexOf(запрос, System.StringComparison.OrdinalIgnoreCase) >= 0;
            });

        switch (текущаяВкладка)
        {
            case ВкладкаЖурнала.ПоЦене:
                результат = результат.OrderByDescending(p => НайтиРекорд(p) != null)
                    .ThenByDescending(p => НайтиРекорд(p) != null ? НайтиРекорд(p).цена : 0f)
                    .ThenBy(ПолучитьИндексКаталога);
                break;
            case ВкладкаЖурнала.ПоВесу:
                результат = результат.OrderByDescending(p => НайтиРекорд(p) != null)
                    .ThenByDescending(p => НайтиРекорд(p) != null ? НайтиРекорд(p).вес : 0f)
                    .ThenBy(ПолучитьИндексКаталога);
                break;
            default:
                результат = результат.OrderBy(ПолучитьИндексКаталога);
                break;
        }

        СоздатьКарточки(результат.ToList());
        ОбновитьФутер();
        ПересчитатьМакетИВернутьВерх();
    }

    private List<Предмет> ПолучитьКаталог()
    {
        List<Предмет> результат = new List<Предмет>();
        if (каталогРыб.Count == 0)
            каталогРыб.AddRange(Resources.LoadAll<Предмет>(string.Empty));

        foreach (Предмет предмет in каталогРыб)
        {
            if (предмет == null || (предмет.вид != Вид.Рыба && !предмет.Рыба)) continue;
            if (!результат.Any(p => p == предмет || (!string.IsNullOrEmpty(p.id) && p.id == предмет.id)))
                результат.Add(предмет);
        }

        // Старые рекорды не пропадут, даже если каталог пока не заполнен.
        foreach (Рекорд запись in рекорды)
        {
            if (запись == null || запись.предмет == null) continue;
            if (!результат.Any(p => p == запись.предмет || (!string.IsNullOrEmpty(p.id) && p.id == запись.предмет.id)))
                результат.Add(запись.предмет);
        }
        return результат;
    }

    private int ПолучитьИндексКаталога(Предмет предмет)
    {
        int индекс = каталогРыб.IndexOf(предмет);
        return индекс >= 0 ? индекс : int.MaxValue;
    }

    private string ПолучитьНазвание(Предмет предмет)
    {
        if (предмет == null) return string.Empty;
        if (!string.IsNullOrEmpty(предмет.текущееНазвание)) return предмет.текущееНазвание;
        if (ЯзыкСистемы.инстанс != null && ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
            return предмет.названиеEN;
        return предмет.названиеРУ;
    }

    private void СоздатьКарточки(List<Предмет> список)
    {
        НастроитьСеткуКарточек();
        for (int i = контейнерСлотов.childCount - 1; i >= 0; i--)
        {
            GameObject старыйСлот = контейнерСлотов.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(старыйСлот);
            else DestroyImmediate(старыйСлот);
        }

        foreach (Рекорд запись in рекорды)
            if (запись != null) запись.слот = null;

        foreach (Предмет предмет in список)
        {
            GameObject слотОбъект = Instantiate(префабСлота, контейнерСлотов);
            слотОбъект.SetActive(true);
            слотОбъект.transform.localScale = Vector3.one;
            СлотИнвентаряРекорды ui = слотОбъект.GetComponent<СлотИнвентаряРекорды>();
            if (ui == null)
            {
                Debug.LogError("В префабе журнала отсутствует СлотИнвентаряРекорды.", слотОбъект);
                Destroy(слотОбъект);
                continue;
            }

            Рекорд запись = НайтиРекорд(предмет);
            if (запись == null)
                ui.УстановитьНеизвестнуюРыбу(предмет);
            else
            {
                запись.слот = слотОбъект;
                ui.Установить(предмет, запись.вес, запись.цена);
                if (запись.новаяРыба) ui.ПоказатьНовуюРыбу();
                else if (запись.новыйРекорд) ui.ПоказатьНовыйРекорд();
                else ui.СкрытьМетки();
            }
        }
    }

    private void НастроитьСеткуКарточек()
    {
        GridLayoutGroup сетка = контейнерСлотов.GetComponent<GridLayoutGroup>();
        if (сетка == null)
            сетка = контейнерСлотов.gameObject.AddComponent<GridLayoutGroup>();

        сетка.startAxis = GridLayoutGroup.Axis.Horizontal;
        сетка.startCorner = GridLayoutGroup.Corner.UpperLeft;
        сетка.childAlignment = TextAnchor.UpperLeft;
        сетка.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        сетка.constraintCount = 2;
        сетка.spacing = new Vector2(20f, 20f);
        сетка.padding = new RectOffset(16, 16, 16, 16);

        RectTransform область = контейнерСлотов.parent as RectTransform;
        float ширина = область != null ? область.rect.width : 0f;
        if (ширина < 500f) ширина = кореньЖурнала != null ? кореньЖурнала.rect.width * 0.92f : 1380f;
        float ширинаКарточки = Mathf.Max(300f, (ширина - 28f * 2f - 20f - 30f) / 2f);
        сетка.cellSize = new Vector2(ширинаКарточки, 230f);

        ContentSizeFitter размер = контейнерСлотов.GetComponent<ContentSizeFitter>();
        if (размер == null)
            размер = контейнерСлотов.gameObject.AddComponent<ContentSizeFitter>();

        размер.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        размер.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform rect = контейнерСлотов as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 0f);
        }
    }

    private void ОбновитьФутер()
    {
        List<Рекорд> пойманные = рекорды.Where(r => r != null && r.предмет != null).ToList();
        float сумма = пойманные.Sum(r => r.цена);
        float общийВес = пойманные.Sum(r => r.вес);
        if (текстОбщейСтоимость != null) текстОбщейСтоимость.text = $"{сумма:F2} $";
        if (текстОбщегоВеса != null) текстОбщегоВеса.text = $"{общийВес:F2} кг";
        if (текстВсегоРыб != null) текстВсегоРыб.text = пойманные.Count.ToString();
    }

    public void ОтметитьНовыеПросмотренными()
    {
        foreach (Рекорд запись in рекорды)
            if (запись != null) запись.новаяРыба = false;
        ОбновитьСписок();
    }

    /// <summary>Создаёт и сохраняет структуру журнала прямо в открытой сцене из Edit Mode.</summary>
    public void СоздатьИнтерфейсВРедакторе()
    {
        СобратьПолнуюКомпоновку();
        ИсправитьРазметкуЖурнала();
        ПривязатьСтрелкиПрокрутки();
        ОбновитьВидВкладок();
        ОбновитьСписок();
    }

    /// <summary>
    /// Исправляет геометрию области прокрутки, не меняя размер или масштаб
    /// корневого окна, который пользователь настраивает в сцене.
    /// </summary>
    private void ИсправитьРазметкуЖурнала()
    {
        if (кореньЖурнала == null && контейнерСлотов != null &&
            контейнерСлотов.parent != null && контейнерСлотов.parent.parent != null)
            кореньЖурнала = контейнерСлотов.parent.parent as RectTransform;
        if (кореньЖурнала == null) return;

        scrollRectЖурнала = кореньЖурнала.GetComponent<ScrollRect>();
        RectTransform viewport = контейнерСлотов != null
            ? контейнерСлотов.parent as RectTransform
            : scrollRectЖурнала != null ? scrollRectЖурнала.viewport : null;

        if (viewport != null)
        {
            viewport.anchorMin = new Vector2(0.035f, 0.17f);
            viewport.anchorMax = new Vector2(0.955f, 0.775f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewport.anchoredPosition = Vector2.zero;
            viewport.localScale = Vector3.one;
            viewport.localRotation = Quaternion.identity;

            Image viewportImage = viewport.GetComponent<Image>();
            if (viewportImage == null) viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color32(17, 34, 35, 255);
            viewportImage.raycastTarget = true;

            Mask legacyMask = viewport.GetComponent<Mask>();
            if (legacyMask != null)
            {
                if (Application.isPlaying) Destroy(legacyMask);
                else DestroyImmediate(legacyMask);
            }

            RectMask2D rectMask = viewport.GetComponent<RectMask2D>();
            if (rectMask == null) rectMask = viewport.gameObject.AddComponent<RectMask2D>();
            rectMask.enabled = true;
        }

        RectTransform content = контейнерСлотов as RectTransform;
        if (content != null)
        {
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);
            content.localScale = Vector3.one;
            content.localRotation = Quaternion.identity;

            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 2;
                grid.startAxis = GridLayoutGroup.Axis.Horizontal;
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.childAlignment = TextAnchor.UpperLeft;
                grid.padding.top = Mathf.Max(16, grid.padding.top);
                grid.padding.bottom = Mathf.Max(16, grid.padding.bottom);
                grid.spacing = new Vector2(20f, 20f);
            }

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        if (scrollRectЖурнала != null)
        {
            scrollRectЖурнала.viewport = viewport;
            scrollRectЖурнала.content = content;
            scrollRectЖурнала.horizontal = false;
            scrollRectЖурнала.vertical = true;
            scrollRectЖурнала.movementType = ScrollRect.MovementType.Clamped;
            scrollRectЖурнала.inertia = true;
            scrollRectЖурнала.scrollSensitivity = 30f;

            Scrollbar bar = кореньЖурнала.GetComponentInChildren<Scrollbar>(true);
            if (bar != null)
            {
                scrollRectЖурнала.verticalScrollbar = bar;
                scrollRectЖурнала.verticalScrollbarVisibility =
                    ScrollRect.ScrollbarVisibility.Permanent;
            }
        }

        Canvas.ForceUpdateCanvases();

        // Иконка книги занимает левую ячейку, заголовок начинается правее неё.
        Transform header = кореньЖурнала.Find("Header");
        if (header != null)
        {
            Transform book = header.Find("BookIcon");
            if (book is RectTransform bookRect)
            {
                bookRect.anchorMin = bookRect.anchorMax = new Vector2(0f, 0.5f);
                bookRect.pivot = new Vector2(0.5f, 0.5f);
                bookRect.anchoredPosition = Vector2.zero;
                bookRect.sizeDelta = new Vector2(78f, 78f);
                Image bookImage = book.GetComponent<Image>();
                if (bookImage != null) bookImage.preserveAspect = true;
            }

            Transform title = header.Find("JournalTitle");
            if (title is RectTransform titleRect)
            {
                titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 0.5f);
                titleRect.pivot = new Vector2(0f, 0.5f);
                titleRect.anchoredPosition = new Vector2(92f, 0f);
                titleRect.sizeDelta = new Vector2(470f, 72f);
                TMP_Text titleText = title.GetComponent<TMP_Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAlignmentOptions.MidlineLeft;
                    titleText.enableWordWrapping = false;
                    titleText.raycastTarget = false;
                }
            }

            Transform search = header.Find("InputField (TMP)");
            if (search is RectTransform searchRect)
            {
                searchRect.anchorMin = searchRect.anchorMax = new Vector2(1f, 0.5f);
                searchRect.pivot = new Vector2(1f, 0.5f);
                searchRect.anchoredPosition = new Vector2(-24f, 0f);
                searchRect.sizeDelta = new Vector2(430f, 62f);
                searchRect.localScale = Vector3.one;
            }
        }

        // Увеличиваем пиксельные иконки вкладок и выносим подписи правее.
        Transform toolbar = кореньЖурнала.Find("Toolbar");
        if (toolbar != null)
        {
            for (int i = 0; i < 4; i++)
            {
                Transform tab = toolbar.Find("Tab_" + i);
                if (tab == null) continue;
                Transform icon = tab.Find("Icon");
                if (icon is RectTransform iconRect)
                {
                    iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0.5f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(38f, 0f);
                    iconRect.sizeDelta = new Vector2(40f, 40f);
                    Image iconImage = icon.GetComponent<Image>();
                    if (iconImage != null) iconImage.preserveAspect = true;
                }
                Transform label = tab.Find("Label");
                if (label is RectTransform labelRect)
                {
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.pivot = new Vector2(0.5f, 0.5f);
                    labelRect.anchoredPosition = Vector2.zero;
                    labelRect.offsetMin = new Vector2(72f, 0f);
                    labelRect.offsetMax = new Vector2(-8f, 0f);
                }
            }
        }

        // Иконки футера сохраняют пропорции и не сжимаются Layout-ом.
        Transform footer = кореньЖурнала.Find("Footer");
        if (footer != null)
        {
            foreach (Transform stat in footer)
            {
                Transform icon = stat.Find("Icon");
                if (icon is RectTransform iconRect)
                {
                    iconRect.sizeDelta = new Vector2(34f, 34f);
                    Image image = icon.GetComponent<Image>();
                    if (image != null) image.preserveAspect = true;
                }
            }

            // Кнопке возврата добавляем ту же девятисегментную рамку, что и карточкам.
            Transform button = footer.Find("Button");
            Transform prefabFrame = префабСлота != null
                ? префабСлота.transform.Find("Рамка")
                : null;
            Image sourceFrame = prefabFrame != null ? prefabFrame.GetComponent<Image>() : null;
            if (button != null && sourceFrame != null && sourceFrame.sprite != null)
            {
                Transform buttonFrame = button.Find("РамкаКнопки");
                if (buttonFrame == null)
                {
                    GameObject frameObject = new GameObject("РамкаКнопки",
                        typeof(RectTransform), typeof(Image));
                    frameObject.layer = button.gameObject.layer;
                    frameObject.transform.SetParent(button, false);
                    buttonFrame = frameObject.transform;
                }

                RectTransform buttonFrameRect = buttonFrame as RectTransform;
                buttonFrameRect.anchorMin = Vector2.zero;
                buttonFrameRect.anchorMax = Vector2.one;
                buttonFrameRect.pivot = new Vector2(0.5f, 0.5f);
                buttonFrameRect.offsetMin = Vector2.zero;
                buttonFrameRect.offsetMax = Vector2.zero;
                buttonFrameRect.localScale = Vector3.one;
                buttonFrameRect.SetAsLastSibling();

                Image buttonFrameImage = buttonFrame.GetComponent<Image>();
                buttonFrameImage.sprite = sourceFrame.sprite;
                buttonFrameImage.type = Image.Type.Sliced;
                buttonFrameImage.pixelsPerUnitMultiplier = 1f;
                buttonFrameImage.color = sourceFrame.color;
                buttonFrameImage.raycastTarget = false;
                buttonFrameImage.maskable = false;
            }
        }

        // Декоративная рамка окна должна быть поверх содержимого, не перехватывая клики.
        Transform frame = кореньЖурнала.Find("Рамка");
        if (frame is RectTransform frameRect)
        {
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            frameRect.localScale = Vector3.one;
            frameRect.SetAsLastSibling();

            Image frameImage = frame.GetComponent<Image>();
            if (frameImage != null)
            {
                frameImage.type = Image.Type.Sliced;
                frameImage.pixelsPerUnitMultiplier = 1f;
                frameImage.raycastTarget = false;
                frameImage.maskable = false;
            }
        }
    }

    private void ПересчитатьМакетИВернутьВерх()
    {
        if (контейнерСлотов == null) return;

        Canvas.ForceUpdateCanvases();
        RectTransform content = контейнерСлотов as RectTransform;
        if (content != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        if (scrollRectЖурнала != null && scrollRectЖурнала.viewport != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRectЖурнала.viewport);

        Canvas.ForceUpdateCanvases();
        if (scrollRectЖурнала != null)
        {
            scrollRectЖурнала.StopMovement();
            scrollRectЖурнала.verticalNormalizedPosition = 1f;
        }
    }

    private void ПривязатьСтрелкиПрокрутки()
    {
        if (кореньЖурнала == null && контейнерСлотов != null && контейнерСлотов.parent != null)
            кореньЖурнала = контейнерСлотов.parent.parent as RectTransform;
        if (кореньЖурнала == null) return;

        scrollRectЖурнала = кореньЖурнала.GetComponent<ScrollRect>();
        Transform полоса = кореньЖурнала.Find("Scrollbar");
        if (полоса == null)
        {
            Scrollbar найденная = кореньЖурнала.GetComponentInChildren<Scrollbar>(true);
            if (найденная != null) полоса = найденная.transform;
        }
        if (полоса == null) return;

        Button вверх = полоса.Find("ArrowUp") != null ? полоса.Find("ArrowUp").GetComponent<Button>() : null;
        Button вниз = полоса.Find("ArrowDown") != null ? полоса.Find("ArrowDown").GetComponent<Button>() : null;
        if (вверх != null)
        {
            вверх.onClick.RemoveAllListeners();
            вверх.onClick.AddListener(() =>
            {
                if (scrollRectЖурнала != null)
                    scrollRectЖурнала.verticalNormalizedPosition =
                        Mathf.Clamp01(scrollRectЖурнала.verticalNormalizedPosition + 0.2f);
            });
        }
        if (вниз != null)
        {
            вниз.onClick.RemoveAllListeners();
            вниз.onClick.AddListener(() =>
            {
                if (scrollRectЖурнала != null)
                    scrollRectЖурнала.verticalNormalizedPosition =
                        Mathf.Clamp01(scrollRectЖурнала.verticalNormalizedPosition - 0.2f);
            });
        }
    }

    // Полноценная компоновка создаётся из существующих UI-объектов сцены.
    // Это сохраняет старые ссылки на поиск, кнопку возврата и ScrollRect.
    private void СобратьПолнуюКомпоновку()
    {
        if (контейнерСлотов == null) return;

        кореньЖурнала = контейнерСлотов.parent != null
            ? контейнерСлотов.parent.parent as RectTransform
            : null;
        if (кореньЖурнала == null) return;

        // Если структура уже сохранена в сцене, не пересоздаём её при входе в Play Mode.
        if (кореньЖурнала.Find("Header") != null)
        {
            scrollRectЖурнала = кореньЖурнала.GetComponent<ScrollRect>();
            Transform headerСуществующий = кореньЖурнала.Find("Header");
            Transform toolbarСуществующий = кореньЖурнала.Find("Toolbar");
            Transform footerСуществующий = кореньЖурнала.Find("Footer");
            if (полеПоиска == null && headerСуществующий != null)
                полеПоиска = headerСуществующий.GetComponentInChildren<TMP_InputField>(true);
            if (toolbarСуществующий != null)
            {
                кнопкиВкладок = new Button[4];
                for (int i = 0; i < 4; i++)
                {
                    Transform tab = toolbarСуществующий.Find("Tab_" + i);
                    if (tab != null) кнопкиВкладок[i] = tab.GetComponent<Button>();
                }
            }
            if (footerСуществующий != null)
            {
                Transform price = footerСуществующий.Find("TotalPrice/Value");
                Transform weight = footerСуществующий.Find("TotalWeight/Value");
                Transform fish = footerСуществующий.Find("TotalFish/Value");
                if (price != null) текстОбщейСтоимость = price.GetComponent<TMP_Text>();
                if (weight != null) текстОбщегоВеса = weight.GetComponent<TMP_Text>();
                if (fish != null) текстВсегоРыб = fish.GetComponent<TMP_Text>();
            }
            интерфейсСоздан = true;
            return;
        }

        if (интерфейсСоздан) return;

        кореньЖурнала = контейнерСлотов.parent != null
            ? контейнерСлотов.parent.parent as RectTransform
            : null;
        if (кореньЖурнала == null) return;

        GameObject корневойОбъект = кореньЖурнала.gameObject;
        scrollRectЖурнала = корневойОбъект.GetComponent<ScrollRect>();
        if (scrollRectЖурнала == null) return;

        // Существующие объекты сохраняются и используются повторно.
        Button кнопкаВозврата = корневойОбъект.GetComponentInChildren<Button>(true);
        Scrollbar полосаПрокрутки = корневойОбъект.GetComponentInChildren<Scrollbar>(true);
        Transform рамка = кореньЖурнала.Find("Рамка");

        кореньЖурнала.anchorMin = кореньЖурнала.anchorMax = new Vector2(0.5f, 0.5f);
        кореньЖурнала.pivot = new Vector2(0.5f, 0.5f);
        кореньЖурнала.anchoredPosition = Vector2.zero;

        // Окно не должно выходить за границы родительской области Canvas.
        RectTransform областьРодителя = кореньЖурнала.parent as RectTransform;
        if (областьРодителя != null)
        {
            float доступнаяШирина = Mathf.Max(320f, областьРодителя.rect.width);
            float доступнаяВысота = Mathf.Max(320f, областьРодителя.rect.height);
            float ширинаОкна = Mathf.Min(1500f, доступнаяШирина * 0.90f);
            float высотаОкна = Mathf.Min(900f, доступнаяВысота * 0.90f);
            кореньЖурнала.sizeDelta = new Vector2(ширинаОкна, высотаОкна);
        }
        else
        {
            кореньЖурнала.sizeDelta = new Vector2(1200f, 760f);
        }
        кореньЖурнала.localScale = Vector3.one;
        кореньЖурнала.localRotation = Quaternion.identity;

        Image фонОкна = корневойОбъект.GetComponent<Image>();
        if (фонОкна != null)
        {
            фонОкна.color = new Color32(20, 39, 40, 255);
            фонОкна.raycastTarget = true;
        }

        // Header.
        RectTransform header = СоздатьПанель("Header", кореньЖурнала,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -12f),
            new Vector2(-36f, 112f), new Color32(24, 55, 56, 255));

        СоздатьИзображение("BookIcon", header, "book",
            new Color32(255, 200, 61, 255), new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(78f, 78f));

        СоздатьТекст("JournalTitle", header, "Журнал улова", 42,
            Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(88f, 0f), new Vector2(470f, 72f), TextAlignmentOptions.MidlineLeft);

        if (полеПоиска != null)
        {
            RectTransform searchRect = полеПоиска.GetComponent<RectTransform>();
            searchRect.SetParent(header, false);
            searchRect.anchorMin = searchRect.anchorMax = new Vector2(1f, 0.5f);
            searchRect.pivot = new Vector2(1f, 0.5f);
            searchRect.anchoredPosition = new Vector2(-24f, 0f);
            searchRect.sizeDelta = new Vector2(430f, 62f);
            searchRect.localScale = Vector3.one;
            полеПоиска.transform.localRotation = Quaternion.identity;
            СоздатьИзображение("SearchIcon", searchRect, "search",
                new Color32(255, 200, 61, 255), new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(30f, 30f));
            if (полеПоиска.textViewport != null)
                полеПоиска.textViewport.offsetMin = new Vector2(52f, полеПоиска.textViewport.offsetMin.y);
            TMP_Text placeholderText = полеПоиска.placeholder != null
                ? полеПоиска.placeholder.GetComponent<TMP_Text>() : null;
            if (placeholderText != null)
            {
                placeholderText.text = "Введите название...";
                placeholderText.fontSize = 22f;
                placeholderText.color = new Color32(205, 218, 210, 190);
                placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
            }
            if (полеПоиска.textComponent != null)
            {
                полеПоиска.textComponent.fontSize = 23f;
                полеПоиска.textComponent.color = Color.white;
                полеПоиска.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            }
            Image searchImage = полеПоиска.GetComponent<Image>();
            if (searchImage != null) searchImage.color = new Color32(47, 93, 98, 255);
            Outline searchOutline = полеПоиска.GetComponent<Outline>();
            if (searchOutline == null) searchOutline = полеПоиска.gameObject.AddComponent<Outline>();
        }

        СоздатьПолосу("HeaderDivider", header, new Vector2(0f, 0f),
            new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, -3f), new Vector2(0f, 5f),
            new Color32(245, 184, 46, 255));

        // Toolbar.
        RectTransform toolbar = СоздатьПанель("Toolbar", кореньЖурнала,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -132f),
            new Vector2(-48f, 76f), new Color32(20, 39, 40, 255));

        string[] названияВкладок = { "ВСЕ", "НОВЫЕ", "ПО ЦЕНЕ", "ПО ВЕСУ" };
        string[] иконкиВкладок = { "fish", "star", "coins", "weight" };
        кнопкиВкладок = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform tabRect = СоздатьRect("Tab_" + i, toolbar);
            tabRect.anchorMin = new Vector2(i * 0.25f, 0f);
            tabRect.anchorMax = new Vector2((i + 1) * 0.25f, 1f);
            tabRect.offsetMin = new Vector2(5f, 5f);
            tabRect.offsetMax = new Vector2(-5f, -5f);
            Image tabImage = tabRect.gameObject.AddComponent<Image>();
            tabImage.color = i == 0 ? цветАктивнойВкладки : цветНеактивнойВкладки;
            Button tabButton = tabRect.gameObject.AddComponent<Button>();
            tabButton.targetGraphic = tabImage;
            tabButton.transition = Selectable.Transition.ColorTint;
            СоздатьИзображение("Icon", tabRect, иконкиВкладок[i],
                i == 0 ? new Color32(27, 45, 42, 255) : Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(24f, 0f), new Vector2(30f, 30f));
            СоздатьТекст("Label", tabRect, названияВкладок[i], 24,
                i == 0 ? new Color32(27, 45, 42, 255) : Color.white,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(20f, 0f), new Vector2(-50f, 0f),
                TextAlignmentOptions.Center);
            кнопкиВкладок[i] = tabButton;
        }

        СоздатьПолосу("ToolbarDivider", toolbar, new Vector2(0f, 0f),
            new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, -3f), new Vector2(0f, 4f),
            new Color32(245, 184, 46, 255));

        // Область прокрутки занимает только центральную часть окна.
        RectTransform viewport = контейнерСлотов.parent as RectTransform;
        if (viewport != null)
        {
            viewport.anchorMin = new Vector2(0.035f, 0.17f);
            viewport.anchorMax = new Vector2(0.955f, 0.775f);
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            viewport.anchoredPosition = Vector2.zero;
            viewport.localScale = Vector3.one;
            Image viewportImage = viewport.GetComponent<Image>();
            if (viewportImage != null)
            {
                viewportImage.color = new Color32(17, 34, 35, 255);
                viewportImage.raycastTarget = true;
            }
        }

        RectTransform contentRect = контейнерСлотов as RectTransform;
        if (contentRect != null)
        {
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.localScale = Vector3.one;
        }

        if (полосаПрокрутки != null)
        {
            RectTransform barRect = полосаПрокрутки.GetComponent<RectTransform>();
            barRect.SetParent(кореньЖурнала, false);
            barRect.anchorMin = new Vector2(0.965f, 0.19f);
            barRect.anchorMax = new Vector2(0.985f, 0.765f);
            barRect.offsetMin = barRect.offsetMax = Vector2.zero;
            barRect.localScale = Vector3.one;
            Image track = barRect.GetComponent<Image>();
            if (track != null) track.color = new Color32(12, 27, 29, 255);
            if (полосаПрокрутки.handleRect != null)
            {
                Image handle = полосаПрокрутки.handleRect.GetComponent<Image>();
                if (handle != null) handle.color = new Color32(245, 184, 46, 255);
            }
            RectTransform upRect = СоздатьRect("ArrowUp", barRect);
            upRect.anchorMin = upRect.anchorMax = new Vector2(0.5f, 1f);
            upRect.pivot = new Vector2(0.5f, 0.5f);
            upRect.anchoredPosition = new Vector2(0f, 16f);
            upRect.sizeDelta = new Vector2(28f, 28f);
            Image upImage = upRect.gameObject.AddComponent<Image>();
            upImage.sprite = ПиксельныеИконкиЖурнала.Получить("arrowUp");
            upImage.color = new Color32(245, 184, 46, 255);
            upImage.preserveAspect = true;
            Button upButton = upRect.gameObject.AddComponent<Button>();
            upButton.targetGraphic = upImage;
            upButton.onClick.AddListener(() =>
            {
                if (scrollRectЖурнала != null)
                    scrollRectЖурнала.verticalNormalizedPosition = Mathf.Clamp01(scrollRectЖурнала.verticalNormalizedPosition + 0.2f);
            });

            RectTransform downRect = СоздатьRect("ArrowDown", barRect);
            downRect.anchorMin = downRect.anchorMax = new Vector2(0.5f, 0f);
            downRect.pivot = new Vector2(0.5f, 0.5f);
            downRect.anchoredPosition = new Vector2(0f, -16f);
            downRect.sizeDelta = new Vector2(28f, 28f);
            Image downImage = downRect.gameObject.AddComponent<Image>();
            downImage.sprite = ПиксельныеИконкиЖурнала.Получить("arrowDown");
            downImage.color = new Color32(245, 184, 46, 255);
            downImage.preserveAspect = true;
            Button downButton = downRect.gameObject.AddComponent<Button>();
            downButton.targetGraphic = downImage;
            downButton.onClick.AddListener(() =>
            {
                if (scrollRectЖурнала != null)
                    scrollRectЖурнала.verticalNormalizedPosition = Mathf.Clamp01(scrollRectЖурнала.verticalNormalizedPosition - 0.2f);
            });
        }

        // Footer.
        RectTransform footer = СоздатьПанель("Footer", кореньЖурнала,
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 12f),
            new Vector2(-36f, 132f), new Color32(24, 55, 56, 255));

        СоздатьПолосу("FooterDivider", footer, new Vector2(0f, 1f),
            new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 4f),
            new Color32(245, 184, 46, 255));

        текстОбщейСтоимость = СоздатьСтатистику("TotalPrice", footer,
            "ОБЩАЯ СТОИМОСТЬ", "0,00 $", "coins", 0.04f, 0.30f,
            new Color32(255, 200, 61, 255));
        текстОбщегоВеса = СоздатьСтатистику("TotalWeight", footer,
            "ОБЩИЙ ВЕС", "0,00 кг", "weight", 0.32f, 0.56f, Color.white);
        текстВсегоРыб = СоздатьСтатистику("TotalFish", footer,
            "ВСЕГО РЫБ", "0", "fish", 0.58f, 0.75f, Color.white);
        СоздатьПолосу("FooterDivider_1", footer, new Vector2(0.31f, 0.16f),
            new Vector2(0.31f, 0.84f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(3f, 0f), new Color32(130, 111, 66, 255));
        СоздатьПолосу("FooterDivider_2", footer, new Vector2(0.57f, 0.16f),
            new Vector2(0.57f, 0.84f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(3f, 0f), new Color32(130, 111, 66, 255));

        if (кнопкаВозврата != null)
        {
            RectTransform backRect = кнопкаВозврата.GetComponent<RectTransform>();
            backRect.SetParent(footer, false);
            backRect.anchorMin = new Vector2(0.77f, 0.5f);
            backRect.anchorMax = new Vector2(0.99f, 0.5f);
            backRect.pivot = new Vector2(1f, 0.5f);
            backRect.anchoredPosition = Vector2.zero;
            backRect.sizeDelta = new Vector2(0f, 76f);
            backRect.localScale = Vector3.one;
            Image backImage = кнопкаВозврата.GetComponent<Image>();
            if (backImage != null) backImage.color = new Color32(47, 93, 98, 255);
            Outline backOutline = кнопкаВозврата.GetComponent<Outline>();
            if (backOutline == null) backOutline = кнопкаВозврата.gameObject.AddComponent<Outline>();
            TMP_Text backText = кнопкаВозврата.GetComponentInChildren<TMP_Text>(true);
            if (backText != null)
            {
                backText.text = "Вернуться в меню";
                backText.fontSize = 25f;
                backText.alignment = TextAlignmentOptions.Center;
                backText.color = Color.white;
                RectTransform textRect = backText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = textRect.offsetMax = Vector2.zero;
                textRect.localScale = Vector3.one;
            }
        }

        if (рамка != null)
        {
            RectTransform frameRect = рамка as RectTransform;
            if (frameRect != null)
            {
                frameRect.SetAsFirstSibling();
                frameRect.anchorMin = Vector2.zero;
                frameRect.anchorMax = Vector2.one;
                frameRect.offsetMin = Vector2.zero;
                frameRect.offsetMax = Vector2.zero;
                frameRect.localScale = Vector3.one;
            }
        }

        scrollRectЖурнала.viewport = viewport;
        scrollRectЖурнала.content = contentRect;
        scrollRectЖурнала.horizontal = false;
        scrollRectЖурнала.vertical = true;
        scrollRectЖурнала.verticalScrollbar = полосаПрокрутки;
        scrollRectЖурнала.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        интерфейсСоздан = true;
    }

    private RectTransform СоздатьRect(string имя, Transform родитель)
    {
        GameObject go = new GameObject(имя, typeof(RectTransform));
        go.layer = 5;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(родитель, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        return rect;
    }

    private RectTransform СоздатьПанель(string имя, Transform родитель,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 position, Vector2 size, Color цвет)
    {
        RectTransform rect = СоздатьRect(имя, родитель);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = цвет;
        image.raycastTarget = false;
        return rect;
    }

    private void СоздатьПолосу(string имя, Transform родитель,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 position, Vector2 size, Color цвет)
    {
        RectTransform rect = СоздатьПанель(имя, родитель, anchorMin,
            anchorMax, pivot, position, size, цвет);
        rect.SetAsLastSibling();
    }

    private TMP_Text СоздатьТекст(string имя, Transform родитель, string значение,
        float размер, Color цвет, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, TextAlignmentOptions alignment,
        bool stretch = false)
    {
        RectTransform rect = СоздатьRect(имя, родитель);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        if (stretch)
        {
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = значение;
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null && полеПоиска != null && полеПоиска.textComponent != null)
            text.font = полеПоиска.textComponent.font;
        text.fontSize = размер;
        text.fontStyle = FontStyles.Bold;
        text.color = цвет;
        text.alignment = alignment;
        text.enableAutoSizing = false;
        text.raycastTarget = false;
        return text;
    }

    private Image СоздатьИзображение(string имя, Transform родитель, string иконка,
        Color цвет, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size)
    {
        RectTransform rect = СоздатьRect(имя, родитель);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = ПиксельныеИконкиЖурнала.Получить(иконка);
        image.color = цвет;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text СоздатьСтатистику(string имя, Transform родитель,
        string заголовок, string значение, string иконка, float minX, float maxX, Color цвет)
    {
        RectTransform area = СоздатьRect(имя, родитель);
        area.anchorMin = new Vector2(minX, 0.12f);
        area.anchorMax = new Vector2(maxX, 0.88f);
        area.offsetMin = area.offsetMax = Vector2.zero;
        СоздатьИзображение("Icon", area, иконка, new Color32(255, 200, 61, 255),
            new Vector2(0f, 0.62f), new Vector2(0f, 0.62f),
            new Vector2(15f, 0f), new Vector2(28f, 28f));
        СоздатьТекст("Label", area, заголовок, 16,
            new Color32(205, 215, 205, 255), new Vector2(0f, 0.55f),
            new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-36f, 0f),
            TextAlignmentOptions.MidlineLeft);
        return СоздатьТекст("Value", area, значение, 26, цвет,
            new Vector2(0f, 0f), new Vector2(1f, 0.58f),
            new Vector2(18f, 0f), new Vector2(-36f, 0f), TextAlignmentOptions.MidlineLeft);
    }

}