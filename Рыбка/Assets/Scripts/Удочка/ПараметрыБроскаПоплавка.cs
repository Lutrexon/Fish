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

    public void ЗапуститьПредмет(
        Rigidbody rigidbodyПредмета,
        Vector3 точкаВыброса,
        Vector3 направлениеИсточника,
        Collider colliderОстрова)
    {
        if (rigidbodyПредмета == null)
            return;

        if (направлениеИсточника.sqrMagnitude < 0.001f)
            направлениеИсточника = Vector3.forward;

        направлениеИсточника.Normalize();

        Vector3 центрОстрова = colliderОстрова != null
            ? colliderОстрова.bounds.center
            : точкаВыброса + направлениеИсточника * 5f;

        Vector3 смещение = РассчитатьСмещениеЦели();

        Collider colliderПредмета = rigidbodyПредмета.GetComponent<Collider>();
        if (colliderПредмета == null)
            colliderПредмета = rigidbodyПредмета.GetComponentInChildren<Collider>();
        float полуВысотаПредмета = colliderПредмета != null
            ? Mathf.Max(0.05f, colliderПредмета.bounds.extents.y)
            : 0.2f;

        Vector3 точкаПриземления = РассчитатьТочкуПриземления(
            точкаВыброса,
            направлениеИсточника,
            центрОстрова,
            colliderОстрова,
            смещение,
            полуВысотаПредмета);

        Vector3 скорость = РассчитатьСкоростьПолёта(
            точкаВыброса,
            точкаПриземления,
            направлениеИсточника,
            colliderОстрова);

        скорость = ПрименитьСлучайныйУгол(скорость);

        // Добыча может получать большую начальную скорость. Непрерывная
        // проверка столкновений не даёт ей пролетать сквозь TerrainCollider.
        rigidbodyПредмета.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rigidbodyПредмета.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbodyПредмета.velocity = скорость;
    }

    private Vector3 РассчитатьСмещениеЦели()
    {
        return new Vector3(
            Random.Range(-смещениеЦели, смещениеЦели),
            0f,
            Random.Range(-смещениеЦели, смещениеЦели));
    }

    private Vector3 РассчитатьТочкуПриземления(
        Vector3 точкаВыброса,
        Vector3 направлениеИсточника,
        Vector3 центрОстрова,
        Collider colliderОстрова,
        Vector3 случайноеСмещение,
        float полуВысотаПредмета)
    {
        if (colliderОстрова != null)
        {
            Vector3 направлениеКБерегу =
                (центрОстрова - точкаВыброса).normalized;

            Vector3 предполагаемаяТочка =
                точкаВыброса + направлениеКБерегу * 10f;

            Vector3 кандидат = предполагаемаяТочка + случайноеСмещение;
            Bounds bounds = colliderОстрова.bounds;
            float высотаИсточникаЛуча = bounds.max.y + Mathf.Max(50f, bounds.size.y);
            float дальностьЛуча = Mathf.Max(100f, bounds.size.y * 2f + 50f);

            RaycastHit hit;
            Ray луч = new Ray(
                new Vector3(кандидат.x, высотаИсточникаЛуча, кандидат.z),
                Vector3.down);

            if (!colliderОстрова.Raycast(луч, out hit, дальностьЛуча))
            {
                // Если случайное смещение вышло за контур острова,
                // ищем ближайшую точку коллайдера и повторяем замер высоты.
                Vector3 ближайшаяТочка = colliderОстрова.ClosestPoint(
                    new Vector3(кандидат.x, bounds.center.y, кандидат.z));
                луч = new Ray(
                    new Vector3(ближайшаяТочка.x, высотаИсточникаЛуча, ближайшаяТочка.z),
                    Vector3.down);

                if (!colliderОстрова.Raycast(луч, out hit, дальностьЛуча))
                {
                    луч = new Ray(
                        new Vector3(bounds.center.x, высотаИсточникаЛуча, bounds.center.z),
                        Vector3.down);

                    if (!colliderОстрова.Raycast(луч, out hit, дальностьЛуча))
                    {
                        Vector3 fallback = colliderОстрова.ClosestPoint(
                            new Vector3(bounds.center.x, bounds.max.y + 1f, bounds.center.z));
                        return fallback + Vector3.up * (полуВысотаПредмета + 0.15f);
                    }
                }
            }

            // Берём фактическую поверхность, а не нижнюю границу bounds острова.
            return hit.point + Vector3.up * (полуВысотаПредмета + 0.15f);
        }

        Vector3 запаснаяТочка =
            точкаВыброса +
            направлениеИсточника * 2f +
            случайноеСмещение;

        запаснаяТочка.y = точкаВыброса.y + 1f;
        return запаснаяТочка;
    }

    private Vector3 РассчитатьСкоростьПолёта(
        Vector3 точкаВыброса,
        Vector3 точкаПриземления,
        Vector3 направлениеИсточника,
        Collider colliderОстрова)
    {
        if (colliderОстрова == null)
        {
            return направлениеИсточника * 2f + Vector3.up * 3f;
        }

        Vector3 скорость = КорневаяСистемаУдочки.РассчитатьСкорость_Идеальная(
            точкаВыброса,
            точкаПриземления,
            высотаБроска);

        return скорость * силаБроскаМножитель;
    }

    private Vector3 ПрименитьСлучайныйУгол(Vector3 скорость)
    {
        float уголX = Random.Range(-разбросУгол, разбросУгол);
        float уголZ = Random.Range(-разбросУгол, разбросУгол);

        return Quaternion.Euler(0f, уголX, уголZ) * скорость;
    }
}
