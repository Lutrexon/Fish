using System.Collections.Generic;

[System.Serializable]
public class СохранениеИнвентаря
{
    public List<СохраненныйЭлемент> элементы = new List<СохраненныйЭлемент>();
}

[System.Serializable]
public class СохраненныйЭлемент
{
    public string название;
    public string idПредмета;
    public int количество;

    public float цена;
    public float вес;
    public float прочность;
    public float времяГниения;
    public bool свежий;
    public float применённаяСвежесть;
    public float минРазмер;
    public float максРазмер;
    public float урон;
    public bool неПродаётся;
}
[System.Serializable]
public class СохранениеВсехИнвентарей
{
    public List<СохранениеИнвентаряСID> всеИнвентари = new List<СохранениеИнвентаряСID>();
}

[System.Serializable]
public class СохранениеИнвентаряСID
{
    public string IDОрганизатора; // Можно через имя объекта или свой ID
    public СохранениеИнвентаря сохранение = new СохранениеИнвентаря();
}