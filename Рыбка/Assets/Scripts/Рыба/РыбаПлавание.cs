using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))]
public class РыбаПлавание : MonoBehaviour
{
    [Header("Настройки погружения")]
    [Tooltip("Скорость, с которой рыба опускается ко дну.")]
    public float скоростьПлавания = 3f;

    [Tooltip("Покачивание хвоста во время погружения.")]
    public float скоростьКачания = 2.5f;

    [Tooltip("Через сколько секунд после первого входа в воду рыба будет удалена, если ещё не достигла дна.")]
    public float времяДоИсчезновения = 8f;

    [Tooltip("Небольшое расстояние, на котором рыба остановится над дном.")]
    public float отступОтДна = 0.15f;

    [Tooltip("Максимальная глубина поиска твёрдого дна под рыбой.")]
    public float глубинаПоискаДна = 100f;

    [Tooltip("Насколько глубоко центр рыбы должен уйти ниже поверхности воды, прежде чем начнётся управляемое погружение ко дну.")]
    public float минимальнаяГлубинаПогружения = 0.45f;

    [Header("Состояние")]
    public bool вМоре = false;

    [Header("Эффекты")]
    public GameObject префабБульк;
    public GameObject рыба;

    private Rigidbody rb;
    private Vector3 центрОстрова;
    private bool перевернули = false;
    private float минZ = -139f;
    private float максZ = -37f;
    private float фаза = 0f;

    private float целеваяВысота;
    private bool достиглиДна;
    private bool эффектКасанияВодыПроигран;
    private bool запущенТаймерУдаления;
    private Collider[] собственныеКоллайдеры;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        собственныеКоллайдеры = GetComponentsInChildren<Collider>(true);
    }

    private void Start()
    {
        GameObject остров = GameObject.Find("ОстровГлавный");
        if (остров != null)
            центрОстрова = остров.transform.position;

        rb.useGravity = true;
    }

    private void Update()
    {
        if (!вМоре)
            return;

        if (перевернули)
            КачаемЗадницу();
    }

    private void FixedUpdate()
    {
        if (!вМоре || достиглиДна)
            return;

        Vector3 позиция = rb.position;
        позиция.y = Mathf.MoveTowards(
            позиция.y,
            целеваяВысота,
            Mathf.Max(0.01f, скоростьПлавания) * Time.fixedDeltaTime
        );

        rb.MovePosition(позиция);

        if (позиция.y <= целеваяВысота + 0.01f)
        {
            достиглиДна = true;
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        ПроверитьВходВВоду(other);
    }

    private void OnTriggerStay(Collider other)
    {
        ПроверитьВходВВоду(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        ПроверитьВходВВоду(collision.collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        ПроверитьВходВВоду(collision.collider);
    }

    private void ПроверитьВходВВоду(Collider вода)
    {
        if (!ЭтоВода(вода))
            return;

        // Таймер запускается при первом контакте с водой, даже если рыба
        // ещё не набрала глубину для управляемого погружения.
        if (!запущенТаймерУдаления)
        {
            запущенТаймерУдаления = true;
            StartCoroutine(УдалитьЧерезВремя());
        }

        // Всплеск и звук создаются один раз непосредственно при входе в воду.
        if (!эффектКасанияВодыПроигран)
        {
            эффектКасанияВодыПроигран = true;

            Bounds границыРыбы = ПолучитьГраницыРыбы();
            Vector3 точкаВсплеска = new Vector3(
                границыРыбы.center.x,
                вода.bounds.max.y + 0.05f,
                границыРыбы.center.z
            );

            ЗвуковойЭфект.Instance?.ПроигратьЗвук3Д("УпалаВМоре", точкаВсплеска);

            if (префабБульк != null)
                StartCoroutine(СпавнЭффекта(точкаВсплеска));
            else
                Debug.LogWarning("[РыбаПлавание] Не назначен префабБульк — всплеск не создан.", this);
        }

        // Глубина влияет только на начало управляемого погружения, а не на всплеск/звук.
        if (!вМоре && ДостаточноПогруженаВВоду(вода))
            НачатьПлавать(true);
    }

    private IEnumerator УдалитьЧерезВремя()
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, времяДоИсчезновения));

        if (this != null && gameObject != null)
            Destroy(gameObject);
    }

    private bool ЭтоВода(Collider collider)
    {
        return collider != null &&
               (collider.CompareTag("Вода") || collider.CompareTag("вода"));
    }

    private bool ДостаточноПогруженаВВоду(Collider вода)
    {
        Bounds границыРыбы = ПолучитьГраницыРыбы();

        // Верхняя грань водяного коллайдера принимается за уровень поверхности.
        float глубинаЦентра = вода.bounds.max.y - границыРыбы.center.y;
        return глубинаЦентра >= Mathf.Max(0f, минимальнаяГлубинаПогружения);
    }

    private Bounds ПолучитьГраницыРыбы()
    {
        bool найденыГраницы = false;
        Bounds общиеГраницы = new Bounds(transform.position, Vector3.one * 0.1f);

        foreach (Collider свой in собственныеКоллайдеры)
        {
            if (свой == null || !свой.enabled || !свой.gameObject.activeInHierarchy)
                continue;

            if (!найденыГраницы)
            {
                общиеГраницы = свой.bounds;
                найденыГраницы = true;
            }
            else
            {
                общиеГраницы.Encapsulate(свой.bounds);
            }
        }

        return общиеГраницы;
    }

    private IEnumerator СпавнЭффекта(Vector3 позиция)
    {
        yield return new WaitForSeconds(0.1f);

        if (префабБульк == null)
            yield break;

        GameObject эффект = Instantiate(
            префабБульк,
            позиция,
            Quaternion.identity
        );

        Destroy(эффект, 5f);
    }

    private void НачатьПлавать(bool искатьДно)
    {
        if (вМоре)
            return;

        вМоре = true;
        rb.useGravity = false;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;

        Vector3 направлениеОтОстрова = transform.position - центрОстрова;
        направлениеОтОстрова.y = 0f;

        // Локальная ось Z модели (нос рыбы) направляется строго вниз.
        Vector3 ориентирВверх = направлениеОтОстрова.sqrMagnitude > 0.001f
            ? направлениеОтОстрова.normalized
            : Vector3.forward;

        transform.rotation = Quaternion.LookRotation(Vector3.down, ориентирВверх);

        перевернули = false;
        фаза = 0f;

        целеваяВысота = искатьДно
            ? НайтиВысотуДна()
            : rb.position.y - Mathf.Max(1f, скоростьПлавания * Mathf.Max(0.1f, времяДоИсчезновения));
    }

    private float НайтиВысотуДна()
    {
        float стартоваяВысота = rb.position.y;
        float безопаснаяГлубина = Mathf.Max(1f, скоростьПлавания * Mathf.Max(0.1f, времяДоИсчезновения));
        float высотаПоУмолчанию = стартоваяВысота - безопаснаяГлубина;
        float дистанцияПоиска = Mathf.Max(1f, глубинаПоискаДна);

        RaycastHit[] попадания = Physics.RaycastAll(
            rb.position + Vector3.up * 0.1f,
            Vector3.down,
            дистанцияПоиска,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        float ближайшаяДистанция = float.MaxValue;
        RaycastHit ближайшееПопадание = default;
        bool найденоДно = false;

        foreach (RaycastHit hit in попадания)
        {
            if (hit.collider == null || ЭтоСобственныйКоллайдер(hit.collider))
                continue;

            if (ЭтоВода(hit.collider) || hit.collider.CompareTag("Край"))
                continue;

            if (hit.distance < ближайшаяДистанция)
            {
                ближайшаяДистанция = hit.distance;
                ближайшееПопадание = hit;
                найденоДно = true;
            }
        }

        if (!найденоДно)
            return высотаПоУмолчанию;

        float высотаНадДном = ближайшееПопадание.point.y + Mathf.Max(0f, отступОтДна);

        if (высотаНадДном >= стартоваяВысота - 0.25f)
            return высотаПоУмолчанию;

        return высотаНадДном;
    }

    private bool ЭтоСобственныйКоллайдер(Collider проверяемый)
    {
        foreach (Collider свой in собственныеКоллайдеры)
        {
            if (свой == проверяемый)
                return true;
        }

        return false;
    }

    private void КачаемЗадницу()
    {
        фаза += Time.deltaTime * скоростьКачания;
        float t = Mathf.Sin(фаза);
        float z = Mathf.Lerp(минZ, максZ, (t + 1f) / 2f);

        Vector3 eul = transform.eulerAngles;
        eul.z = z;
        transform.eulerAngles = eul;
    }
}
