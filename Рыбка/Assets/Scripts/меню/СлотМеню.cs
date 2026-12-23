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


    private TextMeshProUGUI меткаОсобогоПредмета;

    private void ОбновитьМеткуОсобогоПредмета(bool показать)
    {
        if (иконка == null) return;
        if (меткаОсобогоПредмета == null)
        {
            var объект = new GameObject("МеткаОсобогоПредмета", typeof(RectTransform), typeof(Image), typeof(TextMeshProUGUI));
            объект.transform.SetParent(иконка.transform, false);
            var фон = объект.GetComponent<Image>();
            фон.color = new Color(0.55f, 0.08f, 0.24f, 0.98f);
            фон.raycastTarget = false;
            меткаОсобогоПредмета = объект.GetComponent<TextMeshProUGUI>();
            меткаОсобогоПредмета.text = "!";
            меткаОсобогоПредмета.fontSize = 22;
            меткаОсобогоПредмета.fontStyle = FontStyles.Bold;
            меткаОсобогоПредмета.alignment = TextAlignmentOptions.Center;
            меткаОсобогоПредмета.color = Color.white;
            меткаОсобогоПредмета.raycastTarget = false;
            var rt = объект.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-3f, -3f);
            rt.sizeDelta = new Vector2(30f, 30f);
        }
        меткаОсобогоПредмета.gameObject.SetActive(показать);
    }

    public void Установить(ЭлементИнвентаря эл)
    {
        if (Продавец)
        {

            число = эл.цена;
            элемент = эл;
            иконка.sprite = эл.предмет.иконка;
            иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
        ОбновитьМеткуОсобогоПредмета(эл.неПродаётся);
            ОбновитьМеткуОсобогоПредмета(эл.неПродаётся);
            иконка.color = эл.неПродаётся ? new Color(1f, 0.62f, 0.78f, 1f) : Color.white;
        }
        else
        {
            число = эл.количество;
            элемент = эл;
            иконка.sprite = эл.предмет.иконка;
            иконка.color = Color.white;
            ОбновитьМеткуОсобогоПредмета(false);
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