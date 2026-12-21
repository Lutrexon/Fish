using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ОстровОбъектизация : MonoBehaviour
{
    [Header("Настройки цвета")]
    public GameObject префабПятна;   // простой плейн или кубик
    public Material[] материалы;      // массив материалов разных цветов
    public int количествоПятен = 50; // сколько пятен раскидать
    public float радиусРазброса = 10f; // радиус вокруг центра острова
    public float высотаМакс = 2f;       // макс высота размещения

    private void Start()
    {
        РазбросатьПятна();
    }

    void РазбросатьПятна()
    {
        if (префабПятна == null || материалы.Length == 0) return;

        for (int i = 0; i < количествоПятен; i++)
        {
            // Рандомная позиция внутри круга
            Vector2 rnd = Random.insideUnitCircle * радиусРазброса;
            float y = Random.Range(0f, высотаМакс);
            Vector3 позиция = new Vector3(rnd.x, y, rnd.y) + transform.position;

            // Создаём объект
            GameObject пятно = Instantiate(префабПятна, позиция, Quaternion.Euler(90, 0, 0), transform);

            // Случайный цвет
            Material mat = материалы[Random.Range(0, материалы.Length)];
            пятно.GetComponent<Renderer>().material = mat;

            // Немного рандомного масштаба
            float размер = Random.Range(0.5f, 2f);
            пятно.transform.localScale = new Vector3(размер, 1f, размер);
        }
    }
}