using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class ИнвентарьМеню : MonoBehaviour
{
    [Header("🔗 Инвентарь")]
    public Инвентарь инвентарь;

    [Header("UI слоты")]
    public Transform контейнерСлотов;
    public GameObject префабСлота;

    private Dictionary<ЭлементИнвентаря, СлотМеню> слоты =
        new Dictionary<ЭлементИнвентаря, СлотМеню>();

    [Header("UI Подсказка")]
    public GameObject панельПодсказки;   // сама панель подсказки
    public TMP_Text текстНазвание;
    public TMP_Text текстОписание;
    public TMP_Text текстРедкость;
    public TMP_Text текстВид;
    public TMP_Text текстЦена;
    public TMP_Text текстВес;

    public ЦветовоеСостояниеСлова редкость;
    public ЦветовоеСостояниеСлова вес;
    public ЦветовоеСостояниеСлова описание;
    private СлотМеню текущийСлот = null;

    public ПояснениеХранитель хранитель;
    public GameObject весы;
    public GameObject прочность;
    public TMP_Text прочностьТекст;
    public TMP_Text уронТекст;

    [Header("Пояснения UI")]
    public GameObject панельПояснений; // сама панель
    public Transform контейнерПояснений; // куда добавлять префабы
    public GameObject префабПояснение; // префаб с TMP_Text
    public СменитьУправление сменить;
    public GameObject урон;

    public void ПоказатьПояснения(СлотМеню слот)
    {
        // Если кликнули на тот же слот — скрываем панель и сбрасываем текущий слот
        if (текущийСлот == слот && панельПояснений.activeSelf)
        {
            панельПояснений.SetActive(false);
            текущийСлот = null;
            return;
        }

        текущийСлот = слот;

        // Очищаем контейнер от старых пояснений
        foreach (Transform child in контейнерПояснений)
            Destroy(child.gameObject);

        var предмет = слот.элемент.предмет;
        bool найдено = false;

        string текстДляПоиска = предмет.текущееНазвание + " " + предмет.текущееОписание;

        foreach (var пояснение in хранитель.словаСПояснениями)
        {
            if (string.IsNullOrEmpty(пояснение.слово))
                continue;

            string pattern = $@"\b{Regex.Escape(пояснение.слово)}\b";
            if (Regex.IsMatch(текстДляПоиска, pattern))
            {
                найдено = true;

                GameObject go = Instantiate(префабПояснение, контейнерПояснений);
                TMP_Text tmp = go.GetComponentInChildren<TMP_Text>();

                var пояснениеUI = go.GetComponent<ПояснениеUI>();
                if (пояснениеUI != null)
                {
                    string финальныйТекст;

                    if (пояснение.слово == "Хрупкая")
                    {
                        финальныйТекст = (сменить != null && сменить.скрипт != null)
                            ? $"«Хрупкая»\nСломайте карту \"{сменить.скрипт.BreakKey}\"!"
                            : "Ошибка: нет ссылки на СменитьУправление!";
                    }
                    else if (пояснение.слово == "Fragile")
                    {
                        финальныйТекст = (сменить != null && сменить.скрипт != null)
                            ? $"«Fragile»\nBreak the \"{сменить.скрипт.BreakKey}\" card to activate it!"
                            : "Ошибка: нет ссылки на СменитьУправление!";
                    }
                    else
                    {
                        финальныйТекст = пояснение.пояснение;
                    }

                    пояснениеUI.Инициализировать(пояснение.слово, финальныйТекст);
                }

                var цветКомпонент = go.GetComponent<ЦветовоеСостояниеСлова>();
                if (цветКомпонент != null)
                {
                    цветКомпонент.текст = tmp;
                    цветКомпонент.ПрименитьЦвета();
                }
            }
        }

        // Показываем панель, если нашли хотя бы одно пояснение
        панельПояснений.SetActive(найдено);

        // Если ничего не нашли — сброс текущего слота
        if (!найдено)
            текущийСлот = null;
    }
    private void OnEnable()
    {
        if (инвентарь != null)
            инвентарь.Обновлен += Синхронизировать;
    }

    private void OnDisable()
    {
        if (инвентарь != null)
            инвентарь.Обновлен -= Синхронизировать;
    }
    private void Update()
    {
        if (текущийСлот != null && !текущийСлот.gameObject.activeInHierarchy)
        {
            СкрытьПодсказку();
        }
    }
    private void Синхронизировать()
    {
        if (инвентарь == null) return;

        var элементы = инвентарь.элементы;

        // Удаляем несуществующие слоты
        List<ЭлементИнвентаря> удалить = new List<ЭлементИнвентаря>();
        foreach (var пара in слоты)
            if (!элементы.Contains(пара.Key))
                удалить.Add(пара.Key);

        foreach (var эл in удалить)
        {
            Destroy(слоты[эл].gameObject);
            слоты.Remove(эл);
        }

        // Добавляем новые и обновляем существующие
        foreach (var эл in элементы)
        {
            if (слоты.ContainsKey(эл))
                слоты[эл].Обновить(эл);
            else
            {
                GameObject go = Instantiate(префабСлота, контейнерСлотов);
                var слот = go.GetComponent<СлотМеню>();
                слот.Установить(эл);
                слоты.Add(эл, слот);
            }
        }
    }

    // 🔥 Показать подсказку при наведении
    public void ПоказатьПодсказку(СлотМеню слот)
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьТекущийЯзык;



        if (слот == null || слот.элемент == null) return;

        текущийСлот = слот;
        панельПодсказки.SetActive(true);

        var предмет = слот.элемент.предмет;


        ОбновитьТекущийЯзык();

        // ====== Тексты ======

        if (предмет.Урон != 0)
        {
            урон.SetActive(true);
            уронТекст.text = слот.элемент.Урон.ToString("0.00").Replace('.', ',');
        }
        else
        {
            урон.SetActive(false);
            уронТекст.text = "";
        }


        float ценаДляUI = предмет.Рыба ? слот.элемент.цена : предмет.МинСтоимость;
        текстЦена.text =  ценаДляUI.ToString("F2") + " $" ;
        if(предмет.вид == Вид.Здоровье)
        {
           
            прочность.SetActive(true);
            прочностьТекст.text = слот.элемент.прочность.ToString("F2");


        }
        else
        {
           
            прочность.SetActive(false);
            прочностьТекст.text = "";


        }

        float весДляUI = предмет.Рыба ? слот.элемент.вес : предмет.МинВес;
        string единицаВес = "";
        if (ЯзыкСистемы.инстанс != null && ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            единицаВес = предмет.Вес switch
            {
                Вес.Гр => " гр",
                Вес.Кг => " кг",
                Вес.Цн => " цн",
                Вес.Тн => " тн",
                _ => ""
            };
        }
        else
        {
            единицаВес = предмет.Вес switch
            {
                Вес.Гр => " g",
                Вес.Кг => " kg",
                Вес.Цн => " cwt",
                Вес.Тн => " t",
                _ => ""
            };
        }



        текстВес.text = весДляUI.ToString("0.##") + единицаВес;

        редкость.ПрименитьЦвета();
        вес.ПрименитьЦветЕслиЕстьСлово();
        описание.ПрименитьЦвета();

        

        // ====== Расчёт позиции панели ======
        RectTransform slotRT = слот.GetComponent<RectTransform>();
        RectTransform panelRT = панельПодсказки.GetComponent<RectTransform>();

        // Позиция слота в экранных координатах
        Vector3 slotScreenPos = RectTransformUtility.WorldToScreenPoint(null, slotRT.position);

        // Начальная позиция — справа и чуть вниз
        Vector3 pos = slotScreenPos + new Vector3(slotRT.rect.width + 300f, -40f, 0f);

        // Размер панели с учётом scale
        float panelWidth = panelRT.rect.width * panelRT.lossyScale.x;
        float panelHeight = panelRT.rect.height * panelRT.lossyScale.y;

        // ====== Ограничение по экрану ======
        float clampedX = Mathf.Clamp(pos.x, panelWidth / 2f, Screen.width - panelWidth / 2f);
        float clampedY = Mathf.Clamp(pos.y, panelHeight / 2f, Screen.height - panelHeight / 2f);

        панельПодсказки.transform.position = new Vector3(clampedX, clampedY, 0f);
    }


    private void ОбновитьТекущийЯзык()
    {
        if (текущийСлот == null || текущийСлот.элемент == null) return;

        var item = текущийСлот.элемент.предмет;

        // ==== Имя и описание ====
        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            текстНазвание.text = item.названиеРУ;
            текстОписание.text = item.описаниеРУ;

            // ==== Вид и редкость (RU) ====
            текстРедкость.text = item.редкость.ToString();
            текстВид.text = item.вид.ToString();
        }
        else
        {
            текстНазвание.text = item.названиеEN;
            текстОписание.text = item.описаниеEN;

            // ==== Вид и редкость (EN) ====
            текстРедкость.text = item.редкостьen.ToString();
            текстВид.text = item.видEn.ToString();
        }

        // Обновить цвета после смены текста
        редкость.ПрименитьЦвета();
        вес.ПрименитьЦветЕслиЕстьСлово();
        описание.ПрименитьЦвета();
    }


    // 🔥 Скрыть подсказку при уходе мыши
    public void СкрытьПодсказку()
    {
        панельПодсказки.SetActive(false);
        текущийСлот = null;
    }

    // Можно оставить старый метод для совместимости
    public void СлотАктивен(СлотМеню слот)
    {
        Debug.Log($"Активен! Предмет: {слот.элемент.предмет.текущееНазвание}");
    }
}