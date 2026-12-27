using UnityEngine;
using System.Collections;

public class ВрагПоявление : MonoBehaviour
{
    [Header("Появление")]
    public Terrain пол;
    public ДвижениеВрага движение;
    public bool вПроцессеПоявления = false; // блокируем все действия
    public bool появился;
    public void ЗапуститьПоявление()
    {
        StartCoroutine(Появление());
    }
    private void OnCollisionEnter(Collision collision)
    {
        if (!вПроцессеПоявления) return;

        if (collision.collider.CompareTag("Пол") ||
            collision.collider.CompareTag("Untarget") ||
            collision.collider.CompareTag("ООО"))
        {
            StopAllCoroutines();
            StartCoroutine(ЗавершитьПоявление());
        }
        
    }
    IEnumerator ЗавершитьПоявление()
    {
        движение.ПлавноСменитьАнимацию("Плюх", 0.05f);
        yield return new WaitForSeconds(2f);

        вПроцессеПоявления = false;
        появился = true;
        движение.состояние = СостояниеВрага.Покой;
    }
    void Start()
    {
        // 🔍 Ищем объект "Пол" в иерархии
        GameObject полGO = GameObject.Find("ОстровГлавный");

        if (полGO != null)
        {
            пол = полGO.GetComponent<Terrain>();

            if (пол == null)
            {
                Debug.LogError("Объект 'Пол' найден, но на нём НЕТ компонента Terrain");
            }
        }
        else
        {
            Debug.LogError("Terrain с именем 'Пол' НЕ найден в иерархии");
        }
    }
    IEnumerator Появление()
    {
        вПроцессеПоявления = true;

        Quaternion исходнаяРотация = transform.rotation;
        движение.ПлавноСменитьАнимацию("Появление", 0.1f);

        float скоростьВращения = 2000f;
        bool началоПоворота = false;
        float таймерПоворота = 0f; // таймер для отсрочки

        while (true)
        {
            transform.Rotate(Vector3.right, скоростьВращения * Time.deltaTime, Space.Self);

            float высотаДоПола = transform.position.y - пол.SampleHeight(transform.position);

            if (!началоПоворота && высотаДоПола <= 4f)
            {
                началоПоворота = true;
                таймерПоворота = 0f; // запускаем отсчет
            }

            // если начался поворот, увеличиваем таймер
           
                таймерПоворота += Time.deltaTime;
                if (таймерПоворота >= 0.1f)
                {
                    StartCoroutine(ПлавныйВозвратRotation(исходнаяРотация, 0.5f));
                    началоПоворота = false; // чтобы больше не запускать корутину
                }
            

            if (высотаДоПола <= 0.1f)
                break;

            yield return null;
        }

        движение.ПлавноСменитьАнимацию("Плюх", 0.05f);
        yield return new WaitForSeconds(2f);
        появился = true;
        вПроцессеПоявления = false;
        движение.состояние = СостояниеВрага.Покой;
    }

    IEnumerator ПлавныйВозвратRotation(Quaternion цель, float время)
    {
        Quaternion старт = transform.rotation;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / время;
            transform.rotation = Quaternion.Slerp(старт, цель, t);
            yield return null;
        }

        transform.rotation = цель;
    }
}