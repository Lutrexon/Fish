using UnityEngine;

public class ПанелькаЛицо : MonoBehaviour
{
    public Transform камера; // сюда укажи Transform игрока или камеры
    private Vector3 исходноеСмещение;
    public bool БезЗемли = true;

    void Start()
    {
        if (камера == null)
            камера = Camera.main.transform;

        // Запоминаем смещение от родителя
        исходноеСмещение = transform.position - transform.parent.position;

        // Отсоединяем от родителя (чтобы не вертелась)
       
    }

    void LateUpdate()
    {
        if (камера == null) return;

        // Обновляем локальную позицию панели относительно родителя
        transform.localPosition = исходноеСмещение;

        // Получаем вектор до камеры
        Vector3 кКамере = камера.position - transform.position;

        if (кКамере == Vector3.zero) return;

        // Смотрим прямо на камеру: учитываем все оси (и X, и Y, и Z)
        Quaternion поворотККамере = Quaternion.LookRotation(кКамере);

        // Применяем поворот, но с фиксированной осью "вверх"
        transform.rotation = Quaternion.LookRotation(кКамере, Vector3.up);

        // Повернуть задом вперёд, если текст зеркалится
        transform.Rotate(0, 180f, 0);
        if(БезЗемли == true)
        {
            // Если панель под землёй — поднимаем
            if (transform.position.y < 0f)
            {
                transform.position = new Vector3(transform.position.x, 1.05f, transform.position.z);
            }
        }

        float дистанция = Vector3.Distance(transform.position, камера.position);
        if (дистанция > 100f)
        {
            transform.localScale = Vector3.one * (дистанция / 50f); // масштабируем под расстояние
        }

    }
}