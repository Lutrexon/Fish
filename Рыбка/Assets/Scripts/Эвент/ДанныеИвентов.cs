using System.Collections.Generic;

[System.Serializable]
public class ДанныеИвента
{
    public string id;
    public bool активен;
    public int срабатыванийСегодня;
    public float следующийЧек;
    public float осталосьЧасов;
}

[System.Serializable]
public class СохранениеИвентов
{
    public List<ДанныеИвента> эвенты = new List<ДанныеИвента>();
}