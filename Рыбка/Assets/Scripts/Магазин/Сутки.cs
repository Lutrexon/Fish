using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Сутки : MonoBehaviour
{
    [Header("🌍 Мировое время")]
    public МировоеВремя мировоеВремя;

    [Header("🎨 Global Volume")]
    public Volume globalVolume;
    private ColorAdjustments colorAdjustments;

    [Header("☁️ Skybox (один материал)")]
    public Material skyboxМатериал;

    [Header("🎨 Цвет экрана (Color Adjustments)")]
    public Color цветДня = Color.white;
    public Color цветНочи = new Color(96f / 255f, 93f / 255f, 229f / 255f);

    [Header("☁️ Цвет Skybox")]
    public Color цветSkyboxДень = Color.white;
    public Color цветSkyboxНочь = new Color(0.2f, 0.2f, 0.6f);

    [Header("☀️ Экспозиция Skybox")]
    public float экспозицияДень = 1.2f;
    public float экспозицияНочь = 0.3f;

    private const float рассветНачало = 180f;   // 03:00
    private const float рассветКонец = 360f;   // 06:00
    private const float вечерНачало = 1080f;  // 18:00
    private const float вечерКонец = 1320f;  // 22:00

    void Start()
    {
        globalVolume.profile.TryGet(out colorAdjustments);
        RenderSettings.skybox = skyboxМатериал;
    }

    void Update()
    {
        float время = мировоеВремя.текущееВремяВМинутах;

        Color экранЦвет;
        Color skyboxЦвет;
        float skyboxЭкспозиция;

        // 🌅 РАССВЕТ
        if (время >= рассветНачало && время <= рассветКонец)
        {
            float t = Mathf.InverseLerp(рассветНачало, рассветКонец, время);

            экранЦвет = Color.Lerp(цветНочи, цветДня, t);
            skyboxЦвет = Color.Lerp(цветSkyboxНочь, цветSkyboxДень, t);
            skyboxЭкспозиция = Mathf.Lerp(экспозицияНочь, экспозицияДень, t);
        }
        // 🌞 ДЕНЬ
        else if (время > рассветКонец && время < вечерНачало)
        {
            экранЦвет = цветДня;
            skyboxЦвет = цветSkyboxДень;
            skyboxЭкспозиция = экспозицияДень;
        }
        // 🌆 ВЕЧЕР
        else if (время >= вечерНачало && время <= вечерКонец)
        {
            float t = Mathf.InverseLerp(вечерНачало, вечерКонец, время);

            экранЦвет = Color.Lerp(цветДня, цветНочи, t);
            skyboxЦвет = Color.Lerp(цветSkyboxДень, цветSkyboxНочь, t);
            skyboxЭкспозиция = Mathf.Lerp(экспозицияДень, экспозицияНочь, t);
        }
        // 🌌 НОЧЬ
        else
        {
            экранЦвет = цветНочи;
            skyboxЦвет = цветSkyboxНочь;
            skyboxЭкспозиция = экспозицияНочь;
        }

        // 🎨 Экран
        colorAdjustments.colorFilter.value = экранЦвет;

        // ☁️ Skybox
        skyboxМатериал.SetColor("_Tint", skyboxЦвет);
        skyboxМатериал.SetFloat("_Exposure", skyboxЭкспозиция);

        DynamicGI.UpdateEnvironment();
    }
}
