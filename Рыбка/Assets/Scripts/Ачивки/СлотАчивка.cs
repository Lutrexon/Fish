using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class СлотАчивка : MonoBehaviour
{
    public Image иконка;
    public Image панель;
    public TMP_Text название;
    public TMP_Text описание;
    public TMP_Text счетчикТекст;
    public Slider прогресс;
    public Sprite иконкаВопрос;
    public Color неактивна;

    private СостояниеАчивки состояние;

    [Header("Цвета редкости")]
    public Color цветОбычная;
    public Color цветРедкая;
    public Color цветЭпическая;
    public Color цветЛегендарная;

    [Header("Debug")]
    public int debugТекущийПрогресс;
    public bool debugПолучена;



    void OnEnable()
    {




        ОбновитьЯзык();
    }


    private void OnDisable()
    {
        ОбновитьЯзык();
    }
    private void Awake()
    {
        ОбновитьЯзык();


    }

    private void Start()
    {

        ОбновитьЯзык();
        
    }

    public void ОбновитьЯзык()
    {
        bool выполнена = состояние.получена;
        var данные = состояние.данные;
        Локализация лок;
        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
            лок = данные.en;
        else
            лок = данные.ru;
        название.text = лок.название;
        if (состояние.текущийПрогресс == 0)
        {
            описание.text = "??????";
            return;
        }
            if (!выполнена && данные.первоеПолучение)
        {
            описание.text = лок.описание;

        }

            if (выполнена)
        {
            описание.text = лок.описание;
        }
    }

    public void Инициализация(СостояниеАчивки состояниеАчивки)
    {
        состояние = состояниеАчивки;
        Обновить();
    }

    public void Обновить()
    {
        debugТекущийПрогресс = состояние.текущийПрогресс;
        debugПолучена = состояние.получена;
        var данные = состояние.данные;
        int прогрессТекущий = состояние.текущийПрогресс;
        int цель = данные.счётчик;
        bool нужноПоказыватьПрогресс = цель > 1;
        bool выполнена = состояние.получена;
        bool естьПрогресс = цель > 0;

        Локализация лок;

        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
            лок = данные.en;
        else
            лок = данные.ru;

        // ====== СКРЫТАЯ СТАДИЯ ======
        if (состояние.текущийПрогресс == 0)
        {
            описание.text = "??????";
            иконка.sprite = иконкаВопрос;
            панель.color = неактивна;

            if (нужноПоказыватьПрогресс)
            {
                название.text = лок.название;
                прогресс.gameObject.SetActive(false);
                счетчикТекст.gameObject.SetActive(false);

                прогресс.maxValue = цель;
                прогресс.value = 0;
                счетчикТекст.text = "0 / " + цель;
            }
            else
            {
                прогресс.gameObject.SetActive(false);
                счетчикТекст.gameObject.SetActive(false);
            }

            return;
        }

        // ====== ОБНАРУЖЕНА (1+ прогресс) ======
        if (!выполнена && данные.первоеПолучение)
        {
          
            название.text = лок.название;
            описание.text = лок.описание;
            иконка.sprite = данные.иконкаНеАктивная;
            панель.color = неактивна;

            if (нужноПоказыватьПрогресс)
            {
                прогресс.gameObject.SetActive(true);
                счетчикТекст.gameObject.SetActive(true);

                прогресс.maxValue = цель;
                прогресс.value = состояние.текущийПрогресс;
                счетчикТекст.text = состояние.текущийПрогресс + " / " + цель;
            }
            else
            {
                прогресс.gameObject.SetActive(false);
                счетчикТекст.gameObject.SetActive(false);
            }

            return;
        }

        // ====== ПОЛНОСТЬЮ ВЫПОЛНЕНА ======
        if (выполнена)
        {
            название.text = лок.название;
            описание.text = лок.описание;
            иконка.sprite = данные.иконка;

            панель.color = ПолучитьЦветРедкости(данные.редкость);

            if (нужноПоказыватьПрогресс)
            {
                прогресс.gameObject.SetActive(true);
                счетчикТекст.gameObject.SetActive(true);

                прогресс.maxValue = цель;
                прогресс.value = цель;
                счетчикТекст.text = цель + " / " + цель;
            }
            else
            {
                прогресс.gameObject.SetActive(false);
                счетчикТекст.gameObject.SetActive(false);
            }

            return;
        }
    }

    public Color ПолучитьЦветРедкости(РедкостьА редкость)
    {
        switch (редкость)
        {
            case РедкостьА.Обычная:
                return цветОбычная;

            case РедкостьА.Редкая:
                return цветРедкая;

            case РедкостьА.Эпическая:
                return цветЭпическая;

            case РедкостьА.Легендарная:
                return цветЛегендарная;

            default:
                return Color.white;
        }
    }
}