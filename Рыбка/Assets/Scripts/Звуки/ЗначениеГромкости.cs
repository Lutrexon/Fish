using UnityEngine;
using UnityEngine.UI;

public class ЗначениеГромкости : MonoBehaviour
{
    public Slider Музыка;
    public Slider Звуки;
    public Slider Ui;
    public Slider Погода;

    void Start()
    {
        if (ИзменитьГромкость.Instance != null)
        {
            // Подписываемся на событие изменения громкости
            ИзменитьГромкость.Instance.OnVolumeChanged += UpdateSliders;

            // Сразу ставим актуальные значения
            UpdateSliders(
                ИзменитьГромкость.Instance.МузыкаЗначение,
                ИзменитьГромкость.Instance.ЗвукиЗначение,
                ИзменитьГромкость.Instance.UiЗначение,
                ИзменитьГромкость.Instance.ПогодаЗначение
            );

            // Если слайдеры меняются сами — обновляем синглтон
            Музыка.onValueChanged.AddListener(ИзменитьГромкость.Instance.ОбновитьГромкостьМузыки);
            Звуки.onValueChanged.AddListener(ИзменитьГромкость.Instance.ОбновитьГромкостьЗвуков);
            Ui.onValueChanged.AddListener(ИзменитьГромкость.Instance.ОбновитьГромкостьЮай);
            Погода.onValueChanged.AddListener(ИзменитьГромкость.Instance.ОбновитьГромкостьПогоды);
        }
    }

    void OnDestroy()
    {
        if (ИзменитьГромкость.Instance != null)
        {
            ИзменитьГромкость.Instance.OnVolumeChanged -= UpdateSliders;
        }
    }

    private void UpdateSliders(float музыка, float звуки, float ui, float wit)
    {
        if (Музыка != null) Музыка.value = музыка;
        if (Звуки != null) Звуки.value = звуки;
        if (Ui != null) Ui.value = ui;
        if (Погода != null) Погода.value = wit;
    }
}