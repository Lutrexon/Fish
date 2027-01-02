using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteAlways]\npublic class ИнвентарьУлова : MonoBehaviour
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

    private void OnEnable()
    {
        if (!Application.isPlaying)
            НастроитьАдаптивнуюВерстку();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            адаптивнаяВерсткаНастроена = false;
            НастроитьАдаптивнуюВерстку();
        }
    }

    private void Start()
    {
        НастроитьАдаптивнуюВерстку();
        ОбновитьРазмерыАдаптивныхПанелей();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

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
        if (панельУлова == null || названиеUI == null || описаниеUI == null ||
            редкость == null || вид == null || стоимость == null || вес == null)
            return;

        кореньНазвания = названиеUI.rectTransform.parent != null
            ? названиеUI.rectTransform.parent.parent as RectTransform
            : null;
        фонНазвания = названиеUI.rectTransform.parent as RectTransform;
        кореньРТС = редкость.transform.parent as RectTransform;
        кореньВеса = вес.transform.parent as RectTransform;
        фонОписания = описаниеUI.rectTransform.parent as RectTransform;
        кореньОписания = фонОписания != null ? фонОписания.parent as RectTransform : null;

        if (кореньНазвания == null || фонНазвания == null || кореньРТС == null ||
            кореньВеса == null || кореньОписания == null || фонОписания == null)
            return;

        рамкаНазвания = НайтиДочернийПоФрагменту("Рамка", "Название") as RectTransform;
        рамкаРТС = НайтиДочернийПоФрагменту("Рамка", "Панель редкости") as RectTransform;

        // Вёрстка намеренно построена на RectTransform. LayoutGroup и ContentSizeFitter
        // здесь не используются: они конфликтовали с позициями элементов в самой сцене.
        НастроитьTMP(названиеUI, 26f, 18f, 26f, true, TextAlignmentOptions.Center);
        НастроитьTMP(описаниеUI, 20f, 15f, 20f, true, TextAlignmentOptions.TopLeft);
        НастроитьПолеРТС(редкость);
        НастроитьПолеРТС(стоимость);
        НастроитьПолеРТС(вид);
        НастроитьTMP(вес, 25f, 18f, 26f, false, TextAlignmentOptions.MidlineLeft);

        Image titleBackground = фонНазвания.GetComponent<Image>();
        if (titleBackground != null)
        {
            titleBackground.type = Image.Type.Sliced;
            titleBackground.raycastTarget = false;
        }

        Image rtsBackground = кореньРТС.GetComponent<Image>();
        if (rtsBackground != null)
        {
            rtsBackground.type = Image.Type.Sliced;
            rtsBackground.raycastTarget = false;
        }

        // Иконка веса и декоративные элементы создаются один раз и остаются в иерархии.
        Transform iconTransform = кореньВеса.Find("Значок веса");
        if (iconTransform == null)
        {
            GameObject iconObject = new GameObject("Значок веса",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            iconTransform = iconObject.transform;
            iconTransform.SetParent(кореньВеса, false);
        }
        значокВеса = iconTransform.GetComponent<TMP_Text>();
        if (значокВеса != null)
        {
            значокВеса.text = "⚖";
            значокВеса.font = вес.font;
            значокВеса.fontSize = 24f;
            значокВеса.color = new Color(0.91f, 0.75f, 0.39f, 1f);
            значокВеса.alignment = TextAlignmentOptions.Center;
            значокВеса.raycastTarget = false;
        }

        Transform descriptionTitle = фонОписания.Find("Заголовок описания");
        if (descriptionTitle == null)
        {
            GameObject titleObject = new GameObject("Заголовок описания",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            descriptionTitle = titleObject.transform;
            descriptionTitle.SetParent(фонОписания, false);
        }
        заголовокОписания = descriptionTitle.GetComponent<TMP_Text>();
        if (заголовокОписания != null)
        {
            заголовокОписания.text = "✦  ОПИСАНИЕ  ✦";
            заголовокОписания.font = описаниеUI.font;
            заголовокОписания.fontSize = 18f;
            заголовокОписания.color = new Color(0.91f, 0.76f, 0.43f, 1f);
            заголовокОписания.alignment = TextAlignmentOptions.Left;
            заголовокОписания.raycastTarget = false;
        }

        Transform dividerTransform = фонОписания.Find("Золотой разделитель");
        if (dividerTransform == null)
        {
            GameObject dividerObject = new GameObject("Золотой разделитель",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dividerTransform = dividerObject.transform;
            dividerTransform.SetParent(фонОписания, false);
        }
        разделительОписания = dividerTransform.GetComponent<Image>();
        if (разделительОписания != null)
        {
            разделительОписания.color = new Color(0.76f, 0.61f, 0.31f, 0.8f);
            разделительОписания.raycastTarget = false;
        }

        Image descriptionBackground = фонОписания.GetComponent<Image>();
        if (descriptionBackground != null)
        {
            descriptionBackground.type = Image.Type.Sliced;
            descriptionBackground.raycastTarget = false;
        }

        Image frameSource = рамкаРТС != null ? рамкаРТС.GetComponent<Image>() : null;
        if (frameSource != null && frameSource.sprite != null)
        {
            Transform frameTransform = кореньОписания.Find("Золотая рамка описания");
            if (frameTransform == null)
            {
                GameObject frameObject = new GameObject("Золотая рамка описания",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                frameTransform = frameObject.transform;
                frameTransform.SetParent(кореньОписания, false);
            }
            рамкаОписания = frameTransform as RectTransform;
            Image frameImage = рамкаОписания.GetComponent<Image>();
            frameImage.sprite = frameSource.sprite;
            frameImage.type = Image.Type.Sliced;
            frameImage.color = Color.white;
            frameImage.raycastTarget = false;
            рамкаОписания.SetAsLastSibling();
        }

        НастроитьГрафическиеРамки();
        адаптивнаяВерсткаНастроена = true;
        ОбновитьРазмерыАдаптивныхПанелей();
    }

    private void ОбновитьРазмерыАдаптивныхПанелей()
    {
        if (названиеUI == null || описаниеUI == null || кореньНазвания == null ||
            кореньРТС == null || кореньВеса == null || кореньОписания == null)
            return;

        const float верхняяПозицияНазвания = 700f;
        const float отступ = 28f;
        const float размерИконки = 124f;

        // Название: ограничиваем ширину, затем измеряем высоту уже с переносами.
        названиеUI.enableWordWrapping = true;
        названиеUI.ForceMeshUpdate();
        float доступнаяШиринаНазвания = Mathf.Max(180f, максимальнаяШиринаНазвания - 48f);
        Vector2 titlePreferred = названиеUI.GetPreferredValues(
            названиеUI.text, доступнаяШиринаНазвания, Mathf.Infinity);
        float titleWidth = Mathf.Clamp(titlePreferred.x, 180f, доступнаяШиринаНазвания);
        float titleHeight = Mathf.Clamp(названиеUI.GetPreferredValues(
            названиеUI.text, titleWidth, Mathf.Infinity).y, 30f, 112f);
        float titlePanelWidth = Mathf.Clamp(titleWidth + 48f, 230f, максимальнаяШиринаНазвания);
        float titlePanelHeight = titleHeight + 28f;

        УстановитьПрямоугольник(кореньНазвания, new Vector2(0f, верхняяПозицияНазвания),
            new Vector2(titlePanelWidth, titlePanelHeight));
        УстановитьПрямоугольник(фонНазвания, Vector2.zero,
            new Vector2(titlePanelWidth, titlePanelHeight));
        УстановитьПрямоугольник(названиеUI.rectTransform, Vector2.zero,
            new Vector2(titlePanelWidth - 48f, titlePanelHeight - 28f));
        НастроитьРамку(рамкаНазвания, кореньНазвания);

        // Иконка находится непосредственно под заголовком.
        float yIcon = верхняяПозицияНазвания - titlePanelHeight * 0.5f - отступ - размерИконки * 0.5f;
        Transform iconBackground = НайтиДочернийПоФрагменту("Фон иконки", null);
        Transform iconFrame = НайтиДочернийПоФрагменту("Рамка", "Фон иконки");
        НастроитьЭлементИконки(iconBackground as RectTransform, new Vector2(0f, yIcon), new Vector2(136f, 136f));
        НастроитьЭлементИконки(iconFrame as RectTransform, new Vector2(0f, yIcon), new Vector2(136f, 136f));
        НастроитьЭлементИконки(иконкаUI != null ? иконкаUI.rectTransform : null,
            new Vector2(0f, yIcon), new Vector2(112f, 112f));

        // РТС — три равных визуальных колонки в одном контейнере.
        float yRts = yIcon - размерИконки * 0.5f - отступ - 32f;
        float rtsWidth = Mathf.Clamp(maximumRtsWidth(), 440f, максимальнаяШиринаРТС);
        УстановитьПрямоугольник(кореньРТС, new Vector2(0f, yRts), new Vector2(rtsWidth, 64f));
        float columnWidth = (rtsWidth - 48f) / 3f;
        TMP_Text[] rtsFields = { редкость, стоимость, вид };
        for (int i = 0; i < rtsFields.Length; i++)
        {
            RectTransform fieldRect = rtsFields[i].rectTransform;
            УстановитьПрямоугольник(fieldRect,
                new Vector2((i - 1) * (columnWidth + 12f), 0f),
                new Vector2(columnWidth, 48f));
        }
        НастроитьРамку(рамкаРТС, кореньРТС);

        // Вес: фон и рамка растягиваются на весь контейнер, содержимое центрируется.
        float yWeight = yRts - 32f - отступ - 30f;
        УстановитьПрямоугольник(кореньВеса, new Vector2(0f, yWeight), new Vector2(270f, 60f));
        if (значокВеса != null)
            УстановитьПрямоугольник(значокВеса.rectTransform, new Vector2(-94f, 0f), new Vector2(34f, 38f));
        УстановитьПрямоугольник(вес.rectTransform, new Vector2(18f, 0f), new Vector2(190f, 42f));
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
                Image layerImage = child.GetComponent<Image>();
                if (layerImage != null)
                {
                    layerImage.type = Image.Type.Sliced;
                    layerImage.raycastTarget = false;
                }
            }
        }

        // Описание получает высоту по реальному preferred height текста.
        описаниеUI.enableWordWrapping = true;
        описаниеUI.ForceMeshUpdate();
        float descriptionWidth = Mathf.Clamp(ширинаОписания, 420f, 900f);
        float descriptionTextWidth = descriptionWidth - 48f;
        float descriptionTextHeight = Mathf.Clamp(
            описаниеUI.GetPreferredValues(описаниеUI.text, descriptionTextWidth, Mathf.Infinity).y,
            36f, 420f);
        float descriptionHeight = descriptionTextHeight + 86f;
        float yDescription = yWeight - 30f - отступ - descriptionHeight * 0.5f;

        УстановитьПрямоугольник(кореньОписания, new Vector2(0f, yDescription),
            new Vector2(descriptionWidth, descriptionHeight));
        УстановитьПрямоугольник(фонОписания, Vector2.zero,
            new Vector2(descriptionWidth, descriptionHeight));
        if (заголовокОписания != null)
            УстановитьПрямоугольник(заголовокОписания.rectTransform,
                new Vector2(0f, descriptionHeight * 0.5f - 25f),
                new Vector2(descriptionTextWidth, 26f));
        if (разделительОписания != null)
            УстановитьПрямоугольник(разделительОписания.rectTransform,
                new Vector2(0f, descriptionHeight * 0.5f - 43f),
                new Vector2(descriptionTextWidth, 2f));
        УстановитьПрямоугольник(описаниеUI.rectTransform,
            new Vector2(0f, -12f), new Vector2(descriptionTextWidth, descriptionTextHeight));
        if (рамкаОписания != null)
        {
            рамкаОписания.anchorMin = Vector2.zero;
            рамкаОписания.anchorMax = Vector2.one;
            рамкаОписания.offsetMin = Vector2.zero;
            рамкаОписания.offsetMax = Vector2.zero;
            рамкаОписания.localScale = Vector3.one;
        }

        Canvas.ForceUpdateCanvases();
    }

    private float maximumRtsWidth()
    {
        float preferred = редкость.GetPreferredValues(редкость.text).x +
            стоимость.GetPreferredValues(стоимость.text).x +
            вид.GetPreferredValues(вид.text).x + 96f;
        return Mathf.Max(440f, preferred);
    }

    private void УстановитьПрямоугольник(RectTransform rect, Vector2 position, Vector2 size)
    {
        if (rect == null) return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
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