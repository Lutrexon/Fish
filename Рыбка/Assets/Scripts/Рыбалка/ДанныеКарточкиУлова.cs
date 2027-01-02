using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Компонент данных карточки пойманного предмета. Все UI-ссылки настраиваются в Inspector.</summary>
[DisallowMultipleComponent]
public sealed class ДанныеКарточкиУлова : MonoBehaviour
{
    [Header("Основные элементы карточки")]
    public Image иконка;
    public TMP_Text название;
    public TMP_Text описание;

    [Header("Характеристики предмета")]
    public TMP_Text редкость;
    public TMP_Text вид;
    public TMP_Text стоимость;
    public TMP_Text вес;
    public GameObject весОбъект;

    [Header("Цветовое оформление текста")]
    public ХранениеТекстаЦвет цвет;
    public ХранениеТекстаЦвет цветОписания;
    public ХранениеТекстаЦвет цветВеса;

    public float Обновить(Предмет item, int index, List<float> weights, List<float> prices)
    {
        if (item == null) return 0f;
        if (иконка != null) иконка.sprite = item.иконка;
        ОбновитьЯзык(item);

        float itemWeight = weights != null && index >= 0 && index < weights.Count ? weights[index] : 0f;
        float itemPrice = prices != null && index >= 0 && index < prices.Count ? prices[index] : 0f;
        bool fish = item.вид == Вид.Рыба || item.Рыба;

        if (вес != null)
            вес.text = fish
                ? string.Format("{0:F2} {1}", itemWeight,
                    ВесЛокализация.GetLocalized(item.Вес,
                        ЯзыкСистемы.инстанс != null ? ЯзыкСистемы.инстанс.текущийЯзык : ЯзыкСистемы.Язык.Русский))
                : " ";

        if (весОбъект != null) весОбъект.SetActive(fish);
        if (стоимость != null) стоимость.text = string.Format("{0:F2} $", itemPrice);

        цвет?.ПрименитьЦвета();
        цветОписания?.ПрименитьЦвета();
        цветВеса?.ПрименитьЦветЕслиЕстьСлово();
        return itemPrice;
    }

    public void ОбновитьЯзык(Предмет item)
    {
        if (item == null || ЯзыкСистемы.инстанс == null) return;

        if (ЯзыкСистемы.инстанс.текущийЯзык == ЯзыкСистемы.Язык.Русский)
        {
            if (название != null) название.text = item.названиеРУ;
            if (описание != null) описание.text = item.описаниеРУ;
            if (редкость != null) редкость.text = item.редкость.ToString();
            if (вид != null) вид.text = item.вид.ToString();
        }
        else
        {
            if (название != null) название.text = item.названиеEN;
            if (описание != null) описание.text = item.описаниеEN;
            if (редкость != null) редкость.text = item.редкостьen.ToString();
            if (вид != null) вид.text = item.видEn.ToString();
        }
    }

    private static class ВесЛокализация
    {
        public static string GetLocalized(Вес вес, ЯзыкСистемы.Язык язык)
        {
            switch (язык)
            {
                case ЯзыкСистемы.Язык.Русский:
                    switch (вес)
                    {
                        case Вес.Гр: return "Гр";
                        case Вес.Кг: return "Кг";
                        case Вес.Цн: return "Цн";
                        case Вес.Тн: return "т";
                    }
                    break;
                case ЯзыкСистемы.Язык.English:
                    switch (вес)
                    {
                        case Вес.Гр: return "g";
                        case Вес.Кг: return "kg";
                        case Вес.Цн: return "cwt";
                        case Вес.Тн: return "t";
                    }
                    break;
            }
            return вес.ToString();
        }
    }

}


