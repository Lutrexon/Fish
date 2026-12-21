using UnityEngine;
[System.Serializable]
public class СостояниеАчивки
{
    public Ачивка данные;
    public int текущийПрогресс;
    public bool получена;
}
[CreateAssetMenu(fileName = "НоваяАчивка", menuName = "Игра/Ачивка")]
public class Ачивка : ScriptableObject
{
    [Header("Русский")]
    public Локализация ru;

    [Header("English")]
    public Локализация en;

   
    public Sprite иконка;
    public Sprite иконкаНеАктивная;
    [Header("Прогресс")]
    public int счётчик;
    public bool первоеПолучение;
    public РедкостьА редкость;
}

[System.Serializable]
public class Локализация
{
    public string название;

    [TextArea(3, 5)]
    public string описание;

  
}

public enum РедкостьА
{
    Обычная,
    Редкая,
    Эпическая,
    Легендарная
}

