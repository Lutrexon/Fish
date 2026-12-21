using System.Collections.Generic;
using UnityEngine;

public class ВизуалДляПролистывания : MonoBehaviour
{
    [Header("Визуальные кнопки")]
    public GameObject кнопкаНазад;
    public GameObject кнопкаВперед;

    [HideInInspector]
    public List<Предмет> пойманныеПредметы = new List<Предмет>();

    // метод, который вызывается из ИнвентарьУлова при каждом переключении
    public void ОбновитьКнопки(int текущийИндекс)
    {
        if (пойманныеПредметы == null || пойманныеПредметы.Count == 0)
        {
            кнопкаНазад.SetActive(false);
            кнопкаВперед.SetActive(false);
            return;
        }

        int последний = пойманныеПредметы.Count - 1;

        // первая позиция → скрываем назад
        кнопкаНазад.SetActive(текущийИндекс > 0);

        // последняя позиция → скрываем вперед
        кнопкаВперед.SetActive(текущийИндекс < последний);
    }
}