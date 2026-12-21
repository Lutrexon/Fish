using UnityEngine;

public enum РежимВращения
{
    Голова_XY,     // X + Y
    Туловище_Z     // только Z
}

public class ГоловаВрага : MonoBehaviour
{
    [Header("Ссылка на игрока")]
    public Transform игрок;

    [Header("Ограничения (градусы)")]
    public float maxYaw = 60f;
    public float maxPitch = 30f;

    [Header("Задержка реакции")]
    [Range(0.01f, 1f)]
    public float задержка = 0.1f;

    [Header("Режим вращения")]
    public РежимВращения режимВращения = РежимВращения.Голова_XY;

  
    public float ТекущийYaw { get; private set; }

    private Quaternion initialRotation;
    private Quaternion currentRotation;
    [Header("Коррекция модели")]
    public float yawOffset = 7f; // ← подгонишь вручную

    [Header("Логика взгляда")]
    public float дистанцияБлизко = 2f;
    public ДвижениеВрага движение;
    public СтанХит стан;

    void Start()
    {
        initialRotation = transform.localRotation;
        currentRotation = initialRotation;

        GameObject playerGO = GameObject.Find("Игрок");


        игрок = playerGO.transform;
    }

    void Update()
    {
        if (стан.оглушить)
        {
            return;
        }

        if (движение.получениеУрона.смерть || движение.появление.вПроцессеПоявления)
        {

            return;
        }
        

        if (игрок == null || transform.parent == null) return;
    
        Vector3 dirWorld = игрок.position - transform.position;

        Quaternion targetRotation = initialRotation;

        if (режимВращения == РежимВращения.Голова_XY)
        {
            // 🔹 ГОЛОВА — обычный LookRotation
            Vector3 localDir =
                transform.parent.InverseTransformDirection(dirWorld);

            Quaternion lookRot = Quaternion.LookRotation(localDir, Vector3.up);

            Vector3 angles = lookRot.eulerAngles;
            angles.x = NormalizeAngle(angles.x);
            angles.y = NormalizeAngle(angles.y);

          

            // по умолчанию — нормальный наклон
            float minPitch = -maxPitch;
            float maxPitchLocal = maxPitch;

            float distanceToPlayer = Vector3.Distance(transform.position, игрок.position);
            float heightDelta = игрок.position.y - transform.position.y;

            // ЕСЛИ игрок близко И не выше головы — запрещаем смотреть вверх
            if (distanceToPlayer < дистанцияБлизко && heightDelta <= 0f)
            {
                maxPitchLocal = 0f;
            }

            float x = Mathf.Clamp(angles.x, minPitch, maxPitchLocal);
            float y = Mathf.Clamp(angles.y, -maxYaw, maxYaw);

            targetRotation = initialRotation * Quaternion.Euler(x, y, 0);
          

            ТекущийYaw = y;
        }
        else
        {
            // 🔹 ТУЛОВИЩЕ — ТОЛЬКО Z, ВПЕРЁД
            Vector3 parentForward = transform.parent.forward; // ← ПЕРЕД
            Vector3 dirFlat = Vector3.ProjectOnPlane(dirWorld, transform.parent.up);

            float signedAngle =
                Vector3.SignedAngle(parentForward, dirFlat, transform.parent.up);

            float z = Mathf.Clamp(signedAngle + yawOffset, -maxYaw, maxYaw);

            targetRotation = initialRotation * Quaternion.Euler(0, 0, z);
            ТекущийYaw = z;
        }

        currentRotation = Quaternion.Slerp(
            currentRotation,
            targetRotation,
            Time.deltaTime / задержка
        );

        transform.localRotation = currentRotation;
    }

    float NormalizeAngle(float angle)
    {
        return (angle > 180f) ? angle - 360f : angle;
    }
}