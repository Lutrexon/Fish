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

    [Header("Диагностика замирания поплавка")]
    [SerializeField, Tooltip("Включи на время проверки. В Console будет одна подробная запись в секунду.")]
    private bool вестиДиагностикуДвижения = false;
    [SerializeField, Min(0.1f), Tooltip("Интервал диагностических записей в секундах.")]
    private float интервалДиагностики = 1f;
    private float таймерДиагностики;
    private Vector3 диагностикаЦельMovePosition;
    private Vector3 диагностикаПозицияДоMovePosition;
    private Vector3 диагностикаПозицияНаПредыдущемШаге;
    private Vector3 диагностикаСмещениеЗаШаг;
    private Vector3 диагностикаОжидаемаяПозицияПослеMovePosition;
    private Vector3 диагностикаОшибкаПримененияMovePosition;
    private Vector3 диагностикаСмещениеMovePosition;
    private Vector3 диагностикаСмещениеTransformМеждуКадрами;
    private Vector3 диагностикаРасхождениеTransformRigidbody;
    private Vector3 диагностикаTransformНаПредыдущемКадре;
    private bool диагностикаЕстьОжидаемаяПозиция;
    private bool диагностикаЕстьTransformНаПредыдущемКадре;
    private bool естьПредыдущаяПозицияДляДиагностики;
    private ScriptedShorelineWaves источникВолн;
    private bool находитсяНаВоде;
    private bool выполняетсяАнимацияКлева;
    private Coroutine корутинаКлева;
    private float скоростьПоВертикали;
    private bool естьПоследняяВысотаВоды;
    private float последняяВысотаВоды;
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

        // Заброшенный поплавок всегда является отдельным мировым объектом.
        // Сохраняем его мировую позу, даже если его случайно создали с родителем.
        if (rb != null && rb.transform.parent != null)
            rb.transform.SetParent(null, true);

        // CharacterController и дополнительные коллайдеры игрока не должны
        // физически толкать Rigidbody поплавка во время броска или ловли.
        ОтключитьСтолкновенияСИгроком();
    }

    private void ОтключитьСтолкновенияСИгроком()
    {
        if (rb == null)
            return;

        GameObject игрокОбъект = GameObject.FindGameObjectWithTag("Player");
        if (игрокОбъект == null)
            return;

        Transform кореньИгрока = игрокОбъект.transform.root;
        Transform кореньПоплавка = rb.transform.root;

        if (кореньПоплавка == кореньИгрока || кореньПоплавка.IsChildOf(кореньИгрока))
            return;

        Collider[] коллайдерыИгрока = кореньИгрока.GetComponentsInChildren<Collider>(true);
        Collider[] коллайдерыПоплавка = кореньПоплавка.GetComponentsInChildren<Collider>(true);

        foreach (Collider коллайдерИгрока in коллайдерыИгрока)
        {
            if (коллайдерИгрока == null)
                continue;

            foreach (Collider коллайдерПоплавка in коллайдерыПоплавка)
            {
                if (коллайдерПоплавка == null || коллайдерПоплавка == коллайдерИгрока)
                    continue;

                Physics.IgnoreCollision(коллайдерИгрока, коллайдерПоплавка, true);
            }
        }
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
        if (вестиДиагностикуДвижения)
        {
            Rigidbody rbДляДиагностики = удочкаСсылка != null && удочкаСсылка.поплавокRb != null
                ? удочкаСсылка.поплавокRb
                : rb;

            if (rbДляДиагностики != null)
            {
                Vector3 текущаяПозицияRigidbody = rbДляДиагностики.position;

                // В начале следующего физического шага проверяем, дошёл ли Rigidbody
                // до цели MovePosition, отправленной на предыдущем шаге.
                if (диагностикаЕстьОжидаемаяПозиция)
                {
                    диагностикаОшибкаПримененияMovePosition =
                        текущаяПозицияRigidbody - диагностикаОжидаемаяПозицияПослеMovePosition;
                }

                if (естьПредыдущаяПозицияДляДиагностики)
                    диагностикаСмещениеЗаШаг = текущаяПозицияRigidbody - диагностикаПозицияНаПредыдущемШаге;
                else
                    естьПредыдущаяПозицияДляДиагностики = true;

                диагностикаПозицияНаПредыдущемШаге = текущаяПозицияRigidbody;
                диагностикаРасхождениеTransformRigidbody =
                    rbДляДиагностики.transform.position - текущаяПозицияRigidbody;
            }
        }

        // И поправка полёта, и следование за водой изменяют Rigidbody.
        // Поэтому обе операции выполняются в одном физическом цикле:
        // LateUpdate и движение CharacterController не должны конкурировать
        // с физическим состоянием поплавка.
        ОбновитьПлавнуюПоправкуВПолёте();
        ОбновитьПоложениеПоВолнам();
        ЗаписатьДиагностикуДвижения();
    }

    private void LateUpdate()
    {
        if (!вестиДиагностикуДвижения)
            return;

        Rigidbody физика = удочкаСсылка != null && удочкаСсылка.поплавокRb != null
            ? удочкаСсылка.поплавокRb
            : rb;

        if (физика == null)
            return;

        // Снимаем Transform после Update/LateUpdate остальных обычных компонентов.
        // Это помогает заметить смещения между физическими шагами.
        Vector3 текущаяПозицияTransform = физика.transform.position;

        if (диагностикаЕстьTransformНаПредыдущемКадре)
        {
            диагностикаСмещениеTransformМеждуКадрами =
                текущаяПозицияTransform - диагностикаTransformНаПредыдущемКадре;
        }
        else
        {
            диагностикаЕстьTransformНаПредыдущемКадре = true;
        }

        диагностикаTransformНаПредыдущемКадре = текущаяПозицияTransform;
        диагностикаРасхождениеTransformRigidbody =
            текущаяПозицияTransform - физика.position;
    }

    private static string ФорматВектораДиагностики(Vector3 значение)
    {
        return $"({значение.x:F5}, {значение.y:F5}, {значение.z:F5})";
    }

    private void ЗаписатьДиагностикуДвижения()
    {
        if (!вестиДиагностикуДвижения)
            return;

        таймерДиагностики += Time.fixedDeltaTime;
        if (таймерДиагностики < Mathf.Max(0.1f, интервалДиагностики))
            return;
        таймерДиагностики = 0f;

        Rigidbody физика = удочкаСсылка != null && удочкаСсылка.поплавокRb != null
            ? удочкаСсылка.поплавокRb
            : rb;

        if (физика == null)
        {
            Debug.LogWarning("[Poplavok Диагностика] Rigidbody поплавка отсутствует.", this);
            return;
        }

        if (источникВолн == null)
            источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        float высотаПоверхности = 0f;
        bool поверхностьНайдена = источникВолн != null &&
            источникВолн.TryGetSurfaceHeight(физика.position, out высотаПоверхности);

        Debug.Log(
            "[Poplavok Диагностика] " +
            $"time={Time.time:F2}; frame={Time.frameCount}; " +
            $"заброшено={(удочкаСсылка != null && удочкаСсылка.заброшено)}; " +
            $"находитсяНаВоде={находитсяНаВоде}; " +
            $"горизонтальнаяЦель={естьГоризонтальнаяЦельМиниигры}; " +
            $"isKinematic={физика.isKinematic}; useGravity={физика.useGravity}; " +
            $"interpolation={физика.interpolation}; " +
            $"rbPosition={ФорматВектораДиагностики(физика.position)}; " +
            $"transformPosition={ФорматВектораДиагностики(физика.transform.position)}; " +
            $"parent={(физика.transform.parent != null ? физика.transform.parent.name : "NULL")}; " +
            $"localPosition={ФорматВектораДиагностики(физика.transform.localPosition)}; rbId={физика.GetInstanceID()}; " +
            $"moveTarget={ФорматВектораДиагностики(диагностикаЦельMovePosition)}; " +
            $"beforeMove={ФорматВектораДиагностики(диагностикаПозицияДоMovePosition)}; " +
            $"requestedDelta={ФорматВектораДиагностики(диагностикаСмещениеMovePosition)}; " +
            $"expectedPositionError={ФорматВектораДиагностики(диагностикаОшибкаПримененияMovePosition)}; " +
            $"previousStepPosition={ФорматВектораДиагностики(диагностикаПозицияНаПредыдущемШаге)}; " +
            $"deltaFromPreviousStep={ФорматВектораДиагностики(диагностикаСмещениеЗаШаг)}; " +
            $"transformDeltaBetweenFrames={ФорматВектораДиагностики(диагностикаСмещениеTransformМеждуКадрами)}; " +
            $"transformMinusRigidbody={ФорматВектораДиагностики(диагностикаРасхождениеTransformRigidbody)}; " +
            $"velocity={физика.velocity}; angularVelocity={физика.angularVelocity}; " +
            $"surfaceFound={поверхностьНайдена}; " +
            $"surfaceY={(поверхностьНайдена ? высотаПоверхности.ToString("F3") : "нет")}; " +
            $"естьПоследняяВысотаВоды={естьПоследняяВысотаВоды}; " +
            $"последняяВысотаВоды={последняяВысотаВоды:F3}; " +
            $"скоростьПоВертикали={скоростьПоВертикали:F3}; " +
            $"источникВолн={(источникВолн != null ? источникВолн.name : "NULL")}",
            this);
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

        // Перемещение кинематического Rigidbody должно проходить через физический
        // шаг. Interpolate сглаживает отображение между FixedUpdate.
        if (физика.interpolation != RigidbodyInterpolation.Interpolate)
            физика.interpolation = RigidbodyInterpolation.Interpolate;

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
                Mathf.Max(0.1f, скоростьПритягиванияМиниигры) * Time.fixedDeltaTime);
            новаяПозиция.x = следующаяГоризонталь.x;
            новаяПозиция.z = следующаяГоризонталь.z;
        }

        if (источникВолн == null)
            источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        // Горизонтальное притягивание к берегу работает и без системы волн.
        // Отсутствие ScriptedShorelineWaves больше не блокирует движение.
        float высотаВоды = 0f;
        bool поверхностьНайдена = источникВолн != null &&
            источникВолн.TryGetSurfaceHeight(новаяПозиция, out высотаВоды);

        if (поверхностьНайдена)
        {
            последняяВысотаВоды = высотаВоды + смещениеНадВодой;
            естьПоследняяВысотаВоды = true;
        }
        else if (!естьПоследняяВысотаВоды)
        {
            // До первого достоверного замера не придумываем высоту воды.
            // Главное — не сбрасывать скорость сглаживания при единичном
            // пропуске выборки: это и создавало повторяющиеся рывки по Y.
            ДиагностироватьИПереместить(физика, новаяПозиция);
            return;
        }

        // Если точка на один физический кадр оказалась за границей сетки/
        // береговой маски, удерживаем последнюю известную высоту и продолжаем
        // сглаживание. Не обнуляем скорость: иначе при следующем успешном
        // замере движение начиналось заново с заметным скачком.
        float целеваяВысота = последняяВысотаВоды;
        новаяПозиция.y = Mathf.SmoothDamp(
            физика.position.y,
            целеваяВысота,
            ref скоростьПоВертикали,
            Mathf.Max(0.08f, плавностьСледованияЗаВолной),
            Mathf.Max(0.5f, максимальнаяСкоростьСледования),
            Time.fixedDeltaTime);

        ДиагностироватьИПереместить(физика, новаяПозиция);
    }

    private void ДиагностироватьИПереместить(Rigidbody физика, Vector3 новаяПозиция)
    {
        if (вестиДиагностикуДвижения)
        {
            диагностикаПозицияДоMovePosition = физика.position;
            диагностикаЦельMovePosition = новаяПозиция;
            диагностикаСмещениеMovePosition = новаяПозиция - физика.position;
            диагностикаОжидаемаяПозицияПослеMovePosition = новаяПозиция;
            диагностикаЕстьОжидаемаяПозиция = true;
        }

        физика.MovePosition(новаяПозиция);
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
            естьПоследняяВысотаВоды = false;

        }
        // Запоминаем текущее состояние
      
    }

    void OnTriggerEnter(Collider other)
    {
        if (вестиДиагностикуДвижения && other != null)
            Debug.Log($"[Poplavok Диагностика] OnTriggerEnter: {other.name}, tag={other.tag}, находитсяНаВоде={находитсяНаВоде}, заброшено={(удочкаСсылка != null && удочкаСсылка.заброшено)}", this);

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
            // До заброса это всё ещё подвешенный у удочки поплавок:
            // контакт его триггера с землёй не должен останавливать его состояние.
            if (удочкаСсылка == null || !удочкаСсылка.заброшено)
                return;

            находитсяНаВоде = false;
            удочкаСсылка.столкнулсяСЗемлей = true;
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
        естьПоследняяВысотаВоды = false;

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
         
            return;
        }

        целеваяПоправкаВМетрах = Mathf.Clamp(
            локальнаяПозиция.x * доляПоправкиКЦентруПриПриводнении,
            -максимумПоправкиПриПриводнении,
            максимумПоправкиПриПриводнении);

        длительностьПоправкиВПолёте = Mathf.Max(0.05f, длительностьПолёта);
        выполняетсяПоправкаВПолёте = Mathf.Abs(целеваяПоправкаВМетрах) > 0.001f;

       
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