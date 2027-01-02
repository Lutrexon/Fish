using System.Collections.Generic;
using UnityEngine;

/// <summary>Поля данных журнала, подготовленные для переноса из ЗаписьРекордов.</summary>
[DisallowMultipleComponent]
public sealed class ХранилищеРекордов : MonoBehaviour
{
    [Header("Каталог всех видов рыб")]
    [Tooltip("Перенеси сюда ссылки из ЗаписьРекордов.каталогРыб.")]
    public List<Предмет> каталогРыб = new List<Предмет>();

    [Header("Пойманные рекорды")]
    [Tooltip("Перенеси сюда записи из ЗаписьРекордов.рекорды.")]
    public List<Рекорд> рекорды = new List<Рекорд>();

    [Header("Время показа метки новой рыбы")]
    [Min(0.1f)]
    [Tooltip("Перенеси значение из ЗаписьРекордов.времяПоказаНовойРыбы.")]
    public float времяПоказаНовойРыбы = 5f;

    // На следующем этапе сюда переносится JSON-хранение и миграция слотов.
}
