using UnityEngine;

public enum СостояниеВрага
{
    Покой,
    Движение,
    Атака,
    Ранен,
    Смерть
}

public enum ТипВрага
{
    НпсВраг,
    Враг
}

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class ДвижениеВрага : MonoBehaviour
{
    [Header("Цель")]
    public Transform игрок;
    [Min(1f)] public float дистанцияОбнаружения = 12f;
    [Min(0.1f)] public float длительностьОбнаружения = 0.95f;
    [SerializeField] private string анимацияОбнаружения = "Предупреждение";

    [Header("Преследование")]
    public float скорость = 2f;
    public float минимальнаяДистанция = 1.08f;
    public float дистанцияАтаки = 1.55f;
    [SerializeField, Range(0f, 0.6f)] private float упреждениеИгрока = 0.22f;
    [SerializeField, Min(0.5f)] private float дальностьФинта = 5f;
    [SerializeField, Min(0.1f)] private float дистанцияОбхода = 2.2f;
    [SerializeField, Range(0.1f, 0.8f)] private float радиусПроверкиОбхода = 0.32f;
    [SerializeField, Min(0.3f)] private float длительностьКруга = 0.8f;
    [SerializeField, Min(0.5f)] private float паузаМеждуКругами = 3.5f;

    [Header("Состояние")]
    public СостояниеВрага состояние = СостояниеВрага.Покой;

    [Header("Комплектующие")]
    [SerializeField] public Rigidbody rb;
    public Animator animator;
    private string текущаяАнимация = "";

    [Header("Тип врага")]
    public ТипВрага типВрага = ТипВрага.НпсВраг;

    [Header("Ссылки")]
    public ВрагПоявление появление;
    public ВрагПолучениеУрона получениеУрона;
    public АтакаВрага атака;
    public СтанХит станХит;

    private bool обнаружениеПроиграно;
    private float таймерОбнаружения;
    private Vector3 предыдущаяПозицияИгрока;
    private Vector3 скоростьИгрока;
    private bool естьПредыдущаяПозиция;
    private readonly RaycastHit[] попаданияПрепятствий = new RaycastHit[12];
    private float сторонаОбхода;
    private float сторонаМанёвра;
    private float таймерКруга;
    private float таймерСледующегоКруга;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        получениеУрона = получениеУрона != null ? получениеУрона : GetComponent<ВрагПолучениеУрона>();
        атака = атака != null ? атака : GetComponent<АтакаВрага>();
        станХит = станХит != null ? станХит : GetComponent<СтанХит>();
        появление = появление != null ? появление : GetComponent<ВрагПоявление>();
        rb.freezeRotation = true;
        сторонаМанёвра = (GetInstanceID() & 1) == 0 ? 1f : -1f;
        таймерСледующегоКруга = Random.Range(1.5f, паузаМеждуКругами);
    }

    void Start()
    {
        if (типВрага == ТипВрага.Враг && появление != null && !появление.появился)
            появление.ЗапуститьПоявление();
    }

    void FixedUpdate()
    {
        if (получениеУрона != null && получениеУрона.таймерРанения > 0f)
            получениеУрона.таймерРанения -= Time.fixedDeltaTime;
        if (атака != null && атака.таймерКулдауна > 0f)
            атака.таймерКулдауна -= Time.fixedDeltaTime;

        bool неподвиженОтУдара = получениеУрона != null && получениеУрона.вСтане;
        if ((станХит != null && станХит.оглушить) ||
            неподвиженОтУдара ||
            состояние == СостояниеВрага.Ранен ||
            состояние == СостояниеВрага.Смерть ||
            (получениеУрона != null && получениеУрона.смерть) ||
            (появление != null && появление.вПроцессеПоявления))
            return;

        if (!обнаружениеПроиграно)
        {
            Transform кандидат = НайтиИгрока();
            if (кандидат != null && ГоризонтальнаяДистанцияДо(кандидат) <= дистанцияОбнаружения)
                НачатьОбнаружение(кандидат);
            else
                ПлавноСменитьАнимацию("Айдл", 0.2f);
            return;
        }

        if (таймерОбнаружения > 0f)
        {
            таймерОбнаружения -= Time.fixedDeltaTime;
            ПовернутьсяКИгроку();
            return;
        }

        // Если цель вышла из триггера или объект игрока пересоздался, подхватываем её снова.
        if (игрок == null)
        {
            Transform кандидат = НайтиИгрока();
            if (кандидат != null && ГоризонтальнаяДистанцияДо(кандидат) <= дистанцияОбнаружения * 1.5f)
                игрок = кандидат;
        }

        if (игрок == null)
        {
            состояние = СостояниеВрага.Покой;
            ПлавноСменитьАнимацию("Айдл", 0.2f);
            return;
        }

        Vector3 кИгроку = игрок.position - rb.position;
        кИгроку.y = 0f;
        float дистанция = кИгроку.magnitude;
        ОбновитьСкоростьИгрока();

        if (атака != null && дистанция <= Mathf.Max(дистанцияАтаки, минимальнаяДистанция) &&
            атака.таймерКулдауна <= 0f && !атака.атакует)
        {
            атака.АтаковатьИгрока();
            return;
        }

        if (атака != null && атака.атакует)
            return;

        if (дистанция > минимальнаяДистанция)
        {
            Vector3 направлениеПогони = кИгроку + скоростьИгрока * упреждениеИгрока;

            // Иногда скелет уходит по дуге, чтобы зайти сбоку, а затем резко сближается.
            if (дистанция > дистанцияАтаки * 1.7f && дистанция < дальностьФинта)
            {
                таймерСледующегоКруга -= Time.fixedDeltaTime;
                if (таймерКруга <= 0f && таймерСледующегоКруга <= 0f)
                {
                    таймерКруга = длительностьКруга;
                    таймерСледующегоКруга = Random.Range(паузаМеждуКругами, паузаМеждуКругами * 1.8f);
                }

                if (таймерКруга > 0f)
                {
                    таймерКруга -= Time.fixedDeltaTime;
                    Vector3 касательная = Vector3.Cross(Vector3.up, кИгроку.normalized) * сторонаМанёвра;
                    направлениеПогони = кИгроку * 0.35f + касательная * 1.35f;
                }
            }

            направлениеПогони = ОбойтиПрепятствие(направлениеПогони);
            состояние = СостояниеВрага.Движение;
            ДвигатьсяКИгроку(направлениеПогони);
            ПлавноСменитьАнимацию("Бег", 0.15f);
        }
        else
        {
            состояние = СостояниеВрага.Покой;
            ПовернутьсяКИгроку();
            ПлавноСменитьАнимацию("Айдл", 0.15f);
        }
    }

    private Transform НайтиИгрока()
    {
        GameObject объект = GameObject.Find("Player");
        if (объект != null) return объект.transform;

        объект = GameObject.FindWithTag("Player");
        if (объект != null) return объект.transform;

        // В проекте встречается второй вариант тега игрока.
        try
        {
            объект = GameObject.FindWithTag("НашИгрок");
        }
        catch (UnityException)
        {
            объект = null;
        }
        return объект != null ? объект.transform : null;
    }

    private float ГоризонтальнаяДистанцияДо(Transform цель)
    {
        Vector3 направление = цель.position - rb.position;
        направление.y = 0f;
        return направление.magnitude;
    }

    private void НачатьОбнаружение(Transform цель)
    {
        игрок = цель;
        обнаружениеПроиграно = true;
        таймерОбнаружения = длительностьОбнаружения;
        состояние = СостояниеВрага.Покой;
        предыдущаяПозицияИгрока = цель.position;
        естьПредыдущаяПозиция = true;
        ПовернутьсяКИгроку();
        ПлавноСменитьАнимацию(анимацияОбнаружения, 0.08f);
    }

    private void ОбновитьСкоростьИгрока()
    {
        if (игрок == null) return;
        if (естьПредыдущаяПозиция)
        {
            Vector3 измеренная = (игрок.position - предыдущаяПозицияИгрока) / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            измеренная.y = 0f;
            скоростьИгрока = Vector3.ClampMagnitude(измеренная, 7f);
        }
        предыдущаяПозицияИгрока = игрок.position;
        естьПредыдущаяПозиция = true;
    }

    private void ПовернутьсяКИгроку()
    {
        if (игрок == null) return;
        Vector3 направление = игрок.position - rb.position;
        направление.y = 0f;
        if (направление.sqrMagnitude < 0.001f) return;
        Quaternion цель = Quaternion.LookRotation(направление);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, цель, 8f * Time.fixedDeltaTime));
    }

    private void ДвигатьсяКИгроку(Vector3 направление)
    {
        направление.y = 0f;
        if (направление.sqrMagnitude < 0.001f) return;
        Vector3 шаг = направление.normalized * скорость * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + шаг);

        Quaternion цель = Quaternion.LookRotation(направление);
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, цель, 8f * Time.fixedDeltaTime));
    }

    private Vector3 ОбойтиПрепятствие(Vector3 направление)
    {
        направление.y = 0f;
        if (направление.sqrMagnitude < 0.001f) return направление;
        направление.Normalize();

        Vector3 начало = rb.position + Vector3.up * 0.65f;
        float длинаПроверки = Mathf.Max(дистанцияОбхода, скорость * 0.4f);
        if (!ЕстьПрепятствие(начало, направление, длинаПроверки, out _))
        {
            сторонаОбхода = 0f;
            return направление;
        }

        Vector3 вправо = Vector3.Cross(Vector3.up, направление).normalized;
        bool справаЗакрыто = ЕстьПрепятствие(начало, (направление + вправо * 1.25f).normalized, длинаПроверки * 0.8f, out RaycastHit справа);
        bool слеваЗакрыто = ЕстьПрепятствие(начало, (направление - вправо * 1.25f).normalized, длинаПроверки * 0.8f, out RaycastHit слева);

        if (сторонаОбхода == 0f)
        {
            if (!справаЗакрыто && слеваЗакрыто) сторонаОбхода = 1f;
            else if (справаЗакрыто && !слеваЗакрыто) сторонаОбхода = -1f;
            else if (справаЗакрыто && слеваЗакрыто && Mathf.Abs(справа.distance - слева.distance) > 0.15f)
                сторонаОбхода = справа.distance > слева.distance ? 1f : -1f;
            else сторонаОбхода = сторонаМанёвра;
        }

        // Сохраняем выбранную сторону, пока домик или другой коллайдер не остался позади.
        return (направление + вправо * сторонаОбхода * 1.5f).normalized;
    }

    private bool ЕстьПрепятствие(Vector3 начало, Vector3 направление, float длина, out RaycastHit ближайшее)
    {
        ближайшее = default;
        int количество = Physics.SphereCastNonAlloc(
            начало,
            радиусПроверкиОбхода,
            направление,
            попаданияПрепятствий,
            длина,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        float ближняяДистанция = float.PositiveInfinity;
        bool найдено = false;
        for (int i = 0; i < количество; i++)
        {
            Collider коллайдер = попаданияПрепятствий[i].collider;
            if (коллайдер == null || коллайдер.attachedRigidbody == rb ||
                коллайдер.transform == transform || коллайдер.transform.IsChildOf(transform))
                continue;

            if (игрок != null && (коллайдер.transform == игрок || коллайдер.transform.IsChildOf(игрок)))
                continue;

            if (попаданияПрепятствий[i].distance < ближняяДистанция)
            {
                ближняяДистанция = попаданияПрепятствий[i].distance;
                ближайшее = попаданияПрепятствий[i];
                найдено = true;
            }
        }
        return найдено;
    }

    public void ПлавноСменитьАнимацию(string новая, float duration)
    {
        if (animator == null || string.IsNullOrEmpty(новая) || текущаяАнимация == новая) return;
        animator.CrossFade(новая, duration);
        текущаяАнимация = новая;
    }

    public void УвиделИгрока(Transform цель)
    {
        if (цель == null) return;
        if (!обнаружениеПроиграно)
            НачатьОбнаружение(цель);
        else
            игрок = цель;
    }

    public void ПотерялИгрока()
    {
        // Коротко сохраняем цель: выход из края детекторного триггера не сбивает погоню.
        if (игрок != null && ГоризонтальнаяДистанцияДо(игрок) > дистанцияОбнаружения * 1.5f)
            игрок = null;
    }
}
