using System.Collections;
using UnityEngine;

public class ПлавноУдалить : MonoBehaviour
{
    [Header("Настройки удаления")]
    [SerializeField] private float времяИсчезновения = 1f;

    private SpriteRenderer sr;
    public bool МожноВзаимодействовать { get; private set; } = true;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            Debug.LogWarning("SpriteRenderer не найден на объекте!");
        }
    }

    // Публичный метод для запуска плавного удаления
    public void НачатьУдаление()
    {
        print(2);
        if (sr != null)
        {
            МожноВзаимодействовать = false; // блокируем взаимодействие
            StartCoroutine(ПлавноеИсчезновение());
        }
        else
        {
            Destroy(gameObject); // если нет спрайта, просто удаляем
        }
    }

    private IEnumerator ПлавноеИсчезновение()
    {
        float elapsed = 0f;
        Color startColor = sr.color;

        while (elapsed < времяИсчезновения)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / времяИсчезновения);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }

        Destroy(gameObject);
    }
}