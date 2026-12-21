using UnityEngine;
using TMPro;

public class ФПС : MonoBehaviour
{
    [Header("TextMeshPro")]
    public TMP_Text текстФПС;

    [Header("Настройки")]
    public float интервалОбновления = 0.5f;

    private float таймер;
    private int кадры;
    private float фпс;

    void Update()
    {
        кадры++;
        таймер += Time.unscaledDeltaTime;

        if (таймер >= интервалОбновления)
        {
            фпс = кадры / таймер;
            текстФПС.text = $"FPS: {Mathf.RoundToInt(фпс)}";

            таймер = 0f;
            кадры = 0;
        }
    }
}