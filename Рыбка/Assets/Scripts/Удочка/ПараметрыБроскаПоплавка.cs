using UnityEngine;

[DisallowMultipleComponent]
public class ПараметрыБроскаПоплавка : MonoBehaviour
{
    [Header("Параметры броска")]
    [Min(0f)] public float высотаБроска = 2.51f;
    [Min(0f)] public float времяБроска = 0.9f;
    [Min(0f)] public float разбросУгол = 1f;
    [Min(0f)] public float силаБроскаМножитель = 0.48f;
    [Min(0f)] public float смещениеЦели = 5.15f;

    public void УстановитьПараметры(
        float высота,
        float время,
        float разброс,
        float множительСилы,
        float смещение)
    {
        высотаБроска = высота;
        времяБроска = время;
        разбросУгол = разброс;
        силаБроскаМножитель = множительСилы;
        смещениеЦели = смещение;
    }
}
