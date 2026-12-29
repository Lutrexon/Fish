using UnityEngine;

public class ИнерцияПоплавка : MonoBehaviour
{
    [SerializeField] private Удочка удочка;

    [Header("Физика покачивания")]
    public float амплитудаПокачивания = 0.1f;
    public float скоростьПокачивания = 2f;
    public float чувствительностьКДвижению = 0.5f;

    [Header("Инерция поплавка при прыжке")]
    [Min(0f)] public float чувствительностьКПрыжку = 0.035f;
    [Min(0f)] public float максимумСмещенияПриПрыжке = 0.22f;
    [Min(0f)] public float силаОтскокаПриПриземлении = 1.6f;
    [Min(0.1f)] public float жесткостьИнерцииПрыжка = 55f;
    [Min(0f)] public float демпфированиеИнерцииПрыжка = 10f;

    [Header("Отставание поплавка при движении")]
    [Min(0f)] public float смещениеПоплавкаПриХодьбе = 0.16f;
    [Min(0f)] public float смещениеПоплавкаПриБеге = 0.32f;
    [Min(0.01f)] public float плавностьОтставанияПриДвижении = 0.18f;

    [Header("Инерция поплавка от поворота камеры")]
    [Min(0f)] public float максимальноеСмещениеОтПоворотаКамеры = 0.06f;
    [Min(0f)] public float чувствительностьКПоворотуКамеры = 0.0012f;
    [Min(0.01f)] public float плавностьИнерцииОтПоворотаКамеры = 0.14f;

    private PlayerMovment игрокДвижение;
    private float плавныйПереходБега;
    private Vector3 смещениеПоплавкаОтПоворотаКамеры;
    private Vector3 скоростьСмещенияОтПоворотаКамеры;
    private float предыдущийYawКамеры;
    private bool yawКамерыИнициализирован;
    private Vector3 смещениеПоплавкаОтДвижения;
    private Vector3 скоростьСмещенияПоплавкаОтДвижения;
    private float смещениеПоплавкаОтПрыжка;
    private float скоростьИнерцииПоплавка;
    private bool предыдущееСостояниеНаЗемле = true;

    [Header("Поворот камерного поплавка")]
    [SerializeField] private float скоростьПоворотаКИгроку = 10f;
    [SerializeField] private float боковойОфсет = 0f;

    private Transform камерныйПоплавок;

    public void Инициализировать(Удочка владелец)
    {
        if (владелец != null) удочка = владелец;
        if (удочка == null) удочка = GetComponent<Удочка>();
        if (удочка == null) return;
        НайтиКамерныйПоплавок();
        игрокДвижение = удочка.playerCamera != null
            ? удочка.playerCamera.GetComponentInParent<PlayerMovment>()
            : null;
        if (игрокДвижение == null)
            игрокДвижение = FindObjectOfType<PlayerMovment>();
        if (игрокДвижение != null)
            предыдущееСостояниеНаЗемле = игрокДвижение.isGrounded;
    }

    public Vector3 ПолучитьСмещениеИнерции(float deltaTime)
    {
        if (удочка == null || удочка.tipPoint == null || deltaTime <= 0f)
            return Vector3.zero;
        ПоворачиватьКамерныйПоплавокКИгроку(deltaTime);
        Transform tipPoint = удочка.tipPoint;
        float цельБега = игрокДвижение != null && игрокДвижение.isRunning ? 1f : 0f;
        плавныйПереходБега = Mathf.MoveTowards(плавныйПереходБега, цельБега, deltaTime * 4f);

        float множительАмплитуды = Mathf.Lerp(1f, 1.4f, плавныйПереходБега);
        float множительЧастоты = Mathf.Lerp(1f, 1.2f, плавныйПереходБега);
        float t = Time.time * скоростьПокачивания * множительЧастоты;
        Vector3 покач = (
            tipPoint.right * Mathf.Sin(t) +
            tipPoint.up * Mathf.Cos(t * 1.3f) * 0.6f
        ) * амплитудаПокачивания * множительАмплитуды;

        Vector3 целевоеСмещениеОтДвижения = Vector3.zero;
        if (игрокДвижение != null && игрокДвижение.isGrounded && игрокДвижение.speedMagnitude > 0.1f)
        {
            Vector3 горизонтальнаяСкорость = new Vector3(игрокДвижение.move.x, 0f, игрокДвижение.move.z);
            if (горизонтальнаяСкорость.sqrMagnitude > 0.01f)
            {
                float величинаОтставания = игрокДвижение.isRunning
                    ? смещениеПоплавкаПриБеге
                    : смещениеПоплавкаПриХодьбе;
                целевоеСмещениеОтДвижения = -горизонтальнаяСкорость.normalized * величинаОтставания;
            }
        }

        смещениеПоплавкаОтДвижения = Vector3.SmoothDamp(
            смещениеПоплавкаОтДвижения, целевоеСмещениеОтДвижения,
            ref скоростьСмещенияПоплавкаОтДвижения,
            Mathf.Max(0.01f, плавностьОтставанияПриДвижении), Mathf.Infinity, deltaTime);

        Vector3 смещениеОтПоворотаКамеры = ОбновитьИнерциюОтПоворотаКамеры(deltaTime);
        float смещениеОтПрыжка = ОбновитьИнерциюОтПрыжка(deltaTime);
        return покач + смещениеПоплавкаОтДвижения + смещениеОтПоворотаКамеры +
               Vector3.up * смещениеОтПрыжка;
    }

    private Vector3 ОбновитьИнерциюОтПоворотаКамеры(float deltaTime)
    {
        if (удочка == null || удочка.playerCamera == null || deltaTime <= 0f)
            return смещениеПоплавкаОтПоворотаКамеры;

        Vector3 направлениеКамеры = Vector3.ProjectOnPlane(удочка.playerCamera.transform.forward, Vector3.up);
        if (направлениеКамеры.sqrMagnitude < 0.0001f)
            return смещениеПоплавкаОтПоворотаКамеры;
        направлениеКамеры.Normalize();

        float текущийYaw = Mathf.Atan2(направлениеКамеры.x, направлениеКамеры.z) * Mathf.Rad2Deg;
        Vector3 вправоКамеры = Vector3.Cross(Vector3.up, направлениеКамеры).normalized;
        if (!yawКамерыИнициализирован)
        {
            предыдущийYawКамеры = текущийYaw;
            yawКамерыИнициализирован = true;
            return смещениеПоплавкаОтПоворотаКамеры;
        }

        float изменениеYaw = Mathf.DeltaAngle(предыдущийYawКамеры, текущийYaw);
        предыдущийYawКамеры = текущийYaw;
        float скоростьПоворота = изменениеYaw / deltaTime;
        float целеваяВеличинаСмещения = Mathf.Clamp(
            скоростьПоворота * чувствительностьКПоворотуКамеры,
            -максимальноеСмещениеОтПоворотаКамеры, максимальноеСмещениеОтПоворотаКамеры);
        Vector3 целевоеСмещение = -вправоКамеры * целеваяВеличинаСмещения;

        смещениеПоплавкаОтПоворотаКамеры = Vector3.SmoothDamp(
            смещениеПоплавкаОтПоворотаКамеры, целевоеСмещение,
            ref скоростьСмещенияОтПоворотаКамеры,
            Mathf.Max(0.01f, плавностьИнерцииОтПоворотаКамеры), Mathf.Infinity, deltaTime);
        return смещениеПоплавкаОтПоворотаКамеры;
    }

    public void СброситьИнерциюОтПоворотаКамеры()
    {
        смещениеПоплавкаОтПоворотаКамеры = Vector3.zero;
        скоростьСмещенияОтПоворотаКамеры = Vector3.zero;
        yawКамерыИнициализирован = false;
    }

    public void СброситьИнерциюОтДвижения()
    {
        смещениеПоплавкаОтДвижения = Vector3.zero;
        скоростьСмещенияПоплавкаОтДвижения = Vector3.zero;
    }

    private float ОбновитьИнерциюОтПрыжка(float deltaTime)
    {
        if (игрокДвижение == null || deltaTime <= 0f)
            return смещениеПоплавкаОтПрыжка;

        bool наЗемле = игрокДвижение.isGrounded;
        float вертикальнаяСкоростьИгрока = игрокДвижение.move.y;
        if (наЗемле && !предыдущееСостояниеНаЗемле)
            скоростьИнерцииПоплавка -= силаОтскокаПриПриземлении;
        предыдущееСостояниеНаЗемле = наЗемле;

        float целевоеСмещение = наЗемле ? 0f : Mathf.Clamp(
            -вертикальнаяСкоростьИгрока * чувствительностьКПрыжку,
            -максимумСмещенияПриПрыжке, максимумСмещенияПриПрыжке);
        float ускорение = (целевоеСмещение - смещениеПоплавкаОтПрыжка) *
                          жесткостьИнерцииПрыжка -
                          скоростьИнерцииПоплавка * демпфированиеИнерцииПрыжка;
        скоростьИнерцииПоплавка += ускорение * deltaTime;
        смещениеПоплавкаОтПрыжка += скоростьИнерцииПоплавка * deltaTime;
        return смещениеПоплавкаОтПрыжка;
    }

    public void СброситьИнерциюПрыжка()
    {
        смещениеПоплавкаОтПрыжка = 0f;
        скоростьИнерцииПоплавка = 0f;
        if (игрокДвижение != null)
            предыдущееСостояниеНаЗемле = игрокДвижение.isGrounded;
    }

    public Transform ПолучитьРодителяПоплавкаВПокое()
    {
        if (удочка != null && удочка.playerCamera != null)
            return удочка.playerCamera.transform;
        return удочка != null && удочка.tipPoint != null ? удочка.tipPoint.root : null;
    }

    public void ПрикрепитьПоплавокККамере()
    {
        if (удочка == null || удочка.поплавокTransform == null) return;
        Transform родитель = ПолучитьРодителяПоплавкаВПокое();
        if (родитель != null && удочка.поплавокTransform.parent != родитель)
        {
            удочка.поплавокTransform.SetParent(родитель, true);
            удочка.поплавокTransform.localRotation = Quaternion.identity;
        }
        if (удочка.поплавокRb != null)
        {
            удочка.поплавокRb.constraints |= RigidbodyConstraints.FreezeRotation;
            удочка.поплавокRb.velocity = Vector3.zero;
            удочка.поплавокRb.angularVelocity = Vector3.zero;
            удочка.поплавокRb.useGravity = false;
            удочка.поплавокRb.isKinematic = true;
            удочка.поплавокRb.interpolation = RigidbodyInterpolation.None;
        }
    }

    private void НайтиКамерныйПоплавок()
    {
        камерныйПоплавок = null;

        if (удочка == null || удочка.поплавокTransform == null)
            return;

        Transform[] дочерниеОбъекты =
            удочка.поплавокTransform.GetComponentsInChildren<Transform>(true);

        foreach (Transform объект in дочерниеОбъекты)
        {
            if (объект.name == "КамерныйПоплавок")
            {
                камерныйПоплавок = объект;
                break;
            }
        }
    }

    private void ПоворачиватьКамерныйПоплавокКИгроку(float deltaTime)
    {
        if (удочка == null || удочка.заброшено ||
            игрокДвижение == null || deltaTime <= 0f)
            return;

        if (камерныйПоплавок == null)
            НайтиКамерныйПоплавок();

        if (камерныйПоплавок == null || камерныйПоплавок.parent == null)
            return;

        Vector3 направление = игрокДвижение.transform.position - камерныйПоплавок.position;
        направление.y = 0f;

        if (направление.sqrMagnitude < 0.0001f)
            return;

        Vector3 локальноеНаправление =
            камерныйПоплавок.parent.InverseTransformDirection(направление.normalized);

        float целевойУгол =
            Mathf.Atan2(локальноеНаправление.x, локальноеНаправление.z) *
            Mathf.Rad2Deg + боковойОфсет;

        Vector3 текущийПоворот = камерныйПоплавок.localEulerAngles;

        float новыйУгол = Mathf.LerpAngle(
            текущийПоворот.y,
            целевойУгол,
            скоростьПоворотаКИгроку * deltaTime
        );

        камерныйПоплавок.localRotation = Quaternion.Euler(
            текущийПоворот.x,
            новыйУгол,
            текущийПоворот.z
        );
    }
}
