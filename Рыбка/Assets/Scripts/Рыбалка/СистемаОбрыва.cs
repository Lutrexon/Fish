using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class СистемаОбрыва : MonoBehaviour
{
    [Header("Игрок")]
    public Transform игрок;

    [Header("Список оград (с коллайдерами)")]
    public List<Collider> ограды = new List<Collider>();

    [Header("Максимальная дистанция для ограды")]
    public float максДистанция = 5f; // только ограды ближе этого значения считаются

  

    void Update()
    {
        if (игрок == null) return;
        if (ограды.Count == 0) return;

        // Находим ближайшую ограду в пределах максимальной дистанции
        Collider ближайшая = НайтиБлижайшуюОграду(игрок.position);

        if (ближайшая != null)
        {
            // Определяем направление относительно игрока
            string направление = ОпределитьНаправлениеОтИгрока(ближайшая.ClosestPoint(игрок.position));

            // Выводим имя ограды + направление
            //Debug.Log("Игрок ближе к ограде: " + ближайшая.name + " (" + направление + ")");
        }
        else
        {
           // Debug.Log("Нет оград в пределах " + максДистанция + " метров");
        }
    }

    public Collider НайтиБлижайшуюОграду(Vector3 позицияИгрока)
    {
        Collider ближайшая = null;
        float минРасстояние = максДистанция;

        foreach (var ограда in ограды)
        {
            Vector3 closestPoint = ограда.ClosestPoint(позицияИгрока); // ближайшая точка на коллайдере
            float расстояние = Vector3.Distance(позицияИгрока, closestPoint);
            if (расстояние < минРасстояние)
            {
                минРасстояние = расстояние;
                ближайшая = ограда;
            }
        }
        return ближайшая;
    }

    public string ОпределитьНаправлениеОтИгрока(Vector3 точкаОграды)
    {
        Vector3 forward = игрок.forward;
        Vector3 toOgrad = (точкаОграды - игрок.position).normalized;

        float угол = Vector3.Angle(forward, toOgrad);

        if (угол < 20f)
            return "прямо";
        else if (угол > 160f)
            return "позади";
        else if (Vector3.Dot(игрок.right, toOgrad) > 0)
            return "справа";
        else
            return "слева";
    }
}