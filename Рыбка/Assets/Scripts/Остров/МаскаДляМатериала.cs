using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class МаскаДляМатериала : MonoBehaviour
{
    [Header("Объект, которому будем менять слой")]
    public GameObject донорОбъект;   // (2)

    private int слойПредмет;

    void Start()
    {
        слойПредмет = LayerMask.NameToLayer("Default");
    }

    void OnCollisionEnter(Collision collision)
    {
        if (донорОбъект == null) return;

        // если коснулся пола → ставим Default
        if (collision.gameObject.CompareTag("Пол"))
        {
            донорОбъект.layer = LayerMask.NameToLayer("Предмет");
        }
    }

    void OnCollisionExit(Collision collision)
    {
        if (донорОбъект == null) return;

        // если ушли с пола → вернуть слой "Предмет"
        if (collision.gameObject.CompareTag("Пол"))
        {
            донорОбъект.layer = слойПредмет;
        }
    }
}
