using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ДанныеПоПоимке : MonoBehaviour
{
    [Header("Данные по поимке")]
    public List<Предмет> пойманныеПредметы = new List<Предмет>();
    public РасчетМастера расчет;
    public List<float> полученныеВесы = new List<float>();
    public List<float> полученныеЦены = new List<float>();

    [SerializeField] private УправлениеПоплавком управление;

    public void Инициализировать(УправлениеПоплавком владелец)
    {
        if (управление == null)
            управление = владелец;
    }

    public void УстановитьПойманныеПредметы(List<Предмет> предметы)
    {
        пойманныеПредметы = предметы;
    }

    public void УстановитьЦенуИВес(List<float> веса, List<float> цены)
    {
        полученныеВесы = веса;
        полученныеЦены = цены;

        if (управление != null && управление.улов != null)
            управление.улов.ЦенаИВес(веса, цены);
    }
}
