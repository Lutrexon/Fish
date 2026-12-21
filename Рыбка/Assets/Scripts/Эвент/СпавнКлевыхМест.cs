using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class СпавнКлевыхМест : MonoBehaviour
{
    [Header("Спавн")]
    public GameObject префаб;
    public Transform остров;
    public float минРасстояние = 2f;
    public float максРасстояние = 5f;

    [Header("Y позиция спавна")]
    public float высота = 0f;

    [Header("Характеристики")]
    public Характеристики хар;
    // Список всех спавненных объектов
    private List<GameObject> спавненные = new List<GameObject>();
   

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

        int количество = Random.Range(1, 6); // от 1 до 5

        for (int i = 0; i < количество; i++)
        {
            float базовыйШанс = 1f / количество;
            float удачаМодификатор = хар.Удача / 250f;
            float итоговыйШанс = Mathf.Clamp01(базовыйШанс + удачаМодификатор);

            if (Random.value <= итоговыйШанс)
            {
                float угол = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float радиус = Random.Range(минРасстояние, максРасстояние);

                Vector3 позиция = остров.position + new Vector3(
                    Mathf.Cos(угол) * радиус,
                    высота,
                    Mathf.Sin(угол) * радиус
                );

                GameObject spawned = Instantiate(префаб, позиция, Quaternion.Euler(90f, 0f, 0f));
                спавненные.Add(spawned);
            }
        }
    }

    // Метод очистки всех спавненных объектов
    public void Очистить()
    {
        foreach (GameObject obj in спавненные)
        {
            if (obj != null)
            {
                StartCoroutine(ПлавноеИсчезновение(obj));
            }
        }
        спавненные.Clear();
    }

    // Корутина для плавного исчезновения
    private IEnumerator ПлавноеИсчезновение(GameObject obj)
    {
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            float duration = 1f; // время исчезновения
            float elapsed = 0f;
            Color startColor = sr.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / duration);
                sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                yield return null;
            }
        }

        Destroy(obj);
    }
}