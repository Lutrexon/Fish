using System.Collections;
using UnityEngine;
public enum ИнтеллектКраба
{
    Глупый,
    Умный
}
public class УдарКлешней : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform игрок;
    public GameObject клешняПрефаб;

    [Header("Настройки спавна")]
    public float радиусСпавна = 3f;
    public float времяЖизни = 2f;
    public int количествоКлешней = 3;

    [Header("Кулдаун")]
    public float кулдаун = 2f;
    private bool можноБить = true;
    [Header("Интеллект")]
    public ИнтеллектКраба интеллект = ИнтеллектКраба.Умный;


    void Start()
    {
        if (игрок == null)
            игрок = GameObject.Find("Player")?.transform;
    }

    public void Удар()
    {
        if (!можноБить || игрок == null || клешняПрефаб == null)
            return;

        можноБить = false;

        // 🧠 УМНЫЙ КРАБ — первая клешня в игрока
        if (интеллект == ИнтеллектКраба.Умный)
        {
            Vector3 dirToPlayer = (игрок.position - transform.position).normalized;
            СпавнКлешни(dirToPlayer);
        }
        else
        {
            // 🤡 ГЛУПЫЙ КРАБ — первая тоже рандом
            Vector3 randomDir = Random.onUnitSphere;
            randomDir.y = 0f;
            randomDir.Normalize();
            СпавнКлешни(randomDir);
        }

        // 🔥 Остальные клешни — всегда рандом
        for (int i = 1; i < количествоКлешней; i++)
        {
            Vector3 randomDir = Random.onUnitSphere;
            randomDir.y = 0f;
            randomDir.Normalize();

            СпавнКлешни(randomDir);
        }

        StartCoroutine(Кулдаун());
    }

    void СпавнКлешни(Vector3 dir)
    {
        Vector3 точкаСпавна = transform.position + dir * радиусСпавна;

        Quaternion rot = Quaternion.LookRotation(dir);
        rot *= Quaternion.Euler(0f, 270f, 0f); // бок модели

        GameObject клешня = Instantiate(клешняПрефаб, точкаСпавна, rot);
        Destroy(клешня, времяЖизни);
    }

    IEnumerator Кулдаун()
    {
        yield return new WaitForSeconds(кулдаун);
        можноБить = true;
    }
}