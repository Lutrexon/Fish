using System.Collections;
using System.Text;
using UnityEngine;

public class Удочка : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform tipPoint;
    [Header("Источник выброса добычи (объект удочки, не поплавок)")]
    public Transform точкаВыбросаДобычи;
    public GameObject поплавокPrefab;
    public LineRenderer нитка;
    public Camera playerCamera;
    public Poplavok поплавок;
    public GameObject сам;
    public УдочкаАнимация анимация;
    public СтопДляИнвентаря инвентарь;
    public СкриптДляНажатияНаКлавиши скрипт;
    [Header("Дочерний объект поплавка")]
    public Transform поплавская;

    [Header("Настройки броска")]
    public float минимальнаяСилаБроска = 5f;
    public float максимальнаяСилаБроска = 25f;
    public float скоростьНарастанияСилы = 10f;
    



    [Header("Высота и дальность броска по силе")]
    public float минимальнаяВысотаБроска = 2f; // высота поплавка в обычном положении у удочки
    public float минимальнаяВысотаДугиЗаброса = 1f; // минимальная высота полёта при коротком нажатии
    public float максимальнаяВысотаБроска = 5f; // максимальная высота полёта при полном заряде
    public float минимальнаяДистанцияЗаброса = 8f; // базовая дальность короткого нажатия
    [Range(1f, 2f)]
    public float плавностьНабораМощности = 1f; // 1 = линейный рост, больше 1 = более плавный старт
    private float целевоеСмещениеВверх; // высота дуги, вычисленная по мощности
    private float мощностьТекущегоПолёта; // 0..1, фиксируется в момент заброса
    public float скоростьПодъемаПоплавка = 5f; // насколько быстро поплавок поднимается при броске

    [Header("Длина лески")]
    public float длинаЛески = 5f;
    public float минимальнаяДлинаЛески = 1.5f;
    public float скоростьСматывания = 2f;

    [Header("Автоматический возврат поплавка")]
    public float скоростьАвтоматическогоВозврата = 8f;

    [Header("Физика лески")]
    public float жесткость = 40f;
    public float демпфирование = 6f;
    public float плавноеСледование = 10f;

    [Header("Поплавок")]
    public Rigidbody поплавокRb;
    public Transform поплавокTransform;
    public SpringJoint joint;
    public bool заброшено;
    private int диагностическийНомерЗабросаУдочки;



    [Header("Задержка броска")]
    public float задержкаБроска = 0.5f;

    [Header("Параметры лески")]
    public int количествоТочекЛески = 10;
    public float прогибЛески = 0.2f;

    [Header("Физика покачивания")]
    public float амплитудаПокачивания = 0.1f;
    public float скоростьПокачивания = 2f;
    public float чувствительностьКДвижению = 0.5f;
    private Vector3 предыдущаяПозицияTip;
    private Vector3 сглаженнаяСкоростьTip;

    // Данные движения используются только для покачивания поплавка до заброса.
    private PlayerMovment игрокДвижение;
    private float плавныйПереходБега;

    [Header("Инерция поплавка при прыжке")]
    [Min(0f)] public float чувствительностьКПрыжку = 0.035f;
    [Min(0f)] public float максимумСмещенияПриПрыжке = 0.22f;
    [Min(0f)] public float силаОтскокаПриПриземлении = 1.6f;
    [Min(0.1f)] public float жесткостьИнерцииПрыжка = 55f;
    [Min(0f)] public float демпфированиеИнерцииПрыжка = 10f;

    [Header("Отставание поплавка при движении")]
    [Min(0f)] public float смещениеПоплавкаПриХодьбе = 0.08f;
    [Min(0f)] public float смещениеПоплавкаПриБеге = 0.16f;
    [Min(0.01f)] public float плавностьОтставанияПриДвижении = 0.18f;

    [Header("Инерция поплавка от поворота камеры")]
    [Min(0f)] public float максимальноеСмещениеОтПоворотаКамеры = 0.06f;
    [Min(0f)] public float чувствительностьКПоворотуКамеры = 0.0012f;
    [Min(0.01f)] public float плавностьИнерцииОтПоворотаКамеры = 0.14f;

    private Vector3 смещениеПоплавкаОтПоворотаКамеры;
    private Vector3 скоростьСмещенияОтПоворотаКамеры;
    private float предыдущийYawКамеры;
    private bool yawКамерыИнициализирован;

    private Vector3 смещениеПоплавкаОтДвижения;
    private Vector3 скоростьСмещенияПоплавкаОтДвижения;

    private float смещениеПоплавкаОтПрыжка;
    private float скоростьИнерцииПоплавка;
    private bool предыдущееСостояниеНаЗемле = true;

    private Vector3 позицияНачалаВозврата;
    private Vector3 смещениеВозвратаВЛокальныхКоординатахTip;
    private float времяТекущегоВозврата;
    private const float ДлительностьПлавногоВозврата = 0.45f;

    [Header("Диагностика застывания поплавка")]
    public bool включитьДиагностикуЗастывания = true;
    [Min(0.05f)] public float времяДоОтчетаОЗастывании = 3f;
    [Min(0.01f)] public float радиусДопустимогоКолебанияПоплавка = 0.18f;
    [Min(0.1f)] public float радиусПоискаОбъектовРядомСПоплавком = 2.5f;

    private float таймерНаблюденияПоплавка;
    private Vector3 центрНаблюденияПоплавка;
    private Vector3 минимумПозицииПоплавка;
    private Vector3 максимумПозицииПоплавка;
    private int количествоЗамеровПоплавка;
    private float максимальноеОтклонениеВТекущемОкне;
    private bool диагностикаЗабросаАктивна;
    private bool отчетОЗастыванииУжеВыведен;



    [Header("Доп. смещения")]
    public float смещениеВлево = 0.3f;       // по X влево
    public float смещениеВправо = 0f;        // по X вправо
    public float смещениеВверх = 0f;         // по Y
    public float смещениеВперед = 0f;
    public float высотаБроска = 5f;

    public float текущаяСила;
    public bool заряжается = false;
    public bool столкнулсяСЗемлей = false;

    [Header("UI")]
    public СлайдерМощности слайдерМощности;

    [Header("Доп. гравитация при полёте")]
    public float усилениеГравитации = 10f; // максимальное дополнительное ускорение вниз
    [Range(0f, 1f)]
    public float минимальнаяДоляУсиленияГравитации = 0.35f; // доля максимального усиления даже при коротком нажатии
    public bool возвратАктивен = false;
    [Header("Поплавок")]
    public Transform hookPoint;
    public Vector3 hookOffset;

    public Пульс пульс;




    void Start()
    {
        игрокДвижение = playerCamera != null
            ? playerCamera.GetComponentInParent<PlayerMovment>()
            : null;

        if (игрокДвижение == null)
            игрокДвижение = FindObjectOfType<PlayerMovment>();

        if (игрокДвижение != null)
            предыдущееСостояниеНаЗемле = игрокДвижение.isGrounded;

        смещениеВверх = минимальнаяВысотаБроска;
        прогибЛески = 0f;

        var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
        поплавокTransform = obj.transform;
        поплавокRb = obj.GetComponent<Rigidbody>();
        поплавок = obj.GetComponentInChildren<Poplavok>(true);

        // Poplavok создаётся без родителя, поэтому Awake не может надёжно
        // определить владельца. Передаём ему точные ссылки сразу после Instantiate.
        if (поплавок != null && поплавокRb != null)
            поплавок.Инициализировать(this, поплавокRb);

        // Если хочешь, можно создать пустой хукпоинт вручную, если нет в префабе
        if (hookPoint == null)
        {
            hookPoint = new GameObject("HookPoint").transform;
            hookPoint.parent = поплавокTransform;
        }

        // Применяем смещение из инспектора
        hookPoint.localPosition = hookOffset;

        поплавская = поплавокTransform.Find("Поплавская");

      






        // ЛОВИМ Poplavok С ПРЕФАБА


        поплавокRb.isKinematic = true;
        поплавокRb.useGravity = false;
        поплавокRb.interpolation = RigidbodyInterpolation.None;
        Vector3 target = tipPoint.position
                  - tipPoint.forward * минимальнаяДлинаЛески
                  - tipPoint.right * смещениеВлево
                  + tipPoint.right * смещениеВправо
                  + Vector3.up * смещениеВверх
                  + tipPoint.forward * смещениеВперед;

        // Сразу размещаем кинематический поплавок у кончика удочки.
        // Не ждём первого LateUpdate и не оставляем его в стартовой точке Instantiate.
        поплавокRb.position = target;
        поплавокTransform.position = target;

        // В состоянии покоя поплавок следует за игроком как дочерний объект камеры.
        // При забросе он будет отвязан и продолжит движение независимо от игрока.
        ПрикрепитьПоплавокККамере();

        предыдущаяПозицияTip = tipPoint.position;
        сглаженнаяСкоростьTip = Vector3.zero;
        СброситьИнерциюОтПоворотаКамеры();
    }

    void FixedUpdate()
    {
        // Дополнительная гравитация включается только после вершины дуги.
        // Чем выше была набрана мощность/высота, тем сильнее ускорение при падении.
        if (заброшено && поплавокRb != null && !поплавокRb.isKinematic && поплавокRb.velocity.y < 0f)
        {
            float доляУсиления = Mathf.Lerp(
                минимальнаяДоляУсиленияГравитации,
                1f,
                мощностьТекущегоПолёта);
            float усилениеНаСпуске = усилениеГравитации * доляУсиления;
            поплавокRb.AddForce(Vector3.down * усилениеНаСпуске, ForceMode.Acceleration);
        }

    }

    void Update()
    {
      

        // После заброса точка крепления лески фиксируется в момент создания SpringJoint.
        // Нельзя каждый кадр переносить connectedAnchor за tipPoint: тогда движение
        // игрока/удочки физически тянет поплавок и меняет его траекторию.

        // Автоматический возврат выполняется даже при заблокированном инвентаре:
        // блокировка нужна, чтобы игрок не мог отменить завершение или сменить слот.
        if (возвратАктивен && поплавокTransform != null)
        {
            // Перемещение выполняется в LateUpdate после обновления Animator.
            ОбновитьЛеску();
            return;
        }

        if (инвентарь != null && инвентарь.Стоп)
        {
            ОбновитьЛеску();
            return;
        }
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
        {
           
        }
        // ========== СИСТЕМА ЗАРЯДА ==========
        if (!заброшено)
        {

            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = true;
                текущаяСила = минимальнаяСилаБроска;
                целевоеСмещениеВверх = минимальнаяВысотаДугиЗаброса;
                смещениеВверх = минимальнаяВысотаБроска;
            }

            if (заряжается && Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                текущаяСила += скоростьНарастанияСилы * Time.deltaTime;
                текущаяСила = Mathf.Clamp(текущаяСила, минимальнаяСилаБроска, максимальнаяСилаБроска);

                // Вычисляем целевую высоту
                float t = Mathf.InverseLerp(минимальнаяСилаБроска, максимальнаяСилаБроска, текущаяСила);
                целевоеСмещениеВверх = Mathf.Lerp(минимальнаяВысотаДугиЗаброса, максимальнаяВысотаБроска, t);
            }

            if (заряжается && Input.GetKeyUp(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = false;
                float t = Mathf.InverseLerp(минимальнаяСилаБроска, максимальнаяСилаБроска, текущаяСила);
                целевоеСмещениеВверх = Mathf.Lerp(минимальнаяВысотаДугиЗаброса, максимальнаяВысотаБроска, t);
              
                StartCoroutine(анимация.ЗабросСЗадержкой());
            }
        }
        else
        {
            // Возвращаем удочку, если нажали снова
            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();

                // Ручное сматывание во время подплытия отменяет незавершённый
                // цикл и очищает его, прежде чем поплавок вернётся к удочке.
                // Ручное сворачивание до завершения ловли — это отмена
                // текущего заброса, а не успешное завершение поимки.
                if (менеджерЛовли != null)
                    менеджерЛовли.ОтменитьЛовлюПриРучномВозврате();

                if (анимация != null)
                    анимация.Стойка();

                Вернуть();
            }
        }

        // Визуализация лески
        ОбновитьЛеску();

        if (столкнулсяСЗемлей)
        {
            ОбновитьПростуюЛеску();
            return;
        }
        // Положение поплавка у кончика удочки обновляется в LateUpdate,
        // когда Animator уже выставил окончательную позу tipPoint.

        // Регулировка длины лески колёсиком
        if (заброшено && joint != null)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                длинаЛески -= scroll * скоростьСматывания;
                длинаЛески = Mathf.Clamp(длинаЛески, минимальнаяДлинаЛески, 10f);
                joint.maxDistance = длинаЛески;
            }
        }
    }

 

    private void LateUpdate()
    {
        if (tipPoint == null || поплавокTransform == null)
            return;

        if (возвратАктивен)
        {
            // Цель хранится как локальное смещение от tipPoint: поплавок приходит
            // не к самому кончику, а в штатную точку покоя со всеми Inspector-смещениями.
            Vector3 target = tipPoint.TransformPoint(смещениеВозвратаВЛокальныхКоординатахTip);

            времяТекущегоВозврата += Time.deltaTime;
            float t = Mathf.Clamp01(времяТекущегоВозврата / ДлительностьПлавногоВозврата);
            // SmoothStep даёт плавный разгон и мягкую остановку без долгого хвоста SmoothDamp.
            float плавныйT = t * t * (3f - 2f * t);
            Vector3 next = Vector3.Lerp(позицияНачалаВозврата, target, плавныйT);

            УстановитьПозициюКинематическогоПоплавка(next);

            if (t >= 1f)
            {
                // Последний кадр всегда точно ставит поплавок в рассчитанную точку покоя.
                УстановитьПозициюКинематическогоПоплавка(target);
                возвратАктивен = false;
                предыдущаяПозицияTip = tipPoint.position;
                сглаженнаяСкоростьTip = Vector3.zero;
                СброситьИнерциюОтДвижения();
                СброситьИнерциюОтПоворотаКамеры();
                ПрикрепитьПоплавокККамере();
            }

            ОбновитьЛеску();
            return;
        }

        if (!заброшено)
        {
            // Родительская связь гарантирует следование за перемещением камеры/игрока
            // даже в кадрах, когда анимация руки ещё не обновила tipPoint.
            ПрикрепитьПоплавокККамере();
            СледоватьЗаУдочкой();
            ОбновитьЛеску();
        }
    }

    // Вызывается из Poplavok.LateUpdate: сам поплавок продолжает диагностику,
    // даже если объект/компонент удочки временно отключён.
    public void ДиагностироватьЗастываниеПоплавка(float deltaTime)
    {
        if (!включитьДиагностикуЗастывания ||
            !диагностикаЗабросаАктивна ||
            возвратАктивен ||
            поплавокTransform == null ||
            !поплавокTransform.gameObject.activeInHierarchy)
        {
            таймерНаблюденияПоплавка = 0f;
            количествоЗамеровПоплавка = 0;
            максимальноеОтклонениеВТекущемОкне = 0f;
            отчетОЗастыванииУжеВыведен = false;
            return;
        }

        if (deltaTime <= 0f)
            return;

        Vector3 position = поплавокRb != null ? поплавокRb.position : поплавокTransform.position;
        float допустимоеОтклонение = Mathf.Max(0.01f, радиусДопустимогоКолебанияПоплавка);
        float интервал = Mathf.Max(0.05f, времяДоОтчетаОЗастывании);

        if (количествоЗамеровПоплавка == 0)
        {
            центрНаблюденияПоплавка = position;
            минимумПозицииПоплавка = position;
            максимумПозицииПоплавка = position;
            максимальноеОтклонениеВТекущемОкне = 0f;
            таймерНаблюденияПоплавка = 0f;
            отчетОЗастыванииУжеВыведен = false;
        }
        else
        {
            float отклонениеОтКонтрольнойТочки =
                Vector3.Distance(центрНаблюденияПоплавка, position);

            // Пока поплавок продолжает уходить дальше заданного радиуса,
            // переносим контрольную точку на его новую позицию и начинаем
            // отсчёт заново прямо в этот кадр, не дожидаясь конца интервала.
            if (отклонениеОтКонтрольнойТочки > допустимоеОтклонение)
            {
                центрНаблюденияПоплавка = position;
                минимумПозицииПоплавка = position;
                максимумПозицииПоплавка = position;
                максимальноеОтклонениеВТекущемОкне = 0f;
                таймерНаблюденияПоплавка = 0f;
                количествоЗамеровПоплавка = 1;
                отчетОЗастыванииУжеВыведен = false;
                return;
            }
        }

        // После одного подробного отчёта ждём нового заметного перемещения.
        // Это не позволяет засыпать Console одинаковыми отчётами каждые N секунд.
        if (отчетОЗастыванииУжеВыведен)
            return;

        минимумПозицииПоплавка = Vector3.Min(минимумПозицииПоплавка, position);
        максимумПозицииПоплавка = Vector3.Max(максимумПозицииПоплавка, position);
        максимальноеОтклонениеВТекущемОкне = Mathf.Max(
            максимальноеОтклонениеВТекущемОкне,
            Vector3.Distance(центрНаблюденияПоплавка, position));

        количествоЗамеровПоплавка++;
        таймерНаблюденияПоплавка += deltaTime;

        if (таймерНаблюденияПоплавка < интервал)
            return;

        ВывестиОтчетОЗастыванииПоплавка(
            position,
            максимальноеОтклонениеВТекущемОкне);

        отчетОЗастыванииУжеВыведен = true;
    }

    private void СброситьДиагностикуЗастыванияПоплавка()
    {
        диагностикаЗабросаАктивна = false;
        таймерНаблюденияПоплавка = 0f;
        количествоЗамеровПоплавка = 0;
        максимальноеОтклонениеВТекущемОкне = 0f;
        отчетОЗастыванииУжеВыведен = false;
    }

    private void ВывестиОтчетОЗастыванииПоплавка(Vector3 position, float максимальноеОтклонение)
    {
        StringBuilder report = new StringBuilder(2048);
        report.AppendLine("[ДИАГНОСТИКА ПОПЛАВКА] Поплавок почти не менял положение в течение ")
            .Append(времяДоОтчетаОЗастывании.ToString("F1")).AppendLine(" сек.");
        report.Append("Позиция: ").Append(position.ToString("F3"))
            .Append("; диапазон X/Y/Z: ")
            .Append((максимумПозицииПоплавка - минимумПозицииПоплавка).ToString("F3"))
            .Append("; макс. отклонение от начала окна: ")
            .Append(максимальноеОтклонение.ToString("F3")).AppendLine(" м.");
        report.Append("Состояние удочки: диагностикаАктивна=").Append(диагностикаЗабросаАктивна)
            .Append(", заброшено=").Append(заброшено)
            .Append(", возвратАктивен=").Append(возвратАктивен)
            .Append(", столкнулсяСЗемлей=").Append(столкнулсяСЗемлей)
            .Append(", joint=").Append(joint != null ? joint.GetType().Name : "null")
            .Append(", длинаЛески=").Append(длинаЛески.ToString("F2")).AppendLine(".");
        report.Append("Rigidbody: ").Append(поплавокRb != null
            ? "kinematic=" + поплавокRb.isKinematic +
              ", gravity=" + поплавокRb.useGravity +
              ", velocity=" + поплавокRb.velocity.ToString("F3") +
              ", angularVelocity=" + поплавокRb.angularVelocity.ToString("F3") +
              ", interpolation=" + поплавокRb.interpolation
            : "null").AppendLine(".");
        report.Append("Transform: parent=")
            .Append(поплавокTransform.parent != null ? поплавокTransform.parent.name : "null")
            .Append(", active=").Append(поплавокTransform.gameObject.activeInHierarchy)
            .Append(", layer=").Append(LayerMask.LayerToName(поплавокTransform.gameObject.layer))
            .AppendLine(".");

        if (игрокДвижение != null)
        {
            CharacterController controller = игрокДвижение.cc;
            report.Append("Игрок: position=").Append(игрокДвижение.transform.position.ToString("F2"))
                .Append(", isRunning=").Append(игрокДвижение.isRunning)
                .Append(", isGrounded=").Append(игрокДвижение.isGrounded)
                .Append(", speedMagnitude=").Append(игрокДвижение.speedMagnitude.ToString("F2"))
                .Append(", move=").Append(игрокДвижение.move.ToString("F2"))
                .Append(", controllerVelocity=")
                .Append(controller != null ? controller.velocity.ToString("F2") : "null")
                .AppendLine(".");
        }
        else
        {
            report.AppendLine("Игрок: PlayerMovment не найден.");
        }

        Collider[] nearby = Physics.OverlapSphere(
            position,
            Mathf.Max(0.1f, радиусПоискаОбъектовРядомСПоплавком),
            ~0,
            QueryTriggerInteraction.Collide);

        report.Append("Объекты рядом (радиус ")
            .Append(радиусПоискаОбъектовРядомСПоплавком.ToString("F1"))
            .Append(" м), коллайдеров найдено: ").Append(nearby.Length).AppendLine(":");

        int limit = Mathf.Min(nearby.Length, 20);
        for (int i = 0; i < limit; i++)
        {
            Collider col = nearby[i];
            if (col == null) continue;

            Rigidbody nearbyBody = col.attachedRigidbody;
            report.Append("  - ").Append(col.name)
                .Append(" [").Append(col.GetType().Name).Append("]")
                .Append(", tag=").Append(col.tag)
                .Append(", layer=").Append(LayerMask.LayerToName(col.gameObject.layer))
                .Append(", enabled=").Append(col.enabled)
                .Append(", trigger=").Append(col.isTrigger)
                .Append(", active=").Append(col.gameObject.activeInHierarchy)
                .Append(", distance=").Append(Vector3.Distance(position, col.ClosestPoint(position)).ToString("F2"))
                .Append(", rigidbody=");

            if (nearbyBody != null)
            {
                report.Append(nearbyBody.GetType().Name)
                    .Append("(kinematic=").Append(nearbyBody.isKinematic)
                    .Append(", gravity=").Append(nearbyBody.useGravity)
                    .Append(", velocity=").Append(nearbyBody.velocity.ToString("F2")).Append(")");
            }
            else report.Append("none");

            report.Append(", components=");
            Component[] components = col.GetComponents<Component>();
            int componentLimit = Mathf.Min(components.Length, 8);
            for (int c = 0; c < componentLimit; c++)
            {
                if (components[c] == null) continue;
                if (c > 0) report.Append("/");
                report.Append(components[c].GetType().Name);
            }
            report.AppendLine();
        }

        if (nearby.Length > limit)
            report.Append("  ... ещё ").Append(nearby.Length - limit).AppendLine(" коллайдеров.");

        Debug.LogWarning(report.ToString(), this);
    }

    private Transform ПолучитьРодителяПоплавкаВПокое()
    {
        if (playerCamera != null)
            return playerCamera.transform;

        return tipPoint != null ? tipPoint.root : null;
    }

    private void ПрикрепитьПоплавокККамере()
    {
        if (поплавокTransform == null)
            return;

        Transform родитель = ПолучитьРодителяПоплавкаВПокое();
        if (родитель != null && поплавокTransform.parent != родитель)
            поплавокTransform.SetParent(родитель, true);

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            поплавокRb.interpolation = RigidbodyInterpolation.None;
        }
    }

    private void ОтсоединитьПоплавокОтКамеры()
    {
        if (поплавокTransform == null)
            return;

        // Перед физическим забросом поплавок снова становится самостоятельным
        // мировым объектом. Сначала сохраняем фактическую позицию Transform в Rigidbody.
        if (поплавокTransform.parent != null)
            поплавокTransform.SetParent(null, true);

        if (поплавокRb != null)
            поплавокRb.position = поплавокTransform.position;
    }

    private void УстановитьПозициюКинематическогоПоплавка(Vector3 position)
    {
        if (поплавокRb != null)
        {
            if (!поплавокRb.isKinematic)
            {
                поплавокRb.velocity = Vector3.zero;
                поплавокRb.angularVelocity = Vector3.zero;
                поплавокRb.useGravity = false;
                поплавокRb.isKinematic = true;
            }

            if (поплавокRb.interpolation != RigidbodyInterpolation.None)
                поплавокRb.interpolation = RigidbodyInterpolation.None;

            Transform родительВПокое = ПолучитьРодителяПоплавкаВПокое();
            bool прикрепленККамере = !заброшено && !возвратАктивен &&
                родительВПокое != null && поплавокTransform != null &&
                поплавокTransform.parent == родительВПокое;

            if (прикрепленККамере)
                поплавокTransform.position = position;
            else
                поплавокRb.position = position;
        }
        else if (поплавокTransform != null)
        {
            поплавокTransform.position = position;
        }
    }

    public void Заброс()
    {
        int диагностическийНомер = ++диагностическийНомерЗабросаУдочки;
        СброситьДиагностикуЗастыванияПоплавка();
      

        // Перед новым забросом гарантированно завершаем состояние возврата
        // и очищаем физику/состояние воды от предыдущего цикла.
        возвратАктивен = false;

        if (поплавокRb == null)
        {
            if (поплавокTransform == null)
            {
                var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
                поплавокTransform = obj.transform;
                поплавок = obj.GetComponentInChildren<Poplavok>(true);
            }

            поплавокRb = поплавокTransform.GetComponent<Rigidbody>();
        }

        if (поплавокRb == null)
        {
            Debug.LogError("[Удочка] Невозможно выполнить заброс: у поплавка отсутствует Rigidbody.", this);
            return;
        }

        if (поплавок == null)
            поплавок = поплавокTransform.GetComponentInChildren<Poplavok>(true);

        // Диагностика расположения компонентов. GetComponentInChildren используется
        // только для проверки: существующую логику выбора компонентов не меняем.
        Poplavok компонентPoplavokНаКорне = поплавокTransform != null
            ? поплавокTransform.GetComponent<Poplavok>()
            : null;
        Poplavok компонентPoplavokВнутри = поплавокTransform != null
            ? поплавокTransform.GetComponentInChildren<Poplavok>(true)
            : null;
        Rigidbody rigidbodyНаКорне = поплавокTransform != null
            ? поплавокTransform.GetComponent<Rigidbody>()
            : null;
        Rigidbody rigidbodyВнутри = поплавокTransform != null
            ? поплавокTransform.GetComponentInChildren<Rigidbody>(true)
            : null;

   

        // Отделяем поплавок от камеры до настройки столкновений и включения физики.
        ОтсоединитьПоплавокОтКамеры();

        // На каждом забросе синхронизируем ссылки: коррекция обязана менять
        // ровно тот Rigidbody, скорость и состояние которого задаёт Удочка.
        if (поплавок != null)
        {
            поплавок.Инициализировать(this, поплавокRb);
            поплавок.СброситьСостояниеЛовли();
        }

        поплавокRb.velocity = Vector3.zero;
        поплавокRb.angularVelocity = Vector3.zero;
        поплавокRb.isKinematic = false;
        поплавокRb.useGravity = true;
        поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
        столкнулсяСЗемлей = false;
        заброшено = false;

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗабросилиУдочку", transform.position);
        прогибЛески = 0.2f;

        // Начинаем бросок рядом с кончиком удочки, а не на несколько метров выше.
        // Высота полёта задаётся скоростью вверх, а не искусственным подъёмом стартовой точки.
        Vector3 старт = tipPoint.position + Vector3.up * 0.2f;
        поплавокRb.position = старт;
        поплавокTransform.position = старт;
        Physics.SyncTransforms();

        // Направление будет рассчитано ниже после определения дальности заброса.
        Vector3 направлениеXZ = Vector3.zero;

        // Мощность нормализуется один раз для этого полёта.
        float норм = Mathf.InverseLerp(минимальнаяСилаБроска, максимальнаяСилаБроска, текущаяСила);
        // Нулевая зарядка всегда даёт только минимальную дальность.
        // Максимальная дальность достигается только при полном заряде.
        мощностьТекущегоПолёта = Mathf.Pow(
            норм,
            Mathf.Max(1f, плавностьНабораМощности));

        float дистанция = Mathf.Lerp(
            минимальнаяДистанцияЗаброса,
            максимальнаяСилаБроска,
            мощностьТекущегоПолёта);
        float высотаДуги = Mathf.Lerp(
            минимальнаяВысотаДугиЗаброса,
            максимальнаяВысотаБроска,
            мощностьТекущегоПолёта);

        // Горизонтальное направление заброса берём напрямую из направления
        // взгляда камеры. Не ищем пересечение луча с окружностью дальности:
        // при коротком броске смещение камеры относительно кончика удочки
        // иначе заметно уводит поплавок в сторону.
        if (playerCamera != null)
        {
            Vector3 направлениеКамеры = playerCamera.transform.forward;
            направлениеXZ = new Vector3(направлениеКамеры.x, 0f, направлениеКамеры.z).normalized;
        }
        else
        {
            Vector3 направление = tipPoint.forward.normalized;
            направлениеXZ = new Vector3(направление.x, 0f, направление.z).normalized;
        }

        // Резервное направление, если камера смотрит почти вертикально
        // или центр экрана совпал со стартовой точкой по горизонтали.
        if (направлениеXZ.sqrMagnitude < 0.001f)
            направлениеXZ = new Vector3(playerCamera != null ? playerCamera.transform.forward.x : tipPoint.forward.x,
                                       0f,
                                       playerCamera != null ? playerCamera.transform.forward.z : tipPoint.forward.z).normalized;
        if (направлениеXZ.sqrMagnitude < 0.001f)
            направлениеXZ = Vector3.forward;

        Vector3 цель = старт + направлениеXZ * дистанция;
        цель.y = старт.y;

        float g = Mathf.Max(0.1f, Mathf.Abs(Physics.gravity.y));

        // На подъёме действует обычная гравитация, на спуске —
        // обычная плюс дополнительная. Рассчитываем время обеих частей,
        // чтобы усиленное падение не сокращало дальность броска.
        float скоростьВверх = Mathf.Sqrt(2f * g * высотаДуги);
        float времяПодъёма = скоростьВверх / g;
        float доляУсиленияГравитации = Mathf.Lerp(
            минимальнаяДоляУсиленияГравитации,
            1f,
            мощностьТекущегоПолёта);
        float дополнительнаяГравитация = усилениеГравитации * доляУсиленияГравитации;
        float gПриПадении = g + дополнительнаяГравитация;
        float времяПадения = Mathf.Sqrt(2f * высотаДуги / gПриПадении);
        float времяПолёта = Mathf.Max(0.05f, времяПодъёма + времяПадения);

        Vector3 скорость = направлениеXZ * (дистанция / времяПолёта)
                         + Vector3.up * скоростьВверх;

        // Прогнозируем точку приводнения по горизонтальной скорости и времени полёта.
        Vector3 предполагаемаяТочкаПриводнения =
            старт + new Vector3(скорость.x, 0f, скорость.z) * времяПолёта;

        // Poplavok рассчитывает поправку по собственным настройкам Inspector
        // и плавно применяет её на протяжении полёта.
        if (поплавок != null)
        {
      

            поплавок.НачатьПлавнуюПоправкуВоВремяПолёта(
                playerCamera, времяПолёта, предполагаемаяТочкаПриводнения);

          
        }
        else
        {
          
        }

        // Сразу задаём рассчитанную скорость. AddForce здесь не нужен:
        // его результат раньше всё равно перезаписывался присваиванием velocity.
        поплавокRb.velocity = скорость;

        // Настраиваем SpringJoint
        if (joint == null)
        {
            joint = поплавокRb.gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = tipPoint.position;
            joint.spring = жесткость;
            joint.damper = демпфирование;
            joint.maxDistance = длинаЛески;
            joint.minDistance = 0.3f;

        }

        // Леска должна отпускать поплавок на рассчитанную дальность броска.
        // Иначе SpringJoint ограничит даже максимальный заброс стартовой длиной лески.
        joint.maxDistance = Mathf.Max(длинаЛески, дистанция + 0.5f);

        смещениеВверх = высотаДуги;
        целевоеСмещениеВверх = высотаДуги;

      
        заброшено = true;
        диагностикаЗабросаАктивна = true;
        таймерНаблюденияПоплавка = 0f;
        количествоЗамеровПоплавка = 0;
        максимальноеОтклонениеВТекущемОкне = 0f;
        отчетОЗастыванииУжеВыведен = false;
        прогибЛески = 0.2f;

        if (включитьДиагностикуЗастывания)
        {
            Debug.Log(
                "[ДИАГНОСТИКА ПОПЛАВКА] Наблюдение запущено. Интервал=" +
                времяДоОтчетаОЗастывании.ToString("F2") + " сек., радиус колебаний=" +
                радиусДопустимогоКолебанияПоплавка.ToString("F2") + " м, радиус поиска=" +
                радиусПоискаОбъектовРядомСПоплавком.ToString("F1") + " м.",
                this);
        }
    }

    Vector3 ВычислитьСкоростьДляПараболы(Vector3 start, Vector3 target, float время)
    {
        Vector3 g = Physics.gravity;
        return (target - start - 0.5f * g * (время * время)) / время;
    }

    public Vector3 ПозицияВозвратаДляМенеджера()
    {
        return ПолучитьПозициюВозврата();
    }

    // Добыча выбрасывается из объекта удочки (который создал поплавок),
    // а не из самого поплавка. При необходимости точку можно задать в Inspector.
    public Vector3 ПолучитьПозициюИсточникаВыбросаДобычи()
    {
        Transform источник = точкаВыбросаДобычи != null ? точкаВыбросаДобычи : transform;
        return источник.position;
    }

    public Vector3 ПолучитьНаправлениеИсточникаВыбросаДобычи()
    {
        Transform источник = точкаВыбросаДобычи != null ? точкаВыбросаДобычи : transform;
        return источник.forward;
    }

    private Vector3 ПолучитьПозициюВозврата()
    {
        // Чистый расчёт позиции: этот метод вызывается из восстановления,
        // поэтому здесь нельзя повторно вызывать ВосстановитьНачальноеПоложениеПоплавка().
        return tipPoint.position
             - tipPoint.forward * минимальнаяДлинаЛески
             - tipPoint.right * смещениеВлево
             + tipPoint.right * смещениеВправо
             + Vector3.up * минимальнаяВысотаБроска
             + tipPoint.forward * смещениеВперед;
    }

    public void Вернуть()
    {
        if (возвратАктивен)
            return;

        СброситьДиагностикуЗастыванияПоплавка();

        if (поплавокTransform == null && поплавокRb != null)
            поплавокTransform = поплавокRb.transform;
        if (поплавокTransform == null)
            return;

        // Возврат начинается из фактической позиции поплавка и заканчивается
        // в исходной точке покоя относительно кончика удочки с учётом всех смещений.
        ОтсоединитьПоплавокОтКамеры();
        позицияНачалаВозврата = поплавокRb != null
            ? поплавокRb.position
            : поплавокTransform.position;
        смещениеВозвратаВЛокальныхКоординатахTip =
            tipPoint.InverseTransformPoint(ПолучитьПозициюВозврата());
        времяТекущегоВозврата = 0f;

        возвратАктивен = true;
        заряжается = false;
        заброшено = false;
        столкнулсяСЗемлей = false;
        текущаяСила = минимальнаяСилаБроска;
        смещениеВверх = минимальнаяВысотаБроска;
        прогибЛески = 0f;
        длинаЛески = Mathf.Max(минимальнаяДлинаЛески, длинаЛески);
        времяТекущегоВозврата = 0f;

        смещениеПоплавкаОтПрыжка = 0f;
        скоростьИнерцииПоплавка = 0f;
        СброситьИнерциюОтПоворотаКамеры();
        if (игрокДвижение != null)
            предыдущееСостояниеНаЗемле = игрокДвижение.isGrounded;

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (поплавокRb != null)
        {
            // Переводим в кинематический режим, не меняя позицию.
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            поплавокRb.interpolation = RigidbodyInterpolation.None;
        }

        if (поплавок == null)
            поплавок = поплавокTransform.GetComponentInChildren<Poplavok>(true);

        if (поплавок != null)
        {
            поплавок.СброситьГоризонтальнуюЦельМиниигры();
            поплавок.СброситьСостояниеЛовли();
        }

        if (пульс != null)
            пульс.Заглушка = false;

        // Обнуляем слайдер, но не переносим сам поплавок.
        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = минимальнаяСилаБроска;

        ОбновитьЛеску();
    }

    // Полный возврат к тому же состоянию, в котором поплавок находится после Start().
    // Здесь намеренно не используется прежняя корутина подплытия к берегу:
    // после завершения улова поплавок должен гарантированно оказаться у удочки.
    public void ВосстановитьНачальноеПоложениеПоплавка()
    {
        СброситьДиагностикуЗастыванияПоплавка();
        заряжается = false;
        возвратАктивен = false;
        времяТекущегоВозврата = 0f;
        заброшено = false;
        столкнулсяСЗемлей = false;
        текущаяСила = минимальнаяСилаБроска;
        смещениеВверх = минимальнаяВысотаБроска;
        прогибЛески = 0f;
        длинаЛески = Mathf.Max(минимальнаяДлинаЛески, длинаЛески);

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (поплавокTransform == null && поплавокRb != null)
            поплавокTransform = поплавокRb.transform;
        if (поплавокTransform == null)
            return;

        if (поплавок == null)
            поплавок = поплавокTransform.GetComponentInChildren<Poplavok>(true);

        Vector3 стартоваяПозиция = ПолучитьПозициюВозврата();
        предыдущаяПозицияTip = tipPoint.position;
        сглаженнаяСкоростьTip = Vector3.zero;
        смещениеПоплавкаОтПрыжка = 0f;
        скоростьИнерцииПоплавка = 0f;
        СброситьИнерциюОтПоворотаКамеры();
        СброситьИнерциюОтДвижения();
        if (игрокДвижение != null)
            предыдущееСостояниеНаЗемле = игрокДвижение.isGrounded;

        if (поплавокRb == null)
            поплавокRb = поплавокTransform.GetComponent<Rigidbody>();

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            поплавокRb.interpolation = RigidbodyInterpolation.None;
            поплавокRb.position = стартоваяПозиция;
            поплавокTransform.position = стартоваяПозиция;
        }
        else
        {
            поплавокTransform.position = стартоваяПозиция;
        }

        if (поплавок != null)
        {
            поплавок.СброситьГоризонтальнуюЦельМиниигры();
            поплавок.СброситьСостояниеЛовли();
        }

        if (пульс != null)
            пульс.Заглушка = false;

        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = минимальнаяСилаБроска;

        ОбновитьЛеску();
    }

    void СледоватьЗаУдочкой()
    {
        // Читаем tipPoint в LateUpdate: к этому моменту Animator уже обновил
        // кости удочки, поэтому поплавок не следует за позой предыдущего кадра.
        Vector3 target = tipPoint.position
                  - tipPoint.forward * минимальнаяДлинаЛески
                  - tipPoint.right * смещениеВлево
                  + tipPoint.right * смещениеВправо
                  + Vector3.up * смещениеВверх
                  + tipPoint.forward * смещениеВперед;

        // Сохраняем лёгкое визуальное покачивание и плавное следование за позой
        // руки. Камера передаёт базовое движение, а небольшое управляемое
        // отставание за перемещением игрока добавляется отдельной настройкой ниже.
        float deltaTime = Time.deltaTime;

        // При беге добавляем немного более заметную инерционную раскачку.
        // Переход сглажен и действует только пока поплавок не заброшен.
        float цельБега = игрокДвижение != null && игрокДвижение.isRunning ? 1f : 0f;
        плавныйПереходБега = Mathf.MoveTowards(
            плавныйПереходБега,
            цельБега,
            deltaTime * 4f);

        float множительАмплитуды = Mathf.Lerp(1f, 1.4f, плавныйПереходБега);
        float множительЧастоты = Mathf.Lerp(1f, 1.2f, плавныйПереходБега);
        float t = Time.time * скоростьПокачивания * множительЧастоты;

        Vector3 покач = (
            tipPoint.right * Mathf.Sin(t) +
            tipPoint.up * Mathf.Cos(t * 1.3f) * 0.6f
        ) * амплитудаПокачивания * множительАмплитуды;

        // Поплавок слегка отстаёт именно за направлением движения игрока.
        // Для обычной ходьбы используется меньшее смещение, для бега/Shift — большее.
        // Эффект работает только до заброса и только при движении по земле.
        Vector3 целевоеСмещениеОтДвижения = Vector3.zero;
        if (игрокДвижение != null &&
            игрокДвижение.isGrounded &&
            игрокДвижение.speedMagnitude > 0.1f)
        {
            Vector3 горизонтальнаяСкорость = new Vector3(
                игрокДвижение.move.x,
                0f,
                игрокДвижение.move.z);

            if (горизонтальнаяСкорость.sqrMagnitude > 0.01f)
            {
                float величинаОтставания = игрокДвижение.isRunning
                    ? смещениеПоплавкаПриБеге
                    : смещениеПоплавкаПриХодьбе;

                целевоеСмещениеОтДвижения =
                    -горизонтальнаяСкорость.normalized * величинаОтставания;
            }
        }

        смещениеПоплавкаОтДвижения = Vector3.SmoothDamp(
            смещениеПоплавкаОтДвижения,
            целевоеСмещениеОтДвижения,
            ref скоростьСмещенияПоплавкаОтДвижения,
            Mathf.Max(0.01f, плавностьОтставанияПриДвижении),
            Mathf.Infinity,
            deltaTime);

        Vector3 смещениеОтПоворотаКамеры =
            ОбновитьИнерциюОтПоворотаКамеры(deltaTime);

        Vector3 финальная = target +
                            покач +
                            смещениеПоплавкаОтДвижения +
                            смещениеОтПоворотаКамеры +
                            Vector3.up * ОбновитьИнерциюОтПрыжка(deltaTime);

        Vector3 current = поплавокTransform.position;
        Vector3 next = Vector3.Lerp(
            current,
            финальная,
            Mathf.Clamp01(deltaTime * Mathf.Max(0.1f, плавноеСледование)));

        УстановитьПозициюКинематическогоПоплавка(next);
    }

    private Vector3 ОбновитьИнерциюОтПоворотаКамеры(float deltaTime)
    {
        if (playerCamera == null || deltaTime <= 0f)
            return смещениеПоплавкаОтПоворотаКамеры;

        // Используем только горизонтальное направление взгляда:
        // наклон камеры вверх/вниз не добавляет бокового смещения.
        Vector3 направлениеКамеры = Vector3.ProjectOnPlane(
            playerCamera.transform.forward,
            Vector3.up);

        if (направлениеКамеры.sqrMagnitude < 0.0001f)
            return смещениеПоплавкаОтПоворотаКамеры;

        направлениеКамеры.Normalize();

        float текущийYaw = Mathf.Atan2(
            направлениеКамеры.x,
            направлениеКамеры.z) * Mathf.Rad2Deg;

        Vector3 вправоКамеры = Vector3.Cross(
            Vector3.up,
            направлениеКамеры).normalized;

        if (!yawКамерыИнициализирован)
        {
            предыдущийYawКамеры = текущийYaw;
            yawКамерыИнициализирован = true;
            return смещениеПоплавкаОтПоворотаКамеры;
        }

        float изменениеYaw = Mathf.DeltaAngle(предыдущийYawКамеры, текущийYaw);
        предыдущийYawКамеры = текущийYaw;

        // При повороте вправо поплавок отстаёт влево, при повороте влево — вправо.
        float скоростьПоворота = изменениеYaw / deltaTime;
        float целеваяВеличинаСмещения = Mathf.Clamp(
            скоростьПоворота * чувствительностьКПоворотуКамеры,
            -максимальноеСмещениеОтПоворотаКамеры,
            максимальноеСмещениеОтПоворотаКамеры);

        Vector3 целевоеСмещение = -вправоКамеры * целеваяВеличинаСмещения;

        смещениеПоплавкаОтПоворотаКамеры = Vector3.SmoothDamp(
            смещениеПоплавкаОтПоворотаКамеры,
            целевоеСмещение,
            ref скоростьСмещенияОтПоворотаКамеры,
            Mathf.Max(0.01f, плавностьИнерцииОтПоворотаКамеры),
            Mathf.Infinity,
            deltaTime);

        return смещениеПоплавкаОтПоворотаКамеры;
    }

    private void СброситьИнерциюОтПоворотаКамеры()
    {
        смещениеПоплавкаОтПоворотаКамеры = Vector3.zero;
        скоростьСмещенияОтПоворотаКамеры = Vector3.zero;
        yawКамерыИнициализирован = false;
    }

    private void СброситьИнерциюОтДвижения()
    {
        смещениеПоплавкаОтДвижения = Vector3.zero;
        скоростьСмещенияПоплавкаОтДвижения = Vector3.zero;
    }

    // Создаёт небольшой инерционный "хвост" при вертикальном движении игрока.
    // На подъёме поплавок немного отстаёт вниз, при падении поднимается
    // относительно удочки, а при приземлении получает короткий упругий отскок.
    // Метод вызывается только из режима до заброса.
    private float ОбновитьИнерциюОтПрыжка(float deltaTime)
    {
        if (игрокДвижение == null || deltaTime <= 0f)
            return смещениеПоплавкаОтПрыжка;

        bool наЗемле = игрокДвижение.isGrounded;
        float вертикальнаяСкоростьИгрока = игрокДвижение.move.y;

        // Резкая остановка падения при касании земли передаёт поплавку импульс вниз.
        if (наЗемле && !предыдущееСостояниеНаЗемле)
            скоростьИнерцииПоплавка -= силаОтскокаПриПриземлении;

        предыдущееСостояниеНаЗемле = наЗемле;

        // Противоположное вертикальной скорости смещение имитирует инерцию:
        // при прыжке поплавок запаздывает за удочкой, на спуске обгоняет её.
        float целевоеСмещение = наЗемле
            ? 0f
            : Mathf.Clamp(
                -вертикальнаяСкоростьИгрока * чувствительностьКПрыжку,
                -максимумСмещенияПриПрыжке,
                максимумСмещенияПриПрыжке);

        // Пружинная модель с демпфированием даёт короткий затухающий отскок.
        float ускорение = (целевоеСмещение - смещениеПоплавкаОтПрыжка) *
                          жесткостьИнерцииПрыжка -
                          скоростьИнерцииПоплавка * демпфированиеИнерцииПрыжка;

        скоростьИнерцииПоплавка += ускорение * deltaTime;
        смещениеПоплавкаОтПрыжка += скоростьИнерцииПоплавка * deltaTime;

        return смещениеПоплавкаОтПрыжка;
    }

    void ОбновитьЛеску()
    {
        if (поплавокTransform == null || нитка == null) return;

        нитка.positionCount = количествоТочекЛески;

        Vector3 start = tipPoint.position;
        Vector3 end = hookPoint != null ? hookPoint.position : поплавокTransform.position;

        for (int i = 0; i < количествоТочекЛески; i++)
        {
            float t = i / (float)(количествоТочекЛески - 1);

            // Линейная позиция
            Vector3 point = Vector3.Lerp(start, end, t);

            // Прогиб лески
            float sag = Mathf.Sin(t * Mathf.PI) * прогибЛески;

            // Прогиб происходит вниз (по -Y)
            point.y -= sag;

            нитка.SetPosition(i, point);
        }
    }

    void ОбновитьПростуюЛеску()
    {
        нитка.positionCount = 2;
        нитка.SetPosition(0, tipPoint.position);
        нитка.SetPosition(1, hookPoint != null ? hookPoint.position : поплавокTransform.position);
    }

    // Не сбрасываем состояние поплавка при попадании Renderer в кадр.
    // OnBecameVisible вызывается камерой и не должен влиять на физику рыбалки.
    void OnEnable()
    {
        прогибЛески = 0f;
        if (анимация != null && анимация.animator != null)
            анимация.animator.Play(анимация.имяАнимацииСтойки);

        // Активируем поплавок
        if (поплавокTransform != null)
        {
            поплавокTransform.gameObject.SetActive(true);

            if (!заброшено && !возвратАктивен)
                ПрикрепитьПоплавокККамере();
        }
    }
 

    void OnDisable()
    {
        УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();

        // Поплавок создан отдельно от объекта удочки. Когда игрок переключает
        // предмет во время автоматического подплытия, оставляем его активным:
        // Poplavok продолжит движение к острову даже при скрытой удочке.
        bool поплавокПродолжаетПодплытие =
            менеджерЛовли != null &&
            менеджерЛовли.ВыполняетсяПодплытиеКБерегу &&
            (
                менеджерЛовли.удочка == this ||
                (менеджерЛовли.переходник != null && менеджерЛовли.переходник.удочка == this) ||
                (поплавок != null && поплавок.удочкаСсылка == this)
            );

        if (поплавокПродолжаетПодплытие)
        {
            Debug.Log(
                "[Удочка] Удочка скрыта при переключении предмета. " +
                "Поплавок оставлен активным и продолжает подплывать к острову.",
                this);
            return;
        }

        // В остальных случаях отключение активной удочки отменяет её незавершённый заброс.
        if (менеджерЛовли != null && заброшено &&
            (менеджерЛовли.удочка == this ||
             (менеджерЛовли.переходник != null && менеджерЛовли.переходник.удочка == this)))
        {
            менеджерЛовли.ОтменитьЛовлюПриУборкеУдочки();
        }

        if (заброшено || возвратАктивен)
            СброситьДоДефолтных();

        if (поплавокTransform != null)
            поплавокTransform.gameObject.SetActive(false);
    }

    // Страховочный вариант для менеджера: если Update удочки не смог
    // завершить движение за отведённое время, фиксируем поплавок в точке возврата.
    public void ПринудительноЗавершитьВозврат()
    {
        СброситьДиагностикуЗастыванияПоплавка();
       
        Vector3 позицияВозврата = ПолучитьПозициюВозврата();
        if (поплавокTransform != null)
            поплавокTransform.position = позицияВозврата;
        if (поплавокRb != null)
            поплавокRb.position = позицияВозврата;

        возвратАктивен = false;
        заряжается = false;
        заброшено = false;
        столкнулсяСЗемлей = false;

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
        }

        СброситьИнерциюОтДвижения();
        СброситьИнерциюОтПоворотаКамеры();
        ПрикрепитьПоплавокККамере();
        ОбновитьЛеску();
    }

    void СброситьДоДефолтных()
    {
        СброситьДиагностикуЗастыванияПоплавка();
        // Сбрасываем параметры броска
        текущаяСила = минимальнаяСилаБроска;
        заброшено = false;
        заряжается = false;
        возвратАктивен = false;
        столкнулсяСЗемлей = false;
        смещениеВверх = минимальнаяВысотаБроска;
        

        // Сброс SpringJoint
        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        // Сброс поплавка
        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;

            // Вернуть на позицию tipPoint, сохранив одинаковую позу Transform и Rigidbody.
            Vector3 позиция = tipPoint.position
                              - tipPoint.forward * минимальнаяДлинаЛески
                              - tipPoint.right * смещениеВлево
                              + tipPoint.right * смещениеВправо
                              + Vector3.up * смещениеВверх
                              + tipPoint.forward * смещениеВперед;
            поплавокTransform.position = позиция;
            поплавокRb.position = позиция;
        }

        СброситьИнерциюОтДвижения();
        СброситьИнерциюОтПоворотаКамеры();
        ПрикрепитьПоплавокККамере();

        // Сброс UI
        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = минимальнаяСилаБроска;

        // Анимация стоянки

    }
}