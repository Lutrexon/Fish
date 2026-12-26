using System.Collections.Generic;
using UnityEngine;

public class ТегЗемляКасание : MonoBehaviour
{
    // Флаг сохраняет прежний смысл: предмет когда-либо касался земли.
    public bool земля = false;
    public bool рыба = true;

    // Отдельно отслеживаем именно ТЕКУЩЕЕ касание пола.
    // Это важно, когда вода и TerrainCollider пересекаются в одной точке.
    private readonly HashSet<Collider> контактыПола = new HashSet<Collider>();

    public bool КасаетсяПола => контактыПола.Count > 0;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision == null || collision.collider == null ||
            !collision.collider.CompareTag("Пол"))
            return;

        bool первоеКасание = контактыПола.Count == 0;
        контактыПола.Add(collision.collider);
        земля = true;

        if (первоеКасание && !рыба && ЗвуковойЭфект.Instance != null)
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Упала", transform.position);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision != null && collision.collider != null &&
            collision.collider.CompareTag("Пол"))
        {
            контактыПола.Add(collision.collider);
            земля = true;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision != null && collision.collider != null &&
            collision.collider.CompareTag("Пол"))
        {
            контактыПола.Remove(collision.collider);
        }
    }

    private void OnDisable()
    {
        контактыПола.Clear();
    }
}