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
        // Плавное возвращение поплавка
        if (!заброшено && !возвратАктивен)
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
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            // На время возврата отключаем столкновения и триггеры, включая воду.
            поплавокRb.detectCollisions = false;
            поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
            начальнаяПозицияВозврата = поплавокRb.position;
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

        if (!возвратАктивен || поплавокRb == null || tipPoint == null)
            return;

        Vector3 target = tipPoint.position
                  - tipPoint.forward * минимальнаяДлинаЛески
                  - tipPoint.right * смещениеВлево
                  + tipPoint.right * смещениеВправо
                  + Vector3.up * смещениеВверх
                  + tipPoint.forward * смещениеВперед;

        // Возвращаем поплавок ровно за заданное время, без физики воды
        // и без затухающего хвоста SmoothDamp.
        времяВозврата += Time.fixedDeltaTime;
        float длительность = Mathf.Max(0.01f, времяВозвратаПоплавка);
        float t = Mathf.Clamp01(времяВозврата / длительность);
        float плавныйT = t * t * (3f - 2f * t); // SmoothStep: мягкое начало и окончание
        Vector3 nextPosition = Vector3.Lerp(начальнаяПозицияВозврата, target, плавныйT);

        поплавокRb.MovePosition(nextPosition);

        if (t >= 1f)
        {
            поплавокRb.position = target;
            поплавокTransform.position = target;
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.detectCollisions = true;
            возвратАктивен = false;
            времяВозврата = 0f;
        }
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
