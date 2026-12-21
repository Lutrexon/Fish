using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class СистемаЧар : MonoBehaviour
{
    [Header("Куда спавним")]
    public Transform контейнер;

    [Header("Префаб слота")]
    public GameObject префабСлота;

    [Header("Список активных слотов")]
    public List<СлотЧар> активныеСлоты = new List<СлотЧар>();

    [Header("Тестовая чара")]
    public Чары тестЧары;

    [Header("Цель кровотечения")]
    public ЦельКровотечения цель = ЦельКровотечения.Игрок; // 👈 тут выбираем enum

    public СохранитьЧары чары;
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.J))
        {
            ДобавитьЧары(тестЧары);
        }
    }

    public void ДобавитьЧары(Чары чар)
    {
       
        if (чар == null)
        {
            Debug.LogWarning("Чара не назначена!");
            return;
        }

        foreach (СлотЧар слот in активныеСлоты)
        {
            if (слот != null && слот.ЭтоТаЖеЧара(чар))
            {
                if (чар.состояния.HasFlag(СостояниеЧар.Обнуление))
                {
                    активныеСлоты.Remove(слот);
                    Destroy(слот.gameObject);
                    return;
                }

                if (чар.состояния.HasFlag(СостояниеЧар.ПовышениеТира))
                    слот.ПовыситьТир();

                if (чар.состояния.HasFlag(СостояниеЧар.ОбновлениеВремени))
                    слот.ОбновитьВремя(чар.длительность);

                if (чар.состояния.HasFlag(СостояниеЧар.ДобавочноеВремя))
                    слот.ОбновитьВремя(слот.текущееВремя + чар.длительность);

                return;
            }
        }



        if (цель.HasFlag(ЦельКровотечения.Враг))
        {
            RectTransform rtContainer = контейнер as RectTransform; // приводим к RectTransform
            if (rtContainer != null)
            {
                
                // поднимаем контейнер на 10 единиц вверх по Y
                Vector2 targetPos = rtContainer.anchoredPosition + new Vector2(0, 130f);

                // плавный переход (скорость можно менять)
                rtContainer.anchoredPosition = Vector2.Lerp(rtContainer.anchoredPosition, targetPos, Time.deltaTime * 10f);
            }
        }




        // СОЗДАЕМ
        GameObject слотGO = Instantiate(префабСлота, контейнер);
        СлотЧар новыйСлот = слотGO.GetComponent<СлотЧар>();

        Кровотечение эффект = слотGO.GetComponent<Кровотечение>();
        if (эффект != null)
        {
            новыйСлот.эффект = эффект;
            эффект.НазначитьЧару(чар);
            эффект.цель = цель;
        }

        новыйСлот.Инициализировать(чар);

        // 🔥 ДОБАВЛЯЕМ В СПИСОК
        активныеСлоты.Add(новыйСлот);
        if (чары != null)
        {
            чары.Сохранить(this);

        }

    }
}