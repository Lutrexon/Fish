using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ГруппаТайпер : MonoBehaviour, IPointerClickHandler
{
    [Header("Список объектов для управления")]
    public List<GameObject> объекты = new List<GameObject>();

    [Header("Индекс этого объекта в списке")]
    public int индексЭтойКнопки = 0;

    [Header("Цвет рамки при выборе")]
    public Color цветВыбранного = Color.yellow;

    [Header("Цвет рамки по умолчанию")]
    public Color цветСтартовый = Color.white;

    [Header("Ссылка на Image рамки объекта (в каждом объекте должен быть)")]
    public List<Image> рамкиОбъектов = new List<Image>();

    [Header("ИндексАктивной")]
    public int индекс = 0;


    private void Start()
    {
        // Только объект с индексом 0 активен при старте
        for (int i = индекс; i < объекты.Count; i++)
        {
            объекты[i].SetActive(i == 0);

            if (i < рамкиОбъектов.Count && рамкиОбъектов[i] != null)
                рамкиОбъектов[i].color = (i == 0) ? цветВыбранного : цветСтартовый;
        }
    }


    // Этот метод вызывается при клике по кнопке
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            ОбновитьОбъекты();
        }
    }

    private void ОбновитьОбъекты()
    {
        for (int i = 0; i < объекты.Count; i++)
        {
            // Активируем только выбранный объект
            объекты[i].SetActive(i == индексЭтойКнопки);

            // Меняем цвет рамки
            if (i < рамкиОбъектов.Count && рамкиОбъектов[i] != null)
            {
                рамкиОбъектов[i].color = (i == индексЭтойКнопки) ? цветВыбранного : цветСтартовый;
            }
        }
    }
}