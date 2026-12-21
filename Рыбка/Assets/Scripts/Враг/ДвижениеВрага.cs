using System.Collections;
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
    НпсВраг,  // обычное поведение
    Враг      // с появлением и плюхом
}
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class ДвижениеВрага : MonoBehaviour
{
    [Header("Цель")]
    public Transform игрок;

    [Header("Скорость")]
    public float скорость = 2f;

    [Header("Дистанции")]
    public float минимальнаяДистанция = 1.5f; // для движения
    public float дистанцияАтаки = 1f; // зона входа в атаку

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

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        rb.freezeRotation = true;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();
        rb.freezeRotation = true;


        if (типВрага == ТипВрага.Враг && !появление.появился)
        {
            появление.ЗапуститьПоявление();
        }

        GameObject playerGO = GameObject.Find("Player");
       

        игрок = playerGO.transform; 
    }
    

    void FixedUpdate()
    {

        if (получениеУрона.таймерРанения > 0f)
            получениеУрона.таймерРанения -= Time.fixedDeltaTime;
        if (атака.таймерКулдауна > 0f)
            атака.таймерКулдауна -= Time.fixedDeltaTime;
        if (станХит.оглушить)
        {
            
            return;
        }

        if (получениеУрона.вСтане ||
       состояние == СостояниеВрага.Ранен ||
       состояние == СостояниеВрага.Смерть)
        {
          
            return;
        }
        if (получениеУрона.смерть)
        {

            return;
        }
        if (появление.вПроцессеПоявления)
        {
           
            return; // полностью блокируем AI
        }
        if (игрок == null)
        {
            состояние = СостояниеВрага.Покой;
            ПлавноСменитьАнимацию("Айдл", 0.2f);
            return;
        }
     
      
      

       
     
        // Если враг в процессе атаки — не делаем ничего
        if (атака.атакует)
            return;

        Vector3 toPlayer = игрок.position - rb.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance <= дистанцияАтаки && атака.таймерКулдауна <= 0f)
        {
            атака.АтаковатьИгрока();
            return;
        }
        switch (состояние)
        {
            case СостояниеВрага.Покой:
                ПлавноСменитьАнимацию("Айдл", 0.2f);
                if (distance > минимальнаяДистанция)
                    состояние = СостояниеВрага.Движение;
                break;

            case СостояниеВрага.Движение:

                // ДАЛЕКО — БЕЖИМ
                if (distance > минимальнаяДистанция)
                {
                    ДвигатьсяКИгроку(toPlayer);
                    ПлавноСменитьАнимацию("Бег", 0.2f);
                }
                // БЛИЗКО — СТОИМ И ЖДЁМ
                else
                {
                    ПлавноСменитьАнимацию("Айдл", 0.2f);
                }

                break;

            case СостояниеВрага.Атака:
                break; // управление атакой в корутине
        }
    }
    

    void ДвигатьсяКИгроку(Vector3 toPlayer)
    {
        Vector3 move = toPlayer.normalized * скорость * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + move);

        Quaternion targetRot = Quaternion.LookRotation(toPlayer);
        rb.MoveRotation(Quaternion.Slerp(
            rb.rotation,
            targetRot,
            8f * Time.fixedDeltaTime
        ));
    }


    public void ПлавноСменитьАнимацию(string новая, float duration)
    {
        if (текущаяАнимация == новая) return;
        animator.CrossFade(новая, duration);
        текущаяАнимация = новая;
    }

    public void УвиделИгрока(Transform цель)
    {
        игрок = цель;
        состояние = СостояниеВрага.Движение;
    }

    public void ПотерялИгрока()
    {
        игрок = null;
        состояние = СостояниеВрага.Покой;
    }
}