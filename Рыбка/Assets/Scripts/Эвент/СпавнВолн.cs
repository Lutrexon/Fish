using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class СпавнВолн : MonoBehaviour
{
    [Header("Спавн")]
    public GameObject префаб;
    public Transform остров;
    public BoxCollider радиусРбОстрова;
    public float минРасстояние = 2f;
    public float максРасстояние = 5f;

    [Header("Высота")]
    public float высотаН = 0f;  // стартовая высота
    public float высота = 1f;   // конечная высота

    [Header("Характеристики")]
    public Характеристики хар;

    private List<GameObject> спавненные = new List<GameObject>();

    [Header("Движение")]
    [Range(0.1f, 6f)]
    public float минСкорость = 1f;
    [Range(0.1f, 6f)]
    public float максСкорость = 3f;

  

    public void Спавнить()
    {
        if (префаб == null || остров == null)
        {
            Debug.LogWarning("Префаб или остров не назначены!");
            return;
        }

        if (хар == null)
        {
            Debug.LogWarning("Характеристики не назначены!");
            return;
        }

        int количество = Random.Range(1, 3); // от 1 до 2

        for (int i = 0; i < количество; i++)
        {
            float базовыйШанс = 1f / количество;
            float удачаМодификатор = хар.Удача / 250f;
            float итоговыйШанс = Mathf.Clamp01(базовыйШанс + удачаМодификатор);

            if (Random.value <= итоговыйШанс)
            {
                // Случайное направление от острова в горизонтальной плоскости
                Vector2 случайноеНаправление = Random.insideUnitCircle.normalized;
                float расстояние = Random.Range(минРасстояние, максРасстояние);

                Vector3 стартПозиция = остров.position + new Vector3(
                    случайноеНаправление.x * расстояние,
                    высотаН,
                    случайноеНаправление.y * расстояние
                );

                GameObject spawned = Instantiate(префаб, стартПозиция, Quaternion.identity);

                Волна волнаСкрипт = spawned.GetComponent<Волна>();
                if (волнаСкрипт != null)
                {
                    волнаСкрипт.остров = остров;
                    волнаСкрипт.скорость = Random.Range(минСкорость, максСкорость);
                    волнаСкрипт.высота = высота;
                }




                спавненные.Add(spawned);
            }
        }
    }

    
}