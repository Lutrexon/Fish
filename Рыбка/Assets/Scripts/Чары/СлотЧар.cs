using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class СлотЧар : MonoBehaviour
{
    [Header("UI")]
    public Image иконка;
    public Image подиконка;
    public Slider слайдер;
    public TMP_Text текстДлительности;
    public CanvasGroup canvasGroup;

    public float длительность;


    public float текущееВремя;
    public Кровотечение эффект;

    public Чары текущаяЧара;
    bool умирает = false;
    public Color малоВремени;
    public int ТекущийТир { get; set; } = 1;
    public System.Action<СлотЧар> OnDestroyCallback;

    [Header("Размер")]
    public Vector3 стартовыйРазмер = Vector3.one;

    public void ПовыситьТир()
    {
        if (текущаяЧара == null || текущаяЧара.тиры.Count == 0)
            return;

        // Ищем следующий тир
        ТирЧары следующийТир = текущаяЧара.тиры.Find(t => t.номерТира == ТекущийТир + 1);

        if (следующийТир != null)
        {
            ТекущийТир = следующийТир.номерТира;
            иконка.sprite = следующийТир.иконка;
            подиконка.sprite = следующийТир.иконка;

            // 🔥 Повышаем тир и в эффекте
            if (эффект != null)
            {
                эффект.ПовыситьТирСлота(ТекущийТир);
            }
        }
        StartCoroutine(АнимацияПоявления());
    }

    public void Инициализировать(Чары чар)
    {
        transform.localScale = стартовыйРазмер;
        текущаяЧара = чар;

        иконка.sprite = чар.иконка;
        подиконка.sprite = чар.иконка;

        длительность = чар.длительность;
        текущееВремя = длительность;

        слайдер.maxValue = длительность;
        слайдер.value = длительность;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        ОбновитьТекст();

        StartCoroutine(АнимацияПоявления()); // 🔥 ВОТ ЭТО НОВОЕ
    }
    IEnumerator АнимацияПоявления()
    {
        float время = 0.3f;
        float t = 0;

        Vector3 конечныйРазмер = стартовыйРазмер;

        transform.localScale = Vector3.zero;

        if (canvasGroup != null)
            canvasGroup.alpha = 0;

        while (t < время)
        {
            t += Time.deltaTime;
            float прогресс = t / время;

            float p = EaseOutBack(прогресс);

            transform.localScale = Vector3.LerpUnclamped(Vector3.zero, конечныйРазмер, p);

            if (canvasGroup != null)
                canvasGroup.alpha = прогресс;

            yield return null;
        }

        transform.localScale = конечныйРазмер;

        if (canvasGroup != null)
            canvasGroup.alpha = 1;
    }
    float EaseOutBack(float x)
    {
        float c1 = 1.70158f;
        float c3 = c1 + 1f;

        return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
    }
    public bool ЭтоТаЖеЧара(Чары чар)
    {
        return текущаяЧара == чар;
    }

    public void ОбновитьВремя(float новоеВремя)
    {
        текущееВремя = новоеВремя;
        длительность = новоеВремя;

        слайдер.maxValue = длительность;
    }

    void Update()
    {
        if (умирает) return;

        текущееВремя -= Time.deltaTime;

        слайдер.value = текущееВремя;
        ОбновитьТекст();

        if (текущееВремя <= 10)
        {
            текстДлительности.color = малоВремени;
        }
        else
        {
            текстДлительности.color = Color.white;
        }

        if (текущееВремя <= 0)
        {
            StartCoroutine(АнимацияУдаления());
        }
    }

    void ОбновитьТекст()
    {
        int время = Mathf.CeilToInt(текущееВремя);

        int минуты = время / 60;
        int секунды = время % 60;

        текстДлительности.text = $"{минуты:00}:{секунды:00}";
    }

    IEnumerator АнимацияУдаления()
    {
        умирает = true;

        float время = 0.1f;
        float t = 0;

        Vector3 старт = transform.localScale;

        while (t < время)
        {
            t += Time.deltaTime;
            float прогресс = t / время;

            // 🔻 уменьшаем
            transform.localScale = Vector3.Lerp(старт, Vector3.zero, прогресс);

            // 🔻 исчезаем
            if (canvasGroup != null)
                canvasGroup.alpha = 1 - прогресс;

            yield return null;
        }
        OnDestroyCallback?.Invoke(this); // 🔥 ВАЖНО
        Destroy(gameObject);
    }
   
}