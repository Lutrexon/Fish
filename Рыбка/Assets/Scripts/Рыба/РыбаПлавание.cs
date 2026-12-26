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

    [Tooltip("Если под рыбой не найдено твёрдое дно, сколько секунд она будет погружаться до удаления.")]
    public float времяДоИсчезновения = 8f;

    [Tooltip("Небольшое расстояние, на котором рыба остановится над дном.")]
    public float отступОтДна = 0.15f;

    [Tooltip("Насколько глубоко центр рыбы должен уйти ниже верхней границы водяного триггера, прежде чем начнётся погружение.")]
    public float минимальнаяГлубинаПогружения = 0.45f;

    [Tooltip("Минимальный горизонтальный зазор от края острова до рыбы перед началом погружения.")]
    public float минимальноеРасстояниеДоОстрова = 2f;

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
    private Vector3 точкаБулька;
    private Collider[] собственныеКоллайдеры;
    private Collider[] коллайдерыОстрова;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        собственныеКоллайдеры = GetComponentsInChildren<Collider>(true);
    }

    private void Start()
    {
        GameObject остров = GameObject.Find("ОстровГлавный");
        if (остров != null)
        {
            центрОстрова = остров.transform.position;
            коллайдерыОстрова = остров.GetComponentsInChildren<Collider>(true);
        }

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
        if (!вМоре && other.CompareTag("Край"))
        {
            // Сохраняем отдельное прежнее поведение на границе берега.
            НачатьПлавать(false);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (вМоре || !other.CompareTag("Вода"))
            return;

        // Одного касания краем коллайдера недостаточно:
        // рыба должна заметно погрузиться ниже поверхности и отойти от острова.
        if (!ДостаточноПогруженаВВоду(other))
            return;

        if (!эффектКасанияВодыПроигран)
        {
            эффектКасанияВодыПроигран = true;

            Bounds границыРыбы = ПолучитьГраницыРыбы();
            точкаБулька = new Vector3(
                границыРыбы.center.x,
                other.bounds.max.y + 0.05f,
                границыРыбы.center.z
            );

            ЗвуковойЭфект.Instance?.ПроигратьЗвук3Д("УпалаВМоре", точкаБулька);

            if (префабБульк != null)
                StartCoroutine(СпавнЭффекта(точкаБулька));
        }

        НачатьПлавать(true);
    }

    private bool ДостаточноПогруженаВВоду(Collider вода)
    {
        Bounds границыРыбы = ПолучитьГраницыРыбы();

        // Верхняя грань триггера воды принимается за уровень поверхности.
        float глубинаЦентра = вода.bounds.max.y - границыРыбы.center.y;
        if (глубинаЦентра < Mathf.Max(0f, минимальнаяГлубинаПогружения))
            return false;

        return ДостаточноДалекоОтОстрова(границыРыбы.center);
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

    private bool ДостаточноДалекоОтОстрова(Vector3 позиция)
    {
        if (коллайдерыОстрова == null || коллайдерыОстрова.Length == 0)
            return true;

        float нужныйЗазор = Mathf.Max(0f, минимальноеРасстояниеДоОстрова);
        float нужныйЗазорКвадрат = нужныйЗазор * нужныйЗазор;

        foreach (Collider островнойКоллайдер in коллайдерыОстрова)
        {
            if (островнойКоллайдер == null || !островнойКоллайдер.enabled ||
                !островнойКоллайдер.gameObject.activeInHierarchy || островнойКоллайдер.isTrigger)
                continue;

            Vector3 ближайшаяТочка = островнойКоллайдер.ClosestPoint(позиция);
            float dx = позиция.x - ближайшаяТочка.x;
            float dz = позиция.z - ближайшаяТочка.z;

            // Считаем именно горизонтальный зазор: высота над Terrain
            // не должна позволять начать погружение прямо над островом.
            if (dx * dx + dz * dz < нужныйЗазорКвадрат)
                return false;
        }

        return true;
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
        // Горизонтальное направление от острова задаёт ориентацию спины/боков рыбы.
        Vector3 ориентирВверх = направлениеОтОстрова.sqrMagnitude > 0.001f
            ? направлениеОтОстрова.normalized
            : Vector3.forward;

        transform.rotation = Quaternion.LookRotation(Vector3.down, ориентирВверх);

        // Не вращаем весь корпус вокруг Z: это снова укладывало рыбу плашмя.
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

            // Вода и береговые триггеры не являются дном.
            if (hit.collider.CompareTag("Вода") || hit.collider.CompareTag("Край"))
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

        // Не позволяем принять почти касающуюся поверхность за дно и удалить рыбу сразу.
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
