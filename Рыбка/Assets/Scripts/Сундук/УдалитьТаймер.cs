using System.Collections;
using UnityEngine;

public class УдалитьТаймер : MonoBehaviour
{
    [Header("Объект для удаления")]
    public GameObject объект;

    [Header("Через сколько секунд удалить")]
    public float времяУдаления = 3f;

    void Start()
    {
        if (объект != null)
        {
            StartCoroutine(УдалитьЧерезВремя());
        }
    }

    private IEnumerator УдалитьЧерезВремя()
    {
        yield return new WaitForSeconds(времяУдаления);
        Destroy(объект);
    }
}