using System.Collections.Generic;
using UnityEngine;

public class ЗаполненностьКраболовки : MonoBehaviour
{
    [Header("Визуал")]
    public SpriteRenderer spriteRenderer;

    [Header("Спрайты заполненности (0-5)")]
    public Sprite[] спрайтыЗаполненности; // размер = 6 (0,1,2,3,4,5)

    private int текущееЗаполнение = 0;

    // 🔄 обновить по количеству предметов
    public void Обновить(List<Наживка> наживки, int maxСлоты)
    {
        if (spriteRenderer == null || спрайтыЗаполненности == null || спрайтыЗаполненности.Length == 0)
            return;

        // Считаем только живые наживки
        int активныеНаживки = 0;
        foreach (var н in наживки)
        {
            if (н != null && н.наживка) // только настоящие наживки
                активныеНаживки++;
        }

        // Ограничиваем по max слотам
        активныеНаживки = Mathf.Clamp(активныеНаживки, 0, maxСлоты);

        текущееЗаполнение = активныеНаживки;

        // Ставим спрайт по количеству живых наживок
        if (спрайтыЗаполненности.Length > текущееЗаполнение)
            spriteRenderer.sprite = спрайтыЗаполненности[текущееЗаполнение];
    }

    // 🧹 сбросить в ноль
    public void Сброс()
    {
        текущееЗаполнение = 0;

        if (spriteRenderer != null && спрайтыЗаполненности.Length > 0)
            spriteRenderer.sprite = спрайтыЗаполненности[0];
    }
}