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

    private void OnEnable()
    {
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
                кнопка.image.color = i == (int)текущаяВкладка ? цветАктивнойВкладки : цветНеактивнойВкладки;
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
    }

    private List<Предмет> ПолучитьКаталог()
    {
        List<Предмет> результат = new List<Предмет>();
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
            Destroy(контейнерСлотов.GetChild(i).gameObject);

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
        сетка.spacing = new Vector2(18f, 18f);
        сетка.padding = new RectOffset(16, 16, 16, 16);

        RectTransform область = контейнерСлотов.parent as RectTransform;
        float ширина = область != null ? область.rect.width : 1200f;
        float ширинаКарточки = Mathf.Max(260f, (ширина - 16f * 2f - 18f - 24f) / 2f);
        сетка.cellSize = new Vector2(ширинаКарточки, 220f);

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
}