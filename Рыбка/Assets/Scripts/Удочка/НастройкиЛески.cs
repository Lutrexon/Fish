using UnityEngine;

public class НастройкиЛески : MonoBehaviour
{
    [Header("Длина лески")]
    public float длинаЛески = 45f;
    public float минимальнаяДлинаЛески = 0.17f;
    public float скоростьСматывания = 1111f;

    [Header("Физика лески")]
    public float жесткость = 40f;
    public float демпфирование = 6f;
    public float плавноеСледование = 10f;

    [Header("Параметры лески")]
    public int количествоТочекЛески = 15;
    public float прогибЛески = 0f;

    [SerializeField] private Удочка удочка;

    public void Инициализировать(Удочка владелец)
    {
        if (владелец != null)
            удочка = владелец;
    }

    private Удочка ПолучитьУдочку()
    {
        if (удочка == null)
            удочка = GetComponent<Удочка>();

        return удочка;
    }

    // Возвращает визуальную точку крепления лески.
    // Смещение задаётся в локальных координатах HookPoint.
    public Vector3 ПолучитьКонецЛески()
    {
        Удочка владелец = ПолучитьУдочку();
        Transform базоваяТочка = владелец.КорневаяСистема.СмещенияПоплавка.hookPoint != null
            ? владелец.КорневаяСистема.СмещенияПоплавка.hookPoint
            : владелец.поплавокTransform;

        if (базоваяТочка == null)
            return Vector3.zero;

        return базоваяТочка.TransformPoint(владелец.КорневаяСистема.СмещенияПоплавка.смещениеКонцаЛески);
    }

    public void ОбновитьЛеску()
    {
        Удочка владелец = ПолучитьУдочку();

        if (владелец.tipPoint == null || владелец.поплавокTransform == null || владелец.нитка == null)
            return;

        владелец.нитка.positionCount = количествоТочекЛески;

        Vector3 start = владелец.tipPoint.position;
        Vector3 end = ПолучитьКонецЛески();

        for (int i = 0; i < количествоТочекЛески; i++)
        {
            float t = i / (float)(количествоТочекЛески - 1);
            Vector3 point = Vector3.Lerp(start, end, t);
            float sag = Mathf.Sin(t * Mathf.PI) * прогибЛески;
            point.y -= sag;
            владелец.нитка.SetPosition(i, point);
        }
    }

    public void ОбновитьПростуюЛеску()
    {
        Удочка владелец = ПолучитьУдочку();

        if (владелец.tipPoint == null || владелец.поплавокTransform == null || владелец.нитка == null)
            return;

        владелец.нитка.positionCount = 2;
        владелец.нитка.SetPosition(0, владелец.tipPoint.position);
        владелец.нитка.SetPosition(1, ПолучитьКонецЛески());
    }
}
