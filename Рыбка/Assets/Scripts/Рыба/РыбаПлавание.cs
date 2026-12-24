using UnityEngine;
using System.Collections;

public class РыбаПлавание : MonoBehaviour
{
    [Header("Настройки плавания")]
    public float скоростьПлавания = 3f;
    public float скоростьКачания = 2.5f;

    public float времяДоИсчезновения = 8f;

    public bool вМоре = false;

    private Rigidbody rb;
    private Vector3 центрОстрова;
    private bool перевернули = false;

    private float минZ = -139f;
    private float максZ = -37f;
    private float фаза = 0f;
    private bool Бульк = false;
    [Header("Эффекты")]
    public GameObject префабБульк;
    public GameObject рыба;
    private Vector3 точкаБулька;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        центрОстрова = GameObject.Find("ОстровГлавный").transform.position;
        rb.useGravity = true;
    }
    void Update()
    {
        if (!вМоре) return;

        // Двигаем рыбу вниз с небольшим смещением вперёд по X/Z при необходимости
        Vector3 движение = Vector3.down * скоростьПлавания * Time.deltaTime;
        rb.MovePosition(transform.position + движение);

        if (перевернули)
            КачаемЗадницу();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!вМоре && other.CompareTag("Край"))
        {
            НачатьПлавать();

        }

        if (!Бульк && other.CompareTag("Вода"))
        {
            Бульк = true;
            точкаБулька = transform.position; // 💾 сохраняем где был бульк

            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("УпалаВМоре", transform.position);

            if (префабБульк != null)
                StartCoroutine(СпавнЭффекта());
        }
    }
    IEnumerator СпавнЭффекта()
    {
        yield return new WaitForSeconds(0.1f);

        Vector3 позиция = точкаБулька + Vector3.up * 1f; // ⬆️ подняли на 0.3 метра

        GameObject эффект = Instantiate(
            префабБульк,
            позиция,
            Quaternion.identity
        );

        Destroy(эффект, 5f);
    }
    void НачатьПлавать()
    {
        вМоре = true;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;

        Vector3 направление = (transform.position - центрОстрова).normalized;
        transform.rotation = Quaternion.LookRotation(направление, Vector3.up);
        transform.rotation *= Quaternion.Euler(0, 0, 90);

        перевернули = true;
        фаза = 0f;

        // 🧨 запускаем таймер на смерть
        StartCoroutine(СдохнутьЧерез());
    }

    IEnumerator СдохнутьЧерез()
    {
        yield return new WaitForSeconds(времяДоИсчезновения);
        Destroy(gameObject);
    }

    void КачаемЗадницу()
    {
        фаза += Time.deltaTime * скоростьКачания;
        float t = Mathf.Sin(фаза);
        float z = Mathf.Lerp(минZ, максZ, (t + 1f) / 2f);

        Vector3 eul = transform.eulerAngles;
        eul.z = z;
        transform.eulerAngles = eul;
    }
}