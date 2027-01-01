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

        // ЧИСТИМ старый график
        foreach (Transform child in графикParent)
            Destroy(child.gameObject);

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
        float startX = 0f;
        float startY = 0f;

        float endX = 510f;
        float endY = 0f;

        int count = количествоТочек;

        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            float x = Mathf.Lerp(startX, endX, t);
            float y = Mathf.Lerp(startY, endY, t);
            СоздатьТочку(x, y, зелёный);
        }
    }

    private void НарисоватьЛиниюМаксСтоимость()
    {
        float startX = 0f;
        float startY = 0f;

        float endX = 510f;
        float endY = 400f;

        int count = количествоТочек;

        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            float x = Mathf.Lerp(startX, endX, t);
            float y = Mathf.Lerp(startY, endY, t);
            СоздатьТочку(x, y, красный);
        }
    }

    private void НарисоватьЛиниюЦенаПредмета(float цена, Предмет item)
    {
        float startX = 0f;
        float startY = 0f;

        float yMin = 2f;
        float yMax = 400f;

        // Превращаем цену в нормализованную долю между мин и макс
        float tЦена = Mathf.InverseLerp(item.МинСтоимость, item.МаксСтоимость, цена);

        // Пропорциональная высота на графике
        float endX = 510f;
        float endY = Mathf.Lerp(yMin, yMax, tЦена);

        int count = количествоТочек;

        for (int i = 0; i <= count; i++)
        {
            float t = (float)i / count;
            float x = Mathf.Lerp(startX, endX, t);
            float y = Mathf.Lerp(startY, endY, t);
            СоздатьТочку(x, y, золотой);
        }
    }

    private void СоздатьТочку(float x, float y, Color color)
    {
        GameObject точка = Instantiate(префабТочки, графикParent);
        RectTransform rt = точка.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(x, y);

        Image img = точка.GetComponent<Image>();
        if (img != null) img.color = color;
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
}