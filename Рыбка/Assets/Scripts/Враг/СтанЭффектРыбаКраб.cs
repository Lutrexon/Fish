using System.Collections;
using UnityEngine;

public class СтанЭффектРыбаКраб : MonoBehaviour
{
    [Header("Флаг оглушения")]
    public bool оглушение;

    [Header("Объект звездочек")]
    public Transform объектЗвездочек;

    [Header("Настройки")]
    public float скоростьСкейла = 4f;
    public float кулдаун = 2f;

    Coroutine текущийКорутины;

    public void Start()
    {
        объектЗвездочек.gameObject.SetActive(false);
    }
    public void ОглушениеЭффект()
    {
        if (текущийКорутины != null)
            StopCoroutine(текущийКорутины);

        текущийКорутины = StartCoroutine(ОглушениеКорутина());
    }

    IEnumerator ОглушениеКорутина()
    {

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Оглушение", transform.position);
        оглушение = true;

        объектЗвездочек.gameObject.SetActive(true);
        // стартовый скейл
        объектЗвездочек.localScale = Vector3.one * 0.1f;

        // 0.1 → 0.5
        yield return StartCoroutine(ПлавныйСкейл(0.5f));

        // кулдаун
        yield return new WaitForSeconds(кулдаун);

        // 0.5 → 1
        yield return StartCoroutine(ПлавныйСкейл(0.1f));
        объектЗвездочек.gameObject.SetActive(false);
        оглушение = false;
        текущийКорутины = null;
    }

    IEnumerator ПлавныйСкейл(float целевойСкейл)
    {
        Vector3 старт = объектЗвездочек.localScale;
        Vector3 цель = Vector3.one * целевойСкейл;

        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * скоростьСкейла;
            объектЗвездочек.localScale = Vector3.Lerp(старт, цель, t);
            yield return null;
        }

        объектЗвездочек.localScale = цель;
    }
}