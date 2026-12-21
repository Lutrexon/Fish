using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class УдочкаАнимация : MonoBehaviour
{
    [Header("Ссылки")]
    public Удочка удочка;
    public УправлениеПоплавком управление;
    [Header("Анимации")]
    public Animator animator;
    public string имяАнимацииБроска = "Fall";
    public string имяАнимацииСтойки = "Idle";
    public string имяАнимацииПодсекания = "Idle";
    public string имяАнимацииПодсекания2 = "Idle2";


    [Header("Задержка броска")]
    public float задержкаБроска = 0.5f;
    public float задержкаПодсекания = 0.4f;
    private bool подсечено = false;

    public Пульс пульс;

    public IEnumerator ЗабросСЗадержкой()
    {
        if (animator != null && !string.IsNullOrEmpty(имяАнимацииБроска))
            animator.Play(имяАнимацииБроска);

        yield return new WaitForSeconds(задержкаБроска);
        удочка.Заброс();
    }
    public void Стойка()
    {

        animator.Play(имяАнимацииСтойки);
        пульс.Заглушка = false;

    }
    private void Update()
    {
        if (удочка.заброшено && управление.Управление)
        {
            if (!подсечено)
            {
                подсечено = true;
                StartCoroutine(Подсечка());
              
            }
        }
        else
        {
            if (подсечено)
            {
                подсечено = false;
                animator.Play(имяАнимацииСтойки);
            }
            
        }
    }
    private IEnumerator Подсечка()
    {
        // первая анимация
        animator.Play(имяАнимацииПодсекания);

        пульс.ОпуститьПульс();
      

        // ждём 0.4 секунды
        yield return new WaitForSeconds(задержкаПодсекания);

        // вторая анимация
        animator.Play(имяАнимацииПодсекания2);
    }
}
