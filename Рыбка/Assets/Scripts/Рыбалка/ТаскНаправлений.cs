using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ТаскНаправлений : MonoBehaviour
{
    public СистемаМастера мастера;
    public PlayerMovment playerM;
    public ИгрокНаправленияСторон player;
    public bool ПроверитьНаправление()
    {
        return мастера != null && ПроверитьНаправление(мастера.текущееЗадание);
    }

    public bool ПроверитьНаправление(СистемаМастера.Задание направление)
    {
        if (player == null)
            return false;

        switch (направление)
        {
            case СистемаМастера.Задание.Влево: return player.moveLeft;
            case СистемаМастера.Задание.Вправо: return player.moveRight;
            case СистемаМастера.Задание.Вперед: return player.moveForward;
            case СистемаМастера.Задание.Назад: return player.moveBackward;
        }

        return false;
    }
}
