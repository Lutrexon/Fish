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
    



    [Header("Высота броска по силе")]
    public float минимальнаяВысотаБроска = 1f; // при минимальной силе
    public float максимальнаяВысотаБроска = 5f; // при максимальной силе
    private float целевоеСмещениеВверх; // высота, вычисленная по силе броска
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
    public float усилениеГравитации = 10f; // сила вниз, подбираешь под нужное падение
    public bool возвратАктивен = false;
    [Header("Поплавок")]
    public Transform hookPoint;
    public Vector3 hookOffset;

    public Пульс пульс;




    void Start()
    {
        смещениеВверх = минимальнаяВысотаБроска;
        прогибЛески = 0f;

        var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
        поплавокTransform = obj.transform;
        поплавокRb = obj.GetComponent<Rigidbody>();
        поплавок = obj.GetComponent<Poplavok>();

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
        Vector3 target = tipPoint.position
                  - tipPoint.forward * минимальнаяДлинаЛески
                  - tipPoint.right * смещениеВлево
                  + tipPoint.right * смещениеВправо
                  + Vector3.up * смещениеВверх
                  + tipPoint.forward * смещениеВперед;

        предыдущаяПозицияTip = tipPoint.position;
    }

    void Update()
    {
      

        if (joint != null)
            joint.connectedAnchor = tipPoint.position;

        // Автоматический возврат выполняется даже при заблокированном инвентаре:
        // блокировка нужна, чтобы игрок не мог отменить завершение или сменить слот.
        if (возвратАктивен && поплавокTransform != null)
        {
            Vector3 target = ПолучитьПозициюВозврата();
            поплавокTransform.position = Vector3.MoveTowards(
                поплавокTransform.position,
                target,
                Mathf.Max(0.1f, скоростьАвтоматическогоВозврата) * Time.deltaTime);

            ОбновитьЛеску();

            if (Vector3.Distance(поплавокTransform.position, target) <= 0.025f)
            {
                поплавокTransform.position = target;
                возвратАктивен = false;
            }
            return;
        }

        if (инвентарь != null && инвентарь.Стоп)
        {
            ОбновитьЛеску();
            return;
        }
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
        {
            var менеджер = FindObjectOfType<УправлениеПоплавком>();

            Debug.Log(
                "[ПРОВЕРКА СМАТЫВАНИЯ] " +
                "заброшено=" + заброшено +
                " | возвратАктивен=" + возвратАктивен +
                " | заряжается=" + заряжается +
                " | БлокироватьРучнойВозврат=" +
                (менеджер != null ? менеджер.БлокироватьРучнойВозврат.ToString() : "МЕНЕДЖЕР NULL") +
                " | " +
                (менеджер != null ? менеджер.ПолучитьДиагностикуСостояния() : "")
            );
        }
        // ========== СИСТЕМА ЗАРЯДА ==========
        if (!заброшено)
        {

            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = true;
                текущаяСила = минимальнаяСилаБроска;
            }

            if (заряжается && Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                текущаяСила += скоростьНарастанияСилы * Time.deltaTime;
                текущаяСила = Mathf.Clamp(текущаяСила, минимальнаяСилаБроска, максимальнаяСилаБроска);

                // Вычисляем целевую высоту
                float t = (текущаяСила - минимальнаяСилаБроска) / (максимальнаяСилаБроска - минимальнаяСилаБроска);
                целевоеСмещениеВверх = Mathf.Lerp(минимальнаяВысотаБроска, максимальнаяВысотаБроска, t);
            }

            if (заряжается && Input.GetKeyUp(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = false;
                StartCoroutine(анимация.ЗабросСЗадержкой());
            }
        }
        else
        {
            // Возвращаем удочку, если нажали снова
            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();
                if (менеджерЛовли != null && менеджерЛовли.БлокироватьРучнойВозврат)
                    return;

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
        if (заброшено && поплавокRb != null && !поплавокRb.isKinematic)
        {
            поплавокRb.AddForce(Vector3.down * усилениеГравитации, ForceMode.Acceleration);
        }
        // Плавное возвращение поплавка
        if (!заброшено)
            СледоватьЗаУдочкой();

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

 

    public void Заброс()
    {

        возвратАктивен = false;
        поплавокRb.isKinematic = false;
        поплавокRb.useGravity = true;

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗабросилиУдочку", transform.position);
        прогибЛески = 0.2f;
       
        if (поплавокRb == null)
        {
            var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
            поплавокTransform = obj.transform;
            поплавокRb = obj.GetComponent<Rigidbody>();
        }

        поплавокRb.isKinematic = false;
        поплавокRb.useGravity = true;

        // Начальная позиция поплавка
        Vector3 старт = tipPoint.position + Vector3.up * (высотаБроска + смещениеВверх);

        // Направление броска (камера или tipPoint)
        Vector3 направление = (playerCamera != null ? playerCamera.transform.forward : tipPoint.forward).normalized;

        // Проекция на XZ для ориентации в горизонтальной плоскости
        Vector3 направлениеXZ = new Vector3(направление.x, 0f, направление.z).normalized;



        Vector3 rightOffset = tipPoint.right * (смещениеВправо - смещениеВлево);
        Vector3 forwardOffset = tipPoint.forward * смещениеВперед;
        Vector3 upOffset = Vector3.up * смещениеВверх;




        // --- НОВОЕ: понижаем силу броска нелинейно ---
        float норм = Mathf.InverseLerp(минимальнаяСилаБроска, максимальнаяСилаБроска, текущаяСила);

        // Игровая магия: квадратичная зависимость
        float пониженнаяНорма = Mathf.Pow(норм, 1.8f);

        // Итоговая пониженная сила
        float финальнаяСила = Mathf.Lerp(минимальнаяСилаБроска, максимальнаяСилаБроска, пониженнаяНорма);

        // Подменяем силу только тут, остальной код не ломаем
        текущаяСила = финальнаяСила;


        Vector3 цель = старт + направление * текущаяСила + rightOffset + forwardOffset + upOffset;

        float вертикальныйБуст = Mathf.Lerp(1f, 3f, (текущаяСила - минимальнаяСилаБроска) / (максимальнаяСилаБроска - минимальнаяСилаБроска));

        Vector3 force = playerCamera.transform.forward * текущаяСила
                      + Vector3.up * вертикальныйБуст;

        поплавокRb.AddForce(force, ForceMode.Impulse);


        // Финальная цель с учётом вертикального смещения


        // Вычисляем скорость для параболы
        Vector3 скорость = ВычислитьСкоростьДляПараболы(старт, цель, 1f);

        // Плавное увеличение вертикальной скорости
        скорость.y = Mathf.Lerp(скорость.y, скорость.y + (целевоеСмещениеВверх - смещениеВверх) * скоростьПодъемаПоплавка, 0.5f);

        // Применяем скорость к Rigidbody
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

        смещениеВверх = целевоеСмещениеВверх;

      
        заброшено = true;
        прогибЛески = 0.2f;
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
        return tipPoint.position
             - tipPoint.forward * минимальнаяДлинаЛески
             - tipPoint.right * смещениеВлево
             + tipPoint.right * смещениеВправо
             + Vector3.up * смещениеВверх
             + tipPoint.forward * смещениеВперед;
    }

    public void Вернуть()
    {
        возвратАктивен = true;
        заряжается = false;
        if (пульс != null)
            пульс.Заглушка = false;
        прогибЛески = 0f;

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
        }

        смещениеВверх = минимальнаяВысотаБроска;
        столкнулсяСЗемлей = false;
        заброшено = false;

        // Обнуляем текущую силу
        текущаяСила = минимальнаяСилаБроска;

        // Обнуляем слайдер
        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = минимальнаяСилаБроска;
    }

    // Полный возврат к тому же состоянию, в котором поплавок находится после Start().
    // Здесь намеренно не используется прежняя корутина подплытия к берегу:
    // после завершения улова поплавок должен гарантированно оказаться у удочки.
    public void ВосстановитьНачальноеПоложениеПоплавка()
    {
        заряжается = false;
        возвратАктивен = false;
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
            поплавок = поплавокTransform.GetComponent<Poplavok>();

        Vector3 стартоваяПозиция = ПолучитьПозициюВозврата();
        поплавокTransform.position = стартоваяПозиция;
        предыдущаяПозицияTip = tipPoint.position;

        if (поплавокRb == null)
            поплавокRb = поплавокTransform.GetComponent<Rigidbody>();

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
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
        Vector3 target = tipPoint.position
                  - tipPoint.forward * минимальнаяДлинаЛески
                  - tipPoint.right * смещениеВлево
                  + tipPoint.right * смещениеВправо
                  + Vector3.up * смещениеВверх
                  + tipPoint.forward * смещениеВперед;

        Vector3 скоростьTip = (Time.deltaTime > 0f) ? (tipPoint.position - предыдущаяПозицияTip) / Time.deltaTime : Vector3.zero;
        предыдущаяПозицияTip = tipPoint.position;

        float t = Time.time * скоростьПокачивания;
        Vector3 покач = (tipPoint.right * Mathf.Sin(t) + tipPoint.up * Mathf.Cos(t * 1.3f) * 0.6f) * амплитудаПокачивания;
        Vector3 влияние = -скоростьTip * чувствительностьКДвижению * 0.1f;
        Vector3 финальная = target + покач + влияние;

        поплавокTransform.position = Vector3.Lerp(поплавокTransform.position, финальная, Time.deltaTime * плавноеСледование);
        поплавокRb.velocity *= 0.9f;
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

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            столкнулсяСЗемлей = true;
    }

    void OnBecameVisible()
{
    СброситьДоДефолтных();
}
    void OnEnable()
    {
        прогибЛески = 0f;
        if (анимация != null && анимация.animator != null)
            анимация.animator.Play(анимация.имяАнимацииСтойки);

        // Активируем поплавок
        if (поплавокTransform != null)
        {
            поплавокTransform.gameObject.SetActive(true);
           
        }
    }
    public void ЗаписатьДиагностикуСостояния(string этап)
    {
        Debug.LogError("[УДОЧКА] ВНУТРИ ЗаписатьДиагностикуСостояния!");
       
        УправлениеПоплавком менеджер = FindObjectOfType<УправлениеПоплавком>();
        StringBuilder sb = new StringBuilder(2048);
        sb.AppendLine("========== FISH / ДИАГНОСТИКА РЫБАЛКИ ==========");
        sb.AppendLine("Этап: " + этап);
        sb.AppendLine("Время: " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
        sb.AppendLine("Удочка: " + name + " | activeInHierarchy=" + gameObject.activeInHierarchy + " | enabled=" + enabled);
        sb.AppendLine("Удочка Transform: pos=" + transform.position + " rot=" + transform.eulerAngles + " scale=" + transform.lossyScale);
        sb.AppendLine("tipPoint: " + (tipPoint != null ? tipPoint.name + " pos=" + tipPoint.position + " forward=" + tipPoint.forward : "NULL"));
        sb.AppendLine("Состояние удочки: заброшено=" + заброшено + " заряжается=" + заряжается + " возвратАктивен=" + возвратАктивен + " столкнулсяСЗемлей=" + столкнулсяСЗемлей);
        sb.AppendLine("Сила: текущая=" + текущаяСила.ToString("F3") + " min=" + минимальнаяСилаБроска.ToString("F3") + " max=" + максимальнаяСилаБроска.ToString("F3") + " смещениеВверх=" + смещениеВверх.ToString("F3") + " целевоеСмещениеВверх=" + целевоеСмещениеВверх.ToString("F3"));
        sb.AppendLine("Леска: длина=" + длинаЛески.ToString("F3") + " min=" + минимальнаяДлинаЛески.ToString("F3") + " прогиб=" + прогибЛески.ToString("F3") + " точек=" + количествоТочекЛески + " LineRenderer=" + (нитка != null ? нитка.positionCount.ToString() : "NULL"));
        sb.AppendLine("Поплавок Transform: " + (поплавокTransform != null ? поплавокTransform.name + " active=" + поплавокTransform.gameObject.activeInHierarchy + " pos=" + поплавокTransform.position + " rot=" + поплавокTransform.eulerAngles : "NULL"));
        sb.AppendLine("Поплавок component: " + (поплавок != null ? поплавок.GetType().Name + " enabled=" + поплавок.enabled + " Клев=" + поплавок.Клев + " КлевоеМесто=" + поплавок.КлевоеМесто : "NULL"));
        sb.AppendLine("Поплавок Rigidbody: " + (поплавокRb != null ? "isKinematic=" + поплавокRb.isKinematic + " useGravity=" + поплавокRb.useGravity + " velocity=" + поплавокRb.velocity + " angularVelocity=" + поплавокRb.angularVelocity + " mass=" + поплавокRb.mass + " constraints=" + поплавокRb.constraints : "NULL"));

        sb.AppendLine("SpringJoint: " + (joint != null
    ? "spring=" + joint.spring
      + " damper=" + joint.damper
      + " maxDistance=" + joint.maxDistance
      + " minDistance=" + joint.minDistance
      + " connectedAnchor=" + joint.connectedAnchor
    : "NULL"));

        sb.AppendLine("SpringJoint: " + (joint != null ? "spring=" + joint.spring + " damper=" + joint.damper + " maxDistance=" + joint.maxDistance + " minDistance=" + joint.minDistance + " connectedAnchor=" + joint.connectedAnchor : "NULL"));

        sb.AppendLine("HookPoint: " + (hookPoint != null ? hookPoint.position.ToString() : "NULL") + " | Поплавская: " + (поплавская != null ? поплавская.position.ToString() : "NULL"));
        sb.AppendLine("Инвентарь удочки: " + (инвентарь != null ? "Стоп=" + инвентарь.Стоп + " enabled=" + инвентарь.enabled : "NULL"));
        sb.AppendLine("Анимация: " + (анимация != null ? "enabled=" + анимация.enabled + " animator=" + (анимация.animator != null ? анимация.animator.name : "NULL") : "NULL"));
        sb.AppendLine("УправлениеПоплавком: " + (менеджер != null ? менеджер.ПолучитьДиагностикуСостояния() : "НЕ НАЙДЕНО"));
        sb.AppendLine("========== КОНЕЦ ДИАГНОСТИКИ ==========");
        Debug.Log(sb.ToString(), this);
    }

    void OnDisable()
    {
        // Убирание удочки из активного слота считается отменой текущего заброса.
        // Сбрасываем менеджер до деактивации поплавка, чтобы следующий выбор
        // удочки не продолжал старую цель или старую мини-игру.
        УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();
        if (менеджерЛовли != null && заброшено && !менеджерЛовли.БлокироватьРучнойВозврат)
            менеджерЛовли.ОтменитьЛовлюПриУборкеУдочки();

        if (заброшено || возвратАктивен)
            СброситьДоДефолтных();

        if (поплавокTransform != null)
            поплавокTransform.gameObject.SetActive(false);
    }

    // Страховочный вариант для менеджера: если Update удочки не смог
    // завершить движение за отведённое время, фиксируем поплавок в точке возврата.
    public void ПринудительноЗавершитьВозврат()
    {
        if (поплавокTransform != null)
            поплавокTransform.position = ПолучитьПозициюВозврата();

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

        ОбновитьЛеску();
    }

    void СброситьДоДефолтных()
    {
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

            // Вернуть на позицию tipPoint
            поплавокTransform.position = tipPoint.position
                                         - tipPoint.forward * минимальнаяДлинаЛески
                                         - tipPoint.right * смещениеВлево
                                         + tipPoint.right * смещениеВправо
                                         + Vector3.up * смещениеВверх
                                         + tipPoint.forward * смещениеВперед;
        }

        // Сброс UI
        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = минимальнаяСилаБроска;

        // Анимация стоянки

    }
}