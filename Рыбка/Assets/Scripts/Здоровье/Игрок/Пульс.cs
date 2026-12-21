using System.Collections;
using UnityEngine;

public class Пульс : MonoBehaviour
{
    public Animator пульс;
    public bool cмотрюНаПульс;
    public bool Заглушка;

    private Coroutine корутинаОпускания;

    void Start()
    {
        if (корутинаОпускания != null)
            StopCoroutine(корутинаОпускания);
    }

    void Update()
    {
        if (Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.pulseKey))
        {
            // ⚡ МОМЕНТАЛЬНО перебиваем таймер
            if (корутинаОпускания != null)
            {
                StopCoroutine(корутинаОпускания);
                корутинаОпускания = null;
            }

            Заглушка = false;

            if (!cмотрюНаПульс)
            {
                пульс.Play("Поднять");
                cмотрюНаПульс = true;
            }
            else
            {
                пульс.Play("Опустить");
                cмотрюНаПульс = false;
            }
        }
    }

    public void ОпуститьПульс()
    {
        Заглушка = true;
        пульс.Play("ОпуститьБ");

        if (корутинаОпускания != null)
            StopCoroutine(корутинаОпускания);

        корутинаОпускания = StartCoroutine(ОпуститьСПаузой());
    }

    IEnumerator ОпуститьСПаузой()
    {
        yield return new WaitForSeconds(0.5f);
        cмотрюНаПульс = false;
        корутинаОпускания = null;
    }
}