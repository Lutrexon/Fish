using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
[System.Serializable]
public class СохранениеПоз
{
    public List<string> позы = new List<string>();
}
public class СтанХит : MonoBehaviour
{
    [Header("Флаг оглушения")]
    public bool оглушить;

    [Header("Объекты для изменения скейла")]
    public List<Transform> обычныеОбъекты;
    public Transform особыйОбъект;
    public Transform особыйОбъект2;

    [Header("Моб")]
    public Transform моб;
    public Rigidbody ригидбодиМоба;

    [Header("Длительность стана")]
    public float длительность = 2f;

    [Header("Параметры падения")]
    public float силаПадения = 8f;
    public float времяПодъёма = 0.6f;

    public Animator animator;

    private Coroutine корутинаСтана;
    private Quaternion исходнаяРотацияМоба;

    private Dictionary<Transform, Vector3> сохранённыеСкейлы =
        new Dictionary<Transform, Vector3>();


    [Header("Коллайдер")]
    public CapsuleCollider капсула;
  
    [Header("Анимации стана")]
    public List<string> анимацииСтана; // 11 имён клипов из Animator
    public ДвижениеВрага движение;





    private Vector3 исходныйЦентрКапсулы;
    private float исходнаяВысотаКапсулы;
    private float исходныйРадиусКапсулы;
    private int исходноеНаправлениеКапсулы;


    [Header("Ачивки подбора")]
    public Ачивка фотоСкелета;

  
    public string текущаяАнимацияСтана;

    private HashSet<string> ужеСфотографированныеАнимации =
    new HashSet<string>();
 

    private const string ключСохранения = "СкелетПозы";

    private string путьКФайлу;
    private string путьШаблона;

    void Start()
    {
        ЗагрузитьПозы();

        if (оглушить)
        {
            корутинаСтана = StartCoroutine(СтанКороутина2());
        }
    }
   
    void Update()
    {
        // Нажали C — очистка прогресса поз
        if (Input.GetKeyDown(KeyCode.C))
        {
            ОчиститьПозы();
            Debug.Log("Прогресс поз очищен!");
        }
    }

    private void LateUpdate()
    {
        // Animator обновляет кости после старта корутины и затирает их изменённый
        // масштаб. Повторяем сплющивание после Animator на каждом кадре стана.
        if (!оглушить) return;

        if (обычныеОбъекты != null)
        {
            foreach (Transform obj in обычныеОбъекты)
            {
                if (obj == null) continue;
                Vector3 scale = obj.localScale;
                scale.z = 1f;
                obj.localScale = scale;
            }
        }

        if (особыйОбъект != null)
        {
            Vector3 scale = особыйОбъект.localScale;
            scale.z = 0.02f;
            особыйОбъект.localScale = scale;
        }

        if (особыйОбъект2 != null)
        {
            Vector3 scale = особыйОбъект2.localScale;
            scale.y = 0.02f;
            особыйОбъект2.localScale = scale;
        }
    }

    void СохранитьПозы()
    {
        // Сохраняем как строку через запятую в PlayerPrefs
        string data = string.Join(",", ужеСфотографированныеАнимации);
        PlayerPrefs.SetString(ключСохранения, data);
        PlayerPrefs.Save();
    }

    void ЗагрузитьПозы()
    {
        ужеСфотографированныеАнимации.Clear();

        if (PlayerPrefs.HasKey(ключСохранения))
        {
            string data = PlayerPrefs.GetString(ключСохранения);
            if (!string.IsNullOrEmpty(data))
            {
                string[] элементы = data.Split(',');
                foreach (var e in элементы)
                {
                    if (!string.IsNullOrWhiteSpace(e))
                        ужеСфотографированныеАнимации.Add(e);
                }
            }
        }
    }

    void ОчиститьПозы()
    {
        ужеСфотографированныеАнимации.Clear();
        PlayerPrefs.DeleteKey(ключСохранения);
    }

    public void ВключитьОглушение()
    {
        if (корутинаСтана != null)
        {
            StopCoroutine(корутинаСтана);
            ПринудительноСброситьСтан();
        }
        корутинаСтана = StartCoroutine(СтанКороутина());
    }






    IEnumerator СтанКороутина2()
    {
        if (капсула != null)
        {
            исходныйЦентрКапсулы = капсула.center;
            исходнаяВысотаКапсулы = капсула.height;
            исходныйРадиусКапсулы = капсула.radius;
            исходноеНаправлениеКапсулы = капсула.direction;
        }

        оглушить = true;

    

        if (моб != null)
            исходнаяРотацияМоба = моб.rotation;

        сохранённыеСкейлы.Clear();

        foreach (var obj in обычныеОбъекты)
        {
            if (obj == null) continue;
            сохранённыеСкейлы[obj] = obj.localScale;
            Vector3 s = obj.localScale;
            s.z = 1f;
            obj.localScale = s;
        }

        if (особыйОбъект != null)
        {
            сохранённыеСкейлы[особыйОбъект] = особыйОбъект.localScale;
            Vector3 s = особыйОбъект.localScale;
            s.z = 0.02f;
            особыйОбъект.localScale = s;
        }

        if (особыйОбъект2 != null)
        {
            сохранённыеСкейлы[особыйОбъект2] = особыйОбъект2.localScale;
            Vector3 s = особыйОбъект2.localScale;
            s.y = 0.02f;
            особыйОбъект2.localScale = s;
        }

        yield return new WaitForSeconds(длительность);

        if (ригидбодиМоба != null)
        {
            ригидбодиМоба.velocity = Vector3.zero;
            ригидбодиМоба.angularVelocity = Vector3.zero;
            ригидбодиМоба.constraints =
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationY |
                RigidbodyConstraints.FreezeRotationZ;
        }

        yield return StartCoroutine(ПлавноПоднятьМоба());

        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Разфото", transform.position);
        yield return new WaitForSeconds(0.1f);

        ПринудительноСброситьСтан();
    }













    IEnumerator СтанКороутина()
    {
        if (капсула != null)
        {
            исходныйЦентрКапсулы = капсула.center;
            исходнаяВысотаКапсулы = капсула.height;
            исходныйРадиусКапсулы = капсула.radius;
            исходноеНаправлениеКапсулы = капсула.direction;
        }

        оглушить = true;

        if (движение != null && анимацииСтана != null && анимацииСтана.Count > 0)
        {
            int индекс = Random.Range(0, анимацииСтана.Count);
            string клип = анимацииСтана[индекс];

            движение.ПлавноСменитьАнимацию(клип, 0.1f);

            string код = "P" + индекс.ToString("00");

            if (!ужеСфотографированныеАнимации.Contains(код))
            {
                СистемаАчивок система = СистемаАчивок.Instance;
                if (система == null)
                    система = FindObjectOfType<СистемаАчивок>();

                if (система != null && фотоСкелета != null)
                {
                    try
                    {
                        // Сохраняем старую механику: +1 только за новую позу.
                        система.ДобавитьПрогресс(фотоСкелета, 1);
                        ужеСфотографированныеАнимации.Add(код);
                        СохранитьПозы();
                        Debug.Log("Новая поза засчитана: " + код);
                    }
                    catch (System.Exception exception)
                    {
                        // Ошибка сохранения награды не должна ломать стан.
                        Debug.LogException(exception, this);
                    }
                }
                else
                {
                    Debug.LogError("Не найдена система ачивок или ачивка фото скелета. Поза не засчитана.", this);
                }
            }
        }

        if (моб != null)
            исходнаяРотацияМоба = моб.rotation;

        сохранённыеСкейлы.Clear();

        foreach (var obj in обычныеОбъекты)
        {
            if (obj == null) continue;
            сохранённыеСкейлы[obj] = obj.localScale;
            Vector3 s = obj.localScale;
            s.z = 1f;
            obj.localScale = s;
        }

        if (особыйОбъект != null)
        {
            сохранённыеСкейлы[особыйОбъект] = особыйОбъект.localScale;
            Vector3 s = особыйОбъект.localScale;
            s.z = 0.02f;
            особыйОбъект.localScale = s;
        }

        if (особыйОбъект2 != null)
        {
            сохранённыеСкейлы[особыйОбъект2] = особыйОбъект2.localScale;
            Vector3 s = особыйОбъект2.localScale;
            s.y = 0.02f;
            особыйОбъект2.localScale = s;
        }

        yield return new WaitForSeconds(длительность);

        if (ригидбодиМоба != null)
        {
            ригидбодиМоба.velocity = Vector3.zero;
            ригидбодиМоба.angularVelocity = Vector3.zero;
            ригидбодиМоба.constraints =
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationY |
                RigidbodyConstraints.FreezeRotationZ;
        }

        yield return StartCoroutine(ПлавноПоднятьМоба());

        if (ЗвуковойЭфект.Instance != null)
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Разфото", transform.position);
        yield return new WaitForSeconds(0.1f);

        ПринудительноСброситьСтан();
    }

    IEnumerator ПлавноПоднятьМоба()
    {
        if (моб == null) yield break;
        Quaternion старт = моб.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / времяПодъёма;
            моб.rotation = Quaternion.Slerp(старт, исходнаяРотацияМоба, t);
            yield return null;
        }
        моб.rotation = исходнаяРотацияМоба;
    }

    void ПринудительноСброситьСтан()
    {
        if (капсула != null)
        {
            капсула.center = исходныйЦентрКапсулы;
            капсула.height = исходнаяВысотаКапсулы;
            капсула.radius = исходныйРадиусКапсулы;
            капсула.direction = исходноеНаправлениеКапсулы;
        }
        foreach (var pair in сохранённыеСкейлы)
        {
            if (pair.Key != null)
                pair.Key.localScale = pair.Value;
        }
        сохранённыеСкейлы.Clear();

        if (animator != null)
            animator.enabled = true;

        оглушить = false;
        корутинаСтана = null;
    }
}
