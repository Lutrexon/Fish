using UnityEngine;

[CreateAssetMenu(menuName = "Game/Time Event")]
public class ВременнойЭвент : ScriptableObject
{
    [Header("📛 ID")]
    public string id;

    [Header("🎲 Вероятность")]
    [Range(0f, 1f)]
    public float вероятность = 0.5f;

    [Header("⌛ Длительность (в часах)")]
    public float длительностьЧасов = 2f;

    [Header("⏱️ Проверка")]
    public float проверкаКаждыеЧасы = 1f;

    [Header("♻️ Ограничения")]
    public bool одноразовый = false;
    public int максимумВДень = 1;
}