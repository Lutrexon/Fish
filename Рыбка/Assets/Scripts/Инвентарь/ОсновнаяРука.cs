using System.Collections;
using UnityEngine;

[ExecuteAlways]
public class ОсновнаяРука : MonoBehaviour
{
    public ФормаИнвентаря формаИнвентаря;

    [Header("Активный слот")]
    public int активныйСлот = 0; // индекс текущего активного слота
    public float выдвижениеАктивного = 50f;
    public СтопДляИнвентаря инвентарь;

    [Header("Колесо мыши")]
    [SerializeField] private float чувствительностьКолеса = 0.3f;

    private float накопленныйСкролл = 0f;


    private void Update()
    {
        if (инвентарь.Стоп) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0f) return;

        накопленныйСкролл += scroll;

        // Пока не достигли порога — ничего не делаем
        if (Mathf.Abs(накопленныйСкролл) < чувствительностьКолеса)
            return;

        int count = формаИнвентаря.transform.childCount;
        if (count == 0) return;

        int предыдущий = активныйСлот;

        // Направление скролла
        int направление = накопленныйСкролл > 0 ? -1 : 1;

        активныйСлот = (активныйСлот + направление + count) % count;

        // Сброс накопителя — важно!
        накопленныйСкролл = 0f;

        if (формаИнвентаря.блокПереключения)
            return;

        if (формаИнвентаря.текущаяАнимация != null)
            формаИнвентаря.StopCoroutine(формаИнвентаря.текущаяАнимация);

        формаИнвентаря.текущаяАнимация = формаИнвентаря.StartCoroutine(
            формаИнвентаря.ПереключитьСлот(предыдущий, активныйСлот, выдвижениеАктивного)
        );
    }
}
