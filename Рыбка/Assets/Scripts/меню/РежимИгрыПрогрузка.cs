using System.Collections.Generic;
using UnityEngine;

public class РежимИгрыПрогрузка : MonoBehaviour
{
    [Header("Что отключаем при заходе игрока")]
    public List<GameObject> объектыВыключить = new List<GameObject>();

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            foreach (var obj in объектыВыключить)
            {
                if (obj != null)
                    obj.SetActive(false);
            }
        }
    }
}