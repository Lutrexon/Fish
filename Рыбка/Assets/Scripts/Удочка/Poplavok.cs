using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(УправлениеСостояниемПоплавка))]
[RequireComponent(typeof(КорневаяСистемаПоплавка))]
public class Poplavok : MonoBehaviour
{
    public Удочка удочкаСсылка;
    public МоделлерЛовли моделлер;
    public УправлениеПоплавком управление;
    public Rigidbody rb;
 
    public GameObject стрелка;
    public GameObject Слайдер;
    public Slider слайдер;
    public Slider Предслайдер;
    public GameObject Интерфейс;
    public GameObject Слайд;
    public bool Клев= false;
    public bool КлевоеМесто = false;

    [Header("Следование за волнами")]
    [SerializeField, Tooltip("Вертикальное смещение относительно поверхности: отрицательное значение погружает поплавок в воду.")]
    private float смещениеНадВодой = -0.08f;
    [SerializeField, Min(0.03f), Tooltip("Время плавного следования за гребнями волн.")]
    private float плавностьСледованияЗаВолной = 0.14f;
    [SerializeField, Min(0.1f), Tooltip("Ограничение скорости вертикального следования, чтобы поплавок не дёргался.")]
    private float максимальнаяСкоростьСледования = 8f;

    [Header("Боковое смещение при забросе")]
    [SerializeField, Tooltip("Боковое смещение при минимальной силе заброса, в метрах.")]
    private float минимальнаяДоляПоправкиКЦентру = 1f;

    [SerializeField, Tooltip("Боковое смещение при четверти силы заброса, в метрах.")]
    private float четвертьДолиПоправкиКЦентру = 1.03f;

    [SerializeField, Tooltip("Боковое смещение при средней силе заброса, в метрах.")]
    private float средняяДоляПоправкиКЦентру = 1.83f;

    [SerializeField, Tooltip("Боковое смещение при максимальной силе заброса, в метрах.")]
    private float максимальнаяДоляПоправкиКЦентру = 1f;

    internal float СмещениеНадВодой => смещениеНадВодой;
    internal float ПлавностьСледованияЗаВолной => плавностьСледованияЗаВолной;
    internal float МаксимальнаяСкоростьСледования => максимальнаяСкоростьСледования;
    private УправлениеСостояниемПоплавка УправлениеСостоянием => GetComponent<УправлениеСостояниемПоплавка>();
    private КорневаяСистемаПоплавка Корень => GetComponent<КорневаяСистемаПоплавка>();
    public bool ВыполняетсяПодплытиеКБерегу => Корень.ВыполняетсяПодплытиеКБерегу;
    public bool ДостигнутаЦельПодплытияКБерегу => Корень.ДостигнутаЦельПодплытияКБерегу;

    internal float МинимальнаяДоляПоправкиКЦентру => минимальнаяДоляПоправкиКЦентру;
    internal float ЧетвертьДолиПоправкиКЦентру => четвертьДолиПоправкиКЦентру;
    internal float СредняяДоляПоправкиКЦентру => средняяДоляПоправкиКЦентру;
    internal float МаксимальнаяДоляПоправкиКЦентру => максимальнаяДоляПоправкиКЦентру;

    public void Инициализировать(Удочка владелец, Rigidbody физикаПоплавка)
    {
        удочкаСсылка = владелец;
        rb = физикаПоплавка;

        if (rb != null && rb.transform.parent != null)
            rb.transform.SetParent(null, true);

        GetComponent<ОбработкаПоверхностиПоплавка>()?.ОтключитьСтолкновенияСИгроком();
    }

    internal void ОстановитьКорутину(Coroutine корутина)
    {
        if (корутина != null)
            StopCoroutine(корутина);
    }

    void Awake()
    {
        if (GetComponent<ОбработкаПоверхностиПоплавка>() == null)
            gameObject.AddComponent<ОбработкаПоверхностиПоплавка>();
        if (GetComponent<СсылкиПоплавка>() == null)
            gameObject.AddComponent<СсылкиПоплавка>();
        удочкаСсылка = GetComponentInParent<Удочка>();
        if (удочкаСсылка == null)
        {
            GameObject палка = GameObject.Find("Удачка");
            if (палка != null)
                удочкаСсылка = палка.GetComponent<Удочка>();
        }

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        смещениеНадВодой = Mathf.Min(смещениеНадВодой, -0.08f);

        моделлер = FindObjectOfType<МоделлерЛовли>();

        управление = FindObjectOfType<УправлениеПоплавком>();

        if (Интерфейс == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "ИнтерфейсСтрелок")
                {
                    Интерфейс = go;
                    break;
                }
            }

        }

        if (Слайд == null)
        {
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name == "ОбщийСлайд")
                {
                    Слайд = go;
                    break;
                }
            }

        }

    }

    void FixedUpdate()
    {
        Корень.ОбновитьПлавнуюПоправкуВПолёте();
    }

    void Update()
    {

        if(удочкаСсылка.заброшено == false)
        {
            стрелка.SetActive(false);
            Слайдер.SetActive(false);
            Интерфейс.SetActive(false);
            Слайд.SetActive(false);
            Клев = false;
            КлевоеМесто = false;
            УправлениеСостоянием.находитсяНаВоде = false;
            УправлениеСостоянием.скоростьПоВертикали = 0f;
            УправлениеСостоянием.естьПоследняяВысотаВоды = false;

        }
      
    }

    void OnTriggerEnter(Collider other)
    {
    if (КлевоеМесто)
            return;

        if (other.CompareTag("КлевоеМесто") && !КлевоеМесто)
        {
            Корень.ОстановитьОтложенныйСтартЛовли();
            if (ИдётТекущийЦиклЛовли())
                return;

            УправлениеСостоянием.находитсяНаВоде = true;
            УправлениеСостоянием.скоростьПоВертикали = 0f;
            КлевоеМесто = true;

            стрелка.SetActive(true);
            if (удочкаСсылка == null || !удочкаСсылка.заброшено)
                return;
            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
            Rigidbody rb = удочкаСсылка.поплавокRb;
            if (rb != null)
            {
                if (Клев == false)
                {

                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.useGravity = false;
                    rb.isKinematic = true;
                }

                if (удочкаСсылка.joint != null)
                {
                    Destroy(удочкаСсылка.joint);
                    удочкаСсылка.joint = null;
                }

            }

            удочкаСсылка.столкнулсяСЗемлей = true;

            ПлавноУдалить плавноУдалить = other.GetComponent<ПлавноУдалить>();
            if (плавноУдалить != null)
            {
                плавноУдалить.НачатьУдаление();
            }

            моделлер?.ОстановитьОжиданиеПоклевки();
            if (управление != null)
                управление.удочка = удочкаСсылка;

            if (моделлер != null)
            {
                моделлер.НачатьЛовлюВКлевомМесте(удочкаСсылка);
                GetComponent<СсылкиПоплавка>()?.ПередатьСсылкиВПереходник();
                моделлер.моделлер?.Подсекание();
            }

            return;
        }

        if (other.CompareTag("Пол"))
        {
            GetComponent<ОбработкаПоверхностиПоплавка>()?.ОбработатьКасаниеСуши();
            return;
        }

        if (other.CompareTag("Море") && !КлевоеМесто && !УправлениеСостоянием.находитсяНаВоде &&
            удочкаСсылка != null && удочкаСсылка.заброшено)
        {
            if (GetComponent<ОбработкаПоверхностиПоплавка>() != null && GetComponent<ОбработкаПоверхностиПоплавка>().ПоплавокНадСушей())
            {
                GetComponent<ОбработкаПоверхностиПоплавка>()?.ОбработатьКасаниеСуши();
                return;
            }

            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
           
            ОбработатьВходВВоду();

        }
    }

    private void ОбработатьВходВВоду()
    {
        УправлениеСостоянием.находитсяНаВоде = true;
        УправлениеСостоянием.скоростьПоВертикали = 0f;
        УправлениеСостоянием.естьПоследняяВысотаВоды = false;

        Корень.ИсключитьИзСтороннейПлавучести(удочкаСсылка != null ? удочкаСсылка.поплавокRb : this.rb);

        стрелка.SetActive(true);
        if (удочкаСсылка == null || !удочкаСсылка.заброшено)
            return;

        Rigidbody rb = удочкаСсылка.поплавокRb;
        if (rb != null)
        {
            if (Клев == false)
            {
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Бульк", transform.position);

                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
            }

            if (удочкаСсылка.joint != null)
            {
                Destroy(удочкаСсылка.joint);
                удочкаСсылка.joint = null;
            }

            УправлениеСостоянием.выполняетсяПоправкаВПолёте = false;
            Vector3 pos = rb.position;
            pos.y += смещениеНадВодой;
            rb.position = pos;
        }
      
        удочкаСсылка.столкнулсяСЗемлей = true;
        управление.удочка = удочкаСсылка;
        Корень.ЗапуститьОтложенныйСтартЛовли();
    }

    private bool ИдётТекущийЦиклЛовли()
    {
        if (моделлер != null && моделлер.ловляНачалась)
            return true;

        if (управление != null &&
            (управление.БлокироватьРучнойВозврат ||
             управление.ловляУжеЗавершена ||
             управление.ВыполняетсяПодплытиеКБерегу))
            return true;

        if (Корень.выполняетсяПодплытиеКБерегу)
            return true;

        return удочкаСсылка != null && удочкаСсылка.возвратАктивен;
    }

    public void OnDisable()
    {
        УправлениеСостоянием.находитсяНаВоде = false;
        УправлениеСостоянием.выполняетсяАнимацияКлева = false;
        Корень.ОстановитьПодплытиеКБерегу();
        Корень.ПрерватьАнимациюКлева();
        УправлениеСостоянием.скоростьПоВертикали = 0f;
        Слайдер.SetActive(false);
        стрелка.SetActive(false);
        Интерфейс.SetActive(false);
        Слайд.SetActive(false);
        Клев = false;

            foreach (var water in FindObjectsOfType<WaterGravity>())
            {
                foreach (var s in water.tagSettings)
                    s.objectsInWater.Remove(GetComponent<Rigidbody>());
            }
        
    }
}