using System.Collections;
using UnityEngine;

public class ОружиеУдар : MonoBehaviour
{
    public Transform дубинка; // Трансформ дубинки (например, прикреплён к камере)
    public float силаУдара = 150f;
    public float длительностьУдара = 0.2f;
    public LayerMask маскаЦелей;
    public float радиусУдара = 1.5f;
    public float дистанцияУдара = 2f;

    private bool режимАтаки = false;
    private bool вПроцессеУдара = false;
    private Quaternion исходноеПоложение;

    void Start()
    {
        исходноеПоложение = дубинка.localRotation;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            режимАтаки = !режимАтаки; // переключаем состояние атаки
            Debug.Log(режимАтаки ? "Режим атаки включен" : "Режим атаки выключен");
        }

        if (режимАтаки && Input.GetMouseButtonDown(0) && !вПроцессеУдара)
        {
            StartCoroutine(Удар());
        }
    }

    IEnumerator Удар()
    {
        вПроцессеУдара = true;

        // Визуальный "мах"
        float прошедшееВремя = 0f;
        Quaternion цель = исходноеПоложение * Quaternion.Euler(0, 30, -90); // Поворот дубинки
        while (прошедшееВремя < длительностьУдара)
        {
            прошедшееВремя += Time.deltaTime;
            дубинка.localRotation = Quaternion.Slerp(исходноеПоложение, цель, прошедшееВремя / длительностьУдара);
            yield return null;
        }

        // Визуально откатить назад
        прошедшееВремя = 0f;
        while (прошедшееВремя < длительностьУдара)
        {
            прошедшееВремя += Time.deltaTime;
            дубинка.localRotation = Quaternion.Slerp(цель, исходноеПоложение, прошедшееВремя / длительностьУдара);
            yield return null;
        }

        // Физика удара
        Vector3 старт = Camera.main.transform.position;
        Vector3 направление = Camera.main.transform.forward;

        RaycastHit[] хиты = Physics.SphereCastAll(старт, радиусУдара, направление, дистанцияУдара, маскаЦелей);
        foreach (RaycastHit хит in хиты)
        {
            if (хит.collider.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce(направление * силаУдара, ForceMode.Impulse);
            }
        }

        Debug.Log("Удар!");

        вПроцессеУдара = false;
    }
}