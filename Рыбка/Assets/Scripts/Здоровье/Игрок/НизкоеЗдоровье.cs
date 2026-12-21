using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class НизкоеЗдоровье : MonoBehaviour
{
    [Header("Ссылки")]
    public СистемаСледованияПоЗдоровью здоровье;
    public Volume globalVolume;

    [Header("Настройки Vignette")]
    public float порогОченьНизкого = 20f; // очень низкое здоровье
    public Color цветВреда = Color.red;
    public float интенсивностьНизкая = 0.393f;
    public float интенсивностьОченьНизкая = 0.582f;
    public float smoothnessНизкая = 0.454f;
    public float smoothnessОченьНизкая = 0.5f;

    [Header("Настройки звука")]
    public string звукСтукСердца = "СтукСердца";
    public float интервалНизкийМин = 0.8f;
    public float интервалНизкийМакс = 1.5f;
    public float интервалОченьНизкийМин = 0.3f;
    public float интервалОченьНизкийМакс = 0.6f;

    private Vignette виньетка;
    private Color дефолтColor;
    private float дефолтIntensity;
    private float дефолтSmoothness;

    private float таймерЗвука = 0f;

    void Start()
    {
        if (globalVolume.profile.TryGet(out Vignette v))
        {
            виньетка = v;
            дефолтColor = виньетка.color.value;
            дефолтIntensity = виньетка.intensity.value;
            дефолтSmoothness = виньетка.smoothness.value;
        }
        else
        {
            Debug.LogWarning("Vignette не найден в глобальном Volume!");
        }
    }

    void Update()
    {
        if (здоровье == null || виньетка == null) return;

        float текущееХП = здоровье.ОбщееЗдоровье;
        float максХП = здоровье.МаксимальноеЗдоровье;

        if (максХП <= 0) return;

        if (текущееХП <= максХП / 2f)
        {
            // --- Vignette ---
            виньетка.color.value = цветВреда;
            виньетка.intensity.value = текущееХП <= порогОченьНизкого ? интенсивностьОченьНизкая : интенсивностьНизкая;
            виньетка.smoothness.value = текущееХП <= порогОченьНизкого ? smoothnessОченьНизкая : smoothnessНизкая;

            // --- Таймер для звука ---
            таймерЗвука -= Time.deltaTime;
            if (таймерЗвука <= 0f)
            {
                float интервал;
                if (текущееХП <= порогОченьНизкого)
                {
                    // очень низкое здоровье → стук чаще
                    интервал = Mathf.Lerp(интервалОченьНизкийМакс, интервалОченьНизкийМин, 1f - текущееХП / порогОченьНизкого);
                }
                else
                {
                    // обычное низкое здоровье
                    интервал = Mathf.Lerp(интервалНизкийМакс, интервалНизкийМин, 1f - текущееХП / (максХП / 2f));
                }

                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д(звукСтукСердца, transform.position);
                таймерЗвука = интервал;
            }
        }
        else
        {
            // --- дефолтные значения ---
            виньетка.color.value = дефолтColor;
            виньетка.intensity.value = дефолтIntensity;
            виньетка.smoothness.value = дефолтSmoothness;
            таймерЗвука = 0f;
        }
    }
}