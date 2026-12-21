using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ВолныМеню : MonoBehaviour
{
    [Header("Список волн")]
    public List<Transform> waves;

    [Header("Настройки движения")]
    public float radius = 0.5f;   // радиус окружности
    public float speed = 1f;      // скорость вращения

    Vector3[] startPositions;

    void Start()
    {
        startPositions = new Vector3[waves.Count];

        for (int i = 0; i < waves.Count; i++)
        {
            startPositions[i] = waves[i].position;
        }
    }

    void Update()
    {
        float t = Time.time * speed;

        for (int i = 0; i < waves.Count; i++)
        {
            // разнесём фазы, чтобы не крутились все в одной точке
            float angle = t + i * 0.8f;

            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;

            waves[i].position = startPositions[i] + new Vector3(x, y, 0f);
        }
    }
}
