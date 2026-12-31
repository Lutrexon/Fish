using UnityEngine;

public class ВращатсяКИгроку : MonoBehaviour
{
    [SerializeField] private Transform игрок;

    [Tooltip("Поправка направления модели по оси Y. Например, если модель смотрит боком, подберите угол здесь.")]
    [SerializeField] private float смещениеУглаПоY = 0f;

    private void Start()
    {
        if (игрок == null)
        {
            GameObject объектИгрока = GameObject.Find("Player");

            if (объектИгрока != null)
                игрок = объектИгрока.transform;
            else
                Debug.LogWarning("Игрок не найден! Назначьте его в Inspector.", this);
        }
    }

    private void Update()
    {
        if (игрок == null)
            return;

        Vector3 направлениеНаИгрока = игрок.position - transform.position;

        // Игнорируем разницу по высоте: поворот рассчитывается только по горизонтали.
        направлениеНаИгрока.y = 0f;

        if (направлениеНаИгрока.sqrMagnitude < 0.0001f)
            return;

        float уголПоY = Mathf.Atan2(направлениеНаИгрока.x, направлениеНаИгрока.z) * Mathf.Rad2Deg;
        уголПоY += смещениеУглаПоY;

        // Меняем только Y, сохраняя текущие углы X и Z объекта.
        Vector3 текущиеУглы = transform.eulerAngles;
        transform.rotation = Quaternion.Euler(текущиеУглы.x, уголПоY, текущиеУглы.z);
    }
}
