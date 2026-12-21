using UnityEngine;

public class ЛицоВКамеру : MonoBehaviour
{
    public enum РежимПоворота
    {
        Default,     // как сейчас — на камеру
        ПоZКамеры,
        ЗадомККамере    // теперь — на игрока (по Y, от бока)
    }

    public РежимПоворота режим = РежимПоворота.Default;

    [Header("Цель для агра (игрок)")]
    public Transform игрок;

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;

        // Если игрок не назначен в инспекторе, ищем его по имени "Player"
        if (игрок == null)
        {
            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                игрок = playerObj.transform;
              
            }
            else
            {
                Debug.LogWarning("Игрок не найден! Назначьте объект вручную или создайте объект с именем 'Player'.");
            }
        }
    }

    void Update()
    {
        switch (режим)
        {
            case РежимПоворота.Default:
                if (mainCamera == null) return;
                ПоворотПоПозиции();
                break;

            case РежимПоворота.ПоZКамеры:
                if (игрок == null) return;
                ПоворотПоYИгрока();
                break;

            case РежимПоворота.ЗадомККамере:
                if (mainCamera == null) return;
                ПоворотЗадомККамере();
                break;
        }
    }

    void ПоворотПоПозиции()
    {
        Vector3 direction = mainCamera.transform.position - transform.position;
        direction.y = 0;

        if (direction != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    void ПоворотПоYИгрока()
    {
        Vector3 currentEuler = transform.eulerAngles;

        Vector3 dirToPlayer = игрок.position - transform.position;
        dirToPlayer.y = 0;

        if (dirToPlayer == Vector3.zero) return;

        float playerY = Quaternion.LookRotation(dirToPlayer).eulerAngles.y;

        float боковойОфсет = 90f;

        transform.rotation = Quaternion.Euler(
            currentEuler.x,
            playerY + боковойОфсет,
            currentEuler.z
        );
    }

    void ПоворотЗадомККамере()
    {
        Vector3 direction = transform.position - mainCamera.transform.position;
        direction.y = 0;

        if (direction != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(direction);
    }
}