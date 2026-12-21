using System.Collections.Generic;
using UnityEngine;

public class АдаптерДляАктивированногоПредмета : MonoBehaviour
{
    [Header("Формы инвентаря, которые надо проверять")]
    public List<ФормаИнвентаря> формы = new List<ФормаИнвентаря>();

    [Header("Есть ли хоть где-то блокировка переключения")]
    public bool естьБлокировка;

    void Update()
    {
        естьБлокировка = false;

        // пробегаем все формы
        for (int i = 0; i < формы.Count; i++)
        {
            if (формы[i] != null && формы[i].блокПереключения)
            {
                естьБлокировка = true;
                break; // нашли блок — дальше нах не идём
            }
        }
    }
}