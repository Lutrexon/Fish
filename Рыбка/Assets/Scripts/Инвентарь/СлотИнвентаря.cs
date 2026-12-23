using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[RequireComponent(typeof(Image))]
public class СлотИнвентаря : MonoBehaviour
{
   
    [Header("Основное изображение предмета")]
    public Image иконка;

    [Header("Фон по редкости (вместо цвета — спрайт)")]
    public Image основной;

    [Header("Текст количества")]
    public TextMeshProUGUI текстКоличества;

    [Header("Рамка активного слота")]
    public Image рамка;

    [Header("Спрайты для редкости")]
    public Sprite спрайтОбычный;
    public Sprite спрайтРедкий;
    public Sprite спрайтЭпический;
    public Sprite спрайтЛегендарный;

    [Header("Эмблемы редкости (только одна активна)")]
    public GameObject эмблемаОбычный;
    public GameObject эмблемаРедкий;
    public GameObject эмблемаЭпический;
    public GameObject эмблемаЛегендарный;

    [Header("Анимация рамки")]
    [Range(0f, 1f)] public float скоростьАнимации = 0.3f;
    [Header("Содержимое слота")]
    [Header("Содержимое слота")]
    public ЭлементИнвентаря содержимое; // сюда помещаем предмет и количество

    public float максАльфаРамки = 0.96f;

    private Coroutine анимацияРамки;

    [Header("Текст для цены и веса")]
    public TextMeshProUGUI текстЦены;
    public TextMeshProUGUI текстВесов;
    public float Прочность;

    [Header("Прочность")]
    public GameObject объектПрочности; // Контейнер с Image
    public Image imageПрочности;       // Один Image для смены спрайтов
    public Sprite[] спрайтыПрочности = new Sprite[4]; // 4 спрайта
    public TextMeshProUGUI прочность;
    public GameObject Гниль;
    public float ВремяГниения;
    public Slider slider;

    

    private void Awake() => ЦентрироватьЭлементы();

    private void ЦентрироватьЭлементы()
    {
        if (иконка != null)
        {
            RectTransform rt = иконка.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(250f, 250f);
        }

        if (рамка != null)
        {
            RectTransform rt = рамка.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(106.4f, 138.11f);
        }

        if (текстКоличества != null)
        {
            RectTransform rt = текстКоличества.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1.2f, 0.40f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-5f, 5f);
        }

        if (основной != null)
        {
            RectTransform rt = основной.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }
    }

    private TextMeshProUGUI меткаОсобогоПредмета;

    private void ОбновитьМеткуОсобогоПредмета(bool показать)
    {
        if (иконка == null) return;
        if (меткаОсобогоПредмета == null)
        {
            var объект = new GameObject("МеткаОсобогоПредмета", typeof(RectTransform), typeof(Image), typeof(TextMeshProUGUI));
            объект.transform.SetParent(иконка.transform, false);
            var фон = объект.GetComponent<Image>();
            фон.color = new Color(0.55f, 0.08f, 0.24f, 0.98f);
            фон.raycastTarget = false;
            меткаОсобогоПредмета = объект.GetComponent<TextMeshProUGUI>();
            меткаОсобогоПредмета.text = "!";
            меткаОсобогоПредмета.fontSize = 22;
            меткаОсобогоПредмета.fontStyle = FontStyles.Bold;
            меткаОсобогоПредмета.alignment = TextAlignmentOptions.Center;
            меткаОсобогоПредмета.color = Color.white;
            меткаОсобогоПредмета.raycastTarget = false;
            var rt = объект.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-3f, -3f);
            rt.sizeDelta = new Vector2(30f, 30f);
        }
        меткаОсобогоПредмета.gameObject.SetActive(показать);
    }

    public void Установить(ЭлементИнвентаря эл)
    {
        ОбновитьКоличество();

        содержимое = эл;
        Прочность = эл.прочность;
        if (иконка != null)
        {
            иконка.sprite = эл.предмет.иконка;
            иконка.enabled = true;
            иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
            ОбновитьМеткуОсобогоПредмета(эл.неПродаётся);
        }

        if (эл.предмет.Гниль)
        {
            ВремяГниения = эл.ВремяГниения;

            Гниль.SetActive(true);
        }
        else
        {
            Гниль.SetActive(false);
        }
        if (текстКоличества != null)
            текстКоличества.text = (эл.количество > 1) ? эл.количество.ToString() : "";

        if (эл.предмет.тип == Тип.Здоровье)
        {
            if (объектПрочности != null)
                объектПрочности.SetActive(true);

            ОбновитьПрочностьЭл(эл.прочность, эл.предмет.прочность);

        }
        else
        {
            прочность.text = "";
            if (объектПрочности != null)
                объектПрочности.SetActive(false);
        }
        // Показываем цену и вес только если тип Рыба
        if (эл.предмет.вид == Вид.Рыба)
        {
            // Цена
            if (текстЦены != null)
            {
                текстЦены.text = ФорматироватьЧисло(эл.цена, "$");
                текстЦены.gameObject.SetActive(true);
            }

            // Вес
            if (текстВесов != null)
            {
                string единица = ПолучитьЕдиницуВес(эл.предмет.Вес);
                // Для рыбы берём средний вес между МинВес и МаксВес
                float вес = эл.вес;
                текстВесов.text = ФорматироватьЧисло(вес, единица);
                текстВесов.gameObject.SetActive(true);
            }
        }
        else
        {
            if (текстЦены != null) текстЦены.gameObject.SetActive(false);
            if (текстВесов != null) текстВесов.gameObject.SetActive(false);
        }

        if (основной != null)
            основной.sprite = ПолучитьСпрайтПоРедкости(эл.предмет.редкость);

        ВключитьЭмблему(эл.предмет.редкость);

        ЦентрироватьЭлементы();
    }

    private Sprite ПолучитьСпрайтПоРедкости(Редкость редкость)
    {
        switch (редкость)
        {
            case Редкость.Обычный: return спрайтОбычный;
            case Редкость.Редкий: return спрайтРедкий;
            case Редкость.Эпический: return спрайтЭпический;
            case Редкость.Легендарный: return спрайтЛегендарный;
            default: return спрайтОбычный;
        }
    }
    private void ОбновитьПрочностьЭл(float текущая, float макс)
    {
        ОбновитьКоличество();
        if (imageПрочности == null || спрайтыПрочности == null || спрайтыПрочности.Length == 0) return;

        прочность.text = Прочность.ToString("0.##");
        // Скрываем, если здоровье полное
        if (текущая >= макс)
        {
            if (объектПрочности != null)
                объектПрочности.SetActive(false);
            return;
        }

        if (объектПрочности != null)
            объектПрочности.SetActive(true);

        // Вычисляем индекс спрайта
        int индекс = Mathf.Clamp(
            Mathf.FloorToInt((1f - (текущая / макс)) * спрайтыПрочности.Length),
            0,
            спрайтыПрочности.Length - 1
        );

        imageПрочности.sprite = спрайтыПрочности[индекс];
    }
    private void ВключитьЭмблему(Редкость редкость)
    {
        // Сначала выключаем все эмблемы
        if (эмблемаОбычный) эмблемаОбычный.SetActive(false);
        if (эмблемаРедкий) эмблемаРедкий.SetActive(false);
        if (эмблемаЭпический) эмблемаЭпический.SetActive(false);
        if (эмблемаЛегендарный) эмблемаЛегендарный.SetActive(false);

        // Потом включаем только нужную
        switch (редкость)
        {
            case Редкость.Обычный:
                if (эмблемаОбычный) эмблемаОбычный.SetActive(true);
                break;
            case Редкость.Редкий:
                if (эмблемаРедкий) эмблемаРедкий.SetActive(true);
                break;
            case Редкость.Эпический:
                if (эмблемаЭпический) эмблемаЭпический.SetActive(true);
                break;
            case Редкость.Легендарный:
                if (эмблемаЛегендарный) эмблемаЛегендарный.SetActive(true);
                break;
        }
    }

    public void Очистить()
    {
        ОбновитьКоличество();


        if (!содержимое.предмет.Гниль)
        {

            Гниль.SetActive(false);
        }

        if (текстЦены != null)
        {
            текстЦены.text = "";
            текстЦены.gameObject.SetActive(false);
        }

        if (текстВесов != null)
        {
            текстВесов.text = "";
            текстВесов.gameObject.SetActive(false);
        }

        if (иконка != null)
        {
            иконка.sprite = null;
            иконка.enabled = false;
            ОбновитьМеткуОсобогоПредмета(false);
        }

        if (текстКоличества != null)
            текстКоличества.text = "0";

        if (основной != null)
            основной.sprite = null;

        if (рамка != null)
            рамка.gameObject.SetActive(false);

        // выключаем все эмблемы
        if (эмблемаОбычный) эмблемаОбычный.SetActive(false);
        if (эмблемаРедкий) эмблемаРедкий.SetActive(false);
        if (эмблемаЭпический) эмблемаЭпический.SetActive(false);
        if (эмблемаЛегендарный) эмблемаЛегендарный.SetActive(false);

        ЦентрироватьЭлементы();
    }

    public void УстановитьАктивностьРамки(bool активно)
    {
        if (рамка == null) return;
        if (анимацияРамки != null)
            StopCoroutine(анимацияРамки);

        рамка.gameObject.SetActive(true);
        анимацияРамки = StartCoroutine(АнимацияРамки(активно));
    }

    private IEnumerator АнимацияРамки(bool включить)
    {
        Color c = рамка.color;
        float старт = c.a;
        float цель = включить ? максАльфаРамки : 0f;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / скоростьАнимации;
            float новаяАльфа = Mathf.Lerp(старт, цель, t);
            рамка.color = new Color(c.r, c.g, c.b, новаяАльфа);
            yield return null;
        }

        рамка.color = new Color(c.r, c.g, c.b, цель);
        if (!включить)
            рамка.gameObject.SetActive(false);
    }

    private string ФорматироватьЦену(float цена)
    {
        if (цена >= 1_000_000f)
            return $"{цена / 1_000_000f:0.#}м$";  // 1.2м$
        else if (цена >= 1_000f)
            return $"{цена / 1_000f:0.#}к$";      // 12.3к$
        else if (цена < 1f)
            return $"{цена:0.##}$";               // 0.5, 0.25 и т.д.
        else
            return $"{цена:0.##}$";               // 1, 10, 99.5
    }
    public void ОбновитьПрочность(float новаяПрочность)
    {

        ОбновитьКоличество();
        // Обновляем данные
        Прочность = новаяПрочность;
        if (содержимое != null)
            содержимое.прочность = новаяПрочность;

        // Обновляем визуальный спрайт
        if (содержимое != null && содержимое.предмет != null)
        {
            ОбновитьПрочностьЭл(новаяПрочность, содержимое.предмет.прочность);
        }
      
        // Проверка на ноль
        if (Прочность <= 0)
        {
            // Удаляем слот из UI
            Destroy(gameObject);
        }
    }
    private string ФорматироватьЧисло(float число, string единица)
    {
        if (Mathf.Abs(число) >= 1_000_000f)
            return $"{число / 1_000_000f:0.#}м {единица}"; // 1.2м кг
        else if (Mathf.Abs(число) >= 1_000f)
            return $"{число / 1_000f:0.#}к {единица}";     // 12.3к гр
        else if (число < 1f)
            return $"{число:0.##} {единица}";             // 0.5 кг
        else
            return $"{число:0.##} {единица}";             // 1, 10, 99.5
    }
    private void Start()
    {
        ОбновитьКоличество();
        ЯзыкСистемы.ЯзыкСменён += ОбновитьВес;
    }
    private void OnEnable()
    {
        ОбновитьКоличество();
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьВес;
        ЯзыкСистемы.ЯзыкСменён += ОбновитьВес;
    }

    private void OnDisable()
    {
        ОбновитьКоличество();
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьВес;
        ЯзыкСистемы.ЯзыкСменён += ОбновитьВес;
    }
   
    public void ОбновитьВес()
    {
       
        if (содержимое != null && текстВесов != null)
        {
            string единица = ПолучитьЕдиницуВес(содержимое.предмет.Вес);
            текстВесов.text = ФорматироватьЧисло(содержимое.вес, единица);
        }
    }
    public void ОбновитьКоличество()
    {
            текстКоличества.text = содержимое.количество > 1 ? содержимое.количество.ToString() : "";
        
    }
    private string ПолучитьЕдиницуВес(Вес вес)
    {
        if (ЯзыкСистемы.инстанс != null && ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            return вес switch
            {
                Вес.Гр => "гр",
                Вес.Кг => "кг",
                Вес.Цн => "цн",
                Вес.Тн => "тн",
                _ => ""
            };
        }
        else
        {
            return вес switch
            {
                Вес.Гр => "g",
                Вес.Кг => "kg",
                Вес.Цн => "cwt",
                Вес.Тн => "t",
                _ => ""
            };
        }
    }
}