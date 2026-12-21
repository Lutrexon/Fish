using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ИвентНесси : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform остров;
    public GameObject префабНесси;

    [Header("Радиусы")]
    public float радиусОстрова = 20f;
    public float пределСпавна = 60f;

    [Header("Высота")]
    public float высотаНесси = 2f;
    public float стартоваяГлубина = -50f;

    [Header("Анимация")]
    public float скоростьВсплытия = 2f;
    public float амплитудаПокачивания = 0.3f;
    public float скоростьПокачивания = 2f;
   

    public List<GameObject> списокНесси = new List<GameObject>();

  

    public void СпавнНесси()
    {
        float угол = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float дистанция = Random.Range(радиусОстрова + 5f, пределСпавна);

        Vector3 позиция = остров.position + new Vector3(
            Mathf.Cos(угол) * дистанция,
            стартоваяГлубина,
            Mathf.Sin(угол) * дистанция
        );

        GameObject несси = Instantiate(префабНесси, позиция, Quaternion.identity);
        списокНесси.Add(несси);

        Vector3 dir = остров.position - несси.transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude > 0.001f)
            несси.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, -90f, 0f);

        StartCoroutine(АнимацияНесси(несси));
    }

    public void ОпуститьНесси()
    {
        StartCoroutine(РеспавнНесси());

    }

    IEnumerator АнимацияНесси(GameObject несси)
    {
        // --- ВСПЛЫТИЕ ---
        while (несси.transform.position.y < высотаНесси)
        {
            несси.transform.position += Vector3.up * скоростьВсплытия * Time.deltaTime;
            yield return null;
        }

       

       

        // --- ПОКАЧИВАНИЕ ---
    

    }

    IEnumerator РеспавнНесси()
    {
        foreach (GameObject несси in списокНесси.ToArray())
        {
            if (несси != null)
                StartCoroutine(Погружение(несси));
        }

        yield return null;
    }

    IEnumerator Погружение(GameObject несси)
    {
        while (несси != null && несси.transform.position.y > стартоваяГлубина)
        {
            несси.transform.position -= Vector3.up * скоростьВсплытия * Time.deltaTime;
            yield return null;
        }

        if (несси != null)
        {
            списокНесси.Remove(несси); // удаляем по ссылке
            Destroy(несси);
        }
    }
}