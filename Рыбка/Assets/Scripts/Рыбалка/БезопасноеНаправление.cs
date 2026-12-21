using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static СистемаМастера;

public class БезопасноеНаправление : MonoBehaviour
{
    public ТаскНаправлений системаМастера;
    [Header("Система обрыва")]
    public СистемаОбрыва системаОбрыва;

    public List<Задание> ПолучитьБезопасныеНаправления()
    {
        List<Задание> безопасные = new List<Задание> { Задание.Влево, Задание.Вправо, Задание.Вперед, Задание.Назад };

        if (системаОбрыва == null)
            return безопасные;

        Collider ближайшая = системаОбрыва.НайтиБлижайшуюОграду(системаМастера.player.transform.position);
        if (ближайшая == null)
            return безопасные;

        string направление = системаОбрыва.ОпределитьНаправлениеОтИгрока(ближайшая.ClosestPoint(системаМастера.player.transform.position));

        // Убираем направление, если там обрыв/опасность
        switch (направление)
        {
            case "справа": безопасные.Remove(Задание.Вправо); break;
            case "слева": безопасные.Remove(Задание.Влево); break;
            case "прямо": безопасные.Remove(Задание.Вперед); break;
            case "позади": безопасные.Remove(Задание.Назад); break;
        }

        return безопасные;
    }
}
