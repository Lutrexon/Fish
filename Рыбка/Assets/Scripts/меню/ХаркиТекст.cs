using UnityEngine;
using UnityEngine.UI;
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

    [Header("Настоящие UI Slider")]
    public Slider привлекательностьПрогресс;
    public Slider удачаПрогресс;
    public Slider бедствиеПрогресс;
    public Slider мастерствоПрогресс;
    public Slider свежестьПрогресс;

    private void Update()
    {
        if (харки == null) return;

        Проценты(привлекательность, харки.Привлекательность, привлекательностьПрогресс, 250f);
        Проценты(удача, харки.Удача, удачаПрогресс, 250f);
        Проценты(бедствие, харки.Бедствие, бедствиеПрогресс, 100f);
        Проценты(мастерство, харки.Мастерство, мастерствоПрогресс, 1000f);
        Проценты(свежесть, харки.Свежесть, свежестьПрогресс, 300f);

        if (мультиКрюк != null)
            мультиКрюк.text = "Ур. " + харки.МультиКрюк.ToString("0.#");
    }

    private void Проценты(TMP_Text текст, float значение, Slider прогресс, float максимум)
    {
        if (текст != null)
            текст.text = Mathf.RoundToInt(значение) + "%";

        if (прогресс != null)
        {
            float нормализованноеЗначение = максимум > 0f
                ? Mathf.Clamp01(значение / максимум)
                : 0f;
            прогресс.value = нормализованноеЗначение;
        }
    }
}
