using System.Collections;
using UnityEngine;

public class УдалениеПредметаТаймер : MonoBehaviour
{
    [Header("Время до удаления в секундах")]
    private float времяДоУдаления = 120f;

    private Coroutine удалениеCoroutine;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Вода"))
        {
            // Запускаем таймер удаления, если он еще не запущен
            if (удалениеCoroutine == null)
                удалениеCoroutine = StartCoroutine(ТаймерУдаления());
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Вода"))
        {
            // Если объект ушел с края — сбросить таймер
            if (удалениеCoroutine != null)
            {
                StopCoroutine(удалениеCoroutine);
                удалениеCoroutine = null;
            }
        }
    }

    private IEnumerator ТаймерУдаления()
    {
        yield return new WaitForSeconds(времяДоУдаления);
        Destroy(gameObject);
    }
}