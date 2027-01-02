using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public class НастройкиВидео : MonoBehaviour
{
    public TMP_Dropdown качествоDropdown;
    public TMP_Dropdown режимОкнаDropdown;

    private static НастройкиВидео инстанс;
    private Transform панель;
    private TMP_Dropdown шаблонDropdown;
    private readonly List<GameObject> элементы = new List<GameObject>();
    private readonly List<Button> кнопкиВкладок = new List<Button>();
    private readonly List<TMP_Text> подписиВкладок = new List<TMP_Text>();
    private readonly List<Настройка> настройки = new List<Настройка>();
    private TMP_Text заголовок;
    private int активнаяВкладка;

    private sealed class Настройка
    {
        public string ключ;
        public string русский;
        public string english;
        public string[] вариантыРус;
        public string[] вариантыEng;
        public int вкладка;
        public TMP_Dropdown dropdown;
        public Action<int> применить;
        public int значениеПоУмолчанию;
    }

    private static readonly string[][] НазванияВкладок =
    {
        new[] { "Экран и управление", "Display & Controls" },
        new[] { "Графика", "Graphics" },
        new[] { "Производительность", "Performance" },
        new[] { "Эффекты", "Effects" }
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ПодписатьсяНаЗагрузкуСцен()
    {
        SceneManager.sceneLoaded -= ПриЗагрузкеСцены;
        SceneManager.sceneLoaded += ПриЗагрузкеСцены;
    }

    private static void ПриЗагрузкеСцены(Scene scene, LoadSceneMode mode)
    {
        АвтоматическиПодключитьКРазделуВидео();
    }

    private static void ПереименоватьКнопкуВидео(Transform страница)
    {
        if (страница == null || страница.parent == null) return;
        bool english = ЯзыкСистемы.инстанс != null && ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English;

        TMP_Text заголовокСтраницы = страница.Find("Text (TMP)")?.GetComponent<TMP_Text>();
        if (заголовокСтраницы != null)
        {
            заголовокСтраницы.text = english ? "Video Settings:" : "Настройки видео:";
            foreach (ЛокализацияОбычногоТекста локализатор in заголовокСтраницы.GetComponents<ЛокализацияОбычногоТекста>())
            {
                локализатор.русский = "Настройки видео:";
                локализатор.english = "Video Settings:";
                локализатор.ОбновитьТекст();
            }
        }

        foreach (Transform сосед in страница.parent)
        {
            if (сосед == страница || сосед.name != "Графика") continue;
            сосед.name = "Видео";

            foreach (ЛокализацияОбычногоТекста локализатор in сосед.GetComponentsInChildren<ЛокализацияОбычногоТекста>(true))
            {
                локализатор.русский = "Видео\n";
                локализатор.english = "Video";
                локализатор.ОбновитьТекст();
            }

            foreach (TMP_Text текст in сосед.GetComponentsInChildren<TMP_Text>(true))
                текст.text = english ? "Video" : "Видео\n";
        }
    }

    private static void АвтоматическиПодключитьКРазделуВидео()
    {
        foreach (GameObject объект in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (объект == null || !объект.scene.IsValid()) continue;
            if (объект.name != "Гр" && объект.name != "Видео") continue;
            if (объект.transform.Find("Panel") == null) continue;
            ПереименоватьКнопкуВидео(объект.transform);
            if (объект.GetComponent<НастройкиВидео>() == null)
                объект.AddComponent<НастройкиВидео>();
        }
    }

    private void Awake()
    {
        инстанс = this;
        ПереименоватьКнопкуВидео(transform);
    }

    private void Start()
    {
        панель = transform.Find("Panel");
        if (панель == null)
        {
            Debug.LogError("НастройкиВидео: не найдена Panel внутри раздела Видео.");
            return;
        }

        НастроитьРазмерПанели();

        // Старый контейнер использовал LayoutGroup для двух прежних пунктов.
        // Новая сетка вкладок позиционирует элементы самостоятельно.
        foreach (LayoutGroup layout in панель.GetComponents<LayoutGroup>())
            layout.enabled = false;
        ContentSizeFitter fitter = панель.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;

        if (качествоDropdown == null)
        {
            foreach (ПунктикиГрафики менеджер in Resources.FindObjectsOfTypeAll<ПунктикиГрафики>())
                if (менеджер != null && менеджер.gameObject.scene.IsValid() && менеджер.dropdown != null)
                {
                    качествоDropdown = менеджер.dropdown;
                    break;
                }
        }
        if (режимОкнаDropdown == null)
        {
            foreach (ПунктикиОкна менеджер in Resources.FindObjectsOfTypeAll<ПунктикиОкна>())
                if (менеджер != null && менеджер.gameObject.scene.IsValid() && менеджер.dropdown != null)
                {
                    режимОкнаDropdown = менеджер.dropdown;
                    break;
                }
        }
        if (качествоDropdown == null || режимОкнаDropdown == null)
        {
            TMP_Dropdown[] найденные = панель.GetComponentsInChildren<TMP_Dropdown>(true);
            foreach (TMP_Dropdown найденный in найденные)
            {
                string первыйПункт = найденный.options.Count > 0 ? найденный.options[0].text : string.Empty;
                if (качествоDropdown == null && (первыйПункт.Contains("Меньше") || первыйПункт.Contains("Low") || первыйПункт.Contains("Less")))
                    качествоDropdown = найденный;
                if (режимОкнаDropdown == null && (первыйПункт.Contains("Полно") || первыйПункт.Contains("Full")))
                    режимОкнаDropdown = найденный;
            }
            if (качествоDropdown == null && найденные.Length > 0) качествоDropdown = найденные[0];
            if (режимОкнаDropdown == null && найденные.Length > 1)
                режимОкнаDropdown = найденные[0] == качествоDropdown ? найденные[1] : найденные[0];
        }

        if (качествоDropdown == null || режимОкнаDropdown == null)
        {
            Debug.LogError("НастройкиВидео: не найдены существующие списки качества и режима экрана.");
            return;
        }

        шаблонDropdown = качествоDropdown;
        заголовок = transform.Find("Text (TMP)")?.GetComponent<TMP_Text>();
        ПереместитьСуществующийDropdown(качествоDropdown);
        ПереместитьСуществующийDropdown(режимОкнаDropdown);

        СоздатьВкладки();
        СоздатьНастройки();
        ОбновитьЛокализацию();
        ПоказатьВкладку(0);

        ЯзыкСистемы.ЯзыкСменён += ОбновитьЛокализацию;
        StartCoroutine(ПодключитьПовторноеПрименениеКачества());
    }

    private IEnumerator ПодключитьПовторноеПрименениеКачества()
    {
        yield return null;
        if (качествоDropdown != null)
            качествоDropdown.onValueChanged.AddListener(_ => ПрименитьСохранённыеНастройки());
        ПрименитьСохранённыеНастройки();
    }

    private void OnDestroy()
    {
        ЯзыкСистемы.ЯзыкСменён -= ОбновитьЛокализацию;
        if (инстанс == this) инстанс = null;
    }

    private void ПереместитьСуществующийDropdown(TMP_Dropdown dropdown)
    {
        Transform старыйРодитель = dropdown.transform.parent;
        dropdown.transform.SetParent(панель, false);
        dropdown.transform.localScale = Vector3.one;
        dropdown.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 44);
        УвеличитьТекстDropdown(dropdown);
        if (старыйРодитель != null && старыйРодитель != панель)
            старыйРодитель.gameObject.SetActive(false);
    }

    private static void УвеличитьТекстDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown == null) return;
        if (dropdown.captionText != null)
            dropdown.captionText.fontSize = 18;
        if (dropdown.itemText != null)
            dropdown.itemText.fontSize = 18;
    }

    private void НастроитьРазмерПанели()
    {
        RectTransform rect = панель.GetComponent<RectTransform>();
        if (rect == null) return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(0f, 206f);
        rect.offsetMax = new Vector2(0f, 206f);
        Vector3 position = rect.localPosition;
        position.z = 0f;
        rect.localPosition = position;
        rect.localEulerAngles = Vector3.zero;
        rect.localScale = new Vector3(4.3882f, 4.3882f, 4.3882f);

        // Фоновая графика панели не должна перехватывать клики по меню,
        // которое находится под её растянутой областью.
        Graphic фонПанели = панель.GetComponent<Graphic>();
        if (фонПанели != null)
            фонПанели.raycastTarget = false;
    }

    private void СоздатьВкладки()
    {
        string[] имена = { "Экран и управление", "Графика", "Производительность", "Эффекты" };
        for (int i = 0; i < имена.Length; i++)
        {
            GameObject объект = new GameObject("Вкладка_" + имена[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            объект.transform.SetParent(панель, false);
            RectTransform rect = объект.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(160, 54);
            rect.anchoredPosition = new Vector2((i - 1.5f) * 170f, 119f);

            Image image = объект.GetComponent<Image>();
            image.color = new Color(0.12f, 0.25f, 0.29f, 0.95f);
            Button button = объект.GetComponent<Button>();
            button.targetGraphic = image;
            int индекс = i;
            button.onClick.AddListener(() => ПоказатьВкладку(индекс));

            GameObject текстОбъект = new GameObject("Название", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            текстОбъект.transform.SetParent(объект.transform, false);
            RectTransform текстRect = текстОбъект.GetComponent<RectTransform>();
            текстRect.anchorMin = Vector2.zero;
            текстRect.anchorMax = Vector2.one;
            текстRect.offsetMin = new Vector2(4, 2);
            текстRect.offsetMax = new Vector2(-4, -2);
            TMP_Text текст = текстОбъект.GetComponent<TMP_Text>();
            текст.alignment = TextAlignmentOptions.Center;
            текст.raycastTarget = false;
            текст.fontSize = 17;
            текст.enableAutoSizing = true;
            текст.fontSizeMin = 13;
            текст.fontSizeMax = 17;
            текст.verticalAlignment = VerticalAlignmentOptions.Middle;
            текст.color = Color.white;
            if (шаблонDropdown.captionText != null)
                текст.font = шаблонDropdown.captionText.font;
            кнопкиВкладок.Add(button);
            подписиВкладок.Add(текст);
            элементы.Add(объект);
        }
    }

    private void СоздатьНастройки()
    {
        ДобавитьНастройку("ЧувствительностьМыши", "Чувствительность мыши", "Mouse sensitivity", 0,
            new[] { "25%", "50%", "75%", "100%", "125%", "150%", "175%", "200%" },
            new[] { "25%", "50%", "75%", "100%", "125%", "150%", "175%", "200%" }, 3, ПрименитьЧувствительностьМыши);
        ДобавитьНастройкуСуществующую(режимОкнаDropdown, 0, "Режим экрана", "Display mode",
            new[] { "Полноэкранный режим", "Оконный режим", "Без границ" },
            new[] { "Full screen mode", "Windowed mode", "Borderless" });
        ДобавитьНастройкуСуществующую(качествоDropdown, 1, "Общее качество", "Overall quality",
            new[] { "Меньше", "Больше", "Экстра" },
            new[] { "Less", "More", "Extra" });

        ДобавитьНастройку("Тени", "Качество теней", "Shadow quality", 1,
            new[] { "Выключены", "Низкое", "Среднее", "Высокое" }, new[] { "Off", "Low", "Medium", "High" }, 2, ПрименитьТени);
        ДобавитьНастройку("Освещение", "Качество освещения", "Lighting quality", 1,
            new[] { "Низкое", "Среднее", "Высокое" }, new[] { "Low", "Medium", "High" }, 1, ПрименитьОсвещение);
        ДобавитьНастройку("Растительность", "Плотность растительности", "Vegetation density", 1,
            new[] { "0%", "25%", "50%", "75%", "100%" }, new[] { "0%", "25%", "50%", "75%", "100%" }, 4, ПрименитьРастительность);

        ДобавитьНастройку("ОграничениеFPS", "Ограничение FPS", "Frame rate limit", 2,
            new[] { "30", "60", "90", "120", "144", "Без ограничений" },
            new[] { "30", "60", "90", "120", "144", "Unlimited" }, 1, ПрименитьFPS);
        ДобавитьНастройку("ВертикальнаяСинхронизация", "Вертикальная синхронизация", "VSync", 2,
            new[] { "Выключена", "Включена" }, new[] { "Off", "On" }, 0, ПрименитьVSync);
        ДобавитьНастройку("ДальностьПрорисовки", "Дальность прорисовки", "View distance", 2,
            new[] { "Близкая", "Средняя", "Дальняя", "Максимальная" },
            new[] { "Near", "Medium", "Far", "Maximum" }, 2, ПрименитьДальность);

        ДобавитьНастройку("МасштабРендеринга", "Масштаб рендеринга", "Render scale", 3,
            new[] { "50%", "75%", "100%", "125%" }, new[] { "50%", "75%", "100%", "125%" }, 2, ПрименитьМасштабРендеринга);
        ДобавитьНастройку("Постобработка", "Постобработка", "Post-processing", 3,
            new[] { "Выключена", "Включена" }, new[] { "Off", "On" }, 1, ПрименитьПостобработку);
        ДобавитьНастройку("РазмытиеДвижения", "Размытие в движении", "Motion blur", 3,
            new[] { "Выключено", "Включено" }, new[] { "Off", "On" }, 0, ПрименитьРазмытиеДвижения);

        for (int i = 0; i < настройки.Count; i++)
        {
            Настройка настройка = настройки[i];
            int индексВоВкладке = настройки.FindAll(x => x.вкладка == настройка.вкладка).IndexOf(настройка);
            int колонка = индексВоВкладке % 2;
            int строка = индексВоВкладке / 2;
            if (настройка.dropdown == null)
                настройка.dropdown = Instantiate(шаблонDropdown, панель, false);
            настройка.dropdown.gameObject.name = "Настройка_" + настройка.ключ;
            настройка.dropdown.transform.SetParent(панель, false);
            настройка.dropdown.transform.localScale = Vector3.one;
            RectTransform rect = настройка.dropdown.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(220, 44);
            УвеличитьТекстDropdown(настройка.dropdown);
            rect.anchoredPosition = new Vector2((колонка == 0 ? -165f : 165f), 20f - строка * 100f);
            настройка.dropdown.ClearOptions();
            настройка.dropdown.AddOptions(new List<string>(настройка.вариантыРус));
            int сохранено = PlayerPrefs.GetInt(настройка.ключ, настройка.значениеПоУмолчанию);
            настройка.dropdown.SetValueWithoutNotify(Mathf.Clamp(сохранено, 0, настройка.вариантыРус.Length - 1));
            настройка.dropdown.RefreshShownValue();
            настройка.dropdown.onValueChanged.AddListener(значение =>
            {
                PlayerPrefs.SetInt(настройка.ключ, значение);
                PlayerPrefs.Save();
                настройка.применить?.Invoke(значение);
            });

            TMP_Text подпись = СоздатьПодпись(настройка.русский, new Vector2(колонка == 0 ? -165f : 165f, 55f - строка * 100f));
            элементы.Add(подпись.gameObject);
            настройка.dropdown.gameObject.SetActive(false);
            настройки[i] = настройка;
        }

        // Для существующих списков сохраняем старые скрипты и их обработчики.
        foreach (Настройка настройка in настройки)
        {
            if (настройка.dropdown == качествоDropdown || настройка.dropdown == режимОкнаDropdown)
                настройка.dropdown.gameObject.SetActive(true);
        }
    }

    private void ДобавитьНастройкуСуществующую(TMP_Dropdown dropdown, int вкладка, string ru, string en, string[] вариантыRu, string[] вариантыEn)
    {
        Настройка item = new Настройка
        {
            ключ = dropdown == качествоDropdown ? "Графика" : "Окна",
            русский = ru, english = en, вариантыРус = вариантыRu, вариантыEng = вариантыEn,
            вкладка = вкладка, dropdown = dropdown, значениеПоУмолчанию = 0
        };
        настройки.Add(item);
    }

    private void ДобавитьНастройку(string key, string ru, string en, int tab, string[] ruOptions, string[] enOptions, int defaultValue, Action<int> apply)
    {
        настройки.Add(new Настройка
        {
            ключ = key, русский = ru, english = en, вариантыРус = ruOptions, вариантыEng = enOptions,
            вкладка = tab, значениеПоУмолчанию = defaultValue, применить = apply
        });
    }

    private TMP_Text СоздатьПодпись(string текст, Vector2 позиция)
    {
        GameObject go = new GameObject("Подпись_" + текст, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(панель, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(290, 30);
        rect.anchoredPosition = позиция;
        TMP_Text label = go.GetComponent<TMP_Text>();
        label.font = шаблонDropdown.captionText != null ? шаблонDropdown.captionText.font : TMP_Settings.defaultFontAsset;
        label.fontSize = 18;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.text = текст;
        return label;
    }

    private void ОбновитьЛокализацию()
    {
        bool english = ЯзыкСистемы.инстанс != null && ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English;
        if (заголовок != null) заголовок.text = english ? "Video Settings:" : "Настройки видео:";
        for (int i = 0; i < подписиВкладок.Count; i++)
            подписиВкладок[i].text = НазванияВкладок[i][english ? 1 : 0];

        for (int i = 0; i < настройки.Count; i++)
        {
            Настройка item = настройки[i];
            if (item.dropdown == null) continue;
            item.dropdown.ClearOptions();
            item.dropdown.AddOptions(new List<string>(english ? item.вариантыEng : item.вариантыРус));
            int value = Mathf.Clamp(item.dropdown.value, 0, item.вариантыРус.Length - 1);
            item.dropdown.SetValueWithoutNotify(value);
            item.dropdown.RefreshShownValue();
            TMP_Text label = панель.Find("Подпись_" + item.русский)?.GetComponent<TMP_Text>();
            if (label != null) label.text = english ? item.english : item.русский;
        }
    }

    private void ПоказатьВкладку(int индекс)
    {
        активнаяВкладка = индекс;
        for (int i = 0; i < настройки.Count; i++)
            if (настройки[i].dropdown != null)
                настройки[i].dropdown.gameObject.SetActive(настройки[i].вкладка == индекс);
        foreach (Transform child in панель)
        {
            if (child.name.StartsWith("Подпись_"))
            {
                Настройка item = настройки.Find(x => child.name == "Подпись_" + x.русский);
                if (item != null) child.gameObject.SetActive(item.вкладка == индекс);
            }
        }
        for (int i = 0; i < кнопкиВкладок.Count; i++)
        {
            Image image = кнопкиВкладок[i].GetComponent<Image>();
            image.color = i == индекс ? new Color(0.20f, 0.43f, 0.45f, 1f) : new Color(0.12f, 0.25f, 0.29f, 0.95f);
        }
    }

    public static void ПрименитьСохранённыеНастройки()
    {
        ПрименитьЧувствительностьМыши(PlayerPrefs.GetInt("ЧувствительностьМыши", 3));
        ПрименитьТени(PlayerPrefs.GetInt("Тени", 2));
        ПрименитьОсвещение(PlayerPrefs.GetInt("Освещение", 1));
        ПрименитьРастительность(PlayerPrefs.GetInt("Растительность", 4));
        ПрименитьFPS(PlayerPrefs.GetInt("ОграничениеFPS", 1));
        ПрименитьVSync(PlayerPrefs.GetInt("ВертикальнаяСинхронизация", 0));
        ПрименитьДальность(PlayerPrefs.GetInt("ДальностьПрорисовки", 2));
        ПрименитьМасштабРендеринга(PlayerPrefs.GetInt("МасштабРендеринга", 2));
        ПрименитьПостобработку(PlayerPrefs.GetInt("Постобработка", 1));
        ПрименитьРазмытиеДвижения(PlayerPrefs.GetInt("РазмытиеДвижения", 0));
    }

    private static void ПрименитьЧувствительностьМыши(int value)
    {
        ИгрокКамера.УстановитьЧувствительностьМыши(0.25f * (Mathf.Clamp(value, 0, 7) + 1));
    }

    private static void ПрименитьТени(int value)
    {
        if (value <= 0)
        {
            QualitySettings.shadows = ShadowQuality.Disable;
            УстановитьСвойствоPipeline("supportsMainLightShadows", false);
            УстановитьСвойствоPipeline("supportsAdditionalLightShadows", false);
            return;
        }

        QualitySettings.shadows = value == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
        QualitySettings.shadowResolution = value == 1 ? ShadowResolution.Low : value == 2 ? ShadowResolution.Medium : ShadowResolution.VeryHigh;

        int resolution = value == 1 ? 512 : value == 2 ? 1024 : 2048;
        УстановитьСвойствоPipeline("supportsMainLightShadows", true);
        УстановитьСвойствоPipeline("supportsAdditionalLightShadows", value >= 2);
        УстановитьСвойствоPipeline("mainLightShadowmapResolution", resolution);
        УстановитьСвойствоPipeline("additionalLightsShadowmapResolution", resolution);
    }

    private static void УстановитьСвойствоPipeline(string name, object value)
    {
        object pipeline = ПолучитьАктивныйRenderPipeline();
        if (pipeline == null) return;
        PropertyInfo property = pipeline.GetType().GetProperty(name);
        if (property == null || !property.CanWrite) return;
        object converted = property.PropertyType.IsEnum
            ? Enum.ToObject(property.PropertyType, value)
            : Convert.ChangeType(value, property.PropertyType);
        property.SetValue(pipeline, converted);
    }

    private static void ПрименитьОсвещение(int value)
    {
        QualitySettings.pixelLightCount = value == 0 ? 1 : value == 1 ? 2 : 4;
        try
        {
            object pipeline = ПолучитьАктивныйRenderPipeline();
            if (pipeline == null) return;
            PropertyInfo mode = pipeline.GetType().GetProperty("additionalLightsRenderingMode");
            if (mode != null && mode.CanWrite && mode.PropertyType.IsEnum)
            {
                string режим = value == 0 ? "PerVertex" : "PerPixel";
                mode.SetValue(pipeline, Enum.Parse(mode.PropertyType, режим));
            }
            PropertyInfo count = pipeline.GetType().GetProperty("maxAdditionalLightsCount");
            if (count != null && count.CanWrite)
                count.SetValue(pipeline, value == 0 ? 0 : value == 1 ? 2 : 4);
        }
        catch (Exception e) { Debug.LogWarning("Не удалось изменить качество дополнительного освещения: " + e.Message); }
    }

    private static object ПолучитьАктивныйRenderPipeline()
    {
        PropertyInfo property = typeof(GraphicsSettings).GetProperty("currentRenderPipeline", BindingFlags.Public | BindingFlags.Static);
        return property?.GetValue(null);
    }

    private static void ПрименитьРастительность(int value)
    {
        float density = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }[Mathf.Clamp(value, 0, 4)];
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            terrain.detailObjectDensity = density;
            terrain.detailObjectDistance = Mathf.Lerp(20f, 120f, density);
            terrain.treeDistance = Mathf.Lerp(20f, 200f, density);
            terrain.treeBillboardDistance = Mathf.Lerp(10f, 50f, density);
        }
    }

    private static void ПрименитьFPS(int value)
    {
        int[] fps = { 30, 60, 90, 120, 144, -1 };
        if (PlayerPrefs.GetInt("ВертикальнаяСинхронизация", 0) == 0)
            Application.targetFrameRate = fps[Mathf.Clamp(value, 0, fps.Length - 1)];
    }

    private static void ПрименитьVSync(int value)
    {
        QualitySettings.vSyncCount = value == 0 ? 0 : 1;
        if (value == 0) ПрименитьFPS(PlayerPrefs.GetInt("ОграничениеFPS", 1));
        else Application.targetFrameRate = -1;
    }

    private static void ПрименитьДальность(int value)
    {
        float[] distances = { 500f, 1000f, 1500f, 2000f };
        Camera camera = Camera.main;
        if (camera != null) camera.farClipPlane = distances[Mathf.Clamp(value, 0, distances.Length - 1)];
    }

    private static void ПрименитьМасштабРендеринга(int value)
    {
        float[] scales = { 0.5f, 0.75f, 1f, 1.25f };
        try
        {
            object pipeline = ПолучитьАктивныйRenderPipeline();
            PropertyInfo scaleProperty = pipeline?.GetType().GetProperty("renderScale");
            if (scaleProperty != null && scaleProperty.CanWrite)
                scaleProperty.SetValue(pipeline, scales[Mathf.Clamp(value, 0, scales.Length - 1)]);
        }
        catch (Exception e) { Debug.LogWarning("Не удалось изменить масштаб рендеринга: " + e.Message); }
    }

    private static void ПрименитьПостобработку(int value)
    {
        bool enabled = value == 1;
        foreach (MonoBehaviour behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (behaviour == null || behaviour.GetType().Name != "Volume") continue;
            if (behaviour.gameObject.scene.IsValid())
                behaviour.enabled = enabled;
        }

        foreach (Camera camera in Camera.allCameras)
        {
            foreach (MonoBehaviour component in camera.GetComponents<MonoBehaviour>())
            {
                if (component == null || component.GetType().Name != "UniversalAdditionalCameraData") continue;
                PropertyInfo property = component.GetType().GetProperty("renderPostProcessing");
                if (property != null && property.CanWrite)
                    property.SetValue(component, enabled);
            }
        }

        ПрименитьРазмытиеДвижения(PlayerPrefs.GetInt("РазмытиеДвижения", 0));
    }

    private static void ПрименитьРазмытиеДвижения(int value)
    {
        bool enabled = value == 1 && PlayerPrefs.GetInt("Постобработка", 1) == 1;
        foreach (MonoBehaviour behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (behaviour == null || !behaviour.GetType().Name.Contains("Volume") || !behaviour.gameObject.scene.IsValid()) continue;
            object profile = behaviour.GetType().GetProperty("profile")?.GetValue(behaviour);
            if (profile == null)
                profile = behaviour.GetType().GetProperty("sharedProfile")?.GetValue(behaviour);
            if (profile == null) continue;
            object components = profile.GetType().GetProperty("components")?.GetValue(profile);
            if (!(components is System.Collections.IEnumerable list)) continue;
            foreach (object component in list)
            {
                if (component == null || !component.GetType().Name.Contains("MotionBlur")) continue;
                PropertyInfo active = component.GetType().GetProperty("active");
                if (active != null && active.CanWrite) active.SetValue(component, enabled);
            }
        }
    }

}
