using UnityEngine;

/// <summary>
/// Отвечает за физическое взаимодействие поплавка с игроком, водой и сушей,
/// а также за его положение на поверхности волн.
/// </summary>
[DefaultExecutionOrder(10001)]
[RequireComponent(typeof(Poplavok))]
[RequireComponent(typeof(УправлениеСостояниемПоплавка))]
[RequireComponent(typeof(КорневаяСистемаПоплавка))]
public class ОбработкаПоверхностиПоплавка : MonoBehaviour
{
    private Poplavok поплавок;
    private УправлениеСостояниемПоплавка состояние;
    private КорневаяСистемаПоплавка корень;
    private ScriptedShorelineWaves источникВолн;

    private void Awake() => ОбновитьСсылки();

    private void ОбновитьСсылки()
    {
        if (поплавок == null) поплавок = GetComponent<Poplavok>();
        if (состояние == null) состояние = GetComponent<УправлениеСостояниемПоплавка>();
        if (корень == null) корень = GetComponent<КорневаяСистемаПоплавка>();
    }

    public void ОтключитьСтолкновенияСИгроком()
    {
        ОбновитьСсылки();
        if (поплавок == null || поплавок.rb == null) return;

        GameObject игрокОбъект = GameObject.FindGameObjectWithTag("Player");
        if (игрокОбъект == null) return;

        Transform кореньИгрока = игрокОбъект.transform.root;
        Transform кореньПоплавка = поплавок.rb.transform.root;
        if (кореньПоплавка == кореньИгрока || кореньПоплавка.IsChildOf(кореньИгрока)) return;

        Collider[] коллайдерыИгрока = кореньИгрока.GetComponentsInChildren<Collider>(true);
        Collider[] коллайдерыПоплавка = кореньПоплавка.GetComponentsInChildren<Collider>(true);
        foreach (Collider коллайдерИгрока in коллайдерыИгрока)
        {
            if (коллайдерИгрока == null) continue;
            foreach (Collider коллайдерПоплавка in коллайдерыПоплавка)
            {
                if (коллайдерПоплавка == null || коллайдерПоплавка == коллайдерИгрока) continue;
                Physics.IgnoreCollision(коллайдерИгрока, коллайдерПоплавка, true);
            }
        }
    }

    private void FixedUpdate() => ОбновитьПоложениеПоВолнам();

    private void ОбновитьПоложениеПоВолнам()
    {
        ОбновитьСсылки();
        if (поплавок == null || поплавок.удочкаСсылка == null || !поплавок.удочкаСсылка.заброшено) return;
        if (!состояние.находитсяНаВоде && !корень.выполняетсяПодплытиеКБерегу) return;

        Rigidbody физика = поплавок.удочкаСсылка.поплавокRb != null
            ? поплавок.удочкаСсылка.поплавокRb : поплавок.rb;
        if (физика == null) return;

        if (!физика.isKinematic)
        {
            физика.velocity = Vector3.zero;
            физика.angularVelocity = Vector3.zero;
            физика.useGravity = false;
            физика.isKinematic = true;
        }
        if (физика.interpolation != RigidbodyInterpolation.Interpolate)
            физика.interpolation = RigidbodyInterpolation.Interpolate;

        Vector3 новаяПозиция = физика.position;
        if (корень.выполняетсяПодплытиеКБерегу && !корень.достигнутаЦельПодплытияКБерегу)
        {
            Vector2 текущаяГоризонталь = new Vector2(новаяПозиция.x, новаяПозиция.z);
            Vector2 целеваяГоризонталь = new Vector2(корень.цельПодплытияКБерегу.x, корень.цельПодплытияКБерегу.z);
            float оставшаясяДистанция = Vector2.Distance(текущаяГоризонталь, целеваяГоризонталь);

            if (оставшаясяДистанция <= 0.02f)
            {
                корень.достигнутаЦельПодплытияКБерегу = true;
                новаяПозиция.x = корень.цельПодплытияКБерегу.x;
                новаяПозиция.z = корень.цельПодплытияКБерегу.z;
            }
            else
            {
                корень.ОбновитьСкоростьПодплытия();
                Vector2 следующаяГоризонталь = Vector2.MoveTowards(
                    текущаяГоризонталь, целеваяГоризонталь,
                    Mathf.Max(0.1f, корень.скоростьПодплытияКБерегу) * Time.fixedDeltaTime);
                новаяПозиция.x = следующаяГоризонталь.x;
                новаяПозиция.z = следующаяГоризонталь.y;

                if ((следующаяГоризонталь - целеваяГоризонталь).sqrMagnitude <= 0.0004f)
                {
                    новаяПозиция.x = корень.цельПодплытияКБерегу.x;
                    новаяПозиция.z = корень.цельПодплытияКБерегу.z;
                    корень.достигнутаЦельПодплытияКБерегу = true;
                }
            }
        }

        if (источникВолн == null) источникВолн = FindObjectOfType<ScriptedShorelineWaves>();
        float высотаВоды = 0f;
        bool поверхностьНайдена = источникВолн != null &&
            источникВолн.TryGetSurfaceHeight(новаяПозиция, out высотаВоды);

        if (поверхностьНайдена)
        {
            состояние.последняяВысотаВоды = высотаВоды + поплавок.СмещениеНадВодой;
            состояние.естьПоследняяВысотаВоды = true;
        }
        else if (!состояние.естьПоследняяВысотаВоды)
        {
            корень.УстановитьПозицию(физика, новаяПозиция);
            return;
        }

        float целеваяВысота = состояние.последняяВысотаВоды + состояние.смещениеКлеваПоВертикали;
        новаяПозиция.y = Mathf.SmoothDamp(
            физика.position.y, целеваяВысота, ref состояние.скоростьПоВертикали,
            Mathf.Max(0.08f, поплавок.ПлавностьСледованияЗаВолной),
            Mathf.Max(0.5f, поплавок.МаксимальнаяСкоростьСледования), Time.fixedDeltaTime);
        корень.УстановитьПозицию(физика, новаяПозиция);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision != null && collision.collider != null && collision.collider.CompareTag("Пол"))
            ОбработатьКасаниеСуши();
    }

    public bool ПоплавокНадСушей()
    {
        if (источникВолн == null) источникВолн = FindObjectOfType<ScriptedShorelineWaves>();
        if (источникВолн == null) return false;
        ОбновитьСсылки();
        Vector3 позиция = поплавок != null && поплавок.rb != null ? поплавок.rb.position : transform.position;
        return источникВолн.IsDryLandAtWorldPosition(позиция);
    }

    public void ОбработатьКасаниеСуши()
    {
        ОбновитьСсылки();
        if (корень.выполняетсяПодплытиеКБерегу) return;
        if (поплавок.удочкаСсылка == null || !поплавок.удочкаСсылка.заброшено) return;

        состояние.находитсяНаВоде = false;
        состояние.скоростьПоВертикали = 0f;
        состояние.естьПоследняяВысотаВоды = false;
        состояние.выполняетсяПоправкаВПолёте = false;
        поплавок.удочкаСсылка.столкнулсяСЗемлей = true;

        Rigidbody физика = поплавок.удочкаСсылка.поплавокRb != null
            ? поплавок.удочкаСсылка.поплавокRb : поплавок.rb;
        if (физика != null && !поплавок.Клев)
        {
            физика.velocity = Vector3.zero;
            физика.angularVelocity = Vector3.zero;
            физика.useGravity = false;
            физика.isKinematic = true;
        }

        if (поплавок.удочкаСсылка.joint != null)
        {
            Destroy(поплавок.удочкаСсылка.joint);
            поплавок.удочкаСсылка.joint = null;
        }
    }
}
