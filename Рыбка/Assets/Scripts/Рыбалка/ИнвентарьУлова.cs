using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


[ExecuteAlways]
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

    [Header("Адаптивное оформление текста окна улова")]
    [SerializeField] private float максимальнаяШиринаНазвания = 640f;
    [SerializeField] private float ширинаОписания = 760f;
    private bool адаптивнаяВерсткаНастроена;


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
#if UNITY_EDITOR
            if (gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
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

    // Базовая компоновка и все контейнеры заданы непосредственно в SampleScene.
    // Этот скрипт не создаёт и не переставляет UI-объекты: он меняет только размеры
    // панели названия и панели описания по фактическому содержимому TMP.
    private void НастроитьАдаптивнуюВерстку()
    {
        if (названиеUI == null || описаниеUI == null)
            return;

        RectTransform фонНазвания = названиеUI.rectTransform.parent as RectTransform;
        RectTransform кореньНазвания = фонНазвания != null ? фонНазвания.parent as RectTransform : null;
        RectTransform фонОписания = описаниеUI.rectTransform.parent as RectTransform;
        RectTransform кореньОписания = фонОписания != null ? фонОписания.parent as RectTransform : null;
        if (кореньНазвания == null || фонНазвания == null ||
            кореньОписания == null || фонОписания == null)
            return;

        НастроитьTMP(названиеUI, 26f, TextAlignmentOptions.Center);
        НастроитьTMP(описаниеUI, 19f, TextAlignmentOptions.TopLeft);
        адаптивнаяВерсткаНастроена = true;
        ОбновитьРазмерыАдаптивныхПанелей();
    }

    private void ОбновитьРазмерыАдаптивныхПанелей()
    {
        if (названиеUI == null || описаниеUI == null)
            return;

        RectTransform фонНазвания = названиеUI.rectTransform.parent as RectTransform;
        RectTransform кореньНазвания = фонНазвания != null ? фонНазвания.parent as RectTransform : null;
        RectTransform фонОписания = описаниеUI.rectTransform.parent as RectTransform;
        RectTransform кореньОписания = фонОписания != null ? фонОписания.parent as RectTransform : null;
        if (кореньНазвания == null || фонНазвания == null ||
            кореньОписания == null || фонОписания == null)
            return;

        названиеUI.enableWordWrapping = true;
        названиеUI.ForceMeshUpdate();
        float maxTextWidth = Mathf.Max(180f, максимальнаяШиринаНазвания - 40f);
        Vector2 preferredTitle = названиеUI.GetPreferredValues(названиеUI.text, maxTextWidth, Mathf.Infinity);
        float titleTextWidth = Mathf.Clamp(preferredTitle.x, 180f, maxTextWidth);
        float titleTextHeight = Mathf.Clamp(
            названиеUI.GetPreferredValues(названиеUI.text, titleTextWidth, Mathf.Infinity).y, 30f, 90f);
        Vector2 titleSize = new Vector2(
            Mathf.Clamp(titleTextWidth + 40f, 240f, максимальнаяШиринаНазвания),
            titleTextHeight + 28f);

        УстановитьРазмерПанели(кореньНазвания, titleSize);
        УстановитьРазмерПанели(фонНазвания, titleSize);
        УстановитьРазмерПанели(названиеUI.rectTransform,
            new Vector2(titleSize.x - 40f, titleSize.y - 28f));

        Transform frame = панельУлова != null
            ? панельУлова.transform.Find("Рамка (Название улова)")
            : null;
        if (frame != null)
            УстановитьРазмерПанели(frame as RectTransform, titleSize);

        описаниеUI.enableWordWrapping = true;
        описаниеUI.ForceMeshUpdate();
        float descriptionWidth = Mathf.Clamp(ширинаОписания, 520f, 900f);
        float textWidth = descriptionWidth - 56f;
        float textHeight = Mathf.Clamp(
            описаниеUI.GetPreferredValues(описаниеUI.text, textWidth, Mathf.Infinity).y, 60f, 360f);
        Vector2 descriptionSize = new Vector2(descriptionWidth, textHeight + 48f);

        УстановитьРазмерПанели(кореньОписания, descriptionSize);
        УстановитьРазмерПанели(фонОписания, descriptionSize);
        УстановитьРазмерПанели(описаниеUI.rectTransform, new Vector2(textWidth, textHeight));
        описаниеUI.rectTransform.anchoredPosition = new Vector2(0f, -8f);
        Canvas.ForceUpdateCanvases();
    }

    private void УстановитьРазмерПанели(RectTransform rect, Vector2 size)
    {
        if (rect == null) return;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private void НастроитьTMP(TMP_Text текст, float размер, TextAlignmentOptions выравнивание)
    {
        if (текст == null) return;
        текст.enableWordWrapping = true;
        текст.enableAutoSizing = false;
        текст.fontSize = размер;
        текст.alignment = выравнивание;
        текст.overflowMode = TextOverflowModes.Overflow;
        текст.raycastTarget = false;
        текст.rectTransform.localScale = Vector3.one;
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