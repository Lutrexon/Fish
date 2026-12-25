using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(10000)]
public class Poplavok : MonoBehaviour
{
    public Удочка удочкаСсылка;
    public МоделлерЛовли моделлер;
    public УправлениеПоплавком управление;
    public Rigidbody rb;
 
    public GameObject стрелка;
    public GameObject Слайдер;
    public Slider слайдер;
    public Slider Предслайдер;
    public GameObject Интерфейс;
    public GameObject Слайд;
    public bool Клев= false;
    public bool КлевоеМесто = false;

    [Header("Следование за волнами")]
    [SerializeField, Tooltip("Вертикальное смещение относительно поверхности: отрицательное значение погружает поплавок в воду.")]
    private float смещениеНадВодой = -0.08f;
    [SerializeField, Min(0.03f), Tooltip("Время плавного следования за гребнями волн.")]
    private float плавностьСледованияЗаВолной = 0.14f;
    [SerializeField, Min(0.1f), Tooltip("Ограничение скорости вертикального следования, чтобы поплавок не дёргался.")]
    private float максимальнаяСкоростьСледования = 8f;

    [Header("Небольшая поправка при приводнении")]
    [SerializeField, Range(0f, 2f), Tooltip("Доля горизонтального отклонения от центра экрана, которую убираем только при касании воды.")]
    private float доляПоправкиКЦентруПриПриводнении = 0.15f;
    [SerializeField, Min(0f), Tooltip("Максимальное боковое смещение поплавка при приводнении, в метрах.")]
    private float максимумПоправкиПриПриводнении = 0.2f;

    private ScriptedShorelineWaves источникВолн;
    private bool находитсяНаВоде;
    private bool выполняетсяАнимацияКлева;
    private Coroutine корутинаКлева;
    private float скоростьПоВертикали;
    private bool естьГоризонтальнаяЦельМиниигры;
    private Vector3 горизонтальнаяЦельМиниигры;
    private float скоростьПритягиванияМиниигры = 2f;

    private bool выполняетсяПоправкаВПолёте;
    private float длительностьПоправкиВПолёте;
    private float времяПоправкиВПолёте;
    private float целеваяПоправкаВМетрах;
    private float применённаяПоправкаВМетрах;
    private Vector3 вправоКамерыПриЗабросе;
    private int номерДиагностическогоЗаброса;
    private bool записанПервыйШагПоправки;



    // Вызывается владельцем сразу после Instantiate и принудительно связывает
    // Poplavok с тем же Rigidbody, которым управляет Удочка.
    public void Инициализировать(Удочка владелец, Rigidbody физикаПоплавка)
    {
        удочкаСсылка = владелец;
        rb = физикаПоплавка;

        Debug.Log(
            $"[Poplavok][Инициализация] Владелец={(удочкаСсылка != null ? удочкаСсылка.name : "NULL")}, " +
            $"Rigidbody={(rb != null ? rb.GetInstanceID().ToString() : "NULL")}, " +
            $"isKinematic={(rb != null && rb.isKinematic)}",
            this);
    }

    void Awake()
    {
        // ---- поиск удочки ----
        удочкаСсылка = GetComponentInParent<Удочка>();
        if (удочкаСсылка == null)
        {
            GameObject палка = GameObject.Find("Удачка");
            if (палка != null)
                удочкаСсылка = палка.GetComponent<Удочка>();
        }

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        // Даже если на префабе осталось старое сериализованное значение +0.05,
        // после входа в воду поплавок должен оставаться слегка погружённым.
        смещениеНадВодой = Mathf.Min(смещениеНадВодой, -0.08f);

        источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        // ---- поиск наблюдателя ----
        моделлер = FindObjectOfType<МоделлерЛовли>();

        управление = FindObjectOfType<УправлениеПоплавком>();

        // ---- автоматический поиск интерфейсов ----
        if (Интерфейс == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "ИнтерфейсСтрелок")
                {
                    Интерфейс = go;
                    break;
                }
            }

            if (Интерфейс == null)
                Debug.LogWarning("Не найден объект 'ИнтерфейсСтрелок' даже среди неактивных!");
        }

        if (Слайд == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "ОбщийСлайд")
                {
                    Слайд = go;
                    break;
                }
            }

            if (Слайд == null)
                Debug.LogWarning("Не найден объект 'ОбщийСлайд' даже среди неактивных!");
        }


    }

    void FixedUpdate()
    {
        // Поправка траектории нужна только во время физического полёта.
        ОбновитьПлавнуюПоправкуВПолёте();
    }

    private void LateUpdate()
    {
        // Поверхность воды обновляем после движения игрока, камеры и удочки.
        // Так ни один из этих Update/LateUpdate не может затереть позицию поплавка
        // в том же кадре. Сам поплавок не является дочерним объектом игрока.
        ОбновитьПоложениеПоВолнам();
    }

    private void ОбновитьПоложениеПоВолнам()
    {
        // Во время мини-игры горизонтальная цель должна работать даже если
        // триггер воды временно не распознал поплавок. Следование за волнами
        // по-прежнему включается только после фактического попадания в воду.
        // Горизонтальная цель берега имеет приоритет над любыми временными
        // анимациями клёва/заданий: они не должны останавливать подплытие.
        if (удочкаСсылка == null || !удочкаСсылка.заброшено)
            return;
        if (!находитсяНаВоде && !естьГоризонтальнаяЦельМиниигры)
            return;

        Rigidbody физика = удочкаСсылка.поплавокRb != null
            ? удочкаСсылка.поплавокRb
            : rb;
        if (физика == null)
            return;

        // После приводнения поверхностью поплавка управляют волны, а не
        // динамика Rigidbody или SpringJoint удочки. Если другая система
        // временно вернула динамический режим, восстанавливаем кинематический
        // режим здесь, не привязывая поплавок к движению игрока/удочки.
        if (!физика.isKinematic)
        {
            физика.velocity = Vector3.zero;
            физика.angularVelocity = Vector3.zero;
            физика.useGravity = false;
            физика.isKinematic = true;
        }

        // Во время мини-игры горизонтальное притягивание и вертикальное
        // следование за волнами выполняются здесь вместе, чтобы два скрипта
        // не перезаписывали друг другу позицию Rigidbody.
        Vector3 новаяПозиция = физика.position;
        if (естьГоризонтальнаяЦельМиниигры)
        {
            Vector3 текущаяГоризонталь = new Vector3(новаяПозиция.x, 0f, новаяПозиция.z);
            Vector3 целеваяГоризонталь = new Vector3(
                горизонтальнаяЦельМиниигры.x, 0f, горизонтальнаяЦельМиниигры.z);
            Vector3 следующаяГоризонталь = Vector3.MoveTowards(
                текущаяГоризонталь,
                целеваяГоризонталь,
                Mathf.Max(0.1f, скоростьПритягиванияМиниигры) * Time.deltaTime);
            новаяПозиция.x = следующаяГоризонталь.x;
            новаяПозиция.z = следующаяГоризонталь.z;
        }

        if (источникВолн == null)
            источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        // Горизонтальное притягивание к берегу работает и без системы волн.
        // Отсутствие ScriptedShorelineWaves больше не блокирует движение.
        if (источникВолн == null ||
            !источникВолн.TryGetSurfaceHeight(новаяПозиция, out float высотаВоды))
        {
            скоростьПоВертикали = 0f;
            физика.position = новаяПозиция;
            return;
        }

        float целеваяВысота = высотаВоды + смещениеНадВодой;
        новаяПозиция.y = Mathf.SmoothDamp(
            физика.position.y,
            целеваяВысота,
            ref скоростьПоВертикали,
            Mathf.Max(0.03f, плавностьСледованияЗаВолной),
            Mathf.Max(0.1f, максимальнаяСкоростьСледования),
            Time.deltaTime);

        физика.position = новаяПозиция;
    }

    void Update()
    {



        

        if(удочкаСсылка.заброшено == false)
        {
            стрелка.SetActive(false);
            Слайдер.SetActive(false);
            Интерфейс.SetActive(false);
            Слайд.SetActive(false);
            Клев = false;
            КлевоеМесто = false;
            находитсяНаВоде = false;
            скоростьПоВертикали = 0f;

        }
        // Запоминаем текущее состояние
      
    }

    void OnTriggerEnter(Collider other)
    {
        if (КлевоеМесто)
            return;

        if (other.CompareTag("КлевоеМесто") && !КлевоеМесто)
        {
            // Поплавок остаётся на поверхности: вход в точку клёва не должен
            // отключать следование за волнами или подбрасывать его над водой.
            находитсяНаВоде = true;
            скоростьПоВертикали = 0f;
            КлевоеМесто = true;

            стрелка.SetActive(true);
            if (удочкаСсылка == null || !удочкаСсылка.заброшено)
                return;
            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
            // --- физика ---
            Rigidbody rb = удочкаСсылка.поплавокRb;
            if (rb != null)
            {
                if (Клев == false)
                {
                    

                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }

                if (удочкаСсылка.joint != null)
                {
                    Destroy(удочкаСсылка.joint);
                    удочкаСсылка.joint = null;
                }

                // Не смещаем поплавок вверх при входе в точку клёва.
                // Его высотой продолжает управлять ScriptedShorelineWaves.
            }

            удочкаСсылка.столкнулсяСЗемлей = true;



            ПлавноУдалить плавноУдалить = other.GetComponent<ПлавноУдалить>();
            if (плавноУдалить != null)
            {
                плавноУдалить.НачатьУдаление();
            }

            моделлер?.ОстановитьОжиданиеПоклевки();
            // ---- старт ловли ----
            моделлер?.моделлер.Подсекание();


            управление.удочка = удочкаСсылка;






            return;
        }


        if (other.CompareTag("Пол"))
        {
            находитсяНаВоде = false;
            скоростьПоВертикали = 0f;
         
            
            // --- физика ---
            Rigidbody rb = удочкаСсылка.поплавокRb;
            if (rb != null)
            {
                if(Клев == false)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;


                    rb.useGravity = false;
                    rb.isKinematic = true;
                }
             

                if (удочкаСсылка.joint != null)
                {
                    Destroy(удочкаСсылка.joint);
                    удочкаСсылка.joint = null;
                }

                Vector3 pos = rb.position;
                pos.y += 0.05f;
                удочкаСсылка.поплавокTransform.position = pos;
            }
            return;


        }

        if (other.CompareTag("Море") && !КлевоеМесто && !находитсяНаВоде && удочкаСсылка.заброшено)
        {
            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
           
            ОбработатьВходВВоду();

        }
    }



    private void ОбработатьВходВВоду()
    {
        находитсяНаВоде = true;
        скоростьПоВертикали = 0f;

        // Поверхностью поплавка управляет ScriptedShorelineWaves.
        // Удаляем Rigidbody из сторонней системы плавучести, чтобы силы не конкурировали.
        ИсключитьИзСтороннейПлавучести(удочкаСсылка != null ? удочкаСсылка.поплавокRb : this.rb);

        стрелка.SetActive(true);
        if (удочкаСсылка == null || !удочкаСсылка.заброшено)
            return;

        // --- физика ---
        Rigidbody rb = удочкаСсылка.поплавокRb;
        if (rb != null)
        {
            if (Клев == false)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Бульк", transform.position);

                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
            }

            if (удочкаСсылка.joint != null)
            {
                Destroy(удочкаСсылка.joint);
                удочкаСсылка.joint = null;
            }

            // Горизонтальная поправка уже плавно выполнена во время полёта.
            // При касании воды оставляем достигнутую позицию без дополнительного сдвига.
            выполняетсяПоправкаВПолёте = false;
            Vector3 pos = rb.position;
            pos.y += смещениеНадВодой;
            rb.position = pos;
            удочкаСсылка.поплавокTransform.position = pos;
        }
      
        удочкаСсылка.столкнулсяСЗемлей = true;
        управление.удочка = удочкаСсылка;
        // ---- старт ловли ----
        моделлер?.НачатьЛовлю();
    }

    // Удочка передаёт прогнозируемую точку приводнения и длительность полёта.
    // Долю и максимум смещения Poplavok берёт из собственных настроек Inspector.
    public void НачатьПлавнуюПоправкуВоВремяПолёта(
        Camera камераЗаброса, float длительностьПолёта, Vector3 предполагаемаяТочкаПриводнения)
    {
        номерДиагностическогоЗаброса++;
        записанПервыйШагПоправки = false;
        выполняетсяПоправкаВПолёте = false;
        времяПоправкиВПолёте = 0f;
        применённаяПоправкаВМетрах = 0f;
        целеваяПоправкаВМетрах = 0f;

        int idRigidbody = rb != null ? rb.GetInstanceID() : 0;
        bool кинематический = rb != null && rb.isKinematic;

        if (rb == null || доляПоправкиКЦентруПриПриводнении <= 0f ||
            максимумПоправкиПриПриводнении <= 0f)
        {
            Debug.LogWarning(
                $"[Poplavok][Заброс #{номерДиагностическогоЗаброса}] Поправка НЕ рассчитана. " +
                $"Rigidbody={(rb != null ? idRigidbody.ToString() : "NULL")}, " +
                $"isKinematic={кинематический}, доля={доляПоправкиКЦентруПриПриводнении:F3}, " +
                $"максимум={максимумПоправкиПриПриводнении:F3}",
                this);
            return;
        }

        if (камераЗаброса == null)
            камераЗаброса = Camera.main;
        if (камераЗаброса == null)
        {
            Debug.LogWarning(
                $"[Poplavok][Заброс #{номерДиагностическогоЗаброса}] Поправка НЕ рассчитана: камера отсутствует. " +
                $"Rigidbody={idRigidbody}, isKinematic={rb.isKinematic}",
                this);
            return;
        }

        Vector3 позицияКамеры = камераЗаброса.transform.position;
        Quaternion поворотКамеры = камераЗаброса.transform.rotation;
        вправоКамерыПриЗабросе = камераЗаброса.transform.right;

        Vector3 локальнаяПозиция = Quaternion.Inverse(поворотКамеры) *
                                   (предполагаемаяТочкаПриводнения - позицияКамеры);
        if (локальнаяПозиция.z <= 0f || вправоКамерыПриЗабросе.sqrMagnitude < 0.5f)
        {
            Debug.LogWarning(
                $"[Poplavok][Заброс #{номерДиагностическогоЗаброса}] Поправка НЕ запущена: " +
                $"точка позади камеры или некорректен её right. localX={локальнаяПозиция.x:F3}, " +
                $"localZ={локальнаяПозиция.z:F3}, Rigidbody={idRigidbody}, isKinematic={rb.isKinematic}",
                this);
            return;
        }

        целеваяПоправкаВМетрах = Mathf.Clamp(
            локальнаяПозиция.x * доляПоправкиКЦентруПриПриводнении,
            -максимумПоправкиПриПриводнении,
            максимумПоправкиПриПриводнении);

        длительностьПоправкиВПолёте = Mathf.Max(0.05f, длительностьПолёта);
        выполняетсяПоправкаВПолёте = Mathf.Abs(целеваяПоправкаВМетрах) > 0.001f;

        Debug.Log(
            $"[Poplavok][Заброс #{номерДиагностическогоЗаброса}] Расчёт поправки: " +
            $"localX={локальнаяПозиция.x:F3}, localZ={локальнаяПозиция.z:F3}, " +
            $"доля={доляПоправкиКЦентруПриПриводнении:F3}, максимум={максимумПоправкиПриПриводнении:F3}, " +
            $"цель={целеваяПоправкаВМетрах:F3} м, выполняется={выполняетсяПоправкаВПолёте}, " +
            $"Rigidbody={idRigidbody}, isKinematic={rb.isKinematic}, время={длительностьПоправкиВПолёте:F3} с",
            this);
    }

    // Постепенно наращиваем боковое смещение на протяжении всего рассчитанного полёта.
    private void ОбновитьПлавнуюПоправкуВПолёте()
    {
        if (!выполняетсяПоправкаВПолёте || rb == null || rb.isKinematic)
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
            Vector3 новаяПозиция = rb.position - вправоКамерыПриЗабросе * шагПоправки;
            rb.position = новаяПозиция;
            применённаяПоправкаВМетрах = следующаяПоправка;
        }

        if (!записанПервыйШагПоправки)
        {
            записанПервыйШагПоправки = true;
            Debug.Log(
                $"[Poplavok][Заброс #{номерДиагностическогоЗаброса}] Первый шаг коррекции: " +
                $"шаг={шагПоправки:F5} м, применён={смещениеПрименено}, " +
                $"накоплено={применённаяПоправкаВМетрах:F3} м, " +
                $"Rigidbody={(rb != null ? rb.GetInstanceID().ToString() : "NULL")}, " +
                $"isKinematic={(rb != null && rb.isKinematic)}",
                this);
        }

        if (t >= 1f)
            выполняетсяПоправкаВПолёте = false;
    }

    private void ИсключитьИзСтороннейПлавучести(Rigidbody body)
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

    public void ПрерватьАнимациюКлева()
    {
        if (корутинаКлева != null)
        {
            StopCoroutine(корутинаКлева);
            корутинаКлева = null;
        }
        выполняетсяАнимацияКлева = false;
    }

    public void УстановитьГоризонтальнуюЦельМиниигры(Vector3 позиция, float скорость)
    {
        горизонтальнаяЦельМиниигры = позиция;
        скоростьПритягиванияМиниигры = Mathf.Max(0.1f, скорость);
        естьГоризонтальнаяЦельМиниигры = true;
    }

    public void СброситьСостояниеЛовли()
    {
        ПрерватьАнимациюКлева();
        естьГоризонтальнаяЦельМиниигры = false;
        находитсяНаВоде = false;
        скоростьПоВертикали = 0f;
        выполняетсяПоправкаВПолёте = false;
        времяПоправкиВПолёте = 0f;
        применённаяПоправкаВМетрах = 0f;
        целеваяПоправкаВМетрах = 0f;
        Клев = false;
        КлевоеМесто = false;
    }

    public void СброситьГоризонтальнуюЦельМиниигры()
    {
        естьГоризонтальнаяЦельМиниигры = false;
    }

    public void ДергнутьВнизВверх(float сила = 0.2f, int колВверхВниз = 3, float интервал = 0.2f, System.Action поЗавершении = null)
    {
        if (rb == null) return;
        ПрерватьАнимациюКлева();
        корутинаКлева = StartCoroutine(КлевCoroutine(сила, колВверхВниз, интервал, поЗавершении));
    }

    private IEnumerator КлевCoroutine(float сила, int колВверхВниз, float интервал, System.Action поЗавершении)
    {
      
        выполняетсяАнимацияКлева = true;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;
        Vector3 стартPos = rb.position;

        for (int i = 0; i < колВверхВниз; i++)
        {
            // плавно вниз
            float время = 0f;
            while (время < интервал)
            {
                rb.position = Vector3.Lerp(стартPos, стартPos - Vector3.up * сила, время / интервал);
                время += Time.deltaTime;
                yield return null;
            }

            // плавно вверх
            время = 0f;
            while (время < интервал)
            {
                rb.position = Vector3.Lerp(стартPos - Vector3.up * сила, стартPos, время / интервал);
                время += Time.deltaTime;
                yield return null;
            }
        }

        rb.position = стартPos;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;
        выполняетсяАнимацияКлева = false;
        корутинаКлева = null;

        // После короткой анимации управление снова переходит к следованию за волнами.
        поЗавершении?.Invoke();
    }
    public void OnDisable()
    {
        находитсяНаВоде = false;
        выполняетсяАнимацияКлева = false;
        естьГоризонтальнаяЦельМиниигры = false;
        скоростьПоВертикали = 0f;
        Слайдер.SetActive(false);
        стрелка.SetActive(false);
        Интерфейс.SetActive(false);
        Слайд.SetActive(false);
        Клев = false;

       
            // Убираем этот объект из всех водных списков
            foreach (var water in FindObjectsOfType<WaterGravity>())
            {
                foreach (var s in water.tagSettings)
                    s.objectsInWater.Remove(GetComponent<Rigidbody>());
            }
        
    }
}