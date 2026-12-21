using UnityEngine;
using UnityEngine.UI;

public class СлайдерМощности : MonoBehaviour
{
    public Удочка удочка;
    public Slider слайдер;
    public Image fillImage; // нужно повесить на Fill слайдера

    void Start()
    {
        if (удочка == null)
            удочка = FindObjectOfType<Удочка>();

        if (слайдер != null)
        {
            слайдер.minValue = удочка.минимальнаяСилаБроска;
            слайдер.maxValue = удочка.максимальнаяСилаБроска;
            слайдер.value = удочка.минимальнаяСилаБроска;
        }

        if (fillImage == null && слайдер != null)
            fillImage = слайдер.fillRect.GetComponent<Image>();
    }

    void Update()
    {
        if (удочка == null || слайдер == null || fillImage == null) return;

        // Если удочка заброшена, сбрасываем слайдер
        if (удочка.заброшено)
        {
            слайдер.value = удочка.минимальнаяСилаБроска;
        }
        else
        {
            слайдер.value = удочка.текущаяСила;
        }

        // Интерполируем цвет от красного до жёлтого и зелёного
        float t = (слайдер.value - слайдер.minValue) / (слайдер.maxValue - слайдер.minValue);

        if (t < 0.5f)
        {
            // Красный → жёлтый
            fillImage.color = Color.Lerp(Color.red, Color.yellow, t * 2f);
        }
        else
        {
            // Жёлтый → зелёный
            fillImage.color = Color.Lerp(Color.yellow, Color.green, (t - 0.5f) * 2f);
        }
    }
}