using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MasterTaskController : MonoBehaviour
{

    public СистемаМастера система;
    public РасчетМастера расчет;
    public bool идетШтраф = false;

    [Header("Слайдеры анимация")]
    public float предслайдерСкорость = 2f; // скорость движения Предслайдера
    public float поплавокСкорость = 1.5f;   // скорость движения СлайдераПоплавка
    public float задержкаПоплавка = 0.4f;   // задержка перед началом движени


    public void СброситьАнимацииСлайдеров()
    {
        StopCoroutine("АнимироватьПредслайдер");
        StopCoroutine("АнимироватьПоплавок");
        StopCoroutine("АнимироватьПредслайдер2");
        StopCoroutine("АнимироватьПоплавок2");
        StopCoroutine("АнимироватьШтрафПредслайдер");
        StopCoroutine("АнимироватьШтрафПредслайдер2");

        идетШтраф = false;
        if (расчет != null)
            расчет.блокироватьШтраф = false;
    }

    public void УстановитьЦельСлайдеров(float целевоеЗначение)
    {
        if (идетШтраф) return;
        // Стартуем корутину для Предслайдера
        StopCoroutine("АнимироватьПредслайдер");
        StartCoroutine(АнимироватьПредслайдер(целевоеЗначение));
    }

    public IEnumerator АнимироватьПредслайдер(float цель)
    {
        расчет.блокироватьШтраф = true;

        float текущее = система.Предслайдер.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдерСкорость * Time.deltaTime);
            система.Предслайдер.value = текущее;
            yield return null;
        }

        // Когда Предслайдер достиг цели, запускаем СлайдерПоплавка с задержкой
        yield return new WaitForSeconds(задержкаПоплавка);
        StopCoroutine("АнимироватьПоплавок");
        StartCoroutine(АнимироватьПоплавок(цель));
        расчет.блокироватьШтраф = false;
    }

    public IEnumerator АнимироватьПоплавок(float цель)
    {
        float текущее = система.СлайдерПоплавка.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, поплавокСкорость * Time.deltaTime);
            система.СлайдерПоплавка.value = текущее;

            yield return null;
        }

        система.СлайдерПоплавка.value = цель;

        // Когда завершается финальная анимация полосы поплавка,
        // гарантированно запускаем подход к берегу и показ улова.
        if (цель >= 0.999f && система != null)
        {
            система.активна = false;
            if (система.управление != null)
                система.управление.ЗавершитьМиниИгруПоСлайдеру();
        }
    }

    public void УстановитьЦельСлайдеров2(float целевоеЗначение)
    {
        if (идетШтраф) return;
        StopCoroutine("АнимироватьПредслайдер2");
        StartCoroutine(АнимироватьПредслайдер2(целевоеЗначение));
    }

    public IEnumerator АнимироватьПредслайдер2(float цель)
    {
        расчет.блокироватьШтраф = true;
        float текущее = система.Предслайдер2.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдерСкорость * Time.deltaTime);
            система.Предслайдер2.value = текущее;
            yield return null;
        }

        yield return new WaitForSeconds(задержкаПоплавка);

        StopCoroutine("АнимироватьПоплавок2");
        StartCoroutine(АнимироватьПоплавок2(цель));
        расчет.блокироватьШтраф = false;
    }

    public IEnumerator АнимироватьПоплавок2(float цель)
    {
        float текущее = система.СлайдерПоплавка2.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, поплавокСкорость * Time.deltaTime);
            система.СлайдерПоплавка2.value = текущее;
            yield return null;
        }
    }
    public IEnumerator АнимироватьШтрафПредслайдер(float цель)
    {
        идетШтраф = true;
        yield return new WaitForSeconds(задержкаПоплавка);

        float текущее = система.Предслайдер.value;
        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдерСкорость * Time.deltaTime);
            система.Предслайдер.value = текущее;
            yield return null;
        }
        идетШтраф = false;
    }

    public IEnumerator АнимироватьШтрафПредслайдер2(float цель)
    {
        yield return new WaitForSeconds(задержкаПоплавка);

        float текущее = система.Предслайдер2.value;
        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдерСкорость * Time.deltaTime);
            система.Предслайдер2.value = текущее;
            yield return null;
        }
    }
}
