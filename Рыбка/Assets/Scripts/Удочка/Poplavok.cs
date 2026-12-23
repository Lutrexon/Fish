using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Poplavok : MonoBehaviour
{
    public Удочка удочкаСсылка;
    public МоделлерЛовли моделлер;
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
    [SerializeField, Range(0f, 0.4f), Tooltip("Насколько центр поплавка погружён ниже поверхности воды.")]
    private float глубинаПогружения = 0.14f;
    [SerializeField, Min(0.03f), Tooltip("Время плавного следования за гребнями волн.")]
    private float плавностьСледованияЗаВолной = 0.2f;
    [SerializeField, Min(0.1f), Tooltip("Ограничение скорости вертикального следования, чтобы поплавок не дёргался.")]
    private float максимальнаяСкоростьСледования = 3.5f;

    private ScriptedShorelineWaves источникВолн;
    private bool находитсяНаВоде;
    private bool находилсяВВодеДоВхода;
    private float скоростьПоВертикали;



    void Awake()
    {
        // ---- поиск удочки ----
        удочкаСсылка = GetComponentInParent<Удочка>();
        if (удочкаСсылка == null)
        {
            GameObject палка = GameObject.Find("Удачка");
            if (палка != null)
                удочкаСсылка = палка.GetComponent<Удочка>();
        }

        if (rb == null)
            rb = GetComponent<Rigidbody>();
        источникВолн = FindObjectOfType<ScriptedShorelineWaves>();

        // ---- поиск наблюдателя ----
        моделлер = FindObjectOfType<МоделлерЛовли>();

        // ---- автоматический поиск интерфейсов ----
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

            if (Интерфейс == null)
                Debug.LogWarning("Не найден объект 'ИнтерфейсСтрелок' даже среди неактивных!");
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

            if (Слайд == null)
                Debug.LogWarning("Не найден объект 'ОбщийСлайд' даже среди неактивных!");
        }


    }

    void FixedUpdate()
    {
        ОбновитьПоложениеПоВолнам();
    }

    private void ОбновитьПоложениеПоВолнам()
    {
        if (!находитсяНаВоде || Клев || КлевоеМесто || удочкаСсылка == null || !удочкаСсылка.заброшено)
            return;

        if (источникВолн == null)
            источникВолн = FindObjectOfType<ScriptedShorelineWaves>();
        if (источникВолн == null)
            return;

        Transform цель = удочкаСсылка.поплавокTransform != null
            ? удочкаСсылка.поплавокTransform
            : transform;
        Rigidbody физика = удочкаСсылка.поплавокRb != null
            ? удочкаСсылка.поплавокRb
            : rb;
        if (физика == null)
            return;

        // В обычном режиме поплавок остаётся под управлением поверхности воды.
        // Не даём случайному переключению Rigidbody вернуть гравитационное падение.
        if (!физика.isKinematic && !Клев)
        {
            физика.velocity = Vector3.zero;
            физика.angularVelocity = Vector3.zero;
            физика.useGravity = false;
            физика.isKinematic = true;
        }

        if (!физика.isKinematic)
            return;

        if (!источникВолн.TryGetSurfaceHeight(физика.position, out float высотаВоды))
            return;

        float целеваяВысота = высотаВоды - глубинаПогружения;
        float новаяВысота = Mathf.SmoothDamp(
            физика.position.y,
            целеваяВысота,
            ref скоростьПоВертикали,
            Mathf.Max(0.03f, плавностьСледованияЗаВолной),
            Mathf.Max(0.1f, максимальнаяСкоростьСледования),
            Time.fixedDeltaTime);

        Vector3 новаяПозиция = физика.position;
        новаяПозиция.y = новаяВысота;
        физика.MovePosition(новаяПозиция);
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

        }
        // Запоминаем текущее состояние
      
    }

    void OnTriggerEnter(Collider other)
    {
        if (КлевоеМесто)
            return;

        if (other.CompareTag("КлевоеМесто") && !КлевоеМесто)
        {
            находитсяНаВоде = false;
            скоростьПоВертикали = 0f;
            КлевоеМесто = true;

            стрелка.SetActive(true);
            if (удочкаСсылка == null || !удочкаСсылка.заброшено)
                return;
            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
            // --- физика ---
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

                Vector3 pos = rb.position;
                pos.y += 0.05f;
                удочкаСсылка.поплавокTransform.position = pos;
            }

            удочкаСсылка.столкнулсяСЗемлей = true;



            ПлавноУдалить плавноУдалить = other.GetComponent<ПлавноУдалить>();
            if (плавноУдалить != null)
            {
                плавноУдалить.НачатьУдаление();
            }

            моделлер?.ОстановитьОжиданиеПоклевки();
            // ---- старт ловли ----
            моделлер?.моделлер.Подсекание();









            return;
        }


        if (other.CompareTag("Пол"))
        {
            находитсяНаВоде = false;
            скоростьПоВертикали = 0f;
         
            
            // --- физика ---
            Rigidbody rb = удочкаСсылка.поплавокRb;
            if (rb != null)
            {
                if(Клев == false)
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

                Vector3 pos = rb.position;
                pos.y += 0.05f;
                удочкаСсылка.поплавокTransform.position = pos;
            }
            return;


        }

        if (other.CompareTag("Вода") && !КлевоеМесто && удочкаСсылка.заброшено)
        {
            удочкаСсылка.поплавок = this;
            моделлер.активнаяУдочка = удочкаСсылка;
            print("Блин");
            ОбработатьВходВВоду();

        }
    }



    private void ОбработатьВходВВоду()
    {
        находилсяВВодеДоВхода = находитсяНаВоде;
        находитсяНаВоде = true;
        скоростьПоВертикали = 0f;
        Rigidbody телоПоплавка = удочкаСсылка != null ? удочкаСсылка.поплавокRb : rb;
        ИсключитьИзСтороннейПлавучести(телоПоплавка);
        стрелка.SetActive(true);
        if (удочкаСсылка == null || !удочкаСсылка.заброшено)
            return;

        // --- физика ---
        if (телоПоплавка != null)
        {
            if (Клев == false)
            {
                // Несколько водных триггеров могут пересекаться: звук входа нужен один раз.
                if (!находилсяВВодеДоВхода)
                    ЗвуковойЭфект.Instance?.ПроигратьЗвук3Д("Бульк", transform.position);

                телоПоплавка.velocity = Vector3.zero;
                телоПоплавка.angularVelocity = Vector3.zero;
                телоПоплавка.useGravity = false;
                телоПоплавка.isKinematic = true;
            }

            if (удочкаСсылка.joint != null)
            {
                Destroy(удочкаСсылка.joint);
                удочкаСсылка.joint = null;
            }

            // Не поднимаем поплавок при входе в воду: высоту задаёт только сетка волн.
        }
      
        удочкаСсылка.столкнулсяСЗемлей = true;
      
        // ---- старт ловли ----
        моделлер?.НачатьЛовлю();
    }

    private void ИсключитьИзСтороннейПлавучести(Rigidbody body)
    {
        if (body == null) return;

        // Поплавком управляет только ScriptedShorelineWaves, без конкурирующих сил WaterGravity.
        foreach (var water in FindObjectsOfType<WaterGravity>())
        {
            if (water == null || water.tagSettings == null) continue;
            foreach (var setting in water.tagSettings)
                setting.objectsInWater.Remove(body);
        }
    }

    public void ДергнутьВнизВверх(float сила = 0.2f, int колВверхВниз = 3, float интервал = 0.2f, System.Action поЗавершении = null)
    {
        if (rb == null) return;
        StartCoroutine(КлевCoroutine(сила, колВверхВниз, интервал, поЗавершении));
    }

    private IEnumerator КлевCoroutine(float сила, int колВверхВниз, float интервал, System.Action поЗавершении)
    {
      
        rb.isKinematic = false;
        Vector3 стартPos = rb.position;

        for (int i = 0; i < колВверхВниз; i++)
        {
            // плавно вниз
            float время = 0f;
            while (время < интервал)
            {
                rb.position = Vector3.Lerp(стартPos, стартPos - Vector3.up * сила, время / интервал);
                время += Time.deltaTime;
                yield return null;
            }

            // плавно вверх
            время = 0f;
            while (время < интервал)
            {
                rb.position = Vector3.Lerp(стартPos - Vector3.up * сила, стартPos, время / интервал);
                время += Time.deltaTime;
                yield return null;
            }
        }

        rb.position = стартPos;
       
      
        // вызываем callback после окончания дерганий
        поЗавершении?.Invoke();
    }
    public void OnDisable()
    {
        находитсяНаВоде = false;
        скоростьПоВертикали = 0f;
        Слайдер.SetActive(false);
        стрелка.SetActive(false);
        Интерфейс.SetActive(false);
        Слайд.SetActive(false);
        Клев = false;

       
            // Убираем этот объект из всех водных списков
            foreach (var water in FindObjectsOfType<WaterGravity>())
            {
                foreach (var s in water.tagSettings)
                    s.objectsInWater.Remove(GetComponent<Rigidbody>());
            }
        
    }
}