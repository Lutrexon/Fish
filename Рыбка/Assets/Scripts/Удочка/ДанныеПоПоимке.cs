using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ДанныеПоПоимке : MonoBehaviour
{
    [SerializeField] private УправлениеПоплавком управление;

    [Header("Полученные данные по поимке")]
    public List<float> полученныеВесы = new List<float>();
    public List<float> полученныеЦены = new List<float>();

    private bool инициализирован;

    public void Инициализировать(
        УправлениеПоплавком владелец,
        List<float> старыеВесы,
        List<float> старыеЦены)
    {
        if (управление == null)
            управление = владелец;

        if (инициализирован)
            return;

        if ((полученныеВесы == null || полученныеВесы.Count == 0) &&
            старыеВесы != null && старыеВесы.Count > 0)
        {
            полученныеВесы = старыеВесы;
        }

        if ((полученныеЦены == null || полученныеЦены.Count == 0) &&
            старыеЦены != null && старыеЦены.Count > 0)
        {
            полученныеЦены = старыеЦены;
        }

        инициализирован = true;
    }

    public void УстановитьЦенуИВес(List<float> веса, List<float> цены)
    {
        полученныеВесы = веса;
        полученныеЦены = цены;

        if (управление != null)
            управление.улов.ЦенаИВес(веса, цены);
    }
}