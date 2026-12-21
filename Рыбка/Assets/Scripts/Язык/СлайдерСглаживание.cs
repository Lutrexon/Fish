using UnityEngine;

public class СлайдерСглаживание : MonoBehaviour
{
    public Transform рыба; // объект рыбы
    public Vector3 смещение = new Vector3(0, 1.5f, 0); // над головой
    public float скоростьЛерпа = 10f;

    public bool обновлениеЧар = false; // 🔹 если true — не обновляем смещение

    void LateUpdate()
    {
        // 🔹 Обновляем позицию только если обновлениеЧар = false
        if (!обновлениеЧар)
        {
            transform.position = Vector3.Lerp(transform.position, рыба.position + смещение, Time.deltaTime * скоростьЛерпа);
        }

        // 🔹 Поворот — всегда смотреть на камеру
        if (Camera.main != null)
        {
            Vector3 направление = transform.position - Camera.main.transform.position;
            transform.rotation = Quaternion.LookRotation(направление);
        }
    }
}