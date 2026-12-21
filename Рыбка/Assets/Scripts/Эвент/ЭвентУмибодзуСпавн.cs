using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ЭвентУмибодзуСпавн : MonoBehaviour
{
    [Header("Спавн")]
    public GameObject префаб;
    public Transform остров;
    public float минРасстояние = 2f;
    public float максРасстояние = 5f;

    [Header("Y позиция спавна")]
    public float высота = 0f;
    public float высотаОпустить = 0f;

    [Header("Аудио")]
    public Transform игрок;
    public float минДистанцияДоИгрока = 2f;
    public float максДистанцияДоИгрока = 20f;
    public float дефолтнаяГромкость = 1f;

    private List<GameObject> заспавненныеОбъекты = new List<GameObject>();
    private List<AudioSource> аудиоИсточники = new List<AudioSource>();

  
    public void Спавнить()
    {
     
        if (префаб == null || остров == null)
        {
            Debug.LogWarning("Префаб или остров не назначены!");
            return;
        }

        float угол = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float радиус = Random.Range(минРасстояние, максРасстояние);

        Vector3 стартоваяПозиция = new Vector3(
            остров.position.x + Mathf.Cos(угол) * радиус,
            высотаОпустить,
            остров.position.z + Mathf.Sin(угол) * радиус
        );

        GameObject spawned = Instantiate(префаб, стартоваяПозиция, Quaternion.identity);
        заспавненныеОбъекты.Add(spawned);

        AudioSource source = spawned.GetComponent<AudioSource>();
       
      
        if (source != null)
        {
            source.volume = 0f;
            аудиоИсточники.Add(source);
        }
        else
        {
            аудиоИсточники.Add(null);
        }

        StartCoroutine(ПлавноПоднять(spawned));
    }

    public void Удалить()
    {
        StartCoroutine(ОпуститьИУдалитьПлавно());
    }

    private IEnumerator ОпуститьИУдалитьПлавно()
    {
        float duration = 1f;
        float t = 0f;

        List<GameObject> объекты = new List<GameObject>(заспавненныеОбъекты);
        List<AudioSource> источники = new List<AudioSource>(аудиоИсточники);

        List<Vector3> стартовыеПозиции = new List<Vector3>();
        foreach (var obj in объекты)
            стартовыеПозиции.Add(obj ? obj.transform.position : Vector3.zero);

        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            for (int i = 0; i < объекты.Count; i++)
            {
                if (объекты[i] != null)
                {
                    Vector3 старт = стартовыеПозиции[i];
                    Vector3 цель = new Vector3(старт.x, высотаОпустить, старт.z);
                    объекты[i].transform.position = Vector3.Lerp(старт, цель, progress);
                }

                if (источники[i] != null)
                {
                    источники[i].volume = Mathf.Lerp(источники[i].volume, 0f, progress);
                }
            }

            yield return null;
        }

        foreach (var obj in объекты)
            if (obj != null) Destroy(obj);

        заспавненныеОбъекты.Clear();
        аудиоИсточники.Clear();
    }

    private IEnumerator ПлавноПоднять(GameObject obj)
    {
        float duration = 1f;
        float t = 0f;

        Vector3 startPos = obj.transform.position;
        Vector3 endPos = new Vector3(startPos.x, высота, startPos.z);

        while (t < duration)
        {
            t += Time.deltaTime;
            obj.transform.position = Vector3.Lerp(startPos, endPos, t / duration);
            yield return null;
        }

        obj.transform.position = endPos;
    }





}