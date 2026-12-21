using System.Collections;
using UnityEngine;

public class КулДаунЧар : MonoBehaviour
{
    [Header("Кулдаун в секундах")]
    public float кулдаун = 5f;

    private float времяСледующейПрименения = 0f;

    // Проверяем, можно ли применять чара
    public bool МожноПрименять()
    {
        return Time.time >= времяСледующейПрименения;
    }

    // Запускаем кулдаун
    public void ЗапуститьКулдаун()
    {
        времяСледующейПрименения = Time.time + кулдаун;
    }

    // Для дебага
    private void Update()
    {
        // Можно вывести в лог или UI
        // Debug.Log($"Можно применять: {МожноПрименять()}");
    }
}