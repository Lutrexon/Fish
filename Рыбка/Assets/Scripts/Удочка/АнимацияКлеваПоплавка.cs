using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(УправлениеСостояниемПоплавка))]
public class АнимацияКлеваПоплавка : MonoBehaviour
{
    private Poplavok поплавок;
    private УправлениеСостояниемПоплавка состояние;

    private void ОбновитьСсылки()
    {
        if (поплавок == null)
            поплавок = GetComponent<Poplavok>();
        if (состояние == null)
            состояние = GetComponent<УправлениеСостояниемПоплавка>();
    }

    public void ДергнутьВнизВверх(
        float сила = 0.2f, int колВверхВниз = 3,
        float интервал = 0.2f, Action поЗавершении = null)
    {
        ОбновитьСсылки();
        if (поплавок == null || поплавок.rb == null || состояние == null)
            return;
        ПрерватьАнимациюКлева();
        состояние.корутинаКлева = StartCoroutine(
            КлевCoroutine(Mathf.Max(0f, сила), Mathf.Max(0, колВверхВниз),
                Mathf.Max(0.01f, интервал), поЗавершении));
    }

    public void ПрерватьАнимациюКлева()
    {
        ОбновитьСсылки();
        if (состояние == null)
            return;
        if (состояние.корутинаКлева != null)
        {
            StopCoroutine(состояние.корутинаКлева);
            состояние.корутинаКлева = null;
        }
        состояние.смещениеКлеваПоВертикали = 0f;
        состояние.выполняетсяАнимацияКлева = false;
    }

    private IEnumerator КлевCoroutine(
        float сила, int колВверхВниз, float интервал, Action поЗавершении)
    {
        состояние.выполняетсяАнимацияКлева = true;
        состояние.смещениеКлеваПоВертикали = 0f;
        for (int i = 0; i < колВверхВниз; i++)
        {
            float время = 0f;
            while (время < интервал)
            {
                состояние.смещениеКлеваПоВертикали = Mathf.Lerp(
                    0f, -сила, Mathf.Clamp01(время / интервал));
                время += Time.deltaTime;
                yield return null;
            }
            состояние.смещениеКлеваПоВертикали = -сила;
            время = 0f;
            while (время < интервал)
            {
                состояние.смещениеКлеваПоВертикали = Mathf.Lerp(
                    -сила, 0f, Mathf.Clamp01(время / интервал));
                время += Time.deltaTime;
                yield return null;
            }
            состояние.смещениеКлеваПоВертикали = 0f;
        }
        состояние.смещениеКлеваПоВертикали = 0f;
        состояние.выполняетсяАнимацияКлева = false;
        состояние.корутинаКлева = null;
        поЗавершении?.Invoke();
    }
}
