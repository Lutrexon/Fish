using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class Волна : MonoBehaviour
{
    [HideInInspector] public Transform остров;
    [HideInInspector] public float скорость;
    [HideInInspector] public float высота;
    [HideInInspector] public bool достиглаОстрова = false;

    [Header("Точка выброса")]
    public Transform точкаВыброса;
    public СохранениеИгровыхОбъектов объектов;

    [Header("Остановка у острова")]
    [Min(0f), Tooltip("Расстояние от фактической границы суши TerrainCollider, на котором волна остановится.")]
    public float радиусОстановкиОтОстрова = 2f;
    [Min(0f), Tooltip("Сколько секунд волна ждёт после выброса предметов перед погружением.")]
    public float задержкаПередПогружением = 0.5f;

    private TerrainCollider terrainColliderОстрова;
    private TerrainData данныеТеррейна;
    private Transform transformТеррейна;
    private Vector3 точкаБерега;
    private Vector3 направлениеКБерегу;
    private bool естьЦельБерега;
    private float следующийПоискБерега;

    [Header("Бросок предметов на сушу")]
    [FormerlySerializedAs("дистанцияПараболы")]
    [Min(1f), Tooltip("Горизонтальная дальность броска от точки выброса до места приземления на острове.")]
    public float дальностьБроскаНаОстров = 8f;

    [FormerlySerializedAs("targetHeight")]
    [Min(0.5f), Tooltip("Высота дуги предмета над самой высокой точкой между выбросом и приземлением.")]
    public float высотаДугиБроска = 3.5f;

    [FormerlySerializedAs("уголРазброса")]
    [Range(0f, 35f), Tooltip("Половина угла веера. Три предмета разлетаются влево, прямо и вправо, но все цели выбираются на суше.")]
    public float уголВеераБроска = 12f;

    [Header("Тиры предметов")]
    public List<GameObject> обычные;
    public List<GameObject> серебряные;
    public List<GameObject> золотые;
    public List<GameObject> алмазные;
    public List<GameObject> ультрамарин;

    [Header("Шансы тиров (%)")]
    [Range(0f, 100f)] public float шансСеребро = 50f;
    [Range(0f, 100f)] public float шансЗолото = 20f;
    [Range(0f, 100f)] public float шансАлмаз = 4f;
    [Range(0f, 100f)] public float шансУльтра = 0.4f;

    [Header("Количество выбросов")]
    public int максимумПредметов = 3;
    private Характеристики характеристики;

    [Header("Исчезновение волны")]
    [Min(0.1f)] public float глубинаПогружения = 20f;
    [Min(0.1f)] public float скоростьПогружения = 4f;

    private bool уходит = false;
    private float targetY;
    private bool выбросУжеВыполнен = false;
    private float следующийЛогПогружения;
    private Vector3 последняяПозицияЛогаПогружения;

    [Header("Покачивание волны")]
    public float амплитудаПогружения = 0.4f;
    public float скоростьПокачивания = 2f;
    private float базоваяВысота;
    private float таймерПокачивания;
    private bool началаПокачиваться = false;

    public AudioSource sourcel;

    [Header("3D звук волны")]
    public Transform игрок;
    public float maxDistance = 30f;
    public float minDistance = 5f;
    public float maxVolume = 1f;

    private void Awake()
    {
        НайтиTerrainColliderОстрова();

        if (объектов == null)
        {
            GameObject go = GameObject.Find("Сохранение");
            if (go != null)
                объектов = go.GetComponent<СохранениеИгровыхОбъектов>();
            else
                Debug.LogError("Объект 'Сохранение' не найден в сцене!");
        }
    }

    private void Start()
    {
        базоваяВысота = высота;

        GameObject модМоре = GameObject.Find("Мод+Море");
        if (модМоре != null)
            характеристики = модМоре.GetComponent<Характеристики>();

        if (игрок == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) игрок = go.transform;
        }

        // Ищем ближайший участок суши по реальной высоте TerrainData.
        // Не используем transform.position острова: у Terrain это часто угол,
        // а не центр и не берег.
        ОбновитьЦельБерега();
    }

    public void ЗапуститьЗвукВолны(AudioClip clip)
    {
        if (sourcel == null) return;

        sourcel.clip = clip;
        sourcel.loop = true;
        sourcel.spatialBlend = 0f;
        sourcel.volume = 0f;
        sourcel.Play();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.Log("Ручной выброс предметов");
            ВыброситьПредмет();
        }

        if (уходит)
        {
            float delta = скоростьПогружения * Time.deltaTime;
            float newY = Mathf.MoveTowards(transform.position.y, targetY, delta);
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            if (Time.unscaledTime >= следующийЛогПогружения)
            {
                Vector3 смещение = transform.position - последняяПозицияЛогаПогружения;
                Debug.Log($"[Волна-ДИАГНОСТИКА][Погружение] позиция={transform.position}; цельY={targetY:F3}; скорость={скоростьПогружения:F3}; deltaTime={Time.deltaTime:F4}; unscaledDeltaTime={Time.unscaledDeltaTime:F4}; timeScale={Time.timeScale:F3}; шагY={delta:F4}; смещениеСПредыдущегоЛога={смещение}; достиглаЦели={(Mathf.Abs(newY - targetY) < 0.01f)}", this);
                последняяПозицияЛогаПогружения = transform.position;
                следующийЛогПогружения = Time.unscaledTime + 0.5f;
            }

            if (Mathf.Abs(newY - targetY) < 0.01f)
            {
                Debug.Log($"[Волна-ДИАГНОСТИКА][Погружение] Достигла цели. Финальная позиция={transform.position}", this);
                Destroy(gameObject);
            }

            return;
        }

        if (достиглаОстрова)
            return;

        if (!естьЦельБерега && Time.time >= следующийПоискБерега)
        {
            следующийПоискБерега = Time.time + 1f;
            ОбновитьЦельБерега();
        }

        // Если рельеф не найден, безопаснее остановиться, чем ехать в центр острова.
        if (!естьЦельБерега)
        {
            ОбновитьГромкостьПоДистанции();
            return;
        }

        Vector3 кБерегу = точкаБерега - transform.position;
        кБерегу.y = 0f;
        float расстояниеДоБерега = кБерегу.magnitude;

        if (расстояниеДоБерега <= радиусОстановкиОтОстрова + 0.01f)
        {
            ЗавершитьПодходКОстрову();
            return;
        }

        направлениеКБерегу = кБерегу.normalized;
        float безопасныйШаг = расстояниеДоБерега - радиусОстановкиОтОстрова;
        float шаг = Mathf.Min(Mathf.Max(0f, скорость) * Time.deltaTime, безопасныйШаг);
        transform.position += направлениеКБерегу * шаг;

        // ====== ВЕРТИКАЛЬ ======
        if (!началаПокачиваться)
        {
            float newY = Mathf.MoveTowards(transform.position.y, базоваяВысота, скорость * Time.deltaTime);
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            if (Mathf.Abs(newY - базоваяВысота) < 0.02f)
            {
                началаПокачиваться = true;
                таймерПокачивания = 0f;
            }
        }
        else
        {
            таймерПокачивания += Time.deltaTime * скоростьПокачивания;
            float смещениеY = -Mathf.Abs(Mathf.Sin(таймерПокачивания)) * амплитудаПогружения;
            float целеваяВысота = базоваяВысота + смещениеY;

            transform.position = new Vector3(
                transform.position.x,
                Mathf.MoveTowards(transform.position.y, целеваяВысота, скорость * Time.deltaTime),
                transform.position.z
            );
        }

        if (направлениеКБерегу.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(направлениеКБерегу) * Quaternion.Euler(90f, 0f, 0f);
        }

        ОбновитьГромкостьПоДистанции();
    }

    private void ОбновитьГромкостьПоДистанции()
    {
        if (sourcel == null || игрок == null || !sourcel.isPlaying) return;

        float dist = Vector3.Distance(transform.position, игрок.position);
        float t = Mathf.InverseLerp(maxDistance, minDistance, dist);
        float targetVolume = Mathf.Lerp(0f, maxVolume, t);
        sourcel.volume = Mathf.MoveTowards(sourcel.volume, targetVolume, Time.deltaTime);
    }

    private void НайтиTerrainColliderОстрова()
    {
        GameObject объектОстрова = GameObject.Find("ОстровГлавный");
        if (объектОстрова == null)
        {
            try { объектОстрова = GameObject.FindGameObjectWithTag("Пол"); }
            catch (UnityException) { }
        }

        if (объектОстрова == null)
        {
            Debug.LogError("[Волна] Не найден 'ОстровГлавный' и объект с тегом 'Пол'. Волна остановлена.");
            return;
        }

        terrainColliderОстрова = объектОстрова.GetComponent<TerrainCollider>();
        if (terrainColliderОстрова == null)
            terrainColliderОстрова = объектОстрова.GetComponentInChildren<TerrainCollider>();

        if (terrainColliderОстрова == null)
        {
            Debug.LogError("[Волна] На 'ОстровГлавный' и его дочерних объектах не найден TerrainCollider.");
            return;
        }

        данныеТеррейна = terrainColliderОстрова.terrainData;
        transformТеррейна = terrainColliderОстрова.transform;

        if (данныеТеррейна == null)
            Debug.LogError("[Волна] У TerrainCollider отсутствует TerrainData.");
    }

    private bool ПолучитьВысотуТеррейна(Vector3 мироваяТочка, out float высотаПоверхности)
    {
        высотаПоверхности = 0f;
        if (данныеТеррейна == null || transformТеррейна == null) return false;

        Vector3 локальная = transformТеррейна.InverseTransformPoint(мироваяТочка);
        float nx = локальная.x / данныеТеррейна.size.x;
        float nz = локальная.z / данныеТеррейна.size.z;

        if (nx < 0f || nx > 1f || nz < 0f || nz > 1f)
            return false;

        float локальнаяВысота = данныеТеррейна.GetInterpolatedHeight(nx, nz);
        высотаПоверхности = transformТеррейна.TransformPoint(
            new Vector3(локальная.x, локальнаяВысота, локальная.z)
        ).y;

        return true;
    }

    private bool ЭтоСуша(Vector3 мироваяТочка)
    {
        if (!ПолучитьВысотуТеррейна(мироваяТочка, out float высотаПоверхности))
            return false;

        float уровеньВоды = Mathf.Max(transform.position.y, базоваяВысота);
        return высотаПоверхности >= уровеньВоды;
    }

    private void ОбновитьЦельБерега()
    {
        if (данныеТеррейна == null)
        {
            НайтиTerrainColliderОстрова();
            if (данныеТеррейна == null) return;
        }

        Bounds bounds = terrainColliderОстрова.bounds;
        float максимальнаяДистанция = Vector3.Distance(transform.position, bounds.center) + bounds.extents.magnitude + 5f;
        const float шагПоиска = 0.5f;
        const int количествоНаправлений = 72;

        float лучшееРасстояние = float.MaxValue;
        Vector3 лучшаяТочка = Vector3.zero;

        // Проверяем круг вокруг волны, а не движемся к pivot острова.
        for (int i = 0; i < количествоНаправлений; i++)
        {
            float угол = i * (Mathf.PI * 2f / количествоНаправлений);
            Vector3 направление = new Vector3(Mathf.Cos(угол), 0f, Mathf.Sin(угол));

            float предыдущаяДистанция = 0f;
            for (float дистанция = шагПоиска; дистанция <= максимальнаяДистанция; дистанция += шагПоиска)
            {
                Vector3 проба = transform.position + направление * дистанция;
                if (!ЭтоСуша(проба))
                {
                    предыдущаяДистанция = дистанция;
                    continue;
                }

                float низ = предыдущаяДистанция;
                float верх = дистанция;

                // Уточняем берег между последней водной и первой сухой пробой.
                for (int итерация = 0; итерация < 7; итерация++)
                {
                    float середина = (низ + верх) * 0.5f;
                    Vector3 средняяПроба = transform.position + направление * середина;
                    if (ЭтоСуша(средняяПроба))
                        верх = середина;
                    else
                        низ = середина;
                }

                if (верх < лучшееРасстояние)
                {
                    лучшееРасстояние = верх;
                    лучшаяТочка = transform.position + направление * верх;
                }

                break;
            }
        }

        if (лучшееРасстояние == float.MaxValue)
        {
            естьЦельБерега = false;
            Debug.LogWarning("[Волна] Не удалось найти сушу выше уровня воды в зоне TerrainCollider. Волна не будет двигаться вслепую.");
            return;
        }

        точкаБерега = лучшаяТочка;
        Vector3 направлениеКТочке = точкаБерега - transform.position;
        направлениеКТочке.y = 0f;
        направлениеКБерегу = направлениеКТочке.normalized;
        естьЦельБерега = true;

        Debug.Log($"[Волна] Найден край острова. Дистанция до суши: {лучшееРасстояние:F2} м; остановка за {радиусОстановкиОтОстрова:F2} м.");
    }

    private void ЗавершитьПодходКОстрову()
    {
        if (достиглаОстрова) return;

        достиглаОстрова = true;
        float расстояниеДоБерега = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(точкаБерега.x, 0f, точкаБерега.z));
        Debug.Log($"[Волна-ДИАГНОСТИКА][Остановка] объект={name}; позиция={transform.position}; rotation={transform.rotation.eulerAngles}; скорость={скорость:F3}; высота={высота:F3}; достиглаОстрова={достиглаОстрова}; естьЦельБерега={естьЦельБерега}; точкаБерега={точкаБерега}; направлениеКБерегу={направлениеКБерегу}; расстояниеДоБерега={расстояниеДоБерега:F3}; радиусОстановки={радиусОстановкиОтОстрова:F3}; Terrain={(terrainColliderОстрова != null ? terrainColliderОстрова.name : "NULL")}; terrainEnabled={(terrainColliderОстрова != null && terrainColliderОстрова.enabled)}; terrainData={(данныеТеррейна != null ? данныеТеррейна.name : "NULL")}; точкаВыброса={(точкаВыброса != null ? точкаВыброса.position.ToString() : "NULL")}; задержкаПогружения={задержкаПередПогружением:F3}; глубина={глубинаПогружения:F3}; скоростьПогружения={скоростьПогружения:F3}; timeScale={Time.timeScale:F3}; deltaTime={Time.deltaTime:F4}", this);
        Debug.Log("[Волна] Остановилась у края TerrainCollider. Выбрасываю предметы.", this);

        УменьшитьГромкостьПлавно(1.5f);
        ВыброситьПредмет();
        StartCoroutine(ПогрузитьсяПослеПаузы());
    }

    private IEnumerator ПогрузитьсяПослеПаузы()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, задержкаПередПогружением));
        НачатьУход();
    }

    private void НачатьУход()
    {
        if (уходит) return;
        уходит = true;
        targetY = transform.position.y - Mathf.Max(0.1f, глубинаПогружения);
        последняяПозицияЛогаПогружения = transform.position;
        следующийЛогПогружения = Time.unscaledTime;
        Debug.Log($"[Волна-ДИАГНОСТИКА][СтартПогружения] позиция={transform.position}; targetY={targetY:F3}; глубина={глубинаПогружения:F3}; скорость={скоростьПогружения:F3}; timeScale={Time.timeScale:F3}; deltaTime={Time.deltaTime:F4}; unscaledDeltaTime={Time.unscaledDeltaTime:F4}; realtimeSinceStartup={Time.realtimeSinceStartup:F2}", this);
    }

    private float ПолучитьМножительУдачи()
    {
        if (характеристики == null) return 1f;
        float удача = характеристики.Удача;
        float норм = Mathf.Clamp01(удача / 250f);
        return 1f + норм * 0.3f;
    }

    private void ВыброситьПредмет()
    {
        if (выбросУжеВыполнен) return;
        выбросУжеВыполнен = true;
        for (int i = 0; i < максимумПредметов; i++)
        {
            GameObject prefab = ВыбратьПредметПоТиру();
            if (prefab == null) continue;

            СпавнИБросок(prefab, i, максимумПредметов);

            if (ЗвуковойЭфект.Instance != null)
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗвукВолны", transform.position);
        }
    }

    private GameObject ВыбратьПредметПоТиру()
    {
        float множитель = ПолучитьМножительУдачи();
        float roll = Random.Range(0f, 100f);

        if (roll <= шансУльтра * множитель && ультрамарин != null && ультрамарин.Count > 0)
            return ультрамарин[Random.Range(0, ультрамарин.Count)];
        if (roll <= шансАлмаз * множитель && алмазные != null && алмазные.Count > 0)
            return алмазные[Random.Range(0, алмазные.Count)];
        if (roll <= шансЗолото * множитель && золотые != null && золотые.Count > 0)
            return золотые[Random.Range(0, золотые.Count)];
        if (roll <= шансСеребро * множитель && серебряные != null && серебряные.Count > 0)
            return серебряные[Random.Range(0, серебряные.Count)];
        if (обычные != null && обычные.Count > 0)
            return обычные[Random.Range(0, обычные.Count)];

        return null;
    }

    private void СпавнИБросок(GameObject prefab, int index, int count)
    {
        Vector3 spawnPos = точкаВыброса != null ? точкаВыброса.position : transform.position;
        Debug.Log($"[Волна-ДИАГНОСТИКА][ПодготовкаБроска] индекс={index + 1}/{count}; prefab={(prefab != null ? prefab.name : "NULL")}; spawn={spawnPos}; wavePosition={transform.position}; точкаВыбросаНазначена={(точкаВыброса != null)}; дальность={дальностьБроскаНаОстров:F2}; высотаДуги={высотаДугиБроска:F2}; уголВеера={уголВеераБроска:F2}; Physics.gravity={Physics.gravity}; timeScale={Time.timeScale:F3}", this);
        if (!ПопробоватьНайтиТочкуПриземления(index, count, out Vector3 targetPos))
        {
            Debug.LogWarning($"[Волна] Не найдена сухая точка для предмета {index + 1}; предмет не выброшен, чтобы он не упал в воду.");
            return;
        }

        GameObject предмет = Instantiate(prefab, spawnPos, Quaternion.identity);
        Debug.Log($"[Волна-ДИАГНОСТИКА][СозданиеПредмета] name={предмет.name}; instanceID={предмет.GetInstanceID()}; activeSelf={предмет.activeSelf}; activeInHierarchy={предмет.activeInHierarchy}; layer={предмет.layer}; tag={предмет.tag}; parent={(предмет.transform.parent != null ? предмет.transform.parent.name : "NULL")}; localScale={предмет.transform.localScale}; children={предмет.transform.childCount}; spawn={spawnPos}; target={targetPos}", предмет);
        if (объектов != null) объектов.СохранитьОбъекты();

        ВрагПоявление появление = предмет.GetComponent<ВрагПоявление>();
        if (появление != null)
            StartCoroutine(ЗапуститьПоявлениеСЗадержкой(появление, 0.3f));

        Rigidbody rb = предмет.GetComponent<Rigidbody>();
        bool добавленКорневойRigidbody = rb == null;
        if (rb == null) rb = предмет.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.freezeRotation = true;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 horizontal = targetPos - spawnPos;
        horizontal.y = 0f;
        float gravity = Mathf.Max(0.01f, Mathf.Abs(Physics.gravity.y));
        float apexY = Mathf.Max(spawnPos.y, targetPos.y) + Mathf.Max(0.5f, высотаДугиБроска);
        float initialVerticalSpeed = Mathf.Sqrt(2f * gravity * Mathf.Max(0.1f, apexY - spawnPos.y));
        float discriminant = initialVerticalSpeed * initialVerticalSpeed - 2f * gravity * (targetPos.y - spawnPos.y);
        float flightTime = (initialVerticalSpeed + Mathf.Sqrt(Mathf.Max(0.01f, discriminant))) / gravity;
        Vector3 velocity = horizontal / Mathf.Max(0.05f, flightTime) + Vector3.up * initialVerticalSpeed;

        rb.AddForce(velocity, ForceMode.VelocityChange);
        предмет.transform.rotation = Quaternion.identity;
        Collider[] colliders = предмет.GetComponentsInChildren<Collider>(true);
        Rigidbody[] rigidbodies = предмет.GetComponentsInChildren<Rigidbody>(true);
        string colliderInfo = "";
        for (int i = 0; i < colliders.Length; i++)
            colliderInfo += $" | Collider[{i}]={colliders[i].GetType().Name}, enabled={colliders[i].enabled}, trigger={colliders[i].isTrigger}, active={colliders[i].gameObject.activeInHierarchy}, layer={colliders[i].gameObject.layer}, object={colliders[i].gameObject.name}";
        string rigidbodyInfo = "";
        for (int i = 0; i < rigidbodies.Length; i++)
            rigidbodyInfo += $" | Rigidbody[{i}]={rigidbodies[i].name}, root={(rigidbodies[i].gameObject == предмет)}, kinematic={rigidbodies[i].isKinematic}, gravity={rigidbodies[i].useGravity}, mass={rigidbodies[i].mass:F3}, drag={rigidbodies[i].drag:F3}, constraints={rigidbodies[i].constraints}, velocity={rigidbodies[i].velocity}, position={rigidbodies[i].position}";
        Debug.Log($"[Волна-ДИАГНОСТИКА][НастройкаБроска] предмет={предмет.name}; rbRoot={rb != null}; добавленКорневойRigidbody={добавленКорневойRigidbody}; isKinematic={rb.isKinematic}; useGravity={rb.useGravity}; mass={rb.mass:F3}; drag={rb.drag:F3}; constraints={rb.constraints}; collisionDetection={rb.collisionDetectionMode}; interpolation={rb.interpolation}; velocityСразуПослеAddForce={rb.velocity}; рассчитаннаяVelocity={velocity}; горизонтальнаяДальность={horizontal.magnitude:F3}; времяПолёта={flightTime:F3}; вертикальнаяСкорость={initialVerticalSpeed:F3}; gravityY={Physics.gravity.y:F3}; colliderCount={colliders.Length}; rigidbodyCount={rigidbodies.Length}{rigidbodyInfo}{colliderInfo}", предмет);
        StartCoroutine(ДиагностироватьПолётПредмета(предмет, rb, velocity, targetPos, index + 1));
        Debug.Log($"[Волна] Предмет {index + 1}: дальность {horizontal.magnitude:F1} м, скорость броска {velocity.magnitude:F1} м/с.", предмет);
    }


    private IEnumerator ДиагностироватьПолётПредмета(GameObject предмет, Rigidbody rb, Vector3 рассчитаннаяVelocity, Vector3 цель, int номер)
    {
        float[] интервалы = { 0.02f, 0.08f, 0.2f, 0.5f, 1f, 2f };
        float прошло = 0f;
        for (int i = 0; i < интервалы.Length; i++)
        {
            float ожидание = Mathf.Max(0f, интервалы[i] - прошло);
            if (ожидание > 0f) yield return new WaitForSecondsRealtime(ожидание);
            прошло = интервалы[i];

            if (предмет == null)
            {
                Debug.LogWarning($"[Волна-ДИАГНОСТИКА][Предмет {номер}] Объект уничтожен через {прошло:F2} сек после выброса.");
                yield break;
            }

            Rigidbody корневойRb = предмет.GetComponent<Rigidbody>();
            Rigidbody[] всеRb = предмет.GetComponentsInChildren<Rigidbody>(true);
            string rbСостояние = "";
            for (int j = 0; j < всеRb.Length; j++)
            {
                Rigidbody текущий = всеRb[j];
                rbСостояние += $" | RB{j} object={текущий.gameObject.name}; root={(текущий.gameObject == предмет)}; kin={текущий.isKinematic}; gravity={текущий.useGravity}; vel={текущий.velocity}; pos={текущий.position}; constraints={текущий.constraints}";
            }

            Debug.Log($"[Волна-ДИАГНОСТИКА][ПолётПредмета {номер}] t={прошло:F2}s; name={предмет.name}; active={предмет.activeInHierarchy}; position={предмет.transform.position}; distanceToTarget={Vector3.Distance(предмет.transform.position, цель):F2}; target={цель}; рассчитаннаяVelocity={рассчитаннаяVelocity}; rootRB={(корневойRb != null)}; rootVelocity={(корневойRb != null ? корневойRb.velocity.ToString() : "NULL")}; rootKinematic={(корневойRb != null && корневойRb.isKinematic)}; rootGravity={(корневойRb != null && корневойRb.useGravity)}; rootConstraints={(корневойRb != null ? корневойRb.constraints.ToString() : "NULL")}; childRBCount={всеRb.Length}; timeScale={Time.timeScale:F3}; deltaTime={Time.deltaTime:F4}{rbСостояние}", предмет);
        }
    }

    private bool ПопробоватьНайтиТочкуПриземления(int index, int count, out Vector3 targetPos)
    {
        targetPos = Vector3.zero;
        if (данныеТеррейна == null || !естьЦельБерега) return false;

        Vector3 inward = направлениеКБерегу;
        inward.y = 0f;
        if (inward.sqrMagnitude < 0.001f) return false;
        inward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, inward).normalized;
        float fanT = count <= 1 ? 0f : Mathf.Lerp(-1f, 1f, (float)index / (count - 1));
        float sideOffset = fanT * Mathf.Tan(Mathf.Clamp(уголВеераБроска, 0f, 35f) * Mathf.Deg2Rad) * дальностьБроскаНаОстров;
        float waterY = Mathf.Max(transform.position.y, базоваяВысота);

        for (float inwardDistance = Mathf.Max(1f, дальностьБроскаНаОстров * 0.55f);
             inwardDistance <= Mathf.Max(20f, дальностьБроскаНаОстров * 2f);
             inwardDistance += 0.75f)
        {
            Vector3 candidate = точкаБерега + inward * inwardDistance + right * sideOffset;
            if (!ПолучитьВысотуТеррейна(candidate, out float terrainY) || terrainY < waterY + 0.15f)
                continue;

            targetPos = new Vector3(candidate.x, terrainY + 0.8f, candidate.z);
            return true;
        }

        // Если боковая цель выходит за край острова, сужаем веер до безопасной суши.
        for (float scale = 0.75f; scale >= 0f; scale -= 0.25f)
        {
            Vector3 candidate = точкаБерега + inward * Mathf.Max(1f, дальностьБроскаНаОстров * 0.7f) + right * (sideOffset * scale);
            if (!ПолучитьВысотуТеррейна(candidate, out float terrainY) || terrainY < waterY + 0.15f)
                continue;

            targetPos = new Vector3(candidate.x, terrainY + 0.8f, candidate.z);
            return true;
        }

        return false;
    }

    private IEnumerator ЗапуститьПоявлениеСЗадержкой(ВрагПоявление появление, float задержка)
    {
        yield return new WaitForSeconds(задержка);
        if (появление != null)
            появление.ЗапуститьПоявление();
    }

    public void УменьшитьГромкостьПлавно(float время)
    {
        if (sourcel != null)
            StartCoroutine(FadeOut(sourcel, время));
    }

    private IEnumerator FadeOut(AudioSource source, float duration)
    {
        if (source == null) yield break;

        float startVolume = source.volume;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, t / duration);
            yield return null;
        }

        source.volume = 0f;
        source.Stop();
    }
}
