using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Рыба : MonoBehaviour
{
    [Header("Мозги рыбы (0 = тупая, 1 = хитрая)")]
    [Range(0f, 1f)]
    public float мозгиРыбы = 0.5f;

    [Header("Настройки дерганья")]
    public float силаПинка = 5f;
    public float минПауза = 0.3f;
    public float максПауза = 0.7f;

    [Header("Лимит прыжков за один заход")]
    public int максПрыжковПодряд = 2;

    [Header("Враждебность к игроку (0 = дружелюбна, 1 = агрессивна)")]
    [Range(0f, 1f)]
    public float враждебность = 0f;

    private Rigidbody rb;
    private bool живая = true;
    private float максСкоростьПослеПинка = 6f;
    private bool наЗемле = false;
    private readonly HashSet<Collider> контактыПоверхностиОстрова = new HashSet<Collider>();
    public bool хотяБылРазНаЗемле = false;
    private int оставшиесяПрыжки;

    [Header("Граница острова")]
    public float радиусОстрова = 100f;
    private Vector3 центрОстрова;

    [Header("Ссылки")]
    public Transform игрок; // обязательно назначить в инспекторе
    public РыбаПлавание рыба;
    public РыбаМертва мертва;

    private bool временноБезопасна = false; // когда её отталкивают
    private Collider рыбаКоллайдер;

    public bool Краб;
    public УдарКлешней ударКлешней;
    [Header("Агрессивное движение")]
    public float скоростьПреследования = 4f;
    public СтанЭффектРыбаКраб станЭффектРыба;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        рыбаКоллайдер = GetComponent<Collider>(); // <--- вот ЭТО важно
    }
    void Start()
    {
        if (игрок == null)
            игрок = GameObject.Find("Player")?.transform;

        rb = GetComponent<Rigidbody>();
        оставшиесяПрыжки = максПрыжковПодряд;
        центрОстрова = GameObject.Find("ОстровГлавный").transform.position;

        if (мертва.ужеСделали || рыба.вМоре) return;

        StartCoroutine(Дергаться());
    }
    private void Update()
    {
        if (станЭффектРыба.оглушение)
        {
            return;
        }
        if (!живая || мертва.ужеСделали || рыба.вМоре) return;

        if (враждебность >= 1f && игрок != null)
        {
            // всегда смотрим на игрока
            Vector3 toPlayer = (игрок.position - transform.position).normalized;
            toPlayer.y = 0f;

            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toPlayer),
                    Time.deltaTime * 7f);
        }

        // анти-залипание
        if (наЗемле && rb.velocity.magnitude < 0.1f)
        {
            rb.AddForce(Vector3.up * 3f, ForceMode.VelocityChange);
        }

        if (Краб && ударКлешней != null)
        {
            ударКлешней.Удар();
        }

    }
    public void Оттолкнуть(Transform источник, float силаОтталкивания, float кулдаун = 0.5f)
    {
     
        if (!живая || мертва.ужеСделали || рыба.вМоре) return;

        StopCoroutine(Дергаться());

        Vector3 dir = (transform.position - источник.position).normalized;
        dir.y = 1f;
        rb.AddForce(dir * силаОтталкивания, ForceMode.Impulse);

        временноБезопасна = true;
        StartCoroutine(ВременноЗаморожена(кулдаун));
    }

    private IEnumerator ВременноЗаморожена(float время)
    {
        наЗемле = false;
        rb.velocity = rb.velocity;

        yield return new WaitForSeconds(время);

        временноБезопасна = false; // снова может атаковать
        StartCoroutine(Дергаться());
    }

    IEnumerator Дергаться()
    {
        while (живая && !мертва.ужеСделали && !рыба.вМоре)
        {
            if (!хотяБылРазНаЗемле)
            {
                yield return null;
                continue;
            }

            float dist = Vector3.Distance(transform.position, центрОстрова);
            if (dist > радиусОстрова)
            {
                живая = false;
                yield break;
            }

            if (наЗемле && оставшиесяПрыжки > 0 && !мертва.ужеСделали)
            {
                Прыгнуть();
                оставшиесяПрыжки--;
            }

            yield return new WaitForSeconds(Random.Range(минПауза, максПауза));
        }
    }

    void Прыгнуть()
    {
        if (станЭффектРыба.оглушение)
        {
            return;
        }
        if (!живая || мертва.ужеСделали || рыба.вМоре) return;

        // 1️⃣ Включаем временное игнорирование коллайдеров пола и предметов
      

        // 2️⃣ Звук прыжка
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ПрыжокРыбы", transform.position);

        // 3️⃣ Вычисляем направление прыжка
        Vector3 targetDir;
        if (враждебность > 0f && !временноБезопасна && игрок != null)
        {
            targetDir = (игрок.position - transform.position).normalized;
            targetDir.y = 1f;
        }
        else
        {
            Vector3 escapeDir = (transform.position - центрОстрова).normalized;
            escapeDir.y = 1f;
            Vector3 randomDir = new Vector3(Random.Range(-1f, 1f), 1f, Random.Range(-1f, 1f)).normalized;
            targetDir = Vector3.Lerp(randomDir, escapeDir, мозгиРыбы).normalized;
        }

        // 4️⃣ Итоговое направление с учетом враждебности
        Vector3 итог = Vector3.Lerp(targetDir, (игрок != null ? (игрок.position - transform.position).normalized : targetDir), враждебность).normalized;

        // 5️⃣ Применяем силу прыжка
        rb.AddForce(итог * силаПинка, ForceMode.Impulse);

        наЗемле = false;
    }

    // Корутина для временного игнорирования пола и предметов


    private void FixedUpdate()
    {
        if (станЭффектРыба.оглушение)
        {
            return;
        }
        if (!живая || мертва.ужеСделали || рыба.вМоре)
            return;

        float текущийМакс = временноБезопасна ? максСкоростьПослеПинка : 12f;

        if (rb.velocity.magnitude > текущийМакс)
            rb.velocity = rb.velocity.normalized * текущийМакс;

        // 🦀🔥 ПОСТОЯННОЕ ПРЕСЛЕДОВАНИЕ
        if (враждебность >= 1f && игрок != null && наЗемле)
        {
            Vector3 dir = (игрок.position - transform.position);
            dir.y = 0f;
            dir.Normalize();

            rb.AddForce(dir * скоростьПреследования, ForceMode.Acceleration);
        }
    }

    // Все эти объекты считаются опорной поверхностью для рыбы.
    // При касании любого из них рыба приземляется и получает возможность прыгать снова.
    private static readonly string[] ТегиПоверхностей =
    {
        "Пол",
        "ООО",
        "Сундук",
        "краболовка",
        "Рыба",
        "Предмет",
        "Враг",
        "Игрок",
        "Player",
        "МагазинЛуч",
        "Untagged"
    };

    private static bool ЭтоПоверхностьОстрова(Collider collider)
    {
        if (collider == null)
            return false;

        string тег = collider.tag;

        for (int i = 0; i < ТегиПоверхностей.Length; i++)
        {
            if (тег == ТегиПоверхностей[i])
                return true;
        }

        return false;
    }

    private void OnCollisionStay(Collision collision)
    {
        if (мертва.ужеСделали || рыба.вМоре) return;

        if (ЭтоПоверхностьОстрова(collision.collider))
        {
            контактыПоверхностиОстрова.Add(collision.collider);
            наЗемле = true;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (мертва.ужеСделали || рыба.вМоре) return;
        if (!ЭтоПоверхностьОстрова(collision.collider)) return;

        контактыПоверхностиОстрова.Add(collision.collider);
        наЗемле = true;
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ПлюхРыбы", transform.position);
        еслиНадоОбновитьПрыжки();
    }
    void еслиНадоОбновитьПрыжки()
    {
        хотяБылРазНаЗемле = true;
        оставшиесяПрыжки = максПрыжковПодряд;
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!ЭтоПоверхностьОстрова(collision.collider)) return;

        контактыПоверхностиОстрова.Remove(collision.collider);
        наЗемле = !мертва.ужеСделали && !рыба.вМоре &&
                  контактыПоверхностиОстрова.Count > 0;
    }
}