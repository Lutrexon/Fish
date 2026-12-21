using System.Collections;
using UnityEngine;

public class Удочка : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform tipPoint;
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
    private bool заряжается = false;
    public bool столкнулсяСЗемлей = false;

    [Header("UI")]
    public СлайдерМощности слайдерМощности;

    [Header("Доп. гравитация при полёте")]
    public float усилениеГравитации = 10f; // сила вниз, подбираешь под нужное падение
    private bool возвратАктивен = false;
    private Vector3 начальнаяПозицияВозврата;
    [Tooltip("Длительность плавного возврата поплавка к удочке")]
    public float времяВозвратаПоплавка = 0.5f;
    private float времяВозврата;
    private Vector3 скоростьСглаживанияПоплавка;
    [Header("Плавность спокойного поплавка")]
    [Tooltip("Время мягкого следования поплавка за кончиком удочки.")]
    public float времяСледованияПоплавка = 0.14f;
    [Tooltip("Насколько плавно поплавок успокаивается при возврате.")]
    public float плавностьВозвратаПоплавка = 0.11f;
    [Header("Поплавок")]
    public Transform hookPoint;
    public Vector3 hookOffset;

    public Пульс пульс;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool показатьОкноОбновления;
#endif




    void Start()
    {
        смещениеВверх = минимальнаяВысотаБроска;
        прогибЛески = 0f;

        if (tipPoint == null || !СоздатьИлиНайтиПоплавок())
        {
            Debug.LogError("Удочка: не назначен tipPoint, prefab поплавка или Rigidbody на поплавке.", this);
            enabled = false;
            return;
        }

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
        поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
        Vector3 target = ВычислитьИсходнуюПозициюПоплавка();
        поплавокRb.position = target;
        поплавокTransform.position = target;
        предыдущаяПозицияTip = ВычислитьИсходнуюПозициюПоплавка();
        скоростьСглаживанияПоплавка = Vector3.zero;
    }

    void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Input.GetKeyDown(KeyCode.M))
            показатьОкноОбновления = !показатьОкноОбновления;
#endif

        if (инвентарь != null && инвентарь.Стоп)
            return;


      
        // ========== СИСТЕМА ЗАРЯДА ==========
        if (!заброшено && !возвратАктивен)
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
        else if (заброшено)
        {
            // Возвращаем удочку, если нажали снова
            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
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
        if (заброшено && поплавокRb.isKinematic)
        {
            поплавокRb.isKinematic = false;
            поплавокRb.useGravity = true;
        }
    }

 

    public void Заброс()
    {
        if (tipPoint == null || !СоздатьИлиНайтиПоплавок())
        {
            Debug.LogError("Удочка: заброс отменён — не найден поплавок или Rigidbody.", this);
            return;
        }

        возвратАктивен = false;
        заряжается = false;
        столкнулсяСЗемлей = false;
        скоростьСглаживанияПоплавка = Vector3.zero;
        поплавокRb.detectCollisions = true;
        поплавокRb.isKinematic = false;
        поплавокRb.useGravity = true;
        поплавокRb.velocity = Vector3.zero;
        поплавокRb.angularVelocity = Vector3.zero;
        поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
        поплавокRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        прогибЛески = 0.2f;

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        // Не даём поплавку зацепиться за коллайдеры удочки в момент броска.
        Collider[] поплавокColliders = поплавокTransform.GetComponentsInChildren<Collider>(true);
        Collider[] удочкаColliders = GetComponentsInChildren<Collider>(true);
        foreach (Collider поплавокCollider in поплавокColliders)
        {
            if (поплавокCollider == null) continue;
            foreach (Collider удочкаCollider in удочкаColliders)
                if (удочкаCollider != null) Physics.IgnoreCollision(поплавокCollider, удочкаCollider, true);
        }

        Vector3 смещения = tipPoint.right * (смещениеВправо - смещениеВлево)
                         + tipPoint.forward * смещениеВперед + Vector3.up * смещениеВверх;
        Vector3 старт = tipPoint.position + смещения;
        поплавокRb.position = старт;
        поплавокTransform.position = старт;

        float сила01 = Mathf.InverseLerp(минимальнаяСилаБроска, Mathf.Max(минимальнаяСилаБроска + 0.01f, максимальнаяСилаБроска), текущаяСила);
        сила01 = Mathf.Clamp01(сила01);
        текущаяСила = Mathf.Lerp(минимальнаяСилаБроска, максимальнаяСилаБроска, Mathf.Pow(сила01, 1.35f));
        Vector3 взгляд = playerCamera != null ? playerCamera.transform.forward : tipPoint.forward;
        Vector3 горизонталь = Vector3.ProjectOnPlane(взгляд, Vector3.up);
        if (горизонталь.sqrMagnitude < 0.001f)
            горизонталь = Vector3.ProjectOnPlane(tipPoint.forward, Vector3.up);
        горизонталь.Normalize();
        float уголВзгляда = Mathf.Clamp(взгляд.normalized.y, -0.15f, 0.55f);
        float горизонтальнаяСкорость = Mathf.Lerp(8f, 20f, сила01);
        float минимальнаяВысотаДуги = Mathf.Max(0.6f, минимальнаяВысотаБроска);
        float максимальнаяВысотаДуги = Mathf.Max(минимальнаяВысотаДуги + 0.5f, максимальнаяВысотаБроска);
        float высотаДуги = Mathf.Lerp(минимальнаяВысотаДуги, максимальнаяВысотаДуги, сила01);
        float гравитацияПолёта = Mathf.Max(0.1f, Mathf.Abs(Physics.gravity.y) + Mathf.Max(0f, усилениеГравитации));
        float скоростьВверх = Mathf.Sqrt(2f * гравитацияПолёта * высотаДуги);
        скоростьВверх += уголВзгляда * горизонтальнаяСкорость * 0.25f;
        поплавокRb.velocity = горизонталь * горизонтальнаяСкорость + Vector3.up * Mathf.Max(0.25f, скоростьВверх);
        смещениеВверх = высотаДуги;

        // Настраиваем SpringJoint
        if (joint == null)
        {
            joint = поплавокRb.gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = tipPoint.position;
            joint.spring = жесткость;
            // Достаточное демпфирование уменьшает раскачивание лески при натяжении.
            joint.damper = Mathf.Max(демпфирование, 2f * Mathf.Sqrt(жесткость * поплавокRb.mass));
            joint.enablePreprocessing = false;
            // Короткая мёртвая зона не даёт пружине выстрелить поплавок от удочки.
            joint.minDistance = Mathf.Min(0.3f, Mathf.Max(0.05f, длинаЛески * 0.5f));
            joint.maxDistance = Mathf.Max(joint.minDistance + 0.1f, длинаЛески);
            joint.tolerance = 0.05f;
        }

        заброшено = true;
        прогибЛески = 0.2f;
        if (ЗвуковойЭфект.Instance != null)
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗабросилиУдочку", transform.position);
    }

    private bool СоздатьИлиНайтиПоплавок()
    {
        if (поплавокTransform == null)
        {
            if (поплавокPrefab == null || tipPoint == null) return false;
            GameObject obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
            поплавокTransform = obj.transform;
        }
        if (поплавокRb == null && поплавокTransform != null)
            поплавокRb = поплавокTransform.GetComponent<Rigidbody>();
        return поплавокRb != null;
    }

    Vector3 ВычислитьСкоростьДляПараболы(Vector3 start, Vector3 target, float время)
    {
        Vector3 g = Physics.gravity;
        return (target - start - 0.5f * g * (время * время)) / время;
    }

    public void Вернуть()
    {
        if (пульс != null)
            пульс.Заглушка = false;
        прогибЛески = 0f;
        заряжается = false;
        возвратАктивен = true;
        времяВозврата = 0f;
        УбратьПоплавокИзВоды();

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
            // На время возврата отключаем столкновения и триггеры, включая воду.
            поплавокRb.detectCollisions = false;
            поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
            начальнаяПозицияВозврата = поплавокRb.position;
            скоростьСглаживанияПоплавка = Vector3.zero;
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

    private void FixedUpdate()
    {
        if (joint != null && tipPoint != null)
            joint.connectedAnchor = tipPoint.position;

        if (поплавокRb == null || tipPoint == null)
            return;

        // В спокойном состоянии поплавок мягко догоняет удочку.
        // Покачивание добавляется к цели, а SmoothDamp гасит резкие изменения
        // положения кончика удочки при ходьбе и поворотах.
        if (!возвратАктивен && !заброшено)
        {
            Vector3 idleTarget = ВычислитьИсходнуюПозициюПоплавка();

            // Оцениваем движение всей целевой точки, а не только позиции кончика:
            // при поворотах удочки цель тоже перемещается из-за её ориентации.
            float скоростьЦели = (idleTarget - предыдущаяПозицияTip).magnitude /
                                  Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            предыдущаяПозицияTip = idleTarget;
            float движение01 = Mathf.InverseLerp(0.05f, 0.8f, скоростьЦели);

            // Покачивание заметно на месте и почти исчезает во время ходьбы.
            float фаза = Time.time * Mathf.Max(0.01f, скоростьПокачивания);
            Vector3 покачивание =
                tipPoint.right * (Mathf.Sin(фаза) * амплитудаПокачивания) +
                tipPoint.up * (Mathf.Sin(фаза * 0.73f) * амплитудаПокачивания * 0.45f);
            idleTarget += покачивание * (1f - движение01);

            // При ходьбе поплавок быстрее догоняет постоянно обновляемую цель,
            // а на месте двигается мягче и сохраняет лёгкое покачивание.
            float smoothTime = Mathf.Lerp(0.12f, 0.055f, движение01);
            Vector3 nextPosition = Vector3.SmoothDamp(
                поплавокRb.position,
                idleTarget,
                ref скоростьСглаживанияПоплавка,
                smoothTime,
                Mathf.Infinity,
                Time.fixedDeltaTime
            );
            поплавокRb.MovePosition(nextPosition);
            return;
        }

        if (!возвратАктивен)
            return;

        Vector3 target = ВычислитьИсходнуюПозициюПоплавка();

        // Возврат использует ту же плавную систему сглаживания, что и спокойное
        // следование. Цель пересчитывается каждый FixedUpdate, поэтому удочка
        // может двигаться во время возврата без скачков траектории.
        времяВозврата += Time.fixedDeltaTime;
        // Возврат быстрее обычного следования; Clamp учитывает и старые значения из Inspector.
        float smoothTimeВозврата = Mathf.Clamp(плавностьВозвратаПоплавка, 0.09f, 0.12f);
        Vector3 returnNextPosition = Vector3.SmoothDamp(
            поплавокRb.position,
            target,
            ref скоростьСглаживанияПоплавка,
            smoothTimeВозврата,
            Mathf.Infinity,
            Time.fixedDeltaTime
        );

        поплавокRb.MovePosition(returnNextPosition);

        // Завершаем возврат по расстоянию, а не по скорости сглаживания:
        // иначе Rigidbody может бесконечно оставаться в режиме возврата и блокировать новый заброс.
        bool почтиНаМесте = (target - returnNextPosition).sqrMagnitude <= 0.0025f;
        bool прошлоМинимальноеВремя = времяВозврата >= 0.12f;
        bool истёкАварийныйЛимит = времяВозврата >= 2f;

        if ((почтиНаМесте && прошлоМинимальноеВремя) || истёкАварийныйЛимит)
        {
            поплавокRb.position = target;
            поплавокTransform.position = target;
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            скоростьСглаживанияПоплавка = Vector3.zero;
            поплавокRb.detectCollisions = true;
            поплавокRb.isKinematic = true;
            поплавокRb.useGravity = false;
            возвратАктивен = false;
            времяВозврата = 0f;
        }
    }

    private Vector3 ВычислитьИсходнуюПозициюПоплавка()
    {
        return tipPoint.position
             - tipPoint.forward * минимальнаяДлинаЛески
             - tipPoint.right * смещениеВлево
             + tipPoint.right * смещениеВправо
             + Vector3.up * минимальнаяВысотаБроска
             + tipPoint.forward * смещениеВперед;
    }

    private void УбратьПоплавокИзВоды()
    {
        if (поплавокRb == null)
            return;

        WaterGravity[] воды = FindObjectsOfType<WaterGravity>();
        foreach (WaterGravity вода in воды)
        {
            if (вода == null || вода.tagSettings == null)
                continue;

            foreach (FloatTagSettings настройки in вода.tagSettings)
                if (настройки != null)
                    настройки.objectsInWater.Remove(поплавокRb);
        }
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnGUI()
    {
        if (!показатьОкноОбновления) return;
        Rect область = new Rect(Screen.width - 410f, 18f, 392f, 116f);
        GUI.Box(область, GUIContent.none);
        GUILayout.BeginArea(new Rect(область.x + 14f, область.y + 10f, область.width - 28f, область.height - 20f));
        GUILayout.Label("ОБНОВЛЕНИЕ ДЛЯ РАЗРАБОТЧИКА");
        GUILayout.Label("Заброс поплавка переработан: стабильная дуга,\nзащита от застревания на удочке и леска без рывков.");
        GUILayout.Label("M — скрыть это сообщение");
        GUILayout.EndArea();
    }
#endif

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
            столкнулсяСЗемлей = true;
    }

    void OnEnable()
    {прогибЛески = 0f;
        анимация.animator.Play(анимация.имяАнимацииСтойки);
        // Активируем поплавок
        if (поплавокTransform != null)
        {
            поплавокTransform.gameObject.SetActive(true);
           
        }
    }
    void OnDisable()
    {
        // Деактивируем поплавок, если он есть
        if (поплавокTransform != null)
        {
            поплавокTransform.gameObject.SetActive(false);
        }

    }

    void СброситьДоДефолтных()
    {
        // Сбрасываем параметры броска
        текущаяСила = минимальнаяСилаБроска;
        заброшено = false;
        заряжается = false;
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
