using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class СлотИнвентаряРекорды : MonoBehaviour
{
    public Image иконка;
    public TMP_Text название;
    public TMP_Text весText;
    public TMP_Text ценаText;
    public TMP_Text текстНовыйРекорд;
    public ХранениеТекстаЦвет цвет;
    public Animator аниматорРекорда; // Animator для нового рекорда

    private Вес текущийВес;
    private Coroutine таймерСтирания;

    private bool меткаЗаблокирована;
    private bool разметкаИсправлена;
    private bool неизвестнаяРыба;
    private RectTransform слотИконки;
    private GameObject фонЛенты;
    private Outline обводкаКарточки;
    private Image фонКарточки;
    private Image иконкаМонеты;
    private Image иконкаВеса;
    public Предмет текущийПредмет;


    [Header("Цвета меток")]
    public Color цветНоваяРыба = new Color(1f, 0.3f, 0.3f); // красный/розовый
    public Color цветНовыйРекорд = new Color(1f, 0.85f, 0.2f); // золотистый

    [Header("Локализация меток")]
    public string новыйРекордРУ = "Новый рекорд!";
    public string новыйРекордEN = "New record!";
    public string новаяРыбаРУ = "Новая рыба!";
    public string новаяРыбаEN = "New fish!";
    private float текущийВесЗначение;
    private float текущаяЦенаЗначение;
    private bool текущийНовыйРекорд;
    public bool показатьНовуюРыбуПриОбновлении = false;
    public bool показатьНовыйРекордПриОбновлении = false;

    private void OnEnable()
    {
       

        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьТекущийЯзык;
       

        // обновляем текст и единицы веса при включении
        ОбновитьКл(текущийВесЗначение, текущаяЦенаЗначение);
    }
    public void ОбновитьКл(float вес, float цена)
    {
       
        ОбновитьМеткиПоЯзыку();
        ОбновитьТекущийЯзык();

        string единица = ПолучитьЕдиницу(текущийВес);
        весText.text = $"{вес:F2} {единица}";
        ценаText.text = $"{цена:F2} $";

        if (цвет != null) цвет.ПрименитьЦвета();

        // Цвета характеристик задаём после локального цветового компонента.
        if (название != null) название.color = Color.white;
        if (ценаText != null) ценаText.color = new Color32(255, 200, 61, 255);
        if (весText != null) весText.color = Color.white;
    }
    private void OnDisable()
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьТекущийЯзык;
      
    }
    public void СкрытьМетки()
    {
        if (показатьНовуюРыбуПриОбновлении)
        {
            return;
        }
       
       

        текстНовыйРекорд.text = "";
        if (фонЛенты != null) фонЛенты.SetActive(false);
    }
    public void ПоказатьНовуюРыбу()
    {
       
        if (показатьНовыйРекордПриОбновлении)
        {
            return;
        }
        показатьНовуюРыбуПриОбновлении = true;
        if (фонЛенты != null)
        {
            фонЛенты.SetActive(true);
            Image badgeImage = фонЛенты.GetComponent<Image>();
            if (badgeImage != null) badgeImage.color = new Color32(229, 57, 53, 255);
        }
        текстНовыйРекорд.color = Color.white;
        ОбновитьМеткиПоЯзыку();
        if (аниматорРекорда != null && аниматорРекорда.enabled)
            аниматорРекорда.Play("Рекорд", 0, 0f);
    }
    public void ОбновитьТекущийЯзык()
    {
        if (текущийПредмет == null) return;
        if (!gameObject.activeInHierarchy) return;
        if (неизвестнаяРыба)
        {
            if (название != null) название.text = "???";
            return;
        }

        if (название == null || текущийПредмет == null) return;
        if (ЯзыкСистемы.инстанс == null)
        {
            название.text = текущийПредмет.названиеРУ;
            return;
        }

        название.text = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
            ? текущийПредмет.названиеРУ
            : текущийПредмет.названиеEN;
    }


    public void Установить(Предмет предмет, float вес, float цена, bool новыйРекорд = false)
    {
        ИсправитьРазметкуКарточки();
        УстановитьСтильКарточки(true);
        текущийПредмет = предмет;
        неизвестнаяРыба = false;
        текущийВесЗначение = вес;
        текущаяЦенаЗначение = цена;
        текущийНовыйРекорд = новыйРекорд;

        иконка.sprite = предмет.иконка;
        иконка.color = Color.white;
        текущийВес = предмет.Вес;

        // заставляем Canvas пересчитать, чтобы TMP точно обновился
        Canvas.ForceUpdateCanvases();

        ОбновитьТекущийЯзык();
        ОбновитьКл(текущийВесЗначение, текущаяЦенаЗначение);
       
    }


    private string ПолучитьЕдиницу(Вес вес)
    {
        if (ЯзыкСистемы.инстанс != null &&
            ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
        {
            // Английские сокращения
            switch (вес)
            {
                case Вес.Гр: return "g";
                case Вес.Кг: return "Kg";
                case Вес.Цн: return "cwt";
                case Вес.Тн: return "t";
                default: return "";
            }
        }
        else
        {
            // Русские сокращения
            switch (вес)
            {
                case Вес.Гр: return "гр";
                case Вес.Кг: return "кг";
                case Вес.Цн: return "цн";
                case Вес.Тн: return "тн";
                default: return "";
            }
        }
    }

    private void ОбновитьМеткиПоЯзыку()
    {
       

      if (показатьНовыйРекордПриОбновлении)
        {
            текстНовыйРекорд.text = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
                ? новыйРекордРУ
                : новыйРекордEN;

            return;

        }
        else if(показатьНовуюРыбуПриОбновлении)
        {
            текстНовыйРекорд.text = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
                ? новаяРыбаРУ
                : новаяРыбаEN;
          
        }
       
    }
    public void ПоказатьНовыйРекорд()
    {
        показатьНовуюРыбуПриОбновлении = false;

       
      

        показатьНовыйРекордПриОбновлении = true;
        if (фонЛенты != null)
        {
            фонЛенты.SetActive(true);
            Image badgeImage = фонЛенты.GetComponent<Image>();
            if (badgeImage != null) badgeImage.color = new Color32(245, 184, 46, 255);
        }
        
        текстНовыйРекорд.color = new Color32(27, 45, 42, 255);
        ОбновитьМеткиПоЯзыку();
        if (аниматорРекорда != null && аниматорРекорда.enabled)
            аниматорРекорда.Play("Рекорд", 0, 0f);
    }




    // Карточка вида рыбы, который игрок ещё не поймал.
    // Оригинальная иконка используется как затемнённый силуэт.
    public void УстановитьНеизвестнуюРыбу(Предмет предмет)
    {
        ИсправитьРазметкуКарточки();
        УстановитьСтильКарточки(false);
        текущийПредмет = предмет;
        неизвестнаяРыба = true;
        текущийВес = предмет != null ? предмет.Вес : Вес.Кг;
        текущийВесЗначение = 0f;
        текущаяЦенаЗначение = 0f;
        текущийНовыйРекорд = false;

        if (иконка != null)
        {
            иконка.sprite = ПиксельныеИконкиЖурнала.Получить("unknownFish");
            иконка.color = new Color32(5, 12, 14, 255);
        }

        if (название != null)
            название.text = "???";

        if (ценаText != null)
            ценаText.text = "??? $";

        if (весText != null)
            весText.text = "??? " + ПолучитьЕдиницу(текущийВес);

        if (текстНовыйРекорд != null)
            текстНовыйРекорд.text = "";

        if (название != null)
        {
            название.gameObject.SetActive(true);
            название.color = Color.white;
        }
        if (ценаText != null)
        {
            ценаText.gameObject.SetActive(true);
            ценаText.color = new Color32(255, 200, 61, 255);
        }
        if (весText != null)
        {
            весText.gameObject.SetActive(true);
            весText.color = Color.white;
        }
        if (иконка != null)
        {
            иконка.gameObject.SetActive(true);
            иконка.preserveAspect = true;
            иконка.rectTransform.localRotation = Quaternion.identity;
        }

        Canvas.ForceUpdateCanvases();
        показатьНовуюРыбуПриОбновлении = false;
        показатьНовыйРекордПриОбновлении = false;
    }


    private void ИсправитьРазметкуКарточки()
    {
        if (разметкаИсправлена) return;
        RectTransform root = transform as RectTransform;
        if (root == null) return;

        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);

        фонКарточки = GetComponent<Image>();
        if (фонКарточки != null)
        {
            фонКарточки.raycastTarget = false;
            фонКарточки.type = Image.Type.Sliced;
        }

        // Рамка-спрайт заменяет простую Outline, иначе контур превращается в плоскую линию.
        обводкаКарточки = GetComponent<Outline>();
        if (обводкаКарточки != null)
        {
            if (Application.isPlaying) Destroy(обводкаКарточки);
            else DestroyImmediate(обводкаКарточки);
            обводкаКарточки = null;
        }

        Transform frame = transform.Find("Рамка");
        if (frame is RectTransform frameRect)
        {
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;
            frameRect.anchoredPosition = Vector2.zero;
            frameRect.localScale = Vector3.one;
            frameRect.localRotation = Quaternion.identity;
            frameRect.SetAsLastSibling();
            Image frameImage = frame.GetComponent<Image>();
            if (frameImage != null)
            {
                frameImage.type = Image.Type.Sliced;
                frameImage.pixelsPerUnitMultiplier = 1f;
                frameImage.preserveAspect = false;
                frameImage.raycastTarget = false;
                frameImage.maskable = true;
            }
        }

        // Иконка всегда находится внутри отдельного слота слева.
        if (иконка != null)
        {
            GameObject slot = new GameObject("СлотИконки", typeof(RectTransform), typeof(Image), typeof(Outline));
            slot.layer = gameObject.layer;
            слотИконки = slot.GetComponent<RectTransform>();
            слотИконки.SetParent(root, false);
            слотИконки.anchorMin = слотИконки.anchorMax = new Vector2(0f, 0.5f);
            слотИконки.pivot = new Vector2(0f, 0.5f);
            слотИконки.anchoredPosition = new Vector2(18f, 0f);
            слотИконки.sizeDelta = new Vector2(170f, 170f);
            слотИконки.localScale = Vector3.one;
            слотИконки.localRotation = Quaternion.identity;

            Image slotImage = slot.GetComponent<Image>();
            slotImage.color = new Color32(25, 67, 69, 255);
            slotImage.raycastTarget = false;
            Outline slotOutline = slot.GetComponent<Outline>();

            RectTransform iconRect = иконка.rectTransform;
            iconRect.SetParent(слотИконки, false);
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.offsetMin = new Vector2(12f, 12f);
            iconRect.offsetMax = new Vector2(-12f, -12f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.localScale = Vector3.one;
            iconRect.localRotation = Quaternion.identity;
            иконка.preserveAspect = true;
            иконка.raycastTarget = false;
        }

        // Существующая панель становится правой текстовой областью.
        Transform panel = transform.Find("Panel");
        if (panel != null)
        {
            RectTransform panelRect = panel as RectTransform;
            if (panelRect != null)
            {
                panelRect.anchorMin = Vector2.zero;
                panelRect.anchorMax = Vector2.one;
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.offsetMin = new Vector2(205f, 12f);
                panelRect.offsetMax = new Vector2(-14f, -12f);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.localScale = Vector3.one;
                panelRect.localRotation = Quaternion.identity;
            }

            Image panelImage = panel.GetComponent<Image>();
            if (panelImage != null)
            {
                panelImage.color = new Color(0f, 0f, 0f, 0f);
                panelImage.raycastTarget = false;
            }
        }

        НастроитьТекст(название, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -28f), new Vector2(-200f, 54f), 31f, Color.white);

        иконкаМонеты = СоздатьИконкуХарактеристики(panel, "ИконкаМонеты", "coins",
            new Vector2(0f, 0.53f), new Vector2(0f, 0.53f), new Vector2(12f, 7f));
        иконкаВеса = СоздатьИконкуХарактеристики(panel, "ИконкаВеса", "weight",
            new Vector2(0f, 0.53f), new Vector2(0f, 0.53f), new Vector2(12f, -39f));

        НастроитьТекст(ценаText, new Vector2(0f, 0.53f), new Vector2(1f, 0.53f),
            new Vector2(38f, 7f), new Vector2(-38f, 42f), 25f,
            new Color32(255, 200, 61, 255));

        НастроитьТекст(весText, new Vector2(0f, 0.53f), new Vector2(1f, 0.53f),
            new Vector2(38f, -39f), new Vector2(-38f, 38f), 23f, Color.white);

        // Красная лента — отдельная плашка в правом верхнем углу.
        if (аниматорРекорда != null) аниматорРекорда.enabled = false;
        if (текстНовыйРекорд != null)
        {
            фонЛенты = new GameObject("ЛентаНоваяРыба", typeof(RectTransform), typeof(Image));
            фонЛенты.layer = gameObject.layer;
            RectTransform badgeRect = фонЛенты.GetComponent<RectTransform>();
            badgeRect.SetParent(root, false);
            badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(1f, 1f);
            badgeRect.anchoredPosition = new Vector2(-10f, -10f);
            badgeRect.sizeDelta = new Vector2(190f, 38f);
            Image badgeImage = фонЛенты.GetComponent<Image>();
            badgeImage.color = new Color32(229, 57, 53, 255);
            badgeImage.raycastTarget = false;

            RectTransform labelRect = текстНовыйРекорд.rectTransform;
            labelRect.SetParent(badgeRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(5f, 1f);
            labelRect.offsetMax = new Vector2(-5f, -1f);
            labelRect.localScale = Vector3.one;
            labelRect.localRotation = Quaternion.identity;
            текстНовыйРекорд.fontSize = 18f;
            текстНовыйРекорд.fontStyle = FontStyles.Bold;
            текстНовыйРекорд.color = Color.white;
            текстНовыйРекорд.alignment = TextAlignmentOptions.Center;
            фонЛенты.SetActive(false);
        }

        LayoutElement layout = GetComponent<LayoutElement>();
        if (layout == null) layout = gameObject.AddComponent<LayoutElement>();
        layout.minWidth = 280f;
        layout.minHeight = 210f;
        layout.preferredHeight = 230f;
        layout.flexibleWidth = 1f;

        if (название != null) название.enableAutoSizing = false;
        if (ценаText != null) ценаText.enableAutoSizing = false;
        if (весText != null) весText.enableAutoSizing = false;

        // После создания слота и ленты рамка должна оказаться последним дочерним элементом.
        if (frame is RectTransform итоговаяРамка)
            итоговаяРамка.SetAsLastSibling();

        разметкаИсправлена = true;
    }


    private Image СоздатьИконкуХарактеристики(Transform родитель, string имя,
        string ключИконки, Vector2 anchorMin, Vector2 anchorMax, Vector2 позиция)
    {
        if (родитель == null) return null;

        GameObject объект = new GameObject(имя, typeof(RectTransform), typeof(Image));
        объект.layer = gameObject.layer;
        RectTransform rect = объект.GetComponent<RectTransform>();
        rect.SetParent(родитель, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = позиция;
        rect.sizeDelta = new Vector2(32f, 32f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        Image image = объект.GetComponent<Image>();
        image.sprite = ПиксельныеИконкиЖурнала.Получить(ключИконки);
        image.color = new Color32(255, 200, 61, 255);
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private void НастроитьТекст(TMP_Text text, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        if (text == null) return;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableAutoSizing = false;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
    }

    private void УстановитьСтильКарточки(bool поймана)
    {
        if (фонКарточки != null)
            фонКарточки.color = поймана
                ? new Color32(47, 93, 98, 255)
                : new Color32(29, 52, 54, 255);

        if (обводкаКарточки != null)
            обводкаКарточки.enabled = false;

        if (фонЛенты != null)
            фонЛенты.SetActive(false);

        if (название != null) название.color = Color.white;
        if (ценаText != null) ценаText.color = new Color32(255, 200, 61, 255);
        if (весText != null) весText.color = Color.white;
    }

}