using UnityEngine;
using UnityEngine.UI;

public class СлайдерСтаминыФото : MonoBehaviour
{
    [Header("Слайдер")]
    public Slider slider;
    public Image fillImage;

    [Header("Значения")]
    public float максимум = 5f;
    public float времяПерезарядки = 5f;

    [Header("Цвета")]
    public Color цветГотов = Color.green;     // когда 5
    public Color цветНеГотов = Color.red;     // когда <5

    private float скоростьВосстановления;
    private bool восстанавливается = false;

    void Start()
    {
        slider.maxValue = максимум;

        скоростьВосстановления = максимум / времяПерезарядки;

        // если значение меньше максимума — продолжаем восстановление
        if (slider.value < максимум)
            восстанавливается = true;

        ОбновитьЦвет();
    }

    void Update()
    {
        if (!восстанавливается)
            return;

        slider.value += скоростьВосстановления * Time.deltaTime;

        if (slider.value >= максимум)
        {
            slider.value = максимум;
            восстанавливается = false;
        }

        ОбновитьЦвет();
    }

    public void Потратить()
    {
        slider.value = 0f;
        восстанавливается = true;
        ОбновитьЦвет();
    }

    public bool Готово()
    {
        return slider.value >= максимум;
    }

    void ОбновитьЦвет()
    {
        if (slider.value >= максимум)
            fillImage.color = цветГотов;
        else
            fillImage.color = цветНеГотов;
    }
}