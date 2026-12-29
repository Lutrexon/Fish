using UnityEngine;

public class ЛицоВКамеру : MonoBehaviour
{
    public enum РежимПоворота
    {
        Default,
        ПоZКамеры,
        ЗадомККамере
    }

    public РежимПоворота режим = РежимПоворота.Default;

    [Header("Цель для агра (игрок)")]
    public Transform игрок;

    private Camera mainCamera;
    private Rigidbody физическоеТело;
    private Transform визуальнаяЦельПоворота;
    private bool неПоворачиватьПоплавок;
    private Quaternion исходноеСмещениеПоворотаМодели = Quaternion.identity;
    private Quaternion ожидаемыйПоворотФизическогоТела;
    private bool естьОжидаемыйПоворотФизическогоТела;

    private void Awake()
    {
        физическоеТело = GetComponent<Rigidbody>();
        визуальнаяЦельПоворота = transform;

        // У поплавка Rigidbody находится на корне, а модель — на дочернем
        // объекте с Poplavok. Поворачиваем только модель и её триггер,
        // не меняя Transform физического тела во время MovePosition.
        Poplavok компонентПоплавка = GetComponentInChildren<Poplavok>(true);
        if (физическоеТело != null &&
            компонентПоплавка != null &&
            компонентПоплавка.transform != transform)
        {
            // Поплавок уже следует за камерой через родительскую связь,
            // поэтому не нужно дополнительно вращать его модель к камере.
            // Сохраняем исходную ориентацию префаба без записи в Rotation.
            неПоворачиватьПоплавок = true;
            визуальнаяЦельПоворота = компонентПоплавка.transform;

            // Сохраняем исходную ориентацию модели относительно корня.
            // Без этого LookRotation затирал поворот, заданный в префабе,
            // из-за чего поплавок визуально ложился набок.
            исходноеСмещениеПоворотаМодели =
                Quaternion.Inverse(transform.rotation) * визуальнаяЦельПоворота.rotation;
        }
    }

    private void Start()
    {
        mainCamera = Camera.main;

        // Если игрок не назначен в инспекторе, ищем объект с именем Player.
        if (игрок == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
                игрок = playerObj.transform;
            else
                Debug.LogWarning("Игрок не найден! Назначьте объект вручную или создайте объект с именем 'Player'.");
        }
    }

    private void Update()
    {
        // Для hookPoint движение относительно камеры обеспечивается Удочкой.
        // LookRotation здесь менял локальный Rotation дочерней модели каждый кадр.
        if (неПоворачиватьПоплавок || визуальнаяЦельПоворота == null)
            return;

        switch (режим)
        {
            case РежимПоворота.Default:
                if (mainCamera == null)
                    return;

                ПоворотПоПозиции();
                break;

            case РежимПоворота.ПоZКамеры:
                if (игрок == null)
                    return;

                ПоворотПоYИгрока();
                break;

            case РежимПоворота.ЗадомККамере:
                if (mainCamera == null)
                    return;

                ПоворотЗадомККамере();
                break;
        }
    }

    private void FixedUpdate()
    {
        // Если поворачивать нужно само физическое тело, делаем это через
        // физический шаг, а не прямой записью Transform в Update.
        if (!естьОжидаемыйПоворотФизическогоТела || физическоеТело == null)
            return;

        физическоеТело.MoveRotation(ожидаемыйПоворотФизическогоТела);
        естьОжидаемыйПоворотФизическогоТела = false;
    }

    private void УстановитьПоворот(Quaternion новыйПоворот)
    {
        if (визуальнаяЦельПоворота != transform)
        {
            // Поворот вычисляется так, будто повернулся корень,
            // но исходный локальный угол модели остаётся сохранённым.
            визуальнаяЦельПоворота.rotation =
                новыйПоворот * исходноеСмещениеПоворотаМодели;
            return;
        }

        if (физическоеТело == null)
        {
            transform.rotation = новыйПоворот;
            return;
        }

        ожидаемыйПоворотФизическогоТела = новыйПоворот;
        естьОжидаемыйПоворотФизическогоТела = true;
    }

    private void ПоворотПоПозиции()
    {
        Vector3 direction = mainCamera.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            УстановитьПоворот(Quaternion.LookRotation(direction));
    }

    private void ПоворотПоYИгрока()
    {
        Vector3 direction = игрок.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float playerY = Quaternion.LookRotation(direction).eulerAngles.y;
        const float боковойОфсет = 90f;
        Vector3 currentEuler = transform.eulerAngles;

        УстановитьПоворот(Quaternion.Euler(
            currentEuler.x,
            playerY + боковойОфсет,
            currentEuler.z));
    }

    private void ПоворотЗадомККамере()
    {
        Vector3 direction = transform.position - mainCamera.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            УстановитьПоворот(Quaternion.LookRotation(direction));
    }
}
