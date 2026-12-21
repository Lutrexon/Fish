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
        switch (мастера.текущееЗадание)
        {
            case СистемаМастера.Задание.Влево: return player.moveLeft;
            case СистемаМастера.Задание.Вправо: return player.moveRight;
            case СистемаМастера.Задание.Вперед: return player.moveForward;
            case СистемаМастера.Задание.Назад: return player.moveBackward;
        }
        return false;
    }
}
