using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ДанныеПоПоимке : MonoBehaviour
{
    [SerializeField] private КорневаяСистемаУправленияПоплавком корень;

    public List<float> полученныеВесы => корень != null ? корень.полученныеВесы : null;
    public List<float> полученныеЦены => корень != null ? корень.полученныеЦены : null;
    public List<Предмет> пойманныеПредметы => корень != null ? корень.пойманныеПредметы : null;
    public РасчетМастера расчет => корень != null ? корень.расчет : null;

    public void Инициализировать(КорневаяСистемаУправленияПоплавком владелец)
    {
        if (корень == null)
            корень = владелец;
    }

    public void УстановитьПойманныеПредметы(List<Предмет> предметы)
    {
        if (корень != null)
            корень.пойманныеПредметы = предметы;
    }

    public void УстановитьЦенуИВес(List<float> веса, List<float> цены)
    {
        if (корень == null)
            return;

        корень.полученныеВесы = веса;
        корень.полученныеЦены = цены;

        if (корень.Управление != null && корень.Управление.улов != null)
            корень.Управление.улов.ЦенаИВес(веса, цены);
    }
}
