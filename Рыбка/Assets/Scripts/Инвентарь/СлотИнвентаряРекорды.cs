using System.Collections;
using System.Globalization;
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

        // В журнале весь вес отображается в килограммах.
        string весСтрокой = вес.ToString("F2", CultureInfo.GetCultureInfo("ru-RU"));
        string ценаСтрокой = цена.ToString("F2", CultureInfo.GetCultureInfo("ru-RU"));

        if (весText != null)
        {
            весText.text = весСтрокой + " <color=#E65C5C>кг</color>";
            весText.gameObject.SetActive(true);
            весText.color = Color.white;
        }

        if (ценаText != null)
        {
            ценаText.text = ценаСтрокой + " $";
            ценаText.gameObject.SetActive(true);
            ценаText.color = new Color32(255, 200, 61, 255);
        }

        if (цвет != null)
            цвет.ПрименитьЦвета();

        if (название != null)
            название.color = Color.white;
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
            bool русский = ЯзыкСистемы.инстанс == null ||
                ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский;
            текстНовыйРекорд.text = русский ? новыйРекордРУ : новыйРекордEN;

            return;

        }
        else if(показатьНовуюРыбуПриОбновлении)
        {
            bool русский = ЯзыкСистемы.инстанс == null ||
                ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский;
            текстНовыйРекорд.text = русский ? новаяРыбаРУ : новаяРыбаEN;
          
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
            иконка.preserveAspect = true;
            иконка.type = Image.Type.Simple;
            иконка.rectTransform.localRotation = Quaternion.identity;
            иконка.gameObject.SetActive(true);
        }

        if (название != null)
        {
            название.text = "???";
            название.color = Color.white;
            название.gameObject.SetActive(true);
        }

        if (ценаText != null)
        {
            ценаText.text = "??? $";
            ценаText.color = new Color32(255, 200, 61, 255);
            ценаText.gameObject.SetActive(true);
        }

        if (весText != null)
        {
            весText.text = "??? <color=#E65C5C>кг</color>";
            весText.color = Color.white;
            весText.gameObject.SetActive(true);
        }

        показатьНовуюРыбуПриОбновлении = false;
        показатьНовыйРекордПриОбновлении = false;

        if (текстНовыйРекорд != null)
            текстНовыйРекорд.text = string.Empty;

        if (фонЛенты != null)
            фонЛенты.SetActive(false);

        Canvas.ForceUpdateCanvases();
    }

    private void ИсправитьРазметкуКарточки()
    {
        if (разметкаИсправлена) return;

        RectTransform root = transform as RectTransform;
        if (root == null) return;

        фонКарточки = GetComponent<Image>();
        if (фонКарточки != null)
        {
            фонКарточки.raycastTarget = false;
            фонКарточки.type = Image.Type.Sliced;
        }

        // Убираем старую Outline: рамка задаётся отдельным sliced-спрайтом.
        обводкаКарточки = GetComponent<Outline>();
        if (обводкаКарточки != null)
        {
            if (Application.isPlaying) Destroy(обводкаКарточки);
            else DestroyImmediate(обводкаКарточки);
            обводкаКарточки = null;
        }

        // Слот — отдельная левая зона. Повторно используем его, если он уже есть.
        Transform slotTransform = transform.Find("СлотИконки");
        if (slotTransform == null)
        {
            GameObject slotObject = new GameObject(
                "СлотИконки", typeof(RectTransform), typeof(Image), typeof(Outline));
            slotObject.layer = gameObject.layer;
            slotTransform = slotObject.transform;
        }

        слотИконки = slotTransform as RectTransform;
        НастроитьRectКарточки(
            слотИконки, root,
            new Vector2(0f, 0.5f),
            new Vector2(0.32f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(14f, -80f),
            new Vector2(-8f, 80f));

        Image slotImage = slotTransform.GetComponent<Image>();
        if (slotImage == null) slotImage = slotTransform.gameObject.AddComponent<Image>();
        slotImage.color = new Color32(25, 67, 69, 255);
        slotImage.raycastTarget = false;
        slotImage.maskable = true;

        Outline slotOutline = slotTransform.GetComponent<Outline>();
        if (slotOutline == null) slotOutline = slotTransform.gameObject.AddComponent<Outline>();
        slotOutline.effectColor = new Color32(55, 112, 113, 255);
        slotOutline.effectDistance = new Vector2(1f, 1f);
        slotOutline.useGraphicAlpha = true;

        if (иконка != null)
        {
            RectTransform iconRect = иконка.rectTransform;
            НастроитьRectКарточки(
                iconRect, slotTransform,
                Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f),
                new Vector2(12f, 12f),
                new Vector2(-12f, -12f));

            иконка.preserveAspect = true;
            иконка.type = Image.Type.Simple;
            иконка.raycastTarget = false;
            иконка.maskable = true;
        }

        // Используем прежнюю Panel, но превращаем её в InfoPanel.
        Transform infoTransform = transform.Find("InfoPanel");
        if (infoTransform == null)
            infoTransform = transform.Find("Panel");

        if (infoTransform == null)
        {
            GameObject infoObject = new GameObject(
                "InfoPanel", typeof(RectTransform), typeof(Image));
            infoObject.layer = gameObject.layer;
            infoTransform = infoObject.transform;
        }
        infoTransform.name = "InfoPanel";

        RectTransform infoRect = infoTransform as RectTransform;
        НастроитьRectКарточки(
            infoRect, root,
            new Vector2(0.35f, 0f),
            Vector2.one,
            new Vector2(0f, 1f),
            new Vector2(12f, 12f),
            new Vector2(-14f, -12f));

        Image infoImage = infoTransform.GetComponent<Image>();
        if (infoImage != null)
        {
            infoImage.color = new Color(0f, 0f, 0f, 0f);
            infoImage.raycastTarget = false;
        }

        // Верхняя строка: имя слева, красный бейдж справа.
        Transform topTransform = infoTransform.Find("TopRow");
        if (topTransform == null)
        {
            GameObject topObject = new GameObject("TopRow", typeof(RectTransform));
            topObject.layer = gameObject.layer;
            topTransform = topObject.transform;
        }

        RectTransform topRect = topTransform as RectTransform;
        НастроитьRectКарточки(
            topRect, infoTransform,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, -42f),
            Vector2.zero);

        if (название != null)
        {
            НастроитьRectКарточки(
                название.rectTransform, topTransform,
                Vector2.zero, Vector2.one,
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(-184f, 0f));
            НастроитьВидТекстаКарточки(название, 29f, Color.white);
        }

        // Цена и вес занимают всю ширину InfoPanel и имеют общий X=0.
        if (ценаText != null)
        {
            НастроитьRectКарточки(
                ценаText.rectTransform, infoTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, -84f),
                new Vector2(0f, -52f));
            НастроитьВидТекстаКарточки(
                ценаText, 25f, new Color32(255, 200, 61, 255));
        }

        if (весText != null)
        {
            НастроитьRectКарточки(
                весText.rectTransform, infoTransform,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, -126f),
                new Vector2(0f, -94f));
            НастроитьВидТекстаКарточки(весText, 23f, Color.white);
        }

        // Красный бейдж сохраняет прежний стиль, но теперь находится в TopRow.
        if (аниматорРекорда != null)
            аниматорРекорда.enabled = false;

        if (текстНовыйРекорд != null)
        {
            Transform badgeTransform = transform.Find("ЛентаНоваяРыба");
            if (badgeTransform == null)
            {
                GameObject badgeObject = new GameObject(
                    "ЛентаНоваяРыба", typeof(RectTransform), typeof(Image));
                badgeObject.layer = gameObject.layer;
                badgeTransform = badgeObject.transform;
            }

            фонЛенты = badgeTransform.gameObject;
            RectTransform badgeRect = badgeTransform as RectTransform;
            НастроитьRectКарточки(
                badgeRect, topTransform,
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f),
                Vector2.zero, Vector2.zero);
            badgeRect.sizeDelta = new Vector2(174f, 32f);
            badgeRect.anchoredPosition = Vector2.zero;

            Image badgeImage = фонЛенты.GetComponent<Image>();
            if (badgeImage == null) badgeImage = фонЛенты.AddComponent<Image>();
            badgeImage.color = new Color32(229, 57, 53, 255);
            badgeImage.raycastTarget = false;
            badgeImage.maskable = true;

            НастроитьRectКарточки(
                текстНовыйРекорд.rectTransform, badgeTransform,
                Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f),
                new Vector2(5f, 1f),
                new Vector2(-5f, -1f));
            НастроитьВидТекстаКарточки(текстНовыйРекорд, 17f, Color.white);
            текстНовыйРекорд.alignment = TextAlignmentOptions.Center;
            фонЛенты.SetActive(false);
        }

        // Убираем влияние старых вспомогательных иконок, если они остались в префабе.
        Transform oldCoin = infoTransform.Find("ИконкаМонеты");
        if (oldCoin != null) oldCoin.gameObject.SetActive(false);
        Transform oldWeight = infoTransform.Find("ИконкаВеса");
        if (oldWeight != null) oldWeight.gameObject.SetActive(false);

        // Рамка растягивается по корню и не участвует в расчёте layout.
        Transform frame = transform.Find("Рамка");
        if (frame is RectTransform frameRect)
        {
            НастроитьRectКарточки(
                frameRect, root,
                Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            Image frameImage = frame.GetComponent<Image>();
            if (frameImage != null)
            {
                frameImage.type = Image.Type.Sliced;
                frameImage.pixelsPerUnitMultiplier = 1f;
                frameImage.preserveAspect = false;
                frameImage.raycastTarget = false;
                frameImage.maskable = true;
            }
            frameRect.SetAsLastSibling();
        }

        if (название != null) название.gameObject.SetActive(true);
        if (ценаText != null) ценаText.gameObject.SetActive(true);
        if (весText != null) весText.gameObject.SetActive(true);

        разметкаИсправлена = true;
    }

    private static void НастроитьRectКарточки(
        RectTransform rect,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        if (rect == null || parent == null) return;

        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void НастроитьВидТекстаКарточки(
        TMP_Text text, float fontSize, Color color)
    {
        if (text == null) return;

        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = color;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.enableAutoSizing = false;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.richText = true;
        text.raycastTarget = false;
        text.margin = Vector4.zero;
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