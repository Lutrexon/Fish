using System.Collections.Generic;
using UnityEngine;

public class СколькоСтоитШмот : MonoBehaviour
{
    [Header("Список игровых объектов")]
    public List<GameObject> шмотки;

    [Header("Вероятность активации (0-1)")]
    [Range(0f, 1f)]
    public float шансАктивности = 0.5f;

    [Header("Активированные шмотки")]
    public List<GameObject> активныеШмотки = new List<GameObject>();

    // Индексы шляп
    private readonly int[] шляпы = { 1, 3, 4 };

    void Start()
    {
        // Если одежда уже сохранена
        if (активныеШмотки != null && активныеШмотки.Count > 0)
        {
            АктивироватьСохранённыеШмотки();
            return;
        }

        // иначе генерируем рандом
        активныеШмотки.Clear();

        if (шмотки[1] != null)
        {
            bool активен = Random.value < шансАктивности;
            шмотки[1].SetActive(активен);

            if (активен)
                активныеШмотки.Add(шмотки[1]);
        }

        int выбор = Random.Range(0, шляпы.Length + 1);

        for (int i = 0; i < шляпы.Length; i++)
        {
            int индекс = шляпы[i];

            if (шмотки[индекс] != null)
            {
                bool активен = выбор == i + 1;
                шмотки[индекс].SetActive(активен);

                if (активен)
                    активныеШмотки.Add(шмотки[индекс]);
            }
        }

        for (int i = 4; i < шмотки.Count; i++)
        {
            if (i == 5) continue;

            if (шмотки[i] != null)
            {
                bool активен = Random.value < шансАктивности;
                шмотки[i].SetActive(активен);

                if (активен)
                    активныеШмотки.Add(шмотки[i]);
            }
        }
    }
    void АктивироватьСохранённыеШмотки()
    {
        // сначала выключаем всё
        foreach (var obj in шмотки)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        // включаем сохранённые
        foreach (var obj in активныеШмотки)
        {
            if (obj != null)
                obj.SetActive(true);
        }
    }
}