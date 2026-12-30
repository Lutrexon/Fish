using System.Collections;
using UnityEngine;

[RequireComponent(typeof(КорневаяСистемаУдочки))]
public class Удочка : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform tipPoint;
    [Header("Источник выброса добычи (объект удочки, не поплавок)")]
    public Transform точкаВыбросаДобычи;
    public GameObject поплавокPrefab;
    public LineRenderer нитка;
    public Camera playerCamera;
    public Poplavok поплавок;
    public GameObject игровойРодительОбщий;
    public УдочкаАнимация анимация;
    public СтопДляИнвентаря инвентарь;
    public СкриптДляНажатияНаКлавиши скрипт;
    [Header("Дочерний объект поплавка")]
    public Transform поплавская;

    [Header("Корневая система")]
    [SerializeField] private КорневаяСистемаУдочки корневаяСистема;

    public КорневаяСистемаУдочки КорневаяСистема => ПолучитьКорневуюСистему();

    internal Vector3 СмещениеВозвратаВЛокальныхКоординатахTip
    {
        get => смещениеВозвратаВЛокальныхКоординатахTip;
        set => смещениеВозвратаВЛокальныхКоординатахTip = value;
    }

    private КорневаяСистемаУдочки ПолучитьКорневуюСистему()
    {
        if (корневаяСистема == null)
            корневаяСистема = GetComponent<КорневаяСистемаУдочки>();
        if (корневаяСистема != null)
            корневаяСистема.Инициализировать(this);
        return корневаяСистема;
    }

    internal void СброситьОтслеживаниеДвиженияTip()
    {
        предыдущаяПозицияTip = tipPoint.position;
        сглаженнаяСкоростьTip = Vector3.zero;
    }

    [Header("Поплавок")]
    public Rigidbody поплавокRb;
    public Transform поплавокTransform;
    public SpringJoint joint;
    public bool заброшено;

    private Vector3 предыдущаяПозицияTip;
    private Vector3 сглаженнаяСкоростьTip;

    private Vector3 смещениеВозвратаВЛокальныхКоординатахTip;

    private float времяТекущегоВозврата;
    private const float ДлительностьПлавногоВозврата = 0.35f;

    public float текущаяСила;
    public bool заряжается = false;
    public bool столкнулсяСЗемлей = false;

    [Header("UI")]
    public СлайдерМощности слайдерМощности;

    public bool возвратАктивен = false;
    public Пульс пульс;

    void Start()
    {
        ПолучитьКорневуюСистему().Инициализировать(this);
        КорневаяСистема.СмещенияПоплавка.Инициализировать(this);
        КорневаяСистема.СмещенияПоплавка.смещениеВверх = КорневаяСистема.НастройкиЗаброса.МинимальнаяВысотаБроска;
        КорневаяСистема.НастройкиЛески.прогибЛески = 0f;

        var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
        поплавокTransform = obj.transform;
        поплавокRb = obj.GetComponent<Rigidbody>();
        поплавок = obj.GetComponentInChildren<Poplavok>(true);

        КорневаяСистема.ИнерцияПоплавка.Инициализировать(this);
        КорневаяСистема.УправлениеПолётомПоплавка.Инициализировать(this);

        if (поплавок != null && поплавокRb != null)
            поплавок.Инициализировать(this, поплавокRb);

        КорневаяСистема.СмещенияПоплавка.НастроитьТочкуКрепленияЛески();

        поплавская = поплавокTransform.Find("Поплавская");

        поплавокRb.isKinematic = true;
        поплавокRb.useGravity = false;
        поплавокRb.interpolation = RigidbodyInterpolation.None;

        поплавокRb.constraints |= RigidbodyConstraints.FreezeRotation;
        Vector3 target = КорневаяСистема.СмещенияПоплавка.ПолучитьПозициюСледования();

        поплавокRb.position = target;

        КорневаяСистема.ИнерцияПоплавка.ПрикрепитьПоплавокККамере();

        предыдущаяПозицияTip = tipPoint.position;
        сглаженнаяСкоростьTip = Vector3.zero;
        КорневаяСистема.ИнерцияПоплавка.СброситьИнерциюОтПоворотаКамеры();
    }

    void FixedUpdate()
    {
        КорневаяСистема.УправлениеПолётомПоплавка.ОбновитьДополнительнуюГравитацию();

    }

    void Update()
    {

        if (возвратАктивен && поплавокTransform != null)
        {
            ПолучитьКорневуюСистему().ОбновитьЛеску();
            return;
        }

        if (инвентарь != null && инвентарь.Стоп)
        {
            ПолучитьКорневуюСистему().ОбновитьЛеску();
            return;
        }
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
        {

        }
        if (!заброшено)
        {

            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = true;
                КорневаяСистема.НастройкиЗаброса.НачатьЗаряд(ref текущаяСила);
                КорневаяСистема.СмещенияПоплавка.смещениеВверх = КорневаяСистема.НастройкиЗаброса.МинимальнаяВысотаБроска;
            }

            if (заряжается && Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                КорневаяСистема.НастройкиЗаброса.ОбновитьЗаряд(ref текущаяСила, Time.deltaTime);
            }

            if (заряжается && Input.GetKeyUp(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                заряжается = false;
                КорневаяСистема.НастройкиЗаброса.ЗавершитьЗаряд(текущаяСила);

                StartCoroutine(анимация.ЗабросСЗадержкой());
            }
        }
        else
        {
            if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ActivateKey))
            {
                УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();

                if (менеджерЛовли != null && менеджерЛовли.БлокироватьРучнойВозврат)
                {
                    ПолучитьКорневуюСистему().ОбновитьЛеску();
                    return;
                }

                if (менеджерЛовли != null)
                    менеджерЛовли.GetComponent<КорневаяСистемаУправленияПоплавком>().ОтменитьЛовлюПриРучномВозврате();

                if (анимация != null)
                    анимация.Стойка();

                Вернуть();
            }
        }

        ПолучитьКорневуюСистему().ОбновитьЛеску();

        if (столкнулсяСЗемлей)
        {
            ПолучитьКорневуюСистему().ОбновитьПростуюЛеску();
            return;
        }

        if (заброшено && joint != null)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                КорневаяСистема.НастройкиЛески.длинаЛески -= scroll * КорневаяСистема.НастройкиЛески.скоростьСматывания;
                КорневаяСистема.НастройкиЛески.длинаЛески = Mathf.Clamp(КорневаяСистема.НастройкиЛески.длинаЛески, КорневаяСистема.НастройкиЛески.минимальнаяДлинаЛески, 10f);
                joint.maxDistance = КорневаяСистема.НастройкиЛески.длинаЛески;
            }
        }
    }

    private void LateUpdate()
    {
        if (tipPoint == null || поплавокTransform == null)
            return;

        if (возвратАктивен)
        {
            КорневаяСистема.УправлениеПолётомПоплавка.ОбновитьАвтоматическийВозврат();
            ПолучитьКорневуюСистему().ОбновитьЛеску();
            return;
        }

        if (!заброшено)
        {
            КорневаяСистема.ИнерцияПоплавка.ПрикрепитьПоплавокККамере();
            ПолучитьКорневуюСистему().СледоватьЗаУдочкой();
            ПолучитьКорневуюСистему().ОбновитьЛеску();
        }
    }

    private void ОтсоединитьПоплавокОтКамеры()
    {
        if (поплавокTransform == null)
            return;

        Vector3 визуальнаяПозиция = поплавокTransform.position;
        Quaternion визуальныйПоворот = поплавокTransform.rotation;

        if (поплавокTransform.parent != null)
            поплавокTransform.SetParent(null, true);

        if (поплавокRb != null)
        {
            поплавокRb.position = визуальнаяПозиция;
            поплавокRb.rotation = визуальныйПоворот;
        }
    }

    public void Заброс()
    {
возвратАктивен = false;

        if (поплавокRb == null)
        {
            if (поплавокTransform == null)
            {
                var obj = Instantiate(поплавокPrefab, tipPoint.position, Quaternion.identity);
                поплавокTransform = obj.transform;
                поплавок = obj.GetComponentInChildren<Poplavok>(true);
            }

            поплавокRb = поплавокTransform.GetComponent<Rigidbody>();
        }

        if (поплавокRb == null)
            return;

        if (поплавок == null)
            поплавок = поплавокTransform.GetComponentInChildren<Poplavok>(true);

        Poplavok компонентPoplavokНаКорне = поплавокTransform != null
            ? поплавокTransform.GetComponent<Poplavok>()
            : null;
        Poplavok компонентPoplavokВнутри = поплавокTransform != null
            ? поплавокTransform.GetComponentInChildren<Poplavok>(true)
            : null;
        Rigidbody rigidbodyНаКорне = поплавокTransform != null
            ? поплавокTransform.GetComponent<Rigidbody>()
            : null;
        Rigidbody rigidbodyВнутри = поплавокTransform != null
            ? поплавокTransform.GetComponentInChildren<Rigidbody>(true)
            : null;

        КорневаяСистема.ИнерцияПоплавка.Инициализировать(this);

        ОтсоединитьПоплавокОтКамеры();

        if (поплавок != null)
        {
            поплавок.Инициализировать(this, поплавокRb);
            поплавок.GetComponent<КорневаяСистемаПоплавка>().СброситьСостояниеЛовли();
        }

        поплавокRb.velocity = Vector3.zero;
        поплавокRb.angularVelocity = Vector3.zero;

        поплавокTransform.localRotation = Quaternion.identity;
        поплавокRb.rotation = Quaternion.identity;
        поплавокRb.constraints |= RigidbodyConstraints.FreezeRotation;

        поплавокRb.isKinematic = false;
        поплавокRb.useGravity = true;
        поплавокRb.interpolation = RigidbodyInterpolation.Interpolate;
        столкнулсяСЗемлей = false;
        заброшено = false;

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ЗабросилиУдочку", transform.position);
        КорневаяСистема.НастройкиЛески.прогибЛески = 0.2f;

        Vector3 старт = tipPoint.position + Vector3.up * 0.2f;
        поплавокRb.position = старт;
        Physics.SyncTransforms();

        Vector3 направлениеXZ = Vector3.zero;

        НастройкиЗаброса.ПараметрыПолёта параметрыПолёта =
            КорневаяСистема.НастройкиЗаброса.РассчитатьПараметрыПолёта(текущаяСила);
        float дистанция = параметрыПолёта.Дистанция;
        float высотаДуги = параметрыПолёта.ВысотаДуги;

        if (playerCamera != null)
        {
            Vector3 направлениеКамеры = playerCamera.transform.forward;
            направлениеXZ = new Vector3(направлениеКамеры.x, 0f, направлениеКамеры.z).normalized;
        }
        else
        {
            Vector3 направление = tipPoint.forward.normalized;
            направлениеXZ = new Vector3(направление.x, 0f, направление.z).normalized;
        }

        if (направлениеXZ.sqrMagnitude < 0.001f)
            направлениеXZ = new Vector3(playerCamera != null ? playerCamera.transform.forward.x : tipPoint.forward.x,
                                       0f,
                                       playerCamera != null ? playerCamera.transform.forward.z : tipPoint.forward.z).normalized;
        if (направлениеXZ.sqrMagnitude < 0.001f)
            направлениеXZ = Vector3.forward;

        Vector3 цель = старт + направлениеXZ * дистанция;
        цель.y = старт.y;

        float g = Mathf.Max(0.1f, Mathf.Abs(Physics.gravity.y));

        float скоростьВверх = Mathf.Sqrt(2f * g * высотаДуги);
        float времяПодъёма = скоростьВверх / g;
        float дополнительнаяГравитация = КорневаяСистема.УправлениеПолётомПоплавка.РассчитатьДополнительнуюГравитацию();
        float gПриПадении = g + дополнительнаяГравитация;
        float времяПадения = Mathf.Sqrt(2f * высотаДуги / gПриПадении);
        float времяПолёта = Mathf.Max(0.05f, времяПодъёма + времяПадения);

        Vector3 скорость = направлениеXZ * (дистанция / времяПолёта)
                         + Vector3.up * скоростьВверх;

        Vector3 предполагаемаяТочкаПриводнения =
            старт + new Vector3(скорость.x, 0f, скорость.z) * времяПолёта;

        if (поплавок != null)
        {
            // Для боковой поправки используем линейную нормализацию силы,
            // не затрагивая нелинейную мощность, рассчитанную для траектории.
            float нормализованнаяСилаДляПоправки = Mathf.InverseLerp(
                КорневаяСистема.НастройкиЗаброса.МинимальнаяСилаБроска,
                КорневаяСистема.НастройкиЗаброса.МаксимальнаяСилаБроска,
                текущаяСила);

            поплавок.GetComponent<КорневаяСистемаПоплавка>().НачатьПлавнуюПоправкуВоВремяПолёта(
                playerCamera, времяПолёта,
                предполагаемаяТочкаПриводнения, нормализованнаяСилаДляПоправки);
        }
        else
        {

        }

        поплавокRb.velocity = скорость;

        if (joint == null)
        {
            joint = поплавокRb.gameObject.AddComponent<SpringJoint>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = tipPoint.position;
            joint.spring = КорневаяСистема.НастройкиЛески.жесткость;
            joint.damper = КорневаяСистема.НастройкиЛески.демпфирование;
            joint.maxDistance = КорневаяСистема.НастройкиЛески.длинаЛески;
            joint.minDistance = 0.3f;

        }

        joint.maxDistance = Mathf.Max(КорневаяСистема.НастройкиЛески.длинаЛески, дистанция + 0.5f);

        КорневаяСистема.СмещенияПоплавка.смещениеВверх = высотаДуги;

        заброшено = true;
        КорневаяСистема.НастройкиЛески.прогибЛески = 0.2f;
    }

    public void Вернуть()
    {
        if (возвратАктивен)
            return;

        if (поплавокTransform == null && поплавокRb != null)
            поплавокTransform = поплавокRb.transform;
        if (поплавокTransform == null)
            return;

        ОтсоединитьПоплавокОтКамеры();
        Vector3 текущаяПозицияВозврата = поплавокTransform.position;

        if (поплавокRb != null)
        {
            поплавокRb.position = текущаяПозицияВозврата;
            поплавокRb.rotation = поплавокTransform.rotation;
        }

        смещениеВозвратаВЛокальныхКоординатахTip =
            tipPoint.InverseTransformPoint(ПолучитьКорневуюСистему().ПолучитьПозициюВозврата());

        возвратАктивен = true;
        заряжается = false;
        заброшено = false;
        столкнулсяСЗемлей = false;
        текущаяСила = КорневаяСистема.НастройкиЗаброса.МинимальнаяСилаБроска;
        КорневаяСистема.СмещенияПоплавка.смещениеВверх = КорневаяСистема.НастройкиЗаброса.МинимальнаяВысотаБроска;
        КорневаяСистема.НастройкиЛески.прогибЛески = 0f;
        КорневаяСистема.НастройкиЛески.длинаЛески = Mathf.Max(КорневаяСистема.НастройкиЛески.минимальнаяДлинаЛески, КорневаяСистема.НастройкиЛески.длинаЛески);

        КорневаяСистема.ИнерцияПоплавка.СброситьИнерциюПрыжка();
        КорневаяСистема.ИнерцияПоплавка.СброситьИнерциюОтПоворотаКамеры();

        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (поплавокRb != null)
        {
            поплавокRb.velocity = Vector3.zero;
            поплавокRb.angularVelocity = Vector3.zero;
            поплавокRb.useGravity = false;
            поплавокRb.isKinematic = true;
            поплавокRb.interpolation = RigidbodyInterpolation.None;
        }

        if (поплавок == null)
            поплавок = поплавокTransform.GetComponentInChildren<Poplavok>(true);

        if (поплавок != null)
        {
            поплавок.GetComponent<КорневаяСистемаПоплавка>().СброситьГоризонтальнуюЦельМиниигры();
            поплавок.GetComponent<КорневаяСистемаПоплавка>().СброситьСостояниеЛовли();
        }

        if (пульс != null)
            пульс.Заглушка = false;

        if (слайдерМощности != null && слайдерМощности.слайдер != null)
            слайдерМощности.слайдер.value = КорневаяСистема.НастройкиЗаброса.МинимальнаяСилаБроска;

        ПолучитьКорневуюСистему().ОбновитьЛеску();
    }

    void OnEnable()
    {
        КорневаяСистема.НастройкиЛески.прогибЛески = 0f;
        if (анимация != null && анимация.animator != null)
            анимация.animator.Play(анимация.имяАнимацииСтойки);

        if (поплавокTransform != null)
        {
            поплавокTransform.gameObject.SetActive(true);

            if (!заброшено && !возвратАктивен)
                КорневаяСистема.ИнерцияПоплавка.ПрикрепитьПоплавокККамере();
        }
    }

    void OnDisable()
    {
        УправлениеПоплавком менеджерЛовли = FindObjectOfType<УправлениеПоплавком>();

        bool естьАктивныйЗаброс =
            заброшено ||
            возвратАктивен ||
            (поплавок != null && поплавок.GetComponent<КорневаяСистемаПоплавка>().ВыполняетсяПодплытиеКБерегу);

        if (естьАктивныйЗаброс && менеджерЛовли != null)
            менеджерЛовли.GetComponent<КорневаяСистемаУправленияПоплавком>().ОтменитьЛовлюПриУборкеУдочки(this);

        if (естьАктивныйЗаброс)
            ПолучитьКорневуюСистему().СброситьДоДефолтных();
        else if (поплавок != null)
            поплавок.GetComponent<КорневаяСистемаПоплавка>().СброситьСостояниеЛовли();

        if (поплавокTransform != null)
            поплавокTransform.gameObject.SetActive(false);
    }

}
