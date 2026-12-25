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
    private int диагностическийНомерКорутиныЗаброса;

    public Пульс пульс;

    public IEnumerator ЗабросСЗадержкой()
    {
        int диагностическийНомер = ++диагностическийНомерКорутиныЗаброса;
        Debug.Log(
            $"[УдочкаАнимация][Корутина заброса #{диагностическийНомер}] СТАРТ. " +
            $"Анимация={name} (ID={GetInstanceID()}), " +
            $"Удочка={(удочка != null ? удочка.name + " (ID=" + удочка.GetInstanceID() + ")" : "NULL")}, " +
            $"активна={gameObject.activeInHierarchy}, задержка={задержкаБроска:F3} с",
            this);

        if (удочка == null)
        {
            Debug.LogError(
                $"[УдочкаАнимация][Корутина заброса #{диагностическийНомер}] ОТМЕНА: ссылка на Удочка == NULL.",
                this);
            yield break;
        }

        if (animator != null && !string.IsNullOrEmpty(имяАнимацииБроска))
            animator.Play(имяАнимацииБроска);

        yield return new WaitForSeconds(задержкаБроска);

        Debug.Log(
            $"[УдочкаАнимация][Корутина заброса #{диагностическийНомер}] ЗАДЕРЖКА ЗАВЕРШЕНА. " +
            $"Вызываю Удочка.Заброс(). Удочка={удочка.name} (ID={удочка.GetInstanceID()}), " +
            $"активна={удочка.gameObject.activeInHierarchy}, enabled={удочка.enabled}, " +
            $"поплавокTransform={(удочка.поплавокTransform != null ? удочка.поплавокTransform.name + " (ID=" + удочка.поплавокTransform.GetInstanceID() + ")" : "NULL")}",
            this);

        удочка.Заброс();

        Debug.Log(
            $"[УдочкаАнимация][Корутина заброса #{диагностическийНомер}] Удочка.Заброс() ЗАВЕРШИЛСЯ.",
            this);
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
