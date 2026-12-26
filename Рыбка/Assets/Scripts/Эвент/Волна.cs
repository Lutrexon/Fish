using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Волна : MonoBehaviour
{
    [HideInInspector] public Transform остров; // Назначаем при спавне
    [HideInInspector] public float скорость;   // Назначаем при спавне
    [HideInInspector] public float высота;     // Конечная высота
    [HideInInspector] public bool достиглаОстрова = false; // Флаг
    [Header("Точка выброса")]
    public Transform точкаВыброса;
    public СохранениеИгровыхОбъектов объектов;

    [Header("Касание острова")]
    [Tooltip("Необязательная точка на переднем крае воды. Если не назначена, используется позиция волны.")]
    public Transform точкаКасанияОстрова;
    [Min(0f), Tooltip("Насколько близко точка воды должна подойти к поверхности острова, чтобы волна начала погружаться.")]
    public float допускКасанияОстрова = 0.2f;
    private Collider colliderОстрова;
    private bool ожидаетКасанияОстрова;


    [Header("Параметры выброса")]
    public float дистанцияПараболы = 5f; // Длина полёта предмета
    public float targetHeight = 2f;      // Высота параболы
    [Header("Угловой разброс")]
    public float уголРазброса = 15f; // градусов влево/вправо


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
    public float глубинаПогружения = 20f; // на сколько вниз
    public float скоростьПогружения = 3f;

    private bool уходит = false;
    private float targetY;
    [Header("Покачивание волны")]
    public float амплитудаПогружения = 0.4f; // насколько ныряет вниз
    public float скоростьПокачивания = 2f;  // скорость колебания
    private float базоваяВысота;
    private float таймерПокачивания;
    private bool началаПокачиваться = false;
    public AudioSource sourcel;


    [Header("3D звук волны")]
    public Transform игрок;
    public float maxDistance = 30f; // дальше — почти не слышно
    public float minDistance = 5f;  // ближе — максимальная громкость
    public float maxVolume = 1f;
    private void Awake()
    {
        if (объектов == null)
        {
            GameObject go = GameObject.Find("Сохранение");
            if (go != null)
            {
                объектов = go.GetComponent<СохранениеИгровыхОбъектов>();
            }
            else
            {
                Debug.LogError("Объект 'Сохранение' не найден в сцене!");
            }
        }
    }

    public void ЗапуститьЗвукВолны(AudioClip clip)
    {
        if (sourcel == null) return;

        sourcel.clip = clip;
        sourcel.loop = true;
        sourcel.spatialBlend = 0f; // ВАЖНО — мы сами управляем громкостью
        sourcel.volume = 0f;
        sourcel.Play();
    }

    private void ОбновитьГромкостьПоДистанции()
    {
        if (sourcel == null || игрок == null || !sourcel.isPlaying) return;

        float dist = Vector3.Distance(transform.position, игрок.position);

        float t = Mathf.InverseLerp(maxDistance, minDistance, dist);
        float targetVolume = Mathf.Lerp(0f, maxVolume, t);

        // сглаживание, чтобы не дёргалось
        sourcel.volume = Mathf.MoveTowards(
            sourcel.volume,
            targetVolume,
            Time.deltaTime
        );
    }
    private void Start()
    {
        базоваяВысота = высота;
        GameObject модМоре = GameObject.Find("Мод+Море");
        if (модМоре != null)
        {
            характеристики = модМоре.GetComponent<Характеристики>();
        }

        if (игрок == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) игрок = go.transform;
        }
    }

    private float ПолучитьМножительУдачи()
    {
        if (характеристики == null) return 1f;

        float удача = характеристики.Удача; // 0 = дефолт
        float норм = Mathf.Clamp01(удача / 250f);

        return 1f + норм * 0.3f; // максимум +20%
    }
    // Треугольный разброс

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            Debug.Log("Ручной выброс предметов");
            ВыброситьПредмет();
        }
        if (уходит)
        {
            float newY = Mathf.MoveTowards(
                transform.position.y,
                targetY,
                скоростьПогружения * Time.deltaTime
            );

            transform.position = new Vector3(
                transform.position.x,
                newY,
                transform.position.z
            );

            if (Mathf.Abs(newY - targetY) < 0.01f)
            {
                Destroy(gameObject);
            }

            return;
        }

        if (остров == null || достиглаОстрова) return;

        // Триггер у волны может быть больше видимой кромки воды.
        // После первого пересечения с островом продолжаем движение и ждём,
        // пока сама контрольная точка воды действительно подойдёт к поверхности.
        if (ожидаетКасанияОстрова)
        {
            if (colliderОстрова == null)
            {
                ожидаетКасанияОстрова = false;
            }
            else if (ПроверитьКасаниеОстрова())
            {
                ЗавершитьПодходКОстрову();
                return;
            }
        }

        Vector3 цель = new Vector3(остров.position.x, высота, остров.position.z);
        Vector3 направление = (цель - transform.position).normalized;
        transform.position += направление * скорость * Time.deltaTime;

        // ====== ВЕРТИКАЛЬ ======

        if (!началаПокачиваться)
        {
            // ФАЗА 1 — просто подъём
            float newY = Mathf.MoveTowards(
                transform.position.y,
                базоваяВысота,
                скорость * Time.deltaTime
            );

            transform.position = new Vector3(
                transform.position.x,
                newY,
                transform.position.z
            );

            // почти дошли — включаем покачивание
            if (Mathf.Abs(newY - базоваяВысота) < 0.02f)
            {
                началаПокачиваться = true;
                таймерПокачивания = 0f; // важно!
            }
        }
        else
        {
            // ФАЗА 2 — плавное окунание
            таймерПокачивания += Time.deltaTime * скоростьПокачивания;

            // синус ТОЛЬКО вниз
            float смещениеY =
      -Mathf.Abs(Mathf.Sin(таймерПокачивания)) * амплитудаПогружения;

            float целеваяВысота = базоваяВысота + смещениеY;

            transform.position = new Vector3(
                transform.position.x,
                Mathf.MoveTowards(
                    transform.position.y,
                    целеваяВысота,
                    скорость * Time.deltaTime
                ),
                transform.position.z
            );
        }
        // поворот к острову
        Vector3 lookDirection = остров.position - transform.position;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
            transform.rotation *= Quaternion.Euler(90f, 0f, 0f);
        }
        ОбновитьГромкостьПоДистанции();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Пол") && !достиглаОстрова && !ожидаетКасанияОстрова)
        {
            colliderОстрова = other;
            ожидаетКасанияОстрова = true;

            // Если контрольная точка уже касается поверхности, завершаем сразу.
            if (ПроверитьКасаниеОстрова())
                ЗавершитьПодходКОстрову();
        }
    }

    private bool ПроверитьКасаниеОстрова()
    {
        if (colliderОстрова == null)
            return false;

        // По умолчанию используем уже назначенную точку выброса:
        // она расположена непосредственно на визуальной волне. При необходимости
        // можно назначить отдельную точку на её передней кромке.
        Vector3 точкаВоды = точкаКасанияОстрова != null
            ? точкаКасанияОстрова.position
            : точкаВыброса != null
                ? точкаВыброса.position
                : transform.position;

        Vector3 ближайшаяТочка = colliderОстрова.ClosestPoint(точкаВоды);

        // Для касания важна горизонтальная дистанция: высота поверхности
        // TerrainCollider может отличаться от высоты визуальной воды.
        точкаВоды.y = 0f;
        ближайшаяТочка.y = 0f;

        return Vector3.Distance(точкаВоды, ближайшаяТочка) <= допускКасанияОстрова;
    }

    private void ЗавершитьПодходКОстрову()
    {
        if (достиглаОстрова)
            return;

        достиглаОстрова = true;
        ожидаетКасанияОстрова = false;

        Debug.Log("Вода волны коснулась острова");

        УменьшитьГромкостьПлавно(1.5f);
        ВыброситьПредмет();
        НачатьУход();
    }
    private void НачатьУход()
    {
        уходит = true;
        targetY = transform.position.y - глубинаПогружения;
    }
    private void ВыброситьПредмет()
    {
        for (int i = 0; i < максимумПредметов; i++)
        {
            GameObject prefab = ВыбратьПредметПоТиру();
            if (prefab == null) continue;

            СпавнИБросок(prefab, i, максимумПредметов);
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗвукВолны", transform.position);
        }
    }

    private GameObject ВыбратьПредметПоТиру()
    {
        float множитель = ПолучитьМножительУдачи();
        float roll = Random.Range(0f, 100f);

        if (roll <= шансУльтра * множитель && ультрамарин.Count > 0)
            return ультрамарин[Random.Range(0, ультрамарин.Count)];

        if (roll <= шансАлмаз * множитель && алмазные.Count > 0)
            return алмазные[Random.Range(0, алмазные.Count)];

        if (roll <= шансЗолото * множитель && золотые.Count > 0)
            return золотые[Random.Range(0, золотые.Count)];

        if (roll <= шансСеребро * множитель && серебряные.Count > 0)
            return серебряные[Random.Range(0, серебряные.Count)];

        // обычный — гарант
        if (обычные.Count > 0)
            return обычные[Random.Range(0, обычные.Count)];

        return null;
    }

    private void СпавнИБросок(GameObject prefab, int index, int count)
    {
        Vector3 spawnPos = точкаВыброса != null
            ? точкаВыброса.position
            : transform.position;

        GameObject предмет = Instantiate(prefab, spawnPos, Quaternion.identity);
        объектов.СохранитьОбъекты();


        ВрагПоявление появление = предмет.GetComponent<ВрагПоявление>();
        if (появление != null)
        {
            StartCoroutine(ЗапуститьПоявлениеСЗадержкой(появление, 0.3f));
        }

        Rigidbody rb = предмет.GetComponent<Rigidbody>();
        if (rb == null) rb = предмет.AddComponent<Rigidbody>();

        // Предмет должен перейти из кинематического режима префаба
        // в обычную физику, иначе назначенная скорость не запустит его в полёт.
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // Зафиксировать вращение, чтобы Rigidbody не крутился.
        rb.freezeRotation = true;

        // Направление на остров
        Vector3 forward = остров.position - spawnPos;
        forward.y = 0;
        forward.Normalize();

        // Перпендикуляр
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        // Нормализованная позиция в веере (-1 .. 1)
        float t = (count == 1) ? 0f : (float)index / (count - 1);
        t = Mathf.Lerp(-1f, 1f, t);

        // УГОЛ веера
        float angleRad = уголРазброса * Mathf.Deg2Rad;
        Vector3 finalDir =
            (forward + right * Mathf.Tan(angleRad) * t).normalized;

        // Точка приземления
        Vector3 targetPos = spawnPos + finalDir * дистанцияПараболы;

        Vector3 dir = targetPos - spawnPos;
        dir.y = 0;

        float g = Mathf.Abs(Physics.gravity.y);
        float vy = Mathf.Sqrt(2f * g * targetHeight);
        float totalTime = (vy / g) * 2f;

        Vector3 vxz = dir / totalTime;
        Vector3 velocity = vxz + Vector3.up * vy;

        rb.velocity = velocity;

        // Если нужен визуальный поворот предмета — задавай его отдельно,
        // а Rigidbody не будет его трогать
        предмет.transform.rotation = Quaternion.identity;
    }
    private IEnumerator ЗапуститьПоявлениеСЗадержкой(ВрагПоявление появление, float задержка)
    {
        yield return new WaitForSeconds(задержка);

        // объект мог быть уничтожен
        if (появление != null)
        {
            появление.ЗапуститьПоявление();
        }
    }
    public void УменьшитьГромкостьПлавно(float время)
    {
        StartCoroutine(FadeOut(sourcel, время));
    }

    IEnumerator FadeOut(AudioSource source, float duration)
    {
        float startVolume = source.volume;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, 0f, t / duration);
            yield return null;
        }

        source.volume = 0f;
        source.Stop(); // если нужно полностью остановить звук
    }
}

    