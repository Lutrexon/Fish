using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MasterTaskController : MonoBehaviour
{

    public —истемаћастера система;
    public –асчетћастера расчет;
    public bool идетЎтраф = false;

    [Header("—лайдеры анимаци€")]
    public float предслайдер—корость = 2f; // скорость движени€ ѕредслайдера
    public float поплавок—корость = 1.5f;   // скорость движени€ —лайдераѕоплавка
    public float задержкаѕоплавка = 0.4f;   // задержка перед началом движени


    public void ”становить÷ель—лайдеров(float целевое«начение)
    {
        if (идетЎтраф) return;
        // —тартуем корутину дл€ ѕредслайдера
        StopCoroutine("јнимироватьѕредслайдер");
        StartCoroutine(јнимироватьѕредслайдер(целевое«начение));
    }

    public IEnumerator јнимироватьѕредслайдер(float цель)
    {
        расчет.блокироватьЎтраф = true;

        float текущее = система.ѕредслайдер.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдер—корость * Time.deltaTime);
            система.ѕредслайдер.value = текущее;
            yield return null;
        }

        //  огда ѕредслайдер достиг цели, запускаем —лайдерѕоплавка с задержкой
        yield return new WaitForSeconds(задержкаѕоплавка);
        StopCoroutine("јнимироватьѕоплавок");
        StartCoroutine(јнимироватьѕоплавок(цель));
        расчет.блокироватьЎтраф = false;
    }

    public IEnumerator јнимироватьѕоплавок(float цель)
    {
        float текущее = система.—лайдерѕоплавка.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, поплавок—корость * Time.deltaTime);
            система.—лайдерѕоплавка.value = текущее;

            yield return null;
        }
    }

    public void ”становить÷ель—лайдеров2(float целевое«начение)
    {
        if (идетЎтраф) return;
        StopCoroutine("јнимироватьѕредслайдер2");
        StartCoroutine(јнимироватьѕредслайдер2(целевое«начение));
    }

    public IEnumerator јнимироватьѕредслайдер2(float цель)
    {
        расчет.блокироватьЎтраф = true;
        float текущее = система.ѕредслайдер2.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдер—корость * Time.deltaTime);
            система.ѕредслайдер2.value = текущее;
            yield return null;
        }

        yield return new WaitForSeconds(задержкаѕоплавка);

        StopCoroutine("јнимироватьѕоплавок2");
        StartCoroutine(јнимироватьѕоплавок2(цель));
        расчет.блокироватьЎтраф = false;
    }

    public IEnumerator јнимироватьѕоплавок2(float цель)
    {
        float текущее = система.—лайдерѕоплавка2.value;

        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, поплавок—корость * Time.deltaTime);
            система.—лайдерѕоплавка2.value = текущее;
            yield return null;
        }
    }
    public IEnumerator јнимироватьЎтрафѕредслайдер(float цель)
    {
        идетЎтраф = true;
        yield return new WaitForSeconds(задержкаѕоплавка);

        float текущее = система.ѕредслайдер.value;
        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдер—корость * Time.deltaTime);
            система.ѕредслайдер.value = текущее;
            yield return null;
        }
        идетЎтраф = false;
    }

    public IEnumerator јнимироватьЎтрафѕредслайдер2(float цель)
    {
        yield return new WaitForSeconds(задержкаѕоплавка);

        float текущее = система.ѕредслайдер2.value;
        while (!Mathf.Approximately(текущее, цель))
        {
            текущее = Mathf.MoveTowards(текущее, цель, предслайдер—корость * Time.deltaTime);
            система.ѕредслайдер2.value = текущее;
            yield return null;
        }
    }
}
