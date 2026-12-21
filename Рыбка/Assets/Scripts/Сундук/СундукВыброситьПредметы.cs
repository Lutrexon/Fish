using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ПредметШанс
{
    public GameObject предмет;
    [Range(0f, 1f)]
    public float вероятность = 1f;
}

public class СундукВыброситьПредметы : MonoBehaviour
{
    [Header("Точка выброса")]
    public Transform точкаВыброса;

    [Header("Предметы")]
    public List<ПредметШанс> предметы = new List<ПредметШанс>();
    public int максКоличество = 3;
    public GameObject Cундук;

    [Header("Парабола")]
    public float высотаПараболы = 4f;     // НАСКОЛЬКО ВЫСОКО
    public float радиусКидания = 3f;       // НАСКОЛЬКО ДАЛЕКО
    public float задержкаМежду = 0.2f;
    [Header("Animator сундука")]
    public Animator animator;
    public GameObject Луч;
    public СохранениеИгровыхОбъектов объектов;

    private void Awake()
    {
        if (объектов == null)
        {
            GameObject go = GameObject.Find("Сохранение");
            if (go != null)
            {
                объектов = go.GetComponent<СохранениеИгровыхОбъектов>();
            }
            else
            {
                Debug.LogError("Объект 'Сохранение' не найден в сцене!");
            }
        }
    }
    public void ВыброситьПредметы()
    {
        StartCoroutine(ВыбросCoroutine());
    }
    private IEnumerator ВыбросCoroutine()
    {
        int выброшено = 0;

        for (int i = 0; i < предметы.Count; i++)
        {
            if (выброшено >= максКоличество)
                break; // 🔥 ВАЖНО

            if (Random.value > предметы[i].вероятность)
                continue;

            СпавнИБросокПоКругу(предметы[i].предмет);
            выброшено++;

            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ПлевокСундук", transform.position);
            yield return new WaitForSeconds(задержкаМежду);
        }

        // 🔥 ДОЙДЁМ СЮДА ВСЕГДА
        StartCoroutine(ИсчезновениеСундука());
    }
  private void СпавнИБросокПоКругу(GameObject prefab)
{
    Vector3 spawnPos = точкаВыброса != null
        ? точкаВыброса.position
        : transform.position;

    GameObject предмет = Instantiate(prefab, spawnPos, Quaternion.identity);

    Rigidbody rb = предмет.GetComponent<Rigidbody>();
    if (rb == null) rb = предмет.AddComponent<Rigidbody>();

    rb.useGravity = true;
    rb.drag = 0f;
    rb.angularDrag = 0f;

    // ===== 1. СЛУЧАЙНЫЙ УГОЛ =====
    float angle = Random.Range(0f, 360f);
    float rad = angle * Mathf.Deg2Rad;

    Vector3 dir = new Vector3(
        Mathf.Cos(rad),
        0f,
        Mathf.Sin(rad)
    ).normalized;

    // ===== 2. ТОЧКА ПРИЗЕМЛЕНИЯ =====
    float distance = Random.Range(радиусКидания * 0.7f, радиусКидания);
    Vector3 targetPos = spawnPos + dir * distance;

    // ===== 3. БАЛЛИСТИКА =====
    Vector3 flatDir = targetPos - spawnPos;
    flatDir.y = 0f;

    float g = Mathf.Abs(Physics.gravity.y);
    float vy = Mathf.Sqrt(2f * g * высотаПараболы);
    float totalTime = (vy / g) * 2f;

    Vector3 vxz = flatDir / totalTime;
    Vector3 velocity = vxz + Vector3.up * vy;
    rb.velocity = velocity;

    // ===== 4. ДОБАВЛЯЕМ ВРАЩЕНИЕ =====
    float скоростьВращения = 360f; // градусов в секунду
    Vector3 случайныйВекторОси = Random.onUnitSphere; // случайная ось вращения
    rb.angularVelocity = случайныйВекторОси * скоростьВращения * Mathf.Deg2Rad;
}
    private IEnumerator ИсчезновениеСундука()
    {
        объектов.СохранитьОбъекты();
        ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("ВертимСундук", transform.position);

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.enabled = false;
        }

        Луч.SetActive(false);
        Transform t = Cундук.transform;

        // ===== ФАЗА 1: вращение (REALTIME) =====
        float фаза1_время = 0.8f;
        float фаза1_скорость = 180f;

        float время = 0f;
        while (время < фаза1_время)
        {
            float dt = Time.unscaledDeltaTime;
            время += dt;

            t.Rotate(0f, фаза1_скорость * dt, 0f, Space.World);
            yield return null;
        }

        bool звукПроигран = false;

        // ===== ФАЗА 2: уменьшение + ускорение (REALTIME) =====
        float фаза2_время = 1f;
        float стартовая_скорость = 720f;
        float максимальная_скорость = 2080f;

        Vector3 стартМасштаб = t.localScale;
        время = 0f;

        while (время < фаза2_время)
        {
            float dt = Time.unscaledDeltaTime;
            время += dt;

            float tNorm = время / фаза2_время;

            float скорость = Mathf.Lerp(
                стартовая_скорость,
                максимальная_скорость,
                tNorm * tNorm
            );

            t.Rotate(0f, скорость * dt, 0f, Space.World);
            t.localScale = Vector3.Lerp(
                стартМасштаб,
                Vector3.zero,
                tNorm * tNorm
            );

            if (!звукПроигран && tNorm >= 0.8f)
            {
                звукПроигран = true;
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д(
                    "СундукИсчез",
                    transform.position
                );
            }

            yield return null;
        }

        Destroy(Cундук);
    }
}