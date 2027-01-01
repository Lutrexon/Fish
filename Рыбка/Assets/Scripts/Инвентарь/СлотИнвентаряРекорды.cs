using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class СлотИнвентаряРекорды : MonoBehaviour
{
    public Image иконка;
    public TMP_Text название;
    public TMP_Text весText;
    public TMP_Text ценаText;
    public TMP_Text текстНовыйРекорд;
    public ХранениеТекстаЦвет цвет;
    public Animator аниматорРекорда; // Animator для нового рекорда
    [SerializeField] private GameObject фонЛенты;

    private Вес текущийВес;
    private Coroutine таймерСтирания;

    private bool меткаЗаблокирована;
    [SerializeField] private bool разметкаИсправлена;
    private bool неизвестнаяРыба;
    public Предмет текущийПредмет;


    [Header("Цвета меток")]
    public Color цветНоваяРыба = new Color(1f, 0.3f, 0.3f); // красный/розовый
    public Color цветНовыйРекорд = new Color(1f, 0.85f, 0.2f); // золотистый

    [Header("Локализация меток")]
    public string новыйРекордРУ = "Новый рекорд!";
    public string новыйРекордEN = "New record!";
    public string новаяРыбаРУ = "Новая рыба!";
    public string новаяРыбаEN = "New fish!";
    private float текущийВесЗначение;
    private float текущаяЦенаЗначение;
    private bool текущийНовыйРекорд;
    public bool показатьНовуюРыбуПриОбновлении = false;
    public bool показатьНовыйРекордПриОбновлении = false;

    private void OnEnable()
    {
       

        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён += ОбновитьТекущийЯзык;
       

        // обновляем текст и единицы веса при включении
        ОбновитьКл(текущийВесЗначение, текущаяЦенаЗначение);
    }
    public void ОбновитьКл(float вес, float цена)
    {
        ОбновитьМеткиПоЯзыку();
        ОбновитьТекущийЯзык();

        // В журнале весь вес отображается в килограммах.
        string весСтрокой = вес.ToString("F2", CultureInfo.GetCultureInfo("ru-RU"));
        string ценаСтрокой = цена.ToString("F2", CultureInfo.GetCultureInfo("ru-RU"));

        if (весText != null)
        {
            весText.text = весСтрокой + " <color=#E65C5C>кг</color>";
            весText.gameObject.SetActive(true);
        }

        if (ценаText != null)
        {
            ценаText.text = ценаСтрокой + " $";
            ценаText.gameObject.SetActive(true);
        }

    }

    private void OnDisable()
    {
        if (ЯзыкСистемы.инстанс != null)
            ЯзыкСистемы.ЯзыкСменён -= ОбновитьТекущийЯзык;
      
    }
    public void СкрытьМетки()
    {
        if (показатьНовуюРыбуПриОбновлении)
        {
            return;
        }
       
       

        текстНовыйРекорд.text = "";
        if (фонЛенты != null) фонЛенты.SetActive(false);
    }
    public void ПоказатьНовуюРыбу()
    {
       
        if (показатьНовыйРекордПриОбновлении)
        {
            return;
        }
        показатьНовуюРыбуПриОбновлении = true;
        if (фонЛенты != null) фонЛенты.SetActive(true);
        ОбновитьМеткиПоЯзыку();
        if (аниматорРекорда != null && аниматорРекорда.enabled)
            аниматорРекорда.Play("Рекорд", 0, 0f);
    }
    public void ОбновитьТекущийЯзык()
    {
        if (текущийПредмет == null) return;
        if (!gameObject.activeInHierarchy) return;
        if (неизвестнаяРыба)
        {
            if (название != null) название.text = "???";
            return;
        }

        if (название == null || текущийПредмет == null) return;
        if (ЯзыкСистемы.инстанс == null)
        {
            название.text = текущийПредмет.названиеРУ;
            return;
        }

        название.text = (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
            ? текущийПредмет.названиеРУ
            : текущийПредмет.названиеEN;
    }


    public void Установить(Предмет предмет, float вес, float цена, bool новыйРекорд = false)
    {
        ИсправитьРазметкуКарточки();
        текущийПредмет = предмет;
        неизвестнаяРыба = false;
        текущийВесЗначение = вес;
        текущаяЦенаЗначение = цена;
        текущийНовыйРекорд = новыйРекорд;

        if (иконка != null)
        {
            иконка.sprite = предмет.иконка;
            иконка.color = Color.white;
        }
        текущийВес = предмет.Вес;

        // заставляем Canvas пересчитать, чтобы TMP точно обновился
        Canvas.ForceUpdateCanvases();

        ОбновитьТекущийЯзык();
        ОбновитьКл(текущийВесЗначение, текущаяЦенаЗначение);
       
    }


    private string ПолучитьЕдиницу(Вес вес)
    {
        if (ЯзыкСистемы.инстанс != null &&
            ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.English)
        {
            // Английские сокращения
            switch (вес)
            {
                case Вес.Гр: return "g";
                case Вес.Кг: return "Kg";
                case Вес.Цн: return "cwt";
                case Вес.Тн: return "t";
                default: return "";
            }
        }
        else
        {
            // Русские сокращения
            switch (вес)
            {
                case Вес.Гр: return "гр";
                case Вес.Кг: return "кг";
                case Вес.Цн: return "цн";
                case Вес.Тн: return "тн";
                default: return "";
            }
        }
    }

    private void ОбновитьМеткиПоЯзыку()
    {
       

      if (показатьНовыйРекордПриОбновлении)
        {
            bool русский = ЯзыкСистемы.инстанс == null ||
                ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский;
            текстНовыйРекорд.text = русский ? новыйРекордРУ : новыйРекордEN;

            return;

        }
        else if(показатьНовуюРыбуПриОбновлении)
        {
            bool русский = ЯзыкСистемы.инстанс == null ||
                ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский;
            текстНовыйРекорд.text = русский ? новаяРыбаРУ : новаяРыбаEN;
          
        }
       
    }
    public void ПоказатьНовыйРекорд()
    {
        показатьНовуюРыбуПриОбновлении = false;

       
      

        показатьНовыйРекордПриОбновлении = true;
        if (фонЛенты != null) фонЛенты.SetActive(true);
        ОбновитьМеткиПоЯзыку();
        if (аниматорРекорда != null && аниматорРекорда.enabled)
            аниматорРекорда.Play("Рекорд", 0, 0f);
    }




    // Карточка вида рыбы, который игрок ещё не поймал.
    // Оригинальная иконка используется как затемнённый силуэт.
    public void УстановитьНеизвестнуюРыбу(Предмет предмет)
    {
        ИсправитьРазметкуКарточки();

        текущийПредмет = предмет;
        неизвестнаяРыба = true;
        текущийВес = предмет != null ? предмет.Вес : Вес.Кг;
        текущийВесЗначение = 0f;
        текущаяЦенаЗначение = 0f;
        текущийНовыйРекорд = false;

        if (иконка != null)
        {
            иконка.sprite = ПиксельныеИконкиЖурнала.Получить("unknownFish");
            иконка.color = new Color32(5, 12, 14, 255);
            иконка.rectTransform.localRotation = Quaternion.identity;
            иконка.gameObject.SetActive(true);
        }

        if (название != null)
        {
            название.text = "???";
            название.gameObject.SetActive(true);
        }

        if (ценаText != null)
        {
            ценаText.text = "??? $";
            ценаText.gameObject.SetActive(true);
        }

        if (весText != null)
        {
            весText.text = "??? <color=#E65C5C>кг</color>";
            весText.gameObject.SetActive(true);
        }

        показатьНовуюРыбуПриОбновлении = false;
        показатьНовыйРекордПриОбновлении = false;

        if (текстНовыйРекорд != null)
            текстНовыйРекорд.text = string.Empty;

        if (фонЛенты != null)
            фонЛенты.SetActive(false);

        Canvas.ForceUpdateCanvases();
    }

    // Prefab хранит всю геометрию и оформление карточки.
    // Скрипт только получает ссылку на готовый бейдж и не перестраивает UI.
    private void ИсправитьРазметкуКарточки()
    {
        if (фонЛенты == null)
        {
            Transform badge = transform.Find("InfoPanel/TopRow/ЛентаНоваяРыба");
            if (badge != null) фонЛенты = badge.gameObject;
        }
    }

}