using UnityEngine;
using TMPro;

public class ХаркиТекст : MonoBehaviour
{
    [Header("Ссылка на хар-ки")]
    public Характеристики харки;

    [Header("TextMeshPro поля")]
    public TMP_Text привлекательность;
    public TMP_Text удача;
    public TMP_Text бедствие;
    public TMP_Text мастерство;
    public TMP_Text свежесть;
    public TMP_Text мультиКрюк;

    void Update()
    {
        if (!харки) return;

        Проценты(привлекательность, харки.Привлекательность);
        Проценты(удача, харки.Удача);
        Проценты(бедствие, харки.Бедствие);
        Проценты(мастерство, харки.Мастерство);
        Проценты(свежесть, харки.Свежесть);

        мультиКрюк.text = харки.МультиКрюк.ToString("0.#");
    }

    void Проценты(TMP_Text текст, float значение)
    {
        текст.text = Mathf.RoundToInt(значение) + "%";
    }
}