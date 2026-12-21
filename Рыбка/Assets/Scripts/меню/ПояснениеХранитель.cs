using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;

[System.Serializable]
public class Пояснение
{
    public string слово;
    [TextArea] public string пояснение;
}

public class ПояснениеХранитель : MonoBehaviour
{
    [Header("Список слов с пояснениями")]
    public List<Пояснение> словаСПояснениями = new List<Пояснение>();

    [Header("Ссылка на TMP Text")]
    public TMP_Text текстПоле; // текст, который выводится на экране
    public СменитьУправление сменаУправления; 
    private void Update()
    {
        if (текстПоле != null)
        {
            ПроверитьТекст(текстПоле.text);
        }
    }
  
    public void ПроверитьТекст(string текст)
    {
        foreach (var запись in словаСПояснениями)
        {
            if (string.IsNullOrEmpty(запись.слово)) continue;

            string pattern = $@"\b{Regex.Escape(запись.слово)}\b";
            if (Regex.IsMatch(текст, pattern))
            {
                string финальноеПояснение = запись.пояснение;

                // 👇 Исключение для "Хрупкая"
                if (запись.слово == "Хрупкая")
                {
                    bool пояснениеПустое = string.IsNullOrWhiteSpace(запись.пояснение);

                    if (сменаУправления != null && сменаУправления.скрипт != null)
                    {
                        string ключ = сменаУправления.скрипт.BreakKey.ToString();

                        
                        финальноеПояснение = $"«Хрупкая»\nСломайте карту \"{ключ}\", чтобы активировать её!";
                    }
                    else if (пояснениеПустое)
                    {
                        финальноеПояснение = "Ошибка: нет ссылки на СменитьУправление!";
                    }
                }

                // Показываем в твой UI (сделай свой метод или поле)
                Debug.Log(финальноеПояснение);
            }
        }
    }
}