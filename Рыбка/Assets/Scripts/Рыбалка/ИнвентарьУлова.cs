using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ИнвентарьУлова : MonoBehaviour
{
    [Header("Ссылки на управление")]
    [SerializeField] private МенюИгры менюИгры;

    [Header("UI")]
    public GameObject панельУлова;
    public Animator панельAnimator;
    public Image иконкаUI;
    public TMP_Text названиеUI;
    public TMP_Text описаниеUI;
    public TMP_Text редкость;
    public TMP_Text вид;
    public TMP_Text стоимость;
    public TMP_Text вес;

    [Header("Список предметов")]
    public List<Предмет> пойманныеПредметы = new List<Предмет>();

    [Header("Ссылки")]
    public УправлениеПоплавком управление;
    public СтопДляИнвентаря стоп;
    public ВизуалДляПролистывания визуал;
    public ХранениеТекстаЦвет цвет;
    public ХранениеТекстаЦвет описание;
    public ХранениеТекстаЦвет весомость;
    public Удочка удочка;

    [Header("Полученные данные по поимке")]
    public List<float> полученныеВесы;
    public List<float> полученныеЦены;
    private int текущийИндекс = 0;
    private ИгрокКамера камераИгрока;
    private bool камераМоглаДвигатьсяДоОкна;
    private bool окноЗакрывается;
    private Coroutine корутинаПаузы;

    [Header("Адаптивное оформление окна улова")]
    [SerializeField] private float максимальнаяШиринаНазвания = 640f;
    [SerializeField] private float ширинаОписания = 700f;
    [SerializeField] private float максимальнаяШиринаРТС = 720f;
    [SerializeField] private float отступМеждуБлоками = 58f;

    private bool адаптивнаяВерсткаНастроена;
    private RectTransform кореньНазвания;
    private RectTransform фонНазвания;
    private RectTransform рамкаНазвания;
    private RectTransform кореньРТС;
    private RectTransform рамкаРТС;
    private RectTransform кореньВеса;
    private RectTransform содержимоеВеса;
    private RectTransform кореньОписания;
    private RectTransform фонОписания;
    private RectTransform рамкаОписания;
    private TMP_Text заголовокОписания;
    private Image разделительОписания;
    private TMP_Text значокВеса;


    [Header("График")]
    public Transform графикParent; // пустой объект на панели для линий
    public GameObject префабТочки; // маленькая UI Image или Sprite для точек
    public int количествоТочек = 20; // сколько точек строим
    [Header("Система рекордов")]
    public ЗаписьРекордов записьРекордов;

    public Color красный;
    public Color золотой;
    public Color зелёный;
    public GameObject весобъект;
    public GameObject график;
    public Transform игрок;
    public bool звук;

    private void Start()
    {
        НастроитьАдаптивнуюВерстку();
        ОбновитьРазмерыАдаптивныхПанелей();
    }

    private void Update()
    {
        // Перелистывание карточек работает только пока окно улова открыто.
        // После закрытия окна ввод не должен менять скрытую карточку во время возврата.
        if (панельУлова == null || !панельУлова.activeSelf)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            StartCoroutine(ЗакрытьСАнимацией());

        if (Input.GetKeyDown(KeyCode.D)) ПоказатьСледующий();
        if (Input.GetKeyDown(KeyCode.A)) ПоказатьПредыдущий();
    }

    public void ПоказатьУлов()
    {
        if (!звук)
        {
            звук = true;
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ПоймалиРыбу", игрок.position);
        }
 


        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьТекущийЯзык;

        удочка = управление != null && управление.переходник != null
            ? управление.переходник.удочка
            : null;

        // Автоматическое подплытие не блокирует инвентарь.
        // Блокировку включаем только сейчас, когда окно результата уже открыто.
        if (удочка != null && удочка.инвентарь != null)
            удочка.инвентарь.Стоп = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        стоп.Стоп = true;

        // На время окна улова блокируем только вращение камеры, не движение игрока.
        // Блокируем именно тот экземпляр камеры, который вызывается из PlayerMovment.
        PlayerMovment игрокДвижения = FindObjectOfType<PlayerMovment>();
        камераИгрока = игрокДвижения != null && игрокДвижения.камера != null
            ? игрокДвижения.камера
            : FindObjectOfType<ИгрокКамера>();

        if (камераИгрока != null)
        {
            камераМоглаДвигатьсяДоОкна = камераИгрока.canMove;
            камераИгрока.canMove = false;
        }

        ИгрокКамера.блокировкаВращенияИзОкнаУлова = true;
        окноЗакрывается = false;

        пойманныеПредметы = управление.GetComponent<КорневаяСистемаУправленияПоплавком>().ПолучитьКомпонентДанныхПоПоимке().пойманныеПредметы;
        визуал.пойманныеПредметы = пойманныеПредметы;

        if (пойманныеПредметы == null || пойманныеПредметы.Count == 0)
        {
            Debug.Log("Нет пойманных предметов");
            ИгрокКамера.блокировкаВращенияИзОкнаУлова = false;
            if (камераИгрока != null)
                камераИгрока.canMove = камераМоглаДвигатьсяДоОкна;
        камераИгрока = null;
            return;
        }

        текущийИндекс = 0;
        панельУлова.SetActive(true);

        if (панельAnimator != null) панельAnimator.Play("Открыта");

        if (корутинаПаузы != null)
            StopCoroutine(корутинаПаузы);
        корутинаПаузы = StartCoroutine(ТормозимЧерезПаузы());

        if (записьРекордов != null)
        {
            for (int i = 0; i < пойманныеПредметы.Count; i++)
            {
                Предмет item = пойманныеПредметы[i];
                float весПредмета = (i < полученныеВесы.Count) ? полученныеВесы[i] : 0f;
                float ценаПредмета = (i < полученныеЦены.Count) ? полученныеЦены[i] : 0f;

                записьРекордов.ДобавитьИлиОбновитьРекорд(item, весПредмета, ценаПредмета);
            }
        }



        ОбновитьUI();
     
    }
    private void ОбновитьТекущийЯзык()
    {
        if (пойманныеПредметы == null || пойманныеПредметы.Count == 0) return;

        Предмет item = пойманныеПредметы[текущийИндекс];

        // Название и описание
        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            названиеUI.text = item.названиеРУ;
            описаниеUI.text = item.описаниеРУ;

            // ЛОКАЛИЗАЦИЯ РЕДКОСТИ И ВИДА
            редкость.text = item.редкость.ToString();
            вид.text = item.вид.ToString();
        }
        else
        {
            названиеUI.text = item.названиеEN;
            описаниеUI.text = item.описаниеEN;

            // ЛОКАЛИЗАЦИЯ РЕДКОСТИ И ВИДА
            редкость.text = item.редкостьen.ToString();
            вид.text = item.видEn.ToString();
        }

        if (адаптивнаяВерсткаНастроена)
            ОбновитьРазмерыАдаптивныхПанелей();
    }
    public void ЦенаИВес(List<float> веса, List<float> цены)
    {
        полученныеВесы = веса;
        полученныеЦены = цены;
    }

    private IEnumerator ТормозимЧерезПаузы()
    {
        yield return new WaitForSecondsRealtime(0.6f);

        // Если окно уже закрыли, нельзя замораживать игру запоздалой корутиной.
        if (панельУлова == null || !панельУлова.activeInHierarchy)
        {
            корутинаПаузы = null;
            yield break;
        }

        Time.timeScale = 0f;
        корутинаПаузы = null;
        Debug.Log("Время остановлено");
    }

    private void ОбновитьUI()
    {
        визуал.ОбновитьКнопки(текущийИндекс);

        if (пойманныеПредметы == null || пойманныеПредметы.Count == 0) return;

        Предмет item = пойманныеПредметы[текущийИндекс];

        // Обновляем UI
        иконкаUI.sprite = item.иконка;

        ОбновитьТекущийЯзык();




       

        float весПредмета = 0f;
        float ценаПредмета = 0f;

        if (item.вид == Вид.Рыба || item.Рыба)
        {
            if (текущийИндекс < полученныеВесы.Count)
                весПредмета = полученныеВесы[текущийИндекс];

            string единица = ВесЛокализация.GetLocalized(item.Вес, ЯзыкСистемы.инстанс.текущийЯзык);
            вес.text = $"{весПредмета:F2} {единица}";
            весобъект.SetActive(true);
        }
        else
        {
            вес.text = " ";
            весобъект.SetActive(false);
        }

        if (текущийИндекс < полученныеЦены.Count)
            ценаПредмета = полученныеЦены[текущийИндекс];

        стоимость.text = $"{ценаПредмета:F2} $";

        // Цвета
        цвет.ПрименитьЦвета();
        описание.ПрименитьЦвета();
        весомость.ПрименитьЦветЕслиЕстьСлово();

        НастроитьАдаптивнуюВерстку();
        ОбновитьРазмерыАдаптивныхПанелей();

        // ЧИСТИМ старый график
        foreach (Transform child in графикParent)
            Destroy(child.gameObject);

        НарисоватьСеткуГрафика();

        // РИСУЕМ новый
        if (item.вид == Вид.Рыба || item.Рыба)
        {
            НарисоватьЛиниюМинСтоимость();
            НарисоватьЛиниюМаксСтоимость();
            if (текущийИндекс < полученныеЦены.Count)
                НарисоватьЛиниюЦенаПредмета(полученныеЦены[текущийИндекс], item);
            график.SetActive(true);
        }
        else
        {
            график.SetActive(false);
        }
    }



    public static class ВесЛокализация
    {
        public static string GetLocalized(Вес вес, ЯзыкСистемы.Язык язык)
        {
            switch (язык)
            {
                case ЯзыкСистемы.Язык.Русский:
                    switch (вес)
                    {
                        case Вес.Гр: return "Гр";
                        case Вес.Кг: return "Кг";
                        case Вес.Цн: return "Цн";
                        case Вес.Тн: return "т";
                    }
                    break;

                case ЯзыкСистемы.Язык.English:
                    switch (вес)
                    {
                        case Вес.Гр: return "g";
                        case Вес.Кг: return "kg";
                        case Вес.Цн: return "cwt";
                        case Вес.Тн: return "t";
                    }
                    break;
            }

            return вес.ToString(); // на всякий случай
        }
    }

    private void НарисоватьЛиниюМинСтоимость()
    {
        НарисоватьОтрезок(Vector2.zero, new Vector2(510f, 0f), золотой, 3.5f, false);
    }

    private void НарисоватьЛиниюМаксСтоимость()
    {
        Color верхняяГраница = красный;
        верхняяГраница.a = 0.32f;
        НарисоватьЛоманую(400f, верхняяГраница, 2f, false);
    }

    private void НарисоватьЛиниюЦенаПредмета(float цена, Предмет item)
    {
        float tЦена = Mathf.InverseLerp(item.МинСтоимость, item.МаксСтоимость, цена);
        float высота = Mathf.Lerp(2f, 400f, tЦена);
        НарисоватьЛоманую(высота, зелёный, 3.5f, true);
    }

    private void СоздатьТочку(float x, float y, Color color)
    {
        GameObject точка = Instantiate(префабТочки, графикParent);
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

    public void ПоказатьСледующий()
    {
        if (пойманныеПредметы.Count == 0) return;
        if (текущийИндекс >= пойманныеПредметы.Count - 1) return;

        текущийИндекс++;
        ОбновитьUI();
    }

    public void ПоказатьПредыдущий()
    {
        if (пойманныеПредметы.Count == 0) return;
        if (текущийИндекс <= 0) return;

        текущийИндекс--;
        ОбновитьUI();
    }

    public void ЗакрытьУлов()
    {
        StartCoroutine(ЗакрытьСАнимацией());
    }

    private void ОчиститьГрафик()
    {
        foreach (Transform child in графикParent)
            Destroy(child.gameObject);
    }

    private IEnumerator ЗакрытьСАнимацией()
    {
        // Один общий путь закрытия для кнопки OK и клавиши Escape.
        // Повторный вызов не должен повторно выбрасывать добычу или сбрасывать цикл.
        if (окноЗакрывается)
            yield break;

        окноЗакрывается = true;

        if (корутинаПаузы != null)
        {
            StopCoroutine(корутинаПаузы);
            корутинаПаузы = null;
        }

        if (панельУлова != null)
            панельУлова.SetActive(false);

        Time.timeScale = 1f;
        ИгрокКамера.блокировкаВращенияИзОкнаУлова = false;

        if (камераИгрока != null)
            камераИгрока.canMove = камераМоглаДвигатьсяДоОкна;

        if (менюИгры != null)
            менюИгры.ВосстановитьУправлениеПослеEscape();

        if (удочка != null)
        {
           

            // После диагностики возвращаем поплавок в исходное положение.
            удочка.КорневаяСистема.ВосстановитьНачальноеПоложениеПоплавка();

            if (удочка.инвентарь != null)
                удочка.инвентарь.Стоп = false;
        }

        // Сбрасываем состояние и при OK, и при Escape.
        // Иначе после Escape флаги остаются true и блокируют повторное сматывание.
        if (управление != null)
        {
            управление.Победа();
            управление.GetComponent<КорневаяСистемаУправленияПоплавком>().СброситьСостояниеЦиклаПослеПобеды();
        }

        Debug.Log(
            "[УЛОВ] Окно закрыто. Состояние цикла сброшено: " +
            "окноУловаОткрыто=" +
            (управление != null && управление.окноУловаОткрыто) +
            ", выполняетсяЗавершениеПоимки=" +
            (управление != null && управление.выполняетсяЗавершениеПоимки));

        удочка = null;
        камераИгрока = null;

        if (панельAnimator != null)
            панельAnimator.Play("Закрыта");

        звук = false;

        yield return new WaitForSecondsRealtime(0.5f);

        // Отложенное закрытие окна улова не должно перехватывать курсор
        // у уже открытого главного меню.
        bool менюОткрыто = менюИгры != null &&
            менюИгры.главноеМеню != null &&
            менюИгры.главноеМеню.activeInHierarchy;

        Cursor.visible = менюОткрыто ? true : false;
        Cursor.lockState = менюОткрыто
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        окноЗакрывается = false;
    }

    private void НастроитьАдаптивнуюВерстку()
    {
        if (адаптивнаяВерсткаНастроена || панельУлова == null)
            return;

        if (названиеUI == null || описаниеUI == null || редкость == null ||
            вид == null || стоимость == null || вес == null)
            return;

        кореньНазвания = названиеUI.rectTransform.parent != null
            ? названиеUI.rectTransform.parent.parent as RectTransform
            : null;
        фонНазвания = названиеUI.rectTransform.parent as RectTransform;
        кореньРТС = редкость.transform.parent as RectTransform;
        кореньВеса = вес.transform.parent as RectTransform;
        фонОписания = описаниеUI.rectTransform.parent as RectTransform;
        кореньОписания = фонОписания != null
            ? фонОписания.parent as RectTransform
            : null;

        if (кореньНазвания == null || фонНазвания == null || кореньРТС == null ||
            кореньВеса == null || кореньОписания == null || фонОписания == null)
            return;

        рамкаНазвания = НайтиДочернийПоФрагменту("Рамка", "Название") as RectTransform;
        рамкаРТС = НайтиДочернийПоФрагменту("Рамка", "Панель редкости") as RectTransform;

        // Название: содержимое измеряется по TMP, а фон и рамка повторяют его размер.
        HorizontalLayoutGroup названиеLayout = ПолучитьИлиДобавить<HorizontalLayoutGroup>(фонНазвания.gameObject);
        названиеLayout.padding = new RectOffset(20, 20, 9, 9);
        названиеLayout.spacing = 0;
        названиеLayout.childAlignment = TextAnchor.MiddleCenter;
        названиеLayout.childControlWidth = true;
        названиеLayout.childControlHeight = true;
        названиеLayout.childForceExpandWidth = false;
        названиеLayout.childForceExpandHeight = false;

        ContentSizeFitter названиеFitter = ПолучитьИлиДобавить<ContentSizeFitter>(фонНазвания.gameObject);
        названиеFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        названиеFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        НастроитьTMP(названиеUI, 26f, 18f, 26f, true, TextAlignmentOptions.Center);
        LayoutElement названиеElement = ПолучитьИлиДобавить<LayoutElement>(названиеUI.gameObject);
        названиеElement.flexibleWidth = 0f;
        названиеElement.flexibleHeight = 0f;

        Image названиеФонImage = фонНазвания.GetComponent<Image>();
        if (названиеФонImage != null)
        {
            названиеФонImage.type = Image.Type.Sliced;
            названиеФонImage.color = new Color(0.10f, 0.16f, 0.16f, 0.98f);
            названиеФонImage.raycastTarget = false;
        }

        // РТС: три независимых поля распределяются горизонтально и получают одинаковые интервалы.
        кореньРТС.localScale = Vector3.one;
        HorizontalLayoutGroup rtsLayout = ПолучитьИлиДобавить<HorizontalLayoutGroup>(кореньРТС.gameObject);
        rtsLayout.padding = new RectOffset(16, 16, 7, 7);
        rtsLayout.spacing = 12f;
        rtsLayout.childAlignment = TextAnchor.MiddleCenter;
        rtsLayout.childControlWidth = true;
        rtsLayout.childControlHeight = true;
        rtsLayout.childForceExpandWidth = true;
        rtsLayout.childForceExpandHeight = false;

        ContentSizeFitter rtsFitter = ПолучитьИлиДобавить<ContentSizeFitter>(кореньРТС.gameObject);
        rtsFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        rtsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        НастроитьПолеРТС(редкость);
        НастроитьПолеРТС(стоимость);
        НастроитьПолеРТС(вид);

        Image rtsBackground = кореньРТС.GetComponent<Image>();
        if (rtsBackground != null)
        {
            rtsBackground.type = Image.Type.Sliced;
            rtsBackground.color = new Color(0.08f, 0.14f, 0.15f, 0.98f);
            rtsBackground.raycastTarget = false;
        }

        // Вес: отдельный внутренний горизонтальный контейнер, фон и рамка остаются декоративными слоями.
        кореньВеса.localScale = Vector3.one;
        Transform найденныйКонтейнер = кореньВеса.Find("Содержимое веса");
        if (найденныйКонтейнер == null)
        {
            GameObject контейнер = new GameObject("Содержимое веса", typeof(RectTransform));
            найденныйКонтейнер = контейнер.transform;
            найденныйКонтейнер.SetParent(кореньВеса, false);
        }
        содержимоеВеса = найденныйКонтейнер as RectTransform;

        if (вес.transform.parent != содержимоеВеса)
            вес.transform.SetParent(содержимоеВеса, false);

        значокВеса = содержимоеВеса.Find("Значок веса") != null
            ? содержимоеВеса.Find("Значок веса").GetComponent<TMP_Text>()
            : null;
        if (значокВеса == null)
        {
            GameObject значок = new GameObject("Значок веса", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            значок.transform.SetParent(содержимоеВеса, false);
            значокВеса = значок.GetComponent<TextMeshProUGUI>();
        }
        значокВеса.text = "⚖";
        значокВеса.transform.SetAsFirstSibling();
        значокВеса.font = вес.font;
        значокВеса.fontSize = 24f;
        значокВеса.color = new Color(0.91f, 0.75f, 0.39f, 1f);
        значокВеса.alignment = TextAlignmentOptions.Center;
        значокВеса.raycastTarget = false;

        HorizontalLayoutGroup весLayout = ПолучитьИлиДобавить<HorizontalLayoutGroup>(содержимоеВеса.gameObject);
        весLayout.padding = new RectOffset(12, 12, 5, 5);
        весLayout.spacing = 9f;
        весLayout.childAlignment = TextAnchor.MiddleCenter;
        весLayout.childControlWidth = true;
        весLayout.childControlHeight = true;
        весLayout.childForceExpandWidth = false;
        весLayout.childForceExpandHeight = true;

        ContentSizeFitter весFitter = ПолучитьИлиДобавить<ContentSizeFitter>(содержимоеВеса.gameObject);
        весFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        весFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        LayoutElement значокElement = ПолучитьИлиДобавить<LayoutElement>(значокВеса.gameObject);
        значокElement.preferredWidth = 30f;
        значокElement.minWidth = 30f;
        значокElement.flexibleWidth = 0f;

        НастроитьTMP(вес, 25f, 18f, 26f, false, TextAlignmentOptions.MidlineLeft);
        LayoutElement весElement = ПолучитьИлиДобавить<LayoutElement>(вес.gameObject);
        весElement.minWidth = 110f;
        весElement.flexibleWidth = 1f;

        // Описание: карточка с заголовком, золотым разделителем и внутренними отступами.
        VerticalLayoutGroup описаниеLayout = ПолучитьИлиДобавить<VerticalLayoutGroup>(фонОписания.gameObject);
        описаниеLayout.padding = new RectOffset(20, 20, 14, 14);
        описаниеLayout.spacing = 8f;
        описаниеLayout.childAlignment = TextAnchor.UpperLeft;
        описаниеLayout.childControlWidth = true;
        описаниеLayout.childControlHeight = true;
        описаниеLayout.childForceExpandWidth = true;
        описаниеLayout.childForceExpandHeight = false;

        ContentSizeFitter описаниеFitter = ПолучитьИлиДобавить<ContentSizeFitter>(фонОписания.gameObject);
        описаниеFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        описаниеFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        НастроитьTMP(описаниеUI, 20f, 15f, 20f, true, TextAlignmentOptions.TopLeft);
        LayoutElement описаниеElement = ПолучитьИлиДобавить<LayoutElement>(описаниеUI.gameObject);
        описаниеElement.flexibleWidth = 1f;
        описаниеElement.flexibleHeight = 0f;

        Transform найденныйЗаголовок = фонОписания.Find("Заголовок описания");
        if (найденныйЗаголовок == null)
        {
            GameObject заголовок = new GameObject("Заголовок описания", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            найденныйЗаголовок = заголовок.transform;
            найденныйЗаголовок.SetParent(фонОписания, false);
        }
        заголовокОписания = найденныйЗаголовок.GetComponent<TMP_Text>();
        заголовокОписания.text = "✦  ОПИСАНИЕ  ✦";
        заголовокОписания.font = описаниеUI.font;
        заголовокОписания.fontSize = 18f;
        заголовокОписания.color = new Color(0.91f, 0.76f, 0.43f, 1f);
        заголовокОписания.alignment = TextAlignmentOptions.Left;
        заголовокОписания.raycastTarget = false;
        ПолучитьИлиДобавить<LayoutElement>(заголовокОписания.gameObject).preferredHeight = 26f;

        Transform найденныйРазделитель = фонОписания.Find("Золотой разделитель");
        if (найденныйРазделитель == null)
        {
            GameObject разделитель = new GameObject("Золотой разделитель", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            найденныйРазделитель = разделитель.transform;
            найденныйРазделитель.SetParent(фонОписания, false);
        }
        разделительОписания = найденныйРазделитель.GetComponent<Image>();
        разделительОписания.color = new Color(0.76f, 0.61f, 0.31f, 0.8f);
        разделительОписания.raycastTarget = false;
        ПолучитьИлиДобавить<LayoutElement>(разделительОписания.gameObject).preferredHeight = 2f;

        заголовокОписания.transform.SetAsFirstSibling();
        разделительОписания.transform.SetSiblingIndex(1);
        описаниеUI.transform.SetAsLastSibling();

        Image описаниеФонImage = фонОписания.GetComponent<Image>();
        if (описаниеФонImage != null)
        {
            описаниеФонImage.type = Image.Type.Sliced;
            описаниеФонImage.color = new Color(0.055f, 0.105f, 0.115f, 0.98f);
            описаниеФонImage.raycastTarget = false;
        }

        Image источникРамки = рамкаРТС != null ? рамкаРТС.GetComponent<Image>() : null;
        if (источникРамки != null && источникРамки.sprite != null)
        {
            Transform найденнаяРамка = кореньОписания.Find("Золотая рамка описания");
            if (найденнаяРамка == null)
            {
                GameObject рамка = new GameObject("Золотая рамка описания", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                найденнаяРамка = рамка.transform;
                найденнаяРамка.SetParent(кореньОписания, false);
            }
            рамкаОписания = найденнаяРамка as RectTransform;
            Image рамкаImage = рамкаОписания.GetComponent<Image>();
            рамкаImage.sprite = источникРамки.sprite;
            рамкаImage.type = Image.Type.Sliced;
            рамкаImage.color = Color.white;
            рамкаImage.raycastTarget = false;
            рамкаОписания.SetAsLastSibling();
        }

        НастроитьГрафическиеРамки();
        адаптивнаяВерсткаНастроена = true;
    }

    private void ОбновитьРазмерыАдаптивныхПанелей()
    {
        if (!адаптивнаяВерсткаНастроена)
            return;

        float высотаНазвания = 72f;
        if (названиеUI != null && кореньНазвания != null && фонНазвания != null)
        {
            названиеUI.enableWordWrapping = true;
            названиеUI.enableAutoSizing = true;
            названиеUI.fontSizeMin = 18f;
            названиеUI.fontSizeMax = 26f;
            названиеUI.overflowMode = TextOverflowModes.Overflow;
            названиеUI.ForceMeshUpdate();

            float ширинаТекста = Mathf.Max(140f, названиеUI.GetPreferredValues(
                названиеUI.text, максимальнаяШиринаНазвания - 44f, Mathf.Infinity).x);
            ширинаТекста = Mathf.Min(ширинаТекста, максимальнаяШиринаНазвания - 44f);
            float высотаТекста = Mathf.Clamp(названиеUI.GetPreferredValues(
                названиеUI.text, ширинаТекста, Mathf.Infinity).y, 28f, 118f);

            float ширина = Mathf.Clamp(ширинаТекста + 44f, 230f, максимальнаяШиринаНазвания);
            высотаНазвания = Mathf.Clamp(высотаТекста + 24f, 58f, 145f);

            LayoutElement element = ПолучитьИлиДобавить<LayoutElement>(названиеUI.gameObject);
            element.preferredWidth = ширинаТекста;
            element.preferredHeight = высотаТекста;
            кореньНазвания.localScale = Vector3.one;
            кореньНазвания.anchorMin = new Vector2(0.5f, 0.5f);
            кореньНазвания.anchorMax = new Vector2(0.5f, 0.5f);
            кореньНазвания.pivot = new Vector2(0.5f, 0.5f);
            кореньНазвания.anchoredPosition = new Vector2(0f, 690f);
            кореньНазвания.sizeDelta = new Vector2(ширина, высотаНазвания);
            LayoutElement кореньНазваниеElement = ПолучитьИлиДобавить<LayoutElement>(кореньНазвания.gameObject);
            кореньНазваниеElement.minWidth = 230f;
            кореньНазваниеElement.preferredWidth = ширина;
            кореньНазваниеElement.minHeight = 58f;
            кореньНазваниеElement.preferredHeight = высотаНазвания;
            фонНазвания.localScale = Vector3.one;
            фонНазвания.anchorMin = new Vector2(0.5f, 0.5f);
            фонНазвания.anchorMax = new Vector2(0.5f, 0.5f);
            фонНазвания.pivot = new Vector2(0.5f, 0.5f);
            фонНазвания.anchoredPosition = Vector2.zero;
            фонНазвания.sizeDelta = new Vector2(ширина, высотаНазвания);
            НастроитьРамку(рамкаНазвания, кореньНазвания);
            названиеUI.rectTransform.localScale = Vector3.one;
        }

        const float размерИконки = 118f;
        float yИконки = 690f - высотаНазвания * 0.5f - отступМеждуБлоками - размерИконки * 0.5f;
        Transform фонИконки = НайтиДочернийПоФрагменту("Фон иконки", null);
        Transform рамкаИконки = НайтиДочернийПоФрагменту("Рамка", "Фон иконки");
        Transform иконка = иконкаUI != null ? иконкаUI.transform : null;
        НастроитьЭлементИконки(фонИконки as RectTransform, new Vector2(0f, yИконки), new Vector2(136f, 136f));
        НастроитьЭлементИконки(рамкаИконки as RectTransform, new Vector2(0f, yИконки), new Vector2(136f, 136f));
        НастроитьЭлементИконки(иконка as RectTransform, new Vector2(0f, yИконки), new Vector2(112f, 112f));

        float высотаРТС = 58f;
        float желаемаяШиринаРТС = редкость.GetPreferredValues(редкость.text).x +
            стоимость.GetPreferredValues(стоимость.text).x +
            вид.GetPreferredValues(вид.text).x + 80f;
        float ширинаРТС = Mathf.Clamp(желаемаяШиринаРТС, 420f, максимальнаяШиринаРТС);
        float yРТС = yИконки - размерИконки * 0.5f - отступМеждуБлоками - высотаРТС * 0.5f;
        if (кореньРТС != null)
        {
            кореньРТС.localScale = Vector3.one;
            кореньРТС.anchorMin = new Vector2(0.5f, 0.5f);
            кореньРТС.anchorMax = new Vector2(0.5f, 0.5f);
            кореньРТС.pivot = new Vector2(0.5f, 0.5f);
            кореньРТС.sizeDelta = new Vector2(ширинаРТС, высотаРТС);
            LayoutElement rtsRootElement = ПолучитьИлиДобавить<LayoutElement>(кореньРТС.gameObject);
            rtsRootElement.minWidth = 420f;
            rtsRootElement.preferredWidth = ширинаРТС;
            rtsRootElement.minHeight = высотаРТС;
            rtsRootElement.preferredHeight = высотаРТС;
            кореньРТС.anchoredPosition = new Vector2(0f, yРТС);
            if (рамкаРТС != null)
            {
                рамкаРТС.localScale = Vector3.one;
                рамкаРТС.sizeDelta = кореньРТС.sizeDelta;
                рамкаРТС.anchoredPosition = кореньРТС.anchoredPosition;
            }
        }

        float высотаВеса = 56f;
        float yВеса = yРТС - высотаРТС * 0.5f - 22f - высотаВеса * 0.5f;
        if (кореньВеса != null)
        {
            кореньВеса.localScale = Vector3.one;
            кореньВеса.anchorMin = new Vector2(0.5f, 0.5f);
            кореньВеса.anchorMax = new Vector2(0.5f, 0.5f);
            кореньВеса.pivot = new Vector2(0.5f, 0.5f);
            кореньВеса.sizeDelta = new Vector2(250f, высотаВеса);
            LayoutElement weightRootElement = ПолучитьИлиДобавить<LayoutElement>(кореньВеса.gameObject);
            weightRootElement.minWidth = 200f;
            weightRootElement.preferredWidth = 250f;
            weightRootElement.minHeight = высотаВеса;
            weightRootElement.preferredHeight = высотаВеса;
            кореньВеса.anchoredPosition = new Vector2(0f, yВеса);
            if (содержимоеВеса != null)
            {
                содержимоеВеса.anchorMin = new Vector2(0.5f, 0.5f);
                содержимоеВеса.anchorMax = new Vector2(0.5f, 0.5f);
                содержимоеВеса.pivot = new Vector2(0.5f, 0.5f);
                содержимоеВеса.anchoredPosition = Vector2.zero;
                содержимоеВеса.sizeDelta = new Vector2(220f, 44f);
                содержимоеВеса.localScale = Vector3.one;
            }
            foreach (Transform child in кореньВеса)
            {
                if (child.name == "Panel" || child.name.StartsWith("Рамка"))
                {
                    RectTransform layer = child as RectTransform;
                    if (layer != null)
                    {
                        layer.anchorMin = Vector2.zero;
                        layer.anchorMax = Vector2.one;
                        layer.offsetMin = Vector2.zero;
                        layer.offsetMax = Vector2.zero;
                        layer.localScale = Vector3.one;
                    }
                    Image image = child.GetComponent<Image>();
                    if (image != null)
                    {
                        image.type = Image.Type.Sliced;
                        image.raycastTarget = false;
                        if (child.name == "Panel")
                            image.color = new Color(0.075f, 0.13f, 0.14f, 0.98f);
                    }
                }
            }
        }

        float ширинаОписание = Mathf.Max(420f, ширинаОписания);
        float высотаОписание = 150f;
        if (описаниеUI != null)
        {
            описаниеUI.enableWordWrapping = true;
            описаниеUI.enableAutoSizing = true;
            описаниеUI.fontSizeMin = 15f;
            описаниеUI.fontSizeMax = 20f;
            описаниеUI.overflowMode = TextOverflowModes.Overflow;
            описаниеUI.ForceMeshUpdate();

            Vector2 preferred = описаниеUI.GetPreferredValues(
                описаниеUI.text, ширинаОписание - 48f, Mathf.Infinity);
            float текстВысота = Mathf.Clamp(preferred.y, 36f, 440f);
            ПолучитьИлиДобавить<LayoutElement>(описаниеUI.gameObject).preferredHeight = текстВысота;
            высотаОписание = Mathf.Clamp(текстВысота + 78f, 132f, 500f);
        }

        float yОписание = yВеса - высотаВеса * 0.5f - 26f - высотаОписание * 0.5f;
        if (кореньОписания != null)
        {
            кореньОписания.localScale = Vector3.one;
            кореньОписания.anchorMin = new Vector2(0.5f, 0.5f);
            кореньОписания.anchorMax = new Vector2(0.5f, 0.5f);
            кореньОписания.pivot = new Vector2(0.5f, 0.5f);
            кореньОписания.sizeDelta = new Vector2(ширинаОписание, высотаОписание);
            LayoutElement descriptionRootElement = ПолучитьИлиДобавить<LayoutElement>(кореньОписания.gameObject);
            descriptionRootElement.minWidth = 420f;
            descriptionRootElement.preferredWidth = ширинаОписание;
            descriptionRootElement.minHeight = 132f;
            descriptionRootElement.preferredHeight = высотаОписание;
            кореньОписания.anchoredPosition = new Vector2(0f, yОписание);
        }
        if (фонОписания != null)
        {
            фонОписания.localScale = Vector3.one;
            фонОписания.anchorMin = new Vector2(0.5f, 0.5f);
            фонОписания.anchorMax = new Vector2(0.5f, 0.5f);
            фонОписания.anchoredPosition = Vector2.zero;
            фонОписания.sizeDelta = new Vector2(ширинаОписание, высотаОписание);
        }
        if (рамкаОписания != null)
        {
            рамкаОписания.anchorMin = Vector2.zero;
            рамкаОписания.anchorMax = Vector2.one;
            рамкаОписания.offsetMin = Vector2.zero;
            рамкаОписания.offsetMax = Vector2.zero;
            рамкаОписания.localScale = Vector3.one;
        }

        if (фонНазвания != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(фонНазвания);
        if (кореньРТС != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(кореньРТС);
        if (содержимоеВеса != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(содержимоеВеса);
        if (фонОписания != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(фонОписания);

        if (рамкаНазвания != null && кореньНазвания != null)
        {
            рамкаНазвания.anchoredPosition = кореньНазвания.anchoredPosition;
            рамкаНазвания.sizeDelta = кореньНазвания.sizeDelta;
        }
        if (рамкаРТС != null && кореньРТС != null)
        {
            рамкаРТС.anchoredPosition = кореньРТС.anchoredPosition;
            рамкаРТС.sizeDelta = кореньРТС.sizeDelta;
        }

        Canvas.ForceUpdateCanvases();
    }

    private void НастроитьГрафическиеРамки()
    {
        if (график == null)
            return;

        foreach (Transform child in график.transform)
        {
            Image image = child.GetComponent<Image>();
            if (image == null)
                continue;

            image.raycastTarget = false;
            if (child.name.StartsWith("Рамка") || child.name == "Panel" || child.name.StartsWith("Panel"))
                image.type = Image.Type.Sliced;
        }
    }

    private void НастроитьПолеРТС(TMP_Text поле)
    {
        if (поле == null)
            return;

        НастроитьTMP(поле, 20f, 15f, 22f, false, TextAlignmentOptions.Center);
        LayoutElement element = ПолучитьИлиДобавить<LayoutElement>(поле.gameObject);
        element.minWidth = 110f;
        element.preferredWidth = Mathf.Max(120f, поле.GetPreferredValues(поле.text).x + 24f);
        element.flexibleWidth = 1f;
        element.flexibleHeight = 0f;
    }

    private void НастроитьTMP(TMP_Text текст, float размер, float минимум, float максимум,
        bool перенос, TextAlignmentOptions выравнивание)
    {
        if (текст == null)
            return;

        текст.enableWordWrapping = перенос;
        текст.enableAutoSizing = true;
        текст.fontSize = размер;
        текст.fontSizeMin = минимум;
        текст.fontSizeMax = максимум;
        текст.alignment = выравнивание;
        текст.overflowMode = TextOverflowModes.Overflow;
        текст.raycastTarget = false;
        текст.rectTransform.localScale = Vector3.one;
    }

    private void НастроитьЭлементИконки(RectTransform rect, Vector2 позиция, Vector2 размер)
    {
        if (rect == null)
            return;

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = позиция;
        rect.sizeDelta = размер;
        rect.localScale = Vector3.one;

        Image image = rect.GetComponent<Image>();
        if (image != null)
        {
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }
    }

    private void НастроитьРамку(RectTransform рамка, RectTransform цель)
    {
        if (рамка == null || цель == null)
            return;

        рамка.localScale = Vector3.one;
        рамка.anchorMin = цель.anchorMin;
        рамка.anchorMax = цель.anchorMax;
        рамка.pivot = цель.pivot;
        рамка.anchoredPosition = цель.anchoredPosition;
        рамка.sizeDelta = цель.sizeDelta;

        Image image = рамка.GetComponent<Image>();
        if (image != null)
        {
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
        }
    }

    private Transform НайтиДочернийПоФрагменту(string начало, string дополнительныйФрагмент)
    {
        if (панельУлова == null)
            return null;

        foreach (Transform child in панельУлова.transform)
        {
            if (!child.name.StartsWith(начало))
                continue;
            if (!string.IsNullOrEmpty(дополнительныйФрагмент) &&
                !child.name.Contains(дополнительныйФрагмент))
                continue;
            return child;
        }
        return null;
    }

    private T ПолучитьИлиДобавить<T>(GameObject объект) where T : Component
    {
        T компонент = объект.GetComponent<T>();
        if (компонент == null)
            компонент = объект.AddComponent<T>();
        return компонент;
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
        СоздатьПолосу(new Vector2(255f, 0f), new Vector2(510f, 3f), 0f, оси);
        СоздатьПолосу(new Vector2(0f, 200f), new Vector2(3f, 400f), 0f, оси);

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

        СоздатьПодписьГрафика("MAX", new Vector2(10f, 382f), TextAlignmentOptions.Left);
        СоздатьПодписьГрафика("0", new Vector2(10f, 12f), TextAlignmentOptions.Left);
        СоздатьПодписьГрафика("MAX", new Vector2(475f, -18f), TextAlignmentOptions.Right);
    }

    private void СоздатьПолосу(Vector2 позиция, Vector2 размер, float угол, Color цвет)
    {
        GameObject объект = Instantiate(префабТочки, графикParent);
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
        rect.sizeDelta = new Vector2(60f, 24f);

        TMP_Text label = объект.GetComponent<TMP_Text>();
        label.font = названиеUI != null ? названиеUI.font : null;
        label.text = текст;
        label.fontSize = 12f;
        label.color = new Color(0.91f, 0.77f, 0.48f, 0.85f);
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

        if (свечение)
        {
            Color glow = цвет;
            glow.a = 0.18f;
            СоздатьПолосу(центр, new Vector2(длина, толщина * 2.8f), угол, glow);
        }

        СоздатьПолосу(центр, new Vector2(длина, толщина), угол, цвет);
    }

    private void НарисоватьЛоманую(float конечнаяВысота, Color цвет, float толщина, bool узлы)
    {
        int count = Mathf.Max(2, количествоТочек);
        Vector2 предыдущая = Vector2.zero;

        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            Vector2 текущая = new Vector2(Mathf.Lerp(0f, 510f, t), Mathf.Lerp(0f, конечнаяВысота, t));

            if (i > 0)
                НарисоватьОтрезок(предыдущая, текущая, цвет, толщина, узлы);

            if (узлы && (i % 4 == 0 || i == count))
                СоздатьТочку(текущая.x, текущая.y, цвет);

            предыдущая = текущая;
        }
    }


}