using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;



public enum Редкость
{
    Обычный,
    Редкий,
    Эпический,
    Легендарный
}

public enum Редкостьen
{
    Common,
    Rare,
    Epic,
    Legendary,
}


public enum Тип
{
    Предмет,
    Рыба,
    Артефакт,
    Здоровье
}

public enum Характеристика
{
    Удача,
    Бедствие,
    Привлекательность,
    Мастерство,
    МультиКрюк,
    МножительЗолота,
    Свежесть,

}


public enum Вес
{
    Гр,
    Кг,
    Цн,
    Тн




}

public enum Вид
{
    Рыба,
    Мусор,
    Украшение,
    Предмет,
    Артефакт,
    Здоровье,
    Оружие

}

    public enum ВидEn
{
    Fish,
    Trash,
    Accessory,
    Item,
    Artifact,
    Health,
    Weapon

}
[System.Serializable]
public class АтрибутПредмета
{
    [Header("Тип характеристики")]
    public Характеристика характеристика;

    [Header("Значения")]
    public float ЧисловаяХарактеристика;

    [Space]
    public bool Лежебока;
    public bool Хрупкий;
    public bool Завсегдашний;

    [Tooltip("True — добавляет при объединении; False — вычитает")]
    public bool Добавление;
}






[CreateAssetMenu(menuName = "Инвентарь/Предмет")]
public class Предмет : ScriptableObject
{
 

    [Header("Основные хар-ки")]
    public string id;


    public string названиеРУ;
    public string названиеEN;


   
    [TextArea] public string описаниеРУ;
    [TextArea] public string описаниеEN;

    [HideInInspector] public string текущееНазвание;
    [HideInInspector] public string текущееОписание;

    public Sprite иконка;

    [Range(1, 999)]
    public int максСтек = 99;

    public float мастерство;
    public float прочность;

    public float Урон;

    public bool Рыба;
 
    public Вид вид;
    public ВидEn видEn;

    [Header("Параметры рыбы (если применимо)")]

    public Вес Вес;
    public float МинВес;
    public float МаксВес;

    public float МинСтоимость;
    public float МаксСтоимость;

    [Header("Наживка")]
    public float ценность;
    public bool краб;
    public bool исключение;

    [Header("Тип и редкость")]
    public Редкость редкость;
    public Редкостьen редкостьen;
    public Тип тип;

    public bool Рыбалка;



    [Header("Ручной модификатор")]
    public GameObject Общийпредмет;
    public GameObject ОбщийпредметДляРыбалки;

    public string ПредметРуки;

    public bool Ручной;

    [Header("Гниль модификатор")]
    public bool Гниль;
    public float ВремяДоГнили;



    [Header("Атрибуты")]
    public АтрибутПредмета[] атрибутПредмета;

    private void OnEnable()
    {
        ОбновитьЛокализацию();
        ЯзыкСистемы.ЯзыкСменён += ОбновитьЛокализацию;
    }

    private void OnDisable()
    {
        ЯзыкСистемы.ЯзыкСменён -= ОбновитьЛокализацию;
    }

    public void ОбновитьЛокализацию()
    {
        if (ЯзыкСистемы.инстанс == null) return;

        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            текущееНазвание = названиеРУ;
            текущееОписание = описаниеРУ;
        }
        else
        {
            текущееНазвание = названиеEN;
            текущееОписание = описаниеEN;
        }
    }

}

