using UnityEngine;

public class СостояниеВыдры : MonoBehaviour
{
    public МировоеВремя мировоеВремя;
    public Animator animatorВыдры;
    public Animator animatorЗанавеса;
    public Animator animatorОбеда;

    public GameObject магазин;
    public ЛучМагазина луч;

    public enum Состояние { Ожидание, Утро, Вечер, Обед }
    public Состояние текущееСостояние = Состояние.Ожидание;

    public bool вОбеде;

    public GameObject лампочки;
    public GameObject фонарь;

    void Start()
    {
       
        лампочки.SetActive(false);
        фонарь.SetActive(false);
    }

    void Update()
    {
        int минуты = Mathf.FloorToInt(мировоеВремя.текущееВремяВМинутах);

        // --- Логика лампочек и фонаря ---
        if (минуты == 1140) { лампочки.SetActive(true); фонарь.SetActive(true); }
        if (минуты == 300) { лампочки.SetActive(false); фонарь.SetActive(false); }
        if (минуты == 1320) { лампочки.SetActive(false); }
        if (минуты == 120) { лампочки.SetActive(true); }
        if (минуты == 60) { фонарь.SetActive(true); }

        // --- Утро ---
        if (минуты == 120 && текущееСостояние != Состояние.Утро)
        {
            магазин.SetActive(true);
            луч.ЗакрытьСостояние = false;
            animatorВыдры.Play("Idle");
            animatorЗанавеса.Play("Open");
            текущееСостояние = Состояние.Утро;
        }

        // --- Вечер ---
        if (минуты == 1320 && текущееСостояние != Состояние.Вечер)
        {
            animatorВыдры.Play("Sleep");
            текущееСостояние = Состояние.Вечер;
        }

        if (текущееСостояние == Состояние.Вечер)
        {
            var info = animatorВыдры.GetCurrentAnimatorStateInfo(0);
            if (info.IsName("Sleep") && info.normalizedTime >= 1f)
            {
                магазин.SetActive(false);
                луч.ЗакрытьСостояние = true;
                animatorЗанавеса.Play("Close");
                текущееСостояние = Состояние.Ожидание;
            }
        }

        // --- Обед ---
        bool окноОбеда =
            (минуты >= 240 && минуты < 360) ||
            (минуты >= 660 && минуты < 780) ||
            (минуты >= 1080 && минуты < 1200);

        if (окноОбеда && !вОбеде)
        {
            animatorОбеда.Play("Опустить");
            вОбеде = true;
            луч.ЗакрытьСостояние = true;
            animatorВыдры.Play("Hungry");
            текущееСостояние = Состояние.Обед;
        }

        if (вОбеде)
        {
            var info = animatorВыдры.GetCurrentAnimatorStateInfo(0);
            if (info.IsName("Hungry") && info.normalizedTime >= 1f)
                animatorВыдры.Play("Eat");

            if (!окноОбеда && info.IsName("Eat") && info.normalizedTime >= 1f)
            {
                animatorОбеда.Play("Поднять");
                animatorВыдры.Play("Idle");
                луч.ЗакрытьСостояние = false;
                вОбеде = false;
                текущееСостояние = Состояние.Ожидание;
            }
        }

        // === НОВОЕ: Дневное время — магазин включен, если выдра не обедает ===
        if (!вОбеде)
        {
            if (минуты >= 120 && минуты < 1320) // 02:00–22:00
            {
                магазин.SetActive(true);
                луч.ЗакрытьСостояние = false;
                animatorЗанавеса.Play("Open");
                текущееСостояние = Состояние.Утро;
            }
            else // ночь — магазин закрыт
            {
                магазин.SetActive(false);
                луч.ЗакрытьСостояние = true;
                animatorЗанавеса.Play("Close");
                текущееСостояние = Состояние.Вечер;
            }
        }
    }
    public Состояние GetТекущееСостояние()
    {
        return текущееСостояние;
    }

    public void SetТекущееСостояние(Состояние новоеСостояние)
    {
        текущееСостояние = новоеСостояние;
    }

    // Синхронизация с временем, если выдра не в обеде
    public void СинхронизироватьСВременем()
    {
        int минуты = Mathf.FloorToInt(мировоеВремя.текущееВремяВМинутах);

        if (минуты >= 120 && минуты < 1320)
            текущееСостояние = Состояние.Утро;
        else if (минуты >= 1320 || минуты < 120)
            текущееСостояние = Состояние.Вечер;
        else
            текущееСостояние = Состояние.Ожидание;
    }

}