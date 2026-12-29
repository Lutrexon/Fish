using UnityEngine;

[DisallowMultipleComponent]
public class СмещенияПоплавка : MonoBehaviour
{
    [Header("Дополнительные смещения")]
    public float смещениеВлево = -0.2f;
    public float смещениеВправо = -0.33f;
    public float смещениеВверх = -1.37f;
    public float смещениеВперед = -0.3f;

    [Header("Точка крепления лески (Hook Offset)")]
    public Transform hookPoint;
    public Vector3 hookOffset = new Vector3(-0.19f, 0.35f, 0.09f);

    [Header("Смещение конца лески на поплавке")]
    [Tooltip("Дополнительное смещение конца лески относительно HookPoint. X — вправо/влево, Y — вверх/вниз, Z — вперёд/назад по локальным осям HookPoint.")]
    public Vector3 смещениеКонцаЛески = new Vector3(0f, 0f, -0.21f);

    private Удочка удочка;

    public void Инициализировать(Удочка владелец)
    {
        if (владелец != null)
            удочка = владелец;
    }

    public void НастроитьТочкуКрепленияЛески()
    {
        if (удочка == null || удочка.поплавокTransform == null)
            return;

        if (hookPoint == null)
        {
            hookPoint = new GameObject("HookPoint").transform;
            hookPoint.parent = удочка.поплавокTransform;
        }

        hookPoint.localPosition = hookOffset;
    }

    public Vector3 ПолучитьПозициюСледования()
    {
        if (удочка == null || удочка.tipPoint == null)
            return Vector3.zero;

        Transform tipPoint = удочка.tipPoint;

        return tipPoint.position
             - tipPoint.forward * удочка.КорневаяСистема.НастройкиЛески.минимальнаяДлинаЛески
             - tipPoint.right * смещениеВлево
             + tipPoint.right * смещениеВправо
             + Vector3.up * смещениеВверх
             + tipPoint.forward * смещениеВперед;
    }

    public Vector3 ПолучитьПозициюВозврата()
    {
        if (удочка == null || удочка.tipPoint == null)
            return Vector3.zero;

        Transform tipPoint = удочка.tipPoint;

        // Сохраняем исходную формулу возврата: здесь используется
        // минимальная высота заброса, а не текущее смещениеВверх.
        return tipPoint.position
             - tipPoint.forward * удочка.КорневаяСистема.НастройкиЛески.минимальнаяДлинаЛески
             - tipPoint.right * смещениеВлево
             + tipPoint.right * смещениеВправо
             + Vector3.up * удочка.КорневаяСистема.НастройкиЗаброса.МинимальнаяВысотаБроска
             + tipPoint.forward * смещениеВперед;
    }

    public void СледоватьЗаУдочкой()
    {
        if (удочка == null || удочка.поплавокTransform == null || удочка.tipPoint == null)
            return;

        Vector3 target = ПолучитьПозициюСледования();

        Vector3 смещениеИнерции =
            удочка.КорневаяСистема.ИнерцияПоплавка.ПолучитьСмещениеИнерции(Time.deltaTime);

        Vector3 финальная = target + смещениеИнерции;
        Vector3 current = удочка.поплавокTransform.position;
        Vector3 next = Vector3.Lerp(
            current, финальная,
            Mathf.Clamp01(Time.deltaTime * Mathf.Max(0.1f, удочка.КорневаяСистема.НастройкиЛески.плавноеСледование)));

        удочка.КорневаяСистема.ПрименитьПозициюСледованияПоплавка(next);
    }
}
