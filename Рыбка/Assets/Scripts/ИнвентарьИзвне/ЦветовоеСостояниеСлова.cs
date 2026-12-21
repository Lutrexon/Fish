using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


[System.Serializable]
public class СловоЦветСостояние
{
    public string слово;
    public Color цвет;
}
public class ЦветовоеСостояниеСлова : MonoBehaviour
{
    public TMP_Text текст;
    public List<СловоЦветСостояние> слова = new List<СловоЦветСостояние>();
  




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
