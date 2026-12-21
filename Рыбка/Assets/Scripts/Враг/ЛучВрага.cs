using UnityEngine;

public class ЛучОбнаружения : MonoBehaviour
{
    public ДвижениеВрага движениеВрага;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Игрок"))
        {
            движениеВрага.УвиделИгрока(other.transform);
           
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Игрок"))
        {
            движениеВрага.ПотерялИгрока();
           
        }
    }
}