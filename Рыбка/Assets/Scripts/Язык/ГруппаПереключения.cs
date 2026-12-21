using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ГруппаПереключения : MonoBehaviour
{
    [Header("Какая кнопка активна при старте")]
    public int стартовыйИндекс = 0;

    [Header("Объекты для активации по кнопкам")]
    public List<GameObject> объекты = new List<GameObject>();

    [Header("Рамки кнопок (Image со цветом)")]
    public List<Image> рамки = new List<Image>();

    [Header("Цвет рамки при выборе")]
    public Color цветВыбранного = Color.yellow;

    [Header("Цвет рамки по умолчанию")]
    public Color цветСтартовый = Color.white;

    // Вызовай это из OnClick() у кнопки, передавай индекс кнопки
    void Start()
    {
        // Чтобы ничего не crashнулось, если вдруг тупой индекс указали
        if (стартовыйИндекс < 0 || стартовыйИндекс >= объекты.Count)
            стартовыйИндекс = 0;

        НажалиНаКнопку(стартовыйИндекс);
    }

    public void НажалиНаКнопку(int индекс)
    {
        for (int i = 0; i < объекты.Count; i++)
        {
            bool активен = (i == индекс);

            объекты[i].SetActive(активен);

            рамки[i].color = активен ? цветВыбранного : цветСтартовый;
        }
    }
}