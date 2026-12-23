using UnityEngine;
using TMPro;

public class ЛокализацияКарточки : MonoBehaviour
{
    private TextMeshProUGUI text;
    private Предмет предмет;
    private int количество;
    private bool особыйНеПродаётся;
    public Ачивка ачивка;
    void Awake()
    {
        text = GetComponentInChildren<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        ЯзыкСистемы.ЯзыкСменён += ОбновитьТекст;
    }

    private void OnDisable()
    {
        ЯзыкСистемы.ЯзыкСменён -= ОбновитьТекст;
    }

    public void Установить(Предмет item, bool неПродаётся = false)
    {
        предмет = item;
        особыйНеПродаётся = неПродаётся;
        ОбновитьТекст();
    }

    private void ОбновитьТекст()
    {
        if (text == null || предмет == null) return;

        предмет.ОбновитьЛокализацию(); // обнови текущееНазвание внутри предмета
        text.text = особыйНеПродаётся
            ? $"{предмет.текущееНазвание}  ✦ НОВЫЙ ПРЕДМЕТ — НЕ ПРОДАЁТСЯ"
            : $"{предмет.текущееНазвание}";
    }
}