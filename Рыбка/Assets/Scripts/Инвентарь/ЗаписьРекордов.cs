using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.IO;

[System.Serializable]
public class Рекорд
{
    public Предмет предмет;
    public float вес;
    public float цена;
    public GameObject слот;
    public bool новаяРыба;
    public bool новыйРекорд;
    public long новаяРыбаИстекаетUtcTicks;

    // Статистика всех экземпляров этого вида, отдельно от лучшего рекорда.
    public int количествоПоимок;
    public float суммарныйВесВКг;
    public float суммарнаяСтоимость;


}


[System.Serializable]
public class ДанныеРекордаЖурнала
{
    public string idПредмета;
    public float вес;
    public float цена;
    public bool новаяРыба;
    public bool новыйРекорд;
    public long новаяРыбаИстекаетUtcTicks;
    public int количествоПоимок;
    public float суммарныйВесВКг;
    public float суммарнаяСтоимость;
}

[System.Serializable]
public class ДанныеЖурналаПоСлоту
{
    public int версия = 1;
    public List<ДанныеРекордаЖурнала> рекорды = new List<ДанныеРекордаЖурнала>();
}

[ExecuteAlways]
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
    private bool данныеЖурналаЗагружены;
    private string путьКФайлуЖурнала;

    [Header("Время показа метки новой рыбы")]
    [Min(0.1f)] public float времяПоказаНовойРыбы = 5f;
    private float следующийШагПроверкиМетки;

    private void Awake()
    {
        ИнициализироватьПутьЖурнала();
        ЗагрузитьЖурналИзСлота();
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            НастроитьРавномерныеВкладки();
            return;
        }

        ИнициализироватьПутьЖурнала();
        if (!данныеЖурналаЗагружены)
            ЗагрузитьЖурналИзСлота();

        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьЛокализациюЖурнала;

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

        ОбновитьЛокализациюЖурнала();
        ОбновитьВидВкладок();
        ОбновитьСписок();
        ПрименитьШрифтЖурнала();
    }



    private void Update()
    {
        if (!Application.isPlaying || Time.unscaledTime < следующийШагПроверкиМетки)
            return;

        следующийШагПроверкиМетки = Time.unscaledTime + 0.25f;
        if (рекорды == null || рекорды.Count == 0)
            return;

        long сейчас = System.DateTime.UtcNow.Ticks;
        bool изменено = false;
        foreach (Рекорд запись in рекорды)
        {
            if (запись == null || !запись.новаяРыба)
                continue;

            if (запись.новаяРыбаИстекаетUtcTicks <= 0 || сейчас >= запись.новаяРыбаИстекаетUtcTicks)
            {
                запись.новаяРыба = false;
                запись.новаяРыбаИстекаетUtcTicks = 0;
                изменено = true;
            }
        }

        if (изменено)
        {
            СохранитьЖурналВСлот();
            if (isActiveAndEnabled && контейнерСлотов != null && контейнерСлотов.gameObject.activeInHierarchy)
                ОбновитьСписок();
        }
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            НастроитьРавномерныеВкладки();
    }

    private void НастроитьРавномерныеВкладки()
    {
        if (кнопкиВкладок == null || кнопкиВкладок.Length < 4 || кнопкиВкладок[0] == null)
            return;

        Transform панельВкладок = кнопкиВкладок[0].transform.parent;
        if (панельВкладок == null)
            return;

        // Все четыре кнопки должны находиться в одном Toolbar.
        for (int i = 1; i < 4; i++)
        {
            if (кнопкиВкладок[i] == null || кнопкиВкладок[i].transform.parent != панельВкладок)
                return;
        }

        HorizontalLayoutGroup раскладка = панельВкладок.GetComponent<HorizontalLayoutGroup>();
        if (раскладка == null)
            раскладка = панельВкладок.gameObject.AddComponent<HorizontalLayoutGroup>();

        раскладка.padding = new RectOffset(8, 8, 5, 5);
        раскладка.spacing = 8f;
        раскладка.childAlignment = TextAnchor.MiddleCenter;
        раскладка.childControlWidth = true;
        раскладка.childControlHeight = true;
        раскладка.childForceExpandWidth = true;
        раскладка.childForceExpandHeight = false;
        раскладка.childScaleWidth = false;
        раскладка.childScaleHeight = false;
        раскладка.reverseArrangement = false;

        // ToolbarDivider остаётся на своём месте визуально, но не участвует
        // в расчёте ширины четырёх вкладок.
        Transform разделитель = панельВкладок.Find("ToolbarDivider");
        if (разделитель != null)
        {
            LayoutElement элементРазметки = разделитель.GetComponent<LayoutElement>();
            if (элементРазметки == null)
                элементРазметки = разделитель.gameObject.AddComponent<LayoutElement>();
            элементРазметки.ignoreLayout = true;
        }

        for (int i = 0; i < 4; i++)
        {
            RectTransform rect = кнопкиВкладок[i].GetComponent<RectTransform>();
            if (rect == null)
                continue;

            // Image у корня вкладки должен оставаться видимым, а высота
            // фиксируется через LayoutElement, чтобы фон не схлопывался в линию.
            Image фонВкладки = кнопкиВкладок[i].GetComponent<Image>();
            if (фонВкладки != null)
                фонВкладки.enabled = true;

            LayoutElement размерВкладки = кнопкиВкладок[i].GetComponent<LayoutElement>();
            if (размерВкладки == null)
                размерВкладки = кнопкиВкладок[i].gameObject.AddComponent<LayoutElement>();

            размерВкладки.minWidth = -1f;
            размерВкладки.preferredWidth = -1f;
            размерВкладки.flexibleWidth = 1f;
            размерВкладки.minHeight = 60f;
            размерВкладки.preferredHeight = 60f;
            размерВкладки.flexibleHeight = 0f;

            Vector2 min = rect.anchorMin;
            Vector2 max = rect.anchorMax;
            min.x = 0.5f;
            max.x = 0.5f;
            rect.anchorMin = min;
            rect.anchorMax = max;

            Vector2 size = rect.sizeDelta;
            size.x = 0f;
            rect.sizeDelta = size;

            Vector2 position = rect.anchoredPosition;
            position.x = 0f;
            rect.anchoredPosition = position;
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)панельВкладок);
    }

    private void ИнициализироватьПутьЖурнала()
    {
        string новыйПутьКФайлу = null;
        if (!string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
            string папкаЖурнала = Path.Combine(СлотСохранения.текущийПутьСлота, "Журнал");
            новыйПутьКФайлу = Path.Combine(папкаЖурнала, "catch_journal.json");
            if (!Directory.Exists(папкаЖурнала))
                Directory.CreateDirectory(папкаЖурнала);
        }

        // При переходе на другой слот старые данные больше не относятся
        // к текущему журналу и должны быть загружены заново.
        if (!string.Equals(путьКФайлуЖурнала, новыйПутьКФайлу, System.StringComparison.OrdinalIgnoreCase))
        {
            путьКФайлуЖурнала = новыйПутьКФайлу;
            данныеЖурналаЗагружены = false;
        }
    }

    private void ЗагрузитьЖурналИзСлота()
    {
        if (данныеЖурналаЗагружены)
            return;

        данныеЖурналаЗагружены = true;
        if (рекорды == null)
            рекорды = new List<Рекорд>();
        else
            рекорды.Clear();

        // Новый/очищенный слот не имеет файла журнала: он должен начинаться
        // с пустого списка, а не наследовать сериализованные записи сцены.
        if (string.IsNullOrEmpty(путьКФайлуЖурнала) || !File.Exists(путьКФайлуЖурнала))
            return;

        try
        {
            if (каталогРыб == null)
                каталогРыб = new List<Предмет>();
            if (каталогРыб.Count == 0)
                каталогРыб.AddRange(Resources.LoadAll<Предмет>(string.Empty));

            string json = File.ReadAllText(путьКФайлуЖурнала);
            ДанныеЖурналаПоСлоту данные = JsonUtility.FromJson<ДанныеЖурналаПоСлоту>(json);
            if (данные == null || данные.рекорды == null)
                return;

            List<Рекорд> загруженные = new List<Рекорд>();
            bool просроченныеМеткиНайдены = false;
            long сейчасUtcTicks = System.DateTime.UtcNow.Ticks;
            foreach (ДанныеРекордаЖурнала сохранение in данные.рекорды)
            {
                if (сохранение == null || string.IsNullOrEmpty(сохранение.idПредмета))
                    continue;

                Предмет предмет = каталогРыб.Find(p => p != null && p.id == сохранение.idПредмета);
                if (предмет == null)
                    предмет = Resources.LoadAll<Предмет>(string.Empty)
                        .FirstOrDefault(p => p != null && p.id == сохранение.idПредмета);

                if (предмет == null)
                {
                    Debug.LogWarning("В журнале слота не найден вид рыбы с ID: " + сохранение.idПредмета, this);
                    continue;
                }

                bool новаяРыбаЕщёДействует = сохранение.новаяРыба &&
                    сохранение.новаяРыбаИстекаетUtcTicks > сейчасUtcTicks && !сохранение.новыйРекорд;
                if (сохранение.новаяРыба && !новаяРыбаЕщёДействует)
                    просроченныеМеткиНайдены = true;

                загруженные.Add(new Рекорд
                {
                    предмет = предмет,
                    вес = сохранение.вес,
                    цена = сохранение.цена,
                    новаяРыба = новаяРыбаЕщёДействует,
                    новыйРекорд = сохранение.новыйРекорд,
                    новаяРыбаИстекаетUtcTicks = новаяРыбаЕщёДействует ? сохранение.новаяРыбаИстекаетUtcTicks : 0,
                    количествоПоимок = Mathf.Max(0, сохранение.количествоПоимок),
                    суммарныйВесВКг = Mathf.Max(0f, сохранение.суммарныйВесВКг),
                    суммарнаяСтоимость = Mathf.Max(0f, сохранение.суммарнаяСтоимость)
                });
            }

            рекорды = загруженные;
            if (просроченныеМеткиНайдены)
                СохранитьЖурналВСлот();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Не удалось загрузить журнал улова текущего слота: " + e.Message, this);
        }
    }

    public void СохранитьЖурналВСлот()
    {
        if (!Application.isPlaying || !данныеЖурналаЗагружены)
            return;

        ИнициализироватьПутьЖурнала();
        if (string.IsNullOrEmpty(путьКФайлуЖурнала) ||
            string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
            return;

        string ожидаемыйПуть = Path.Combine(
            СлотСохранения.текущийПутьСлота, "Журнал", "catch_journal.json");
        if (!string.Equals(путьКФайлуЖурнала, ожидаемыйПуть, System.StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            // Истечение временных меток фиксируется в данных слота даже при
            // сохранении/закрытии журнала, когда UI-карточки не существуют.
            long сейчасUtcTicks = System.DateTime.UtcNow.Ticks;
            foreach (Рекорд запись in рекорды)
            {
                if (запись != null && запись.новаяРыба &&
                    (запись.новаяРыбаИстекаетUtcTicks <= 0 || сейчасUtcTicks >= запись.новаяРыбаИстекаетUtcTicks))
                {
                    запись.новаяРыба = false;
                    запись.новаяРыбаИстекаетUtcTicks = 0;
                }
            }

            ДанныеЖурналаПоСлоту данные = new ДанныеЖурналаПоСлоту();
            foreach (Рекорд запись in рекорды)
            {
                if (запись == null || запись.предмет == null || string.IsNullOrEmpty(запись.предмет.id))
                    continue;

                ИнициализироватьСтаруюСтатистику(запись);
                данные.рекорды.Add(new ДанныеРекордаЖурнала
                {
                    idПредмета = запись.предмет.id,
                    вес = запись.вес,
                    цена = запись.цена,
                    новаяРыба = запись.новаяРыба,
                    новыйРекорд = запись.новыйРекорд,
                    новаяРыбаИстекаетUtcTicks = запись.новаяРыбаИстекаетUtcTicks,
                    количествоПоимок = запись.количествоПоимок,
                    суммарныйВесВКг = запись.суммарныйВесВКг,
                    суммарнаяСтоимость = запись.суммарнаяСтоимость
                });
            }

            string папка = Path.GetDirectoryName(путьКФайлуЖурнала);
            if (!Directory.Exists(папка))
                Directory.CreateDirectory(папка);

            File.WriteAllText(путьКФайлуЖурнала, JsonUtility.ToJson(данные, true));
        }
        catch (System.Exception e)
        {
            Debug.LogError("Не удалось сохранить журнал улова текущего слота: " + e.Message, this);
        }
    }

    private void OnApplicationQuit()
    {
        СохранитьЖурналВСлот();
    }

    private void ПрименитьШрифтЖурнала()
    {
        // Name1 лежит внутри Resources/Fonts & Materials и используется
        // как единый шрифт для заголовков, вкладок, футера, поиска и карточек.
        TMP_FontAsset шрифт = Resources.Load<TMP_FontAsset>("Fonts & Materials/нейм 1");
        if (шрифт == null) return;

        // Убираем контур из материала Name1: карточки должны оставаться
        // чистыми, без серой обводки вокруг букв.
        Material материалШрифта = шрифт.material;
        if (материалШрифта != null)
        {
            if (материалШрифта.HasProperty("_OutlineWidth"))
                материалШрифта.SetFloat("_OutlineWidth", 0f);
            if (материалШрифта.HasProperty("_OutlineColor"))
                материалШрифта.SetColor("_OutlineColor", Color.clear);
        }

        Transform областьЖурнала = кореньЖурнала;
        if (областьЖурнала == null && контейнерСлотов != null &&
            контейнерСлотов.parent != null && контейнерСлотов.parent.parent != null)
            областьЖурнала = контейнерСлотов.parent.parent;

        if (областьЖурнала == null) return;

        TMP_Text[] всеТексты = областьЖурнала.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text текст in всеТексты)
        {
            if (текст == null) continue;
            текст.font = шрифт;
            текст.fontSharedMaterial = шрифт.material;
        }
    }

    private void OnDisable()
    {
        СохранитьЖурналВСлот();

        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьЛокализациюЖурнала;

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
            запись = new Рекорд
            {
                предмет = предмет,
                вес = вес,
                цена = цена,
                новаяРыба = true,
                новаяРыбаИстекаетUtcTicks = System.DateTime.UtcNow.AddSeconds(Mathf.Max(0.1f, времяПоказаНовойРыбы)).Ticks
            };
            рекорды.Add(запись);
        }
        else
        {
            ИнициализироватьСтаруюСтатистику(запись);
            // Новый рекорд определяется только улучшением максимального веса
            // этого вида рыбы. Рост цены сам по себе рекордом не считается.
            bool улучшенВес = вес > запись.вес;
            запись.вес = Mathf.Max(запись.вес, вес);
            запись.цена = Mathf.Max(запись.цена, цена);
            if (улучшенВес)
            {
                запись.новыйРекорд = true;
                запись.новаяРыба = false;
                запись.новаяРыбаИстекаетUtcTicks = 0;
            }
        }

        запись.количествоПоимок++;
        запись.суммарныйВесВКг += ПеревестиВКилограммы(вес, предмет.Вес);
        запись.суммарнаяСтоимость += цена;

        СохранитьЖурналВСлот();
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
        IEnumerable<Предмет> результат = текущаяВкладка == ВкладкаЖурнала.Новые
            // Вкладка «Новые» — история всех пойманных видов.
            // Порядок записей соответствует порядку первой поимки;
            // истечение метки не должно удалять карточку из истории.
            ? рекорды.Where(r => r != null && r.предмет != null).Select(r => r.предмет)
            : ПолучитьКаталог();

        // Поиск не раскрывает имя непойманной рыбы.
        if (!string.IsNullOrEmpty(запрос))
            результат = результат.Where(p =>
            {
                if (НайтиРекорд(p) == null) return false;
                string имя = ПолучитьНазвание(p);
                return !string.IsNullOrEmpty(имя) &&
                    имя.IndexOf(запрос, System.StringComparison.OrdinalIgnoreCase) >= 0;
            });

        // Рейтинги показывают только пойманные виды: неизвестные рыбы
        // остаются в общей вкладке и не занимают места в сортировках.
        if (текущаяВкладка == ВкладкаЖурнала.ПоЦене ||
            текущаяВкладка == ВкладкаЖурнала.ПоВесу)
        {
            результат = результат.Where(p => НайтиРекорд(p) != null);
        }

        switch (текущаяВкладка)
        {
            case ВкладкаЖурнала.ПоЦене:
                результат = результат
                    .OrderByDescending(p => НайтиРекорд(p).цена)
                    .ThenBy(ПолучитьИндексКаталога);
                break;
            case ВкладкаЖурнала.ПоВесу:
                // Вес разных рыб может храниться в граммах, килограммах,
                // центнерах или тоннах. Сравниваем в общей единице — кг.
                результат = результат
                    .OrderByDescending(p => ПеревестиВКилограммы(НайтиРекорд(p).вес, p.Вес))
                    .ThenBy(ПолучитьИндексКаталога);
                break;
            case ВкладкаЖурнала.Новые:
                // Сохраняем хронологию первой поимки, не сортируем по каталогу.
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

        // В Play Mode карточки всегда создаются из назначенного Prefab.
        // Сохранённые в сцене Edit Mode preview-объекты не должны подменять шаблон.
        if (Application.isPlaying)
        {
            for (int i = контейнерСлотов.childCount - 1; i >= 0; i--)
                Destroy(контейнерСлотов.GetChild(i).gameObject);
        }

        // В Edit Mode можно переиспользовать preview-карточки редактора.
        int существовало = Application.isPlaying ? 0 : контейнерСлотов.childCount;
        int использовать = Mathf.Min(существовало, список.Count);

        foreach (Рекорд запись in рекорды)
            if (запись != null) запись.слот = null;

        for (int i = 0; i < список.Count; i++)
        {
            GameObject слотОбъект = i < использовать
                ? контейнерСлотов.GetChild(i).gameObject
                : Instantiate(префабСлота, контейнерСлотов);

            слотОбъект.SetActive(true);
            слотОбъект.transform.SetSiblingIndex(i);

            СлотИнвентаряРекорды ui = слотОбъект.GetComponent<СлотИнвентаряРекорды>();
            if (ui == null)
            {
                Debug.LogError("В префабе журнала отсутствует СлотИнвентаряРекорды.", слотОбъект);
                слотОбъект.SetActive(false);
                continue;
            }

            Предмет предмет = список[i];
            Рекорд запись = НайтиРекорд(предмет);
            if (запись == null)
                ui.УстановитьНеизвестнуюРыбу(предмет);
            else
            {
                запись.слот = слотОбъект;
                ui.Установить(предмет, запись.вес, запись.цена);
                float осталосьСекунд = запись.новаяРыба && запись.новаяРыбаИстекаетUtcTicks > System.DateTime.UtcNow.Ticks
                    ? (float)System.TimeSpan.FromTicks(запись.новаяРыбаИстекаетUtcTicks - System.DateTime.UtcNow.Ticks).TotalSeconds
                    : 0f;
                ui.УстановитьСостояниеМетки(запись.новаяРыба && осталосьСекунд > 0f, запись.новыйРекорд, осталосьСекунд);
            }
        }

        for (int i = контейнерСлотов.childCount - 1; i >= список.Count; i--)
        {
            GameObject лишняяКарточка = контейнерСлотов.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(лишняяКарточка);
            else DestroyImmediate(лишняяКарточка);
        }
    }

    private void НастроитьСеткуКарточек()
    {
        if (контейнерСлотов == null) return;

        // Существующие настройки GridLayoutGroup и RectTransform принадлежат сцене.
        // Значения по умолчанию задаём только новым компонентам.
        GridLayoutGroup сетка = контейнерСлотов.GetComponent<GridLayoutGroup>();
        if (сетка == null)
        {
            сетка = контейнерСлотов.gameObject.AddComponent<GridLayoutGroup>();
            сетка.startAxis = GridLayoutGroup.Axis.Horizontal;
            сетка.startCorner = GridLayoutGroup.Corner.UpperLeft;
            сетка.childAlignment = TextAnchor.UpperLeft;
            сетка.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            сетка.constraintCount = 2;
            сетка.spacing = new Vector2(20f, 20f);
            сетка.padding = new RectOffset(16, 16, 16, 16);
            сетка.cellSize = new Vector2(600f, 230f);
        }

        ContentSizeFitter размер = контейнерСлотов.GetComponent<ContentSizeFitter>();
        if (размер == null)
        {
            размер = контейнерСлотов.gameObject.AddComponent<ContentSizeFitter>();
            размер.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            размер.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }

    /// <summary>
    /// Пересчитывает layout карточек после обновления списка и возвращает прокрутку к началу.
    /// Не изменяет сохранённые размеры, anchors или отступы элементов интерфейса.
    /// </summary>
    private void ПересчитатьМакетИВернутьВерх()
    {
        if (контейнерСлотов == null) return;

        Canvas.ForceUpdateCanvases();

        RectTransform content = контейнерСлотов as RectTransform;
        if (content != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        if (scrollRectЖурнала != null)
            scrollRectЖурнала.verticalNormalizedPosition = 1f;

        Canvas.ForceUpdateCanvases();
    }

    private void ОбновитьФутер()
    {
        List<Рекорд> пойманные = рекорды.Where(r => r != null && r.предмет != null).ToList();
        foreach (Рекорд запись in пойманные)
            ИнициализироватьСтаруюСтатистику(запись);

        float сумма = пойманные.Sum(r => r.суммарнаяСтоимость);
        float общийВесВКг = пойманные.Sum(r => r.суммарныйВесВКг);
        int всегоПоимок = пойманные.Sum(r => r.количествоПоимок);
        if (текстОбщейСтоимость != null) текстОбщейСтоимость.text = сумма.ToString("F2", ПолучитьКультуру()) + " $";
        if (текстОбщегоВеса != null)
        {
            текстОбщегоВеса.richText = true;
            текстОбщегоВеса.text = ФорматироватьОбщийВес(общийВесВКг);
        }
        if (текстВсегоРыб != null) текстВсегоРыб.text = всегоПоимок.ToString();
    }

    private void ИнициализироватьСтаруюСтатистику(Рекорд запись)
    {
        if (запись == null || запись.предмет == null || запись.количествоПоимок > 0) return;
        // Старые сохранения содержат только лучший улов вида. Считаем его одной
        // исторической поимкой, чтобы обновление не обнуляло прежнюю статистику.
        запись.количествоПоимок = 1;
        запись.суммарныйВесВКг = ПеревестиВКилограммы(запись.вес, запись.предмет.Вес);
        запись.суммарнаяСтоимость = запись.цена;
    }

    private static float ПеревестиВКилограммы(float значение, Вес единица)
    {
        switch (единица)
        {
            case Вес.Гр: return значение / 1000f;
            case Вес.Кг: return значение;
            case Вес.Цн: return значение * 100f;
            case Вес.Тн: return значение * 1000f;
            default: return значение;
        }
    }

    private static string ФорматироватьОбщийВес(float весВКг)
    {
        bool english = ЯзыкСистемы.инстанс != null &&
            ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English;

        // Число остаётся обычным цветом, цветом выделяется только сокращение
        // единицы измерения — в точности как в карточках журнала.
        if (весВКг < 1f)
        {
            float граммы = весВКг * 1000f;
            return граммы.ToString("F0", ПолучитьКультуру()) +
                " <color=#AEB7B7>" + (english ? "g" : "гр") + "</color>";
        }
        if (весВКг < 1000f)
            return весВКг.ToString("F2", ПолучитьКультуру()) +
                " <color=#E65C5C>" + (english ? "kg" : "кг") + "</color>";
        if (весВКг < 100000f)
            return (весВКг / 100f).ToString("F2", ПолучитьКультуру()) +
                " <color=#E6A23C>" + (english ? "cwt" : "цн") + "</color>";
        return (весВКг / 1000f).ToString("F2", ПолучитьКультуру()) +
            " <color=#FFC83D>" + (english ? "t" : "т") + "</color>";
    }

    private static System.Globalization.CultureInfo ПолучитьКультуру()
    {
        return ЯзыкСистемы.инстанс != null &&
            ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English
            ? System.Globalization.CultureInfo.GetCultureInfo("en-US")
            : System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    }

    private void ОбновитьЛокализациюЖурнала()
    {
        bool english = ЯзыкСистемы.инстанс != null &&
            ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English;
        string[] tabs = english
            ? new[] { "ALL", "NEW", "BY PRICE", "BY WEIGHT" }
            : new[] { "ВСЕ", "НОВЫЕ", "ПО ЦЕНЕ", "ПО ВЕСУ" };

        if (кнопкиВкладок != null)
        {
            for (int i = 0; i < кнопкиВкладок.Length && i < tabs.Length; i++)
            {
                if (кнопкиВкладок[i] == null) continue;
                TMP_Text label = кнопкиВкладок[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = tabs[i];
            }
        }

        if (кореньЖурнала == null && контейнерСлотов != null && контейнерСлотов.parent != null)
            кореньЖурнала = контейнерСлотов.parent.parent as RectTransform;
        if (кореньЖурнала != null)
        {
            УстановитьТекст(кореньЖурнала.Find("Header/JournalTitle"), english ? "Catch Journal" : "Журнал улова");
            УстановитьТекст(кореньЖурнала.Find("Footer/TotalPrice/Label"), english ? "TOTAL VALUE" : "ОБЩАЯ СТОИМОСТЬ");
            УстановитьТекст(кореньЖурнала.Find("Footer/TotalWeight/Label"), english ? "TOTAL WEIGHT" : "ОБЩИЙ ВЕС");
            УстановитьТекст(кореньЖурнала.Find("Footer/TotalFish/Label"), english ? "TOTAL FISH" : "ВСЕГО РЫБ");
            Transform back = кореньЖурнала.Find("Footer");
            if (back != null)
            {
                TMP_Text[] texts = back.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text text in texts)
                    if (text.text == "Вернуться в меню" || text.text == "Back to menu")
                        text.text = english ? "Back to menu" : "Вернуться в меню";
            }
        }

        if (полеПоиска != null && полеПоиска.placeholder != null)
        {
            TMP_Text placeholder = полеПоиска.placeholder.GetComponent<TMP_Text>();
            if (placeholder != null)
                placeholder.text = english ? "Enter a name..." : "Введите название...";
        }
        ОбновитьФутер();
    }

    private static void УстановитьТекст(Transform target, string value)
    {
        if (target == null) return;
        TMP_Text text = target.GetComponent<TMP_Text>();
        if (text != null) text.text = value;
    }

    public void ОтметитьНовыеПросмотренными()
    {
        foreach (Рекорд запись in рекорды)
            if (запись != null)
            {
                запись.новаяРыба = false;
                запись.новаяРыбаИстекаетUtcTicks = 0;
            }
        СохранитьЖурналВСлот();
        ОбновитьСписок();
    }

    /// <summary>Создаёт и сохраняет структуру журнала прямо в открытой сцене из Edit Mode.</summary>
    public void СоздатьИнтерфейсВРедакторе()
    {
        СобратьПолнуюКомпоновку();
        НастроитьОтступыЖурналаВИерархии();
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
        // Геометрия окна полностью управляется RectTransform в сцене.
        // Здесь только восстанавливаем ссылки и функциональные компоненты.
        if (кореньЖурнала == null && контейнерСлотов != null &&
            контейнерСлотов.parent != null && контейнерСлотов.parent.parent != null)
            кореньЖурнала = контейнерСлотов.parent.parent as RectTransform;
        if (кореньЖурнала == null) return;

        scrollRectЖурнала = кореньЖурнала.GetComponent<ScrollRect>();
        RectTransform viewport = контейнерСлотов != null
            ? контейнерСлотов.parent as RectTransform
            : scrollRectЖурнала != null ? scrollRectЖурнала.viewport : null;
        RectTransform content = контейнерСлотов as RectTransform;

        if (viewport != null)
        {
            RectMask2D rectMask = viewport.GetComponent<RectMask2D>();
            if (rectMask == null) rectMask = viewport.gameObject.AddComponent<RectMask2D>();
            rectMask.enabled = true;
        }

        if (scrollRectЖурнала != null)
        {
            if (viewport != null) scrollRectЖурнала.viewport = viewport;
            if (content != null) scrollRectЖурнала.content = content;
        }
    }

    /// <summary>
    /// Настраивает расстояния между вкладками, областью прокрутки и карточками
    /// непосредственно на существующих объектах иерархии сцены.
    /// Вызывается только из Edit Mode, чтобы не перезаписывать сцену при запуске.
    /// </summary>
    private void НастроитьОтступыЖурналаВИерархии()
    {
        if (Application.isPlaying || кореньЖурнала == null || контейнерСлотов == null)
            return;

        Transform toolbar = кореньЖурнала.Find("Toolbar");
        if (toolbar != null)
        {
            // Равные ячейки остаются на anchors, а увеличенные внутренние
            // отступы создают стабильный зазор между плашками вкладок.
            for (int i = 0; i < 4; i++)
            {
                Transform tab = toolbar.Find("Tab_" + i);
                RectTransform tabRect = tab as RectTransform;
                if (tabRect == null) continue;
                tabRect.offsetMin = new Vector2(8f, 5f);
                tabRect.offsetMax = new Vector2(-8f, -5f);
            }
        }

        RectTransform viewport = контейнерСлотов.parent as RectTransform;
        if (viewport != null)
        {
            // Оставляем свободное место между Toolbar и первым рядом,
            // а также между последним рядом и Footer.
            viewport.anchorMin = new Vector2(0.035f, 0.20f);
            viewport.anchorMax = new Vector2(0.955f, 0.745f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;

            RectMask2D mask = viewport.GetComponent<RectMask2D>();
            if (mask == null) mask = viewport.gameObject.AddComponent<RectMask2D>();
            mask.enabled = true;
        }

        GridLayoutGroup grid = контейнерСлотов.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.padding = new RectOffset(18, 18, 22, 22);
            grid.spacing = new Vector2(18f, 18f);
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperLeft;
        }

        ContentSizeFitter fitter = контейнерСлотов.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = контейнерСлотов.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRectЖурнала = кореньЖурнала.GetComponent<ScrollRect>();
        if (scrollRectЖурнала != null)
        {
            scrollRectЖурнала.viewport = viewport;
            scrollRectЖурнала.content = контейнерСлотов as RectTransform;
            scrollRectЖурнала.horizontal = false;
            scrollRectЖурнала.vertical = true;
        }

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(контейнерСлотов as RectTransform);
        if (viewport != null) LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
        Canvas.ForceUpdateCanvases();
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

        // В Play Mode нельзя создавать/перекомпоновывать сцену.
        // Полная структура должна быть создана и сохранена в Edit Mode.
        if (Application.isPlaying) return;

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