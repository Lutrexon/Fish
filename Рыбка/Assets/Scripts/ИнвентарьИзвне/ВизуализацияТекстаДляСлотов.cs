using UnityEngine;
using TMPro;

public class ВизуализацияТекстаДляСлотов : MonoBehaviour
{
    [Header("UI текст для отображения")]
    public TextMeshProUGUI текст;

    [Header("Инвентарь, который отображаем")]
    public Инвентарь инвентарь;

    private void Start()
    {
        if (инвентарь == null)
            инвентарь = FindObjectOfType<Инвентарь>();

        ОбновитьТекст();
    }

    private void Update()
    {
        ОбновитьТекст();
    }

    public void ОбновитьТекст()
    {
        if (инвентарь == null || текст == null) return;

        int текущее = инвентарь.элементы.Count;
        int максимум = инвентарь.максСлотов;

        // пример: "5 / 20"
        текст.text = $"{текущее} / {максимум}";
    }
}