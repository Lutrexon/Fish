using UnityEngine;

public class Сундук : MonoBehaviour
{
    
    public enum ТипСундука
    {
        Старый,
        Миров,
        Атлантиды,
        Пиратов
    }

    [Header("Состояние сундука")]
    public ТипСундука типСундука;

    [Header("Объект для управления при открытии")]
    public GameObject объектДляОткрытия;

    [Header("Настройки после открытия")]
    public string тегПослеОткрытия = "Untagged";
    public string слойПослеОткрытия = "Default";

    [Header("Дополнительно")]
    public bool включитьКинематик = true; // Rigidbody.isKinematic
    public bool включитьАнимациюCinemachine = true; // Animator.enabled

    public Animator сундук;

    public bool Открыт;
    public bool ОткрытЗаглушка;
    private bool LevitateЗапущен;
    public СундукВыброситьПредметы выброситьПредметы;
    public Transform игрок;
    public void Start()
    {
        сундук.enabled = false;
        if (игрок == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) игрок = go.transform;
        }
    }
    public void ОткрытьСундук()
    {
        if (объектДляОткрытия == null)
        {
            Debug.LogWarning("⚠️ Ссылка на объект для открытия не назначена");
            return;
        }

        // --- Включаем Animator ---
        сундук.enabled = true;

        // --- Включаем kinematic у Rigidbody (если нужно) ---
        if (включитьКинематик)
        {
            Rigidbody rb = объектДляОткрытия.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        // --- Сбрасываем вращение по X и Z ---
        Vector3 rot = объектДляОткрытия.transform.eulerAngles;
        rot.x = 0f;
        rot.z = 0f;
        объектДляОткрытия.transform.eulerAngles = rot;

        if (игрок != null)
        {
            Vector3 direction = игрок.position - объектДляОткрытия.transform.position;
            direction.y = 0f; // важно — только горизонталь

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                Vector3 euler = lookRotation.eulerAngles;

                Vector3 currentEuler = объектДляОткрытия.transform.eulerAngles;
                объектДляОткрытия.transform.eulerAngles = new Vector3(
                    currentEuler.x,
                    euler.y,
                    currentEuler.z
                );
            }
        }

        // --- Проверяем, что X и Z действительно = 0 ---
        Vector3 проверкаRot = объектДляОткрытия.transform.eulerAngles;
        if (Mathf.Approximately(проверкаRot.x, 0f) && Mathf.Approximately(проверкаRot.z, 0f))
        {
            Открыт = true; // включаем только если сбросилось корректно
        }

        // --- Смена тега ---
        if (!string.IsNullOrEmpty(тегПослеОткрытия))
        {
            gameObject.tag = тегПослеОткрытия;
            объектДляОткрытия.tag = тегПослеОткрытия;
        }

        // --- Смена слоя ---
        int layerIndex = LayerMask.NameToLayer(слойПослеОткрытия);
        if (layerIndex != -1)
        {
            объектДляОткрытия.layer = layerIndex;
        }
    }
    private void Update()
    {
        if (Открыт && !ОткрытЗаглушка)
        {
            ОткрытЗаглушка = true;
            сундук.Play("Open");
        }

        // --- После окончания Open включаем Levitate ---
        if (ОткрытЗаглушка && !LevitateЗапущен)
        {
            AnimatorStateInfo state = сундук.GetCurrentAnimatorStateInfo(0);
            // Проверяем, что анимация Open почти закончилась (например, 99%)
            if (state.IsName("Open") && state.normalizedTime >= 0.99f)
            {
                сундук.Play("Levitate");
                LevitateЗапущен = true;
                выброситьПредметы.ВыброситьПредметы();
            }
        }
    }
}