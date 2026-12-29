
using UnityEngine;

public class ЛицоВКамеру : MonoBehaviour
{
    [Header("Цель поворота")]
    public Transform игрок;

    [Header("Настройки")]
    public float скоростьПоворота = 10f;
    public float боковойОфсет = 0f;

    private Transform цельПоворота;
    private Poplavok компонентПоплавка;

    private void Awake()
    {
        цельПоворота = transform;

        Rigidbody физическоеТело = GetComponentInParent<Rigidbody>();

        if (физическоеТело != null)
        {
            компонентПоплавка =
                физическоеТело.GetComponentInChildren<Poplavok>(true);
        }

        if (компонентПоплавка != null &&
            компонентПоплавка.transform != transform)
        {
            // Поворачиваем только визуальную модель.
            цельПоворота = transform;
        }
    }

    private void Start()
    {
        if (игрок == null)
        {
            GameObject объектИгрока = GameObject.Find("Player");

            if (объектИгрока != null)
                игрок = объектИгрока.transform;
            else
                Debug.LogWarning("Игрок не найден! Назначьте его в Inspector.");
        }
    }

    private void Update()
    {
        // Не поворачиваем поплавок, пока он не заброшен.
        if (компонентПоплавка == null ||
            компонентПоплавка.удочкаСсылка == null ||
            !компонентПоплавка.удочкаСсылка.заброшено)
            return;

        if (игрок == null || цельПоворота == null)
            return;

        Vector3 направление = игрок.position - transform.position;
        направление.y = 0f;

        if (направление.sqrMagnitude < 0.0001f)
            return;

        float целевойУгол =
            Quaternion.LookRotation(направление).eulerAngles.y +
            боковойОфсет;

        Vector3 текущийПоворот = цельПоворота.localEulerAngles;

        float новыйУгол = Mathf.LerpAngle(
            текущийПоворот.y,
            целевойУгол,
            скоростьПоворота * Time.deltaTime
        );

        цельПоворота.localRotation = Quaternion.Euler(
            текущийПоворот.x,
            новыйУгол,
            текущийПоворот.z
        );
    }
}
