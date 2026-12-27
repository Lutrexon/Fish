using System.Collections.Generic;
using UnityEngine;

public class Grabber : MonoBehaviour
{
    [Header("🔧 Настройки захвата")]
    public Transform точкаДержания;
    public PlayerMovment playerMovement;
    public ИгрокКамера камера;

    [Header("📏 Дистанции и силы")]
    public float силаТяги = 150f;
    public float максимальнаяДистанция = 5f;
    public float максДистанцияДержания = 3f;
    public float силаБроска = 15f;
    public float скоростьСледования = 25f;
    public float максСкорость = 20f;
    public float буферДоСтены = 0.02f;
    public LayerMask маскаКоллизий;
    

    [Header("⚙️ Работа в рантайме")]
    [HideInInspector] public bool режимВращения = false;
    [HideInInspector] public Rigidbody удерживаемыйRB;
    [HideInInspector] public Collider удерживаемыйКоллайдер;
    public float расстояниеДержания = 2f;
    [HideInInspector] public Quaternion сохранённоеВращение;
    public Collider playerCollider;
    [HideInInspector] public bool isIgnoringCollision = false;

    [Header("🌀 Управление вращением")]
    [HideInInspector] public float мышьX;
    [HideInInspector] public float мышьY;
    private bool хотимВращать = false;
    [HideInInspector] public Vector3 желаемаяТочка;
    private Vector3 плавнаяТочкаДержания;

    [HideInInspector] public bool записатьСохранённоеВращение = false;

    [Header("🌀 Механики")]
    public БроситьПредмет бросить;
    public ВзятьПредмет взять;
    public ОтпуститьПредмет отпустить;
    public Dictionary<Transform, int> сохранённыеСлои = new Dictionary<Transform, int>();

    [Header("🟢 Состояние взаимодействия")]
    public bool можноВзять;
    public Rigidbody текущийRB;
    public Collider текущийКоллайдер;

    void Awake()
    {
        желаемаяТочка = точкаДержания.position;
        плавнаяТочкаДержания = желаемаяТочка;
    }



    void OnTriggerStay(Collider other)
    {
        // Для подбора используем физический коллайдер предмета.
        // Большие дочерние триггеры (например, зона заполнения краболовки)
        // не должны подменять его в удерживаемомКоллайдер.
        if (other == null || other.isTrigger)
            return;

        if (other.CompareTag("Предмет") || other.CompareTag("Краболовка") || other.CompareTag("Сундук"))
        {
            Rigidbody rb = other.attachedRigidbody;




            можноВзять = true;
            текущийRB = rb;
            текущийКоллайдер = other;
        }
          

       
    }

    void OnTriggerExit(Collider other)
    {
        if (other == текущийКоллайдер)
        {
            можноВзять = false;
            текущийRB = null;
            текущийКоллайдер = null;
        }
    }


    void Update()
    {
        камера.canMove = !режимВращения;

        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.TakeKey)) 
        {
            if (удерживаемыйRB == null) взять.ПопробоватьВзять();
            else отпустить.Отпустить();
        }


        bool былоВращение = режимВращения;
        режимВращения = Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.TwirlKey); 

        if (удерживаемыйRB != null && режимВращения && !былоВращение)
        {
            удерживаемыйRB.angularVelocity = Vector3.zero;
            удерживаемыйRB.velocity = Vector3.zero;
            сохранённоеВращение = удерживаемыйRB.rotation;
        }

        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.ThrowKey)) 
        {
            if (удерживаемыйRB != null)
                бросить.Бросить();
        }



        // Smooth движение точки (анти-дёрганье)
        желаемаяТочка = точкаДержания.position;
        плавнаяТочкаДержания = Vector3.Lerp(плавнаяТочкаДержания, желаемаяТочка, Time.deltaTime * 15f);
    }

    void FixedUpdate()
    {
        if (удерживаемыйRB == null) return;

        float текущееРасстояние = Vector3.Distance(удерживаемыйRB.position, transform.position);
        if (текущееРасстояние > максДистанцияДержания)
        {
            отпустить.Отпустить();
            return;
        }

        Vector3 целеваяПозиция = КлэмпанутьПоКоллизиям(удерживаемыйRB.position, плавнаяТочкаДержания);
        ПереместитьКЦели(целеваяПозиция);

        // --- вращение только если зажали колесико ---
        if (удерживаемыйRB != null && режимВращения)
        {
            Vector2 вводМыши = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            if (вводМыши.sqrMagnitude > 0.001f)
            {
                Quaternion вращениеПоX = Quaternion.AngleAxis(вводМыши.x * 5f, Vector3.up);
                Quaternion вращениеПоY = Quaternion.AngleAxis(-вводМыши.y * 5f, Vector3.right);
                Quaternion итоговое = вращениеПоX * вращениеПоY;

                // вращаем относительно текущего сохранённого вращения, а не добавляем на физическое
                удерживаемыйRB.MoveRotation(итоговое * сохранённоеВращение);

                // обновляем сохранённое вращение
                сохранённоеВращение = удерживаемыйRB.rotation;
            }
        }
    }

    void ПереместитьКЦели(Vector3 целеваяПозиция)
    {
        if (удерживаемыйRB == null) return;

        Vector3 кЦели = целеваяПозиция - удерживаемыйRB.position;
        Vector3 желаемаяСкорость = кЦели * скоростьСледования;
        if (желаемаяСкорость.magnitude > максСкорость)
            желаемаяСкорость = желаемаяСкорость.normalized * максСкорость;

        удерживаемыйRB.velocity = желаемаяСкорость;
    }

    Vector3 КлэмпанутьПоКоллизиям(Vector3 старт, Vector3 цель)
    {
        if (удерживаемыйКоллайдер == null) return цель;

        float радиус = Mathf.Max(удерживаемыйКоллайдер.bounds.extents.x,
                                 Mathf.Max(удерживаемыйКоллайдер.bounds.extents.y, удерживаемыйКоллайдер.bounds.extents.z));

        Vector3 направление = цель - старт;
        float дистанция = направление.magnitude;
        if (дистанция < 0.0001f) return старт;

        направление /= дистанция;

        if (Physics.SphereCast(старт, радиус, направление, out RaycastHit hit, дистанция, маскаКоллизий, QueryTriggerInteraction.Ignore))
        {
            return hit.point - направление * (радиус + буферДоСтены);
        }

        return цель;
    }
}