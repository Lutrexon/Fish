using UnityEngine;

/// <summary>
/// Хранит состояние плавучести, анимации клёва и поправки поплавка.
/// Компонент размещается на том же объекте, что и Poplavok.
/// </summary>
public class УправлениеСостояниемПоплавка : MonoBehaviour
{
    private Poplavok поплавок;
    internal Vector3 вправоКамерыПриЗабросе;
    internal float применённаяПоправкаВМетрах;
    internal float целеваяПоправкаВМетрах;
    internal float времяПоправкиВПолёте;
    internal float длительностьПоправкиВПолёте;
    internal bool выполняетсяПоправкаВПолёте;
    internal float смещениеКлеваПоВертикали;
    internal float последняяВысотаВоды;
    internal bool естьПоследняяВысотаВоды;
    internal float скоростьПоВертикали;
    internal Coroutine отложенныйСтартЛовли;
    internal Coroutine корутинаКлева;
    internal bool выполняетсяАнимацияКлева;
    internal bool находитсяНаВоде;

    private Poplavok Владелец
    {
        get
        {
            if (поплавок == null)
                поплавок = GetComponent<Poplavok>();

            return поплавок;
        }
    }

    internal void СброситьСостояние()
    {
        находитсяНаВоде = false;
        скоростьПоВертикали = 0f;
        выполняетсяПоправкаВПолёте = false;
        времяПоправкиВПолёте = 0f;
        применённаяПоправкаВМетрах = 0f;
        целеваяПоправкаВМетрах = 0f;
        естьПоследняяВысотаВоды = false;
        последняяВысотаВоды = 0f;
    }

    

    internal void ИсключитьИзСтороннейПлавучести(Rigidbody body)
    {
        if (body == null)
            return;

        foreach (WaterGravity источник in FindObjectsOfType<WaterGravity>())
        {
            if (источник == null || источник.tagSettings == null)
                continue;

            foreach (FloatTagSettings настройки in источник.tagSettings)
                настройки.objectsInWater?.Remove(body);
        }
    }

    internal void ОбновитьПлавнуюПоправкуВПолёте()
    {
        Poplavok p = Владелец;
        if (p == null || !выполняетсяПоправкаВПолёте || p.rb == null || p.rb.isKinematic)
            return;

        времяПоправкиВПолёте = Mathf.Min(
            времяПоправкиВПолёте + Time.fixedDeltaTime,
            длительностьПоправкиВПолёте);

        float t = Mathf.Clamp01(времяПоправкиВПолёте / длительностьПоправкиВПолёте);
        float плавныйПрогресс = t * t * (3f - 2f * t);
        float следующаяПоправка = Mathf.Lerp(0f, целеваяПоправкаВМетрах, плавныйПрогресс);
        float шагПоправки = следующаяПоправка - применённаяПоправкаВМетрах;

        bool смещениеПрименено = Mathf.Abs(шагПоправки) > 0.0001f;
        if (смещениеПрименено)
        {
            Vector3 новаяПозиция = p.rb.position - вправоКамерыПриЗабросе * шагПоправки;
            p.rb.position = новаяПозиция;
            применённаяПоправкаВМетрах = следующаяПоправка;
        }

        if (t >= 1f)
            выполняетсяПоправкаВПолёте = false;
    }


    internal void УстановитьПозицию(Rigidbody физика, Vector3 новаяПозиция)
    {
        if (физика == null)
            return;

        физика.MovePosition(новаяПозиция);
    }
}
