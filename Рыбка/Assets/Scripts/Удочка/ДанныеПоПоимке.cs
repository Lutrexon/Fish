using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ДанныеПоПоимке : MonoBehaviour
{
    [Header("Пойманные предметы")]
    public List<Предмет> пойманныеПредметы = new List<Предмет>();

    [Header("Полученные данные по поимке")]
    public List<float> полученныеВесы = new List<float>();
    public List<float> полученныеЦены = new List<float>();
    public СохранениеИгровыхОбъектов объектов;
}
