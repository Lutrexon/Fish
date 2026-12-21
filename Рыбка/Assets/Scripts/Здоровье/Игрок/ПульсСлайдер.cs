using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class ПульсСлайдер : MonoBehaviour
{
    public Slider slider1;                 // основной
    public Slider slider2;                 // инерционный
    public TextMeshProUGUI Пульс;
    public СистемаСледованияПоЗдоровью здоровье;

    public float скорость = 5f;            // скорость догонки
    public float задержка = 0.3f;          // задержка для инерционного

    void Update()
    {
        if (здоровье == null) return;

        float хп = здоровье.ОбщееЗдоровье;

        // отображение текста всегда актуальное
        Пульс.text = хп.ToString("0.##");

        // основной слайдер реагирует сразу
        slider1.value = хп;

        // инерционный слайдер
        float target = slider2.value;
        if (хп < slider2.value) target = Mathf.Lerp(slider2.value, хп, Time.deltaTime * скорость);
        else if (хп > slider2.value) target = Mathf.Lerp(slider2.value, хп, Time.deltaTime * скорость);

        slider2.value = target;
    }
  
}