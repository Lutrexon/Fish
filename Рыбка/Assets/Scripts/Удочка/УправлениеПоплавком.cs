using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class УправлениеПоплавком : MonoBehaviour
{
    public ПереходникРыбалки переходник;
  
    public Удочка удочка;

    public Rigidbody поплавокRb;
    public Transform поплавокTransform;
    public Poplavok poplavok;

    [Header("Остров")]
    public Transform остров;
    public Collider colliderОстрова; // Collider объекта «ОстровГлавный»
    public float минДистанция = 0.65f;  // радиус остановки от линии берега, метры
    public float максДистанция = 10f;

    public List<Предмет> пойманныеПредметы = new List<Предмет>();
    public РасчетМастера расчет;
   
    public float высотаБроска = 2f; // вершина параболы
    public float времяБроска = 1f;   // длительность полета
    public bool Управление;

    public bool Фикс;
    public bool поймать;
    public ИнвентарьУлова улов;

    [Header("Параметры броска")]
    public float разбросУгол = 10f; // макс угол разброса в градусах
    public float силаБроскаМножитель = 1f; // множитель силы для настройки дальности
    public float смещениеЦели = 1f; // макс смещение по X/Z для рандома цели


    [Header("Полученные данные по поимке")]
    public List<float> полученныеВесы;
    public List<float> полученныеЦены;
    public СохранениеИгровыхОбъектов объектов;

    [Header("Подплытие к берегу и возврат")]
    [Min(0.1f)] public float скоростьПодплытияВоВремяЛовли = 1.2f;
    [Min(0.1f)] public float скоростьПодплытияПослеЗавершения = 7f;
    [Min(0.05f)] public float допускОстановкиУБерега = 0.2f;
    [Min(1f)] public float таймаутПодплытияКБерегу = 20f;

    private bool окноУловаОткрыто;
    private bool выполняетсяЗавершениеПоимки;
    private bool цельБерегаРассчитана;
    private Vector3 цельБерега;
    private ScriptedShorelineWaves источникВолн;

    private void Awake()
    {
        НайтиКоллайдерОстрова();
    }

    private void ОстановитьМиниИгру()
    {
        Управление = false;

        if (расчет != null)
        {
            расчет.ОстановитьЛовлю();
            if (расчет.система != null)
            {
                расчет.система.активна = false;
                if (расчет.система.masterTask != null)
                    расчет.система.masterTask.СброситьАнимацииСлайдеров();
            }
        }

        if (poplavok != null)
        {
            poplavok.ПрерватьАнимациюКлева();
            if (poplavok.стрелка != null) poplavok.стрелка.SetActive(false);
            if (poplavok.Слайдер != null) poplavok.Слайдер.SetActive(false);
            if (poplavok.Интерфейс != null) poplavok.Интерфейс.SetActive(false);
            if (poplavok.Слайд != null) poplavok.Слайд.SetActive(false);
        }

        // Дополнительная панель с карточками заданий находится отдельно
        // от интерфейса самого поплавка.
        ИнтерфейсРыбалкиТаски интерфейсЗаданий = FindObjectOfType<ИнтерфейсРыбалкиТаски>();
        if (интерфейсЗаданий != null)
        {
            if (интерфейсЗаданий.Таски != null) интерфейсЗаданий.Таски.SetActive(false);
            if (интерфейсЗаданий.Слайд != null) интерфейсЗаданий.Слайд.SetActive(false);
        }
    }

    private void НайтиКоллайдерОстрова()
    {
        if (colliderОстрова != null)
            return;

        if (остров == null)
        {
            GameObject островГлавный = GameObject.Find("ОстровГлавный");
            if (островГлавный != null)
                остров = островГлавный.transform;
        }

        if (остров != null)
            colliderОстрова = остров.GetComponent<Collider>();

        if (colliderОстрова == null && остров != null)
            colliderОстрова = остров.GetComponentInChildren<Collider>();
    }

    void FixedUpdate()
    {
        if (удочка == null)
            return;

        if (удочка.заброшено)
        {
            УправлятьПоложениемПоплавка();
        }
        else
        {
            удочка = null;
            Управление = false;
        }

        // Не сбрасываем слайдер после победы: иначе на следующем кадре
        // цель поплавка снова отодвинется от берега.
        if (!окноУловаОткрыто && !выполняетсяЗавершениеПоимки &&
            переходник != null && переходник.СлайдерПоплавка != null &&
            переходник.СлайдерПоплавка.value >= 0.99f)
        {
            окноУловаОткрыто = true;
            ОстановитьМиниИгру();
            StartCoroutine(ПодплытьКБерегуИПоказатьУлов());
        }
    }

    // Вызывается также из анимации финального слайдера, чтобы завершение
    // не зависело только от проверки в FixedUpdate.
    public void ЗавершитьМиниИгруПоСлайдеру()
    {
        if (окноУловаОткрыто || выполняетсяЗавершениеПоимки)
            return;

        окноУловаОткрыто = true;
        ОстановитьМиниИгру();
        StartCoroutine(ПодплытьКБерегуИПоказатьУлов());
    }

    public void УстановитьЦенуИВес(List<float> веса, List<float> цены)
    {
        полученныеВесы = веса;
        полученныеЦены = цены;

        улов.ЦенаИВес(веса, цены);


    }
    public void УстановитьПойманныеПредметы(List<Предмет> предметы)
    {
        пойманныеПредметы = предметы;


    }
    public void УправлятьПоложениемПоплавка()
    {

        if(Фикс == false)
        {
            удочка = переходник.удочка;
            поплавокRb = удочка.поплавокRb;
            поплавокTransform = удочка.поплавокTransform;
            пойманныеПредметы = расчет.пойманныеПредметы;


            poplavok = удочка.поплавок;
            poplavok.Клев = true;
            // Новый заброс/мини-игра: разрешаем штатный цикл победы.
            окноУловаОткрыто = false;
            выполняетсяЗавершениеПоимки = false;
            поймать = false;
            цельБерегаРассчитана = false;

            // Перед новой ловлей полностью очищаем горизонтальную цель прошлого
            // заброса и возвращаем поплавок под единое управление с волнами.
            if (poplavok != null)
                poplavok.СброситьГоризонтальнуюЦельМиниигры();

            if (поплавокRb != null)
            {
                поплавокRb.velocity = Vector3.zero;
                поплавокRb.angularVelocity = Vector3.zero;
                поплавокRb.useGravity = false;
                поплавокRb.isKinematic = true;
            }
            Фикс = true;
           

        }

       

            
        if (Управление && поплавокRb != null && poplavok != null)
        {
            НайтиКоллайдерОстрова();
            if (colliderОстрова == null)
            {
                Debug.LogWarning("[УправлениеПоплавком] Не найден Collider объекта ОстровГлавный. Назначьте TerrainCollider в поле «Collider Острова».");
                return;
            }

            // Цель берега вычисляется один раз на заброс. Она не пересчитывается
            // от текущей позиции каждый кадр, поэтому не может «убегать» от поплавка.
            УстановитьЦельУБерега(скоростьПодплытияВоВремяЛовли);

            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;

            poplavok.УстановитьГоризонтальнуюЦельМиниигры(цельБерега, скоростьПодплытияВоВремяЛовли);
        }
    }

    public void ПредПобеда()
    {
        // Сохранено для совместимости с вызовами из UI/других скриптов.
        if (улов != null)
            улов.ПоказатьУлов();
    }

    private IEnumerator ПодплытьКБерегуИПоказатьУлов()
    {
        НайтиКоллайдерОстрова();
        if (поплавокRb == null || colliderОстрова == null || poplavok == null)
        {
            Debug.LogWarning("[УправлениеПоплавком] Не назначен поплавок или Collider объекта ОстровГлавный.");
            if (улов != null)
                улов.ПоказатьУлов();
            yield break;
        }

        УстановитьЦельУБерега(скоростьПодплытияПослеЗавершения);
        yield return ПодождатьПокаПоплавокПодплывётКБерегу();

        // Оставляем поплавок у берега на время просмотра пойманной добычи.
        poplavok.СброситьГоризонтальнуюЦельМиниигры();

        if (улов != null)
            улов.ПоказатьУлов();
        else
            Debug.LogWarning("[УправлениеПоплавком] Не назначен ИнвентарьУлова.");
    }

    public void Победа()
    {
        if (поймать || выполняетсяЗавершениеПоимки)
            return;

        выполняетсяЗавершениеПоимки = true;
        ОстановитьМиниИгру();
        StartCoroutine(ЗавершитьПоимкуИВернутьПоплавок());
    }

    private IEnumerator ЗавершитьПоимкуИВернутьПоплавок()
    {
        НайтиКоллайдерОстрова();
        if (поплавокRb == null || colliderОстрова == null)
        {
            Debug.LogWarning("[УправлениеПоплавком] Невозможно завершить поимку: проверьте поплавок и Collider ОстровГлавный.");
            выполняетсяЗавершениеПоимки = false;
            yield break;
        }

        // Даже если игрок закрыл окно сразу, сначала физически подплываем к берегу.
        УстановитьЦельУБерега(скоростьПодплытияПослеЗавершения);
        yield return ПодождатьПокаПоплавокПодплывётКБерегу();

        if (poplavok != null)
            poplavok.СброситьГоризонтальнуюЦельМиниигры();

        // Добыча появляется именно у берега, а не в исходной точке заброса.
        Vector3 точкаВыброса = поплавокRb.position;
        GameObject пустышка = new GameObject("ПобедныйВыброс");
        пустышка.transform.position = точкаВыброса;

        Vector3 центрОстрова = colliderОстрова.bounds.center;

        if (пойманныеПредметы != null)
        {
            for (int i = 0; i < пойманныеПредметы.Count; i++)
            {
                Предмет предмет = пойманныеПредметы[i];
                if (предмет == null)
                    continue;

                GameObject prefab = предмет.Рыба
                    ? предмет.ОбщийпредметДляРыбалки
                    : предмет.Общийпредмет;
                if (prefab == null)
                    continue;

                GameObject instance = Instantiate(prefab, точкаВыброса, Quaternion.identity);

                Rigidbody rbInstance = instance.GetComponent<Rigidbody>();
                if (rbInstance == null)
                    rbInstance = instance.AddComponent<Rigidbody>();

                rbInstance.useGravity = true;
                rbInstance.isKinematic = false;

                ПредметВМире предметВМире = instance.GetComponent<ПредметВМире>();
                if (предметВМире != null)
                {
                    предметВМире.вес = полученныеВесы != null && i < полученныеВесы.Count
                        ? полученныеВесы[i] : 0f;
                    предметВМире.цена = полученныеЦены != null && i < полученныеЦены.Count
                        ? полученныеЦены[i] : 0f;
                }

                Vector3 randomOffset = new Vector3(
                    Random.Range(-смещениеЦели, смещениеЦели),
                    0f,
                    Random.Range(-смещениеЦели, смещениеЦели));

                Vector3 кОстрову = центрОстрова - точкаВыброса;
                кОстрову.y = 0f;
                if (кОстрову.sqrMagnitude < 0.001f)
                    кОстрову = Vector3.forward;

                Vector3 точкаНаБерегу = colliderОстрова.ClosestPoint(
                    точкаВыброса + кОстрову.normalized * 10f) + randomOffset;
                точкаНаБерегу.y = colliderОстрова.bounds.min.y + 0.1f;

                Vector3 скорость = РассчитатьСкорость_Идеальная(
                    точкаВыброса,
                    точкаНаБерегу,
                    высотаБроска) * силаБроскаМножитель;

                float уголX = Random.Range(-разбросУгол, разбросУгол);
                float уголZ = Random.Range(-разбросУгол, разбросУгол);
                скорость = Quaternion.Euler(0f, уголX, уголZ) * скорость;
                rbInstance.velocity = скорость;
            }
        }

        if (объектов != null)
            объектов.СохранитьОбъекты();

        Destroy(пустышка);
        if (пойманныеПредметы != null)
            пойманныеПредметы.Clear();

        // Даём добыче начать полёт, затем штатно возвращаем поплавок к кончику удочки.
        yield return new WaitForSeconds(0.25f);

        поймать = true;
        Управление = false;
        if (poplavok != null)
        {
            poplavok.СброситьГоризонтальнуюЦельМиниигры();
            poplavok.Клев = false;
        }

        Удочка возвращаемаяУдочка = удочка != null ? удочка : (переходник != null ? переходник.удочка : null);
        if (возвращаемаяУдочка != null)
            возвращаемаяУдочка.Вернуть();

        // Следующий заброс должен начать чистый цикл, без старой цели,
        // старого флага фиксации и повторного открытия окна.
        if (poplavok != null)
            poplavok.СброситьГоризонтальнуюЦельМиниигры();
        Фикс = false;
        Управление = false;
        цельБерегаРассчитана = false;
        выполняетсяЗавершениеПоимки = false;
    }

    private void УстановитьЦельУБерега(float скоростьПодплытия)
    {
        if (поплавокRb == null || poplavok == null)
            return;

        if (цельБерегаРассчитана)
        {
            poplavok.УстановитьГоризонтальнуюЦельМиниигры(цельБерега, скоростьПодплытия);
            return;
        }

        НайтиКоллайдерОстрова();
        Vector3 текущаяПозиция = поплавокRb.position;
        Vector3 точкаБерега = Vector3.zero;
        bool найденаТочкаБерега = false;

        // Используем ту же карту суши, по которой режется поверхность воды.
        // TerrainCollider.ClosestPoint здесь непригоден: на подводной части
        // террейна он может вернуть XZ поплавка, а не линию берега.
        if (источникВолн == null)
            источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        if (источникВолн != null)
            найденаТочкаБерега = источникВолн.TryGetNearestShorePoint(текущаяПозиция, out точкаБерега);

        // Резервный вариант для сцен без ScriptedShorelineWaves.
        if (!найденаТочкаБерега && colliderОстрова != null)
        {
            точкаБерега = colliderОстрова.ClosestPoint(текущаяПозиция);
            Vector3 delta = текущаяПозиция - точкаБерега;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.01f)
                найденаТочкаБерега = true;
        }

        if (!найденаТочкаБерега)
        {
            Debug.LogError("[УправлениеПоплавком] Не удалось определить линию берега. Проверьте Terrain объекта ОстровГлавный и ScriptedShorelineWaves.");
            return;
        }

        Vector3 отБерегаКПоплавку = текущаяПозиция - точкаБерега;
        отБерегаКПоплавку.y = 0f;
        if (отБерегаКПоплавку.sqrMagnitude < 0.001f)
        {
            Debug.LogWarning("[УправлениеПоплавком] Поплавок находится прямо над линией берега; цель будет установлена по направлению от центра острова.");
            отБерегаКПоплавку = colliderОстрова != null
                ? текущаяПозиция - colliderОстрова.bounds.center
                : текущаяПозиция - точкаБерега;
            отБерегаКПоплавку.y = 0f;
        }
        if (отБерегаКПоплавку.sqrMagnitude < 0.001f)
            отБерегаКПоплавку = Vector3.forward;

        float радиусОстановки = Mathf.Max(0.25f, минДистанция);
        Vector3 горизонтальБерега = new Vector3(точкаБерега.x, текущаяПозиция.y, точкаБерега.z);
        цельБерега = горизонтальБерега + отБерегаКПоплавку.normalized * радиусОстановки;
        цельБерега.y = текущаяПозиция.y;
        цельБерегаРассчитана = true;

        Debug.Log("[УправлениеПоплавком] Цель берега зафиксирована: " + цельБерега +
            ", радиус: " + радиусОстановки.ToString("F2") + " м.");
        poplavok.УстановитьГоризонтальнуюЦельМиниигры(цельБерега, скоростьПодплытия);
    }

    private IEnumerator ПодождатьПокаПоплавокПодплывётКБерегу()
    {
        float прошедшееВремя = 0f;
        float допуск = Mathf.Max(допускОстановкиУБерега, 0.05f);

        while (поплавокRb != null && прошедшееВремя < таймаутПодплытияКБерегу)
        {
            Vector2 позиция = new Vector2(поплавокRb.position.x, поплавокRb.position.z);
            Vector2 цель = new Vector2(цельБерега.x, цельБерега.z);
            if (Vector2.Distance(позиция, цель) <= допуск)
                yield break;

            прошедшееВремя += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (поплавокRb != null)
        {
            Vector2 позиция = new Vector2(поплавокRb.position.x, поплавокRb.position.z);
            Vector2 цель = new Vector2(цельБерега.x, цельБерега.z);
            if (Vector2.Distance(позиция, цель) > допуск)
                Debug.LogWarning("[УправлениеПоплавком] Истёк таймаут подплытия к берегу. Остаток: " +
                    Vector2.Distance(позиция, цель).ToString("F2") + " м.");
        }
    }

    /// <summary>
    /// Рассчитывает стартовую скорость для параболического движения от start до end
    /// с заданной высотой apexHeight и временем полета time.
    /// </summary>
    private Vector3 РассчитатьСкорость_Идеальная(Vector3 start, Vector3 end, float apexHeight)
    {
        float g = Mathf.Abs(Physics.gravity.y);

        // --- 1. Высота вершины ---
        float h = apexHeight;

        // --- 2. Вертикальная скорость ---
        float Vy = Mathf.Sqrt(2f * g * h);

        // --- время до вершины ---
        float t_up = Vy / g;

        float y_delta = end.y - start.y;

        // --- время падения вниз ---
        float t_down = Mathf.Sqrt(2f * (h - y_delta) / g);

        float totalTime = t_up + t_down;

        // --- горизонтальная часть ---
        Vector3 horizontal = new Vector3(end.x - start.x, 0f, end.z - start.z);
        Vector3 Vxz = horizontal / totalTime;

        // --- итоговая скорость ---
        return new Vector3(Vxz.x, Vy, Vxz.z);
    }






}