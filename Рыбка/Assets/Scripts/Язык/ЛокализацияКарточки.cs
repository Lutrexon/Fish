using UnityEngine;
using TMPro;

public class ЛокализацияКарточки : MonoBehaviour
{
    private TextMeshProUGUI text;
    private Предмет предмет;
    private int количество;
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

    public void Установить(Предмет item)
    {
        предмет = item;
      
        ОбновитьТекст();
    }

    private void ОбновитьТекст()
    {
        if (text == null || предмет == null) return;

        предмет.ОбновитьЛокализацию(); // обнови текущееНазвание внутри предмета
        text.text = $"{предмет.текущееНазвание}";
    }
}