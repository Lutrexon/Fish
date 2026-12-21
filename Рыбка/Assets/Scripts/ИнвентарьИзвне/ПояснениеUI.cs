using UnityEngine;
using TMPro;
using System;

public class ПояснениеUI : MonoBehaviour
{
    public TMP_Text текстTMP;       // TMP внутри префаба
    public string слово;            // слово для проверки
    public string базовоеПояснение; // исходное пояснение из инспектора

    private void Awake()
    {
        if (текстTMP == null)
            текстTMP = GetComponentInChildren<TMP_Text>();
    }

    // Инициализация префаба
    public void Инициализировать(string слово, string пояснение)
    {
        this.слово = слово;
        this.базовоеПояснение = пояснение;

        ОбновитьТекст();
    }

    // Метод для формирования финального текста
    public void ОбновитьТекст()
    {
        string финальныйТекст = базовоеПояснение;

        // === Динамическое правило для слова "Хрупкая" ===
       
    

        // Присваиваем TMP
        if (текстTMP != null)
        {
            текстTMP.text = финальныйТекст;
            Debug.Log($"[ПояснениеUI] Обновлено: {финальныйТекст}");
        }
    }
}