using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Обновление значений и локализации карточки пойманного предмета.</summary>
public sealed class ДанныеКарточкиУлова
{
    private readonly Image иконка;
    private readonly TMP_Text название, описание, редкость, вид, стоимость, вес;
    private readonly GameObject весОбъект;
    private readonly ХранениеТекстаЦвет цвет, цветОписания, цветВеса;

    public ДанныеКарточкиУлова(Image icon, TMP_Text title, TMP_Text description, TMP_Text rarity, TMP_Text type, TMP_Text price, TMP_Text weight, GameObject weightObject, ХранениеТекстаЦвет titleColor, ХранениеТекстаЦвет descriptionColor, ХранениеТекстаЦвет weightColor)
    {
        иконка=icon; название=title; описание=description; редкость=rarity; вид=type;
        стоимость=price; вес=weight; весОбъект=weightObject;
        цвет=titleColor; цветОписания=descriptionColor; цветВеса=weightColor;
    }

    public float Обновить(Предмет item, int index, List<float> weights, List<float> prices)
    {
        if (item == null) return 0f;
        if (иконка != null) иконка.sprite=item.иконка;
        ОбновитьЯзык(item);
        float itemWeight = weights != null && index >= 0 && index < weights.Count ? weights[index] : 0f;
        float itemPrice = prices != null && index >= 0 && index < prices.Count ? prices[index] : 0f;
        bool fish = item.вид == Вид.Рыба || item.Рыба;
        if (вес != null)
            вес.text = fish ? string.Format("{0:F2} {1}", itemWeight, ИнвентарьУлова.ВесЛокализация.GetLocalized(item.Вес, ЯзыкСистемы.инстанс != null ? ЯзыкСистемы.инстанс.текущийЯзык : ЯзыкСистемы.Язык.Русский)) : " ";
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
            if (название != null) название.text=item.названиеРУ;
            if (описание != null) описание.text=item.описаниеРУ;
            if (редкость != null) редкость.text=item.редкость.ToString();
            if (вид != null) вид.text=item.вид.ToString();
        }
        else
        {
            if (название != null) название.text=item.названиеEN;
            if (описание != null) описание.text=item.описаниеEN;
            if (редкость != null) редкость.text=item.редкостьen.ToString();
            if (вид != null) вид.text=item.видEn.ToString();
        }
    }
}