using System.Collections.Generic;
using UnityEngine;

public class КонтрольМатериалов : MonoBehaviour
{
    private Renderer rend;
    private Material[] материалы;
    private Color[] исходныеЦвета;

    [Header("Яркость / Множитель свечения")]
    public float brightnessMultiplier = 1.5f; // во сколько раз ярче сделать

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (rend == null)
        {
            Debug.LogWarning("Нет Renderer на объекте!");
            return;
        }

        // Сохраняем материалы и исходные цвета
        материалы = rend.materials; // создаёт копии материалов, так что можно безопасно менять
        исходныеЦвета = new Color[материалы.Length];
        for (int i = 0; i < материалы.Length; i++)
        {
            исходныеЦвета[i] = материалы[i].color;
        }
    }

    void Start()
    {
        СделатьЯрче();
    }

    void СделатьЯрче()
    {
        for (int i = 0; i < материалы.Length; i++)
        {
            Color c = исходныеЦвета[i];
            // просто увеличиваем яркость
            c.r = Mathf.Clamp01(c.r * brightnessMultiplier);
            c.g = Mathf.Clamp01(c.g * brightnessMultiplier);
            c.b = Mathf.Clamp01(c.b * brightnessMultiplier);
            материалы[i].color = c;
        }
    }

    void OnApplicationQuit()
    {
        // возвращаем исходные цвета
        for (int i = 0; i < материалы.Length; i++)
        {
            материалы[i].color = исходныеЦвета[i];
        }
    }

    // Для теста можно вызвать вручную
    public void ВернутьИсходныеЦвета()
    {
        for (int i = 0; i < материалы.Length; i++)
        {
            материалы[i].color = исходныеЦвета[i];
        }
    }
}