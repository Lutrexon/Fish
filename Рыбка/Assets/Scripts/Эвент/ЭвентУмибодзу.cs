using UnityEngine;

public class ЭвентУмибодзу : MonoBehaviour
{
    public Camera камера;

    [Tooltip("Насколько близко к центру (0.05 = почти прицел)")]
    public float допускКЦентру = 0.05f;

    [Tooltip("Animator для головы Умибодзу")]
    public Animator аниматорГоловы;

    [Tooltip("Имя триггера анимации поворота")]
    public string триггерПоворот = "Повернуть";

    private bool ужеСказал; // чтобы не спамить анимацию каждый кадр

    void Start()
    {
        if (камера == null)
            камера = Camera.main;

        if (аниматорГоловы == null)
            Debug.LogWarning("Animator головы не назначен!");
    }

    void Update()
    {
        if (камера == null || ужеСказал) return;

        Vector3 viewportPos = камера.WorldToViewportPoint(transform.position);

        // Объект перед камерой
        if (viewportPos.z > 0)
        {
            float dx = Mathf.Abs(viewportPos.x - 0.5f);
            float dy = Mathf.Abs(viewportPos.y - 0.5f);

            // Если почти в центре
            if (dx < допускКЦентру && dy < допускКЦентру)
            {
                Сказать();

                // Запускаем анимацию
                if (аниматорГоловы != null)
                    аниматорГоловы.Play(триггерПоворот);

                ужеСказал = true; // чтобы триггер сработал только один раз
            }
        }
    }

    void Сказать()
    {
        Debug.Log("👁️ Камера смотрит прямо на Умибодзу");
    }
}