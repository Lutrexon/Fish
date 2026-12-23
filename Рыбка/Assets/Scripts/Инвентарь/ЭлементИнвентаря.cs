[System.Serializable]
public class ЭлементИнвентаря
{
    public Предмет предмет;
    public int количество;
    public float вес;
    public float цена;
    public float прочность;
    public float ВремяГниения;
    public bool Свежий;
    public float ПрименённаяСвежесть;
    public float МинРазмер;
    public float МаксРазмер;
    public float Урон;
    public bool неПродаётся;

    public ЭлементИнвентаря(Предмет предмет, int количество,
        float вес = 0f, float цена = 0f,
        float прочность = 0f,
        float гниение = 0f, bool cвежий = false, float применённаяСвежесть = 0f,
        float минРаз = 0f, float максРаз = 0f, float урон = 0f)
    {
        this.предмет = предмет;
        this.количество = количество;
        this.вес = вес;
        this.цена = цена;
        this.прочность = прочность;
        this.ВремяГниения = гниение;
        this.Свежий = cвежий;
        this.ПрименённаяСвежесть = применённаяСвежесть;
        this.МинРазмер = минРаз;
        this.МаксРазмер = максРаз;
        this.Урон = урон;
     }


}