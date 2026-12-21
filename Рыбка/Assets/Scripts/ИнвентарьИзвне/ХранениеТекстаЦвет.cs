using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public class СловоЦвет
{
    public string слово;
    public Color цвет;
}

public class ХранениеТекстаЦвет : MonoBehaviour
{
    public TMP_Text текст;
    public List<СловоЦвет> слова = new List<СловоЦвет>();

    


    public void ПрименитьЦвета()
    {
        string исходный = текст.text;

        foreach (var элемент in слова)
        {
            if (string.IsNullOrWhiteSpace(элемент.слово)) continue;

            // TMP использует формат <color=#XXXXXX>
            string hex = ColorUtility.ToHtmlStringRGBA(элемент.цвет);

            // Оборачиваем слово тегом
            string замена = $"<color=#{hex}>{элемент.слово}</color>";

            // Заменяем ВСЕ вхождения слова
            исходный = исходный.Replace(элемент.слово, замена);
        }

        текст.text = исходный;
    }

    public void ПрименитьЦветЕслиЕстьСлово()
    {
        if (текст == null) return;

        string текущийТекст = текст.text;

        foreach (var элемент in слова)
        {
            if (string.IsNullOrWhiteSpace(элемент.слово))
                continue;

            if (текущийТекст.Contains(элемент.слово))
            {
                string hex = ColorUtility.ToHtmlStringRGBA(элемент.цвет);
                текст.text = $"<color=#{hex}>{текущийТекст}</color>";
                return; // нашли слово — красим весь текст и выходим
            }
        }
    }
}
