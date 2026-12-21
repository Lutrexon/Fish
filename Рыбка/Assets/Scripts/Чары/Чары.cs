using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class ТирЧары
{
    public int номерТира;
    public Sprite иконка;
  
}

[System.Flags]
public enum СостояниеЧар
{
    Нет = 0,
    ОбновлениеВремени = 1 << 0,
    ПовышениеТира = 1 << 1,
    ДобавочноеВремя = 1 << 2,
    Баф = 1 << 3,
    Дебаф = 1 << 4,
    Обнуление = 1 << 5

}


[CreateAssetMenu(fileName = "НовыеЧары", menuName = "Игра/Чары")]
public class Чары : ScriptableObject
{
    [Header("Визуал")]
    public Sprite иконка; // 1 тир (дефолт)
    

    [Header("Тиры")]
    public List<ТирЧары> тиры = new List<ТирЧары>();

    [Header("Название")]
    public string названиеRU;
    public string названиеEN;

    [Header("Описание")]
    [TextArea] public string описаниеRU;
    [TextArea] public string описаниеEN;

    [Header("Механика")]
    public float длительность;

    [Header("Состояния чар")]
    public СостояниеЧар состояния;
}