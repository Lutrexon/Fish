using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class СлотМеню : MonoBehaviour
{
    public Image иконка;
    public TextMeshProUGUI текстКоличество; // текст количества
    public float число;
    public ЭлементИнвентаря элемент;
    public bool Продавец;


    public void Установить(ЭлементИнвентаря эл)
    {
        if (Продавец)
        {

            число = эл.цена;
            элемент = эл;
            иконка.sprite = эл.предмет.иконка;
            иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
            иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
        }
        else
        {
            число = эл.количество;
            элемент = эл;
            иконка.sprite = эл.предмет.иконка;
        }
        if (эл.количество > 0)
        {
            if (Продавец)
            {
                текстКоличество.text = эл.цена.ToString()  +"$";
                текстКоличество.gameObject.SetActive(true);

                return;
            }
          

        }
        else
        {
            текстКоличество.gameObject.SetActive(false);
        }

        // ⚡ отображаем количество только если > 1
        if (эл.количество > 1)
        {
           
            текстКоличество.text = эл.количество.ToString();
            текстКоличество.gameObject.SetActive(true);
        }
        else
        {
            текстКоличество.gameObject.SetActive(false);
        }
    }
    public void Обновить(ЭлементИнвентаря эл)
    {
        число = эл.количество;
        иконка.sprite = эл.предмет.иконка;
        иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
        // обновляем текст количества
        if (эл.количество > 1)
        {
            текстКоличество.text = эл.количество.ToString();
            текстКоличество.gameObject.SetActive(true);
        }
        else
        {
            текстКоличество.gameObject.SetActive(false);
        }
    }
}