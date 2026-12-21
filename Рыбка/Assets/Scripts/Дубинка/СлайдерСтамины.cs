using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro; // обязательно для TMP

public class СлайдерСтамины : MonoBehaviour
{
    [Header("Ссылки")]
    public Slider слайдер;
    public Image fillImage; // повесь сюда Fill слайдера
    public TextMeshProUGUI ударыТекст; // показываем сколько ударов осталось

    [Header("Настройки")]
    public float максСтамина = 100f;
    public float скоростьВосстановления = 15f;
    public float расходЗаУдар = 25f;
    public float скоростьИзмененияЦвета = 5f;

    [Header("Цвета по уровням")]
    public Color цветМакс = Color.green;
    public Color цветСредний = Color.yellow;
    public Color цветМин = Color.red;

    public float текущаяСтамина;
    private bool идетУдар;

    void Start()
    {
        текущаяСтамина = максСтамина;
        слайдер.maxValue = максСтамина;
        слайдер.value = текущаяСтамина;
        fillImage.color = цветМакс;
        ОбновитьТекстУдаров();
    }

    void Update()
    {
        
        // если не идёт удар — восстанавливаем стамину
        if (!идетУдар && текущаяСтамина < максСтамина)
        {
            текущаяСтамина += скоростьВосстановления * Time.deltaTime;
            текущаяСтамина = Mathf.Min(текущаяСтамина, максСтамина);
            ОбновитьТекстУдаров();
        }

        // плавное обновление UI
        слайдер.value = Mathf.Lerp(слайдер.value, текущаяСтамина, Time.deltaTime * 10f);

        // плавная смена цвета
        float t = текущаяСтамина / максСтамина;
        Color targetColor;
        if (t > 0.5f)
            targetColor = Color.Lerp(цветСредний, цветМакс, (t - 0.5f) * 2f);
        else
            targetColor = Color.Lerp(цветМин, цветСредний, t * 2f);

        fillImage.color = Color.Lerp(fillImage.color, targetColor, Time.deltaTime * скоростьИзмененияЦвета);
    }

    public void ПотратитьСтамину(float колво)
    {
        текущаяСтамина -= колво;
        текущаяСтамина = Mathf.Max(0, текущаяСтамина);

        StopAllCoroutines();
        StartCoroutine(АнимацияУдара());

        ОбновитьТекстУдаров();
    }

    IEnumerator АнимацияУдара()
    {
        идетУдар = true;
        yield return new WaitForSeconds(0.3f); // во время удара не восстанавливается
        идетУдар = false;
    }

    private void ОбновитьТекстУдаров()
    {
        if (ударыТекст != null)
        {
            int ударыОсталось = Mathf.FloorToInt(текущаяСтамина / расходЗаУдар);
            ударыТекст.text = ударыОсталось.ToString();
        }
    }
}