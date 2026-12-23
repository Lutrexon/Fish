using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;


public class ИнвентарьМенюПродавец : MonoBehaviour
{
    public List<ЭлементИнвентаря> элементы = new List<ЭлементИнвентаря>();
    [Header("UI слоты")]
    public Transform контейнерСлотов;
    public GameObject префабСлота;


    [Header("UI Подсказка")]
    public GameObject панельПодсказки;   // сама панель подсказки
    public TMP_Text текстНазвание;
    public TMP_Text текстОписание;






    public Image картинкаОшибка; // тот самый новый image


    public ЦветовоеСостояниеСлова описание;
    public СлотМеню текущийСлот = null;


    

    public GameObject прочность;
    public TMP_Text прочностьТекст;

    public УстановитьЦену установить;
    public ОрганизаторИнвентаря[] организаторы;
    public Image ПредложенныйТовар;

    public СистемнаяЗагрузка загрузка;
    public List<ОрганизаторИнвентаря> всеОрганизаторы2;
 
    private void Start()
    {
        ПредложенныйТовар.color = new Color(
      ПредложенныйТовар.color.r,
      ПредложенныйТовар.color.g,
      ПредложенныйТовар.color.b,
      0f // альфа = 0
  );

    }
    private void OnEnable()
    {
        // Индикатор ошибки не должен перехватывать наведение и клики по товарам.
        if (картинкаОшибка != null)
        {
            картинкаОшибка.raycastTarget = false;
            картинкаОшибка.gameObject.SetActive(false);
        }

        СоздатьСлоты();
    }
    private void OnDisable()
    {
        панельПодсказки.SetActive(false);
        ПредложенныйТовар.color = new Color(
     ПредложенныйТовар.color.r,
     ПредложенныйТовар.color.g,
     ПредложенныйТовар.color.b,
     0f // альфа = 0
 );
        текущийСлот = null;
        картинкаОшибка.gameObject.SetActive(false);
        
    }
    private void СоздатьСлоты()
    {
        // 🔥 чистим старые слоты
        for (int i = контейнерСлотов.childCount - 1; i >= 0; i--)
        {
            Destroy(контейнерСлотов.GetChild(i).gameObject);
        }

        // 🧱 создаём новые
        foreach (var элемент in элементы)
        {
            if (элемент == null || элемент.предмет == null)
                continue;

            GameObject слотGO = Instantiate(префабСлота, контейнерСлотов);
            СлотМеню слот = слотGO.GetComponent<СлотМеню>();

            if (слот == null)
            {
                Debug.LogError("❌ В префабе слота нет СлотМеню!");
                continue;
            }

            слот.Установить(элемент);
        }
    }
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
        ПредложенныйТовар.color = new Color(
    ПредложенныйТовар.color.r,
    ПредложенныйТовар.color.g,
    ПредложенныйТовар.color.b,
    1f // альфа = 1
);


        ПредложенныйТовар.sprite = слот.элемент.предмет.иконка;




        float ценаДляUI = предмет.Рыба ? слот.элемент.цена : слот.элемент.цена;
        
        if (предмет.вид == Вид.Здоровье)
        {

            прочность.SetActive(true);
            прочностьТекст.text = слот.элемент.прочность.ToString();


        }
        else
        {

            прочность.SetActive(false);
            прочностьТекст.text = "";


        }

       



    

       
       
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
            
        }
        else
        {
            текстНазвание.text = item.названиеEN;
            текстОписание.text = item.описаниеEN;

            // ==== Вид и редкость (EN) ====
            
        }

        // Обновить цвета после смены текста
      
       
        описание.ПрименитьЦвета();
    }
    public void КупитьПредмет(СлотМеню слот)
    {
        

        if (установить.золото < слот.элемент.цена)
        {
            установить.ИмпульсНедостаточноЗолота();
            ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Запрет");
            картинкаОшибка.gameObject.SetActive(false);
            return;
           
        }


        var всеОрганизаторы = FindObjectsOfType<ОрганизаторИнвентаря>();


        foreach (var орг in всеОрганизаторы)
        {
            var оргг = ПолучитьЗаполненныйОрганизатор(слот.элемент.предмет, слот.элемент.количество);

            if (оргг != null)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Запрет");
                картинкаОшибка.gameObject.SetActive(true);
                картинкаОшибка.sprite = оргг.иконка; // у типа должна быть иконка

                return;
            }


            // 🔎 Проверяем — подходит ли тип
            if (орг.допустимыйТип == слот.элемент.предмет.тип)
            {
                int осталось = орг.ДобавитьСОрганизацией(слот.элемент.предмет, слот.элемент.количество,
                    слот.элемент.цена, слот.элемент.вес,
                    слот.элемент.прочность,
                    слот.элемент.ВремяГниения, слот.элемент.Свежий, слот.элемент.ПрименённаяСвежесть,
                   слот.элемент.МинРазмер, слот.элемент.МаксРазмер, слот.элемент.Урон);





            }

        }

      
        загрузка.СохранитьВсеИнвентари(всеОрганизаторы2);
        foreach (var орг in всеОрганизаторы2)
        {
            орг.СохранитьИнвентарь();
        }
        ЗвуковойЭфект.Instance.ПроигратьЗвук2Д("Покупка/Продажа");
        картинкаОшибка.gameObject.SetActive(false);
        установить.ПолучитьЗолото(слот.элемент.цена, false);
    }

    private ОрганизаторИнвентаря ПолучитьЗаполненныйОрганизатор(Предмет предмет, int количество)
    {
        foreach (var орг in организаторы)
        {
            if (орг.допустимыйТип == предмет.тип)
            {
                if (!орг.МожноДобавить(предмет, количество))
                    return орг; // вот он, виновник торжества
            }
        }

        return null;
    }


    // 🔥 Скрыть подсказку при уходе мыши
    public void СкрытьПодсказку()
    {
        ПредложенныйТовар.color = new Color(
     ПредложенныйТовар.color.r,
     ПредложенныйТовар.color.g,
     ПредложенныйТовар.color.b,
     0f // альфа = 0
 );
        панельПодсказки.SetActive(false);
        текущийСлот = null;
    }

    // Можно оставить старый метод для совместимости
    public void СлотАктивен(СлотМеню слот)
    {
        Debug.Log($"Активен! Предмет: {слот.элемент.предмет.текущееНазвание}");
    }
}
